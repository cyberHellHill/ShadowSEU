using System.Collections.Generic;
using UnityEngine;

namespace ShadowSEU
{
    internal sealed class CampusBronzeDing
    {
        private const int Bronze = 0, Raised = 1, Recess = 2;
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<int>[] triangles = { new List<int>(), new List<int>(), new List<int>() };
        private static readonly Vector2[] Horn = { new Vector2(.89f,.14f), new Vector2(.91f,.48f),
            new Vector2(.87f,.75f), new Vector2(.72f,.84f), new Vector2(.47f,.87f), new Vector2(.28f,.80f),
            new Vector2(.25f,.71f), new Vector2(.26f,.56f), new Vector2(.34f,.51f), new Vector2(.49f,.54f),
            new Vector2(.54f,.62f), new Vector2(.52f,.66f) };
        private static readonly Vector2[] Curl = { new Vector2(.08f,.11f), new Vector2(.16f,.22f), new Vector2(.28f,.29f),
            new Vector2(.49f,.30f), new Vector2(.59f,.24f), new Vector2(.55f,.15f), new Vector2(.41f,.13f),
            new Vector2(.35f,.18f), new Vector2(.41f,.23f), new Vector2(.48f,.22f) };

        internal static void Build(Transform root, List<Mesh> ownedMeshes, List<Material> ownedMaterials)
        {
            var cup = new CampusBronzeDing();
            cup.BuildForm(root);
            Mesh mesh = new Mesh { name = "Centennial ding · cast geometry and raised ornaments", subMeshCount = 3 };
            mesh.SetVertices(cup.vertices);
            for (int i = 0; i < cup.triangles.Length; i++) mesh.SetTriangles(cup.triangles[i], i);
            mesh.RecalculateNormals();
            ownedMeshes.Add(mesh);
            var template = Resources.Load<Material>("HallMaterial");
            Material metal = Finish(template, new Color(.33f,.365f,.33f), .24f, .30f);
            Material patina = Finish(template, new Color(.397f,.432f,.381f), .28f, .38f);
            Material dark = Finish(template, new Color(.188f,.21f,.186f), .15f, .23f);
            ownedMaterials.AddRange(new[] { metal, patina, dark });
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { metal, patina, dark };
        }

        private void BuildForm(Transform root)
        {
            var outer = Ring(1.14f, .73f, 1.60f, .068f);
            var shoulder = Ring(1.09f, .69f, 1.50f, .063f);
            var low = Ring(.98f, .59f, .80f, .057f);
            var foot = Ring(.93f, .55f, .749f, .059f);
            var lip = Ring(1.17f, .75f, 1.63f, .078f);
            var inner = Ring(1.04f, .62f, 1.63f, .058f);
            Band(foot, low, Recess);
            Band(low, shoulder, Bronze);
            Band(shoulder, outer, Recess);
            Band(outer, lip, Raised);
            Band(lip, inner, Bronze, Vector3.up);
            Band(inner, Ring(.91f, .54f, 1.29f, .057f), Recess, inward: true);
            Quad(Recess, new Vector3(-.92f,1.284f,-.55f), new Vector3(.92f,1.284f,-.55f),
                new Vector3(.92f,1.284f,.55f), new Vector3(-.92f,1.284f,.55f), Vector3.up);

            foreach (int side in new[] { -1, 1 })
            {
                Mask(new Vector3(0, 0, side), Vector3.right, .96f, .820f, .646f, .594f, .685f);
                Mask(new Vector3(side, 0, 0), Vector3.forward, .54f, .827f, .627f, .987f, 1.085f);
                Handle(side);
                foreach (int depth in new[] { -1, 1 }) Leg(root, side, depth);
            }

            Collision(root, new Vector3(0, 1.18f, 0), new Vector3(2.15f,.87f,1.30f));
        }

