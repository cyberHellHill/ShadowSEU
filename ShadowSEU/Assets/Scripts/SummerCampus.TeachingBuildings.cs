using UnityEngine;

namespace ShadowSEU
{
    internal sealed partial class SummerCampus
    {
        internal const float ZhongshanEast = 94.2f;
        private const float ZhongshanEntryX = 56.2f;
        internal static Vector3 ZhongshanEntrance => ToWorld(new Vector3(ZhongshanEntryX,.10f,-235.0f));
        internal static Vector3 ZhongshanLobby => ToWorld(new Vector3(ZhongshanEntryX,.33f,-246.9f));
        internal static readonly Vector3 SoutheastSite = new Vector3(121.3f, 0, -262.8f);
        internal static Vector3 SoutheastEntrance => ToWorld(SoutheastSite)+new Vector3(0,.10f,16.9f);
        private const float SoutheastHalfWidth = 18f;
        private const float SoutheastHalfDepth = 15f;

        private void BuildZhongshan(Transform buildings)
        {
            var hall = new GameObject("中山院").transform;
            hall.SetParent(buildings, false);
            var plaster = Surface(.69f, .71f, .69f);
            var columns = Surface(.78f, .78f, .73f);
            var roof = Surface(.57f, .60f, .56f);
            var membrane = Surface(.29f, .30f, .27f);
            var glass = Surface(.29f, .37f, .44f);
            var windowFrame = Surface(.28f, .30f, .32f);
            var stone = Surface(.49f, .49f, .45f);

            ZhongshanBlock(hall, "中山院主楼", 31.7f, 84.1f, -265.0f, -239.6f, 6, 12, plaster, columns, roof, membrane, glass, windowFrame);
            ZhongshanBlock(hall, "中山院西端低翼", 19.4f, 31.7f, -263.6f, -242.2f, 5, 3, plaster, columns, roof, membrane, glass, windowFrame);
            ZhongshanBlock(hall, "中山院东端低翼", 84.1f, ZhongshanEast, -263.7f, -242.3f, 5, 2, plaster, columns, roof, membrane, glass, windowFrame);
            Block(hall, "Roof access enclosure", new Vector3(66.3f, 19.0f, -251.3f), new Vector3(5.7f,.90f,4.4f), plaster);

            const float entryX = ZhongshanEntryX;
            Block(hall, "中山院北入口铺地", new Vector3(entryX,.05f,-235.8f), new Vector3(13,.10f,6.8f), paving, true);
            for (int step = 0; step < 3; step++)
            {
                float height = .11f * (step + 1);
                Block(hall, "Entry tread", new Vector3(entryX,height*.5f,-238.6f-step*.20f),
                    new Vector3(10.2f-step*.46f,height,1.35f-step*.26f), stone, true);
            }
            Block(hall,"Entrance glazing header",new Vector3(entryX,2.97f,-239.51f),new Vector3(9.8f,.32f,.13f),windowFrame);
            foreach(int side in new[]{-1,1})
            {
                Block(hall,"Door sidelight frame",new Vector3(entryX+side*3.70f,1.64f,-239.49f),new Vector3(2.56f,2.60f,.12f),windowFrame,true);
                Block(hall,"Door sidelight",new Vector3(entryX+side*3.72f,1.64f,-239.42f),new Vector3(2.37f,2.37f,.06f),glass);
                Block(hall,"Door sidelight divider",new Vector3(entryX+side*3.75f,1.64f,-239.37f),new Vector3(.079f,2.43f,.064f),windowFrame);
                var leaf=Block(hall,"Open entrance door",new Vector3(entryX+side*2.3f,1.59f,-240.34f),
                    new Vector3(1.52f,2.51f,.115f),glass,true);
                leaf.localRotation=Quaternion.Euler(0,-side*78f,0);
            }
            Block(hall, "中山院北入口雨棚", new Vector3(entryX,3.16f,-238.27f), new Vector3(11.7f,.37f,2.66f), columns);
            foreach (float offset in new[] {-4.35f,-1.45f,1.45f,4.35f})
                Block(hall, "Covered entrance pier", new Vector3(entryX+offset,1.49f,-237.39f), new Vector3(.40f,2.98f,.44f), columns, true);
        }

