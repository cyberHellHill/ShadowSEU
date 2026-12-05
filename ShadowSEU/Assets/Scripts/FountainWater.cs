using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowSEU
{
    [DefaultExecutionOrder(100)]
    public sealed class FountainWater : MonoBehaviour
    {
        private const float Surface = .55f;
        private const float WaterRadius = 11.75f;
        private const int WaterLayer = 4;
        internal const float OriginalPoolZ = -76.812f;
        private Vector3 center;
        private float footprintScale;

        private Camera source;
        private Camera reflection;
        private RenderTexture reflectedScene;
        private Material water;
        private Material sprayMaterial;
        private Mesh surfaceMesh;
        private Mesh spray;
        private readonly List<Vector3> sprayVertices = new List<Vector3>();
        private readonly List<Color> sprayOpacity = new List<Color>();
        private readonly List<int> sprayIndices = new List<int>();
        private float nextReflection;

        public void Initialize(Camera mainCamera)
        {
            source = mainCamera;
            footprintScale = CampusReconstruction.Ready ? SummerCampus.PlanScale : 1f;
            center = CampusReconstruction.Ready
                ? SummerCampus.ToWorld(new Vector3(SummerCampus.AxisX, Surface, SummerCampus.PoolZ))
                : new Vector3(0, Surface, OriginalPoolZ);
            if (CampusReconstruction.Ready)
            {
                var stonework = new GameObject("涌泉池 · 分缝石材池缘");
                stonework.transform.SetParent(transform, false);
                stonework.transform.position = center - Vector3.up * Surface;
                stonework.AddComponent<FountainStonework>().Build(footprintScale);
            }
            Shader waterShader = Resources.Load<Shader>("FountainSurface");
            Shader sprayShader = Resources.Load<Shader>("FountainSpray");
            if (waterShader == null || sprayShader == null)
                return;

            water = new Material(waterShader);
            var plane = NewWaterObject("Reflective pool");
            surfaceMesh = new Mesh { name = "Octagonal water surface" };
            const int sides = 8;
            var points = new Vector3[sides + 1];
            var triangles = new int[sides * 3];
            points[0] = center;
            for (int i = 0; i < sides; i++)
            {
                float angle = (i + .5f) * Mathf.PI * 2f / sides;
                float radius = WaterRadius * footprintScale;
                points[i + 1] = center + new Vector3(radius * Mathf.Cos(angle), 0, radius * Mathf.Sin(angle));
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = (i + 1) % sides + 1;
                triangles[i * 3 + 2] = i + 1;
            }
            surfaceMesh.vertices = points;
            surfaceMesh.triangles = triangles;
            plane.AddComponent<MeshFilter>().sharedMesh = surfaceMesh;
            plane.AddComponent<MeshRenderer>().sharedMaterial = water;

            var jets = NewWaterObject("Fountain streams and droplets");
            spray = new Mesh { name = "Animated fountain spray" };
            spray.MarkDynamic();
            jets.AddComponent<MeshFilter>().sharedMesh = spray;
            sprayMaterial = new Material(sprayShader);
            jets.AddComponent<MeshRenderer>().sharedMaterial = sprayMaterial;
            reflection = NewWaterObject("Pool reflection camera").AddComponent<Camera>();
            reflection.enabled = false;
        }

        internal static bool TryPoolLookout(Ray aim, float before, bool aimedAtMasonry, out Vector3 lookout)
        {
            lookout = Vector3.zero;
            if (!CampusReconstruction.Ready || !aimedAtMasonry && aim.direction.y >= -.001f) return false;
            float distance = aimedAtMasonry ? before : (Surface - aim.origin.y) / aim.direction.y;
            if (distance < 0 || !aimedAtMasonry && distance >= before) return false;

            Vector3 pool = SummerCampus.ToWorld(new Vector3(SummerCampus.AxisX, Surface, SummerCampus.PoolZ));
            Vector3 waterPoint = Vector3.ProjectOnPlane(aim.GetPoint(distance) - pool, Vector3.up);
            float apothem = SummerCampus.PlanScale * Mathf.Cos(Mathf.PI / 8f);
            Vector3 radial = Vector3.ProjectOnPlane(aim.origin - pool, Vector3.up).normalized;
            if (radial.sqrMagnitude < .01f) return false;
            float nearestSide = 0;
            for (int side = 0; side < 8; side++)
            {
                float angle = side * Mathf.PI / 4f;
                Vector3 normal = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                if (!aimedAtMasonry && Vector3.Dot(waterPoint, normal) > WaterRadius * apothem) return false;
                nearestSide = Mathf.Max(nearestSide, Vector3.Dot(radial, normal));
            }

            lookout = pool + radial * ((12.8f * apothem + 1.15f) / nearestSide);
            lookout.y = .10f;
            return true;
        }

        private GameObject NewWaterObject(string label)
        {
            var child = new GameObject(label) { layer = WaterLayer };
            child.transform.SetParent(transform, false);
            return child;
        }

        private void LateUpdate()
        {
            if (water == null || source == null)
                return;

            UpdateSpray(Time.time);
            if ((source.transform.position - center).sqrMagnitude > 160f * 160f)
                return;
            if (Time.unscaledTime >= nextReflection)
            {
                nextReflection = Time.unscaledTime + 1f / 30f;
                RenderReflection();
            }
        }

        private void RenderReflection()
        {
            int height = Mathf.Clamp(source.pixelHeight / 2, 240, 640);
            int width = Mathf.RoundToInt(height * source.aspect);
            if (reflectedScene == null || reflectedScene.width != width || reflectedScene.height != height)
            {
                if (reflectedScene != null) Destroy(reflectedScene);
                reflectedScene = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
                {
                    name = "Fountain planar reflection", filterMode = FilterMode.Bilinear
                };
                water.SetTexture("_Reflection", reflectedScene);
            }

            reflection.CopyFrom(source);
            reflection.enabled = false;
            reflection.targetTexture = reflectedScene;
            reflection.cullingMask &= ~(1 << WaterLayer);
            reflection.allowMSAA = false;
            var mirror = Matrix4x4.identity;
            mirror.m11 = -1f;
            mirror.m13 = Surface * 2f;
            reflection.worldToCameraMatrix = source.worldToCameraMatrix * mirror;
            Vector3 cameraPosition = source.transform.position;
            cameraPosition.y = 2f * Surface - cameraPosition.y;
            reflection.transform.position = cameraPosition;
            reflection.projectionMatrix = source.projectionMatrix;
            Vector3 point = reflection.worldToCameraMatrix.MultiplyPoint(center + Vector3.up * .018f);
            Vector3 normal = reflection.worldToCameraMatrix.MultiplyVector(Vector3.up).normalized;
            reflection.projectionMatrix = reflection.CalculateObliqueMatrix(
                new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(point, normal)));

            bool invert = GL.invertCulling;
            try
            {
                GL.invertCulling = !invert;
                reflection.Render();
            }
            finally { GL.invertCulling = invert; }
        }

        private void UpdateSpray(float time)
        {
            sprayVertices.Clear();
            sprayIndices.Clear();
            sprayOpacity.Clear();
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 2f / 8f;
                AddJet(angle, 8.1f, -4.3f, .64f, 10.8f, .09f, .034f, false, time, i);
            }

            // A strong vertical column rises above the lower fan from the central pedestal.
            AddJet(.2f, .07f, .48f, 1.02f, 24.8f, .47f, .068f, true, time, 8);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 2f / 8f;
                AddJet(angle, .12f, 3.15f, 1.02f, 16.8f, .47f, .039f, true, time, i);
            }

            spray.Clear();
            spray.SetVertices(sprayVertices);
            spray.SetTriangles(sprayIndices, 0);
            spray.SetColors(sprayOpacity);
        }

        private void AddJet(float angle, float radius, float travel, float nozzleHeight,
            float rise, float drop, float width, bool central, float time, int index)
        {
            var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            Vector3 side = Vector3.Cross(Vector3.up, radial);
            float pulse = .24f * Mathf.Sin(time * 2.3f + index * .62f);
            Vector3 Point(float t)
            {
                float offset = radius + travel * (central ? t * t : t);
                return center + radial * (offset * footprintScale) +
                    Vector3.up * (nozzleHeight - Surface + (rise + pulse) * t * (1f - t) - drop * t);
            }

            const int segments = 24;
            for (int i = 0; i < segments; i++)
            {
                float t = (float)i / segments;
                Vector3 from = Point(t);
                Vector3 to = Point((float)(i + 1) / segments);
                float halfWidth = width * (1f - .52f * t);
                Strip(from, to, side * halfWidth);
                Strip(from, to, Vector3.Cross(side, (to - from).normalized) * halfWidth);
            }
            for (int i = 0; i < 10; i++)
            {
                float t = Mathf.Repeat(time * (.71f + .035f * (i % 3)) + i * .1f + index * .31f, 1f);
                Vector3 p = Point(t) + side * (.065f * Mathf.Sin(i * 7.1f + time * 10f) * t);
                Vector3 direction = (Point(t + .006f) - Point(t)).normalized;
                Strip(p, p + direction * (.07f + .06f * t), side * (.015f + .008f * t));
            }
            AddImpact(Point(1), time * 1.4f + index * .61f);
        }

        private void AddImpact(Vector3 landing, float phase)
        {
            float age = Mathf.Repeat(phase, 1f);
            float radius = Mathf.Lerp(.035f, .30f, age);
            float opacity = (1f - age) * .40f;
            Vector3 center = new Vector3(landing.x, Surface + .009f, landing.z);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f, b = a + Mathf.PI / 6f;
                var from = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var to = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                AddPatch(center + from * radius, center + to * radius,
                    center + to * (radius + .022f), center + from * (radius + .022f), opacity);
            }
        }

        private void Strip(Vector3 from, Vector3 to, Vector3 halfWidth)
        {
            AddPatch(from - halfWidth, from + halfWidth, to + halfWidth, to - halfWidth, 1f);
        }

        private void AddPatch(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float opacity)
        {
            int i = sprayVertices.Count;
            sprayVertices.Add(a);
            sprayVertices.Add(b);
            sprayVertices.Add(c);
            sprayVertices.Add(d);
            var color = new Color(1, 1, 1, opacity);
            for (int j = 0; j < 4; j++) sprayOpacity.Add(color);
            sprayIndices.Add(i);
            sprayIndices.Add(i + 1);
            sprayIndices.Add(i + 2);
            sprayIndices.Add(i);
            sprayIndices.Add(i + 2);
            sprayIndices.Add(i + 3);
        }

        private void OnDestroy()
        {
            if (reflectedScene != null) Destroy(reflectedScene);
            if (surfaceMesh != null) Destroy(surfaceMesh);
            if (spray != null) Destroy(spray);
            if (water != null) Destroy(water);
            if (sprayMaterial != null) Destroy(sprayMaterial);
        }
    }
}
