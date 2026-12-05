using System.Collections.Generic;
using UnityEngine;

namespace ShadowSEU
{
    internal static class CharacterDetails
    {
        internal static Mesh Collar(int side)
        {
            return CreateMesh("Folded collar", new[] {
                new Vector3(side * .032f, 1.472f, .066f), new Vector3(side * .082f, 1.449f, .099f),
                new Vector3(side * .070f, 1.398f, .119f), new Vector3(side * .016f, 1.424f, .120f),
            }, side > 0 ? new[] {0, 2, 1, 0, 3, 2} : new[] {0, 1, 2, 0, 2, 3});
        }

        internal static Mesh Fringe(bool companion)
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            float sweep = companion ? 1 : -1;
            for (int i = 0; i < 7; i++)
            {
                float x = (i - 3) * .021f;
                float arc = 1 - Mathf.Abs(i - 3) / 4f;
                var origin = new Vector3(x * .67f, 1.774f + arc * .038f, .009f + arc * .011f);
                var crest = new Vector3(x + sweep * .010f, 1.759f + arc * .026f, .078f + arc * .024f);
                var bend = new Vector3(x + sweep * .012f, 1.728f + arc * .013f, .121f - Mathf.Abs(x) * .40f);
                var tip = new Vector3(x + sweep * (.021f + arc * .011f), 1.688f + (i % 3) * .010f,
                    .128f - Mathf.Abs(x) * .41f);
                AddLock(points, triangles, origin, crest, bend, tip);
            }
            return CreateMesh("Swept strands", points.ToArray(), triangles.ToArray());
        }

        private static void AddLock(List<Vector3> points, List<int> triangles,
            Vector3 origin, Vector3 crest, Vector3 bend, Vector3 tip)
        {
            const int ring = 10;
            int start = points.Count;
            Vector3[] centers = { origin, crest, bend, tip };
            float[] width = { .008f, .021f, .018f, .001f };
            float[] depth = { .008f, .018f, .014f, .001f };
            for (int i = 0; i < centers.Length; i++)
                for (int j = 0; j < ring; j++)
                {
                    float angle = j * Mathf.PI * 2 / ring;
                    points.Add(centers[i] + new Vector3(Mathf.Cos(angle) * width[i], 0, Mathf.Sin(angle) * depth[i]));
                }
            points.Add(origin);
            points.Add(tip);
            foreach (int index in AnatomyGeometry.TubeIndices(centers.Length, ring, true)) triangles.Add(start + index);
        }

        private static Mesh CreateMesh(string name, Vector3[] points, int[] triangles)
        {
            var mesh = new Mesh { name = name, vertices = points, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