        private void ZhongshanBlock(Transform root, string name, float left, float right, float south, float north,
            int storeys, int bays, Material wall, Material pier, Material roof, Material membrane, Material glass, Material frame)
        {
            const float floorHeight = 3.06f;
            float height = storeys * floorHeight;
            float centerX = (left + right) * .5f, centerZ = (south + north) * .5f;
            float width = right - left, depth = north - south;
            bool withLobby=name=="中山院主楼";
            if(withLobby)BuildZhongshanLobby(root,left,right,south,north,height,wall,pier,frame);
            else Block(root,name,new Vector3(centerX,height*.5f,centerZ),new Vector3(width,height,depth),wall,true);
            Block(root, "Light projecting roof edge", new Vector3(centerX,height+.04f,centerZ), new Vector3(width+1.12f,.43f,depth+1.03f), roof);
            Block(root, "Weathered flat roofing", new Vector3(centerX,height+.272f,centerZ), new Vector3(width-.38f,.071f,depth-.38f), membrane);

            foreach (float side in new[] {-1f,1f})
            {
                var face = Face(root, new Vector3(centerX,0,centerZ+side*depth*.5f), side < 0 ? 0 : 180);
                float pitch = (width-.80f)/bays;
                for (int bay = 0; bay < bays; bay++)
                {
                    float x = (bay-(bays-1)*.5f)*pitch;
                    for (int floor = 0; floor < storeys; floor++)
                    {
                        float y = floor*floorHeight + 1.76f;
                        if (withLobby && side > 0 && floor == 0 && Mathf.Abs(centerX-x-ZhongshanEntryX)<6.25f) continue;
                        AddTeachingWindow(face,x,y,pitch*.70f,floor==0 ? 1.68f : 1.53f,
                            bay%4==2 ? 3 : 2,glass,frame);
                    }
                    Block(face, "Pale vertical rib", new Vector3(x+pitch*.5f,height*.5f,-.11f),
                        new Vector3(.23f,height-.25f,.24f), pier);
                }
            }
            foreach (float side in new[] {-1f,1f})
            {
                var face = Face(root, new Vector3(centerX+side*width*.5f,0,centerZ), side < 0 ? 90 : 270);
                for (int floor = 0; floor < storeys; floor++)
                {
                    float y = floor*floorHeight + 1.76f;
                    AddTeachingWindow(face,-depth*.23f,y,1.25f,1.52f,1,glass,frame);
                    AddTeachingWindow(face,depth*.21f,y,2.5f,1.52f,2,glass,frame);
                }
            }
        }

