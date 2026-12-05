using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowSEU
{
    // Original photo-informed static geometry, loaded without replacing the player's campus resources.
    public sealed class CampusReconstruction : MonoBehaviour
    {
        public static bool Ready { get; private set; }
        public static float MinX => Ready ? -145f * SummerCampus.PlanScale : -58f;
        public static float MaxX => Ready ? 176f * SummerCampus.PlanScale : 58f;
        public static float MinZ => Ready ? SummerCampus.ToWorldZ(-310f) : -174f;
        public static float MaxZ => Ready ? SummerCampus.ToWorldZ(96f) : 45f;
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Material> materials = new List<Material>();
        private GameObject details;
        public int MeshBatches { get; private set; }

        public bool Initialize(Transform importedHall)
        {
            string path = Path.Combine(Application.streamingAssetsPath,"Campus","CampusRefinement.bytes");
            if (!File.Exists(path)) return false;
            details = new GameObject("Photo-informed campus reconstruction");
            details.transform.SetParent(transform,false); details.SetActive(false);
            var grounds = new GameObject("Campus site plan").transform;
            grounds.SetParent(details.transform, false);
            grounds.localPosition = SummerCampus.ToWorld(Vector3.zero);
            grounds.localScale = new Vector3(SummerCampus.PlanScale, 1f, SummerCampus.AvenueDepthScale);
            try
            {
                using (var stream = File.OpenRead(path))
                using (var reader = new BinaryReader(stream,Encoding.UTF8))
                {
                    if (Encoding.ASCII.GetString(reader.ReadBytes(8)) != "SSEUCMP1") throw new InvalidDataException("Campus mesh format");
                    int count = reader.ReadInt32(); if (count<1 || count>256) throw new InvalidDataException("Campus batch count");
                    var materialCache = new Dictionary<string,Material>();
                    bool refinedInterior=false;
                    for (int batch=0;batch<count;batch++)
                    {
                        string name = ReadString(reader), finishName = ReadString(reader);
                        refinedInterior|=name=="Raked gallery floors";
                        int flags = reader.ReadInt32();
                        var color = new Color(ReadFloat(reader),ReadFloat(reader),ReadFloat(reader));
                        float finish = ReadFloat(reader), glow = ReadFloat(reader);
                        int vertices = reader.ReadInt32(), indices = reader.ReadInt32();
                        if (vertices<3 || vertices>1000000 || indices<3 || indices>3000000 || indices%3!=0)
                            throw new InvalidDataException("Campus mesh counts");
                        if (stream.Length-stream.Position < (long)vertices*24+(long)indices*4) throw new EndOfStreamException();
                        if (ReplacedExteriorBatch(name))
                        {
                            stream.Seek((long)vertices * 24 + (long)indices * 4, SeekOrigin.Current);
                            continue;
                        }
                        var points = new Vector3[vertices]; var normals = new Vector3[vertices];
                        for (int i=0;i<vertices;i++)
                        {
                            points[i]=new Vector3(ReadFloat(reader),ReadFloat(reader),ReadFloat(reader));
                            normals[i]=new Vector3(ReadFloat(reader),ReadFloat(reader),ReadFloat(reader));
                            if(points[i].sqrMagnitude>1000000 || normals[i].sqrMagnitude<.5f || normals[i].sqrMagnitude>1.5f)
                                throw new InvalidDataException("Campus vertex bounds");
                        }
                        var triangles = new int[indices];
                        for (int i=0;i<indices;i++) { triangles[i]=reader.ReadInt32(); if(triangles[i]<0 || triangles[i]>=vertices)throw new InvalidDataException("Campus triangle index"); }
                        if (finishName == "grass") color = new Color(.17f, .28f, .13f);
                        if ((flags & 8) != 0 && color.g > color.r * 1.25f)
                            color = new Color(color.r * .87f, color.g * 1.18f, color.b * 1.05f);
                        var mesh = new Mesh {name=name+" / "+finishName,indexFormat=vertices>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                        meshes.Add(mesh); mesh.vertices=points; mesh.normals=normals; mesh.triangles=triangles; mesh.RecalculateBounds();
                        var part = new GameObject(name+" / "+finishName);
                        part.transform.SetParent(IsCampusBatch(name) ? grounds : details.transform, false);
                        PlaceExistingLandmark(name, part.transform);
                        part.AddComponent<MeshFilter>().sharedMesh=mesh;
                        if ((flags&16)==0)
                        {
                            bool exterior=(flags&2)!=0;
                            string key=finishName+(exterior?" outside":" inside");
                            if(!materialCache.TryGetValue(key,out var material))
                            {
                                var shader=Resources.Load<Shader>(exterior?"FacadeSurface":"InteriorSurface");
                                if(shader==null || !shader.isSupported) throw new InvalidDataException("Required campus surface shader unavailable");
                                material=new Material(shader) {name=key,color=color};
                                if(material.HasProperty("_Finish"))material.SetFloat("_Finish",finish);
                                if(material.HasProperty("_Glow"))material.SetFloat("_Glow",glow);
                                if((flags&8)!=0)
                                {
                                    if(material.HasProperty("_Cull"))material.SetFloat("_Cull",0);
                                    if(material.HasProperty("_Leaf")&&color.g>color.r*1.03f)material.SetFloat("_Leaf",.22f);
                                }
                                materials.Add(material);materialCache.Add(key,material);
                            }
                            var renderer=part.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
                            renderer.shadowCastingMode=(flags&4)!=0?ShadowCastingMode.On:ShadowCastingMode.Off;
                            renderer.receiveShadows=true;
                        }
                        if ((flags&1)!=0)part.AddComponent<MeshCollider>().sharedMesh=mesh;
                    }
                    if(stream.Position!=stream.Length)throw new InvalidDataException("Campus trailing data");
                    MeshBatches=count;
                    if (refinedInterior)
                    {
                        gameObject.AddComponent<CampusInteriorRefinement>().Apply(importedHall);
                        AddRecordedAuditorium();
                    }
                }
                new SummerCampus(grounds, materials, meshes).Build();
                AlignImportedExterior(importedHall, grounds);
                // Keep all existing corridor, balcony, stair and exterior colliders intact.
                // Only these two complete replacements use the new collision geometry.
                foreach(var filter in importedHall.GetComponentsInChildren<MeshFilter>())
                    if(filter.name=="座席与过道" || filter.name=="舞台与幕布")
                    {
                        if(filter.TryGetComponent<Renderer>(out var renderer))renderer.enabled=false;
                        foreach(var collider in filter.GetComponents<Collider>())collider.enabled=false;
                    }
                details.SetActive(true);Ready=true;Physics.SyncTransforms();
                // Lettering is optional decoration; font failure must not undo a valid campus.
                try { AddLabels(); }
                catch(Exception error) { Debug.LogWarning("Campus lettering unavailable: "+error.Message); }
                Debug.Log("Campus reconstruction loaded: "+MeshBatches+" mesh batches");
                return true;
            }
            catch(Exception error) when(error is IOException || error is ArgumentException || error is InvalidOperationException)
            {
                Debug.LogWarning("Campus detail data unavailable: "+error.Message);
                Destroy(details);ReleaseResources();return false;
            }
        }

        private static bool ReplacedExteriorBatch(string name)
        {
            return name == "South gate" || name == "Gate street" || name == "South avenue" || name == "Avenue lamps"
                || name == "Avenue trunk blockers" || name == "Zhongda south approach"
                || name.StartsWith("Extended plane trees ", StringComparison.Ordinal);
        }

        private static bool IsCampusBatch(string name) => name == "Expanded campus ground"
            || name == "Mengfang Library" || name == "Zhongda Courtyard";

        private static void PlaceExistingLandmark(string name, Transform part)
        {
            if (name == "Mengfang Library")
            {
                part.localRotation = Quaternion.Euler(0, 90, 0);
                part.localPosition = new Vector3(63, 0, -175);
            }
            else if (name == "Zhongda Courtyard")
            {
                part.localScale = new Vector3(1.4f, 1, 1.22f);
                part.localPosition = new Vector3(-33.4f, 0, 34.62f);
            }
        }

        private void AlignImportedExterior(Transform importedHall, Transform grounds)
        {
            // The model contains the fountain stonework. Water is generated separately from the same target center.
            foreach (Transform part in importedHall.GetComponentsInChildren<Transform>())
            {
                if (part.name == "八角涌泉池")
                {
                    part.position += new Vector3(SummerCampus.AxisX, 0, SummerCampus.PoolZ - FountainWater.OriginalPoolZ);
                    part.SetParent(details.transform, true);
                    var fountain = new GameObject("Fountain masonry").transform;
                    fountain.SetParent(grounds, false);
                    part.SetParent(fountain, false);
                    SummerCampus.PreservePlazaDepth(fountain);
                }
                else if (part.name == "环岛公路" || (part.name == "Plane tree trunk collision" && part.position.z < -43f))
                    part.gameObject.SetActive(false);
            }
        }

        private void AddRecordedAuditorium()
        {
            var shader = Resources.Load<Shader>("InteriorSurface");
            if (shader == null || !shader.isSupported) return;

            foreach (Transform batch in details.transform)
                if (batch.name.StartsWith("North stage / ", StringComparison.Ordinal)
                    || batch.name.StartsWith("Gallery side 7.078 ", StringComparison.Ordinal))
                    batch.gameObject.SetActive(false);

            var auditorium = new GameObject("Auditorium from recorded views");
            auditorium.transform.SetParent(details.transform, false);
            new AuditoriumPhotoDetails(auditorium.transform, meshes, materials).Build(shader);
        }

        private static string ReadString(BinaryReader reader)
        {
            int length=reader.ReadInt32();if(length<1 || length>1024)throw new InvalidDataException("Campus name length");
            byte[] bytes=reader.ReadBytes(length);if(bytes.Length!=length)throw new EndOfStreamException();return Encoding.UTF8.GetString(bytes);
        }
        private static float ReadFloat(BinaryReader reader)
        {
            float value=reader.ReadSingle();if(float.IsNaN(value)||float.IsInfinity(value))throw new InvalidDataException("Non-finite campus value");return value;
        }
        private void AddLabels()
        {
            var font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei"},80);
            var shader=Resources.Load<Shader>("AuditoriumLabel");if(font==null||shader==null)return;
            font.RequestCharactersInTexture("图书馆前工院中山東南大學",80);
            var material=new Material(shader){mainTexture=font.material.mainTexture};materials.Add(material);
            Label("图书馆",SummerCampus.ToWorld(new Vector3(-55f,10.8f,-119.05f)),0,2.7f,font,material);
            Label("前工院",SummerCampus.ToWorld(new Vector3(123.5f,3.86f,-207.705f)),0,2.9f,font,material);
            Label("中山院",SummerCampus.ToWorld(new Vector3(56.2f,3.16f,-236.916f)),180,2.5f,font,material);
            const string inscription = "東南大學";
            var calligraphy = Font.CreateDynamicFontFromOSFont(new[] { "KaiTi", "STKaiti", "Microsoft YaHei" }, 80);
            if (calligraphy == null) return;
            const string southeastInscription = "東南院";
            calligraphy.RequestCharactersInTexture(inscription + southeastInscription, 80);
            var gold = new Material(shader) { mainTexture = calligraphy.material.mainTexture };
            materials.Add(gold);
            Vector3 gateCenter = SummerCampus.ToWorld(new Vector3(SummerCampus.AxisX, 0, SummerCampus.GateZ));
            for (int i = 0; i < inscription.Length; i++)
                Label(inscription.Substring(i, 1), gateCenter + Vector3.Scale(new Vector3((i - 1.5f) * SummerCampus.GateLetterSpacing,
                    SummerCampus.GateLetterY, SummerCampus.GateLetterZ - SummerCampus.GateZ), SummerCampus.GateDimensions),
                    0, .68f * SummerCampus.GateDimensions.x, calligraphy, gold);
            Vector3 southeast = SummerCampus.ToWorld(SummerCampus.SoutheastSite);
            for (int i = 0; i < southeastInscription.Length; i++)
                Label(southeastInscription.Substring(i, 1), southeast + new Vector3((1 - i) * .94f,3.82f,14.654f),
                    180,.46f,calligraphy,gold);
        }
        private void Label(string text,Vector3 position,float yaw,float width,Font font,Material material)
        {
            var obj=new GameObject(text);obj.transform.SetParent(details.transform,false);
            obj.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            var label=obj.AddComponent<TextMesh>();label.font=font;label.fontSize=80;label.characterSize=.10f;
            label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.color=new Color(.73f,.58f,.30f);label.text=text;
            var renderer=obj.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;
            float measured=renderer.bounds.size.magnitude;if(measured>.01f)obj.transform.localScale=Vector3.one*(width/measured);
        }
        private void ReleaseResources()
        {
            foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);meshes.Clear();
            foreach(var material in materials)if(material!=null)Destroy(material);materials.Clear();
        }
        private void OnDestroy(){Ready=false;ReleaseResources();}
    }
}
