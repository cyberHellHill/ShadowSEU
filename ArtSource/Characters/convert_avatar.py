"""Convert known VRoid VRM 0.x source assets into the game's offline avatar format."""
import json
import io
import struct
import sys
from collections import defaultdict
from pathlib import Path

import numpy as np
from PIL import Image

JOINTS = ['hips','spine','chest','neck','head',
          'leftUpperArm','leftLowerArm','leftHand','rightUpperArm','rightLowerArm','rightHand',
          'leftUpperLeg','leftLowerLeg','leftFoot','rightUpperLeg','rightLowerLeg','rightFoot']


def glb(path):
    data = Path(path).read_bytes()
    assert data[:4] == b'glTF' and struct.unpack_from('<II', data, 4) == (2, len(data))
    size, = struct.unpack_from('<I', data, 12)
    return json.loads(data[20:20+size]), memoryview(data)[28+size:]


def convert(source, output, style='original'):
    doc, blob = glb(source)
    vrm = doc['extensions']['VRM']
    print(Path(source).name, vrm['meta']['title'], vrm['meta']['licenseName'], flush=True)
    meta = vrm['meta']
    if meta['licenseName'] != 'CC0':
        raise ValueError('This converter expects the CC0 source exports documented for the project.')

    def buffer(index):
        view = doc['bufferViews'][index]
        start = view.get('byteOffset', 0)
        return blob[start:start+view['byteLength']]

    def accessor(index):
        a = doc['accessors'][index]
        width = {'SCALAR':1, 'VEC2':2, 'VEC3':3, 'VEC4':4, 'MAT4':16}[a['type']]
        dtype = np.dtype({5121:'u1', 5123:'<u2', 5125:'<u4', 5126:'<f4'}[a['componentType']])
        if 'bufferView' not in a:
            result = np.zeros((a['count'], width), dtype=dtype)
        else:
            stride = doc['bufferViews'][a['bufferView']].get('byteStride', width*dtype.itemsize)
            result = np.ndarray((a['count'],width), dtype=dtype, buffer=buffer(a['bufferView']),
                                offset=a.get('byteOffset',0), strides=(stride,dtype.itemsize)).copy()
        if 'sparse' in a:
            sparse = a['sparse']; ix = sparse['indices']; val = sparse['values']
            ids = np.frombuffer(buffer(ix['bufferView']), dtype={5121:'u1',5123:'<u2',5125:'<u4'}[ix['componentType']],
                                count=sparse['count'], offset=ix.get('byteOffset',0))
            result[ids] = np.frombuffer(buffer(val['bufferView']), dtype=dtype, count=len(ids)*width,
                                        offset=val.get('byteOffset',0)).reshape(-1,width)
        if a.get('normalized') and dtype.kind in 'ui':
            result = result.astype(float) / np.iinfo(dtype).max
        return result

    nodes = doc['nodes']
    parents = {kid: i for i,node in enumerate(nodes) for kid in node.get('children', [])}

    def node_matrix(node):
        if 'matrix' in node:
            return np.array(node['matrix']).reshape(4,4).T
        x,y,z,w = node.get('rotation', [0,0,0,1])
        matrix = np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w),0],
                           [2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w),0],
                           [2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y),0],[0,0,0,1]], dtype=float)
        matrix[:3,:3] @= np.diag(node.get('scale',[1,1,1]))
        matrix[:3,3] = node.get('translation',[0,0,0])
        return matrix

    def world(i):
        local = node_matrix(nodes[i])
        return world(parents[i]) @ local if i in parents else local

    human = {bone['bone']: bone['node'] for bone in vrm['humanoid']['humanBones']}
    assert all(name in human for name in JOINTS)
    toes = human.get('leftToes', human.get('rightToes'))
    forward = world(toes)[2,3] - world(human['leftFoot'])[2,3] if toes is not None else -1
    flip = np.array([-1,1,1] if forward > 0 else [1,1,-1])
    all_joints = sorted({j for skin in doc['skins'] for j in skin['joints']}, key=lambda i: sum(1 for _ in ancestry(i, parents)))
    joint_index = {node: i for i,node in enumerate(all_joints)}
    instances = [(i, n['mesh'], n['skin']) for i,n in enumerate(nodes) if 'mesh' in n and 'skin' in n]
    assert instances
    floor = min(float(np.min((accessor(p['attributes']['POSITION']) @ world(i)[:3,:3].T + world(i)[:3,3])[:,1]))
                for i,m,_ in instances for p in doc['meshes'][m]['primitives'])
    eyes = human.get('leftEye', human['head'])
    eye_level = world(eyes)[1,3] - floor
    if eyes == human['head']:
        eye_level += .09
    scale = 1.64 / eye_level
    offset = np.array([0,-floor * scale,0])
    normalized = np.diag([*(flip * scale),1.])
    normalized[:3,3] = offset

    def position(i):
        return (normalized @ world(i))[:3,3]

    expressions = [{}, {}]
    for group in vrm.get('blendShapeMaster', {}).get('blendShapeGroups', []):
        preset = group.get('presetName','').lower()
        if preset == 'blink' or (style == 'campus' and preset == 'joy'):
            expressions[int(preset == 'joy')].update({bind['mesh']:(bind['index'],bind['weight']*.01) for bind in group['binds']})

    with Path(output).open('wb') as fp:
        def pack(fmt, *args): fp.write(struct.pack('<'+fmt,*args))
        def string(value):
            data = value.encode('utf-8'); pack('H',len(data)); fp.write(data)
        def array(values,t): fp.write(np.asarray(values,dtype=t).tobytes())

        fp.write(b'SSEUVRM2' if style == 'campus' else b'SSEUVRM1')
        pack('H',len(all_joints))
        for i in all_joints:
            parent = next((p for p in ancestry(i,parents) if p in joint_index), None)
            pack('h', -1 if parent is None else joint_index[parent])
            array(position(i), '<f4')
        for name in JOINTS:
            pack('H',joint_index[human[name]])
        textures = doc.get('textures', [])
        materials = doc['materials']
        image_materials = defaultdict(list)
        for mat in materials:
            tex = mat.get('pbrMetallicRoughness', {}).get('baseColorTexture')
            if tex:
                image_materials[textures[tex['index']]['source']].append(mat.get('name','').lower())
        used_images = sorted(image_materials)
        pack('H',len(used_images))
        opacity = {}
        for i in used_images:
            image = doc['images'][i]
            with Image.open(io.BytesIO(buffer(image['bufferView']))) as texture:
                texture.thumbnail((1024, 1024), Image.Resampling.LANCZOS)
                texture = texture.convert('RGBA')
                if style == 'campus':
                    texture = campus_palette(texture, image_materials[i])
                opacity[i] = np.asarray(texture)[:,:,3]
                encoded = io.BytesIO(); texture.save(encoded, format='PNG', optimize=True)
                img = encoded.getvalue()
            pack('I',len(img)); fp.write(img)
        pack('H',len(materials))
        for mat in materials:
            pbr = mat.get('pbrMetallicRoughness', {})
            index = pbr.get('baseColorTexture',{}).get('index')
            pack('h4fBf', -1 if index is None else used_images.index(textures[index]['source']), *pbr.get('baseColorFactor',[1,1,1,1]),
                 int(mat.get('alphaMode','OPAQUE') != 'OPAQUE'), .22 if mat.get('alphaMode') == 'BLEND' else mat.get('alphaCutoff',.45))
        parts = defaultdict(list)
        for node, mesh_id, skin_id in instances:
            mesh_node = world(node)
            mesh = doc['meshes'][mesh_id]
            name = nodes[node].get('name', mesh.get('name','Avatar surface'))
            head = any(part in name.lower() for part in ('face','hair','head'))
            lookup = np.array([joint_index[j] for j in doc['skins'][skin_id]['joints']])
            print(name, 'head' if head else 'body', len(mesh['primitives']))
            for primitive in mesh['primitives']:
                a = primitive['attributes']
                points = accessor(a['POSITION']) @ mesh_node[:3,:3].T + mesh_node[:3,3]
                normals = accessor(a['NORMAL']) @ np.linalg.inv(mesh_node[:3,:3])
                normals *= flip
                normals /= np.linalg.norm(normals,axis=1,keepdims=True).clip(1e-8)
                uv = accessor(a['TEXCOORD_0']); uv[:,1] = 1-uv[:,1]
                weights = accessor(a['WEIGHTS_0'])
                weights /= np.sum(weights,axis=1,keepdims=True).clip(1e-8)
                joints = lookup[accessor(a['JOINTS_0'])]
                indices = accessor(primitive['indices']).reshape(-1,3)[:,[0,2,1]]
                targets_for_mesh = []
                targets = primitive.get('targets',[])
                for expression in expressions:
                    target = None
                    if mesh_id in expression and 'face' in name.lower():
                        index, amount = expression[mesh_id]
                        if index < len(targets) and 'POSITION' in targets[index]:
                            target = (accessor(targets[index]['POSITION']) @ mesh_node[:3,:3].T) * flip * scale * amount
                    targets_for_mesh.append(target)
                expression_mask = sum(1 << i for i, channel in enumerate(targets_for_mesh) if channel is not None)
                target = np.concatenate([channel for channel in targets_for_mesh if channel is not None],axis=1) if expression_mask else None
                hair = 'HAIR' in materials[primitive['material']].get('name', '').upper()
                mat = materials[primitive['material']]
                texture_info = mat.get('pbrMetallicRoughness', {}).get('baseColorTexture')
                if mat.get('alphaMode', 'OPAQUE') != 'OPAQUE' and texture_info:
                    alpha = opacity[textures[texture_info['index']]['source']]
                    cutoff = 50 if mat['alphaMode'] == 'BLEND' else int(mat.get('alphaCutoff', .45) * 255)
                    if np.min(alpha) < cutoff:
                        rendered = cutout_geometry(indices, uv, alpha >= cutoff)
                        if not rendered:
                            continue
                        corners, barycentric = rendered
                        points, normals, uv, joints, weights, target = clip_attributes(
                            corners, barycentric, points, normals, uv, joints, weights, target)
                        indices = np.arange(len(points)).reshape(-1,3)
                    else:
                        points,normals,uv,joints,weights,indices,target = compact(indices,points,normals,uv,joints,weights,target)
                else:
                    points,normals,uv,joints,weights,indices,target = compact(indices,points,normals,uv,joints,weights,target)
                key = mesh.get('name', name), primitive['material'], head or hair, expression_mask
                parts[key].append(((points * flip * scale) + offset, normals, uv, joints, weights, indices, target))

        pack('H',len(parts))
        for (name, material, head, expression_mask), group in parts.items():
            points, normals, uv, joints, weights, indices, targets = zip(*group)
            shifts = np.cumsum([0, *(len(v) for v in points)])
            points,normals,uv,joints,weights = map(np.concatenate,(points,normals,uv,joints,weights))
            indices = np.concatenate([i+offset for i,offset in zip(indices,shifts)]).ravel().astype('<u4')
            target = np.concatenate(targets) if expression_mask else None
            string(name); pack('HBBII',material,head,expression_mask,len(points),len(indices))
            for values, t in zip((points,normals,uv,joints,weights),('<f4','<f4','<f4','<u2','<f4')):
                array(values,t)
            array(indices,'<i4')
            if expression_mask:
                for channel in np.split(target,target.shape[1]//3,axis=1): array(channel,'<f4')


def campus_palette(texture, materials):
    pixels = np.asarray(texture).copy()
    rgb = pixels[:,:,:3].astype(float) / 255
    r,g,b = rgb.transpose(2,0,1)
    luminance = .25*r + .53*g + .22*b
    satur = rgb.max(2) - rgb.min(2)
    if any('_hair' in name for name in materials):
        muted = (satur < .33) & (luminance < .80)
        tint = np.array([.29,.14,.075]) + luminance[:,:,None] * np.array([.72,.56,.49])
        rgb[muted] = tint[muted]
    if any('_tops' in name for name in materials):
        knit = (b > r + .014) & (luminance < .53)
        tint = np.array([.50,.45,.38]) + luminance[:,:,None] * np.array([.78,.83,.90])
        rgb[knit] = tint[knit]
    if any('_accessory' in name for name in materials):
        ribbon = (r > b + .08) & (satur > .12)
        tint = np.array([.36,.12,.14]) + luminance[:,:,None] * np.array([.54,.40,.44])
        rgb[ribbon] = tint[ribbon]
    if any('_skin' in name for name in materials):
        rgb *= np.array([.94,.92,.89])
    pixels[:,:,:3] = np.rint(np.clip(rgb,0,1)*255).astype(np.uint8)
    return Image.fromarray(pixels)


def compact(indices,points,normals,uv,joints,weights,target):
    selected, mapped = np.unique(indices, return_inverse=True)
    return points[selected], normals[selected], uv[selected], joints[selected], weights[selected], mapped.reshape(-1,3), None if target is None else target[selected]


def cutout_geometry(indices, uv, mask):
    """Trim alpha-masked triangles so the existing standalone shader can draw them as opaque geometry."""
    height,width = mask.shape
    pixel = np.column_stack((uv[:,0]*(width-1), (1-uv[:,1])*(height-1)))
    lookup = np.pad(mask, ((1,0),(1,0))).cumsum(0).cumsum(1).astype(np.int32)
    corners = indices.copy()
    bary = np.broadcast_to(np.eye(3),(len(corners),3,3)).copy()
    accepted = []
    for level in range(8):
        if not len(corners):
            break
        points = bary @ pixel[corners]
        lower = np.floor(points.min(1)).astype(int).clip(0,[width-1,height-1]); x0,y0 = lower.T
        upper = np.ceil(points.max(1)).astype(int).clip(0,[width-1,height-1]); x1,y1 = upper.T + 1
        count = lookup[y1,x1]-lookup[y0,x1]-lookup[y1,x0]+lookup[y0,x0]
        full = count == (x1-x0)*(y1-y0)
        small = ((upper-lower).max(1) <= 3) | (level == 7)
        centers = np.rint(points.mean(1)).astype(int).clip(0,[width-1,height-1]); cx,cy = centers.T
        keep = full | (small & mask[cy,cx]); mixed = (~full) & (~small) & (count > 0)
        if np.any(keep): accepted.append((corners[keep],bary[keep]))
        corners = corners[mixed]; u,v,w = bary[mixed].transpose(1,0,2)
        uv_mid,vw_mid,wu_mid = (u+v)*.5,(v+w)*.5,(w+u)*.5
        bary = np.concatenate([np.stack(t,axis=1) for t in ((u,uv_mid,wu_mid),(uv_mid,v,vw_mid),(wu_mid,vw_mid,w),(uv_mid,vw_mid,wu_mid))])
        corners = np.concatenate([corners]*4)
    if accepted:
        return np.concatenate([g[0] for g in accepted]),np.concatenate([g[1] for g in accepted])


def clip_attributes(corners,bary,points,normals,uv,joints,weights,target):
    def lerp(channel):
        values = (bary @ channel[corners]).reshape(-1,channel.shape[1])
        return values
    # Normalize and keep at most four distinct influences from the triangle.
    bone = np.broadcast_to(joints[corners][:,None,:,:],(len(corners),3,3,4)).reshape(-1,12)
    weight = (weights[corners][:,None,:,:] * bary[:,:,:,None]).reshape(-1,12)
    for i in range(12):
        for j in range(i+1,12):
            same = bone[:,i] == bone[:,j]
            weight[same,i] += weight[same,j]
            weight[same,j] = 0
    primary = np.argsort(-weight,axis=1)[:,:4]
    weight = np.take_along_axis(weight,primary,axis=1)
    weight /= weight.sum(1,keepdims=True).clip(1e-8)
    n = lerp(normals); n /= np.linalg.norm(n,axis=1,keepdims=True).clip(1e-8)
    return lerp(points),n,lerp(uv),np.take_along_axis(bone,primary,axis=1),weight,None if target is None else lerp(target)


def ancestry(i, parents):
    while i in parents:
        i = parents[i]
        yield i


if __name__ == '__main__':
    convert(*sys.argv[1:])