        private void BuildZhongshanLobby(Transform hall,float left,float right,float south,float north,float height,
            Material wall,Material pillar,Material frame)
        {
            const float ceiling=3.42f, half=4.91f, back=-250.0f, entry=ZhongshanEntryX;
            var terrazzo=Surface(.49f,.50f,.465f);
            var timber=Surface(.43f,.29f,.20f);
            float center=(right+left)*.5f, z=(north+south)*.5f;
            Block(hall,"中山院主楼上层",new Vector3(center,(height+ceiling)*.5f,z),
                new Vector3(right-left,height-ceiling,north-south),wall,true);
            Block(hall,"中山院主楼后段",new Vector3(center,ceiling*.5f,(south+back)*.5f),
                new Vector3(right-left,ceiling,back-south),wall,true);
            Block(hall,"中山院门厅西墙",new Vector3((left+entry-half)*.5f,ceiling*.5f,(back+north)*.5f),
                new Vector3(entry-half-left,ceiling,north-back),wall,true);
            Block(hall,"中山院门厅东墙",new Vector3((right+entry+half)*.5f,ceiling*.5f,(back+north)*.5f),
                new Vector3(right-entry-half,ceiling,north-back),wall,true);
            Block(hall,"Stone threshold and terrazzo floor",new Vector3(entry,.168f,(-239.06f+back)*.5f),
                new Vector3(half*2,.324f,-239.06f-back),terrazzo,true);
            foreach(int side in new[]{-1,1})
            {
                Block(hall,"Lobby wall base",new Vector3(entry+side*4.89f,.52f,(back+north)*.5f),
                    new Vector3(.09f,.42f,north-back),pillar);
                Block(hall,"Lobby bench",new Vector3(entry+side*4.12f,.65f,-246.22f),new Vector3(1.02f,.16f,3.20f),timber,true);
                foreach(float leg in new[]{-247.45f,-245.0f})
                    Block(hall,"Lobby bench support",new Vector3(entry+side*4.14f,.45f,leg),
                        new Vector3(.71f,.27f,.20f),frame,true);
            }
            foreach(float lightZ in new[]{-241.9f,-246.6f})
            {
                Block(hall,"Lobby ceiling light",new Vector3(entry,3.34f,lightZ),new Vector3(2.31f,.10f,.43f),pillar);
                var light=new GameObject("中山院门厅灯");
                light.transform.SetParent(hall,false); light.transform.localPosition=new Vector3(entry,3.07f,lightZ);
                var lamp=light.AddComponent<Light>();lamp.type=LightType.Point;lamp.range=6f;lamp.intensity=1.4f;
                lamp.color=new Color(1f,.94f,.84f);
            }
            Block(hall,"Lobby bulletin board",new Vector3(entry,1.91f,back+.085f),new Vector3(4.02f,1.42f,.15f),timber);
            Block(hall,"Lobby bulletin backing",new Vector3(entry,1.91f,back+.174f),new Vector3(3.77f,1.21f,.047f),pillar);
            for(int page=0;page<5;page++)
                Block(hall,"Printed notice",new Vector3(entry-1.26f+page*.57f,1.99f-(page%2)*.13f,back+.209f),
                    new Vector3(.44f,.51f,.012f),paving);
        }

