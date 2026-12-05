using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace ShadowSEU
{
    // Adapted CC0 MakeHuman anatomy. Each avatar owns its Unity meshes; cached
    // immutable arrays avoid disk reads when making a companion or QA actor.
    internal static class AuthoredHumanParts
    {
        private sealed class PartData { internal Vector3[] vertices; internal int[] triangles; }
        private static Dictionary<string,PartData> parts;
        private static bool attempted;
        internal static bool Available { get { Load();return parts!=null; } }
        private static void Load()
        {
            if(attempted)return;attempted=true;
            string path=Path.Combine(Application.streamingAssetsPath,"Human","ShadowHuman.bytes");
            if(!File.Exists(path))return;
            try
            {
                using(var reader=new BinaryReader(File.OpenRead(path)))
                {
                    if(Encoding.ASCII.GetString(reader.ReadBytes(8))!="SSEUHUM1")throw new InvalidDataException();
                    var result=new Dictionary<string,PartData>();int count=reader.ReadInt32();
                    if(count!=4)throw new InvalidDataException();
                    for(int part=0;part<count;part++)
                    {
                        int length=reader.ReadInt32();if(length<1||length>32)throw new InvalidDataException();
                        string name=Encoding.ASCII.GetString(reader.ReadBytes(length));
                        int n=reader.ReadInt32(),indices=reader.ReadInt32();
                        if(n<3||n>20000||indices<3||indices>120000||indices%3!=0)throw new InvalidDataException();
                        var data=new PartData {vertices=new Vector3[n],triangles=new int[indices]};
                        for(int i=0;i<n;i++)data.vertices[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                        for(int i=0;i<indices;i++){data.triangles[i]=reader.ReadInt32();if(data.triangles[i]<0||data.triangles[i]>=n)throw new InvalidDataException();}
                        result.Add(name,data);
                    }
                    foreach(string name in new[]{"Head","Hair","HandLeft","HandRight"})if(!result.ContainsKey(name))throw new InvalidDataException();
                    parts=result;
                }
            }
            catch(Exception error) when(error is IOException||error is ArgumentException)
            { Debug.LogWarning("Human anatomy asset unavailable; retaining fallback body."); }
        }
        internal static Mesh CreateMesh(string name)
        {
            Load();if(parts==null)return null;var data=parts[name];
            var mesh=new Mesh {name="MakeHuman adapted "+name,vertices=data.vertices,triangles=data.triangles};
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}
