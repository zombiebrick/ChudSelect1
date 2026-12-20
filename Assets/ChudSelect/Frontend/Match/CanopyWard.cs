using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using P=ChudSelect.Champions.Broccosloan;

namespace ChudSelect.Frontend
{
    // Mirrors the host's shield and release serial. Seeing the timer reach
    // zero is not sufficient to play the explosion (e.g. a discarded cast).
    internal sealed class CanopyWard
    {
        const float Radius=4.5f, Warning=1, Lifetime=1.05f;
        static readonly Vector3 Up=Vector3.up;
        readonly Transform root;
        readonly Camera camera;
        readonly P.PickleController wielder;
        readonly Color edge;
        readonly List<Vector3> vertices=new List<Vector3>(2304);
        readonly List<Vector3> uv=new List<Vector3>(2304);
        readonly List<Color> colors=new List<Color>(2304);
        readonly List<int> surface=new List<int>(8192),leaves=new List<int>(1536);
        MeshRenderer renderer;
        Mesh mesh;
        Material membrane,foliage,glow,soil;
        ParticleSystem loam;
        Light sap;
        float bearing;
        ParticleSystem chaff,fall,pollen;
        float dustClock;
        int seed;
        AudioSource sound;
        float time, remaining, previousHp, shimmer, release=Lifetime;
        Vector3 centre;
        byte serial;
        bool warned;
        const float LaunchTime=.3f;
        float launch=LaunchTime;
        bool lifted;
        Vector3 impactPoint;
        Vector3 toward,across,vertical;
        static readonly Color Sun=new Color(1.34f,.51f,.042f);
        static readonly Color Cream=new Color(1.75f,1.08f,.24f);
        static readonly Color Olive=new Color(.36f,.39f,.041f);
        Color Magic=>edge.g>edge.r?new Color(.105f,1.27f,.49f):new Color(1.72f,.19f,.055f);
        Color SapTint=>Magic;

        public CanopyWard(Transform root,Camera camera,byte serial,bool hostile,P.PickleController wielder=null)
        {
            this.root=root;
            this.camera=camera;
            this.wielder=wielder;
            this.serial=serial;
            edge=hostile?new Color(.91f,.16f,.053f):new Color(.31f,.73f,.39f);
        }

        void Create()
        {
            var go=new GameObject(wielder?"Sloan • canopy":"Sloan • launch");
            go.transform.SetParent(root,false);
            go.layer=root.gameObject.layer;
            mesh=new Mesh{name="Leaf ward and rupture"};
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            membrane=new Material(Resources.Load<Shader>("LeafburstWard"));
            membrane.SetTexture("_Wood",Resources.Load<Texture2D>("LeafburstWood"));
            membrane.SetTexture("_Grain",Resources.Load<Texture2D>("GroveNoise"));
            foliage=new Material(Resources.Load<Shader>("LeafburstDry"));
            CombatArt.Bind(membrane);
            CombatArt.Bind(foliage);
            foliage.SetTexture("_BaseMap",Resources.Load<Texture2D>("GroveNoise"));

            renderer.sharedMaterials=new[]{membrane,foliage};
            if(!wielder)return;
            sound=go.AddComponent<AudioSource>();
            sound.playOnAwake=false;
            sound.mute=!camera;
            sound.spatialBlend=1;
            sound.rolloffMode=AudioRolloffMode.Linear;
            sound.minDistance=7;
            sound.maxDistance=29;
            sound.dopplerLevel=0;
        }

