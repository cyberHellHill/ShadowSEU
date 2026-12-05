using UnityEngine;

namespace ShadowSEU
{
    internal sealed partial class SummerCampus
    {
        private void BuildSouthGate()
        {
            var gate = Section("四牌楼南大门");
            var stone = Surface(.77f, .71f, .58f);
            var moulding = Surface(.80f, .75f, .64f);
            var baseStone = Surface(.59f, .55f, .47f);
            var incision = Surface(.63f, .58f, .47f);
            var plaque = Surface(.20f, .25f, .27f);
            var iron = Surface(.17f, .18f, .16f);
            var red = Surface(.62f, .06f, .06f);

            foreach (float offset in new[] { -6.55f, -3.13f, 3.13f, 6.55f })
            {
                float x = AxisX + offset;
                Block(gate, "Gate pier", new Vector3(x, 3.18f, GateZ), new Vector3(1.03f, 5.08f, 1.81f), stone, true);
                Block(gate, "Pier pedestal", new Vector3(x, .32f, GateZ), new Vector3(1.23f, .64f, 1.98f), baseStone, true);
                Block(gate, "Pier cap", new Vector3(x, 5.77f, GateZ), new Vector3(1.24f, .24f, 1.99f), moulding);
                Block(gate, "Pier cap band", new Vector3(x, 5.61f, GateZ), new Vector3(1.13f, .075f, 1.9f), stone);
                foreach (float sign in new[] { -1f, 1f })
                {
                    for (int i = -3; i <= 3; i++)
                    {
                        Block(gate, "Pier fluting", new Vector3(x + i * .108f, 3.12f, GateZ + sign * .908f),
                            new Vector3(.019f, 4.67f, .012f), incision);
                        Block(gate, "Pier fluting", new Vector3(x + sign * .518f, 3.12f, GateZ + i * .208f),
                            new Vector3(.012f, 4.67f, .019f), incision);
                    }
                }
            }

            Block(gate, "Lintel", new Vector3(AxisX, 5.98f, GateZ), new Vector3(14.21f, .23f, 2.17f), moulding, true);
            Block(gate, "Stone frieze", new Vector3(AxisX, 6.78f, GateZ), new Vector3(14.23f, 1.43f, 2.36f), stone, true);
            Block(gate, "Upper cornice band", new Vector3(AxisX, 7.49f, GateZ), new Vector3(14.43f, .12f, 2.48f), incision);
            Block(gate, "Projected cornice", new Vector3(AxisX, 7.66f, GateZ), new Vector3(14.68f, .23f, 2.67f), moulding);
            Block(gate, "Upper cap", new Vector3(AxisX, 7.79f, GateZ), new Vector3(14.62f, .095f, 2.57f), stone);
            Block(gate, "Raised central cap", new Vector3(AxisX, 7.94f, GateZ + .11f), new Vector3(5.3f, .21f, 1.6f), moulding);
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float y in new[] { 6.31f, 7.19f })
                    Block(gate, "Frieze mortar joint", new Vector3(AxisX, y, GateZ + side * 1.182f), new Vector3(14.16f, .016f, .006f), incision);
                for (int i = 0; i < 6; i++)
                    Block(gate, "Frieze masonry joint", new Vector3(AxisX + (i - 2.5f) * 2.15f, 7.30f, GateZ + side * 1.182f),
                        new Vector3(.014f, .21f, .006f), incision);
            }
            for (int i = 0; i < 4; i++)
                Block(gate, "Blue-grey inscribed plaque", new Vector3(AxisX + (i - 1.5f) * GateLetterSpacing, GateLetterY, GateZ - 1.193f),
                    new Vector3(.82f, .98f, .032f), plaque);

