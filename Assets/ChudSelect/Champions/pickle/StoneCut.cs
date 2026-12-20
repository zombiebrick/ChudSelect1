using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    // One transient mesh per wielder, including overlapping cuts. Keep impacts in
    // world coordinates so network interpolation cannot drag the scar along.
    internal sealed partial class StoneCut
    {
        const int Life=82;
        struct Cut
        {
            public Vector3 at, along, across;
            public int ticks;
            public uint seed;
            public float stone,furrow;
            public bool empowered;
            public int style, delay, front;
        }
        readonly Cut[] cuts=new Cut[10];
        readonly PickleController owner;
        readonly List<Vector3> vertices=new List<Vector3>(4096);
        readonly List<Vector3> uv=new List<Vector3>(4096);
        readonly List<Color> tint=new List<Color>(4096);
        readonly List<int> triangles=new List<int>(16384);
        static readonly Vector3 Up=Vector3.up;
        int next;
        uint noise;
        AudioSource thud;
        Vector3 lastTip;
        int stop,charging;
        internal bool HoldPose=>stop>0 && owner.State.Action==ActionId.Blade && owner.State.Wind<=0;
        int plantStroke;
        float contactPitch=1;
        internal int Strikes {get;private set;}
        internal float Recoil {get;private set;}
        Mesh mesh;
        MeshRenderer renderer;
        Material material;
        Matrix4x4 local;

        internal StoneCut(PickleController owner)
        {
            this.owner=owner;
        }

        internal void Step()
        {
            if(stop>0)stop--;
            for(int i=0;i<cuts.Length;i++)
            {
                if(cuts[i].delay>0)
                {
                    if(--cuts[i].delay==0)
                    {
                        Shower(cuts[i]);
                        if(thud)SloanMix.Play(thud,"Fault",.135f,contactPitch);
                    }
                }
                else if(cuts[i].ticks>0)
                {
                    int age=Life- --cuts[i].ticks;
                    if(cuts[i].style==4 && age<=PickleCombat.SlamWaveTicks &&
                       (age%3==0 || age==PickleCombat.SlamWaveTicks))
                    {
                        // Place the existing world-space emitter at the current
                        // damage front. A zero furrow disables its legacy offset.
                        var front=cuts[i];
                        front.at+=front.along*(front.furrow*age/PickleCombat.SlamWaveTicks);
                        front.furrow=0;
                        Shower(front,age);
                    }
                }
            }
            Recoil=Max(0,Recoil-.019f);
            var state=owner.State;
            // The cutting edge crosses the target before it bites into the
            // ground behind Sloan. Cancel the second sound on interruption.
            if(plantStroke!=0)
            {
                if(state.Action!=ActionId.Blade || state.Combo!=plantStroke)plantStroke=0;
                else if(state.BladeAge>=PickleCombat.Contact(plantStroke)+12)
                {
                    if(state.Height<=.48 && thud)SloanMix.Play(thud,"Ground"+plantStroke,.58f,contactPitch);
                    plantStroke=0;
                }
            }
            charging=state.Charging?charging+1:0;
            var tip=owner.BladeTip;
            var velocity=tip-lastTip;
            lastTip=tip;
            // The far edge bites into the ground after passing the target.
            // This second mark is cosmetic and never adds a damage event.
            if(state.Action==ActionId.Blade && state.Combo>=1 && state.Combo<=3 &&
                state.BladeAge==54 && state.Height<.18)
            {
                var plant=tip;
                plant.y=owner.Origin.y+.025f;
                var pull=Vector3.ProjectOnPlane(velocity,Up);
                pull=pull.sqrMagnitude>.0001f?pull.normalized:-owner.transform.forward;
                cuts[next]=new Cut{at=plant,along=pull,across=Vector3.Cross(Up,pull),
                    ticks=Life,style=0,seed=unchecked((uint)state.Tick*2654435761u+53u),
                    stone=SmoothStep(.16f,.94f,InverseLerp(-40,20,plant.z))};
                next=(next+1)%cuts.Length;
                Recoil=Max(Recoil,.044f);
            }
            foreach(var e in state.Events)
            {
                // The aggregate cue fires once even when the swing hits several victims.
                if(e.Kind!=ActionId.Blade || e.Target!=0 || e.Raw>0)continue;

                Strikes++;
                bool heavy=state.EmpoweredSwing;
                stop=heavy?6:state.Combo>=3?4:3;
                Recoil=heavy?.174f:state.Combo==3?.092f:.055f;
                if(!thud)
                {
                    thud=owner.gameObject.AddComponent<AudioSource>();
                    thud.playOnAwake=false;
                    thud.spatialBlend=1;thud.dopplerLevel=0;
                    thud.minDistance=9;thud.maxDistance=27;
                    thud.rolloffMode=AudioRolloffMode.Linear;
                }
                if(state.Combo>=1 && state.Combo<=3)
                {
                    contactPitch=1+.021f*Sin(state.Tick*.4f);
                    plantStroke=state.Combo;
                }
                else if(state.Combo==4)
                {
                    float charge=Clamp01(state.ChargeAge/(float)PickleCombat.ChargeTicks);
                    SloanMix.Play(thud,"Charged",.79f,1+.018f*Sin(state.Tick*.4f));
                    if(state.Height<=.48)SloanMix.Play(thud,"Tear",.31f+.23f*charge,1.13f-.24f*charge);
                }
                else
                {
                    contactPitch=(heavy?.74f:.93f)+.055f*Sin(state.Combo*2.4f)+.025f*Sin(state.Tick*.4f);
                    SloanMix.Play(thud,"Crush",heavy?.4f:.18f,contactPitch);
                    SloanMix.Play(thud,"Weight",heavy?.55f:.22f,contactPitch);
                    SloanMix.Play(thud,"Contact",heavy?.46f:.29f,contactPitch);
                }
                if(state.Height>.48)break;
                Vector3 forward=new Vector3(e.Forward.X,0,e.Forward.Y).normalized;
                if(forward.sqrMagnitude<.1f)forward=owner.transform.forward;
                var right=Vector3.Cross(Up,forward);
                var reach=tip-owner.transform.position;
                float offset=Clamp(Vector3.Dot(reach,right),-.82f,.82f);
                var origin=owner.World(e.Point,.035f);
                float lateral=Clamp(Vector3.Dot(velocity,right)*1.6f,-1.5f,1.5f);
                var along=state.Combo<=2?(forward+right*lateral).normalized:forward;
                float distance=state.Combo==4?2:Clamp(Vector3.Dot(reach,forward)*.88f,2.22f,3.34f);
                // Schedule from the accepted contact, even if the motor turns or
                // starts its next action while the fracture travels downrange.
                if(state.Combo==PickleCombat.Whirl)break; // The horizontal sweep never dents the ground.
                int count=state.Combo==6?6:state.Combo==5?3:1;
                for(int j=0;j<count;j++)
                {
                    var at=state.Combo==4?origin+forward*distance:state.Combo==5?origin+forward*(1.1f+1.16f*j)+right*(j==1?-.26f:.22f):origin+(count==1?forward*distance+right*offset:forward*(2+2*j));
                    cuts[next]=new Cut {
                        at=at, along=along, across=Vector3.Cross(Up,along),
                        ticks=Life, delay=state.Combo==5?j*2:j*4, seed=unchecked((uint)(state.Tick+j)*2654435761u+17u),
                        empowered=heavy || state.Combo==5,style=state.Combo,front=j,
                        furrow=state.Combo==4?(float)PickleCombat.Reach(4,state.ChargeAge)-distance:0,
                        stone=SmoothStep(.16f,.94f,InverseLerp(-40,20,at.z))
                    };
                    if(j==0)Shower(cuts[next]);
                    next=(next+1)%cuts.Length;
                }
                break;
            }
        }

        void Create()
        {
            var go=new GameObject("Stoneblade • fault and spoil"){layer=owner.gameObject.layer};
            go.transform.SetParent(owner.transform,false);
            mesh=new Mesh{name="Sloan • sword contact"};
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            material=BriarEffects.StrokeMaterial();
            renderer.sharedMaterial=material;
        }

        internal void Draw()
        {
            var state=owner.State;
            bool scrape=state.Action==ActionId.Blade && state.Height<.18 &&
                (state.Combo==5 && state.Wind>0 && state.Wind<.26 ||
                 state.Combo>=1 && state.Combo<=3 && (state.BladeAge>=51 && state.BladeAge<60 ||
                 state.Combo>1 && state.BladeAge<10));
            bool visible=scrape || charging>0;
            foreach(var cut in cuts)visible|=cut.ticks>0 && cut.delay==0;
            if(!visible)
            {
                if(renderer)renderer.enabled=false;
                return;
            }
            if(!renderer)Create();
            local=owner.transform.worldToLocalMatrix;
            vertices.Clear(); uv.Clear(); tint.Clear(); triangles.Clear();
            for(int k=0;k<cuts.Length;k++)
            {
                var c=cuts[(next+k)%cuts.Length];
                if(c.ticks<=0 || c.delay>0)continue;
                float t=(Life-c.ticks+1)/60f;
                noise=c.seed;
                if(c.furrow>0)TearGround(c,t);
                noise=c.seed;
                Dent(c,t);
                noise=c.seed;
                Scar(c,t);
                if(t<.82f)Debris(c,t);
                if(t<.88f)Plume(c,t);
                if(c.style==0)continue; // soil and chips only at the trailing edge
                if(t<.45f)Shock(c,t);
                if(c.empowered && t<.79f)FaultFaces(c,t);
                if(c.style==4)SlamCurrent(c,Life-c.ticks);else if(t<.32f)Crest(c,t);
                if((c.style==5 || c.style==6) && t<.56f)UpheavalCrown(c,t);
            }
            if(charging>0)Gather();
            if(scrape)
            {
                var tip=owner.BladeTip;
                tip.y=owner.Origin.y+.042f;
                var back=-owner.transform.forward;
                // Stagger three short spark flights along the trailing edge.
                for(int j=0;j<3;j++)
                {
                    int age=(int)((state.Tick+j*3)%9);
                    var drag=new Cut{at=tip+back*(age*.036f),along=back,across=Vector3.Cross(Up,back),
                        seed=unchecked((uint)(state.Tick-age+j)*2654435761u)};
                    Shock(drag,(age+1)/60f,true);
                }
            }
            mesh.Clear(false);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetColors(tint);
            mesh.SetTriangles(triangles,0);
            renderer.enabled=true;
        }

        // Independent random stream per impact. Replaying it gives identical
        // fractures across all frames without touching Unity's gameplay RNG.
        float R()
        {
            noise=unchecked(noise*1664525u+1013904223u);
            return (noise>>8)*(1f/16777216);
        }

        void Vertex(Vector3 p, Color c,float x,float y,float kind)
        {
            vertices.Add(local.MultiplyPoint3x4(p));
            uv.Add(new Vector3(x,y,kind));
            tint.Add(c);
        }

        void Face(int a,int b,int c)
        {
            triangles.Add(a);triangles.Add(b);triangles.Add(c);
        }

        void Split(Vector3 a,Vector3 b,float r,float end,Color color)
        {
            var edge=Vector3.Cross(Up,b-a).normalized;
            int n=vertices.Count;
            Vertex(a-edge*r,color,0,0,0);
            Vertex(a+edge*r,color,0,1,0);
            Vertex(b-edge*end,color,.27f,0,0);
            Vertex(b+edge*end,color,.27f,1,0);
            Face(n,n+1,n+2);Face(n+2,n+1,n+3);
        }

        // A recessed centre and broken, tilted rim sit just below the fissures.
        void Dent(Cut c,float t)
        {
            float fade=1-SmoothStep(0,1,InverseLerp(.48f,Life/60f,t));
            float width=(c.empowered?1.35f:c.style==3?1:.63f)*SmoothStep(0,1,Clamp01(t*18));
            var origin=c.at-Up*.022f;
            var earth=Color.Lerp(new Color(.32f,.18f,.08f),new Color(.39f,.37f,.32f),c.stone);
            int hub=vertices.Count;
            Vertex(origin,new Color(.026f,.015f,.009f,fade),.5f,.5f,3);
            const int count=22;
            for(int i=0;i<count;i++)
            {
                float a=i*(2*PI/count);
                var d=(c.along*Cos(a)*.92f+c.across*Sin(a)*.37f)*width*(.8f+.35f*R());
                float h=(.025f+.092f*R())*fade;
                var lip=earth*(.68f+.54f*R());
                lip.a=fade;
                Vertex(origin+d*.72f,new Color(.09f,.055f,.03f,fade),.4f,.2f,3);
                Vertex(origin+d+Up*h,lip,.59f,.53f,3);
                Vertex(origin+d*1.32f,new Color(earth.r,earth.g,earth.b,0),.8f,.72f,3);
                int n=hub+1+3*i,b=hub+1+3*((i+1)%count);
                Face(hub,n,b);
                for(int j=0;j<2;j++){Face(n+j,n+j+1,b+j);Face(b+j,n+j+1,b+j+1);}
            }
        }

        void Scar(Cut c,float t)
        {
            float fade=1-SmoothStep(0,1,InverseLerp(.39f,Life/60f,t));
            var pit=new Color(.027f,.016f,.012f,.92f*fade);
            var lip=Color.Lerp(new Color(.45f,.25f,.091f),new Color(.45f,.395f,.317f),c.stone);
            lip.a=.75f*fade;
            var hot=new Color(1.28f,.67f,.21f,Clamp01(1-t*6));
            float open=1-Pow(1-Clamp01(t*10),3);
            for(int i=0;i<(c.empowered?12:c.style==3?7:3);i++)
            {
                bool gouge=i<2;
                float a=i*PI+(gouge?0:(i-1)*.421f+.25f*R());
                var dir=c.along*Cos(a)+c.across*Sin(a);
                var side=Vector3.Cross(dir,Up);
                var p=c.at;
                float width=(gouge?.107f:.037f)*(c.empowered?1.33f:.71f);
                float span=gouge?(i==0?1.48f:1.05f):.58f+R()*.68f;
                for(int j=0;j<5;j++)
                {
                    float u=j*.2f;
                    float r=width*(1-u);
                    var q=p+open*(dir*(span*(.11f+.18f*R()))+side*(R()-.5f)*(gouge?.085f:.245f));
                    if(gouge)
                    {
                        Split(p+side*r,q+side*(r*.75f),r*.33f,r*.19f,lip);
                        if(hot.a>0)Split(p-side*r,q-side*(r*.75f),r*.7f,r*.31f,hot);
                    }
                    Split(p,q,r,r*.8f,pit);
                    if(j==2)Split(q,q+open*(dir*.19f-side*.174f),r*.61f,0,pit);
                    p=q;
                }
            }
        }

        // Lift sections of the road along the crack, exposing a hot torn edge.
        // Draw both broken banks into the existing world-space cut mesh.
        // Each crack opens at its own arrival tick along the slam front.
        void TearGround(Cut c,float t)
        {
            int n=CeilToInt(c.furrow/.49f);
            Vector3 a=c.at;
            for(int i=1;i<=n;i++)
            {
                float u=i/(float)n;
                float age=t-CeilToInt(PickleCombat.SlamWaveTicks*u)/60f;
                if(age<=0)break;
                Vector3 b=c.at+c.along*(c.furrow*u)+c.across*((R()-.5f)*.44f*(1-u));
                float heave=(1-Exp(-24*age))*Exp(-3.5f*age);
                float hot=Exp(-6*age),fade=1-InverseLerp(.65f,1.24f,age);
                Split(a,b,.29f*fade,.24f*fade,new Color(.049f,.025f,.012f,fade));
                Split(a+Up*.012f,b+Up*.012f,.085f,.043f,new Color(3.5f,1.32f,.29f,hot));
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 outwards=c.across*side;
                    var lip=outwards*(.14f+.36f*heave);
                    var p=a+lip+Up*(heave*(.44f+R()));
                    var q=b+lip+Up*(heave*(.31f+R()));
                    var foot=(a+b)*.5f+outwards*(.49f+R()*.65f);
                    var stoneColor=Color.Lerp(new Color(.21f,.127f,.068f,fade),new Color(.41f,.36f,.32f,fade),R());
                    ShardFace(a,p,b,stoneColor*.72f);
                    ShardFace(p,q,b,stoneColor);
                    ShardFace(p,foot,q,stoneColor);
                    Split(p,q,.03f,.012f,new Color(2.5f,1.42f,.59f,hot));
                    Split(b,foot,.073f*fade,.005f,stoneColor*.4f);
                    if(age<=1f/60 && owner.Growth)
                        owner.Growth.Chips(foot,outwards*.6f+Up*.33f,.74f,3);
                }
                a=b;
            }
        }
        void FaultFaces(Cut c,float t)
        {
            noise=c.seed^0x71ac43u;
            bool wave=c.style==6;
            float open=(1-Pow(1-Clamp01(t*8),3))*(1-SmoothStep(0,1,InverseLerp(.28f,.79f,t)));
            float heat=Exp(-6*t);
            int count=wave?5:9;
            for(int i=0;i<count;i++)
            {
                float angle=2*PI*(i+.24f*R())/count;
                var dir=c.across*Sin(angle)+c.along*Cos(angle);
                var side=Vector3.Cross(Up,dir);
                var center=c.at+dir*((wave?.38f:.94f)+R()*.43f);
                float height=(wave?2.12f:.93f)*(.38f+.91f*R())*open;
                var top=center+Up*height+(dir*(.23f+R()*.57f)+c.along*(wave?.78f:.1f))*open;
                var baseColor=Color.Lerp(new Color(.25f,.165f,.104f),new Color(.38f,.34f,.31f),R());
                baseColor.a=Clamp01(5*open);
                var rim=Color.Lerp(baseColor,new Color(3.1f,1.24f,.23f),heat);
                var a=center+dir*.4f;
                var b=top+dir*.17f;
                for(int j=1;j<=5;j++)
                {
                    float f=j*2*PI/5;
                    var normal=dir*Cos(f)+side*Sin(f);
                    var d=center+normal*(.4f+.25f*R());
                    var e=top+normal*(.19f+.12f*R())-Up*(height*.29f*R());
                    if(j==5){d=center+dir*.4f;e=top+dir*.17f;}
                    ShardFace(a,b,d,baseColor);
                    ShardFace(d,b,e,baseColor);
                    ShardFace(b,top+Up*height*.16f,e,rim);
                    if(t<.29f)Split(b,e,.022f,.009f,new Color(3.2f,1.5f,.43f,heat));
                    a=d;b=e;
                }
            }
        }

        void ShardFace(Vector3 a,Vector3 b,Vector3 c,Color col)
        {
            var normal=Vector3.Cross(b-a,c-a).normalized;
            float light=.47f+Max(0,normal.y*.82f-normal.z*.39f+normal.x*.31f);
            col.r*=light;col.g*=light;col.b*=light;
            int n=vertices.Count;
            Vertex(a,col,.35f,.29f,3);
            Vertex(b,col,.55f,.44f,3);
            Vertex(c,col,.32f,.72f,3);
            Face(n,n+1,n+2);
        }

        void Debris(Cut c,float t)
        {
            noise=c.seed^0xd31a47feu;
            for(int i=0;i<(c.style==4?38:c.style==6?18:10);i++)
            {
                float size=i<10?.11f+.096f*R():.036f+.054f*R();
                size*=c.empowered?1.49f:.7f;
                float shift=R()*1.77f-.78f;
                float launch=(2.38f+R()*4.38f)*(c.style==5?1.45f:c.style==6?1.61f:c.empowered?1.28f:.72f);
                Vector3 drift=c.along*(R()*4.12f-.75f)+c.across*(R()-.5f)*5.6f;
                if(c.style==6)drift=c.along*1.7f+c.across*(R()-.5f)*7;
                float angle=R()*360;
                float life=.64f+.18f*R();
                var col=Color.Lerp(new Color(.199f,.085f,.034f),new Color(.396f,.335f,.246f),Clamp01(c.stone+R()-.5f));
                if(t>=life)continue;
                // Analytic ballistic flight and one short, heavily damped rebound.
                float land=launch/10f;
                float bounce=Max(0,t-land);
                float y=t<land?t*(launch-10*t):Max(0,bounce*(launch*.29f-10*bounce));
                float fade=Clamp01((life-t)*6);
                float r=size*fade;
                var basePoint=c.at+c.along*shift+drift*(Min(t,land)+Min(bounce,.17f)*.32f);
                var p=basePoint+Up*(y+r*.43f);
                var spin=Quaternion.Euler(angle+Min(t,land*1.29f)*930,angle*1.7f,angle*.81f);
                var u=spin*Vector3.right*r;
                var v=spin*Vector3.forward*(r*.76f);
                var w=spin*Up*(r*1.17f);
                col.a=fade;
                if(i<10)Split(basePoint-c.along*r,basePoint+c.along*r,r,.51f*r,new Color(.035f,.023f,.017f,.46f*fade/(1+y*4)));
                ShardFace(p-u,p+v,p+w,col);
                ShardFace(p+v,p+u,p+w,col);
                ShardFace(p+u,p-u,p+w,col);
                ShardFace(p-u,p+u,p+v,col);
            }
        }

        void Plume(Cut c,float t)
        {
            noise=c.seed^0xa0bd3475u;
            for(int i=0;i<(c.style==4?22:c.style==6?12:7);i++)
            {
                float phase=Clamp01(t/(.52f+.36f*R()));
                float a=2.4f*i;
                var radial=c.along*Cos(a)+c.across*Sin(a);
                var p=c.at+c.along*(R()*1.9f-.8f)+(.65f*c.along+radial)*(.18f+(c.empowered?1.9f:.87f)*(1-Pow(1-phase,3)))
                    +Up*(.035f+phase*R()*.63f);
                float size=(.57f+R()*.62f)*(.43f+phase)*(c.empowered?1:.72f);
                var col=Color.Lerp(new Color(.42f,.263f,.126f),new Color(.47f,.423f,.359f),c.stone);
                col.a=.73f*(1-phase)*(1-phase);
                if(phase>=1)continue;
                var x=radial*size;
                var y=i%3==0?Vector3.Cross(x,Up):Up*(size*.79f);
                int n=vertices.Count;
                Vertex(p,col,.5f,.5f,5);
                col.a=0;
                for(int j=0;j<10;j++)
                {
                    float angle=PI*.2f*j;
                    float u=Cos(angle),v=Sin(angle);
                    Vertex(p+x*u+y*v,col,.5f+u*.46f,.5f+v*.46f,5);
                    Face(n,n+1+j,n+1+(j+1)%10);
                }
            }
        }

        internal void Dispose()
        {
            if(sap)Object.Destroy(sap.gameObject);
            if(sapInk)Object.Destroy(sapInk);
            if(renderer)Object.Destroy(renderer.gameObject);
            if(mesh)Object.Destroy(mesh);
            if(material)Object.Destroy(material);
        }
    }
}