        private void BuildSoutheast(Transform buildings)
        {
            var hall = new GameObject("东南院").transform;
            hall.SetParent(buildings, false);
            hall.localPosition = SoutheastSite;
            hall.localScale = PreserveFootprint(Vector3.one);
            var aggregate = Surface(.55f,.52f,.46f);
            var eaves = Surface(.57f,.54f,.49f);
            var roof = Surface(.34f,.31f,.28f);
            var ribs = Surface(.61f,.58f,.51f);
            var plinth = Surface(.45f,.43f,.39f);
            var windowFrame = Surface(.17f,.19f,.18f);
            var glass = Surface(.25f,.34f,.36f);
            var plaque = Surface(.17f,.20f,.20f);
            var planter = Surface(.30f,.35f,.22f);

            const float envelopeHeight = 12.48f;
            const float outerX = 17.30f, outerZ = 14.36f, innerX = 10.65f, innerZ = 7.65f;
            foreach (float side in new[] {-1f,1f})
            {
                float z = side*(innerZ+outerZ)*.5f;
                float x = side*(innerX+outerX)*.5f;
                if(side<0)
                    Block(hall,"南侧教学翼",new Vector3(0,envelopeHeight*.5f,z),
                        new Vector3(outerX*2,envelopeHeight,outerZ-innerZ),aggregate,true);
                else
                {
                    const float opening=3.02f, lintel=3.22f;
                    Block(hall,"北侧教学翼东段",new Vector3((outerX+opening)*.5f,envelopeHeight*.5f,z),
                        new Vector3(outerX-opening,envelopeHeight,outerZ-innerZ),aggregate,true);
                    Block(hall,"北侧教学翼上层",new Vector3(-(outerX+opening)*.5f,(envelopeHeight+lintel)*.5f,z),
                        new Vector3(outerX-opening,envelopeHeight-lintel,outerZ-innerZ),aggregate,true);
                    SoutheastGroundRoom(hall,outerX,innerZ,outerZ,opening,lintel,aggregate,plinth,windowFrame,glass);
                    Block(hall,"入口通廊上方教学翼",new Vector3(0,(envelopeHeight+lintel)*.5f,z),
                        new Vector3(opening*2,envelopeHeight-lintel,outerZ-innerZ),aggregate,true);
                }
                Block(hall, "围院东西教学翼", new Vector3(x,envelopeHeight*.5f,0),
                    new Vector3(outerX-innerX,envelopeHeight,innerZ*2), aggregate, true);
                Block(hall, "出挑平檐 · 南北", new Vector3(0,12.72f,side*(innerZ+SoutheastHalfDepth)*.5f),
                    new Vector3(SoutheastHalfWidth*2,.56f,SoutheastHalfDepth-innerZ), eaves);
                Block(hall, "出挑平檐 · 东西", new Vector3(side*(innerX+SoutheastHalfWidth)*.5f,12.72f,0),
                    new Vector3(SoutheastHalfWidth-innerX,.56f,innerZ*2), eaves);
                Block(hall, "Dark roofing · long wing", new Vector3(0,13.012f,side*(innerZ+SoutheastHalfDepth)*.5f),
                    new Vector3(outerX*2,.075f,SoutheastHalfDepth-innerZ-.43f), roof);
                Block(hall, "Dark roofing · short wing", new Vector3(side*(innerX+SoutheastHalfWidth)*.5f,13.012f,0),
                    new Vector3(SoutheastHalfWidth-innerX-.35f,.075f,innerZ*2), roof);

                var longSide = Face(hall,new Vector3(0,0,side*outerZ),side < 0 ? 0 : 180);
                SoutheastFace(longSide,outerX*2,8,side > 0,aggregate,plinth,ribs,glass,windowFrame);
                var shortSide = Face(hall,new Vector3(side*outerX,0,0),side < 0 ? 90 : 270);
                SoutheastFace(shortSide,outerZ*2,6,false,aggregate,plinth,ribs,glass,windowFrame);
                var courtyardLong = Face(hall,new Vector3(0,0,side*innerZ),side < 0 ? 180 : 0);
                SoutheastFace(courtyardLong,innerX*2,5,side>0,aggregate,plinth,ribs,glass,windowFrame);
                var courtyardShort = Face(hall,new Vector3(side*innerX,0,0),side < 0 ? 270 : 90);
                SoutheastFace(courtyardShort,innerZ*2,3,false,aggregate,plinth,ribs,glass,windowFrame);
            }
            Block(hall, "东南院内院铺地", new Vector3(0,.06f,0), new Vector3(21.4f,.12f,15.5f), paving, true);
            foreach (float x in new[] {-6.4f,6.4f})
            {
                Block(hall, "内院树池", new Vector3(x,.23f,0), new Vector3(4.9f,.46f,2.45f), plinth, true);
                Block(hall, "内院绿植", new Vector3(x,.58f,0), new Vector3(4.37f,.59f,2.05f), planter);
            }
            Block(hall,"北入口铺地",new Vector3(0,.044f,16.71f),new Vector3(10.2f,.10f,4.00f),paving,true);
            Block(hall,"东南院北入口台阶",new Vector3(0,.13f,15.22f),new Vector3(6.10f,.26f,1.88f),plinth,true);
            Block(hall,"架空通廊地面",new Vector3(0,.124f,10.98f),new Vector3(6.08f,.248f,7.35f),plinth,true);
            Block(hall,"北入口框上横梁",new Vector3(0,3.06f,14.44f),new Vector3(6.10f,.25f,.14f),windowFrame);
            foreach(int edge in new[]{-1,1})
            {
                Block(hall,"Door jamb",new Vector3(edge*2.96f,1.63f,14.51f),new Vector3(.13f,2.83f,.15f),windowFrame);
                var leaf=Block(hall,"Open glass door leaf",new Vector3(edge*2.67f,1.67f,13.98f),new Vector3(.82f,2.48f,.09f),glass);
                leaf.localRotation=Quaternion.Euler(0,edge*75f,0);
                Block(hall,"Corridor stone skirting",new Vector3(edge*3.013f,.42f,10.998f),new Vector3(.061f,.35f,6.55f),plinth);
                Block(hall,"Court bench",new Vector3(edge*5.95f,.33f,2.12f),new Vector3(2.17f,.41f,.60f),plinth,true);
            }
            foreach(float z in new[]{9.32f,12.62f})
            {
                Block(hall,"Corridor light fixture",new Vector3(0,3.185f,z),new Vector3(1.63f,.09f,.23f),ribs);
                var light=new GameObject("东南院通廊灯");
                light.transform.SetParent(hall,false); light.transform.localPosition=new Vector3(0,2.97f,z);
                var lamp=light.AddComponent<Light>();lamp.type=LightType.Point;lamp.range=6.8f;
                lamp.intensity=1.16f;lamp.color=new Color(1f,.94f,.82f);
            }
            for (int i=-1;i<=1;i++)
                Block(hall, "东南院题字牌", new Vector3(i*.94f,3.82f,14.608f),new Vector3(.61f,.66f,.068f),plaque);
            var courtyardTrees=new CampusPlaneTrees(root,meshes,materials);
            for(int side=-1;side<=1;side+=2)
                courtyardTrees.Plane(SoutheastSite.x+side*6.4f/PlanScale,SoutheastSite.z,35+side,0,false,.27f);
        }