            foreach (float side in new[] { -1f, 1f })
            {
                float x = AxisX + side * 14.2f;
                Block(gate, "Stone side wall", new Vector3(x, 1.55f, GateZ + .25f), new Vector3(14.5f, 3.1f, .70f), stone, true);
                Block(gate, "Stone wall cope", new Vector3(x, 3.10f, GateZ + .25f), new Vector3(14.55f, .16f, .91f), moulding);
                for (int course = 1; course < 6; course++)
                    Block(gate, "Side wall horizontal joint", new Vector3(x, course * .51f, GateZ - .103f), new Vector3(14.45f, .018f, .016f), incision);
                Road(gate, "Side gate paving", AxisX + side * 4.84f, GateZ - 13.5f, AxisX + side * 4.84f, GateZ + 8.4f, 3.2f, paving, .067f);

                // The open wrought-iron leaves sit alongside the masonry, clear of each passage.
                foreach (float offset in new[] { 2.53f, 3.76f, 5.93f })
                {
                    float ironX = AxisX + side * offset;
                    for (int bar = 0; bar < 8; bar++)
                        Block(gate, "Open iron gate upright", new Vector3(ironX, 1.12f, GateZ + .88f - bar * .18f),
                            new Vector3(.036f, 2.08f, .04f), iron);
                    foreach (float y in new[] { .31f, 1.93f })
                        Block(gate, "Open iron gate rail", new Vector3(ironX, y, GateZ + .25f), new Vector3(.047f, .045f, 1.35f), iron);
                }
            }
            Block(gate, "Flagpole", new Vector3(AxisX, 8.91f, GateZ + .27f), new Vector3(.035f, 1.76f, .035f), iron);
            Block(gate, "Red flag", new Vector3(AxisX + .41f, 9.47f, GateZ + .27f), new Vector3(.80f, .49f, .022f), red);

