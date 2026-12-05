using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowSEU
{
    internal sealed partial class SummerCampus
    {
        private static readonly Vector3 MemorialSite = new Vector3(-75f, 0, -53f);
        internal static Vector3 MemorialEntrance => ToWorld(MemorialSite) + new Vector3(0, .08f, -13.2f);
        internal static Vector3 MemorialCenter => ToWorld(MemorialSite);

        private void BuildMemorial()
        {
            var museum = Section("吴健雄纪念馆");
            museum.localPosition = MemorialSite;
            museum.localScale = PreserveFootprint(Vector3.one);
            var stone = MemorialMaterial(.63f, .66f, .67f, .25f);
            var joint = MemorialMaterial(.35f, .40f, .41f, .22f);
            var red = MemorialMaterial(.34f, .17f, .16f, .22f);
            var white = MemorialMaterial(.81f, .81f, .75f, .28f);
            var floor = MemorialMaterial(.53f, .55f, .53f, .35f);
            var metal = MemorialMaterial(.41f, .57f, .54f, .5f);
            var wood = MemorialMaterial(.39f, .23f, .14f, .30f);
            var water = MemorialMaterial(.27f, .43f, .47f, .83f);
            var soil = MemorialMaterial(.29f, .25f, .21f, .04f);
            var leaves = Surface(.27f,.17f,.16f);
            var newLeaves = Surface(.39f,.22f,.21f);
            var depthShader = Resources.Load<Shader>("AuditoriumLabel");
            var glass = new Material(depthShader) { mainTexture = Texture2D.whiteTexture };
            materials.Add(glass);

            Block(museum, "Granite approach", new Vector3(0,.006f,-12.0f), new Vector3(22f,.12f,5.5f), stone, true);
            LandscapeMemorial(museum,stone,joint,soil,wood,leaves,newLeaves);
            for (int i=0; i<3; i++)
            {
                float height=.14f*(i+1);
                Block(museum,"Grooved red granite step",new Vector3(0,.065f+height*.5f,-10.26f+i*.235f),
                    new Vector3(5.4f,height,2.0f-i*.47f),red,true);
                Block(museum,"Step nosing",new Vector3(0,.065f+height+.006f,-11.235f+i*.47f),
                    new Vector3(5.34f,.012f,.028f),joint);
            }

            foreach (int side in new[] {-1, 1})
            {
                float x=side*6.55f;
                Block(museum,"Reflecting pool plinth",new Vector3(x,.11f,-11.66f),new Vector3(6.75f,.22f,2.35f),stone,true);
                Block(museum,"Reflecting pool",new Vector3(x,.226f,-11.66f),new Vector3(6.42f,.017f,2.05f),water);
                foreach(float z in new[]{-12.77f,-10.55f})
                    Block(museum,"Pool coping",new Vector3(x,.25f,z),new Vector3(6.75f,.15f,.18f),stone,true);
                foreach(int end in new[]{-1,1})
                    Block(museum,"Pool end",new Vector3(x+end*3.28f,.25f,-11.66f),new Vector3(.18f,.15f,2.10f),stone,true);
            }

            Block(museum,"Ground floor",new Vector3(0,.383f,-.80f),new Vector3(25.6f,.206f,16.95f),floor,true);
            Block(museum,"Entrance threshold",new Vector3(0,.417f,-9.52f),new Vector3(5.4f,.138f,1.12f),stone,true);
            Block(museum,"North wall",new Vector3(0,6.4f,7.77f),new Vector3(25.9f,12.25f,.46f),stone,true);
            Block(museum,"Atrium rear lining",new Vector3(0,5.22f,7.46f),new Vector3(25.2f,9.45f,.14f),white);
            foreach (int side in new[] {-1,1})
            {
                Block(museum,"Side wall",new Vector3(12.85f*side,6.4f,.08f),new Vector3(.40f,12.25f,15.4f),stone,true);
                Block(museum,"Upper roof",new Vector3(7.91f*side,12.52f,.18f),new Vector3(10.22f,.42f,15.36f),stone,true);
                Block(museum,"Entrance wing",new Vector3(side*5.48f,1.66f,-9.55f),new Vector3(5.5f,3.32f,.58f),stone,true);
                for (int row=1;row<4;row++)
                    Block(museum,"Wing stone course",new Vector3(side*5.48f,row*.82f,-9.848f),new Vector3(5.48f,.018f,.02f),joint);
                for (int col=1;col<5;col++)
                    Block(museum,"Wing vertical joint",new Vector3(side*(2.73f+col*1.1f),1.65f,-9.85f),new Vector3(.02f,3.3f,.02f),joint);

                for (int seg=0;seg<10;seg++)
                {
                    float a=seg*.101f,b=(seg+1)*.101f;
                    Vector3 p=new Vector3(side*(2.8f+a*10.10f),0,-8.52f+1.85f*a*a);
                    Vector3 q=new Vector3(side*(2.8f+b*10.10f),0,-8.52f+1.85f*b*b);
                    var rotation=Quaternion.LookRotation(new Vector3(-(q.z-p.z)*side,0,(q.x-p.x)*side));
                    float span=Vector3.Distance(p,q);
                    Vector3 mid=(p+q)*.5f;
                    Block(museum,"Curved wall backing",mid+Vector3.up*6.39f,new Vector3(span+.023f,12.15f,.35f),joint,true).localRotation=rotation;
                    for (int row=0;row<12;row++)
                    {
                        Vector3 surface=mid-rotation*Vector3.forward*.206f+Vector3.up*(.45f+row*1.02f);
                        Block(museum,"Curve · stone panel",surface,new Vector3(span-.022f,.998f,.065f),stone).localRotation=rotation;
                    }
                    foreach(float y in new[]{3.62f,7.72f,12.54f})
                        Block(museum,"Curve · horizontal reveal",mid+Vector3.up*y-rotation*Vector3.forward*.26f,
                            new Vector3(span+.026f,.065f,.13f),joint).localRotation=rotation;
                }
            }
            Block(museum,"Skylight",new Vector3(0,13.04f,-1.07f),new Vector3(5.76f,.08f,16.82f),glass)
                .GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            GlassBay(museum, glass, metal);
            MemorialExhibits(museum, white, floor, wood, metal, glass, depthShader);
            TintMuseumGlass(museum, glass);
        }

        private void LandscapeMemorial(Transform museum, Material stone, Material joint, Material soil,
            Material bark, Material leaves,Material newLeaves)
        {
            Block(museum,"Memorial forecourt",new Vector3(0,.006f,-17.82f),new Vector3(29f,.091f,6.18f),paving,true);
            Block(museum,"Approach from auditorium west walk",new Vector3(19.05f,.006f,-16.62f),
                new Vector3(17.2f,.091f,3.86f),paving,true);
            for(int line=-8;line<=8;line++)
                Block(museum,"Forecourt pavement joint",new Vector3(line*1.24f,.069f,-12.60f),
                    new Vector3(.012f,.006f,4.19f),joint);
            for(int i=0;i<6;i++)
                Block(museum,"Forecourt pavement joint",new Vector3(0,.068f,-14.4f+i*.84f),
                    new Vector3(21.88f,.006f,.013f),joint);

            foreach(int side in new[]{-1,1})
            {
                float x=side*11.1f;
                Block(museum,"Stone planter",new Vector3(x,.215f,-10.90f),new Vector3(2.08f,.43f,4.38f),stone,true);
                Block(museum,"Planter soil",new Vector3(x,.438f,-10.90f),new Vector3(1.88f,.018f,4.16f),soil);
                for(int i=0;i<3;i++)
                    MemorialPlant(museum,new Vector3(x+side*(i%2)*.19f,.43f,-12.32f+i*1.44f),
                        .75f+(i%2)*.21f,i+side,bark,leaves,newLeaves);
            }
            foreach(float x in new[]{4.13f,6.22f,8.29f})
            {
                float z=-14.03f;
                var planter=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                planter.name="Forecourt pot";
                planter.transform.SetParent(museum,false);
                planter.transform.localPosition=new Vector3(x,.245f,z);
                planter.transform.localScale=new Vector3(.51f,.19f,.51f);
                planter.GetComponent<Renderer>().sharedMaterial=joint;
                planter.GetComponent<Collider>().enabled=false;
                MemorialPlant(museum,new Vector3(x,.44f,z),.83f,(int)x,bark,leaves,newLeaves);
            }
            var trees = new CampusPlaneTrees(root, meshes, materials);
            trees.Plane(MemorialSite.x-18.1f,MemorialSite.z-26.2f,26,0,false,.60f);
            trees.Plane(MemorialSite.x+18.7f,MemorialSite.z-27.4f,24,0,false,.57f);
            trees.Cherry(MemorialSite.x-18.4f,MemorialSite.z-12.7f,8);
        }

        private static void MemorialPlant(Transform owner,Vector3 point,float scale,int index,
            Material bark,Material leaves,Material newLeaves)
        {
            LampTube(owner,"Ornamental trunk",point,point+Vector3.up*(1.30f*scale),.07f*scale,bark);
            for(int i=0;i<6;i++)
            {
                float angle=(i+index*.21f)*2.39996f;
                Vector3 branch=new Vector3(Mathf.Cos(angle)*.39f,i%3*.16f+.82f,Mathf.Sin(angle)*.37f)*scale;
                LampTube(owner,"Ornamental branch",point+Vector3.up*(.58f*scale),point+branch,.038f*scale,bark);
                var crown=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.name="Ornamental leaf cluster";
                crown.transform.SetParent(owner,false);
                crown.transform.localPosition=point+branch+Vector3.up*(.12f*scale);
                crown.transform.localScale=new Vector3(.65f,.41f,.62f)*scale;
                crown.GetComponent<Collider>().enabled=false;
                crown.GetComponent<Renderer>().sharedMaterial=i%3==0?newLeaves:leaves;
            }
        }

        private void TintMuseumGlass(Transform museum, Material glass)
        {
            Mesh pane = null;
            foreach (var renderer in museum.GetComponentsInChildren<MeshRenderer>())
            {
                if(renderer.sharedMaterial != glass) continue;
                var filter=renderer.GetComponent<MeshFilter>();
                if(pane==null)
                {
                    pane=UnityEngine.Object.Instantiate(filter.sharedMesh);
                    var colors=new Color32[pane.vertexCount];
                    for(int i=0;i<colors.Length;i++) colors[i]=new Color32(104,174,165,48);
                    pane.colors32=colors;
                    meshes.Add(pane);
                }
                filter.sharedMesh=pane;
            }
        }

        private void GlassBay(Transform museum, Material glass, Material metal)
        {
            const float facade=-9.45f;
            foreach(int side in new[]{-1,1})
            {
                for(int i=0;i<2;i++)
                {
                    float x=side*(1.4f+i*1.4f);
                    Block(museum,"Atrium steel mullion",new Vector3(x,6.75f,facade),new Vector3(.105f,12.54f,.15f),metal);
                }
                Block(museum,"Entrance side glass",new Vector3(side*2.18f,1.91f,facade),new Vector3(1.25f,2.85f,.052f),glass,true)
                    .GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                Block(museum,"Atrium return",new Vector3(side*2.79f,8.18f,-8.79f),new Vector3(.071f,9.73f,1.38f),glass,true)
                    .GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                Block(museum,"Canopy bracket",new Vector3(side*2.65f,3.20f,-10.37f),new Vector3(.12f,.22f,2.18f),metal);
                Block(museum,"Skylight longitudinal frame",new Vector3(side*2.78f,13.06f,-1.07f),new Vector3(.13f,.13f,16.82f),metal);
            }
            for(int i=0;i<7;i++)
            {
                float y=3.43f+i*1.37f;
                Block(museum,"Glazed atrium pane",new Vector3(0,y+.68f,facade),new Vector3(5.56f,1.35f,.064f),glass,true)
                    .GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                Block(museum,"Atrium transom",new Vector3(0,y,facade),new Vector3(5.61f,.11f,.15f),metal);
                Block(museum,"Skylight cross frame",new Vector3(0,13.06f,-8.90f+i*2.64f),new Vector3(5.58f,.11f,.13f),metal);
                var brace=Block(museum,"Atrium roof truss",new Vector3(0,12.7f,-8.90f+i*2.64f),new Vector3(2.91f,.07f,.08f),metal);
                brace.localRotation=Quaternion.Euler(0,0,i%2==0?11f:-11f);
            }
            Block(museum,"Canopy glazing",new Vector3(0,3.35f,-10.38f),new Vector3(5.66f,.08f,2.12f),glass)
                .GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            Block(museum,"Canopy front edge",new Vector3(0,3.33f,-11.43f),new Vector3(5.66f,.10f,.12f),metal);
        }

        private void MemorialExhibits(Transform museum,Material white,Material floor,Material wood,Material metal,Material glass,Shader labelShader)
        {
            const float baseY=.486f, height=3.52f;
            for(int level=1;level<=2;level++)
            {
                float y=baseY+level*height;
                int side=level==1?-1:1;
                Block(museum,"Upper rear gallery",new Vector3(0,y-.13f,4.94f),new Vector3(25.4f,.26f,5.55f),floor,true);
                Block(museum,"Upper gallery · full wing",new Vector3(-side*8.49f,y-.13f,-1.95f),
                    new Vector3(8.42f,.26f,8.25f),floor,true);
                if(level==1)
                {
                    Block(museum,"East stair approach",new Vector3(8.49f,y-.13f,-6.64f),new Vector3(8.42f,.26f,1.16f),floor,true);
                    MuseumGuard(museum,glass,metal,new Vector3(8.49f,y,-7.22f),new Vector3(8.42f,1.04f,.07f));
                }
                else MuseumGuard(museum,glass,metal,new Vector3(8.49f,y,-6.08f),new Vector3(8.42f,1.04f,.07f));
                MuseumGuard(museum,glass,metal,new Vector3(-8.49f,y,-6.08f),new Vector3(8.42f,1.04f,.07f));
                Block(museum,"Upper gallery · outside stairwell",new Vector3(side*11.62f,y-.13f,-1.95f),
                    new Vector3(2.14f,.26f,8.25f),floor,true);
                Block(museum,"Upper gallery · inside stairwell",new Vector3(side*6.08f,y-.13f,-1.95f),
                    new Vector3(3.58f,.26f,8.25f),floor,true);
                Block(museum,"Upper gallery · near stairwell",new Vector3(side*9.22f,y-.13f,-5.98f),
                    new Vector3(2.75f,.26f,.19f),floor,true);
                MemorialBridge(museum,y,glass,metal);
                MuseumGuard(museum,glass,metal,new Vector3(0,y,2.16f),new Vector3(8.56f,1.04f,.07f));
                foreach(int wing in new[]{-1,1})
                    MuseumGuard(museum,glass,metal,new Vector3(wing*4.30f,y,-.96f),new Vector3(.07f,1.04f,6.18f));
                foreach(float x in new[]{7.84f,10.60f})
                    MuseumGuard(museum,glass,metal,new Vector3(side*x,y,-1.92f),new Vector3(.07f,1.04f,8.05f));
                for(int step=0;step<22;step++)
                {
                    float lower=baseY+(level-1)*height;
                    float rise=(step+1)*height/22f;
                    float z=-5.66f+step*.356f;
                    Block(museum,"Memorial stair tread",new Vector3(side*9.22f,lower+rise-.091f,z),
                        new Vector3(2.61f,.182f,.371f),white,true);
                    Block(museum,"Stone stair nosing",new Vector3(side*9.22f,lower+rise-.014f,z-.179f),
                        new Vector3(2.58f,.024f,.019f),metal);
                    if(step%4!=0 && step!=21) continue;
                    foreach(float edge in new[]{-1.255f,1.255f})
                        Block(museum,"Stair handrail post",new Vector3(side*9.22f+edge,lower+rise+.46f,z),
                            new Vector3(.058f,.94f,.058f),metal);
                }
                foreach(float edge in new[]{-1.255f,1.255f})
                {
                    float x=side*9.22f+edge;
                    var a=new Vector3(x,y-height+height/22f+.91f,-5.66f);
                    var b=new Vector3(x,y+.91f,1.816f);
                    LampTube(museum,"Sloping handrail",a,b,.069f,metal,true);
                    a.y-=1.18f; b.y-=1.18f;
                    var beam=Block(museum,"Stair stringer",(a+b)*.5f,new Vector3(.18f,.31f,Vector3.Distance(a,b)),metal);
                    beam.localRotation=Quaternion.LookRotation(b-a);
                }
            }
            Block(museum,"Marble sculpture plinth",new Vector3(0,.86f,-.28f),new Vector3(1.48f,.75f,1.16f),white,true);
            BuildMemorialBust(museum,white);

            var font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei"},48);
            string[] topics={"一层 · 声望篇","二层 · 成就篇","三层 · 历程篇"};
            string[] labels={"科学荣誉与学术影响","β 衰变实验 · 宇称不守恒","太仓求学 · 南京 · 海外科研"};
            string[,] exhibits={
                {"学术荣誉","学会服务","科学教育","纪念与传承"},
                {"β 衰变","实验装置","钴-60","宇称与弱相互作用"},
                {"太仓","南京求学","海外科研","学术交流"}
            };
            Material text = null;
            if(font!=null)
            {
                string glyphs="吴健雄纪念馆CHIEN-SHIUNG WU MEMORIAL"+string.Concat(topics)+string.Concat(labels);
                foreach(string exhibit in exhibits) glyphs+=exhibit;
                font.RequestCharactersInTexture(glyphs,48);
                text=new Material(labelShader){mainTexture=font.material.mainTexture};
                materials.Add(text);
                MuseumLabel(museum,font,text,"吴健雄纪念馆",new Vector3(-5.5f,1.68f,-9.882f),.105f,new Color(.14f,.19f,.17f));
                MuseumLabel(museum,font,text,"CHIEN-SHIUNG WU MEMORIAL",new Vector3(-5.5f,1.25f,-9.882f),.037f,new Color(.18f,.21f,.19f));
            }
            for(int level=0;level<topics.Length;level++)
            {
                float y=baseY+level*height;
                var light=new GameObject("Exhibition light");
                light.transform.SetParent(museum,false);
                light.transform.localPosition=new Vector3(0,y+2.65f,4.85f);
                var lamp=light.AddComponent<Light>();
                lamp.type=LightType.Point;lamp.color=new Color(1f,.95f,.85f);lamp.range=10f;lamp.intensity=1.1f;
                MuseumLabel(museum,font,text,topics[level],new Vector3(0,y+2.28f,7.365f),.105f,new Color(.17f,.23f,.22f));
                MuseumLabel(museum,font,text,labels[level],new Vector3(0,y+1.84f,7.365f),.054f,new Color(.21f,.28f,.26f));
                float[] stands={-6.4f,-3.5f,3.5f,6.4f};
                for(int i=0;i<stands.Length;i++)
                {
                    float x=stands[i];
                    Block(museum,"Exhibit wall panel",new Vector3(x,y+1.92f,7.335f),new Vector3(2.07f,1.15f,.046f),white);
                    MuseumLabel(museum,font,text,exhibits[level,i],new Vector3(x,y+2.23f,7.307f),.041f,
                        new Color(.13f,.19f,.18f));
                    Block(museum,"Exhibit cabinet",new Vector3(x,y+.47f,5.38f),new Vector3(1.65f,.94f,.92f),wood,true);
                    Block(museum,"Exhibit glass",new Vector3(x,y+1.20f,5.38f),new Vector3(1.61f,.49f,.88f),glass,true)
                        .GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                    if(level==1)
                    {
                        Block(museum,"Instrument support",new Vector3(x,y+.99f,5.38f),new Vector3(.85f,.10f,.43f),metal);
                        LampTube(museum,"Laboratory apparatus",new Vector3(x-.30f,y+1.17f,5.39f),
                            new Vector3(x+.30f,y+1.17f,5.39f),.16f+i*.018f,white);
                        LampTube(museum,"Instrument stand",new Vector3(x+.19f,y+1.03f,5.39f),
                            new Vector3(x+.19f,y+1.29f,5.39f),.08f,metal);
                    }
                    else
                    {
                        var board=Block(museum,"Book or printed exhibit",new Vector3(x,y+1.07f,5.38f),
                            new Vector3(level==2?.68f:.47f,.077f,.37f),white);
                        board.localRotation=Quaternion.Euler(-17f,0,i%2==0?-6f:5f);
                    }
                }
            }
        }

        private static void MemorialBridge(Transform owner,float y,Material glass,Material metal)
        {
            const float halfSpan=4.58f, segments=9f;
            for(int i=0;i<segments;i++)
            {
                float left=-halfSpan+2f*halfSpan*i/segments;
                float right=-halfSpan+2f*halfSpan*(i+1)/segments;
                Vector3 a=new Vector3(left,y,-5.07f-.82f*(1f-left*left/(halfSpan*halfSpan)));
                Vector3 b=new Vector3(right,y,-5.07f-.82f*(1f-right*right/(halfSpan*halfSpan)));
                Vector3 center=(a+b)*.5f;
                Quaternion angle=Quaternion.LookRotation(new Vector3(a.z-b.z,0,b.x-a.x));
                float length=Vector3.Distance(a,b)+.059f;
                var panel=Block(owner,"Suspended gallery glass floor",center-Vector3.up*.070f,
                    new Vector3(length,.14f,2.04f),glass,true);
                panel.localRotation=angle;
                panel.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                Block(owner,"Glass floor crossbeam",center-Vector3.up*.126f,new Vector3(.094f,.13f,2.08f),metal).localRotation=angle;
                foreach(int side in new[]{-1,1})
                {
                    Vector3 edge=center+angle*Vector3.forward*(side*1.016f);
                    Block(owner,"Gallery edge beam",edge-Vector3.up*.077f,new Vector3(length,.14f,.13f),metal).localRotation=angle;
                    var guard=Block(owner,"Bridge screen",edge+Vector3.up*.53f,new Vector3(length,1.06f,.066f),glass,true);
                    guard.localRotation=angle;
                    guard.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                    Block(owner,"Bridge handrail",edge+Vector3.up*1.07f,new Vector3(length,.074f,.09f),metal,true).localRotation=angle;
                }
            }
        }

        private void BuildMemorialBust(Transform owner,Material marble)
        {
            var y = new[]{0f,.065f,.18f,.29f,.38f,.47f,.56f,.62f,.69f,.79f,.89f,.97f,1.02f};
            var width = new[]{.21f,.29f,.33f,.39f,.46f,.36f,.18f,.10f,.125f,.16f,.175f,.136f,.014f};
            var depth = new[]{.115f,.17f,.205f,.208f,.185f,.166f,.111f,.10f,.123f,.155f,.16f,.124f,.014f};
            const int sides=24;
            var vertices=new Vector3[y.Length*sides];
            var triangles=new int[(y.Length-1)*sides*6];
            for(int ring=0;ring<y.Length;ring++)
                for(int i=0;i<sides;i++)
                {
                    float angle=i*2f*Mathf.PI/sides;
                    float cos=Mathf.Cos(angle);
                    float nose=ring==9 && cos<-.8f ? Mathf.Pow(-cos,10f)*.043f : 0f;
                    vertices[ring*sides+i]=new Vector3(Mathf.Sin(angle)*width[ring],y[ring],cos*depth[ring]-nose);
                    if(ring==y.Length-1)continue;
                    int a=ring*sides+i,b=ring*sides+(i+1)%sides;
                    int index=a*6;
                    triangles[index]=a;triangles[index+1]=b;triangles[index+2]=a+sides;
                    triangles[index+3]=b;triangles[index+4]=b+sides;triangles[index+5]=a+sides;
                }
            var bust=new Mesh{name="Marble bust model",vertices=vertices,triangles=triangles};
            bust.RecalculateNormals();
            meshes.Add(bust);
            var piece=new GameObject("Marble memorial bust");
            piece.transform.SetParent(owner,false);
            piece.transform.localPosition=new Vector3(0,1.235f,-.28f);
            piece.AddComponent<MeshFilter>().sharedMesh=bust;
            piece.AddComponent<MeshRenderer>().sharedMaterial=marble;
        }

        private static void MuseumGuard(Transform owner,Material glass,Material metal,Vector3 at,Vector3 size)
        {
            Block(owner,"Gallery guard glass",at+Vector3.up*.52f,size,glass,true).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            Block(owner,"Gallery handrail",at+Vector3.up*1.055f,new Vector3(size.x+.043f,.065f,size.z+.043f),metal,true);
        }

        private static void MuseumLabel(Transform owner,Font font,Material material,string caption,Vector3 point,float size,Color color)
        {
            if(font==null) return;
            var obj=new GameObject(caption);
            obj.transform.SetParent(owner,false);obj.transform.localPosition=point;
            var label=obj.AddComponent<TextMesh>();label.font=font;label.fontSize=48;label.characterSize=size;
            label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.color=color;label.text=caption;
            var renderer=obj.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }

        private Material MemorialMaterial(float r,float g,float b,float smoothness)
        {
            var material=Auditorium.MakeMaterial(r,g,b);
            if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",smoothness);
            materials.Add(material);
            return material;
        }
    }
}
