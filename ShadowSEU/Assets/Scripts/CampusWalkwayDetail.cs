using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowSEU
{
    internal sealed class CampusWalkwayDetail
    {
        private const int TileShades = 4, CurbShade = 4, FirstLitterShade = 5;
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<int>[] batches = {
            new List<int>(), new List<int>(), new List<int>(), new List<int>(),
            new List<int>(), new List<int>(), new List<int>(), new List<int>()
        };

        internal static void Add(Transform sidewalks, List<Mesh> meshes, List<Material> materials)
        {
            var shader = Resources.Load<Shader>("FacadeSurface");
            if (shader == null || !shader.isSupported) return;
            var detail = new CampusWalkwayDetail();
            var joint = new Material(shader) { color = new Color(.375f, .371f, .347f) };
            materials.Add(joint);
            foreach (Transform strip in sidewalks)
            {
                switch (strip.name)
                {
                    case "靠车道铺装":
                    case "外侧连续行走净带":
                    case "树池间铺装":
                        detail.Pavers(strip, joint, false);
                        break;
                    case "花岗岩路缘":
                        detail.Pavers(strip, joint, true);
                        break;
                    case "人行道梧桐树池":
                        detail.LeafLitter(strip);
                        break;
                }
            }

            var mesh = new Mesh { name = "Avenue paver joints and tree-pit leaves" };
            mesh.SetVertices(detail.points);
            mesh.subMeshCount = detail.batches.Length;
            for (int i = 0; i < detail.batches.Length; i++) mesh.SetTriangles(detail.batches[i], i);
            mesh.RecalculateNormals();
            meshes.Add(mesh);
            var surface = new GameObject("中央大道 · 铺装缝与树池落叶");
            surface.transform.SetParent(sidewalks, false);
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = surface.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sharedMaterials = new[] {
                Finish(shader, .515f, .495f, .454f), Finish(shader, .535f, .511f, .466f),
                Finish(shader, .500f, .482f, .442f), Finish(shader, .523f, .503f, .461f),
                Finish(shader, .627f, .614f, .567f), Finish(shader, .31f, .30f, .14f),
                Finish(shader, .38f, .30f, .14f), Finish(shader, .52f, .42f, .20f)
            };
            materials.AddRange(renderer.sharedMaterials);
        }

        private void Pavers(Transform strip, Material joint, bool curb)
        {
            Vector3 size = strip.localScale, center = strip.localPosition;
            float minX = center.x - size.x * .5f, maxX = center.x + size.x * .5f;
            float minZ = center.z - size.z * .5f, maxZ = center.z + size.z * .5f;
            float y = center.y + size.y * .5f + .0018f;
            float width = .52f / SummerCampus.PlanScale;
            float length = (curb ? .92f : .68f) / SummerCampus.AvenueDepthScale;
            float gap = .0065f;
            strip.GetComponent<MeshRenderer>().sharedMaterial = joint;
            int firstRow = Mathf.FloorToInt(minZ / length);
            int lastRow = Mathf.CeilToInt(maxZ / length);
            for (int row = firstRow; row < lastRow; row++)
            {
                float south = Mathf.Max(row * length, minZ) + gap, north = Mathf.Min((row + 1) * length, maxZ) - gap;
                if (north - south < .022f) continue;
                if (curb)
                {
                    Tile(minX, maxX, south, north, y, CurbShade);
                    continue;
                }
                float offset = (row & 1) * .5f * width;
                int firstTile = Mathf.FloorToInt((minX - offset) / width);
                int lastTile = Mathf.CeilToInt((maxX - offset) / width);
                for (int col = firstTile; col < lastTile; col++)
                {
                    float west = Mathf.Max(col * width + offset, minX) + gap;
                    float east = Mathf.Min((col + 1) * width + offset, maxX) - gap;
                    if (east - west < .022f) continue;
                    int shade = (row * 17 ^ col * 29 ^ (row >> 2)) & (TileShades - 1);
                    Tile(west, east, south, north, y, shade);
                }
            }
        }

        private void Tile(float west, float east, float south, float north, float y, int shade)
        {
            int first = points.Count;
            points.Add(new Vector3(west, y, south)); points.Add(new Vector3(west, y, north));
            points.Add(new Vector3(east, y, north)); points.Add(new Vector3(east, y, south));
            Triangle(shade, first, first + 1, first + 2);
            Triangle(shade, first, first + 2, first + 3);
        }

        private void LeafLitter(Transform pit)
        {
            var soil = pit.Find("树池土面");
            if (soil == null) return;
            Vector3 center = pit.localPosition + soil.localPosition;
            Vector3 size = soil.localScale;
            var random = new System.Random(Mathf.RoundToInt(center.z * 53f + center.x * 101f));
            for (int i = 0; i < 21; i++)
            {
                float x = ((float)random.NextDouble() - .5f) * (size.x - .24f);
                float z = ((float)random.NextDouble() - .5f) * (size.z - .28f);
                if (x * x + z * z < .94f) continue;
                var at = new Vector3(center.x + x, center.y + size.y * .5f + .008f, center.z + z);
                float length = .071f + (float)random.NextDouble() * .095f;
                float angle = (float)random.NextDouble() * Mathf.PI * 2;
                Vector3 longAxis = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * length;
                Vector3 wing = Vector3.Cross(longAxis, Vector3.up) * .53f;
                int first = points.Count;
                points.Add(at + Vector3.up * .013f);
                points.Add(at - longAxis * .66f);
                points.Add(at - wing * .83f - longAxis * .13f);
                points.Add(at - wing * .46f + longAxis * .47f);
                points.Add(at + longAxis * .64f);
                points.Add(at + wing * .53f + longAxis * .36f);
                points.Add(at + wing * .86f - longAxis * .19f);
                int tone = FirstLitterShade + random.Next(3);
                for (int corner = 1; corner <= 6; corner++)
                    Triangle(tone, first, first + corner % 6 + 1, first + corner);
            }
        }

        private void Triangle(int shade, int a, int b, int c)
        {
            batches[shade].Add(a); batches[shade].Add(b); batches[shade].Add(c);
        }

        private static Material Finish(Shader shader, float r, float g, float b) =>
            new Material(shader) { color = new Color(r, g, b) };
    }
}