        private void SoutheastGroundRoom(Transform hall,float outerX,float innerZ,float outerZ,float lobbyEdge,float ceiling,
            Material wall,Material stone,Material trim,Material glass)
        {
            const float west=10.65f, fore=8.05f, back=13.94f, doorZ=10.73f, doorHalf=.91f;
            float x=-(west+lobbyEdge)*.5f, width=west-lobbyEdge;
            Block(hall,"Classroom west wall",new Vector3(-(outerX+west)*.5f,ceiling*.5f,(innerZ+outerZ)*.5f),
                new Vector3(outerX-west,ceiling,outerZ-innerZ),wall,true);
            Block(hall,"Classroom north wall",new Vector3(x,ceiling*.5f,(back+outerZ)*.5f),
                new Vector3(width,ceiling,outerZ-back),wall,true);
            Block(hall,"Classroom court wall",new Vector3(x,ceiling*.5f,(fore+innerZ)*.5f),
                new Vector3(width,ceiling,fore-innerZ),wall,true);
            Block(hall,"Classroom partition",new Vector3(-lobbyEdge,ceiling*.5f,(fore+doorZ-doorHalf)*.5f),
                new Vector3(.18f,ceiling,doorZ-doorHalf-fore),wall,true);
            Block(hall,"Classroom partition",new Vector3(-lobbyEdge,ceiling*.5f,(back+doorZ+doorHalf)*.5f),
                new Vector3(.18f,ceiling,back-doorZ-doorHalf),wall,true);
            Block(hall,"Classroom door head",new Vector3(-lobbyEdge,2.92f,doorZ),
                new Vector3(.21f,.60f,doorHalf*2),trim,true);
            foreach(int edge in new[]{-1,1})
                Block(hall,"Classroom jamb",new Vector3(-lobbyEdge,1.46f,doorZ+edge*doorHalf),
                    new Vector3(.24f,2.43f,.11f),trim);
            Block(hall,"Classroom floor",new Vector3(x,.124f,(fore+back)*.5f),
                new Vector3(width+.14f,.248f,back-fore),stone,true);
            Block(hall,"Classroom blackboard",new Vector3(-west+.081f,1.94f,11.03f),
                new Vector3(.13f,1.06f,3.19f),trim);
            foreach(float z in new[]{8.92f,12.74f})
            {
                Block(hall,"Classroom table",new Vector3(-7.10f,1.02f,z),new Vector3(2.06f,.11f,.66f),paving,true);
                foreach(float edge in new[]{-1,1})
                    Block(hall,"Table support",new Vector3(-7.10f+edge*.84f,.65f,z),new Vector3(.13f,.72f,.43f),trim,true);
                Block(hall,"Classroom light panel",new Vector3(-6.25f,3.17f,z),new Vector3(2.67f,.081f,.27f),glass);
                var light=new GameObject("Classroom light");
                light.transform.SetParent(hall,false);light.transform.localPosition=new Vector3(-6.31f,2.89f,z);
                var lamp=light.AddComponent<Light>();lamp.type=LightType.Point;lamp.range=5.8f;lamp.intensity=1.45f;
                lamp.color=new Color(1f,.94f,.83f);
            }
        }