        public void Sample(BattlePlayer p,Vector3 pos,float dt)
        {
            time+=dt;
            release+=dt;
            launch+=dt;
            float left=p.Hp>0?p.Canopy:0;
            bool burst=p.Burst!=serial;
            bool airborne=p.Hp>0 && p.Airborne && p.BriarLaunch;
            if(airborne && !lifted)
            {
                impactPoint=new Vector3(p.X,.075f,p.Z);
                launch=0;
            }
            lifted=airborne;
            serial=p.Burst;
            if(left<=0 && !burst && release>=Lifetime && launch>=LaunchTime)
            {
                remaining=previousHp=0;
                if(renderer)renderer.enabled=false;
                if(sap)sap.enabled=false;
                return;
            }
            if(!renderer)Create();
            // Follow the sternum through his crouch and leap. Keep a small
            // root contribution so the orb doesn't whip around on spins.
            var chest=pos+Up*1.16f;
            if(wielder && (left>0 || burst))chest=Vector3.Lerp(chest,wielder.WardAnchor,.78f);
            if(burst)
            {
                // Pin the explosion to the accepted contact rather than following
                // the actor as movement resumes during its dissipating tail.
                centre=chest;
                release=0;
                bearing=PI*.5f-p.Yaw*Deg2Rad;
                if(sound)
                {
                    P.SloanMix.Play(sound,"Rupture",.67f);
                    P.SloanMix.Play(sound,"Pulse",.41f);
                }
            }
            var origin=new Vector3(pos.x,.075f,pos.z);
            renderer.transform.SetPositionAndRotation(origin,Quaternion.identity);
            toward=camera?(camera.transform.position-chest).normalized:Vector3.back;
            across=Vector3.Cross(toward,Up).normalized;
            if(across.sqrMagnitude<.01f)across=Vector3.right;
            vertical=Vector3.Cross(across,toward);
            membrane.SetFloat("_Flow",time);
            renderer.enabled=true;
            if((left>0 || burst) && !glow)CreateMotes();
            if(burst)Scatter(centre-origin);
            if(sap)
            {
                sap.enabled=left>0 || release<.41f;
                sap.transform.localPosition=(left>0?chest:centre)-origin;
                sap.intensity=left>0?.73f+shimmer*1.37f+2.5f*Clamp01(1-left):10.4f*Exp(-9*release);
            }
            vertices.Clear();colors.Clear();uv.Clear();surface.Clear();leaves.Clear();
            if(left>0)
            {
                if(remaining<=0 || left>remaining+.3f)
                {
                    if(sound && left>Warning)P.SloanMix.Play(sound,"Ward",.48f);
                    warned=false;
                    shimmer=1;
                    Sparks(chest-origin,24,false);
                }
                if(left<=Warning && !warned)
                {
                    if(sound)P.SloanMix.Play(sound,"Warning",.52f);
                    warned=true;
                }
                if(p.Bark<previousHp)
                {
                    shimmer=1;
                    Sparks(chest-origin,12,false);
                }
                shimmer=Max(0,shimmer-4*dt);
                var mid=chest-origin;
                float hurry=Clamp01(1-left/Warning);
                float pulse=.5f+.5f*Cos(19*left-4*left*left*.6f);
                float age=3-left;
                if(p.Bark>0)Pinions(mid,age,hurry,false);
                Halo(mid,age,hurry,pulse,p.Bark>0);
                Corona(mid,age,2.74f,.58f);
                Ring(Vector3.zero,Radius,.042f,edge,.39f+.18f*pulse);
                Countdown(left,hurry,pulse);
                dustClock+=dt*(6+8*hurry);
                int count=Min(5,FloorToInt(dustClock));
                dustClock-=Floor(dustClock);
                for(int i=0;i<count;i++)Chaff(mid);
                if(left<=Warning)
                {
                    Ring(Vector3.zero,Radius,.24f,edge,.07f+.13f*pulse);
                }
                if(p.Bark>0)Crown(mid,3-left,hurry,pulse);
            }
            previousHp=p.Bark;
            remaining=left;
            if(release<Lifetime)Burst(centre-origin);
            if(launch<LaunchTime)Launch(impactPoint-origin,launch/LaunchTime);
            mesh.Clear(false);
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0,uv);
            mesh.subMeshCount=2;
            mesh.SetTriangles(surface,0,false);
            mesh.SetTriangles(leaves,1,false);
            mesh.RecalculateBounds();
        }

        void Point(Vector3 p,Color c,float u,float v,float kind)
        {
            vertices.Add(p);colors.Add(c);uv.Add(new Vector3(u,v,kind));
        }

        static void Quad(List<int> list,int a,int b,int c,int d)
        {
            list.Add(a);list.Add(b);list.Add(c);
            list.Add(c);list.Add(b);list.Add(d);
        }

        static Vector3 Radial(float a)=>new Vector3(Cos(a),0,Sin(a));

        static readonly Color Russet=new Color(.35f,.116f,.027f);
        static readonly Color Amber=new Color(.73f,.36f,.095f);

