using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowSEU
{
    internal sealed class CampusVisits : IDisposable
    {
        internal sealed class Place
        {
            internal string Name, Detail, Type;
            internal Vector3 Entrance;
            internal float Yaw;
            internal GameObject Room;
        }

        private readonly Transform root;
        private readonly List<Material> materials = new List<Material>();
        private readonly List<Place> places = new List<Place>();
        internal IReadOnlyList<Place> Places => places;
        internal List<Vector3> StreetPoints { get; } = new List<Vector3>();
        internal const float RoomHeight = 61f;
        private Place activeRoom;
        private Material white, dark, wood, tile, green, paint, glass;
        private Material[] bookCovers;
        private Font font;
        private Material entranceLettering;

        internal CampusVisits(Transform stage)
        {
            root = new GameObject("Campus accessible rooms").transform;
            root.SetParent(stage,false);
            white=Surface(.75f,.73f,.65f);
            tile=Surface(.42f,.40f,.35f);
            dark=Surface(.20f,.24f,.24f);
            wood=Surface(.42f,.29f,.18f);
            green=Surface(.23f,.33f,.31f);
            paint=Surface(.54f,.49f,.42f);
            glass=Surface(.50f,.63f,.65f);
            bookCovers=new[]{green,dark,Surface(.32f,.16f,.14f),Surface(.54f,.44f,.28f),Surface(.27f,.34f,.46f)};
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei"},45);
            Register("五四楼","class",Map(-58.6f,-268f),0,"教学楼在南门西侧。");
            Register("中山院",null,SummerCampus.ZhongshanEntrance,180,"北入口有出挑雨棚，沿石阶可以进门厅。");
            Register("东南院",null,SummerCampus.SoutheastEntrance,180,"北侧入口通向中庭，西侧连廊接中山院。");
            Register("孟芳图书馆","library",Map(-55f,-124.5f),0,"这里是图书馆南面的入口与柱廊。");
            Register("中大院","studio",Map(59f,-121.5f),0,"入口在南侧，门窗与老图书馆隔路相望。");
            Register("前工院南楼","studio",Map(123.5f,-210.4f),0,"这里有樱花步道和南楼的连续窗。");
            Register("前工院北楼","studio",Map(130.8f,-171.5f),0,"北楼与南楼围合内院，西侧有连通外廊。");
            Register("逸夫建筑馆","studio",Map(122f,-124.3f),0,"入口在前工院北侧道路附近。");
            Register("群贤楼","class",Map(149.6f,-140f),0,"楼前道路接向成贤街。");
            Register("礼堂东翼","class",new Vector3(41f,.10f,-21f),0,"东翼与礼堂主体相邻。");
            Register("礼堂西翼","class",new Vector3(-41f,.10f,-21f),0,"西翼与礼堂主体相邻。");
            Register("大礼堂",null,AuditoriumPhotoDetails.EntranceLanding,0,"正面石阶通往门厅。");
            Register("吴健雄纪念馆",null,SummerCampus.MemorialEntrance,0,"入口前有浅池，玻璃中庭连接展厅。");
            BuildStreetPoints();
        }

        private static Vector3 Map(float x,float z) => SummerCampus.ToWorld(new Vector3(x,.10f,z));
        private void Register(string name,string type,Vector3 outside,float yaw,string detail)
        {
            var place = new Place {Name=name,Type=type,Entrance=outside,Yaw=yaw,Detail=detail};
            places.Add(place);
            if (type == null) return;
            var front = new GameObject(name+"参观入口").transform;
            front.SetParent(root,false);
            front.SetPositionAndRotation(outside,Quaternion.Euler(0,yaw,0));
            Vector3 p = new Vector3(0,.08f,.22f);
            Panel(front,"Entrance pavement",p,new Vector3(2.34f,.09f,1.55f),tile,false);
            Label(front, name, new Vector3(0,2.40f,.52f),0,.091f);
        }

        internal string ActiveName => activeRoom?.Name;

        internal string CurrentLocation(Vector3 position)
        {
            if(activeRoom!=null)return activeRoom.Name;
            Vector3 lobby=position-SummerCampus.ZhongshanEntrance;
            if(Mathf.Abs(lobby.x)<3.94f && lobby.z>-9.8f && lobby.z<-3f && lobby.y<3.5f)
                return "中山院门厅";
            Vector3 court=position-SummerCampus.ToWorld(SummerCampus.SoutheastSite);
            if(court.x<-3.1f && court.x>-10.6f && court.z>8.05f && court.z<13.94f && court.y<3.5f)
                return "东南院北楼教室";
            if(Mathf.Abs(court.x)<10.4f && court.z>-7.4f && court.z<7.65f && court.y<3.5f)
                return "东南院中庭";
            return null;
        }

        internal string Prompt(Vector3 position,Vector3 forward)
        {
            if (activeRoom != null)
                return Vector3.Distance(position,ExitSpot) < 3f ? "F 返回校园" : activeRoom.Name;
            var place=NearestVisit(position,forward);
            if(place != null) return "F 进入" + place.Name;
            Vector3 lobby=position-SummerCampus.ZhongshanEntrance;
            if(Mathf.Abs(lobby.x)<4.12f && lobby.z>-10f && lobby.z<1.8f && lobby.y<3.5f)
                return lobby.z>-3.5f ? "中山院 · 沿北侧雨棚下的石阶进入门厅" : "中山院门厅";
            Vector3 court=position-SummerCampus.ToWorld(SummerCampus.SoutheastSite);
            if(court.x<-3.1f && court.x>-10.6f && court.z>8.05f && court.z<13.94f && court.y<3.5f)
                return "东南院北楼 · 教室";
            if(Mathf.Abs(court.x)<10.4f && court.z>-7.4f && court.z<19f && court.y<3.5f)
                return court.z>7.5f ? "东南院 · 走过北侧通廊进入中庭" : "东南院中庭";
            return null;
        }

        internal bool Switch(Vector3 position,Vector3 forward,out Vector3 destination,out float yaw)
        {
            destination = default; yaw = 0;
            if (activeRoom != null)
            {
                if (Vector3.Distance(position,ExitSpot)>3f) return false;
                Place previous = activeRoom;
                ClearRoom();
                destination=previous.Entrance;
                yaw=previous.Yaw+180f;
                return true;
            }
            var visit=NearestVisit(position,forward);
            if (visit==null) return false;
            if (visit.Room==null) visit.Room=BuildRoom(visit);
            activeRoom=visit;
            visit.Room.SetActive(true);
            Physics.SyncTransforms();
            destination=ExitSpot+Vector3.forward*.98f;
            return true;
        }

        private static readonly Vector3 ExitSpot=new Vector3(0,RoomHeight+.09f,-4.25f);
        internal void ClearRoom()
        {
            if (activeRoom==null) return;
            activeRoom.Room.SetActive(false);
            activeRoom=null;
        }

        private Place NearestVisit(Vector3 position,Vector3 forward)
        {
            Place closest=null;
            float distance=3.65f;
            forward.y=0;
            foreach (var place in places)
            {
                Vector3 gap=place.Entrance-position;
                float mag=gap.magnitude;
                if (place.Type==null || mag>=distance || Mathf.Abs(gap.y)>1.3f ||
                    (mag>1f && Vector3.Dot(gap,forward)<-.1f)) continue;
                closest=place; distance=mag;
            }
            return closest;
        }

        internal bool Resolve(string message,out Vector3 target,out string name,out string detail)
        {
            target=default; name=null; detail=null;
            if(activeRoom!=null)
            {
                if (message.Contains("门口") || message.Contains("出口"))
                { target=ExitSpot; name="出口附近"; detail="这里能回到校园。"; return true; }
                if (message.Contains("里面") || message.Contains("窗边") || message.Contains("展台") || message.Contains("教室"))
                { target=new Vector3(0,RoomHeight+.10f,2.6f); name=activeRoom.Name+"里面"; return true; }
                return false;
            }
            if(message.Contains("纪念馆") && !message.Contains("吴健雄纪念馆"))
                message=message.Replace("纪念馆","吴健雄纪念馆");
            foreach (var place in places)
            {
                if (!message.Contains(place.Name)) continue;
                if(place.Name=="吴健雄纪念馆" && (message.Contains("中庭")||message.Contains("里面")||message.Contains("一楼")))
                {
                    target=SummerCampus.MemorialCenter+new Vector3(0,.49f,-5.75f);
                    name="吴健雄纪念馆中庭";detail="玻璃采光顶下可以看见悬挑的展廊。";
                    return true;
                }
                if(place.Name=="中山院" && (message.Contains("门厅")||message.Contains("里面")||message.Contains("大厅")))
                {
                    target=SummerCampus.ZhongshanLobby;
                    name="中山院门厅";detail="沿北侧雨棚下的石阶进来就到了。";
                    return true;
                }
                if(place.Name=="东南院" && message.Contains("教室"))
                {
                    target=SummerCampus.ToWorld(SummerCampus.SoutheastSite)+new Vector3(-5.6f,.25f,10.73f);
                    name="东南院北楼教室";detail="教室在北侧通廊旁。";
                    return true;
                }
                if(place.Name=="东南院" && (message.Contains("中庭")||message.Contains("里面")||message.Contains("内院")))
                {
                    target=SummerCampus.ToWorld(SummerCampus.SoutheastSite)+new Vector3(0,.12f,1.8f);
                    name="东南院中庭";detail="走过北入口通廊，能看到两侧树池。";
                    return true;
                }
                target=place.Entrance; name=place.Name+"入口"; detail=place.Detail;
                return true;
            }
            if (message.Contains("前工院")) return Resolve("前工院南楼",out target,out name,out detail);
            if (message.Contains("礼堂")) return Resolve("大礼堂",out target,out name,out detail);
            if (message.Contains("图书馆")) return Resolve("孟芳图书馆",out target,out name,out detail);
            if (message.Contains("南门") || message.Contains("南大门"))
            { target=Map(SummerCampus.AxisX,-275);name="南门里面";detail="三开间校门和梧桐大道在同一条轴线上。";return true;}
            if (message.Contains("涌泉池") || message.Contains("喷泉"))
            { target=Map(SummerCampus.AxisX,-92);name="涌泉池南侧";detail="能看见八角水池和对面的大礼堂。";return true;}
            if (message.Contains("鼎"))
            {target=SummerCampus.ToWorld(SummerCampus.GardenStart);name="鼎区";detail="鼎在四块草坪之间。";return true;}
            return false;
        }

        internal bool Aim(Ray ray,out Vector3 target,out string name,out string detail)
        {
            target=default; name=null; detail=null;
            if(!Physics.Raycast(ray,out var hit,110f,1,QueryTriggerInteraction.Ignore)) return false;
            if(hit.normal.y>.63f)
            {
                target=hit.point;name="你指的地方";
                foreach(var p in places)
                    if(activeRoom==null && Vector3.Distance(target,p.Entrance)<4f)
                    {name=p.Name+"入口";detail=p.Detail;break;}
                return target.y < RoomHeight+2.3f;
            }
            if(activeRoom!=null) return false;
            Place nearest=null;
            float max=17f;
            foreach(var p in places)
            {
                float distance=Vector3.Distance(hit.point,p.Entrance);
                if(distance>=max) continue;
                nearest=p;max=distance;
            }
            if(nearest==null) return false;
            target=nearest.Entrance;name=nearest.Name+"入口";detail=nearest.Detail;
            return true;
        }

        private void BuildStreetPoints()
        {
            float axis=SummerCampus.AxisX;
            foreach(float z in new[]{-284f,-273f,-248f,-234f,-215f,-192f,-169f,-147f,-134f,-111f,-92f})
                StreetPoints.Add(Map(axis,z));
            foreach(float z in new[]{-264f,-247f,-229f,-207f,-187f,-162f,-142f,-117f,-96f})
                foreach(float lane in new[]{-6.7f,6.7f}) StreetPoints.Add(Map(axis+lane,z));
            foreach(float x in new[]{-79f,-50f,-24f,22f,54f,77f,99f,115f,135f,152f})
            {
                StreetPoints.Add(Map(x,-234f));
                StreetPoints.Add(Map(x,-134f));
            }
            foreach(float z in new[]{-219f,-191f,-164f,-114f,-96f,-78f})
                StreetPoints.Add(Map(100f,z));
            foreach(float x in new[]{-67f,-47f,-29f,-18f,13.5f,34f,65f,92f,119f,144f})
                StreetPoints.Add(Map(x,-77f));
            foreach(float x in new[]{-70f,-53f,-35f,-19f,13.5f,31f})
                StreetPoints.Add(Map(x,-52f));
            for(int side=-1;side<=1;side+=2)
                foreach(float z in new[]{-86f,-74f,-61f})
                    StreetPoints.Add(Map(axis+side*17.6f,z));
            foreach(var p in places) StreetPoints.Add(p.Entrance);
            StreetPoints.Add(SummerCampus.ZhongshanLobby);
            StreetPoints.Add(SummerCampus.MemorialCenter+new Vector3(0,.49f,-8.65f));
            Vector3 court=SummerCampus.ToWorld(SummerCampus.SoutheastSite);
            StreetPoints.Add(court+new Vector3(0,.25f,10.8f));
            StreetPoints.Add(court+new Vector3(0,.12f,4f));
            StreetPoints.Add(court+new Vector3(-2.1f,.25f,10.73f));
        }

        private GameObject BuildRoom(Place visit)
        {
            var room=new GameObject(visit.Name+"参观空间");
            room.transform.SetParent(root,false);
            room.transform.position=new Vector3(0,RoomHeight,0);
            var p=room.transform;
            bool library=visit.Type=="library", studio=visit.Type=="studio";
            float width=library ? 17f : studio ? 16f : 14f;
            float height=library ? 4.4f : 3.75f;
            Panel(p,"Floor",new Vector3(0,-.12f,.9f),new Vector3(width,.24f,13.6f),tile);
            Panel(p,"Ceiling",new Vector3(0,height,.9f),new Vector3(width,.18f,13.6f),white);
            foreach(float side in new[]{-1f,1f})
            {
                Panel(p,"Wall",new Vector3(side*width*.5f,height*.5f,.9f),new Vector3(.24f,height,13.6f),white);
                Panel(p,"Wall baseboard",new Vector3(side*(width*.5f-.13f),.13f,.9f),new Vector3(.062f,.26f,13.6f),paint,false);
                foreach(float z in new[]{.36f,3.35f,6.36f})
                    InteriorWindow(p,side*(width*.5f-.14f),z,side);
                Panel(p,"Foyer wall",new Vector3(side*width*.27f,height*.5f,-5.82f),new Vector3(width*.48f,height,.24f),white);
                Panel(p,"Room jamb",new Vector3(side*(width*.25f+1.02f),1.65f,-.98f),new Vector3(width*.5f-2.04f,3.3f,.20f),white);
                Panel(p,"Entry bench",new Vector3(side*(width*.5f-1.05f),.32f,-3.48f),new Vector3(1.22f,.64f,1.76f),wood);
            }
            Panel(p,"Back wall",new Vector3(0,height*.5f,7.58f),new Vector3(width,height,.24f),white);
            Panel(p,"Exterior door",new Vector3(0,1.45f,-5.82f),new Vector3(2.28f,2.9f,.17f),dark);
            Panel(p,"Lintel",new Vector3(0,3.45f,-.98f),new Vector3(width,.43f,.24f),white);
            Label(p,visit.Name,new Vector3(0,2.85f,-1.14f),0,.10f);
            Label(p,"出口  F",new Vector3(0,2.56f,-5.67f),180,.075f);
            for(int row=0;row<3;row++)
            {
                float z=1.05f+row*1.75f;
                foreach(float side in new[]{-1f,1f})
                {
                    if(library) Bookshelf(p,side*3.8f,z);
                    else
                    {
                        Panel(p,"Table support",new Vector3(side*3.0f,.37f,z),new Vector3(studio?2.42f:1.58f,.74f,.47f),dark);
                        Panel(p,"Table top",new Vector3(side*3.0f,.76f,z),new Vector3(studio?2.71f:1.76f,.13f,.82f),wood);
                        Panel(p,studio?"Drawing board":"Seat",new Vector3(side*3.0f,studio?.86f:.34f,z+.64f),new Vector3(studio?1.95f:.60f,.10f,.46f),white);
                    }
                }
            }
            if(library)
            {
                foreach(int side in new[]{-1,1})
                {
                    Panel(p,"Reading table",new Vector3(side*2.3f,.81f,6.23f),new Vector3(2.02f,.12f,1.1f),wood);
                    Panel(p,"Reading table leg",new Vector3(side*2.3f,.40f,6.23f),new Vector3(.19f,.80f,.70f),dark);
                    Panel(p,"Reading bench",new Vector3(side*2.3f,.46f,7.17f),new Vector3(1.86f,.105f,.38f),wood);
                    Panel(p,"Bench leg",new Vector3(side*2.3f,.225f,7.17f),new Vector3(1.66f,.45f,.14f),dark);
                }
            }
            else
                Panel(p,"Blackboard",new Vector3(0,1.91f,7.42f),new Vector3(5.1f,1.32f,.065f),green,false);
            foreach(float z in new[]{-3.2f,1.7f,5.3f})
            {
                Panel(p,"Ceiling light",new Vector3(0,height-.20f,z),new Vector3(3.0f,.068f,.36f),white,false);
                var lamp=new GameObject("Indoor light");
                lamp.transform.SetParent(p,false);lamp.transform.localPosition=new Vector3(0,height-.46f,z);
                var light=lamp.AddComponent<Light>(); light.type=LightType.Point; light.color=new Color(1f,.94f,.84f);
                light.range=11;light.intensity=1.5f;light.shadows=LightShadows.None;
            }
            room.SetActive(false);
            return room;
        }

        private void InteriorWindow(Transform room,float x,float z,float side)
        {
            Panel(room,"Window recess",new Vector3(x,2.13f,z),new Vector3(.075f,1.72f,2.17f),dark,false);
            Panel(room,"Diffuse window",new Vector3(x-side*.044f,2.13f,z),new Vector3(.055f,1.55f,1.99f),glass,false);
            foreach(float offset in new[]{-.50f,0f,.50f})
                Panel(room,"Window muntin",new Vector3(x-side*.078f,2.13f,z+offset),new Vector3(.055f,1.56f,.045f),paint,false);
            Panel(room,"Window transom",new Vector3(x-side*.078f,2.57f,z),new Vector3(.055f,.048f,2.00f),paint,false);
            Panel(room,"Window sill",new Vector3(x-side*.09f,1.30f,z),new Vector3(.21f,.09f,2.26f),paint,false);
        }

        private void Bookshelf(Transform root,float x,float z)
        {
            Panel(root,"Bookcase back",new Vector3(x,1.16f,z+.105f),new Vector3(2.5f,2.32f,.15f),wood);
            foreach(int side in new[]{-1,1})
                Panel(root,"Bookcase upright",new Vector3(x+side*1.22f,1.16f,z-.15f),new Vector3(.105f,2.32f,.65f),wood);
            Panel(root,"Bookcase cap",new Vector3(x,2.28f,z-.15f),new Vector3(2.52f,.095f,.68f),wood);
            for(int level=0;level<4;level++)
            {
                float y=.32f+level*.48f;
                Panel(root,"Shelf",new Vector3(x,y,z-.20f),new Vector3(2.45f,.075f,.56f),wood);
                for(int book=0;book<11;book++)
                {
                    if((book+2*level)%13==12) continue;
                    float height=.23f+((book*3+level*2)%7)*.021f;
                    Panel(root,"Book",new Vector3(x-1.02f+book*.20f,y+.036f+height*.5f,z-.26f),
                        new Vector3(.108f+(book%3)*.024f,height,.27f+(level%2)*.036f),bookCovers[(book+level*2)%bookCovers.Length],false);
                }
            }
        }

        private Material Surface(float r,float g,float b)
        {
            var material=Auditorium.MakeMaterial(r,g,b);materials.Add(material);return material;
        }

        private void Label(Transform owner,string caption,Vector3 point,float yaw,float size)
        {
            if(font==null) return;
            font.RequestCharactersInTexture(caption,45);
            var shader=Resources.Load<Shader>("AuditoriumLabel");
            if(entranceLettering==null && shader!=null)
            {
                entranceLettering=new Material(shader);
                materials.Add(entranceLettering);
            }
            if(entranceLettering!=null)entranceLettering.mainTexture=font.material.mainTexture;
            var obj=new GameObject(caption);
            obj.transform.SetParent(owner,false); obj.transform.localPosition=point;obj.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var label=obj.AddComponent<TextMesh>();label.font=font;label.fontSize=45;label.characterSize=size;
            label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.color=new Color(.96f,.91f,.72f);label.text=caption;
            var renderer=obj.GetComponent<MeshRenderer>();renderer.sharedMaterial=entranceLettering??font.material;renderer.shadowCastingMode=ShadowCastingMode.Off;
        }

        private static void Panel(Transform owner,string name,Vector3 point,Vector3 size,Material material,bool solid=true)
        {
            var item=GameObject.CreatePrimitive(PrimitiveType.Cube);item.name=name;
            item.transform.SetParent(owner,false);item.transform.localPosition=point;item.transform.localScale=size;
            item.GetComponent<Renderer>().sharedMaterial=material;item.GetComponent<Collider>().enabled=solid;
        }

        public void Dispose()
        {
            foreach(var material in materials) UnityEngine.Object.Destroy(material);
        }
    }
}
