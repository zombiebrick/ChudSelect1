using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // One dynamic batch. All motifs use simulation time so paused frames hold still.
    internal sealed class CrickDivinity : System.IDisposable
    {
        static readonly Color Gold=new Color(1,.44f,.055f),Ice=new Color(.025f,.68f,1),Ivory=new Color(1,.86f,.49f);
        static readonly Vector3 Up=Vector3.up;
        readonly List<Vector3> points=new List<Vector3>(416);
        readonly List<Vector4> uv=new List<Vector4>(416);
        readonly List<Vector2> offsets=new List<Vector2>(416);
        readonly List<Color> colors=new List<Color>(416);
        readonly List<int> indices=new List<int>(432);
        readonly Mesh mesh;
        readonly Material material;
        readonly MeshRenderer surface;
        readonly Light lamp;
        readonly Transform space;
        int serial,previous=-1,hits,swing;
        bool struck,confirmed,interrupted;
        Vector3 origin,forward,feet;
        Matrix4x4 local;

        public CrickDivinity(Transform root)
        {
            var obj=new GameObject("Crick • solar regalia");
            space=obj.transform;
            space.SetParent(root,false);
            mesh=new Mesh{name="Solar regalia"};
            mesh.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            surface=obj.AddComponent<MeshRenderer>();
            surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.receiveShadows=false;
            material=CombatArt.Paint(Motif.Batch);
            surface.sharedMaterial=material;
            lamp=new GameObject("Bell radiance").AddComponent<Light>();
            lamp.transform.SetParent(space,false);
            lamp.type=LightType.Point;
            lamp.shadows=LightShadows.None;
            lamp.enabled=surface.enabled=false;
        }

        public void Dispose()
        {
            if(space)Object.Destroy(space.gameObject);
            Object.Destroy(mesh);
            Object.Destroy(material);
        }

        public void Sample(BattlePlayer p,Vector3 bell,Vector3 shaft,float dt)
        {
            int frame=p.MaceFrame;
            bool cancel=frame<0 || p.ClashTicks>0 || p.Hp<=0;
            bool restart=serial!=p.Cast || frame<previous || swing!=p.MaceSwing || previous<0;
            if(restart)struck=confirmed=interrupted=false;
            if(cancel)interrupted=true;
            bool hit=!restart && p.Hits>hits;
            serial=p.Cast; hits=p.Hits; swing=p.MaceSwing; previous=frame;
            bool e=swing==3,heavy=e || swing==0;
            int age=frame-p.MaceContact;
            if(interrupted || age>(e?47:heavy?60:20))
            {
                lamp.enabled=surface.enabled=false;
                return;
            }
            offsets.Clear(); points.Clear(); colors.Clear(); uv.Clear(); indices.Clear();
            local=space.worldToLocalMatrix;
            Vector3 facing=Quaternion.Euler(0,p.Yaw,0)*Vector3.forward;
            if(age<0)
            {
                float t=frame/(float)p.MaceContact;
                float charge=SmoothStep(0,1,t)*(heavy?1:.46f);
                float radius=(heavy?1.08f:.65f)*(1-.36f*t*t*t);
                Card(Motif.Window,bell,radius,radius,charge,1.65f,t*1.45f);
                Card(Motif.Star,bell+shaft*.14f,.94f,.94f,charge*charge,3);
                LightAt(bell,Gold,charge*3,3);
            }
            else
            {
                if(!struck)
                {
                    struck=true;
                    origin=bell;
                    feet=new Vector3(p.X,.13f,p.Z);
                    forward=facing;
                }
                if(age<=5 && hit)confirmed=true;
                float t=Clamp01(age/(e?48f:heavy?61f:21f));
                float fade=1-SmoothStep(0,1,t);
                float flash=Pow(Clamp01(1-age/15f),2);
                float power=confirmed?1.25f:.77f;
                Vector3 core=origin+Up*(heavy?.28f:0);
                LightAt(core+Up*.7f,e?Ice:Gold,power*(14*flash+3*fade),heavy?6:3);
                if(heavy)
                {
                    Vector3 floor=new Vector3(origin.x,.16f,origin.z);
                    Ground(Motif.Window,floor,1.7f+.35f*t,fade*.85f,-t*.9f);
                    if(e)
                    {
                        float spread=1-Pow(1-Clamp01(t*2),3);
                        float radius=Min(SharedBattle.WardRadius,(age/60f+.035f)/.058f);
                        Ground(Motif.Tide,feet+Up*.14f,radius*1.04f,fade,t*1.8f);
                        float lift=SmoothStep(0,1,age/10f);
                        Vector3 right=Vector3.Cross(Up,forward);
                        // Rise from the shoulder line, leaving the centre clear for the helm.
                        // Split the baked pair at the empty seam. In rear view each
                        // metal clasp stays outside the helmet and held mace.
                        float half=1.03f+1.14f*spread;
                        Vector3 shoulder=feet-forward*.55f+Up*(1.85f+1.18f*lift);
                        for(int side=-1;side<=1;side+=2)
                            Quad(Motif.Pinions,shoulder+right*side*(half+.72f),
                                right*half,Up*(1.05f+1.3f*lift)-forward*.42f,
                                Vector2.zero,Vector2.zero,fade*(.18f+.78f*lift),1.18f,side);
                    }
                    float height=e?3.4f:2.45f;
                    Card(Motif.Lance,floor+Up*(height*.77f),height*.47f,height,
                        Clamp01(1-age/24f)*.65f,1.8f);
                }
                if(confirmed)
                    Card(Motif.Impact,core,heavy?1.95f:1.21f,heavy?1.45f:.85f,flash,2.8f);
                else if(!heavy)
                    Card(Motif.Star,core,.76f,.76f,flash*.58f,1.45f);
            }
            if(points.Count==0){surface.enabled=false;return;}
            mesh.Clear();
            mesh.SetVertices(points); mesh.SetColors(colors); mesh.SetUVs(0,uv); mesh.SetUVs(1,offsets);
            mesh.SetTriangles(indices,0);
            mesh.bounds=new Bounds(mesh.bounds.center,mesh.bounds.size+Vector3.one*16);
            surface.enabled=true;
        }

        void LightAt(Vector3 at,Color color,float intensity,float range)
        {
            lamp.transform.position=at;
            lamp.color=color;
            lamp.intensity=intensity;
            lamp.range=range;
            lamp.enabled=intensity>.04f;
        }

        void Card(Motif art,Vector3 center,float width,float height,float alpha,float light,float angle=0)
        {
            var x=new Vector2(Cos(angle),Sin(angle));
            Quad(art,center,Vector3.zero,Vector3.zero,x*width,new Vector2(-x.y,x.x)*height,alpha,light);
        }

        void Ground(Motif art,Vector3 center,float radius,float alpha,float angle)
        {
            Vector3 x=Quaternion.Euler(0,angle*Rad2Deg,0)*Vector3.right*radius;
            Quad(art,center,x,Vector3.Cross(x,Up),Vector2.zero,Vector2.zero,alpha,1.65f);
        }

        void Quad(Motif art,Vector3 center,Vector3 x,Vector3 y,Vector2 dx,Vector2 dy,float alpha,float light,int side=0)
        {
            if(alpha<.005f)return;
            int n=points.Count;
            for(int i=0;i<4;i++)
            {
                int u=i%2,v=i/2;
                points.Add(local.MultiplyPoint3x4(center+x*(2*u-1)+y*(2*v-1)));
                offsets.Add(dx*(2*u-1)+dy*(2*v-1));
                float imageX=side==0?u:(side<0?u*.5f:.5f+u*.5f);
                uv.Add(new Vector4(imageX,v,(int)art,1));
                var tint=art==Motif.Pinions || art==Motif.Window?Color.white:
                    art==Motif.Tide?Ice:art==Motif.Impact?Ivory:Gold;
                colors.Add(new Color(tint.r*light,tint.g*light,tint.b*light,alpha));
            }
            indices.Add(n);indices.Add(n+1);indices.Add(n+2);
            indices.Add(n+2);indices.Add(n+1);indices.Add(n+3);
        }
    }
}