        // The outer brush includes a soft spill, a gold vein and split ink
        // along one edge. Keep all three on the same curve as it unfurls.
        int previousBrush;
        void Brush(Vector3 p,Vector3 breadth,Color tint,float opacity,float u,int j,int kind=7)
        {
            tint.a=opacity;
            int n=vertices.Count;
            Point(p-breadth,tint,u,0,kind);
            Point(p+breadth,tint,u,1,kind);
            // A sprig can append leaf geometry between brush samples.
            if(j>0)Quad(surface,previousBrush,previousBrush+1,n,n+1);
            previousBrush=n;
        }

        static float Ramp(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

        // Paired, backlit pinions rooted behind the sternum. Each blade turns
        // on its central fold. They close like a bud before springing apart.
        void Pinions(Vector3 mid,float age,float warning,bool released)
        {
            if(released && age>.68f)return;
            float draw=Ramp(.65f,1,warning);
            var tint=Color.Lerp(Magic,Sun,.74f*draw);
            for(int k=0;k<4;k++)
            {
                float beat=age-.032f*k;
                float grow=released?1:Ramp(0,.31f,beat);
                if(grow<=0)continue;
                float travel=released?1-Pow(1-Clamp01(beat/.41f),4):0;
                float burn=released?Ramp(.1f,.56f,beat):0;
                if(burn>=1)continue;
                float clock=age+(released?3:0);
                float length=2.27f-.28f*Cos(k*2.1f)+.073f*Sin(clock*3+k);
                float open=grow*(1-.25f*draw)+travel*.42f;
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 tip=mid;
                    float angle=1.04f-k*.49f+.065f*Sin(clock*2+side+.7f*k);
                    for(int j=0;j<=18;j++)
                    {
                        float u=j/18f;
                        float v=Lerp(burn,1,u);
                        float a=angle-.8f*(1-v)*(1-v)+.30f*draw*(1-travel)+travel*(.09f-.07f*k+.36f*(v*v-.56f)*side);
                        var ray=across*(side*Cos(a))+vertical*Sin(a);
                        var tangent=vertical*Cos(a)-across*(side*Sin(a));
                        float arch=Sin(PI*v);
                        float r=travel*(1.06f+.15f*k)+open*Lerp(.43f,length,v);
                        tip=mid+ray*r-toward*(.47f+.38f*arch-.24f*v);
                        float width=(.31f+.052f*Cos(k*3))*Pow(Max(0,Sin(PI*u)),.77f)*open;
                        float turn=r*(1.6f*(1-v)+.72f*travel*v*side)/Max(.05f,open*(length-.43f));
                        var normal=(tangent-ray*turn).normalized;
                        var w=(normal+toward*(.4f*Cos(v*4+k+clock*3)))*width*(1-.27f*travel);
                        float shine=(.58f+.16f*shimmer+.24f*draw+.18f*travel)*(.23f+.77f*Ramp(.14f,.71f,v));
                        Brush(tip,w,tint,grow*shine*(1-burn),v,j,11);
                    }
                    Star(tip,.22f+.17f*draw+.26f*travel,Cream,grow*(1-burn));
                }
            }
        }

