using UnityEngine;
using System.Collections.Generic;
using System.IO;

namespace ChudSelect
{
    // Source order in Authoring/Source/CombatArt/Pack.ps1.
    internal enum Motif
    {
        Batch=-1, Silk, Rose, Lance, Tide, Cut, Splinters, Star, Fire,
        Edge, Impact, Dust, Comet, Storm, Glow, Leaf, Scratch, Border, Pinions, Window, Folio, Falcon,
        Sap=Leaf, Spark=Star, Chip=Leaf, Diamond=Star, Silver=Rose, Mist=Dust
    }

    internal enum Relic { Crystal, Bell, Rootbreaker, Shale, Breach }

    internal static class CombatArt
    {
        public static void Bind(Material material)
        {
            material.SetTexture("_Brushwork",Resources.Load<Texture2D>("CombatArt/Brushwork"));
        }

        public static Material Paint(Motif motif)
        {
            var m=new Material(Resources.Load<Shader>("CrickDivinityFX"));
            Bind(m);
            if(motif==Motif.Batch)
            {
                m.SetTexture("_Patina",Resources.Load<Texture2D>("Kaiser/RoyalPatina"));
                m.SetTexture("_Parish",Resources.Load<Texture2D>("CombatArt/Parish"));
                m.SetTexture("_Flight",Resources.Load<Texture2D>("CombatArt/Flight"));
            }
            m.SetFloat("_Tile",(int)motif);
            return m;
        }

        sealed class Model
        {
            public readonly Vector3[] positions;
            public readonly Color[] colors;
            public Model(BinaryReader reader)
            {
                int count=reader.ReadInt32();
                positions=new Vector3[3*count];
                colors=new Color[count];
                for(int i=0;i<count;i++)
                {
                    for(int j=0;j<3;j++)
                        positions[3*i+j]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    colors[i]=new Color(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                }
            }
        }
        static Model[] models;

        // Place the exported triangles in the actor's existing draw batch.
        public static void Place(Relic id,Transform root,Vector3 at,Vector3 right,Vector3 up,Vector3 depth,
            Color tint,List<Vector3> vertices,List<Vector4> uv,List<Color> colors,List<int> triangles)
        {
            if(models==null)
            {
                var data=Resources.Load<TextAsset>("CombatArt/Relics");
                using(var reader=new BinaryReader(new MemoryStream(data.bytes)))
                {
                    var loaded=new Model[5];
                    for(int i=0;i<loaded.Length;i++)loaded[i]=new Model(reader);
                    models=loaded;
                }
            }
            Model model=models[(int)id];
            Matrix4x4 matrix=root.worldToLocalMatrix;
            for(int i=0;i<model.positions.Length;i++)
            {
                var p=model.positions[i];
                triangles.Add(vertices.Count);
                vertices.Add(matrix.MultiplyPoint3x4(at+right*p.x+up*p.y+depth*p.z));
                colors.Add(model.colors[i/3]*tint);
                uv?.Add(new Vector4(p.x,p.y,-1,p.z));
            }
        }
    }
}
