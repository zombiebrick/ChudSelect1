using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ChudSelect.Frontend
{
    // One cache on the match root. Static props share meshes. Each moving unit gets a private skeleton.
    public sealed class AramProps : MonoBehaviour
    {
        readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
        readonly WaveSkin[] skins=new WaveSkin[2];
        readonly Material[] palettes=new Material[2];
        Material jade,ford;
        readonly Material[] monuments=new Material[2];

        public static GameObject Create(Transform parent,string kind,int team)
        {
            var model=kind switch {
                "chuddle"=>ParishPiece.Model.Chuddle,
                "knight"=>ParishPiece.Model.BrickKnight,
                "nexus"=>team==0?ParishPiece.Model.GroveNexus:ParishPiece.Model.ParishNexus,
                "turret"=>team==0?ParishPiece.Model.GroveTower:ParishPiece.Model.ParishTower,
                "ford"=>ParishPiece.Model.Ford,
                _=>throw new System.ArgumentException(kind)
            };
            return ParishAssets.Spawn(model,parent).gameObject;
        }
        internal WaveRig Attach(GameObject unit,ParishPiece.Model model)
        {
            int team=(int)model%2;
            bool wave=(int)model<2;
            string kind=model==ParishPiece.Model.Ford?"ford":(int)model>=4?"nexus":"turret";
            if(!palettes[team])
            {
                var mat=new Material(Resources.Load<Shader>("AramProps/Votive"));
                mat.SetFloat("_City",team);
                mat.SetTexture("_Patina",Resources.Load<Texture2D>("DanielHarbour/Patina"));
                mat.enableInstancing=true;
                palettes[team]=mat;
            }
            if(wave)
            {
                skins[team]??=new WaveSkin(team==0?"Chuddle2":"Knight2");
                if(team==0 && !jade)
                {
                    jade=new Material(Resources.Load<Shader>("AramProps/ChuddleJade"));
                    jade.SetTexture("_Face",Resources.Load<Texture2D>("AramProps/ChuddleFace"));
                }
                return skins[team].Spawn(unit.transform,team==0?jade:palettes[team]);
            }
            if(team==1 && (kind=="nexus" || kind=="turret"))kind+="City";
            if(!meshes.TryGetValue(kind,out var mesh))
                meshes[kind]=mesh=Load(kind);
            unit.AddComponent<MeshFilter>().sharedMesh=mesh;
            if(kind=="ford" && !ford)
            {
                ford=new Material(palettes[team]);
                ford.SetFloat("_Ford",1);
            }
            if(kind!="ford" && !monuments[team])
            {
                monuments[team]=new Material(palettes[team]);
                monuments[team].SetFloat("_Monument",1);
            }
            unit.AddComponent<MeshRenderer>().sharedMaterial=kind=="ford"?ford:monuments[team];
            return null;
        }


        static Mesh Load(string kind)
        {
            var data=Resources.Load<TextAsset>("AramProps/"+kind);
            if(!data)throw new System.InvalidOperationException("Missing ARAM model "+kind);
            using(var r=new BinaryReader(new MemoryStream(data.bytes)))
            {
                int count=r.ReadInt32();
                if(count<0)
                {
                    // Sentinels use continuous indexed skins with per-vertex enamel.
                    var positions=new Vector3[-count];
                    var colors=new Color32[-count];
                    var faces=new int[r.ReadInt32()*3];
                    for(int i=0;i<positions.Length;i++)
                    {
                        positions[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        colors[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),(byte)(32+r.ReadByte()*223/255));
                    }
                    for(int i=0;i<faces.Length;i++)faces[i]=r.ReadUInt16();
                    var sculpture=new Mesh{name=kind,vertices=positions,colors32=colors,triangles=faces};
                    sculpture.RecalculateNormals();
                    sculpture.UploadMeshData(true);
                    return sculpture;
                }
                int n=count*3;
                var p=new List<Vector3>();
                var c=new List<Color32>();
                var vertices=new Dictionary<Vector3,int>();
                var t=new int[n];
                for(int i=0;i<n;)
                {
                    Color32 paint=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                    for(int j=0;j<3;j++,i++)
                    {
                        var point=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        if(!vertices.TryGetValue(point,out int index))
                        {
                            index=p.Count;
                            vertices.Add(point,index);
                            p.Add(point);
                            c.Add(paint);
                        }
                        t[i]=index;
                    }
                }
                var mesh=new Mesh{name=kind,vertices=p.ToArray(),colors32=c.ToArray(),triangles=t};
                mesh.RecalculateNormals();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        void OnDestroy()
        {
            foreach(var s in skins)if(s!=null)Destroy(s.Mesh);
            foreach(var m in meshes.Values)Destroy(m);
            foreach(var p in palettes)if(p)Destroy(p);
            if(jade)Destroy(jade);
            if(ford)Destroy(ford);
            foreach(var m in monuments)if(m)Destroy(m);
        }
    }
}