        // A pair of cupped leaves at each shoulder. The midrib bends faster
        // than the blade as it opens, then folds in during the last beat.
        void Crown(Vector3 mid,float age,float hurry,float pulse)
        {
            float squeeze=Ramp(.71f,1,hurry);
            float bloom=Ramp(0,.29f,age);
            float power=.77f+.42f*shimmer+hurry*(.11f+.21f*pulse);
            float radius=(1.44f+.051f*Sin(4*time)+.13f*shimmer-.26f*squeeze)*(.59f+.41f*bloom);
            var jade=Color.Lerp(SapTint,Sun,.76f*hurry*hurry);
            // Shallow refracting shell. Perspective depth leaves the wearer
            // clear at centre while the bright grazing rim reads from above.
            for(int i=0;i<=64;i++)
            {
                float a=i*PI/32;
                var ray=across*Cos(a)+vertical*Sin(a);
                float wave=.5f+.5f*Cos(4*a+time*3);
                var c=Color.Lerp(jade,Sun,wave*.38f);
                c.a=bloom*power*(.61f+.31f*wave);
                for(int j=0;j<=8;j++)
                {
                    float v=j/8f;
                    float arc=v*PI*.5f;
                    int n=vertices.Count;
                    Point(mid+(ray*Sin(arc)+toward*Cos(arc))*radius,c,i*.0625f,v,8);
                    if(i>0 && j>0)Quad(surface,n-10,n-9,n-1,n);
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int k=0;k<2;k++)
                {
                    float grow=Ramp(.07f*k,.35f+.105f*k,age);
                    if(grow<=0)continue;
                    float phase=time*2.6f+side*.66f+k*1.85f;
                    float start=-1.19f+.51f*k+.15f*Sin(phase);
                    float span=2.38f-.62f*k+.12f*Cos(phase)-.19f*squeeze;
                    for(int j=0;j<=32;j++)
                    {
                        float t=j/32f;
                        float u=t*grow;
                        float a=start+u*span;
                        float sweep=Sin(PI*t);
                        float shape=Pow(Max(0,sweep),.73f);
                        float rib=.97f+.135f*k-.18f*u+.085f*Sin(u*6+phase);
                        rib+=.12f*Sin(PI*u)+.055f*Sin(u*10+side+k);

                        var ray=across*(side*Cos(a))+vertical*Sin(a);
                        var p=mid+ray*(radius*rib)+toward*(radius*(.33f-.64f*u+.14f*k));
                        float taper=.72f+.4f*u+.17f*Sin(u*9+phase);
                        var w=(ray+toward*(.3f*Cos(u*4)))*((k==0?.43f:.29f)*taper*shape*grow);
                        var c=Color.Lerp(jade,k==0?Cream:Sun,Ramp(.17f,.95f,t));
                        float gap=k==0?1:Ramp(.018f,.13f,Abs(u-.39f-.17f*Sin(phase)));
                        float shade=Ramp(.02f,.47f,u);
                        Brush(p,w,c,power*grow*(k==0?.62f:.38f)*gap*(.46f+.54f*shade),u,j,k==1?9:7);
                        if(k==0 && (j==12 || j==19 || j==25))
                        {
                            var d=(ray*.55f+vertical*.73f-across*(side*.19f))*grow;
                            var leaf=Color.Lerp(Olive,Amber,.6f+.29f*Sin(j));leaf.a=.47f*grow;
                            Leaf(p+d*.26f,d*.29f,Vector3.Cross(toward,d)*.24f,leaf);
                        }
                    }
                }
            }
            // Short wisps climb the outer branches and disappear behind them.
            for(int i=0;i<2;i++)
            for(int j=0;j<=32;j++)
            {
                float u=j/32f;
                float sway=Sin(age*3.7f+i+u*4);
                float a=-1.34f+2.36f*u+.28f*sway;
                var ray=across*((1-2*i)*Cos(a))-toward*Sin(a);
                var p=mid+ray*(radius*(1.01f+.085f*sway))+Up*(-1.16f+1.63f*u);
                Brush(p,(Up+.27f*ray)*(.16f*Sin(PI*u)*bloom),Color.Lerp(jade,Cream,u),
                    power*(.24f+.34f*u)*bloom,u,j);
            }
        }

        // The lock is a pair of tilted ellipses around the chest. Their
        // near halves dim as they pass in front of the character.
        void Halo(Vector3 mid,float age,float hurry,float pulse,bool intact)
        {
            float grow=Ramp(0,.24f,age);
            float radius=grow*(1.63f+.21f*shimmer-.36f*Ramp(.7f,1,hurry));
            float power=grow*(.76f+.26f*shimmer+.23f*hurry*pulse);
            if(!intact)power*=.4f;
            for(int k=0;k<2;k++)
            {
                float sign=k==0?1:-1;
                float phase=sign*(.48f+.23f*Sin(time*1.7f));
                var axis=across*Cos(phase)+vertical*Sin(phase);
                var wing=vertical*Cos(phase)-across*Sin(phase);
                var normal=toward*.89f+wing*.455f;
                float start=sign*(time*2.1f+hurry*hurry*2.4f);
                for(int j=0;j<=80;j++)
                {
                    float u=j/80f;
                    float a=start+u*PI*2;
                    var ray=axis*Cos(a)+normal*Sin(a);
                    float near=Ramp(.16f,.83f,Sin(a));
                    float v=Repeat(2*u,1);
                    float taper=Ramp(0,.1f,v)*(1-Ramp(.4f,1,v));
                    var p=mid+radius*ray;
                    var tint=Color.Lerp(k==0?Magic:Cream,Sun,.74f*hurry);
                    float light=power*(1-.96f*near);
                    Brush(p,(wing+ray*.41f)*(.046f+.126f*taper),tint,light*(.28f+.68f*taper),u,j);
                    if(j%40==5)Star(p,.41f+.23f*taper,tint,light);
                }
            }
            for(int i=0;i<14;i++)
            {
                float f=Repeat(i*.618f+age*.45f,1);
                float a=i*2.4f+age*.81f;
                var p=mid+Radial(a)*(radius*(.8f+.23f*f))+Up*(2.98f*f-1.34f);
                Star(p,.13f+.18f*Sin(f*PI),i%3==0?Cream:Magic,power*Sin(f*PI));
            }
        }

