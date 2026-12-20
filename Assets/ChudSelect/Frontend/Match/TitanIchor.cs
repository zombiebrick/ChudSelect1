using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // A bounded, tick-driven batch shared by both pincers, the legs and brood.
    sealed class TitanIchor
    {
        struct Burst { public Vector3 at; public int start; public float size; }
        readonly Burst[] bursts=new Burst[10];
        readonly int[] broodSerial=new int[6];
        readonly float[] flash=new float[5];
        int serial,next;
        readonly Transform space;
        readonly MeshRenderer surface;
        readonly Mesh mesh;
        readonly Material ink;
        readonly List<Vector3> v=new List<Vector3>(8000);
        readonly List<Vector4> uv=new List<Vector4>(8000);
        readonly List<Color> colors=new List<Color>(8000);
        readonly List<int> indices=new List<int>(24000);

        public TitanIchor(Transform root)
        {
            space=new GameObject("Chuddle • broken shell and ichor").transform;
            space.SetParent(root,false);
            mesh=new Mesh{name="Hunt wounds",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.MarkDynamic();
            space.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            surface=space.gameObject.AddComponent<MeshRenderer>();
            surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.receiveShadows=false;
            surface.sharedMaterial=ink=CombatArt.Paint(Motif.Batch);
            surface.enabled=false;
        }

        void Spray(Vector3 at,int tick,float size)
        {
            bursts[next]=new Burst{at=at,start=tick,size=size};
            next=(next+1)%bursts.Length;
        }

        void ReadHits(SharedBattle b)
        {
            bool hit=b.Claw.DamageSerial!=serial;
            serial=b.Claw.DamageSerial;
            int freshest=-1;
            for(int i=0;i<b.Limbs.Length;i++)
            {
                var q=b.Limbs[i];
                if(q==null)continue;
                // Guest impact and pose packets can arrive on separate frames.
                if(q.Flash>flash[i] && q.Flash>0)
                {
                    Spray(new Vector3(q.X,q.Deck+q.Y+1,q.Z),b.HuntTick,1);
                    hit=false;
                }
                if(q.Flash>0 && (freshest<0 || q.Flash>flash[freshest]))freshest=i;
                flash[i]=q.Flash;
            }
            if(hit && b.Exposed)
                Spray(new Vector3(b.AimX,b.AimY+1,b.AimZ),b.HuntTick,b.Claw.LastHeavy?1.55f:1.22f);
            else if(hit && freshest>=0)
            {
                var q=b.Limbs[freshest];
                Spray(new Vector3(q.X,q.Deck+q.Y+1,q.Z),b.HuntTick,.82f);
            }
            for(int i=0;i<b.Brood.Length;i++)
            {
                var q=b.Brood[i];
                if(q.DamageSerial==broodSerial[i])continue;
                broodSerial[i]=q.DamageSerial;
                Spray(new Vector3(q.X,b.WalkingFloor(q.X,q.Z)+q.Y+.5f,q.Z),b.HuntTick,.49f);
            }
        }

        void Vertex(Vector3 point,Color tint,float x,float y)
        {
            v.Add(space.InverseTransformPoint(point));
            colors.Add(tint);
            uv.Add(new Vector4(x,y,-1,0));
        }

        // Bulbous nose, long trailing filament and a very bright wet leading edge.
        void Drop(Vector3 p,Vector3 axis,float radius,float length,Color tint)
        {
            Vector3 right=Vector3.Cross(axis,Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized*radius;
            Vector3 up=Vector3.Cross(axis,right);
            int n=v.Count;
            Vertex(p-axis*length,tint*.67f,0,-1);
            Vertex(p+axis*radius,tint+new Color(.33f,.64f,.14f,0),0,1);
            for(int i=0;i<6;i++)
            {
                float angle=i*PI/3;
                Vertex(p+right*Cos(angle)+up*Sin(angle),tint,Cos(angle),Sin(angle));
                int here=n+2+i,there=n+2+(i+1)%6;
                indices.Add(n);indices.Add(here);indices.Add(there);
                indices.Add(n+1);indices.Add(there);indices.Add(here);
            }
        }

        void Draw(Burst wound,float t,SharedBattle b)
        {
            for(int i=0;i<48;i++)
            {
                float a=i*2.4f+wound.start*.37f,f=Repeat(i*.741f,1),k=Repeat(i*.319f,1);
                float u=t-f*.055f;
                if(u<0)continue;
                Vector3 ray=new Vector3(Cos(a),0,Sin(a));
                Vector3 speed=(ray*(3+8*k)+Vector3.up*(1+9*f))*wound.size;
                Vector3 point=wound.at+ray*(wound.size*.55f)+speed*u-Vector3.up*(16*u*u);
                float fade=1-InverseLerp(.42f,1.03f,u);
                float width=(.03f+.085f*f)*wound.size*fade;
                if(width<=0)continue;
                float ground=b.WalkingFloor(point.x,point.z);
                if(point.y<ground)
                {
                    if(ground>wound.at.y || i%3!=0)continue;
                    float land=(speed.y+Sqrt(speed.y*speed.y+64*(wound.at.y-ground)))/32;
                    point=wound.at+ray*(wound.size*.55f)+speed*land;
                    point.y=b.WalkingFloor(point.x,point.z)+.027f;
                    Drop(point,Vector3.down,width*1.7f,.025f,new Color(.09f,.47f,.012f,fade));
                }
                else if(i%8==0)
                {
                    var spin=Quaternion.Euler(360*k+u*530,a*37,360*f-u*300);
                    CombatArt.Place(Relic.Shale,space,point,spin*Vector3.right*width*2,spin*Vector3.up*width,
                        spin*Vector3.forward*width*.6f,new Color(.13f,.48f,.19f,fade),v,uv,colors,indices);
                }
                else
                {
                    float hot=1-InverseLerp(.025f,.27f,u);
                    var color=new Color(.045f+.37f*k+.56f*hot,.57f+.88f*k+1.6f*hot,.018f+.11f*hot,fade);
                    Drop(point,(speed-Vector3.up*(32*u)).normalized,width,width*(1.4f+hot*8),color);
                }
            }
        }

        public void Tick(SharedBattle b,int residual)
        {
            ReadHits(b);
            v.Clear();uv.Clear();colors.Clear();indices.Clear();
            foreach(var wound in bursts)
            {
                int age=b.HuntTick+residual-wound.start;
                if(wound.size>0 && age>=0 && age<66)Draw(wound,age/60f,b);
            }
            surface.enabled=v.Count>0;
            if(!surface.enabled)return;
            mesh.Clear();
            mesh.SetVertices(v);mesh.SetColors(colors);mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
        }

        public void Dispose(){Object.Destroy(mesh);Object.Destroy(ink);}
    }
}
