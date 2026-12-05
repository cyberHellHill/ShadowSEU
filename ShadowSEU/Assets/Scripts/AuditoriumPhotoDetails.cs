using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowSEU
{
    // Dimensions are estimated from the recorded views and fitted to the existing hall.
    internal sealed partial class AuditoriumPhotoDetails
    {
        private const float Floor = 1.1741f;
        private const float StageTop = 1.808f;
        private const float StairX = 10.72f;
        private const string StageDeck = "Stage walking surface";
        private const string StageFront = "Curved stage edge";
        internal static readonly Vector3 StageInspectionPoint = new Vector3(0, StageTop, 12.65f);
        internal static readonly Vector3 EntranceLanding = new Vector3(0, 1.222f, -25.5f);
        internal static bool IsStageSurface(Collider surface) => surface.name == StageDeck || surface.name == StageFront;

        internal static bool TryStageWaypoint(Vector3 from, Vector3 to, out Vector3 waypoint)
        {
            waypoint = default;
            bool leavingStage = OnStage(from);
            if (leavingStage == OnStage(to)) return false;

            // Enter and leave along the actual side stairs. A small lateral shift in the search grid
            // must not decide whether the companion sees a way past the tall front riser.
            float side = from.x != 0 ? Mathf.Sign(from.x) : to.x < 0 ? -1 : 1;
            var bottom = new Vector3(side * StairX, Floor, 8.8f);
            var landing = new Vector3(side * StairX, StageTop, 11.65f);
            Vector3 approach = leavingStage ? landing : bottom;
            Vector3 gap = from - approach;
            waypoint = Mathf.Abs(gap.y) < .22f && gap.x * gap.x + gap.z * gap.z < .40f * .40f
                ? leavingStage ? bottom : landing
                : approach;
            return true;
        }

        private static bool OnStage(Vector3 point) => Mathf.Abs(point.x) < 12f &&
            Mathf.Abs(point.y - StageTop) < .11f && point.z > 10.35f && point.z < 21.7f;
        private readonly Transform root;
        private readonly List<Mesh> meshes;
        private readonly List<Material> materials;
        private readonly Dictionary<string, Surface> surfaces = new Dictionary<string, Surface>();

        internal AuditoriumPhotoDetails(Transform root, List<Mesh> meshes, List<Material> materials)
        {
            this.root = root;
            this.meshes = meshes;
            this.materials = materials;
        }

        internal void Build(Shader shader)
        {
            AddSurface("Ivory plaster", new Color(.76f, .72f, .61f), glow: .12f);
            AddSurface("Ivory relief", new Color(.88f, .84f, .73f), glow: .16f);
            AddSurface("Stage timber", new Color(.32f, .205f, .131f), 1f);
            AddSurface("Dark timber", new Color(.15f, .093f, .066f), 1f);
            AddSurface("Stage masking", new Color(.045f, .043f, .040f), 2f);
            AddSurface("Screen frame", new Color(.025f, .025f, .024f));
            AddSurface("Projection fabric", new Color(.67f, .65f, .59f), glow: .16f);
            AddSurface("Acoustic grille", new Color(.24f, .21f, .16f), 2f);
            AddSurface("Stone aisle", new Color(.385f, .403f, .393f));
            AddSurface("Aisle grilles", new Color(.22f, .23f, .21f));
            AddSurface("Warm cove diffuser", new Color(1f, .76f, .45f), glow: .68f);
            AddSurface("Ceiling panel lens", new Color(.82f, .90f, .97f), glow: .85f);
            AddSurface("Lantern glazing", new Color(.115f, .15f, .157f), glow: .12f);
            AddSurface("Daylight occlusion", Color.black);

            BuildStage();
            BuildAisle();
            BuildGallery();
            BuildLantern();
            BuildEntrance();
            // The inherited cutaway shell leaks directional sunlight into the stage.
            Box("Daylight occlusion", 0, 14.84f, -.68f, 38.2f, .16f, 45.9f);

            foreach (var entry in surfaces)
            {
                var surface = entry.Value;
                var mesh = new Mesh { name = entry.Key };
                mesh.SetVertices(surface.Vertices);
                mesh.SetTriangles(surface.Indices, 0);
                mesh.RecalculateNormals();
                meshes.Add(mesh);
                var material = surface.Color.a < 1 ? GlazingMaterial(mesh, surface.Color) : null;
                if (material == null)
                {
                    var color = surface.Color;
                    color.a = 1f;
                    material = new Material(shader) { color = color };
                    material.SetFloat("_Finish", surface.Finish);
                    material.SetFloat("_Glow", surface.Glow);
                }
                material.name = entry.Key;
                materials.Add(material);
                var node = new GameObject(entry.Key);
                node.transform.SetParent(root, false);
                node.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = node.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                if (entry.Key == "Daylight occlusion")
                    renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                else if (surface.Glow > .5f || surface.Color.a < 1)
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            BuildGalleryDoors(shader);
        }

        private void BuildStage()
        {
            const float width = 24f;
            const float back = 21.7f;
            Vector3 PreviousEdge(int i, float y)
            {
                float x = Mathf.Lerp(-width * .5f, width * .5f, i / 24f);
                return new Vector3(x, y, 10.35f + .9f * Mathf.Pow(x / (width * .5f), 2));
            }

            var stage = surfaces["Stage timber"];
            for (int i = 0; i < 24; i++)
            {
                Vector3 left = PreviousEdge(i, StageTop), right = PreviousEdge(i + 1, StageTop);
                stage.Quad(left, new Vector3(left.x, StageTop, back), new Vector3(right.x, StageTop, back), right);
                stage.Quad(new Vector3(left.x, Floor, left.z), left, right, new Vector3(right.x, Floor, right.z));
            }
            Collision(StageDeck, new Vector3(0, (Floor + StageTop) * .5f, 16.475f),
                new Vector3(width, StageTop - Floor, 10.45f));
            for (int i = -5; i <= 5; i++)
            {
                float x = i * 2f;
                float front = 10.35f + .9f * Mathf.Pow((Mathf.Abs(x) + 1) / 12f, 2);
                Collision(StageFront, new Vector3(x, (Floor + StageTop) * .5f, (front + 11.25f) * .5f),
                    new Vector3(2f, StageTop - Floor, 11.25f - front + .015f));
            }

            Box("Stage masking", 0, 7.35f, 17.65f, 17.08f, 11.1f, .27f);
            Box("Stage masking", 0, 11.97f, 15.32f, 16.45f, 1.70f, .22f);
            Box("Stage masking", 0, 10.95f, 16.07f, 16.40f, .45f, .22f);
            Screen(0, 6.53f, 17.43f, 12.65f, 5.03f, .095f);
            Box("Dark timber", -5.92f, StageTop + .48f, 13.42f, .77f, .96f, .56f);
            Box("Stage timber", -5.92f, StageTop + .95f, 13.42f, .91f, .14f, .68f);
            Box("Stage timber", -5.92f, StageTop + .075f, 13.42f, .88f, .15f, .66f);
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 2.58f;
                Box("Acoustic grille", x, Floor + .31f, 10.332f + .9f * Mathf.Pow(x / 12f, 2), .93f, .24f, .11f,
                    Mathf.Atan(.0125f * x) * Mathf.Rad2Deg);
            }

            foreach (float side in new[] { -1f, 1f })
            {
                for (int step = 0; step < 4; step++)
                {
                    float riser = (StageTop - Floor) * (step + 1) / 4f;
                    float z = 9.52f + step * .44f;
                    Box("Stage timber", side * StairX, Floor + riser * .5f, z, 2.36f, riser, .54f);
                    Collision("Stage side stair", new Vector3(side * StairX, Floor + riser * .5f, z), new Vector3(2.36f, riser, .54f));
                    Box("Ivory plaster", side * StairX, Floor + riser - .014f, z - .253f, 2.34f, .025f, .027f);
                }

                Box("Stage masking", side * 7.86f, 6.65f, 15.52f, .92f, 9.73f, .25f);
                for (int fold = 0; fold < 5; fold++)
                    Box("Stage masking", side * (7.34f + fold * .18f), 6.64f, 15.36f, .13f, 9.7f, .21f);

                for (int trim = 0; trim < 4; trim++)
                    Box(trim % 2 == 0 ? "Ivory relief" : "Ivory plaster", side * (8.17f + trim * .22f),
                        7.2f, 14.29f - trim * .065f, .37f, 10.78f + trim * .18f, .62f);
                Box("Ivory plaster", side * 12.14f, 7.22f, 14.48f, 6.75f, 10.9f, .62f);
                for (int rib = 0; rib < 5; rib++)
                {
                    float x = side * (9.61f + rib * .94f);
                    Flute(x, 3.45f, 12.82f, 14.18f, .93f, .31f);
                    if (rib == 0)
                    {
                        for (int tier = 0; tier < 4; tier++)
                            Box("Acoustic grille", x, 4.53f + tier * 2.1f, 13.85f, .53f, 1.12f, .035f);
                    }
                }
                Screen(side * 12.04f, 6.46f, 13.44f, 4.98f, 2.86f, .065f);
                Box("Warm cove diffuser", side * 9.18f, 6.9f, 14.03f, .055f, 9.95f, .038f);
            }
            for (int trim = 0; trim < 4; trim++)
                Box(trim % 2 == 0 ? "Ivory plaster" : "Ivory relief", 0, 12.57f + trim * .19f,
                    14.22f - trim * .065f, 17.1f + trim * .43f, .22f, .62f);
        }

        private void BuildAisle()
        {
            Box("Stone aisle", 0, Floor + .006f, -2.84f, 1.66f, .012f, 25.04f);
            foreach (float side in new[] { -1f, 1f })
                Box("Aisle grilles", side * .80f, Floor + .013f, -2.84f, .045f, .005f, 25.03f);
            for (int i = 0; i < 5; i++)
            {
                float z = -13.65f + i * 4.69f;
                Box("Aisle grilles", 0, Floor + .014f, z, .97f, .006f, .48f);
                for (int slot = -8; slot <= 8; slot++)
                    Box("Screen frame", slot * .05f, Floor + .018f, z, .015f, .003f, .38f);
            }
        }

        private void BuildGallery()
        {
            foreach (float level in new[] { 7.078f, 11.14f })
            {
                bool lower = level < 8;
                float edge = lower ? 11.35f : 12.60f;
                float rearRail = lower ? -12.4f : -15f;
                float front = 10.4f;
                float start = lower ? -12.38f : -12.35f;

                foreach (float side in new[] { -1f, 1f })
                {
                    Box("Ivory relief", side * (edge - .15f), level - .12f, (start + front) * .5f, .19f, .115f, front - start);
                    Box("Ivory plaster", side * (edge - .20f), level - .22f, (start + front) * .5f, .13f, .09f, front - start);
                    Box("Warm cove diffuser", side * (edge - .14f), level + .015f, (start + front) * .5f, .052f, .047f, front - start);
                    for (int bay = 0; bay < 4; bay++)
                    {
                        float z = -10.45f + bay * 5.7f;
                        Box("Screen frame", side * (edge + .98f), level - .314f, z, .66f, .06f, .68f);
                        Box("Ceiling panel lens", side * (edge + .98f), level - .35f, z, .54f, .045f, .56f);
                    }
                }

                Box("Ivory relief", 0, level - .12f, rearRail + .15f, 2 * edge, .115f, .19f);
                Box("Ivory plaster", 0, level - .22f, rearRail + .19f, 2 * edge, .09f, .13f);
                Box("Warm cove diffuser", 0, level + .015f, rearRail + .14f, 2 * edge, .047f, .052f);
                for (int bay = -3; bay <= 3; bay++)
                {
                    Box("Screen frame", bay * 3.28f, level - .315f, rearRail - 1.51f, .73f, .06f, .72f);
                    Box("Ceiling panel lens", bay * 3.28f, level - .351f, rearRail - 1.51f, .61f, .045f, .60f);
                }
            }
        }

        private void BuildLantern()
        {
            const float y = 28.41f;
            var center = new Vector3(0, y, -4.498f);
            Vector3 Ring(int corner, float scale)
            {
                float a = (corner + .5f) * Mathf.PI / 4f;
                return center + new Vector3(Mathf.Cos(a) * 3.2956f * scale, 0, Mathf.Sin(a) * 3.7022f * scale);
            }

            for (int i = 0; i < 8; i++)
            {
                var a = Ring(i, 1f);
                var b = Ring(i + 1, 1f);
                var panel = surfaces["Lantern glazing"];
                panel.Triangle(center, a, b);
                LanternBar(a, b, .09f);
                LanternBar(Ring(i, .70f), Ring(i + 1, .70f), .053f);
                LanternBar(Ring(i, .36f), Ring(i + 1, .36f), .047f);
                LanternBar(center, a, .055f);
                LanternBar(Ring(i, .36f), Vector3.Lerp(a, b, .50f), .044f);
                LanternBar(Ring(i + 1, .36f), Vector3.Lerp(a, b, .50f), .044f);
            }
        }

        private void LanternBar(Vector3 a, Vector3 b, float width)
        {
            Vector3 center = (a + b) * .5f;
            Vector3 segment = b - a;
            float yaw = Mathf.Atan2(-segment.z, segment.x) * Mathf.Rad2Deg;
            Box("Ivory relief", center.x, center.y - .055f, center.z, segment.magnitude + .04f, .06f, width, yaw);
        }

        private void Screen(float x, float y, float z, float width, float height, float border)
        {
            Box("Screen frame", x, y, z, width, height, .085f);
            Box("Projection fabric", x, y, z - .049f, width - 2 * border, height - 2 * border, .019f);
        }

        private void Flute(float x, float low, float high, float z, float width, float depth)
        {
            var surface = surfaces["Ivory relief"];
            Vector3 Point(float fraction, float y)
            {
                float angle = fraction * Mathf.PI;
                return new Vector3(x - width * .5f * Mathf.Cos(angle), y, z - depth * Mathf.Sin(angle));
            }
            for (int step = 0; step < 12; step++)
            {
                float a = step / 12f;
                float b = (step + 1) / 12f;
                surface.Quad(Point(a, low), Point(a, high), Point(b, high), Point(b, low));
            }
        }

        private void Collision(string label, Vector3 center, Vector3 size)
        {
            var node = new GameObject(label);
            node.transform.SetParent(root, false);
            node.transform.localPosition = center;
            node.AddComponent<BoxCollider>().size = size;
        }

        private void AddSurface(string name, Color color, float finish = 0, float glow = 0)
        {
            surfaces.Add(name, new Surface(color, finish, glow));
        }

        private void Box(string material, float x, float y, float z, float w, float h, float d, float yaw = 0)
        {
            var surface = surfaces[material];
            var center = new Vector3(x, y, z);
            var rotation = Quaternion.Euler(0, yaw, 0);
            Vector3 Corner(int sx, int sy, int sz) => center + rotation * new Vector3(w * sx / 2, h * sy / 2, d * sz / 2);
            var a = Corner(-1, -1, -1); var b = Corner(1, -1, -1);
            var c = Corner(1, 1, -1); var e = Corner(-1, 1, -1);
            var f = Corner(-1, -1, 1); var g = Corner(1, -1, 1);
            var j = Corner(1, 1, 1); var k = Corner(-1, 1, 1);
            surface.Quad(a, e, c, b);
            surface.Quad(b, c, j, g);
            surface.Quad(g, j, k, f);
            surface.Quad(f, k, e, a);
            surface.Quad(e, k, j, c);
            surface.Quad(f, a, b, g);
        }

        private sealed class Surface
        {
            internal readonly Color Color;
            internal readonly float Finish;
            internal readonly float Glow;
            internal readonly List<Vector3> Vertices = new List<Vector3>();
            internal readonly List<int> Indices = new List<int>();

            internal Surface(Color color, float finish, float glow)
            {
                Color = color;
                Finish = finish;
                Glow = glow;
            }

            internal void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                int first = Vertices.Count;
                Vertices.Add(a); Vertices.Add(b); Vertices.Add(c);
                Indices.Add(first); Indices.Add(first + 1); Indices.Add(first + 2);
            }

            internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int first = Vertices.Count;
                Vertices.Add(a); Vertices.Add(b); Vertices.Add(c); Vertices.Add(d);
                Indices.Add(first); Indices.Add(first + 1); Indices.Add(first + 2);
                Indices.Add(first); Indices.Add(first + 2); Indices.Add(first + 3);
            }
        }
    }

}
