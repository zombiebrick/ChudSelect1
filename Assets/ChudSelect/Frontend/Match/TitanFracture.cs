using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static UnityEngine.Object;

namespace ChudSelect.Frontend
{
    // Match-local retessellation of the Blender meadow. The simulation owns the
    // profile, overlap rules and order of cuts. No render-time collision proxy.
    sealed class TitanFracture
    {
        const int N=385;
        const float Step=.375f, Edge=72;
        readonly SharedBattle battle;
        readonly MeshFilter meadow;
        readonly Mesh original, terrain, rubble;
        readonly GameObject lip;
        readonly Material stone;
        readonly Material schist;
        readonly GameObject faults;
        readonly Texture2D field;
        readonly Color32[] mask=new Color32[N*N];
        readonly float[] elevations=new float[N*N];
        readonly HashSet<int> occupied=new HashSet<int>();
        readonly Vector3[] vertices=new Vector3[N*N];
        readonly List<Vector3> chips=new List<Vector3>();
        readonly List<int> faces=new List<int>();
        readonly Vector3[] ring=new Vector3[15];
        int applied;

        public TitanFracture(MeshRenderer renderer,SharedBattle b)
        {
            battle=b;
            meadow=renderer.GetComponent<MeshFilter>();
            original=meadow.sharedMesh;
            terrain=new Mesh{name="Excavated meadow",indexFormat=IndexFormat.UInt32};
            terrain.MarkDynamic();
            var inverse=meadow.transform.worldToLocalMatrix;
            var uv=new Vector2[N*N];
            var triangles=new List<int>(N*N*5);
            for(int z=0;z<N;z++)
            for(int x=0;x<N;x++)
            {
                int i=z*N+x;
                float u=x*Step-Edge,v=z*Step-Edge;
                float relief=SharedBattle.Relief(u,v);
                elevations[i]=relief;
                mask[i]=new Color(0,0,0,(relief+2)/8);
                vertices[i]=inverse.MultiplyPoint3x4(new Vector3(u,Excavate(i,u,v,relief),v));
                uv[i]=new Vector2(.5f+u/143,.5f+v/143);
                if(x==N-1 || z==N-1 || u*u+v*v>71.2f*71.2f)continue;
                triangles.Add(i);triangles.Add(i+N);triangles.Add(i+1);
                triangles.Add(i+1);triangles.Add(i+N);triangles.Add(i+N+1);
            }
            terrain.vertices=vertices;terrain.uv=uv;
            terrain.SetTriangles(triangles,0);
            terrain.RecalculateNormals();
            meadow.sharedMesh=terrain;
            field=new Texture2D(N,N,TextureFormat.RGBA32,false,true){
                name="Crushed grass and torn paving",wrapMode=TextureWrapMode.Clamp};
            field.SetPixels32(mask);field.Apply(false);
            Shader.SetGlobalTexture("_TitanCut",field);
            Shader.SetGlobalFloat("_TitanExcavation",1);

            lip=new GameObject("Upturned flagstones");
            lip.layer=renderer.gameObject.layer;
            rubble=new Mesh{name=lip.name,indexFormat=IndexFormat.UInt32};
            lip.AddComponent<MeshFilter>().sharedMesh=rubble;
            stone=new Material(Resources.Load<Shader>("Titan/Vespers"));
            stone.SetTexture("_Patina",Resources.Load<Texture2D>("DanielHarbour/Patina"));
            stone.SetTexture("_Stone",Resources.Load<Texture2D>("Titan/Fossil"));
            stone.SetColor("_Tint",new Color(.68f,.54f,.41f));
            stone.SetFloat("_Kind",3);
            lip.AddComponent<MeshRenderer>().sharedMaterial=stone;
            if(b.Trial==0)
            {
                faults=Instantiate(Resources.Load<GameObject>("Titan/Ravine"));
                schist=new Material(Resources.Load<Shader>("Titan/Schist"));
                schist.SetTexture("_Stone",stone.GetTexture("_Stone"));
                schist.SetTexture("_Patina",stone.GetTexture("_Patina"));
                foreach(var r in faults.GetComponentsInChildren<MeshRenderer>())
                {
                    r.sharedMaterial=schist;
                    r.gameObject.layer=renderer.gameObject.layer;
                    r.localBounds=new Bounds(r.localBounds.center,r.localBounds.size+Vector3.one*16);
                }
            }
        }

        float Excavate(int i,float x,float z,float height)
        {
            float radius=battle.RavineRadius(x,z);
            if(radius>=1.4f)return height;
            // Retain the rim elevation for the Blender cliff shader while pulling
            // the underlying meadow and ground cover beneath the shaft.
            var pixel=mask[i];
            pixel.a=(byte)RoundToInt(255*Clamp01((height+2)/8));
            if(radius<1.13f)pixel.r=255;
            mask[i]=pixel;
            return height-11*SmoothStep(0,1,InverseLerp(1.13f,.82f,radius));
        }

