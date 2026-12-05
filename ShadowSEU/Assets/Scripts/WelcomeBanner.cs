using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowSEU
{
    public sealed class WelcomeBanner : MonoBehaviour
    {
        private Mesh mesh;
        private Material material;

        public void Initialize()
        {
            var print = Resources.Load<Texture2D>("WelcomeBannerPrint");
            if (print == null)
                return;

            const int columns = 112;
            const int rows = 8;
            const float width = 24.10f;
            const float height = 1.24f;
            var vertices = new Vector3[(columns + 1) * (rows + 1)];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[columns * rows * 6];

            for (int row = 0; row <= rows; row++)
            {
                float v = row / (float)rows;
                for (int column = 0; column <= columns; column++)
                {
                    float u = column / (float)columns;
                    float ends = Mathf.Pow(Mathf.Abs(2f * u - 1f), 4);
                    float droop = -.086f * Mathf.Sin(u * Mathf.PI) * (.65f + .35f * v);
                    float edgeGather = ends * .050f * Mathf.Sin(u * 34f + v * 8f);
                    float wave = (.014f + .025f * ends) * Mathf.Sin(u * 107f + v * 4f)
                        + .014f * Mathf.Sin(u * 62f - v * 9f);
                    int point = row * (columns + 1) + column;
                    vertices[point] = new Vector3((u - .5f) * width, (v - .5f) * height + droop + edgeGather, wave);
                    uv[point] = new Vector2(u, v);

                    if (row == rows || column == columns)
                        continue;

                    int index = (row * columns + column) * 6;
                    int above = point + columns + 1;
                    triangles[index] = point;
                    triangles[index + 1] = above;
                    triangles[index + 2] = point + 1;
                    triangles[index + 3] = point + 1;
                    triangles[index + 4] = above;
                    triangles[index + 5] = above + 1;
                }
            }

            mesh = new Mesh { name = "Pleated fabric banner" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            transform.localPosition = new Vector3(0, 7.14f, -25.08f);
            material = new Material(Resources.Load<Material>("HallMaterial")) { mainTexture = print };
            material.color = Color.white;
            material.SetFloat("_Glossiness", .31f);
            GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }
    }
}