        void Star(Vector3 p,float size,Color tint,float power)
        {
            int n=vertices.Count;
            tint.a=power;
            var x=across*size;
            var y=vertical*size;
            Point(p-x-y,tint,0,0,10);
            Point(p+x-y,tint,1,0,10);
            Point(p-x+y,tint,0,1,10);
            Point(p+x+y,tint,1,1,10);
            Quad(surface,n,n+1,n+2,n+3);
        }

        // Two staggered blooms. Each lance leaves the core and rolls back
        // on itself, shedding a point of light as the tail catches up.
        void Corona(Vector3 mid,float age,float reach,float power)
        {
            if(age<0 || age>=.66f)return;
            for(int k=0;k<14;k++)
            {
                float t=Clamp01((age-.013f*(k%4))/(k%2==0?.44f:.61f));
                if(t<=0 || t>=1)continue;
                float front=1-Pow(1-t,5);
                float back=Ramp(.04f,1,t);
                float a=k*PI/7+bearing;
                float range=reach*(.71f+.28f*Cos(k*5));
                float bend=(k%2==0?1:-1)*(.28f+.16f*Sin(k));
                var color=Color.Lerp(Magic,Cream,k%2);
                float fade=power*(1-t*t);
                for(int j=0;j<=18;j++)
                {
                    float u=j/18f;
                    float v=Lerp(back,front,u);
                    float angle=a+bend*v*v;
                    var ray=across*Cos(angle)+vertical*Sin(angle);
                    var normal=vertical*Cos(angle)-across*Sin(angle);
                    var p=mid+range*v*(ray+toward*(.39f*Sin(k*13)));
                    float width=Sin(u*PI)*(.08f+.28f*v)*power;
                    Brush(p,normal*width,Color.Lerp(color,Cream,u*u),fade*Ramp(.23f,.67f,v),u,j,9);
                    if(j==18)Star(p,.29f+.24f*Cos(k),color,fade*v);
                }
            }
        }

        // Dashes snap out first. Longer curved leaves follow the shock and
        // unfurl over the breaking wood, then erode from their base.
        void Detonate(Vector3 origin)
        {
            for(int i=0;i<18;i++)
            {
                float t=(release-.013f*(i%5))/(i%2==0?.29f:.43f);
                if(t<0 || t>=1)continue;
                float tip=1-Pow(1-t,4),tail=Ramp(.06f,1,t);
                float angle=bearing+i*2.39996f;
                float height=.37f+1.56f*(.5f+.5f*Sin(i*13));
                float reach=Radius*(.87f+.13f*Cos(i*9));
                for(int j=0;j<=12;j++)
                {
                    float u=j/12f;
                    float v=Lerp(tail,tip,u);
                    var ray=Radial(angle+v*v*(.24f+.32f*Sin(i*7)));
                    float near=Ramp(.14f,.86f,Vector3.Dot(toward,ray));
                    var p=origin+ray*Lerp(.35f,reach,v)+Up*((1-.53f*near)*(height-.96f)*v*v+.21f*Sin(v*PI));
                    var normal=Vector3.Cross(toward,ray+Up*(height*v*.54f)).normalized;
                    var c=Color.Lerp(i%2==0?Magic:Sun,Cream,u);
                    float energy=.66f*Ramp(.27f,.74f,v)+.24f*(1-Ramp(0,.058f,release));
                    Brush(p,normal*((.13f+.106f*(i%2))*Sin(PI*u)),c,energy*(1-t*t)*(1-.59f*near),u,j);
                }
            }
            for(int i=0;i<8;i++)
            {
                float t=(release-.018f*(i%5))/.61f;
                if(t<0 || t>=1)continue;
                float open=1-Pow(1-Clamp01(t*2.2f),3);
                float erode=Ramp(.29f,1,t);
                float angle=i*2.39996f+bearing;
                var c=Color.Lerp(SapTint,Sun,.46f+.31f*Sin(i*7));
                for(int j=0;j<=24;j++)
                {
                    float u=j/24f;
                    float v=Lerp(erode,open,u);
                    var ray=Radial(angle+(.58f+.33f*Sin(i))*v-.21f*Sin(v*PI));
                    float near=Ramp(.14f,.86f,Vector3.Dot(toward,ray));
                    var p=origin+ray*(1.91f+2.34f*v)+Up*(.12f+(1.16f+.78f*Sin(i*2))*v*v*(1-.52f*near));
                    var w=(Vector3.Cross(ray,Up)+Up*.73f)*((.36f+.127f*Cos(i))*Sin(u*PI)*open);
                    float glow=(1-erode)*(.19f+.54f*v)*(1-.55f*near);
                    Brush(p,w,Color.Lerp(c,Cream,v*v),glow,u,j,9);
                }
            }
        }

