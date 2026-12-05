using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowSEU
{
    // The converter bakes the rest skeleton into game space and retains the original skin weights.
    internal sealed class SkinnedCharacter : IDisposable
    {
        private const int Hips = 0, Spine = 1, Chest = 2;
        private const int Neck = 3, Head = 4;
        private const int FirstArm = 5, FirstLeg = 11;
        private readonly Transform root;
        private readonly List<UnityEngine.Object> resources = new List<UnityEngine.Object>();
        private readonly List<(SkinnedMeshRenderer renderer, bool head, int blink, int smile)> surfaces =
            new List<(SkinnedMeshRenderer, bool, int, int)>();
        private Transform[] bones;
        private Vector3[] rest;
        private readonly int[] humanoid = new int[17];
        private bool firstLegOnLeft;
        private Vector3 hipsRest;

        private SkinnedCharacter(Transform parent)
        {
            root = new GameObject("Textured humanoid").transform;
            root.SetParent(parent, false);
        }

        internal static SkinnedCharacter TryLoad(Transform parent, bool companion)
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Characters", companion ? "shadow.bytes" : "student.bytes");
            if (!File.Exists(path)) return null;
            var character = new SkinnedCharacter(parent);
            try
            {
                using (var reader = new BinaryReader(File.OpenRead(path))) character.Load(reader, companion);
                return character;
            }
            catch (Exception error) when (error is IOException || error is ArgumentException || error is OverflowException)
            {
                character.Dispose();
                Debug.LogWarning("Textured character could not be loaded: " + error.Message);
                return null;
            }
        }

        private void Load(BinaryReader reader, bool companion)
        {
            string signature = new string(reader.ReadChars(8));
            if (signature != "SSEUVRM1" && signature != "SSEUVRM2") throw new InvalidDataException("Character asset signature");
            int count = Count(reader.ReadUInt16(), 17, 256);
            bones = new Transform[count];
            rest = new Vector3[count];
            var bind = new Matrix4x4[count];
            for (int i = 0; i < count; i++)
            {
                int parent = Count(reader.ReadInt16(), -1, i - 1);
                rest[i] = Vector(reader);
                bones[i] = new GameObject("Joint " + i).transform;
                bones[i].SetParent(parent < 0 ? root : bones[parent], false);
                bones[i].localPosition = parent < 0 ? rest[i] : rest[i] - rest[parent];
                bind[i] = Matrix4x4.Translate(-rest[i]);
            }
            for (int i = 0; i < humanoid.Length; i++) humanoid[i] = Count(reader.ReadUInt16(),0,count - 1);
            hipsRest = bones[humanoid[Hips]].localPosition;
            firstLegOnLeft = rest[humanoid[FirstLeg]].x < rest[humanoid[FirstLeg + 3]].x;
            var textures = new Texture2D[Count(reader.ReadUInt16(), 0, 64)];
            for (int i = 0; i < textures.Length; i++)
            {
                int size = Count(reader.ReadInt32(), 1, 8_000_000);
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                resources.Add(texture);
                if (!ImageConversion.LoadImage(texture, reader.ReadBytes(size), true)) throw new InvalidDataException("Character texture");
                texture.anisoLevel = 4;
                textures[i] = texture;
            }
            var materials = new Material[Count(reader.ReadUInt16(), 1, 64)];
            for (int i = 0; i < materials.Length; i++)
            {
                int texture = Count(reader.ReadInt16(), -1, textures.Length - 1);
                var color = new Color(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                bool cutout = reader.ReadBoolean();
                float threshold = reader.ReadSingle();
                var material = CreateMaterial(color, texture < 0 ? null : textures[texture], cutout, threshold, companion, i);
                resources.Add(material);
                materials[i] = material;
            }
            int parts = Count(reader.ReadUInt16(), 1, 64);
            for (int i = 0; i < parts; i++) AddSurface(reader, materials, bind);
            if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException("Character trailing data");
        }

        private static Material CreateMaterial(Color color, Texture texture, bool cutout, float threshold, bool companion, int index)
        {
            var material = new Material(Resources.Load<Material>("HallMaterial"));
            if (index == 10 && !companion) color *= new Color(.86f, .96f, .94f, 1);
            material.color = color;
            material.mainTexture = texture;
            material.SetFloat("_Glossiness", .06f);
            if (texture != null)
            {
                material.SetTexture("_EmissionMap", texture);
                material.SetColor("_EmissionColor", companion ? new Color(.13f, .16f, .22f) : new Color(.15f, .15f, .15f));
                material.EnableKeyword("_EMISSION");
            }
            if (cutout)
            {
                material.SetOverrideTag("RenderType", "TransparentCutout");
                material.SetFloat("_Mode", 1);
                material.SetFloat("_Cutoff", threshold);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            return material;
        }

        private void AddSurface(BinaryReader reader, Material[] materials, Matrix4x4[] bind)
        {
            int nameLength = Count(reader.ReadUInt16(), 1, 256);
            string name = System.Text.Encoding.UTF8.GetString(reader.ReadBytes(nameLength));
            int material = Count(reader.ReadUInt16(), 0, materials.Length - 1);
            bool head = reader.ReadBoolean();
            int expression = Count(reader.ReadByte(), 0, 3);
            int vertices = Count(reader.ReadInt32(), 3, 950_000);
            int indices = Count(reader.ReadInt32(), 3, 5_000_000);
            if (indices % 3 != 0) throw new InvalidDataException("Character triangles");
            var points = new Vector3[vertices]; var normals = new Vector3[vertices]; var uv = new Vector2[vertices];
            var weights = new BoneWeight[vertices]; var triangles = new int[indices];
            for (int i = 0; i < vertices; i++) points[i] = Vector(reader);
            for (int i = 0; i < vertices; i++) normals[i] = Vector(reader);
            for (int i = 0; i < vertices; i++) uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            for (int i = 0; i < vertices; i++)
            {
                weights[i].boneIndex0 = Count(reader.ReadUInt16(), 0, bones.Length - 1);
                weights[i].boneIndex1 = Count(reader.ReadUInt16(), 0, bones.Length - 1);
                weights[i].boneIndex2 = Count(reader.ReadUInt16(), 0, bones.Length - 1);
                weights[i].boneIndex3 = Count(reader.ReadUInt16(), 0, bones.Length - 1);
            }
            for (int i = 0; i < vertices; i++)
            {
                weights[i].weight0 = reader.ReadSingle(); weights[i].weight1 = reader.ReadSingle();
                weights[i].weight2 = reader.ReadSingle(); weights[i].weight3 = reader.ReadSingle();
            }
            for (int i = 0; i < indices; i++) triangles[i] = Count(reader.ReadInt32(), 0, vertices - 1);
            var mesh = new Mesh { name = name, indexFormat = vertices > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            resources.Add(mesh);
            mesh.vertices = points; mesh.normals = normals; mesh.uv = uv; mesh.triangles = triangles;
            mesh.bindposes = bind; mesh.boneWeights = weights;
            int blink = -1, smile = -1;
            if ((expression & 1) != 0)
            {
                blink = mesh.blendShapeCount;
                AddExpression(mesh, reader, "Blink", vertices);
            }
            if ((expression & 2) != 0)
            {
                smile = mesh.blendShapeCount;
                AddExpression(mesh, reader, "Smile", vertices);
            }
            var renderer = new GameObject((head ? "Face & hair · " : "Clothes & body · ") + name).AddComponent<SkinnedMeshRenderer>();
            renderer.transform.SetParent(root, false);
            renderer.gameObject.layer = HallWalker.PlayerLayer;
            renderer.sharedMaterial = materials[material]; renderer.sharedMesh = mesh; renderer.bones = bones;
            renderer.rootBone = root;
            renderer.localBounds = new Bounds(new Vector3(0, 1f, 0), new Vector3(2.4f, 2.3f, 1.5f));
            renderer.quality = SkinQuality.Bone4;
            renderer.receiveShadows = false;
            surfaces.Add((renderer, head, blink, smile));
        }

        private static void AddExpression(Mesh mesh, BinaryReader reader, string name, int vertices)
        {
            var delta = new Vector3[vertices];
            for (int i = 0; i < vertices; i++) delta[i] = Vector(reader);
            mesh.AddBlendShapeFrame(name, 100, delta, null, null);
        }

        internal void SetVisibility(bool projectionOnly, bool firstPerson, bool detached, bool companion)
        {
            foreach (var surface in surfaces)
            {
                bool hiddenHead = firstPerson && surface.head;
                surface.renderer.enabled = projectionOnly || !hiddenHead || !detached;
                surface.renderer.shadowCastingMode = companion ? ShadowCastingMode.Off : projectionOnly ? ShadowCastingMode.ShadowsOnly :
                    detached ? ShadowCastingMode.Off : hiddenHead ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }

        internal void UpdateTorso(Vector3 offset, Quaternion lean, float eyesClosed, float smile)
        {
            bones[humanoid[Hips]].localPosition = hipsRest + offset;
            bones[humanoid[Spine]].localRotation = Quaternion.Slerp(Quaternion.identity, lean, .65f);
            bones[humanoid[Chest]].localRotation = Quaternion.Slerp(Quaternion.identity, lean, .35f);
            foreach (var surface in surfaces)
            {
                if (surface.blink >= 0) surface.renderer.SetBlendShapeWeight(surface.blink, eyesClosed * 100f);
                if (surface.smile >= 0) surface.renderer.SetBlendShapeWeight(surface.smile, smile * 100f);
            }
        }

        internal void SetAttention(Vector2 angles)
        {
            bones[humanoid[Neck]].localRotation = Quaternion.Euler(angles.x * .33f, angles.y * .33f, 0);
            bones[humanoid[Head]].localRotation = Quaternion.Euler(angles.x * .67f, angles.y * .67f, 0);
        }

        internal void UpdateLimbs(int side, Vector3 thigh, Vector3 shin, Quaternion foot, Vector3 upperArm, Vector3 forearm)
        {
            int slot = (side == 0) == firstLegOnLeft ? 0 : 3;
            int leg = FirstLeg + slot, arm = FirstArm + slot;
            Aim(leg, leg + 1, thigh); Aim(leg + 1, leg + 2, shin);
            bones[humanoid[leg + 2]].rotation = root.rotation * foot;
            Aim(arm, arm + 1, upperArm); Aim(arm + 1, arm + 2, forearm);
        }

        private void Aim(int joint, int next, Vector3 direction)
        {
            var bone = bones[humanoid[joint]];
            if (direction.sqrMagnitude > .00001f)
                bone.rotation = root.rotation * Quaternion.FromToRotation(rest[humanoid[next]] - rest[humanoid[joint]], direction);
        }

        internal void SetMaterial(Material material)
        {
            foreach (var surface in surfaces) surface.renderer.sharedMaterial = material;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(root.gameObject);
            foreach (var asset in resources) UnityEngine.Object.Destroy(asset);
        }

        private static int Count(int value, int min, int max)
        {
            if (value < min || value > max) throw new InvalidDataException("Character count outside valid range");
            return value;
        }

        private static Vector3 Vector(BinaryReader reader) => new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
    }
}
