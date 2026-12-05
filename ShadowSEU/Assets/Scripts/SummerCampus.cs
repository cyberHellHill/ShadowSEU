using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowSEU
{
    internal sealed partial class SummerCampus
    {
        // The plaza keeps its dimensions. The campus south of the pool uses a shorter north-south layout.
        internal const float PlanScale = .80f;
        internal const float AvenueDepthScale = .66f;
        internal const float HallFrontZ = -23f;
        internal const float AxisX = -2.4f;
        internal const float GateZ = -282f;
        internal const float PoolZ = -72f;
        internal const float GateLetterY = 6.78f;
        internal const float GateLetterZ = GateZ - 1.253f;
        internal const float GateLetterSpacing = 1.96f;
        internal static readonly Vector3 GateDimensions = new Vector3(1.18f, 1.12f, 1.10f);
        internal static readonly Vector3 GateStart = new Vector3(AxisX, .12f, GateZ - 22.5f);
        internal static readonly Vector3 AvenueStart = new Vector3(AxisX, .12f, -177f);
        internal static readonly Vector3 GardenStart = new Vector3(42f, .12f, -192.5f);
        internal static readonly Vector3 FrontEngineeringStart = new Vector3(119f, .12f, -232f);

        private const float PoolWorldZ = HallFrontZ + (PoolZ - HallFrontZ) * PlanScale;

        internal static float ToWorldZ(float z) => PoolWorldZ + (z - PoolZ) * AvenueDepthScale;

        internal static Vector3 ToWorld(Vector3 site) => new Vector3(site.x * PlanScale, site.y, ToWorldZ(site.z));

        internal static Vector3 ToPlan(Vector3 world) => new Vector3(world.x / PlanScale, world.y,
            PoolZ + (world.z - PoolWorldZ) / AvenueDepthScale);

        internal static Vector3 PreserveFootprint(Vector3 dimensions) => new Vector3(dimensions.x / PlanScale,
            dimensions.y, dimensions.z / AvenueDepthScale);

        internal static void PreservePlazaDepth(Transform section)
        {
            var pivot = new Vector3(0, 0, PoolZ);
            foreach (Transform child in section) child.localPosition -= pivot;
            section.localPosition = pivot;
            section.localScale = new Vector3(1, 1, PlanScale / AvenueDepthScale);
        }

        private static float PlazaPlantingZ(float z) => PoolZ + (z - PoolZ) * PlanScale / AvenueDepthScale;

        private readonly Transform root;
        private readonly List<Material> materials;
        private readonly List<Mesh> meshes;
        private Material asphalt, paving, grass, kerb;

        internal SummerCampus(Transform root, List<Material> materials, List<Mesh> meshes)
        {
            this.root = root;
            this.materials = materials;
            this.meshes = meshes;
        }

        internal void Build()
        {
            asphalt = Surface(.29f, .30f, .30f);
            paving = Surface(.52f, .50f, .46f);
            grass = Surface(.22f, .32f, .17f);
            kerb = Surface(.61f, .61f, .56f);
            BuildStreetNetwork();
            BuildSouthGate();
            BuildEastCampus();
            BuildPlaneTrees();
            BuildMemorial();
        }

        private void BuildStreetNetwork()
        {
            var streets = Section("四牌楼 · 校园道路与中轴");
            Block(streets, "Eastern campus ground", new Vector3(168.5f, -.20f, -134), new Vector3(31, .30f, 370), grass, true);
            Road(streets, "四牌楼街", -113, -287, 165, -317, 10.5f, asphalt);
            Road(streets, "成贤街", 158, -314, 172, -133, 8f, asphalt);
            Road(streets, "成贤街北段", 172, -133, 172, -60, 8f, asphalt);
            Road(streets, "South Gate street sidewalk", -44, -289.6f, 45, -297.4f, 3.6f, paving, .070f);
            Road(streets, "南门车道", AxisX, -302, AxisX, -267, 10.4f, asphalt);
            BuildCentralAvenue(streets);
            Road(streets, "South cross street", -95, -270.5f, 99, -274.5f, 5.4f, asphalt);
            Road(streets, "West campus connector", AxisX, -214.5f, -87, -211, 5.3f, asphalt);
            Road(streets, "中山院北侧道路 · 前工院南侧道路", AxisX, -233.4f, 162, -236.5f, 5.7f, asphalt);
            Road(streets, "中大院南侧道路", AxisX, -134.2f, 104, -136.3f, 5.7f, asphalt);
            Road(streets, "前工院西侧南北道路", 98.7f, -236, 101.7f, -77.3f, 6f, asphalt);
            Road(streets, "群贤路", 12, -77, 173, -78.2f, 6.6f, asphalt);
            Road(streets, "逸夫建筑馆南侧道路", 101, -138, 170, -140, 5.5f, asphalt);
            Road(streets, "东门通道", 142, -229, 166, -229, 5.2f, asphalt);
            Road(streets, "樱花教室南侧步道", 100, -221, 144, -222.5f, 2.6f, paving);
            Road(streets, "四块草坪之间的横路", AxisX, -191.3f, 100, -193.5f, 5.8f, asphalt);
            Road(streets, "四块草坪之间的纵路", 53.4f, -234.7f, 53.8f, -135.3f, 5.8f, asphalt);

            var ring = Section("涌泉池 · 八角环路");
            Vector3[] corners = new Vector3[8];
            for (int i = 0; i < corners.Length; i++)
            {
                float angle = (i + .5f) * Mathf.PI / 4f;
                corners[i] = new Vector3(AxisX + Mathf.Cos(angle) * 15.3f, 0, PoolZ + Mathf.Sin(angle) * 15.3f);
            }
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 a = corners[i], b = corners[(i + 1) % corners.Length];
                Road(ring, "Ring paving", a.x, a.z, b.x, b.z, 4.1f, paving);
            }
            Road(ring, "礼堂前广场步道", AxisX, -58.2f, 0, -29.5f, 9.2f, paving);
            Road(ring, "西侧广场步道", -16.5f, -68, -36, -43, 4.8f, paving);
            Road(ring, "东侧广场步道", 11.4f, -68, 34, -43, 4.8f, paving);
            PreservePlazaDepth(ring);

            var lawns = Section("中大院南侧四块草坪");
            foreach (var rect in new[] { new Vector4(6, 48.5f, -187, -139), new Vector4(59, 94.7f, -188.7f, -140.5f),
                new Vector4(6, 47.5f, -229.8f, -196.5f), new Vector4(58.8f, 93.7f, -230.5f, -198) })
                Block(lawns, "Lawn panel", new Vector3((rect.x+rect.y)*.5f, -.008f, (rect.z+rect.w)*.5f),
                    new Vector3(rect.y-rect.x, .08f, rect.w-rect.z), grass, true);
            Road(lawns, "Corner path NW", 47, -192.3f, 53.7f, -186.1f, 2.6f, paving, .075f);
            Road(lawns, "Corner path NE", 53.7f, -186.1f, 60.2f, -192.7f, 2.6f, paving, .075f);
            Road(lawns, "Corner path SE", 60.2f, -192.7f, 53.6f, -199f, 2.6f, paving, .075f);
            Road(lawns, "Corner path SW", 53.6f, -199f, 47, -192.3f, 2.6f, paving, .075f);
            AddDing(lawns, 53.7f, -192.5f);
        }

        private void AddDing(Transform lawns, float x, float z)
        {
            var stone = Surface(.51f, .50f, .45f);
            var baseStone = Surface(.26f, .27f, .24f);
            for (int step = 0; step < 3; step++)
            {
                float height = .15f * (step + 1);
                Block(lawns, "鼎台石阶", new Vector3(x, .05f + height * .5f, z),
                    new Vector3(6.0f - step * .55f, height, 4.6f - step * .52f), stone, true);
            }
            Block(lawns, "百年鼎石座", new Vector3(x, .68f, z), new Vector3(2.69f, .36f, 1.77f), baseStone, true);
            Block(lawns, "百年鼎石座顶缘", new Vector3(x, .866f, z), new Vector3(2.73f, .034f, 1.81f), stone);
            var ding = new GameObject("百年鼎 · 铜铸方鼎").transform;
            ding.SetParent(lawns, false);
            ding.localPosition = new Vector3(x, .88f, z);
            ding.localScale = PreserveFootprint(Vector3.one);
            CampusBronzeDing.Build(ding, meshes, materials);
        }

        private void BuildPlaneTrees()
        {
            var avenue = Section("中央大道法国梧桐");
            var trees = new CampusPlaneTrees(avenue, meshes, materials);
            for (int side = -1; side <= 1; side += 2)
            {
                float[] row = side < 0 ? WestTrees : EastTrees;
                for (int i = 0; i < row.Length; i++)
                    trees.Plane(AxisX + side * TreeOffset, row[i], i + (side > 0 ? 7 : 0), -side, true);
            }
            trees.Plane(AxisX - 14f, PlazaPlantingZ(-69), 4, 0, false);
            trees.Plane(AxisX + 16f, PlazaPlantingZ(-60), 7, 0, false);
            trees.Plane(AxisX + 18f, PlazaPlantingZ(-84), 6, 0, false);
            trees.Plane(AxisX - 17f, PlazaPlantingZ(-88), 5, 0, false);
            trees.Plane(AxisX - 15.6f, GateZ - 9f, 2, 0, true);
            trees.Plane(AxisX + 16.1f, GateZ - 10.35f, 4, 0, true);
            foreach (float z in new[] { -225f, -208f, -178f, -151f })
            {
                trees.Plane(48.5f, z, (int)-z, 0, true, .78f);
                trees.Plane(94.3f, z - 2, (int)-z + 3, 0, true, .81f);
            }
            foreach (int x in new[] { 26, 39, 70, 85 })
                trees.Plane(x, -237.6f, x, 0, false, .41f);
            // The five cherry trees outside the south classrooms are in summer leaf.
            for (int i = 0; i < 5; i++)
                trees.Cherry(108f + i * 5.7f, -215f - i % 2 * 2.6f, i);
        }

        private Transform Section(string name)
        {
            var section = new GameObject(name).transform;
            section.SetParent(root, false);
            return section;
        }

        private Material Surface(float r, float g, float b)
        {
            var shader = Resources.Load<Shader>("FacadeSurface");
            var material = shader != null && shader.isSupported ? new Material(shader) { color = new Color(r,g,b) } : Auditorium.MakeMaterial(r,g,b);
            materials.Add(material);
            return material;
        }

        private static void Road(Transform parent, string name, float ax, float az, float bx, float bz, float width,
            Material surface, float top = .055f)
        {
            var direction = new Vector3(bx - ax, 0, bz - az);
            var road = Block(parent, name, new Vector3((ax + bx) * .5f, top - .045f, (az + bz) * .5f),
                new Vector3(width, .09f, direction.magnitude + width * .45f), surface, true);
            road.localRotation = Quaternion.LookRotation(direction);
            road.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Transform Block(Transform parent, string name, Vector3 position, Vector3 size, Material surface, bool solid = false)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = size;
            block.GetComponent<MeshRenderer>().sharedMaterial = surface;
            block.GetComponent<Collider>().enabled = solid;
            return block.transform;
        }
    }
}