        void Countdown(float left,float hurry,float pulse)
        {
            const int ticks=24;
            float start=camera?Atan2(camera.transform.forward.z,camera.transform.forward.x):PI*.5f;
            for(int i=0;i<ticks;i++)
            {
                float lit=Clamp01(left*ticks/3-i);
                var c=Color.Lerp(edge*1.62f,new Color(1.38f,.74f,.24f),hurry);
                c.a=.24f+lit*(.65f+.11f*pulse)+hurry*hurry*(1-lit)*(.12f+.19f*pulse);
                for(int j=0;j<=4;j++)
                {
                    float a=start+2*PI*(i+j*.25f)/ticks;
                    var ray=Radial(a);
                    int n=vertices.Count;
                    Point(ray*(Radius-.42f-.055f*hurry),c,j*.25f,0,12);
                    Point(ray*Radius,c,j*.25f,1,12);
                    if(j>0)Quad(surface,n-2,n-1,n,n+1);
                }
            }
        }

        void Ring(Vector3 centre,float radius,float width,Color tint,float alpha)
        {
            tint.a=alpha;
            for(int i=0;i<=64;i++)
            {
                Vector3 d=Radial(i*PI/32);
                tint.a=alpha*(.18f+.82f*SmoothStep(0,1,.48f+.54f*Cos(i*PI*17/32)+.2f*Sin(time*3+i*PI*9/32)));
                int n=vertices.Count;
                Point(centre+d*(radius-width),tint,i/16f,0,0);
                Point(centre+d*radius,tint,i/16f,1,0);
                if(i>0)Quad(surface,n-2,n-1,n,n+1);
            }
        }

        void Leaf(Vector3 p,Vector3 axis,Vector3 side,Color c)
        {
            int n=vertices.Count;
            Point(p-axis-side,c,0,0,0);
            Point(p-axis+side,c,1,0,0);
            Point(p+axis-side,c,0,1,0);
            Point(p+axis+side,c,1,1,0);
            Quad(leaves,n,n+1,n+2,n+3);
        }

