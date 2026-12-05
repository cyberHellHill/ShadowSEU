using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowSEU
{
    internal sealed partial class SummerCampus
    {
        internal const float AvenueStartZ = -269f;
        internal const float AvenueEndZ = -91.2f;
        internal const float AvenueWidth = 17f;
        private const float WalkInner = AvenueWidth*.5f + .10f;
        private const float WalkOuter = WalkInner + 6.85f;
        private const float TreeOffset = WalkInner + 2.65f;
        private const float TreePitHalfWidth = 1.58f;
        private const float TreePitHalfLength = 2.28f;
        private const float WalkTop = .096f;

        private static readonly Vector2[] AvenueBlocks = {
            new Vector2(-269f,-237.8f), new Vector2(-229.2f,-219.0f),
            new Vector2(-210.0f,-196.0f), new Vector2(-187.0f,-139.3f),
            new Vector2(-129.2f,-89.5f)
        };

        private static readonly float[] WestTrees = { -264f,-252f,-241.5f,-224.5f,-205.1f,
            -183f,-171f,-157f,-143.4f,-121.3f,-108.1f,-94f };
        private static readonly float[] EastTrees = { -263.2f,-251f,-241.4f,-224.6f,-203.8f,
            -182.4f,-169.9f,-155.7f,-143f,-122.4f,-107.1f,-93.4f };

        private void BuildCentralAvenue(Transform streets)
        {
            var avenue = new GameObject("中央大道 · 车行道与步行道").transform;
            avenue.SetParent(streets, false);
            Road(avenue, "中央大道", AxisX, AvenueStartZ, AxisX, AvenueEndZ, AvenueWidth, asphalt);
            BuildRoadMarkings(avenue);
            var sidewalks = new GameObject("中央大道两侧人行道").transform;
            sidewalks.SetParent(avenue, false);
            var lamps = new GameObject("中央大道人行道路灯").transform;
            lamps.SetParent(avenue, false);
            var soil = Surface(.32f, .25f, .18f);
            var pole = Surface(.50f, .53f, .51f);
            var housing = Surface(.28f, .31f, .29f);
            var lens = Surface(.80f, .81f, .72f);
            if (lens.HasProperty("_Leaf")) lens.SetFloat("_Leaf", .16f);

            for (int side = -1; side <= 1; side += 2)
            {
                var row = side < 0 ? WestTrees : EastTrees;
                Road(avenue, "南门人行道接入", AxisX + side * 8.9f, GateZ + 2.4f, AxisX + side * 11.95f,
                    AvenueStartZ + .8f, 3.8f, paving, .076f);
                for (int id = 0; id < AvenueBlocks.Length; id++)
                {
                    var block = AvenueBlocks[id];
                    if (id > 0)
                        WalkStrip(sidewalks, "交叉口步行衔接", side, WalkInner, WalkOuter,
                            AvenueBlocks[id-1].y, block.x, asphalt, .047f);
                    WalkStrip(sidewalks, "花岗岩路缘", side, WalkInner-.11f, WalkInner+.13f, block.x, block.y, kerb, .119f);
                    WalkStrip(sidewalks, "靠车道铺装", side, WalkInner, TreeOffset-TreePitHalfWidth, block.x, block.y, paving, WalkTop);
                    WalkStrip(sidewalks, "外侧连续行走净带", side, TreeOffset+TreePitHalfWidth, WalkOuter, block.x, block.y, paving, WalkTop);

                    float pavedFrom = block.x;
                    for (int i = 0; i < row.Length; i++)
                    {
                        float z = row[i];
                        if (z <= block.x || z >= block.y) continue;
                        float first = z - TreePitHalfLength, last = z + TreePitHalfLength;
                        WalkStrip(sidewalks, "树池间铺装", side, TreeOffset-TreePitHalfWidth, TreeOffset+TreePitHalfWidth,
                            pavedFrom, first, paving, WalkTop);
                        BuildTreePit(sidewalks, side, z, soil);
                        pavedFrom = last;
                        if (i + 1 >= row.Length || row[i+1] > block.y || (i % 2 == 0) != (side < 0)) continue;
                        float lampZ = (z + row[i+1]) * .5f;
                        BuildAvenueLamp(lamps, side, lampZ, pole, housing, lens);
                    }
                    WalkStrip(sidewalks, "树池间铺装", side, TreeOffset-TreePitHalfWidth, TreeOffset+TreePitHalfWidth,
                        pavedFrom, block.y, paving, WalkTop);
                }
            }
            CampusWalkwayDetail.Add(sidewalks, meshes, materials);
        }

        private void BuildRoadMarkings(Transform avenue)
        {
            var markings = new GameObject("中央大道交通标线").transform;
            markings.SetParent(avenue, false);
            var white = Surface(.78f, .79f, .74f);
            foreach (var block in AvenueBlocks)
            {
                for (float z = block.x + 3.5f; z < block.y - 2f; z += 9.2f)
                    Mark(markings, "白色中心虚线", AxisX, z, .17f, 3.5f, white);
                foreach (int side in new[] {-1,1})
                    Mark(markings, "车道边缘实线", AxisX + side * (AvenueWidth*.5f-.46f),
                        (block.x+block.y)*.5f, .15f, block.y-block.x-.40f, white);
            }
            foreach (float z in new[] { -234f, -192f, -134.5f })
                for (int line = -9; line <= 9; line++)
                    Mark(markings, "人行横道", AxisX + line*.85f, z, .49f, 3.5f, white);
        }

        private static void Mark(Transform road, string name, float x, float z, float width, float length, Material color)
        {
            var mark = Block(road, name, new Vector3(x,.061f,z),new Vector3(width,.006f,length),color);
            mark.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private void BuildTreePit(Transform sidewalks, int side, float z, Material soil)
        {
            var pit = new GameObject("人行道梧桐树池").transform;
            pit.SetParent(sidewalks, false);
            float center = AxisX + side * TreeOffset;
            pit.localPosition = new Vector3(center, 0, z);
            Block(pit, "树池土面", new Vector3(0, .035f, 0),
                new Vector3(TreePitHalfWidth*2, .07f, TreePitHalfLength*2), soil, true);
            foreach (float edge in new[] { -1f, 1f })
            {
                Block(pit, "树池围边", new Vector3(edge*(TreePitHalfWidth-.051f), .101f, 0),
                    new Vector3(.10f,.049f,TreePitHalfLength*2),kerb,true);
                Block(pit, "树池围边", new Vector3(0,.101f,edge*(TreePitHalfLength-.063f)),
                    new Vector3(TreePitHalfWidth*2-.19f,.049f,.125f),kerb,true);
            }
        }

        private static void WalkStrip(Transform parent, string name, int side, float inner, float outer,
            float first, float last, Material material, float top)
        {
            if (last <= first) return;
            var strip = Block(parent, name, new Vector3(AxisX + side * (inner+outer)*.5f,top-.055f,(first+last)*.5f),
                new Vector3(outer-inner,.11f,last-first),material,true);
            strip.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void BuildAvenueLamp(Transform parent, int side, float z, Material pole, Material housing, Material lens)
        {
            var lamp = new GameObject("中央大道弯臂路灯").transform;
            lamp.SetParent(parent,false);
            lamp.localPosition = new Vector3(AxisX + side*(WalkInner+.60f),WalkTop,z);
            lamp.localScale = PreserveFootprint(Vector3.one);
            LampTube(lamp, "路灯底座", Vector3.zero, Vector3.up*.25f, .25f, housing, true);
            LampTube(lamp, "路灯杆", Vector3.up*.21f, Vector3.up*4.45f, .115f, pole, true);
            var elbow = new Vector3(-side*.18f,4.92f,0);
            var bend = new Vector3(-side*.56f,5.19f,0);
            var reach = new Vector3(-side*1.02f,5.22f,0);
            LampTube(lamp, "弯臂下段", Vector3.up*4.43f, elbow, .082f, pole);
            LampTube(lamp, "弯臂中段", elbow, bend, .077f, pole);
            LampTube(lamp, "车道上方灯臂", bend, reach, .071f, pole);
            Block(lamp,"灯头",reach+new Vector3(-side*.145f,-.026f,0),new Vector3(.53f,.115f,.257f),housing);
            Block(lamp,"灯罩",reach+new Vector3(-side*.153f,-.083f,0),new Vector3(.40f,.036f,.196f),lens);
        }

        private static void LampTube(Transform parent, string name, Vector3 start, Vector3 end, float diameter,
            Material material, bool solid = false)
        {
            var tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Vector3 direction = end - start;
            tube.name = name;
            tube.transform.SetParent(parent,false);
            tube.transform.localPosition = (start + end) * .5f;
            tube.transform.localRotation = Quaternion.FromToRotation(Vector3.up,direction.normalized);
            tube.transform.localScale = new Vector3(diameter,direction.magnitude*.5f,diameter);
            tube.GetComponent<MeshRenderer>().sharedMaterial = material;
            tube.GetComponent<Collider>().enabled = solid;
        }
    }
}