        private static void SoutheastFace(Transform facade, float width, int bays, bool entry, Material wall,
            Material baseStone, Material rib, Material glass, Material frame)
        {
            float bayWidth = (width-.92f)/bays;
            if(!entry) Block(facade,"Concrete plinth",new Vector3(0,.58f,-.015f),new Vector3(width,1.17f,.13f),baseStone);
            else foreach(int side in new[]{-1,1})
                Block(facade,"Concrete plinth",new Vector3(side*(width*.5f+3.04f)*.5f,.58f,-.015f),
                    new Vector3(width*.5f-3.04f,1.17f,.13f),baseStone);
            Block(facade,"First-floor horizontal belt",new Vector3(0,3.82f,-.095f),new Vector3(width,.68f,.25f),wall);
            for (int i=0;i<bays;i++)
            {
                float x=(i-(bays-1)*.5f)*bayWidth;
                if (!entry || Mathf.Abs(x)>3f)
                    AddTeachingWindow(facade,x,2.25f,bayWidth*.81f,1.95f,3,glass,frame);
                AddTeachingWindow(facade,x,6.22f,bayWidth*.68f,2.08f,3,glass,frame);
                AddTeachingWindow(facade,x,9.68f,bayWidth*.68f,2.16f,3,glass,frame);
                Block(facade,"Raised structural rib",new Vector3(x-bayWidth*.5f,7.95f,-.11f),new Vector3(.32f,7.14f,.27f),rib);
                if (bays >= 6 && i%3==1)
                    Block(facade,"Air conditioner",new Vector3(x+bayWidth*.19f,4.91f,-.22f),new Vector3(.65f,.46f,.37f),rib);
            }
        }

        private void BuildTeachingBridge(Transform buildings)
        {
            var bridge = new GameObject("中山院—东南院短连廊").transform;
            bridge.SetParent(buildings, false);
            var slab = Surface(.52f,.51f,.46f);
            var parapet = Surface(.59f,.57f,.51f);
            float west = ZhongshanEast-.10f;
            float east = SoutheastSite.x - 17.3f/PlanScale + .12f;
            float x = (west+east)*.5f;
            const float z = -253.7f;
            Block(bridge,"Concrete bridge deck",new Vector3(x,4.02f,z),new Vector3(east-west,.60f,4.45f),slab,true);
            foreach (float side in new[] {-1f,1f})
                Block(bridge,"Solid bridge parapet",new Vector3(x,4.60f,z+side*2.02f),new Vector3(east-west,.83f,.34f),parapet,true);
            foreach (float support in new[] {west+.34f,east-.40f})
                Block(bridge,"Underpass square support",new Vector3(support,1.91f,z+1.51f),new Vector3(.51f,3.82f,.56f),slab,true);
            Road(bridge,"Paved walk beneath the bridge",x,-236.1f,x,-267.7f,3.25f,paving,.067f);
        }

        private static Transform Face(Transform root, Vector3 position, float yaw)
        {
            var facade = new GameObject("Facade").transform;
            facade.SetParent(root,false);
            facade.localPosition=position;
            facade.localRotation=Quaternion.Euler(0,yaw,0);
            return facade;
        }

        private static void AddTeachingWindow(Transform face, float x, float y, float width, float height,
            int panes, Material glass, Material frame)
        {
            Block(face,"Window frame",new Vector3(x,y,-.033f),new Vector3(width+.12f,height+.12f,.095f),frame);
            Block(face,"Recessed dark glazing",new Vector3(x,y,-.085f),new Vector3(width,height,.036f),glass);
            for(int i=1;i<panes;i++)
                Block(face,"Window mullion",new Vector3(x-width*.5f+width*i/panes,y,-.11f),new Vector3(.047f,height,.038f),frame);
            if (panes==3)
                Block(face,"Upper transom",new Vector3(x,y+height*.26f,-.112f),new Vector3(width,.052f,.035f),frame);
        }
    }
}