        void CreateMotes()
        {
            glow=new Material(Resources.Load<Shader>("GroveShieldLight"));
            glow.SetColor("_Tint",new Color(1.44f,.97f,.44f,.72f));
            chaff=Particles("Airborne chaff",glow,false);
            pollen=Particles("Leafburst • sunlit needles",glow,false);
            var main=pollen.main;
            main.maxParticles=144;
            main.gravityModifier=.79f;
            var streak=pollen.GetComponent<ParticleSystemRenderer>();
            streak.renderMode=ParticleSystemRenderMode.Stretch;
            streak.velocityScale=.085f;
            streak.lengthScale=2.4f;
            fall=Particles("Drifting leaves",foliage,true);
            soil=new Material(Resources.Load<Shader>("GroveMotes"));
            soil.SetTexture("_BaseMap",Resources.Load<Texture2D>("GroveFog6"));
            soil.SetFloat("_Fog",1);
            loam=Particles("Mist",soil,false);
            var sheet=loam.textureSheetAnimation;
            sheet.enabled=true;sheet.numTilesX=8;sheet.numTilesY=8;
            sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,.999f));
            if(camera)
            {
                sap=Child("Heartwood glow").AddComponent<Light>();
                sap.type=LightType.Point;sap.range=5.6f;
                sap.color=new Color(1,.64f,.29f);
                sap.shadows=LightShadows.None;
            }
        }

        GameObject Child(string name)
        {
            var node=new GameObject(name);
            node.transform.SetParent(renderer.transform,false);
            node.layer=renderer.gameObject.layer;
            return node;
        }

        ParticleSystem Particles(string name,Material paint,bool leaf)
        {
            var ps=Child(name).AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.playOnAwake=false;
            main.maxParticles=48;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.gravityModifier=leaf?.62f:0;
            var shape=ps.shape;shape.enabled=false;
            var emission=ps.emission;emission.enabled=false;
            var size=ps.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(
                new Keyframe(0,0),new Keyframe(.12f,1),new Keyframe(.63f,.83f),new Keyframe(1,0)));
            var spin=ps.rotationOverLifetime;spin.enabled=leaf;spin.z=5;
            var display=ps.GetComponent<ParticleSystemRenderer>();
            display.sharedMaterial=paint;
            display.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            display.receiveShadows=false;
            ps.Play();
            return ps;
        }

        void Chaff(Vector3 mid)
        {
            float a=++seed*2.39996f;
            var ray=Radial(a);
            var point=mid+ray*(1.47f+.24f*Cos(seed))+Up*(.69f*Sin(seed));
            chaff.Emit(new ParticleSystem.EmitParams{
                position=renderer.transform.TransformPoint(point),
                velocity=Up*(1.07f+.31f*Sin(a))-.52f*ray+Vector3.Cross(ray,Up)*.37f,
                startLifetime=.81f+.19f*Cos(seed),startSize=.089f+.028f*Cos(a*3)
            },1);
        }

        void Sparks(Vector3 origin,int count,bool outward)
        {
            for(int i=0;i<count;i++)
            {
                float a=++seed*2.39996f;
                var ray=Radial(a);
                float bias=.5f+.5f*Sin(a*7);
                // Open a sightline through the near sparks so the hood stays visible.
                if(outward && Vector3.Dot(ray,toward)>.76f && i%3!=0)continue;
                var from=origin+ray*(outward?.78f+.51f*bias:1.48f)+Up*(-.56f+1.12f*bias);
                var drift=ray*(outward?5.85f+3.46f*bias:-1.62f)+Vector3.Cross(ray,Up)*(outward?1.56f:2.7f);
                pollen.Emit(new ParticleSystem.EmitParams{
                    position=renderer.transform.TransformPoint(from),
                    velocity=drift+Up*(2.4f+4.4f*Cos(i*7)),
                    startSize=.047f+.043f*bias,startLifetime=.43f+.17f*Sin(i*8)
                },1);
            }
        }

        void Scatter(Vector3 origin)
        {
            Sparks(origin,92,true);
            for(int i=0;i<23;i++)
            {
                float a=bearing+i*2.39996f;
                var ray=Radial(a);
                float force=.72f+.37f*Cos(a-bearing);
                loam.Emit(new ParticleSystem.EmitParams{
                    position=renderer.transform.TransformPoint(origin+ray*(1.04f+.64f*Sin(i))+Up*.15f),
                    velocity=ray*(6.38f*force)+Up*(.74f+.58f*Cos(i*7)),
                    startColor=new Color(.21f,.61f,.32f,.25f),
                    startSize=1.57f+.53f*Cos(i),rotation=i*47,startLifetime=.74f+.11f*Sin(i)
                },1);
                chaff.Emit(new ParticleSystem.EmitParams{
                    position=renderer.transform.TransformPoint(origin+ray*.78f+Up*.57f),
                    velocity=ray*(4.47f*force)+Up*(1.94f+1.35f*Sin(i*7)),
                    startSize=.087f+.041f*Cos(i),startLifetime=.43f+.18f*Cos(i)
                },1);
            }
            for(int i=0;i<18;i++)
            {
                float a=i*2.39996f;
                var ray=Radial(a);
                fall.Emit(new ParticleSystem.EmitParams{
                    position=renderer.transform.TransformPoint(origin+ray*1.34f+Up*(.87f+.4f*Sin(i))),
                    velocity=ray*(2.91f+.62f*Cos(i))+Up*(2.27f+.86f*Sin(3*i)),
                    startColor=Color.Lerp(Olive,Amber,.47f+.46f*Sin(i)),
                    startSize=.25f+.097f*Cos(i),rotation=a*Rad2Deg,startLifetime=.88f+.16f*Cos(i*3)
                },1);
            }
        }

        // A brief upward streak on each launched victim, independent of the
        // world-space fracture that continues travelling past the target.
        void Launch(Vector3 start,float t)
        {
            for(int i=0;i<9;i++)
            {
                var radial=Radial(2.4f*i);
                var w=Vector3.Cross(Up,radial)*(.071f*(1-t));
                var top=start+radial*(.55f+.47f*t)+Up*((2.6f+.7f*Sin(i*4))*(1-Pow(1-t,3)));
                var trail=top-Up*(1.44f*Sin(t*PI))-radial*.21f;
                int n=vertices.Count;
                Point(trail,new Color(.8f,.34f,.08f,0),0,0,5);
                var tint=new Color(2.4f,1.37f,.53f,1-t);
                Point(top-w,tint,1,0,5);
                Point(top+w,tint,1,1,5);
                surface.Add(n);surface.Add(n+1);surface.Add(n+2);
            }
        }

        void Shock(Vector3 origin,float t,float reach,float rise,Color tint)
        {
            if(t<0 || t>=1)return;
            float radius=reach*(1-Pow(1-t,3));
            for(int i=0;i<=96;i++)
            {
                float a=i*PI/48;
                var ray=Radial(a);
                float fold=.66f+.22f*Sin(13*a)+.11f*Cos(31*a);
                for(int j=0;j<5;j++)
                {
                    float v=j*.25f;
                    var point=origin+ray*Max(0,radius-(1-v)*.98f)+Up*(rise*v*v*fold*Sin(PI*t));
                    var c=Color.Lerp(tint,new Color(1.76f,1.24f,.58f),v*v);
                    c.a=(1-t*t)*(.38f+.61f*fold)*(.15f+.79f*Ramp(1.24f,3.17f,radius));
                    c.a*=1-.63f*Ramp(.3f,.85f,Vector3.Dot(ray,toward));
                    int n=vertices.Count;
                    Point(point,c,i/16f,v,0);
                    if(i>0 && j>0)Quad(surface,n-6,n-5,n-1,n);
                }
            }
        }

        // The last sparks peel off the outside of the wave only after the
        // front has crossed the radius. Keep the near camera lane clear.
        void Afterglow(Vector3 origin)
        {
            if(release<=.32f)return;
            for(int i=0;i<24;i++)
            {
                float delay=.32f+.26f*Repeat(.381966f*i,1);
                float t=(release-delay)/(.40f+.06f*Cos(i*13));
                if(t<=0 || t>=1)continue;
                float a=bearing+PI*i/12;
                var ray=Radial(a);
                float clear=1-Ramp(.65f,.94f,Abs(Vector3.Dot(ray,toward)));
                if(clear<=.01f)continue;
                float lift=t*(1.52f+.57f*Cos(i*7));
                var point=origin+ray*(Radius-.27f+.18f*Sin(i*5))+
                    Up*(lift-.38f+.28f*Sin(i*13))+Vector3.Cross(ray,Up)*(.19f*Sin(t*4+i));
                float twinkle=Pow(Max(0,Cos(9*t+i)),4);
                float glow=clear*Ramp(0,.15f,t)*(1-Ramp(.38f,1,t));
                Star(point,.12f+.18f*twinkle,i%3==0?Cream:Magic,glow*(.58f+.43f*twinkle));
            }
        }

        void Burst(Vector3 origin)
        {
            float fade=1-Clamp01(release/Lifetime);
            Pinions(origin,release,1,true);
            Corona(origin,release,Radius,.86f);
            Star(origin,.62f+release*5,Cream,.53f*(1-Ramp(0,.11f,release)));
            Shock(origin,(release+.026f)/.44f,Radius,.97f,Magic);
            Shock(origin,(release-.043f)/.37f,Radius*.78f,-1.32f,Amber);
            Detonate(origin);
            Ring(new Vector3(origin.x,0,origin.z),Radius,.29f,Amber,Clamp01(1-release/.19f));
            Ring(new Vector3(origin.x,0,origin.z),Radius,.15f,edge,.93f*fade);
            Afterglow(origin);
        }

        public void Dispose()
        {
            if(renderer)Object.Destroy(renderer.gameObject);
            if(mesh)Object.Destroy(mesh);
            if(glow)Object.Destroy(glow);
            if(soil)Object.Destroy(soil);
            if(membrane)Object.Destroy(membrane);
            if(foliage)Object.Destroy(foliage);
        }
    }
}

