using System.Collections.Generic;
using UnityEngine;

namespace ShadowSEU
{
    // Fine surface meshes sit just above the imported masonry. Its walkable collision remains in place.
    internal sealed class FountainStonework : MonoBehaviour
    {
        private Mesh mesh;
        private Material[] finishes;

        internal void Build(float scale)
        {
            var shader = Resources.Load<Shader>("FacadeSurface");
            if (shader == null || !shader.isSupported) return;
            var points = new List<Vector3>();
            var indices = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            const float capInside = 11.69f, capOutside = 12.78f;
            for (int side = 0; side < 8; side++)
            {
                Vector3 outward = Edge(side, 1, .5f, 0, 1).normalized;
                for (int course = 0; course < 7; course++)
                {
                    float start = course / 7f, end = (course + 1) / 7f;
                    float a = start + (course == 0 ? .0005f : .0012f);
                    float b = end - (course == 6 ? .0005f : .0012f);
                    int tone = (side * 3 + course * 2 + course / 3) % 3;
                    Vector3 P(float radius, float t, float y) => Edge(side, radius, t, y, scale);

                    // A continuous mortar bed prevents open cracks at grazing angles.
                    Quad(points, indices[3], P(capInside, start, .843f), P(capInside, end, .843f),
                        P(capOutside - .035f, end, .843f), P(capOutside - .035f, start, .843f), Vector3.up);
                    Quad(points, indices[tone], P(capInside + .037f, a, .868f), P(capInside + .037f, b, .868f),
                        P(capOutside - .049f, b, .868f), P(capOutside - .049f, a, .868f), Vector3.up);
                    Quad(points, indices[tone], P(capOutside - .049f, a, .868f), P(capOutside - .049f, b, .868f),
                        P(capOutside, b, .822f), P(capOutside, a, .822f), Vector3.up + outward);
                    Quad(points, indices[tone], P(capInside, a, .822f), P(capInside, b, .822f),
                        P(capInside + .037f, b, .868f), P(capInside + .037f, a, .868f), Vector3.up - outward);
                    Quad(points, indices[tone], P(capInside, a, .825f), P(capInside + .037f, a, .868f),
                        P(capOutside - .049f, a, .868f), P(capOutside, a, .822f), P(1, 0, 0) - P(1, 1, 0));
                    Quad(points, indices[tone], P(capInside, b, .825f), P(capInside + .037f, b, .868f),
                        P(capOutside - .049f, b, .868f), P(capOutside, b, .822f), P(1, 1, 0) - P(1, 0, 0));

                    if (course > 0)
                    {
                        float joint = start - .049f + .005f * (side % 3 - 1);
                        Quad(points, indices[4], P(12.656f, joint - .0008f, .227f), P(12.656f, joint + .0008f, .227f),
                            P(12.656f, joint + .0008f, .716f), P(12.656f, joint - .0008f, .716f), outward);
                    }
                }
            }

            finishes = new[] { Finish(shader, .63f, .61f, .56f), Finish(shader, .68f, .65f, .59f),
                Finish(shader, .65f, .63f, .58f), Finish(shader, .37f, .36f, .33f), Finish(shader, .47f, .44f, .39f) };
            mesh = new Mesh { name = "Yongquan fitted sandstone coping", subMeshCount = indices.Length };
            mesh.SetVertices(points);
            for (int i = 0; i < indices.Length; i++) mesh.SetTriangles(indices[i], i);
            mesh.RecalculateNormals();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterials = finishes;
        }

        private static Vector3 Edge(int side, float radius, float t, float height, float scale)
        {
            float a = (side - .5f) * Mathf.PI * .25f, b = a + Mathf.PI * .25f;
            Vector3 first = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Vector3 last = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
            return Vector3.Lerp(first, last, t) * (radius * scale) + Vector3.up * height;
        }

        private static void Quad(List<Vector3> vertices, List<int> indices, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
        {
            int i = vertices.Count;
            bool reverse = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0;
            vertices.Add(a); vertices.Add(reverse ? d : b); vertices.Add(c); vertices.Add(reverse ? b : d);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i); indices.Add(i + 2); indices.Add(i + 3);
        }

        private static Material Finish(Shader shader, float r, float g, float b) =>
            new Material(shader) { color = new Color(r, g, b) };

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (finishes != null)
                foreach (var material in finishes) Destroy(material);
        }
    }
}