        public void Present()
        {
            if(applied==battle.Scars.Count)return;
            var inverse=meadow.transform.worldToLocalMatrix;
            while(applied<battle.Scars.Count)
            {
                var s=battle.Scars[applied++];
                int r=CeilToInt(s.Radius*1.32f/Step)+1;
                int cx=RoundToInt((s.X+Edge)/Step),cz=RoundToInt((s.Z+Edge)/Step);
                for(int z=Max(0,cz-r);z<=Min(N-1,cz+r);z++)
                for(int x=Max(0,cx-r);x<=Min(N-1,cx+r);x++)
                {
                    float u=x*Step-Edge,v=z*Step-Edge;
                    int i=z*N+x;
                    float y=battle.ScarHeight(u,v);
                    elevations[i]=y;
                    vertices[i]=inverse.MultiplyPoint3x4(new Vector3(u,Excavate(i,u,v,y),v));
                    var delta=new Vector2(u-s.X,v-s.Z)/(s.Radius*1.32f);
                    float depth=1-delta.magnitude;
                    if(depth>mask[i].r/255f)
                        mask[i]=new Color(depth,.5f+.5f*delta.x,.5f+.5f*delta.y,mask[i].a/255f);
                }
            }
            terrain.vertices=vertices;terrain.RecalculateNormals();terrain.RecalculateBounds();
            field.SetPixels32(mask);field.Apply(false);
            // Re-seat even old paving in a fresh cut. Skip buried rims.
            chips.Clear();faces.Clear();occupied.Clear();
            int index=0;
            foreach(var s in battle.Scars)BreakPaving(s,index++);
            rubble.Clear();
            rubble.SetVertices(chips);rubble.SetTriangles(faces,0);rubble.RecalculateNormals();
        }

        void BreakPaving(SharedBattle.Scar s,int index)
        {
            var random=new System.Random(index*113+s.Tick);
            float R()=>(float)random.NextDouble();
            int count=RoundToInt(s.Radius*7);
            for(int j=0;j<count;j++)
            {
                float a=2*PI*(j+.6f*R())/count;
                var outwards=new Vector3(Cos(a),0,Sin(a));
                var tangent=new Vector3(-outwards.z,0,outwards.x);
                var p=new Vector3(s.X,0,s.Z)+outwards*(s.Radius*(.7f+.27f*R()));
                float size=.13f+.43f*R(),slope=.26f+.78f*R();
                int cell=Clamp(RoundToInt((p.x+Edge)/Step),0,N-1)
                    +N*Clamp(RoundToInt((p.z+Edge)/Step),0,N-1);
                p.y=elevations[cell];
                bool emit=p.y>=0 && p.x*p.x+p.z*p.z<70*70 && !battle.InRavine(p.x,p.z) && occupied.Add(cell);
                // Sheared uneven pentagons with a chipped bevel and buried foot.
                for(int k=0;k<5;k++)
                {
                    float t=(k+.31f*R())*2*PI/5;
                    var corner=(outwards*Cos(t)+tangent*Sin(t)*.82f)*size;
                    float h=size*(.29f+.23f*R()-Cos(t)*slope);
                    ring[k]=p+corner-Vector3.up*(size+.19f);
                    ring[k+5]=p+corner+Vector3.up*h;
                    ring[k+10]=p+corner*.84f+Vector3.up*(h+.12f*size);
                }
                if(!emit)continue;
                for(int k=0;k<10;k++)
                {
                    int l=k%5==4?k-4:k+1;
                    Triangle(k,k+5,l);Triangle(l,k+5,l+5);
                }
                for(int k=11;k<14;k++)Triangle(10,k+1,k);
            }
        }

        void Triangle(int a,int b,int c)
        {
            int i=chips.Count;
            chips.Add(ring[a]);chips.Add(ring[b]);chips.Add(ring[c]);
            faces.Add(i);faces.Add(i+1);faces.Add(i+2);
        }

        public void Dispose()
        {
            if(meadow && meadow.sharedMesh==terrain)meadow.sharedMesh=original;
            if(Shader.GetGlobalTexture("_TitanCut")==field)
            {
                Shader.SetGlobalFloat("_TitanExcavation",0);
                Shader.SetGlobalTexture("_TitanCut",null);
            }
            Destroy(field);Destroy(terrain);Destroy(lip);Destroy(rubble);Destroy(stone);
            if(faults)Destroy(faults);
            if(schist)Destroy(schist);
        }
    }
}