            var center = new Vector3(AxisX, 0, GateZ);
            foreach (Transform part in gate) part.localPosition -= center;
            gate.localPosition = center;
            gate.localScale = PreserveFootprint(GateDimensions);
        }

        private void BuildEastCampus()
        {
            var buildings = Section("前工院 · 东侧校园街廓");
            var concrete = Surface(.64f, .62f, .54f);
            var frame = Surface(.72f, .70f, .64f);
            var charcoal = Surface(.29f, .28f, .26f);
            var glass = Surface(.26f, .36f, .38f);
            var shadowGlass = Surface(.18f, .24f, .23f);
            var roof = Surface(.32f, .30f, .28f);
            var granite = Surface(.49f, .49f, .44f);

            var frontage = new GameObject("前工院").transform;
            frontage.SetParent(buildings, false);
            Block(frontage, "Courtyard paving", new Vector3(133f, .025f, -177.1f), new Vector3(38, .09f, 29), paving, true);
            Block(frontage, "Forecourt paving", new Vector3(129.5f, .015f, -210.65f), new Vector3(45, .09f, 7.6f), paving, true);
            BuildingWing(frontage, "前工院南楼 · 樱花教室", 107, 152.5f, -207.6f, -188.8f, 6, 12, concrete, frame, glass, roof, true);
            BuildingWing(frontage, "前工院北楼", 107.7f, 154.7f, -167.4f, -147f, 6, 12, concrete, frame, glass, roof, true);
            Block(frontage, "West gallery masonry base", new Vector3(108.0f, .33f, -178.1f), new Vector3(1.2f, .66f, 25.4f), charcoal, true);
            for (int floor = 0; floor < 6; floor++)
            {
                float y = floor * 3.06f;
                Block(frontage, "West gallery deck", new Vector3(112.65f, y + .23f, -178.1f), new Vector3(8.8f, .46f, 24.4f), frame, true);
                if (floor > 0)
                {
                    Block(frontage, "West gallery inner rail", new Vector3(116.9f, y + .85f, -178.1f), new Vector3(.21f, .92f, 24.4f), granite, true);
                    Block(frontage, "West gallery outer rail", new Vector3(108.4f, y + .85f, -178.1f), new Vector3(.21f, .92f, 24.4f), granite, true);
                }
            }
            foreach (float z in new[] { -187.8f, -181.3f, -174.8f, -168.2f })
                foreach (float x in new[] { 108.4f, 116.8f })
                    Block(frontage, "West gallery pillar", new Vector3(x, 9.1f, z), new Vector3(.57f, 18.2f, .59f), frame, true);
            Block(frontage, "West gallery roof", new Vector3(112.15f, 18.45f, -178.1f), new Vector3(10.15f, .55f, 25.5f), roof);
            Block(frontage, "South entry glazing", new Vector3(123.5f, 1.6f, -207.70f), new Vector3(7.4f, 2.9f, .08f), shadowGlass);
            Block(frontage, "South entry lintel", new Vector3(123.5f, 3.34f, -208.3f), new Vector3(8.2f, .29f, 1.64f), frame);
            for (int i = 0; i < 8; i++)
            {
                float x = 111.9f + i * 4.78f;
                Block(frontage, "Pergola post", new Vector3(x, 1.26f, -210.2f), new Vector3(.19f, 2.52f, .19f), granite, true);
                Block(frontage, "Pergola crosspiece", new Vector3(x, 2.57f, -209.9f), new Vector3(.24f, .19f, 2.5f), granite);
            }
            Block(frontage, "Pergola rail", new Vector3(128.7f, 2.54f, -210.2f), new Vector3(34.4f, .25f, .21f), granite);
            Block(frontage, "East side gate pillar", new Vector3(160.9f, 1.65f, -231.7f), new Vector3(.85f, 3.3f, .9f), frame, true);
            Block(frontage, "East side gate pillar", new Vector3(160.9f, 1.65f, -226.5f), new Vector3(.85f, 3.3f, .9f), frame, true);

            BuildingWing(buildings, "逸夫建筑馆", 106.9f, 139, -121.6f, -86f, 15, 9, concrete, frame, glass, roof);
            BuildingWing(buildings, "群贤楼", 139.1f, 160.3f, -136.6f, -84.8f, 5, 5, frame, granite, glass, roof);
            BuildingWing(buildings, "五四楼", -94, -24.5f, -265, -239f, 4, 14, concrete, frame, glass, roof);
            BuildZhongshan(buildings);
            BuildSoutheast(buildings);
            BuildTeachingBridge(buildings);
        }

        private static void BuildingWing(Transform parent, string name, float west, float east, float south, float north,
            int floors, int bays, Material wall, Material trim, Material glass, Material roof, bool recessed = false)
        {
            var wing = new GameObject(name).transform;
            wing.SetParent(parent, false);
            wing.localPosition = new Vector3((east + west) * .5f, 0, (north + south) * .5f);
            float width = east - west, depth = north - south, height = floors * 3.06f + .30f;
            float rebate = recessed ? .32f : 0;
            Block(wing, "Building envelope", new Vector3(0, height * .5f, 0), new Vector3(width - rebate, height, depth - rebate), wall, true);
            Block(wing, "Roof slab", new Vector3(0, height, 0), new Vector3(width + .35f, .24f, depth + .34f), roof);
            AddWindowBands(wing, width, depth, floors, bays, wall, trim, glass, recessed);
            var sides = new GameObject("End facades").transform;
            sides.SetParent(wing, false);
            sides.localRotation = Quaternion.Euler(0, 90, 0);
            AddWindowBands(sides, depth, width, floors, Mathf.Max(2, Mathf.RoundToInt(depth / 4.2f)), wall, trim, glass, recessed);
        }

        private static void AddWindowBands(Transform wing, float width, float depth, int floors, int bays,
            Material wall, Material trim, Material glass, bool recessed)
        {
            float bayWidth = (width - 1.15f) / bays;
            foreach (float side in new[] { -1f, 1f })
            {
                float z = side * depth * .5f;
                for (int floor = 0; floor < floors; floor++)
                {
                    float y = floor * 3.06f + 1.71f;
                    if (recessed)
                        Block(wing, "Continuous masonry sill panels", new Vector3(0, y - 1.49f, z - side * .025f), new Vector3(width, 1.51f, .21f), wall);
                    Block(wing, "Horizontal sill", new Vector3(0, y - .90f, z + side * .023f), new Vector3(width, .12f, .12f), trim);
                    Block(wing, "Window band glazing", new Vector3(0, y, z + side * (recessed ? -.105f : .029f)), new Vector3(width - 1.15f, 1.60f, .075f), glass);
                }
                for (int i = 0; i <= bays; i++)
                {
                    float x = (i - bays * .5f) * bayWidth;
                    Block(wing, "Facade pier", new Vector3(x, floors * 1.53f, z + side * .068f), new Vector3(recessed ? .47f : .34f, floors * 3.06f, recessed ? .29f : .155f), trim);
                    if (i < bays)
                        Block(wing, "Slim window mullion", new Vector3(x + bayWidth * .54f, floors * 1.53f, z + side * (recessed ? -.035f : .083f)),
                            new Vector3(.055f, floors * 3.06f, .08f), trim);
                }
            }
        }
    }
}
