using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // A short world-space history of the two edges of the actual striking head.
    // A narrow hot lip cools to an inner bronze streak as the bell moves away.
    sealed class MaceWake : System.IDisposable
    {
        const int Samples=24, Rails=5, Divisions=5, Rows=(Samples-1)*Divisions+1;
        readonly Vector3[] center=new Vector3[Samples],axis=new Vector3[Samples],vertices=new Vector3[Rows*Rails];
        readonly float[] stamp=new float[Samples];
        readonly Color[] colors=new Color[Rows*Rails];
        readonly Mesh mesh;
        readonly MeshRenderer surface;
        readonly Transform space;
        int count,serial;
        float elapsed;
        static readonly float[] cuts={-1.62f,-.89f,.19f,.47f,.62f};

        public MaceWake(Transform parent,Material material)
        {
            var obj=new GameObject("Royal • edge wake");
            space=obj.transform;
            space.SetParent(parent,false);
            mesh=new Mesh{name="Royal • edge wake"};
            mesh.MarkDynamic();
            var uv=new Vector2[vertices.Length];
            var indices=new int[(Rows-1)*(Rails-1)*6];
            int t=0;
            for(int i=0;i<Rows;i++)
                for(int r=0;r<Rails;r++)
                {
                    int a=i*Rails+r;
                    uv[a]=new Vector2(i/(Rows-1f),r==3?.5f:.28f);
                    if(i==0 || r==0)continue;
                    indices[t++]=a;indices[t++]=a-1;indices[t++]=a-Rails;
                    indices[t++]=a-1;indices[t++]=a-Rails-1;indices[t++]=a-Rails;
                }
            mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=indices;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            surface=obj.AddComponent<MeshRenderer>();
            surface.sharedMaterial=material;
            surface.receiveShadows=false;
            surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.enabled=false;
        }

        public void Sample(BattlePlayer p,Vector3 bell,Vector3 shaft,float dt)
        {
            elapsed+=dt;
            if(serial!=p.Cast || p.ClashTicks>0 || p.Hp<=0)count=0;
            serial=p.Cast;
            bool overhead=p.MaceSwing==0;
            float life=overhead?.157f:.18f;
            while(count>0 && elapsed-stamp[count-1]>life)count--;
            int remaining=p.MaceContact-p.MaceFrame;
            if(p.MaceSwing!=3 && p.MaceFrame>=0 && p.ClashTicks==0 && p.Hp>0 && remaining<=6 && remaining>=(overhead?0:-6)
                && (count==0 || (center[0]-bell).sqrMagnitude>.0009f))
            {
                count=Min(Samples,count+1);
                for(int j=count-1;j>0;j--)
                {
                    center[j]=center[j-1];axis[j]=axis[j-1];stamp[j]=stamp[j-1];
                }
                center[0]=bell;axis[0]=shaft;stamp[0]=elapsed;
            }
            surface.enabled=count>1;
            if(count<2)return;
            for(int i=0;i<Rows;i++)
            {
                int j=Min(i/Divisions,count-2);
                float u=Clamp01(i/(float)Divisions-j);
                // Interpolate the curved edge through actual head samples. Chord
                // lengths bound tangents as the weapon brakes at contact.
                Vector3 a0=center[j],a1=center[j+1];
                float span=Vector3.Distance(a0,a1);
                var t0=(a1-center[Max(0,j-1)]).normalized*span;
                var t1=(center[Min(count-1,j+2)]-a0).normalized*span;
                var line=Vector3.Lerp(a0,a1,u*u*(3-2*u))+u*(1-u)*((1-u)*t0-u*t1);
                var dir=Vector3.Slerp(axis[j],axis[j+1],u);
                float a=1-Clamp01((elapsed-Lerp(stamp[j],stamp[j+1],u))/life);
                float tail=Clamp01(1-i/(float)((count-1)*Divisions));
                float energy=a*SmoothStep(0,1,tail/.85f);
                if(overhead && remaining<=0)energy*=.58f*Clamp01(1+remaining/6f);
                for(int r=0;r<Rails;r++)
                {
                    int k=i*Rails+r;
                    vertices[k]=space.InverseTransformPoint(line+dir*Lerp(.31f,cuts[r],a*Sqrt(tail)));
                    var tint=overhead?new Color(1,.33f,.045f):new Color(.06f,.89f,.48f);
                    if(r==3)tint=Color.Lerp(tint,Color.white,.33f);
                    tint.a=(r==0 || r==4)?0:energy*(r==3?.68f:r==2?.49f:.15f);
                    colors[k]=tint;
                }
            }
            mesh.vertices=vertices;mesh.colors=colors;mesh.RecalculateBounds();
        }

        public void Dispose()
        {
            if(space)Object.Destroy(space.gameObject);
            Object.Destroy(mesh);
        }
    }

    // The outline and fill share the same perimeter. No per-frame mesh allocation.
    sealed class MaceArea : System.IDisposable
    {
        const int Edges=48;
        readonly Mesh mesh=new Mesh{name="Crick • cast area"};
        readonly MeshRenderer surface;
        readonly Vector3[] points=new Vector3[Edges*2+1];
        readonly Color[] colors=new Color[Edges*2+1];
        public MaceArea(Transform root,Material mat)
        {
            var obj=new GameObject(mesh.name);
            obj.transform.SetParent(root,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            surface=obj.AddComponent<MeshRenderer>();
            surface.sharedMaterial=mat;
            surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.enabled=false;
            var uv=new Vector2[points.Length];
            var faces=new int[Edges*9];
            for(int i=0;i<Edges;i++)
            {
                int a=1+i*2,b=1+((i+1)%Edges)*2,t=i*9;
                faces[t]=0;faces[t+1]=a;faces[t+2]=b;
                faces[t+3]=a;faces[t+4]=a+1;faces[t+5]=b;
                faces[t+6]=b;faces[t+7]=a+1;faces[t+8]=b+1;
                uv[a]=new Vector2(0,.26f);uv[a+1]=new Vector2(0,.45f);
            }
            uv[0]=new Vector2(0,.29f);
            mesh.MarkDynamic();mesh.vertices=points;mesh.triangles=faces;mesh.uv=uv;
        }
        public void Sample(BattlePlayer p,Color team)
        {
            surface.enabled=p.MaceWindup && p.ClashTicks==0 && p.Hp>0;
            if(!surface.enabled)return;
            surface.transform.SetPositionAndRotation(new Vector3(p.X,.088f,p.Z),Quaternion.Euler(0,p.Yaw,0));
            float u=p.MaceFrame/(float)p.MaceContact;
            bool q=p.MaceSwing==0,e=p.MaceSwing==3;
            float length=SharedBattle.FaultLength,width=SharedBattle.FaultHalfWidth;
            points[0]=Vector3.forward*(q?length/2:e?0:1.7f);
            var tint=Color.Lerp(team,e?new Color(.15f,.91f,1):new Color(1,.49f,.085f),.55f);
            tint.a=.21f+u*u*.24f;
            colors[0]=tint;
            for(int i=0;i<Edges;i++)
            {
                Vector3 edge;
                if(q)
                {
                    float t=i%12/12f;
                    edge=i<12?new Vector3(-width,0,length*t):
                         i<24?new Vector3(width*(2*t-1),0,length):
                         i<36?new Vector3(width,0,length*(1-t)):
                         new Vector3(width*(1-2*t),0,0);
                }
                else
                {
                    float a=e?i*(2*PI/Edges):Acos(.18f)*(2*i/(Edges-2f)-1);
                    edge=!e && i==Edges-1?Vector3.zero:new Vector3(Sin(a),0,Cos(a))*(e?SharedBattle.WardRadius:SharedBattle.MaceReach);
                }
                int k=1+i*2;
                points[k]=Vector3.Lerp(edge,points[0],.035f+.015f*u);
                points[k+1]=edge;
                colors[k]=colors[k+1]=tint;
                colors[k+1].a=.54f+.32f*u;
            }
            mesh.vertices=points;mesh.colors=colors;mesh.RecalculateBounds();
        }
        public void Dispose(){Object.Destroy(mesh);if(surface)Object.Destroy(surface.gameObject);}
    }
}