        private void Leg(Transform root, int side, int depth)
        {
            Vector3 heel = new Vector3(side * .82f, 0, depth * .45f);
            Vector3 bend = new Vector3(side * .75f, .48f, depth * .44f);
            Vector3 shoulder = new Vector3(side * .72f, .81f, depth * .43f);
            RingLevels(new[] { heel, Vector3.Lerp(heel, bend, .81f), bend, shoulder },
                new[] { .158f, .160f, .177f, .216f }, new[] { .136f, .14f, .148f, .176f });
            foreach (float y in new[] { .382f, .427f })
            {
                Vector3 center = Vector3.Lerp(heel, bend, y / bend.y);
                Band(Offset(Ring(.174f,.149f,y,.046f), center), Offset(Ring(.177f,.152f,y+.024f,.050f), center), Raised);
            }

            Vector3 front = new Vector3(0, 0, depth);
            Vector3 Panel(Vector2 p) => new Vector3(shoulder.x + p.x * .30f - .15f,
                .50f + p.y * .26f, depth * (.597f + .015f * p.y));
            Ridge(Curl, Panel, front, .010f, .016f, Raised);
            Ridge(Horn, Panel, front, .008f, .014f, Raised);
            Collision(root, (heel + shoulder) * .5f, new Vector3(.31f,.78f,.29f));
        }

        private void RingLevels(Vector3[] centers, float[] x, float[] z)
        {
            for (int level = 1; level < centers.Length; level++)
            {
                Vector3 a = centers[level - 1], b = centers[level];
                Band(Offset(Ring(x[level - 1], z[level - 1], a.y, .051f), a),
                    Offset(Ring(x[level], z[level], b.y, .055f), b), Bronze);
            }
        }

        private void Handle(int side)
        {
            Vector3[] Outline(float x, float width, float low, float high, float bevel) => new[] {
                new Vector3(x,low,-width), new Vector3(x,high-bevel,-width), new Vector3(x,high,-width+bevel),
                new Vector3(x,high,width-bevel), new Vector3(x,high-bevel,width), new Vector3(x,low,width),
                new Vector3(x,low-.01f,width-bevel), new Vector3(x,low-.01f,-width+bevel) };
            float at = side * .902f;
            var outerFront = Outline(at + .098f, .389f, 1.605f, 2.025f, .060f);
            var outerBack = Outline(at - .098f, .389f, 1.605f, 2.025f, .060f);
            var innerFront = Outline(at + .098f, .214f, 1.646f, 1.888f, .035f);
            var innerBack = Outline(at - .098f, .214f, 1.646f, 1.888f, .035f);
            Band(outerFront, innerFront, Bronze, Vector3.right);
            Band(outerBack, innerBack, Bronze, Vector3.left);
            for (int i = 0; i < outerFront.Length; i++)
            {
                int j = (i + 1) % outerFront.Length;
                Vector3 normal = (outerFront[i] + outerFront[j]) * .5f - new Vector3(at + .098f, 1.80f, 0);
                Quad(Raised, outerFront[i], outerFront[j], outerBack[j], outerBack[i], normal);
                Quad(Recess, innerFront[i], innerFront[j], innerBack[j], innerBack[i], -normal);
            }
        }

        private void Mask(Vector3 normal, Vector3 across, float half, float floor, float height, float lowerDepth, float upperDepth)
        {
            Vector3 Panel(Vector2 p) => across * (p.x * half) + Vector3.up * (floor + p.y * height) +
                normal * (Mathf.LerpUnclamped(lowerDepth, upperDepth, p.y) + .013f);
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 Main(Vector2 p) => Panel(new Vector2(p.x * side, p.y));
                Ridge(Horn, Main, normal, .019f, .025f, Raised);
                Ridge(Horn, p => Main(new Vector2(p.x * .88f, .05f + p.y * .865f)), normal, .010f, .014f, Bronze);
                Ridge(Curl, Main, normal, .024f, .035f, Raised);
                var eye = new Vector2[19];
                for (int i = 0; i < eye.Length; i++)
                {
                    float angle = i * Mathf.PI / 9f;
                    eye[i] = new Vector2(.39f + Mathf.Cos(angle) * .102f, .399f + Mathf.Sin(angle) * .047f);
                }
                Ridge(eye, Main, normal, .015f, .026f, Raised);
                Ridge(new[] { new Vector2(.350f,.397f), new Vector2(.429f,.401f) }, Main, normal, .013f, .034f, Recess);
            }
            var ridge = new[] { new Vector2(0,.12f), new Vector2(-.036f,.24f), new Vector2(0,.40f),
                new Vector2(.029f,.56f), new Vector2(0,.77f), new Vector2(0,.94f) };
            Ridge(ridge, Panel, normal, .020f, .045f, Raised);
        }

