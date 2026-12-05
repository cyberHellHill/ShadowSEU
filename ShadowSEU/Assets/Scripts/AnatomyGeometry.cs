using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowSEU
{
    // Closed surfaces retain a coherent silhouette even when the light is low.
    internal static class AnatomyGeometry
    {
        internal static Mesh Shirt() => Profile("Sweatshirt",
            new[] { .995f,1.015f,1.075f,1.17f,1.29f,1.39f,1.455f,1.475f },
            new[] { .155f,.159f,.146f,.145f,.178f,.197f,.178f,.053f },
            new[] { .105f,.109f,.101f,.107f,.127f,.113f,.090f,.046f },
            new[] { .105f,.109f,.101f,.102f,.111f,.104f,.082f,.046f });

        internal static Mesh Pelvis() => Profile("Trouser waist and hips",
            new[] { .815f,.855f,.91f,.97f,1.035f },
            new[] { .105f,.140f,.158f,.155f,.146f },
            new[] { .079f,.100f,.105f,.101f,.096f },
            new[] { .086f,.110f,.119f,.109f,.096f });

        internal static Mesh Head() => Profile("Jaw, cheeks and cranium",
            new[] { 1.548f,1.562f,1.59f,1.625f,1.66f,1.70f,1.74f,1.77f,1.787f },
            new[] { .023f,.047f,.065f,.076f,.081f,.082f,.076f,.054f,.008f },
            new[] { .047f,.067f,.082f,.088f,.085f,.080f,.066f,.045f,.008f },
            new[] { .032f,.047f,.068f,.085f,.094f,.097f,.088f,.062f,.008f });

        internal static Mesh Neck() => Profile("Neck and collar connection",
            new[] { 1.437f,1.47f,1.515f,1.555f,1.587f },
            new[] { .063f,.055f,.047f,.046f,.049f },
            new[] { .047f,.047f,.045f,.043f,.041f },
            new[] { .054f,.052f,.047f,.046f,.050f });

        internal static Mesh Hair() => Profile("Close cut hair silhouette",
            new[] { 1.708f,1.74f,1.77f,1.79f },
            new[] { .0835f,.078f,.056f,.009f },
            new[] { .077f,.068f,.047f,.009f },
            new[] { .098f,.090f,.064f,.009f });

        private static Mesh Profile(string name, float[] height, float[] width, float[] front, float[] back)
        {
            const int count = 32;
            var vertices = new Vector3[height.Length * count + 2];
            var triangles = TubeIndices(height.Length, count, false);
            for (int ring = 0; ring < height.Length; ring++)
                for (int j = 0; j < count; j++)
                {
                    float a = j * Mathf.PI * 2 / count, z = Mathf.Sin(a);
                    vertices[ring * count + j] = new Vector3(Mathf.Cos(a) * width[ring], height[ring],
                        z * (z >= 0 ? front[ring] : back[ring]));
                }
            vertices[vertices.Length - 2] = new Vector3(0, height[0], 0);
            vertices[vertices.Length - 1] = new Vector3(0, height[height.Length - 1], 0);
            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }

        internal static Mesh Shoe()
        {
            const int count = 32;
            float[] height = { -.5f,-.35f,.06f,.31f,.48f };
            float[] width = { .92f,1,1,.82f,.55f };
            float[] length = { 1,1,.96f,.74f,.45f };
            float[] center = { 0,0,-.015f,-.09f,-.19f };
            var vertices = new Vector3[height.Length * count + 2];
            for (int ring = 0; ring < height.Length; ring++)
                for (int j = 0; j < count; j++)
                {
                    float a = j * Mathf.PI * 2 / count, z = Mathf.Sin(a);
                    vertices[ring * count + j] = new Vector3(Mathf.Cos(a) * (.44f + .06f * z) * width[ring],
                        height[ring], z * .5f * length[ring] + center[ring]);
                }
            vertices[vertices.Length-2] = new Vector3(0,height[0],center[0]);
            vertices[vertices.Length-1] = new Vector3(0,height[height.Length-1],center[center.Length-1]);
            var mesh = new Mesh { name = "Flat sole, rounded toe and ankle opening", vertices = vertices,
                triangles = TubeIndices(height.Length, count, false) };
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }

        internal static int[] TubeIndices(int rings, int count, bool downward)
        {
            var triangles = new int[(rings - 1) * count * 6 + count * 6];
            int k = 0;
            for (int ring = 0; ring < rings - 1; ring++) for (int j = 0; j < count; j++)
            {
                int i = ring * count + j, next = ring * count + (j + 1) % count;
                triangles[k++] = i; triangles[k++] = i + count; triangles[k++] = next;
                triangles[k++] = next; triangles[k++] = i + count; triangles[k++] = next + count;
            }
            for (int j = 0; j < count; j++)
            {
                int next = (j + 1) % count, last = (rings - 1) * count;
                triangles[k++] = rings * count; triangles[k++] = j; triangles[k++] = next;
                triangles[k++] = rings * count + 1; triangles[k++] = last + next; triangles[k++] = last + j;
            }
            if (downward) for (int i = 0; i < triangles.Length; i += 3)
            { int swap = triangles[i+1]; triangles[i+1] = triangles[i+2]; triangles[i+2] = swap; }
            return triangles;
        }
    }

    // One deforming tube spans both bones; the knee/elbow has no open ends or
    // separate joint sphere. Arrays and triangle topology persist between poses.
    internal sealed class AnatomicalLimb
    {
        private const int Radial = 20;
        private static readonly float[] Along = { -.09f,-.05f,0,.08f,.2f,.34f,.44f,.49f,.5f,.51f,.57f,.66f,.76f,.86f,.94f,1,1.045f };
        private static readonly float[] LegWidth = { .065f,.08f,.087f,.087f,.082f,.071f,.060f,.056f,.056f,.056f,.058f,.065f,.063f,.052f,.042f,.036f,.031f };
        private static readonly float[] ArmWidth = { .020f,.052f,.066f,.065f,.061f,.050f,.043f,.042f,.042f,.042f,.043f,.045f,.041f,.034f,.029f,.025f,.023f };
        private readonly Vector3[] vertices = new Vector3[Along.Length * Radial + 2];
        private readonly bool arm;
        internal Mesh Mesh { get; }

        internal AnatomicalLimb(Transform parent, string name, Material material, bool shadowsOnly, bool arm)
        {
            this.arm = arm;
            var node = new GameObject(name + " continuous surface");
            node.transform.SetParent(parent, false);
            Mesh = new Mesh { name = name + " closed deforming fabric" };
            Mesh.MarkDynamic(); Mesh.vertices = vertices;
            Mesh.triangles = AnatomyGeometry.TubeIndices(Along.Length, Radial, true);
            node.AddComponent<MeshFilter>().sharedMesh = Mesh;
            var renderer = node.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.receiveShadows = true;
            renderer.shadowCastingMode = shadowsOnly ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        internal void Pose(Vector3 start, Vector3 joint, Vector3 end)
        {
            Vector3 upper = (joint - start).normalized, lower = (end - joint).normalized;
            for (int ring = 0; ring < Along.Length; ring++)
            {
                float t = Along[ring];
                Vector3 center = t <= .5f ? Vector3.LerpUnclamped(start, joint, t * 2) :
                    Vector3.LerpUnclamped(joint, end, (t - .5f) * 2);
                Vector3 tangent = Vector3.Slerp(upper, lower, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.38f,.62f,t))).normalized;
                Vector3 right = Vector3.Cross(Vector3.forward, tangent).normalized;
                if (right.sqrMagnitude < .1f) right = Vector3.Cross(Vector3.right, tangent).normalized;
                Vector3 forward = Vector3.Cross(tangent, right).normalized;
                float radius = arm ? ArmWidth[ring] : LegWidth[ring];
                for (int j = 0; j < Radial; j++)
                {
                    float angle = j * Mathf.PI * 2 / Radial;
                    vertices[ring * Radial + j] = center + right * (Mathf.Cos(angle) * radius) +
                        forward * (Mathf.Sin(angle) * radius * (arm ? 1.04f : 1.10f));
                }
                if (ring == 0) vertices[vertices.Length-2] = center;
                if (ring == Along.Length-1) vertices[vertices.Length-1] = center;
            }
            Mesh.vertices = vertices; Mesh.RecalculateNormals(); Mesh.RecalculateBounds();
        }
    }
}
