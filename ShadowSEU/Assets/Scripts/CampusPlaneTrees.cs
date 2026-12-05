using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace ShadowSEU
{
    internal sealed class CampusPlaneTrees
    {
        private static readonly Color[] Palette = {
            new Color(.44f,.41f,.33f), new Color(.51f,.48f,.39f), new Color(.58f,.57f,.47f),
            new Color(.66f,.65f,.55f), new Color(.73f,.72f,.65f),
            new Color(.11f,.20f,.055f), new Color(.16f,.29f,.072f),
            new Color(.21f,.34f,.091f), new Color(.26f,.39f,.105f), new Color(.54f,.53f,.42f)
        };
        private const int PlaneBark = 9;

        private readonly Transform parent;
        private readonly List<Mesh> meshes;
        private readonly Material[] finishes;
        private readonly Dictionary<(int, int, bool, bool), Mesh> variants = new Dictionary<(int, int, bool, bool), Mesh>();

        internal CampusPlaneTrees(Transform parent, List<Mesh> meshes, List<Material> materials)
        {
            this.parent = parent;
            this.meshes = meshes;
            var shader = Resources.Load<Shader>("FacadeSurface");
            finishes = new Material[Palette.Length];
            for (int i = 0; i < finishes.Length; i++)
            {
                Color color = Palette[i];
                Material surface = shader != null && shader.isSupported ? new Material(shader) { color = color } : Auditorium.MakeMaterial(color.r,color.g,color.b);
                if (i >= 5 && i < PlaneBark && surface.HasProperty("_Cull"))
                {
                    surface.SetFloat("_Cull", 0);
                    surface.SetFloat("_Leaf", .21f);
                }
                if (i == PlaneBark && Resources.Load<Material>("HallMaterial") is Material standard)
                {
                    Object.Destroy(surface);
                    surface = parent.gameObject.AddComponent<PlaneBarkFinish>().Create(standard);
                }
                finishes[i] = surface;
                materials.Add(surface);
            }
        }

        internal void Plane(float x, float z, int index, int lean, bool whitewash, float scale = 1f)
        {
            var random = new Random(index * 77 + 82);
            var size = new Vector3(Range(random,.93f,1.13f), Range(random,.90f,1.09f), Range(random,.94f,1.19f)) * scale;
            AddTree("法国梧桐", x, z, index, lean, whitewash, false, size, .72f);
        }

        internal void Cherry(float x, float z, int index)
        {
            AddTree("樱花树 · 夏叶", x, z, index, 0, false, true, new Vector3(.54f,.49f,.51f), .43f);
        }

        private void AddTree(string name, float x, float z, int index, int lean, bool whitewash, bool cherry, Vector3 size, float radius)
        {
            int variant = index % 5;
            var key = (variant, lean, whitewash, cherry);
            if (!variants.TryGetValue(key, out var mesh))
            {
                mesh = new Geometry(1871 + variant * 943).Build(lean, whitewash, cherry);
                meshes.Add(mesh);
                variants.Add(key, mesh);
            }
            var planting = new GameObject(name).transform;
            planting.SetParent(parent, false);
            planting.localPosition = new Vector3(x, .035f, z);
            planting.localScale = SummerCampus.PreserveFootprint(Vector3.one);
            var tree = new GameObject("Tree mesh and trunk collider");
            tree.transform.SetParent(planting, false);
            tree.transform.localScale = size;
            // The two sets face into the road, with small changes in azimuth per tree.
            tree.transform.localRotation = Quaternion.Euler(0, (index * 19 % 39) - 19, 0);
            tree.AddComponent<MeshFilter>().sharedMesh = mesh;
            tree.AddComponent<MeshRenderer>().sharedMaterials = finishes;
            var collider = tree.AddComponent<CapsuleCollider>();
            collider.radius = radius;
            collider.height = 3.85f;
            collider.center = new Vector3(lean * .09f, 1.89f, 0);
        }

        private static float Range(Random source, float min, float max)
        {
            return min + (max - min) * (float)source.NextDouble();
        }

        private sealed class Geometry
        {
            private readonly Random random;
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uv = new List<Vector2>();
            private readonly List<(int first, int last)> seams = new List<(int, int)>();
            private readonly List<int>[] surfaces = new List<int>[Palette.Length];

            internal Geometry(int seed)
            {
                random = new Random(seed);
                for (int i = 0; i < surfaces.Length; i++) surfaces[i] = new List<int>();
            }

            internal Mesh Build(int lean, bool whitewash, bool cherry)
            {
                Vector3 trunk = new Vector3(.28f * lean, 4.6f, Roll(-.44f,.44f));
                Vector3 shoulder = trunk + new Vector3(.8f * lean, 3.2f, Roll(-.8f,.8f));
                Vector3 topFork = shoulder + new Vector3(.73f * lean, 4.3f, Roll(-1.25f,1.25f));
                Vector3 top = topFork + new Vector3(1.5f * lean, 9.1f, Roll(-1.7f,1.7f));
                Tube(new[] { new Vector3(0,-.14f,0), new Vector3(.08f*lean,.45f,0), new Vector3(.16f*lean,1.12f,0),
                    new Vector3(.22f*lean,2.30f,trunk.z*.4f), trunk, shoulder, topFork, top },
                    new[] { 1.13f,.89f,.78f,.735f,.655f,.49f,.28f,.018f }, 17, whitewash, cherry);
                int boughs = cherry ? 5 : 7;
                float spoke = Roll(0, Mathf.PI * 2);
                for (int bough = 0; bough < boughs; bough++)
                {
                    float angle = spoke + bough * 2.399963f + Roll(-.22f,.22f);
                    Vector3 outward = new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    Vector3 tangent = new Vector3(-outward.z,0,outward.x);
                    Vector3 start = Vector3.Lerp(trunk, topFork, bough / (float)boughs * .97f);
                    Vector3 elbow = start + outward * Roll(1.5f,3.2f) + tangent * Roll(-.85f,.85f) + Vector3.up * Roll(1.9f,4.4f);
                    Vector3 fork = elbow + outward * Roll(2.0f,4.2f) + tangent * Roll(-1.35f,1.35f) + Vector3.up * Roll(4.3f,6.5f) + Vector3.right * lean * .8f;
                    Vector3 end = fork + outward * Roll(.8f,2.0f) + Vector3.up * Roll(4.3f,6.4f);
                    float girth = Mathf.Lerp(.59f,.23f,bough / (float)boughs);
                    Tube(new[] { start, elbow, fork, end }, new[] { girth, girth * .70f, girth * .35f, .018f }, 11, false, cherry);
                    for (int tip = 0; tip < 4; tip++)
                    {
                        Vector3 branchStart = Vector3.Lerp(elbow, fork, .34f + tip * .21f);
                        float side = tip % 2 == 0 ? -1 : 1;
                        Vector3 endBranch = branchStart + tangent * side * Roll(1.6f,3.4f) + outward * Roll(.35f,2.4f) + Vector3.up * Roll(3.2f,7.0f);
                        Vector3 spur = Vector3.Lerp(branchStart,endBranch,.58f) + outward * .65f;
                        Tube(new[] { branchStart, spur, endBranch }, new[] { girth * .37f, girth * .16f, .012f }, 6, false, cherry);
                        LeafGroup(endBranch, Roll(1.45f,2.85f), cherry ? 88 : 149);
                        LeafGroup(endBranch + tangent * side * Roll(.5f,1.8f) + Vector3.up * Roll(-1.4f,.65f), Roll(1.1f,2.2f), cherry ? 58 : 94);
                    }
                    LeafGroup(end, Roll(1.55f,2.65f), cherry ? 78 : 110);
                }
                LeafGroup(top, 2.9f, 123);
                var mesh = new Mesh {
                    name = cherry ? "Summer cherry canopy" : "Mature London plane canopy",
                    indexFormat = vertices.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16
                };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.subMeshCount = surfaces.Length;
                for (int i = 0; i < surfaces.Length; i++) mesh.SetTriangles(surfaces[i],i,false);
                mesh.RecalculateNormals();
                Vector3[] normals = mesh.normals;
                foreach (var seam in seams)
                {
                    Vector3 average = (normals[seam.first] + normals[seam.last]).normalized;
                    normals[seam.first] = normals[seam.last] = average;
                }
                mesh.normals = normals;
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }

            private void Tube(Vector3[] path, float[] radius, int sides, bool whitewash, bool cherry)
            {
                var curve = new List<Vector3>();
                var widths = new List<float>();
                for (int segment = 0; segment < path.Length - 1; segment++)
                {
                    Vector3 from = path[segment], to = path[segment+1];
                    Vector3 before = path[Mathf.Max(0, segment-1)], after = path[Mathf.Min(path.Length-1,segment+2)];
                    int steps = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(from,to) / (radius[0] > .6f ? .28f : .57f)));
                    for (int sample = 0; sample < steps; sample++)
                    {
                        float t = (float)sample / steps, t2 = t*t, t3 = t2*t;
                        Vector3 position = (2*t3-3*t2+1)*from + (t3-2*t2+t)*(to-before)*.39f
                            + (-2*t3+3*t2)*to + (t3-t2)*(after-from)*.39f;
                        curve.Add(position);
                        widths.Add(Mathf.Lerp(radius[segment],radius[segment+1],t));
                    }
                }
                curve.Add(path[path.Length-1]);
                widths.Add(radius[radius.Length-1]);
                int first = vertices.Count, stride = sides + 1;
                float textureHeight = Mathf.Max(.55f, radius[0] * 2.85f), travelled = 0f;
                for (int row = 0; row < curve.Count; row++)
                {
                    if (row > 0) travelled += Vector3.Distance(curve[row], curve[row - 1]);
                    Vector3 heading = (curve[Mathf.Min(row+1,curve.Count-1)] - curve[Mathf.Max(0,row-1)]).normalized;
                    Vector3 across = Vector3.Cross(heading, Vector3.forward).normalized;
                    Vector3 forward = Vector3.Cross(heading, across);
                    int ring = vertices.Count;
                    for (int slice = 0; slice <= sides; slice++)
                    {
                        float angle = slice % sides * Mathf.PI * 2 / sides;
                        float ripple = 1 + .057f * Mathf.Sin(angle * 5 + row * .20f) + .045f * Mathf.Cos(angle * 3 - row * .31f);
                        if (radius[0] > .95f) ripple += .15f * Mathf.Exp(-curve[row].y*3.9f) * Mathf.Pow(Mathf.Max(0, Mathf.Cos(5 * angle)), 3f);
                        float stagger = radius[0] > .6f ? Mathf.Sin(angle * 7 + row * 1.3f) * .045f : 0;
                        vertices.Add(curve[row] + heading * stagger + (across * Mathf.Cos(angle) + forward * Mathf.Sin(angle)) * widths[row] * ripple);
                        uv.Add(new Vector2(slice / (float)sides, travelled / textureHeight + path[0].y * .32f));
                    }
                    seams.Add((ring, ring + sides));
                    if (row == 0) continue;
                    for (int slice = 0; slice < sides; slice++)
                    {
                        int next = slice + 1;
                        int low = first + (row-1)*stride, high = low + stride;
                        float barkX = slice*.32f + path[0].x*1.43f;
                        float barkY = curve[row].y*1.35f + path[0].z*.72f;
                        Triangle(BarkShade(barkX,barkY,curve[row].y,whitewash,cherry), low+slice, low+next, high+slice);
                        Triangle(BarkShade(barkX+.16f,barkY+.10f,curve[row].y,whitewash,cherry), low+next, high+next, high+slice);
                    }
                }
            }

            private static int BarkShade(float textureX, float textureY, float height, bool whitewash, bool cherry)
            {
                if (whitewash && height < 1.08f) return 4;
                if (!cherry) return PlaneBark;
                return Mathf.PerlinNoise(textureX, textureY) > .45f ? 1 : 0;
            }

            private static readonly Vector2[] LeafOutline = {
                new Vector2(0,-.62f), new Vector2(.72f,-.04f), new Vector2(.32f,.20f), new Vector2(.52f,.59f),
                new Vector2(0,.83f), new Vector2(-.50f,.59f), new Vector2(-.31f,.20f), new Vector2(-.71f,-.04f)
            };

            private void LeafGroup(Vector3 center, float radius, int count)
            {
                for (int leaf = 0; leaf < count; leaf++)
                {
                    float height = Roll(-1,1), azimuth = Roll(0,Mathf.PI*2);
                    float level = Mathf.Sqrt(1-height*height);
                    float length = Mathf.Pow((float)random.NextDouble(), .51f) * radius;
                    Vector3 point = center + new Vector3(Mathf.Cos(azimuth)*level, height*.71f, Mathf.Sin(azimuth)*level) * length;
                    float size = Roll(.18f,.39f);
                    Quaternion turn = Quaternion.Euler(Roll(-38,38),Roll(0,360),Roll(-40,40));
                    int first = vertices.Count;
                    vertices.Add(point);
                    uv.Add(Vector2.zero);
                    for (int corner = 0; corner < LeafOutline.Length; corner++)
                    {
                        Vector2 shape = LeafOutline[corner];
                        vertices.Add(point + turn * new Vector3(shape.x * size, (1-Mathf.Abs(shape.x))*.21f*size, shape.y*size));
                        uv.Add(shape);
                    }
                    int material = 5 + random.Next(4);
                    for (int corner = 0; corner < LeafOutline.Length; corner++)
                        Triangle(material, first, first+1+(corner+1)%LeafOutline.Length, first+1+corner);
                }
            }

            private void Triangle(int material, int a, int b, int c)
            {
                var draw = surfaces[material];
                draw.Add(a);
                draw.Add(b);
                draw.Add(c);
            }

            private float Roll(float min, float max) => Range(random,min,max);
        }
    }
}