        private void Ridge(Vector2[] points, System.Func<Vector2, Vector3> project, Vector3 normal, float width, float lift, int finish)
        {
            var smooth = new List<Vector3>(points.Length * 3);
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = points[Mathf.Max(0, i - 1)], b = points[i], c = points[i + 1], d = points[Mathf.Min(i + 2, points.Length - 1)];
                for (int sample = 0; sample < 3; sample++)
                {
                    float t = sample / 3f;
                    Vector2 line = .5f * ((2f * b) + (-a + c) * t + (2f * a - 5f * b + 4f * c - d) * t * t +
                        (-a + 3f * b - 3f * c + d) * t * t * t);
                    smooth.Add(project(line));
                }
            }
            smooth.Add(project(points[points.Length - 1]));
            Vector3 priorSide = Vector3.Cross(normal, smooth[1] - smooth[0]).normalized * width;
            for (int i = 1; i < smooth.Count; i++)
            {
                Vector3 a = smooth[i - 1], b = smooth[i];
                Vector3 side = Vector3.Cross(normal, smooth[Mathf.Min(i + 1, smooth.Count - 1)] - a).normalized * width;
                Vector3 peakA = a + normal * lift, peakB = b + normal * lift;
                Quad(finish, a - priorSide, b - side, peakB - side * .42f, peakA - priorSide * .42f, normal);
                Quad(finish, peakA - priorSide * .42f, peakB - side * .42f, peakB + side * .42f, peakA + priorSide * .42f, normal);
                Quad(Bronze, peakA + priorSide * .42f, peakB + side * .42f, b + side, a + priorSide, normal);
                priorSide = side;
            }
        }

        private static Vector3[] Ring(float x, float z, float y, float bevel) => new[] {
            new Vector3(-x + bevel,y,-z), new Vector3(x - bevel,y,-z), new Vector3(x,y,-z + bevel),
            new Vector3(x,y,z - bevel), new Vector3(x - bevel,y,z), new Vector3(-x + bevel,y,z),
            new Vector3(-x,y,z - bevel), new Vector3(-x,y,-z + bevel) };

        private static Vector3[] Offset(Vector3[] ring, Vector3 center)
        {
            center.y = 0;
            for (int i = 0; i < ring.Length; i++) ring[i] += center;
            return ring;
        }

        private void Band(Vector3[] a, Vector3[] b, int finish, Vector3 direction = default, bool inward = false)
        {
            Vector3 center = (a[0] + a[4]) * .5f;
            for (int i = 0; i < a.Length; i++)
            {
                int j = (i + 1) % a.Length;
                Vector3 normal = direction != Vector3.zero ? direction : (a[i] + a[j]) * .5f - center;
                Quad(finish, a[i], a[j], b[j], b[i], inward ? -normal : normal);
            }
        }

        private void Quad(int finish, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int i = vertices.Count;
            bool reverse = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0;
            vertices.Add(a); vertices.Add(reverse ? d : b); vertices.Add(c); vertices.Add(reverse ? b : d);
            triangles[finish].Add(i); triangles[finish].Add(i + 1); triangles[finish].Add(i + 2);
            triangles[finish].Add(i); triangles[finish].Add(i + 2); triangles[finish].Add(i + 3);
        }

        private static void Collision(Transform root, Vector3 position, Vector3 size)
        {
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = position;
            box.size = size;
        }

        private static Material Finish(Material template, Color color, float metallic, float smoothness)
        {
            var material = template == null ? Auditorium.MakeMaterial(color.r,color.g,color.b) : new Material(template) { color = color };
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Glossiness", smoothness);
            return material;
        }
    }
}
