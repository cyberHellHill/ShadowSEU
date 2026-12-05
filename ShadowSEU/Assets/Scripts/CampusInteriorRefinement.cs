using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowSEU
{
    // Repairs the retained imported meshes while keeping the original asset intact.
    public sealed class CampusInteriorRefinement : MonoBehaviour
    {
        private readonly List<Mesh> ownedMeshes=new List<Mesh>();
        private readonly List<Material> ownedMaterials=new List<Material>();
        public int RemovedIndoorTreeTriangles {get;private set;}
        public int RemovedRearRailTriangles {get;private set;}
        public int RemovedLegacyGalleryTriangles {get;private set;}
        public int RepaintedWallSlots {get;private set;}
        public int RemovedFoyerTriangles { get; private set; }
        public int RemovedLegacyAvenueTriangles { get; private set; }

        public void Apply(Transform importedHall)
        {
            foreach(var filter in importedHall.GetComponentsInChildren<MeshFilter>())
            {
                bool trees=filter.name=="庭院树木";
                bool circulation=filter.name=="二楼连通平台";
                bool gallery=filter.name=="双侧楼梯与二楼楼座";
                bool partition = filter.name == "环廊与门洞";
                bool fittings = filter.name == "花瓶与陈设";
                bool plaza = filter.name == "南广场";
                if (!trees && !circulation && !gallery && !partition && !fittings && !plaza) continue;
                var original=filter.sharedMesh;
                if(original==null||!original.isReadable)continue;
                var positions=original.vertices;var matrix=filter.transform.localToWorldMatrix;
                for(int i=0;i<positions.Length;i++)positions[i]=matrix.MultiplyPoint3x4(positions[i]);
                var subsets=new List<int[]>(original.subMeshCount);int removed=0;
                int foyerRemoved = 0;
                for(int sub=0;sub<original.subMeshCount;sub++)
                {
                    var triangles=original.GetTriangles(sub);var kept=new List<int>(triangles.Length);
                    for(int i=0;i<triangles.Length;i+=3)
                    {
                        Vector3 a=positions[triangles[i]],b=positions[triangles[i+1]],c=positions[triangles[i+2]];
                        bool foyer = (partition && InOldFoyer(a) && InOldFoyer(b) && InOldFoyer(c))
                            || (gallery && InOldLeftStair(a) && InOldLeftStair(b) && InOldLeftStair(c))
                            || (circulation && IsOldFoyerDeckCorner(a) && IsOldFoyerDeckCorner(b) && IsOldFoyerDeckCorner(c))
                            || (fittings && InOldFoyerFitting(a) && InOldFoyerFitting(b) && InOldFoyerFitting(c));
                        if (foyer) { foyerRemoved++; continue; }
                        bool discard = (trees && (CrossesHall(a,b,c) || (a.z + b.z + c.z) / 3f < -43f))
                            || (gallery && InOldGallery(a) && InOldGallery(b) && InOldGallery(c))
                            || (circulation && InOldRearRail(a) && InOldRearRail(b) && InOldRearRail(c))
                            || (plaza && IsOldAvenueDetail(a) && IsOldAvenueDetail(b) && IsOldAvenueDetail(c));
                        if(discard){removed++;continue;}
                        kept.Add(triangles[i]);kept.Add(triangles[i+1]);kept.Add(triangles[i+2]);
                    }
                    subsets.Add(kept.ToArray());
                }
                if (removed + foyerRemoved == 0) continue;
                var replacement=Instantiate(original);replacement.name=original.name+" (interior corrected)";
                for(int sub=0;sub<subsets.Count;sub++)replacement.SetTriangles(subsets[sub],sub,false);
                ownedMeshes.Add(replacement);filter.sharedMesh=replacement;
                foreach(var collider in filter.GetComponents<MeshCollider>())
                {collider.sharedMesh=null;collider.sharedMesh=replacement;}
                if(trees)RemovedIndoorTreeTriangles+=removed;
                else if(gallery)RemovedLegacyGalleryTriangles+=removed;
                else if(plaza)RemovedLegacyAvenueTriangles+=removed;
                else RemovedRearRailTriangles+=removed;
                RemovedFoyerTriangles += foyerRemoved;
            }
            foreach(var renderer in importedHall.GetComponentsInChildren<MeshRenderer>())
            {
                if(renderer.name!="环廊与门洞")continue;
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    var material=slots[i];if(material==null||!material.HasProperty("_Color"))continue;
                    Color authored=new Color(183/255f,142/255f,102/255f);
                    Color color=material.color;
                    if(Mathf.Abs(color.r-authored.r)+Mathf.Abs(color.g-authored.g)+Mathf.Abs(color.b-authored.b)>.015f)continue;
                    var plaster=new Material(material){name="Warm plaster above retained timber dado",color=new Color(.72f,.69f,.62f)};
                    plaster.SetFloat("_Finish",0);ownedMaterials.Add(plaster);slots[i]=plaster;RepaintedWallSlots++;
                }
                renderer.sharedMaterials=slots;
            }
            Debug.Log("Interior refinement: tree triangles removed="+RemovedIndoorTreeTriangles+", rear rail triangles removed="+RemovedRearRailTriangles+", obsolete gallery triangles removed="+RemovedLegacyGalleryTriangles+", plaster slots="+RepaintedWallSlots+", foyer triangles removed="+RemovedFoyerTriangles+", old approach triangles removed="+RemovedLegacyAvenueTriangles);
        }

        public static bool CrossesHall(Vector3 a,Vector3 b,Vector3 c)
        {
            Vector3 lo=Vector3.Min(a,Vector3.Min(b,c)),hi=Vector3.Max(a,Vector3.Max(b,c));
            return hi.x> -19.45f&&lo.x<19.45f&&hi.z> -24.48f&&lo.z<24.48f&&hi.y>.05f&&lo.y<30.3f;
        }
        private static bool InOldRearRail(Vector3 point)=>
            Mathf.Abs(point.x)<11.2f&&point.z> -16.75f&&point.z< -16.2f&&point.y>7.04f&&point.y<8.35f;
        private static bool IsOldAvenueDetail(Vector3 point) =>
            point.z < -55f && Mathf.Abs(point.x) < 11.5f && point.y > -.042f && point.y < 8f;
        private static bool InOldGallery(Vector3 point)=>
            Mathf.Abs(point.x)<13.9f&&point.z> -16.8f&&point.z< -9.6f&&point.y>6.85f&&point.y<8.6f;
        private static bool InOldFoyer(Vector3 point) => Mathf.Abs(point.x) < 13.45f
            && point.z > -16.94f && point.z < -16.25f && point.y >= 1.16f && point.y <= 7.07f;
        private static bool InOldLeftStair(Vector3 point) => point.x > -17.82f && point.x < -15.48f
            && point.z > -15.23f && point.z < -5.27f && point.y >= 1.16f && point.y < 8.24f;
        private static bool IsOldFoyerDeckCorner(Vector3 point) => Mathf.Abs(Mathf.Abs(point.x) - 18.625f) < .015f
            && (Mathf.Abs(point.z + 22.935f) < .015f || Mathf.Abs(point.z + 16.405f) < .015f)
            && (Mathf.Abs(point.y - 6.88f) < .015f || Mathf.Abs(point.y - 7.06f) < .015f);
        private static bool InOldFoyerFitting(Vector3 point) => point.y > 1.16f && point.y < 4.43f
            && ((Mathf.Abs(point.x) < 12.2f && point.z > -17.94f && point.z < -16.52f)
                || (point.x < -17.75f && point.z > -20.65f && point.z < -19.37f));

        private void OnDestroy()
        {
            foreach(var mesh in ownedMeshes)if(mesh!=null)Destroy(mesh);
            foreach(var material in ownedMaterials)if(material!=null)Destroy(material);
        }
    }
}
