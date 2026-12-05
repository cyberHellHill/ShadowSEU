using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowSEU
{
    public sealed class Auditorium : MonoBehaviour
    {
        public const float HalfWidth = 11f;
        public const float Front = -12f;
        public const float Back = 12.4f;

        private Material floor;
        private Material wall;
        private Material trim;
        private Material wood;
        private Material fabric;
        private Material brass;

        public GameObject Exterior { get; private set; }

        public bool TryCreateImported()
        {
            var model = Resources.Load<GameObject>("Models/SSEUAuditorium");
            if (model == null || model.GetComponentInChildren<MeshFilter>() == null)
                return false;

            var instance = Instantiate(model, transform);
            instance.name = "SSEU Auditorium";
            foreach (var mesh in instance.GetComponentsInChildren<MeshFilter>())
            {
                if (mesh.sharedMesh == null || mesh.name == "庭院树木")
                    continue;

                mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
            }
            AddTreeTrunkColliders(instance.transform);
            var facadeShader = Resources.Load<Shader>("FacadeSurface");
            var interiorShader = Resources.Load<Shader>("InteriorSurface");
            var surfaces = new Dictionary<(Material, Shader, float), Material>();
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
            {
                bool exterior = IsExterior(renderer.name);
                renderer.shadowCastingMode = renderer.name == "南广场" || renderer.name == "木地板"
                    ? ShadowCastingMode.Off : ShadowCastingMode.On;
                var shader = exterior ? facadeShader : interiorShader;
                if (shader == null || !shader.isSupported)
                    continue;

                var slots = renderer.sharedMaterials;
                bool expandedGeometry = renderer.name == "环岛公路" || renderer.name == "八角涌泉池"
                    || renderer.name == "木质回廊" || renderer.name == "环廊与门洞"
                    || renderer.name == "双侧楼梯与二楼楼座" || renderer.name == "花瓶与陈设"
                    || renderer.name == "办公室与会议室家具" || renderer.name == "二楼连通平台";
                for (int i = 0; i < slots.Length; i++)
                {
                    var original = slots[i];
                    if (original == null || !original.HasProperty("_Color"))
                        continue;

                    Color color = original.color;
                    if (expandedGeometry && original.name.Length >= 6)
                    {
                        string hex = original.name.Substring(original.name.Length - 6);
                        if (ColorUtility.TryParseHtmlString("#" + hex, out Color authored))
                            color = authored;
                    }
                    float finish = renderer.name == "庭院树木" ? 3f : 0f;
                    float glow = 0f;
                    if (!exterior)
                    {
                        if ((renderer.name == "座席与过道" || renderer.name == "双侧楼梯与二楼楼座") &&
                            color.r > color.g * 1.8f && color.b > color.g * .78f)
                            finish = 2f;
                        else if (renderer.name == "木质回廊" || renderer.name == "木地板" ||
                                 color.r > color.b * 1.4f)
                            finish = 1f;
                        if (original.name.Contains("FFB953") || original.name.Contains("F4EBCC"))
                            glow = .82f;
                        if (original.name.Contains("A40928"))
                            glow = .70f;
                    }
                    var key = (original, shader, finish);
                    if (!surfaces.TryGetValue(key, out var material))
                    {
                        material = new Material(shader) { color = color };
                        if (!exterior)
                        {
                            material.SetFloat("_Finish", finish);
                            material.SetFloat("_Glow", glow);
                        }
                        if (exterior && finish == 3f)
                        {
                            material.SetFloat("_Cull", 0);
                            if (original.color.g > original.color.r * 1.03f)
                                material.SetFloat("_Leaf", .22f);
                        }
                        surfaces.Add(key, material);
                    }
                    slots[i] = material;
                }
                renderer.sharedMaterials = slots;
            }
            gameObject.AddComponent<CampusReconstruction>().Initialize(instance.transform);
            return true;
        }

        private static void AddTreeTrunkColliders(Transform parent)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                for (int i = 0; i < 6; i++)
                    AddTrunk(parent, side * (8.9f + (i % 2) * 1.6f), -25f - i * 4.8f, .83f + (i % 3) * .15f,
                        i >= 2 ? side * (31.5f - (8.9f + (i % 2) * 1.6f) * 1.54f) : 0f);
                for (int i = 0; i < 3; i++)
                    AddTrunk(parent, side * (14.2f + i * 3.9f), -15f + i * 9.2f, .91f + (i % 2) * .13f);
                for (int i = 0; i < 9; i++)
                    AddTrunk(parent, side * (4.67f + (i % 3) * .1f),
                        -53.2f - i * 5.65f + (side > 0 ? .76f : 0), 1.02f + (i % 4) * .07f,
                        i <= 1 ? side * 18.7f : 0f);
            }
        }

        private static void AddTrunk(Transform parent, float x, float z, float scale, float offsetX = 0f)
        {
            var trunk = new GameObject("Plane tree trunk collision");
            trunk.transform.SetParent(parent, false);
            trunk.transform.localPosition = new Vector3(x * 1.54f + offsetX, 0, z * 1.73f);
            var collider = trunk.AddComponent<CapsuleCollider>();
            collider.height = 5.8f * scale;
            collider.center = Vector3.up * (collider.height * .5f);
            collider.radius = .46f * scale;
        }

        private static bool IsExterior(string meshName)
        {
            return meshName == "南广场" || meshName == "南门台阶" || meshName == "南立面与柱廊"
                || meshName == "屋顶与铜绿穹顶" || meshName == "庭院树木"
                || meshName == "环岛公路" || meshName == "八角涌泉池";
        }

        public void Create()
        {
            floor = MakeMaterial(0.56f, 0.39f, 0.26f);
            wall = MakeMaterial(0.73f, 0.49f, 0.36f);
            trim = MakeMaterial(0.91f, 0.78f, 0.59f);
            wood = MakeMaterial(0.28f, 0.16f, 0.12f);
            fabric = MakeMaterial(0.37f, 0.11f, 0.13f);
            brass = MakeMaterial(0.77f, 0.58f, 0.29f);

            Block("Auditorium floor", 0, -0.28f, 0, 23, 0.55f, 27, floor);
            Block("Center aisle", 0, 0.01f, -1, 2.5f, 0.02f, 21, trim);
            Block("Stage riser", 0, 0.48f, 9.72f, 19.7f, 0.96f, 6.2f, wood);
            for (int step = 0; step < 3; step++)
            {
                float height = 0.24f * (step + 1);
                Block("Stage step", 0, height / 2, 5.9f + step * 0.29f, 4.8f, height, 0.36f, wood);
            }

            Block("Rear wall", 0, 3.1f, 13, 23, 6.2f, 0.65f, wall);
            Block("Stage surround", 0, 3.55f, 12.55f, 12.6f, 4.95f, 0.32f, trim);
            Block("Main curtain", 0, 3.45f, 12.28f, 11.5f, 4.5f, 0.35f, fabric);
            for (int fold = -6; fold <= 6; fold++)
                Block("Curtain fold", fold * 0.85f, 3.45f, 12.06f, 0.22f, 4.5f, 0.27f, fabric);

            foreach (int side in new[] { -1, 1 })
            {
                float x = side * HalfWidth;
                Block("Side wall base", x, 0.63f, 0, 0.46f, 1.26f, 26, wall);
                for (int bay = 0; bay < 5; bay++)
                {
                    float z = -9.7f + bay * 4.55f;
                    Block("Window pier", x, 2.25f, z, 0.62f, 4.5f, 0.68f, wall);
                    Block("Pier cap", x, 4.56f, z, 0.85f, 0.22f, 0.92f, trim);
                    Block("Window mullion", x, 2.67f, z + 2.05f, 0.16f, 2.7f, 0.14f, brass);
                }

                Block("Entry wing", side * 7.7f, 0.72f, -12.6f, 6.6f, 1.44f, 0.45f, wall);
                for (int row = 0; row < 6; row++)
                {
                    float z = -8f + row * 2.08f;
                    for (int seat = 0; seat < 5; seat++)
                    {
                        float seatX = side * (2.6f + seat * 1.32f);
                        Block("Seat", seatX, 0.28f, z, 0.84f, 0.56f, 0.62f, wood);
                        Block("Seat back", seatX, 0.67f, z - 0.3f, 0.89f, 0.83f, 0.16f, fabric);
                    }
                }
            }

            CreateExterior();
        }

        private void CreateExterior()
        {
            Exterior = new GameObject("Auditorium facade and dome");
            Exterior.transform.SetParent(transform, false);
            var stone = MakeMaterial(0.77f, 0.75f, 0.69f);
            var copper = MakeMaterial(0.24f, 0.48f, 0.39f);
            var recess = MakeMaterial(0.20f, 0.19f, 0.17f);
            var facade = Exterior.transform;

            Block("Auditorium mass", 0, 3.4f, 0, 23f, 6.8f, 26.5f, stone, facade);
            Block("Facade plinth", 0, 0.18f, -14.2f, 20, 0.36f, 2.9f, stone, facade);
            Block("Portico entablature", 0, 5.45f, -14.15f, 16.6f, 0.7f, 2.9f, trim, facade);
            foreach (float x in new[] { -6.2f, -2.15f, 2.15f, 6.2f })
            {
                Block("Column base", x, 0.46f, -15.08f, 1.2f, 0.22f, 1.2f, trim, facade);
                Solid("Portico column", PrimitiveType.Cylinder, new Vector3(x, 2.8f, -15.08f),
                    new Vector3(0.83f, 2.26f, 0.83f), stone, facade);
                Block("Column capital", x, 5.03f, -15.08f, 1.22f, 0.26f, 1.22f, trim, facade);
            }

            foreach (float x in new[] { -4.1f, 0f, 4.1f })
                Block("South entrance", x, 1.65f, -13.3f, 2.05f, 2.6f, 0.16f, recess, facade);

            var pediment = new GameObject("Triangular pediment");
            pediment.transform.SetParent(facade, false);
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(-8.3f, 5.8f, -15.55f),
                    new Vector3(8.3f, 5.8f, -15.55f), new Vector3(0, 8.65f, -15.55f) },
                triangles = new[] { 0, 2, 1 }
            };
            mesh.RecalculateNormals();
            pediment.AddComponent<MeshFilter>().sharedMesh = mesh;
            pediment.AddComponent<MeshRenderer>().sharedMaterial = stone;

            Solid("Dome drum", PrimitiveType.Cylinder, new Vector3(0, 7.6f, 2.3f),
                new Vector3(13.7f, 1.5f, 13.7f), stone, facade);
            Solid("Patinated copper dome", PrimitiveType.Sphere, new Vector3(0, 8.65f, 2.3f),
                new Vector3(13.1f, 8.1f, 13.1f), copper, facade);
            Block("Forecourt", 0, -0.25f, -10, 45, 0.38f, 43, MakeMaterial(0.39f, 0.43f, 0.34f), facade);
            Exterior.SetActive(false);
        }

        public static Material MakeMaterial(float r, float g, float b)
        {
            var material = new Material(Resources.Load<Material>("HallMaterial"));
            material.color = new Color(r, g, b);
            material.SetFloat("_Glossiness", 0.12f);
            return material;
        }

        private void Block(string label, float x, float y, float z,
            float width, float height, float depth, Material material, Transform parent = null)
        {
            var block = Solid(label, PrimitiveType.Cube, new Vector3(x, y, z),
                new Vector3(width, height, depth), material, parent == null ? transform : parent);
            block.GetComponent<Collider>().enabled = parent == null &&
                (label == "Auditorium floor" || label == "Stage riser" || label == "Stage step" ||
                 label == "Seat" || label == "Seat back");
        }

        private static GameObject Solid(string label, PrimitiveType type, Vector3 position, Vector3 scale,
            Material material, Transform parent)
        {
            var solid = GameObject.CreatePrimitive(type);
            solid.name = label;
            solid.transform.SetParent(parent, false);
            solid.transform.localPosition = position;
            solid.transform.localScale = scale;
            var renderer = solid.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            solid.GetComponent<Collider>().enabled = false;
            return solid;
        }
    }
}
