using UnityEngine;
using static UnityEngine.Mathf;
using V=System.Numerics.Vector2;

namespace ChudSelect.Champions.Broccosloan
{
    // Bounded world-space strokes. Display cues are consumed once per host tick.
    internal sealed partial class BriarEffects
    {
        static readonly Color Leaf=new Color(.24f,.23f,.063f), Gold=new Color(1,.77f,.16f), Straw=new Color(.68f,.41f,.12f);
        static readonly int[] HeartTicks={1,34,61,82,100,114};
        static int BeatAt(int age)
        {
            for(int i=HeartTicks.Length-1;i>=0;i--)if(age>=HeartTicks[i])return i;
            return -1;
        }
        internal static float HeartPhase(float age)
        {
            int index=Max(0,BeatAt(FloorToInt(age+.001f)));
            return InverseLerp(HeartTicks[index],index+1<HeartTicks.Length?HeartTicks[index+1]:Rootstock.MaxWait+6,age);
        }
        readonly LineRenderer[] strokes=new LineRenderer[48];
        readonly WardenSurge surge=new WardenSurge();
        readonly PickleController owner;
        readonly Material ink;
        readonly AudioSource sound;
        readonly AudioSource drag,soil;
        float hard;
        int previousLeap,previousHeavy,previousSmash,fistIndex,stepIndex;
        float dragPitch=1;
        readonly AudioSource voice;
        bool winding;

        int previousE=-1,lastBeat=-1,previousLife,previousRitual,previousReturn;
        static bool Crossed(int before,int now,int at)=>now==at && before!=at || before>at && now<at && now>0;
        Vector3 lastPosition;
        public void Hit()
        {
            SwordSounds.Play(sound,true,.43f);
        }
        struct Bloom { public Cue cue; public int age,stroke,charge; public bool vault,warden; }
        readonly Bloom[] pulses=new Bloom[16];
        int used,next;
        internal static Material StrokeMaterial()
        {
            var m=new Material(Resources.Load<Shader>("BriarStroke"));
            CombatArt.Bind(m);
            m.SetTexture("_Grain",Resources.Load<Texture2D>("GroveNoise"));
            m.SetTexture("_Rock",Resources.Load<Texture2D>("GroveRock"));
            m.SetTexture("_Leaf",Resources.Load<Texture2D>("DanielHarbour/Autumn"));
            return m;
        }
        public BriarEffects(PickleController owner)
        {
            this.owner=owner;
            voice=owner.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;voice.spatialBlend=1;voice.minDistance=8;voice.dopplerLevel=0;
            ink=StrokeMaterial();
            sound=owner.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake=false;sound.spatialBlend=1;sound.minDistance=8;
            drag=owner.gameObject.AddComponent<AudioSource>();
            drag.playOnAwake=false;drag.loop=true;drag.volume=0;
            drag.spatialBlend=1;drag.minDistance=5;
            soil=owner.gameObject.AddComponent<AudioSource>();
            soil.playOnAwake=false;soil.loop=true;soil.volume=0;soil.spatialBlend=1;soil.minDistance=5;
            lastPosition=owner.transform.position;
            foreach(var channel in new[]{sound,drag,soil,voice})
            {
                channel.maxDistance=channel==sound?34:24;
                channel.rolloffMode=AudioRolloffMode.Linear;
                channel.dopplerLevel=0;
            }
            SwordSounds.Load();
        }

        int lastSole,boot;
        long bootTick=-20;
        bool airborne;
        // Plant uses phases cycle+.75 and cycle+.25; each wrap is one planted boot.
        public void Footfalls(PickleCombat k,float stride,float speed,bool grounded)
        {
            int sole=FloorToInt(Repeat(stride/PI+.5f,2));
            bool planted=sole!=lastSole;
            lastSole=sole;
            if(k.Transformed || k.Hp<=0 || k.AirCatch || k.Vaulting || k.EFrame>=38)
            {
                airborne=false;
                return;
            }
            if(airborne==grounded)
            {
                airborne=!grounded;
                bootTick=k.Tick;
                SloanMix.Play(sound,grounded?"Land":"Jump",grounded?.55f:.38f,1+.037f*Sin(k.Tick*.27f));
                return;
            }
            if(!grounded || !planted || speed<.25f || k.Tick-bootTick<6)return;
            bootTick=k.Tick;
            bool running=k.Sprinting || speed>8;
            float weight=Lerp(.55f,1,InverseLerp(1,6,speed))*(k.Duck?.63f:1);
            int sample=boot++%3;
            SloanMix.WardenHit(sound,running?"Run":"Walk",sample,weight*(running?.53f:.38f),
                (sole==0?.96f:1.02f)+.026f*Sin(k.Tick*.37f));
        }

        int lastCharge,lastStroke,previousWind;
        static void BlendLoop(AudioSource source,float level)
        {
            source.volume=MoveTowards(source.volume,level,.044f);
            if(source.clip && source.volume>.001f && !source.isPlaying)source.Play();
            if(source.volume<=.001f && source.isPlaying)source.Stop();
        }
        void Foley(PickleCombat k)
        {
            var pos=owner.transform.position;
            float speed=Vector3.Distance(lastPosition,pos)*60;
            lastPosition=pos;
            bool blade=k.Action==ActionId.Blade;
            bool tap=blade && k.Combo>=1 && k.Combo<=3;
            bool scrape=blade && k.Combo==5 && k.Wind>0 && k.Wind<.26;
            bool scraping=!tap && owner.Dragging && speed>.15f && speed<45 && Abs(owner.BladeTip.y-pos.y)<.17f;
            dragPitch=Lerp(dragPitch,k.Sprinting?1.14f:.86f,.18f);
            hard=Lerp(hard,owner.Growth.Stone(owner.BladeTip),.32f);
            var rock=SloanMix.Clip("Drag");
            var dirt=SloanMix.Clip("Soil");
            if(drag.clip!=rock){drag.Stop();drag.clip=rock;}
            if(soil.clip!=dirt){soil.Stop();soil.clip=dirt;}
            drag.pitch=dragPitch*SloanMix.Pitch("Drag");
            soil.pitch=dragPitch*SloanMix.Pitch("Soil");
            float loud=scrape?.39f:scraping?.21f+.12f*Clamp01(speed/14):0;
            BlendLoop(drag,SloanMix.Gain("Drag")*loud*Sqrt(scrape?1:hard));
            BlendLoop(soil,SloanMix.Gain("Soil")*loud*Sqrt(scrape?0:1-hard));
            if(k.Charging)
            {
                if(!winding)
                {
                    SloanMix.Play(sound,"Rise",.37f);
                    SloanMix.Play(sound,"Heart",.43f);
                }
                if(lastCharge<PickleCombat.ChargeTicks/2 && k.ChargeAge>=PickleCombat.ChargeTicks/2)
                    SloanMix.Play(sound,"Heart",.42f,.93f);
                if(lastCharge<PickleCombat.ChargeTicks && k.ChargeAge>=PickleCombat.ChargeTicks)
                {
                    SloanMix.Play(sound,"Heart",.54f,.81f);
                    SloanMix.Play(sound,"Bind",.23f,1.17f);
                }
            }
            winding=k.Charging;
            lastCharge=winding?k.ChargeAge:0;
            int untilContact=RoundToInt((float)k.Wind*60);
            // Fast links advance two ticks at a time. Trigger on crossings so
            // the lift and air cut survive skipped frames and never loop in hitstop.
            int prior=lastStroke==k.Combo?previousWind:untilContact+1;
            bool Due(int ticks)=>blade && prior>ticks && untilContact<=ticks && untilContact>0;
            if(tap && k.Height<.18 && Due(32))SloanMix.Play(sound,"Lift"+k.Combo,.135f);
            if(k.Combo==PickleCombat.Whirl && Due(16))SwordSounds.Play(sound,false,.32f);
            if(Due(tap?16:12) && (!tap || k.Combo!=2))
            {
                float pitch=(k.EmpoweredSwing?.85f:1)+.064f*Sin(k.Tick*.31f);
                SloanMix.Play(voice,"Effort",tap?(k.Combo==1?.16f:.25f):k.EmpoweredSwing?.47f:.47f,pitch);
            }
            if(Due(tap?8:7))SwordSounds.Play(sound,false,tap?.46f:k.EmpoweredSwing?.58f:.39f);
            lastStroke=blade?k.Combo:0;previousWind=untilContact;
            if((k.EFrame==38 && previousE!=38) || k.AirCatch && k.CatchAge==0 || k.Vaulting && k.QFrame==PickleCombat.CatchHit+16)SloanMix.Play(sound,"Rise",.50f);
            if(k.Vaulting && k.QFrame==PickleCombat.CatchHit+32)SwordSounds.Play(sound,false,.47f);
            int ritual=CeilToInt(216-k.RitualPose);
            if(k.Ritual>0)
            {
                var actor=owner.transform;
                bool Beat(int tick)=>Crossed(previousRitual,ritual,216-tick);
                // The 216 pose clock also drives the camera and the offline cue sheet.
                if(Beat(12))SloanMix.Play(sound,"Lever",.62f);
                if(Beat(45))SloanMix.Play(sound,"Swing",.43f,1.1f);
                if(Beat(55))
                {
                    var chest=actor.TransformPoint(.06f,1.44f,.29f);
                    owner.Growth.Splinter(chest,.84f,15);
                    owner.Growth.Burst(chest,12);
                    SloanMix.Play(sound,"Pierce",.88f);
                }
                if(Beat(62))SloanMix.Play(sound,"Heart",.56f);
                if(Beat(65))SloanMix.Play(sound,"Bark",.43f);
                if(Beat(83))SloanMix.Play(sound,"Heart",.51f,.96f);
                if(Beat(95))SloanMix.Play(sound,"Bind",.52f,.94f);
                if(Beat(104))SloanMix.Play(sound,"Heart",.62f,.89f);
                if(Beat(115))
                {
                    SloanMix.Play(sound,"Limb",.51f);
                    owner.Growth.GroundBurst(pos,true);
                }
                if(Beat(127))SloanMix.Play(sound,"Limb",.4f,.84f);
                if(Beat(140))SloanMix.WardenHit(sound,"Fist",0,.64f,.92f);
                if(Beat(144))SloanMix.Play(sound,"Heave",.72f);
                if(Beat(160))SloanMix.Play(sound,"Heart",.53f,.86f);
                if(Beat(175))SloanMix.Play(sound,"Break",.81f);
                if(Beat(181))SloanMix.Play(sound,"Emerge",.62f);
                if(Beat(205))
                {
                    SloanMix.WardenHit(sound,"Fist",2,.53f,.86f);
                    owner.Growth.Uproot(pos,actor.forward,false);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    bool palm=Beat(175);
                    if(palm || Beat(140))
                        owner.Growth.Uproot(actor.TransformPoint(side*(palm?1.59f:1.72f),.08f,palm?1.17f:.45f),
                            actor.right*side+actor.forward*.42f,palm);
                    float age=k.RitualPose-175;
                    if(age>=0 && age<35)
                    {
                        var seat=actor.TransformPoint(side*1.59f,.063f,1.17f);
                        Fractures(seat,age/35,1.86f,9);
                        for(int j=0;j<9;j++)
                        {
                            var ray=new Vector3(Cos(j*2.4f),0,Sin(j*2.4f));
                            Dust(seat+ray*.43f,ray,1.21f,age/31);
                        }
                    }
                }
            }
            if(k.Return>0 && previousReturn==0)SloanMix.Play(sound,"Recall",.86f);
            if(k.Life>0 && k.Life<=180 && (previousLife-1)/60>(k.Life-1)/60)
                SloanMix.Play(sound,"Heart",.64f-.0014f*k.Life,.82f+.001f*k.Life);
            previousLife=k.Life;
            previousRitual=ritual;previousReturn=k.Return;
            if(Crossed(previousHeavy,k.Heavy,72))SloanMix.Play(sound,"Limb",.51f,.76f);
            if(Crossed(previousHeavy,k.Heavy,42))SloanMix.Play(sound,"Swing",.59f,.8f);
            if(Crossed(previousSmash,k.Smash,49))SloanMix.Play(sound,"Limb",.36f,1.19f);
            if(Crossed(previousSmash,k.Smash,34))SloanMix.Play(sound,"Swing",.42f);
            previousHeavy=k.Heavy;previousSmash=k.Smash;
            if(k.EFrame!=previousE)
            {
                if(k.EFrame==16)SwordSounds.Play(sound,false,.68f);
                if(k.EFrame>=37 && previousE<37)
                {
                    var at=owner.World(k.Landing,.07);
                    SloanMix.Play(sound,"Plant",.55f);
                    owner.Growth.Chips(at,Vector3.up*.35f,.94f,16);
                    owner.Growth.Splinter(at,.74f,12);
                }
                if(k.EFrame>=38 && previousE<38 && k.EFrame<52)SloanMix.Play(sound,"Pull",.72f);
                previousE=k.EFrame;
            }
            if(!k.Waiting){lastBeat=-1;return;}
            int beat=BeatAt(k.WaitTicks);
            if(beat>lastBeat){SloanMix.Play(sound,"Heart",.35f+beat*.06f);lastBeat=beat;}
        }
        LineRenderer Line(int count,float width,Color color)
        {
            int i=used++;
            if(i>=strokes.Length) return null;
            if(!strokes[i])
            {
                var o=new GameObject("Briar stroke");
                o.transform.SetParent(owner.transform,false);
                var r=strokes[i]=o.AddComponent<LineRenderer>();
                r.sharedMaterial=ink; r.useWorldSpace=true;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.numCapVertices=2;
            }
            var line=strokes[i];
            line.enabled=true; line.positionCount=count;
            line.startColor=line.endColor=color;
            line.startWidth=line.endWidth=width;
            return line;
        }
        void Arc(Vector3 point,V dir,float radius,float angle,Color tint,float width)
        {
            var line=Line(37,width,tint);
            if(!line) return;
            for(int i=0;i<=36;i++)
            {
                float a=angle*(i/18f-1)+Atan2(dir.X,dir.Y);
                line.SetPosition(i,point+new Vector3(Sin(a),0,Cos(a))*radius);
            }
        }
        void Segment(Vector3 a,Vector3 b,float width,Color tint)
        {
            var line=Line(2,width,tint);
            if(!line) return;
            line.SetPosition(0,a); line.SetPosition(1,b);
        }
        // Ground projection of the unexpanded hit area. Target radii are applied
        // by the host per victim. Stroke zero denotes a landing circle.
        readonly Vector3[] boundary=new Vector3[96];
        void Footprint(Vector3 p,V dir,int stroke,float progress,int age=-1,float radius=0,int charge=0)
        {
            var d=new Vector3(dir.X,0,dir.Y);
            var w=new Vector3(dir.Y,0,-dir.X);
            bool impact=age>=0, fault=stroke==6;
            float fade=impact?1-SmoothStep(0,1,Max(0,age-(fault?20:stroke==4?PickleCombat.SlamWaveTicks:0))/(stroke==4?13f:16f)):1;
            if(fade<=0)return;
            Color edge=Color.Lerp(Edge,owner.Hostile?new Color(1,.57f,.28f):new Color(1,1,.68f),
                impact?fade:.48f*progress);
            bool basic=stroke>=1 && stroke<=3 || stroke==PickleCombat.Whirl;
            if(basic && !owner.Hostile)
                edge=Color.Lerp(new Color(.05f,1.11f,.48f),new Color(.73f,2.04f,.98f),impact?fade:.32f*progress);
            edge.a=fade*(.54f+.46f*progress);
            int count=0;
            Vector3 center=p;
            if(fault)
            {
                // Six radius-three fronts at 2 m intervals. Clip adjacent arcs
                // at their midplanes to retain the rounded ends and side scallops.
                center+=7*d;
                float join=Asin(1f/3);
                for(int sign=1;sign>=-1;sign-=2)
                for(int j=0;j<6;j++)
                {
                    float start=j==0?-PI/2:-join, end=j==5?PI/2:join;
                    int steps=j==0 || j==5?12:4;
                    for(int i=1;i<=steps;i++)
                    {
                        float a=Lerp(start,end,i/(float)steps);
                        boundary[count++]=center+sign*(d*(2*j-5+3*Sin(a))+w*(3*Cos(a)));
                    }
                }
            }
            else if(stroke==0 || stroke==PickleCombat.Whirl)
            {
                if(stroke==PickleCombat.Whirl)radius=PickleCombat.WhirlRadius;
                for(int i=0;i<48;i++)
                    boundary[count++]=p+radius*(d*Cos(i*PI/24)+w*Sin(i*PI/24));
            }
            else
            {
                float reach=(float)PickleCombat.Reach(stroke,charge);
                float half=(float)PickleCombat.HalfWidth(stroke);
                float span=Asin(half/reach);
                center+=d*(reach*.42f);
                boundary[count++]=p-w*half;
                for(int i=-12;i<=12;i++)
                {
                    float a=span*i/12;
                    boundary[count++]=p+reach*(d*Cos(a)+w*Sin(a));
                }
                boundary[count++]=p+w*half;
                if(stroke==4 && (impact || charge>0))
                {
                    // The outer arc is always the collision limit. The bright
                    // second arc sweeps out from the blade on impact.
                    float power=Clamp01(charge/(float)PickleCombat.ChargeTicks);
                    float front=impact?Lerp(2,reach,age/(float)PickleCombat.SlamWaveTicks):reach-.16f;
                    var glint=Color.Lerp(edge,owner.Hostile?new Color(2,.5f,.12f):new Color(2,1.65f,.61f),power);
                    glint.a=fade*(impact?.95f:.7f);
                    if(impact)
                    {
                        for(int echo=0;echo<3;echo++)
                        {
                            int elapsed=age-echo*2;
                            if(elapsed<0 || elapsed>PickleCombat.SlamWaveTicks)continue;
                            float radiusNow=echo==0?front:Lerp(2,reach,elapsed/(float)PickleCombat.SlamWaveTicks);
                            var hue=owner.Hostile?glint:echo==0?new Color(2.7f,1.72f,.38f):new Color(.18f,1.81f,.83f);
                            hue.a=glint.a*(echo==0?.94f:echo==1?.54f:.28f);
                            Arc(p,dir,radiusNow,Asin(Min(.99f,half/radiusNow)),hue,echo==0?.091f:.047f);
                        }
                    }
                    else Arc(p,dir,front,Asin(half/front),glint,.08f);
                    // The crest consumes the forecast. No crossbar or lingering
                    // filled rectangle behind the front. Each rail ends at the
                    // circular cap and shortens as the wave reaches that corner.
                    if(impact)
                    {
                        float remaining=1-SmoothStep(0,1,InverseLerp(PickleCombat.SlamWaveTicks-3,PickleCombat.SlamWaveTicks+2,age));
                        if(remaining>0)
                        {
                            float along=Max(0,front-.55f);
                            float corner=Sqrt(Max(0,reach*reach-half*half));
                            var sage=owner.Hostile?new Color(1,.22f,.055f,.74f):new Color(.24f,.74f,.41f,.43f);
                            var gilt=owner.Hostile?new Color(1,.43f,.11f,.78f):new Color(.95f,.73f,.24f,.56f);
                            sage.a*=remaining;
                            gilt.a*=remaining;
                            if(along<corner)
                            {
                                for(int sign=-1;sign<=1;sign+=2)
                                {
                                    var rail=Line(2,.035f,sage);
                                    if(!rail)continue;
                                    rail.SetPosition(0,p+d*along+w*(half*sign));
                                    rail.SetPosition(1,p+d*corner+w*(half*sign));
                                    rail.startColor=new Color(sage.r,sage.g,sage.b,0);
                                    rail.endColor=sage;
                                }
                            }
                            Arc(p,dir,reach,span,gilt,.044f);
                        }
                        return;
                    }
                    for(int i=1;i<=2;i++)
                    {
                        if(charge<i*PickleCombat.ChargeTicks/2)break;
                        var mark=p+d*((float)PickleCombat.Reach(4,i*PickleCombat.ChargeTicks/2)-.35f);
                        for(int sign=-1;sign<=1;sign+=2)
                            Segment(mark,mark-d*.52f+w*(sign*.62f),.075f,glint);
                    }
                }
            }
            var line=Line(count+1,impact?.135f*fade:.047f+.039f*progress,edge);
            int first=verts.Count;
            var fill=edge;
            fill.a*=impact?.22f:.13f;
            for(int i=0;i<=count;i++)
            {
                var point=i==count?center:boundary[i];
                verts.Add(point);
                mapping.Add(new Vector3(i*.033f,.5f,0));
                colors.Add(i==count?Color.clear:fill);
                if(i==count)break;
                if(line)line.SetPosition(i,point);
                indices.Add(first+count);indices.Add(first+i);indices.Add(first+(i+1)%count);
            }
            if(line)line.SetPosition(count,boundary[0]);
            if(fault)
            {
                for(int j=0;j<6;j++)
                {
                    var at=p+d*(2+2*j);
                    int elapsed=age-4*j;
                    if(elapsed<0)
                    {
                        Sprig(at-d*.36f,d,.48f+.4f*progress);
                        continue;
                    }
                    if(elapsed<9)Arc(at,dir,3,PI,edge*(1-elapsed/9f),.11f);
                }
            }
            // A short fan of tapered sparks travels along the contact edge.
            int tick=fault && age<20?age%4:fault?age-20:age;
            if(!impact)return;
            if(basic)
            {
                float flight=Clamp01(age/16f);
                for(int i=0;i<17;i++)
                {
                    var point=boundary[2+i*23/17];
                    var ray=(point-p).normalized;
                    var side=Vector3.Cross(ray,Vector3.up);
                    float spin=i*2.4f+flight*6;
                    float rise=Sin(flight*2.55f)*(.93f+.59f*Cos(i*7));
                    var root=point-ray*(.77f*(1-flight))+Vector3.up*rise+side*(.19f*Sin(spin));
                    float size=(.27f+.09f*Cos(i))*(1-flight*flight);
                    var axis=(ray*Cos(spin)+Vector3.up*Sin(spin))*size;
                    Petal(root-axis,root+axis,side*(size*.48f),
                        new Color(.02f,.69f,.31f,fade),new Color(.77f,2.26f,.89f,fade),1);
                }
            }
            if(tick>=10)return;
            var source=fault?p+d*(2+2*Min(5,age/4)):p;
            float t=tick*.1f;
            for(int i=0;i<12;i++)
            {
                float a=i*2.4f;
                var ray=d*Cos(a)+w*Sin(a);
                var from=fault || stroke==0 || stroke==PickleCombat.Whirl?source+ray*(.45f+t):Vector3.Lerp(center,boundary[1+i*2],.61f+t*.36f);
                var axis=(from-source).normalized+Vector3.up*(.44f+.34f*Sin(i*7));
                var wing=(Vector3.Cross(axis,Vector3.up)+Vector3.up*.75f)*(.052f*(1-t));
                int n=verts.Count;
                verts.Add(from-wing);verts.Add(from+wing);
                verts.Add(from+axis*((.84f+.41f*Sin(i*4))*(1-t)));
                for(int j=0;j<3;j++)
                {
                    mapping.Add(new Vector3(.5f,.5f,0));
                    colors.Add(j==2?(basic?new Color(.05f,1.6f,.46f,.83f*(1-t)):new Color(1,.51f,.09f,.6f*(1-t))):new Color(1,.96f,.72f,1-t));
                    indices.Add(n+j);
                }
            }
        }

        // One pooled mesh for the pointed, two-tone leaves inside the damage boundary.
        Mesh fronds;
        MeshRenderer foliage;
        readonly System.Collections.Generic.List<Vector3> verts=new System.Collections.Generic.List<Vector3>(512);
        readonly System.Collections.Generic.List<Color> colors=new System.Collections.Generic.List<Color>(512);
        readonly System.Collections.Generic.List<int> indices=new System.Collections.Generic.List<int>(1024);
        Color Edge=>owner.Hostile?new Color(.94f,.124f,.05f):new Color(.59f,.79f,.22f);
        readonly System.Collections.Generic.List<Vector3> mapping=new System.Collections.Generic.List<Vector3>(1024);
        void LeafUV(float kind)
        {
            mapping.Add(new Vector3(.5f,0,kind));mapping.Add(new Vector3(1,.5f,kind));
            mapping.Add(new Vector3(.5f,1,kind));mapping.Add(new Vector3(0,.5f,kind));
            mapping.Add(new Vector3(.5f,.5f,kind));
        }
        void Sprig(Vector3 stem,Vector3 axis,float length,bool indicator=true)
        {
            var wing=new Vector3(axis.z,0,-axis.x)*(.24f*length);
            var end=stem+axis*length;
            var mid=stem+axis*(length*.43f);
            var shade=owner.Hostile?new Color(.55f,.018f,.02f,.65f):new Color(.018f,.32f,.12f,.65f);
            var lit=owner.Hostile?new Color(1,.47f,.15f,.96f):new Color(.67f,1,.28f,.96f);
            if(!indicator){shade=new Color(.064f,.039f,.013f);lit=Straw;}
            int n=verts.Count;
            LeafUV(indicator?1:2);
            verts.Add(stem); verts.Add(mid+wing); verts.Add(end); verts.Add(mid-wing);
            verts.Add(mid+.018f*Vector3.up);
            colors.Add(shade);colors.Add(indicator?Edge:Leaf);colors.Add(lit);colors.Add(shade);colors.Add(lit);
            for(int j=0;j<4;j++){indices.Add(n+j);indices.Add(n+((j+1)%4));indices.Add(n+4);}
        }
        void DrawLeaves()
        {
            if(verts.Count==0){if(foliage)foliage.enabled=false;return;}
            if(!fronds)
            {
                var obj=new GameObject("Rootbreaker canopy");
                obj.transform.SetParent(owner.transform,false);
                fronds=new Mesh{name="Rootbreaker leaves"};
                fronds.MarkDynamic();
                obj.AddComponent<MeshFilter>().sharedMesh=fronds;
                foliage=obj.AddComponent<MeshRenderer>();
                foliage.sharedMaterial=ink;
                foliage.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                foliage.receiveShadows=false;
            }
            foliage.enabled=true;
            var tr=foliage.transform;
            for(int i=0;i<verts.Count;i++)verts[i]=tr.InverseTransformPoint(verts[i]);
            fronds.Clear();
            fronds.SetVertices(verts);fronds.SetUVs(0,mapping);fronds.SetColors(colors);fronds.SetTriangles(indices,0);
        }
        void Wreath(Vector3 p,V dir,float radius,float span,int count,float progress)
        {
            Arc(p,dir,radius,span,Edge,.052f);
            for(int i=0;i<count;i++)
            {
                float a=Atan2(dir.X,dir.Y)+span*(2*(i+.5f)/count-1);
                var normal=new Vector3(Sin(a),0,Cos(a));
                var tang=new Vector3(normal.z,0,-normal.x);
                var stem=p+normal*(radius-.055f);
                float size=.33f+.18f*progress+.1f*Cos(4*a);
                Sprig(stem,tang*.74f-normal*.67f,size);
                if(i%2==0)Sprig(stem,-tang*.38f-normal*.925f,size*.71f);
            }
        }
        // Fold each petal along its midrib. One dynamic mesh carries all stalks,
        // buds and crowns so a full eruption stays one draw, even after recovery.
        void Petal(Vector3 root,Vector3 tip,Vector3 width,Color shade,Color light,float kind=3)
        {
            int n=verts.Count;
            Vector3 mid=Vector3.Lerp(root,tip,.61f);
            LeafUV(kind);
            verts.Add(root);verts.Add(mid+width);verts.Add(tip);verts.Add(mid-width);
            verts.Add(mid+Vector3.up*(.45f*width.magnitude));
            colors.Add(shade);colors.Add(Color.Lerp(shade,light,.53f));colors.Add(light);
            colors.Add(shade);colors.Add(light);
            for(int j=0;j<4;j++){indices.Add(n+j);indices.Add(n+(j+1)%4);indices.Add(n+4);}
        }
        // The ribbon follows the animated blade. Old world-space samples survive the
        // recovery pose and taper off independently of the current player heading.
        const int Samples=17;
        readonly Vector3[] tips=new Vector3[Samples], grips=new Vector3[Samples];
        readonly float[] rush=new float[Samples];
        int head,history;
        // Quadratic B-spline over grip and unit blade directions. Interpolating
        // tips in Cartesian space shortens a fast swing and can turn the strip inside out.
        int History(int offset)=>(head+Samples-Clamp(offset,0,history-1))%Samples;
        void Sweep(PickleCombat k)
        {
            var tip=owner.BladeTip;
            var grip=owner.SwordGrip;
            float travel=Vector3.Distance(tip,tips[head]);
            bool blade=k.Action==ActionId.Blade;
            bool basic=blade && (k.Combo>=1 && k.Combo<=3 || k.Combo==PickleCombat.Whirl || k.Combo==5);
            bool cut=blade && k.Combo==PickleCombat.Whirl?k.BladeAge>=10 && k.BladeAge<=45:blade && !k.Charging && !k.Embedded && k.Wind<.24 && k.BladeAge<PickleCombat.Contact(k.Combo)+10;
            bool slashing=cut || k.EFrame>=11 && k.EFrame<36;
            if(k.Transformed || (tip-grip).sqrMagnitude<.01f){history=0;return;}
            if(history>0 && (Vector3.Distance(grip,grips[head])>2.8f ||
                Vector3.Dot((tip-grip).normalized,(tips[head]-grips[head]).normalized)<-.6f))history=0;
            if((basic || !blade) && slashing && history>0 && travel>.28f)
            {
                var wind=(tip-tips[head]).normalized;
                int count=Min(4,CeilToInt(travel*1.7f));
                for(int j=0;j<count;j++)
                {
                    float phase=Repeat(k.Tick*.618f+j*.31f,1);
                    var edge=Vector3.Lerp(tip,tips[head],j/(float)count);
                    var point=Vector3.Lerp(grip,edge,.49f+.49f*phase);
                    owner.Growth.Wake(point,wind*(.88f+1.64f*phase)+Vector3.up*.68f,.31f+.18f*phase);
                }
            }
            head=(head+1)%Samples;
            tips[head]=tip;
            grips[head]=grip;
            rush[head]=slashing && history>0?SmoothStep(0,1,InverseLerp(blade?.052f:.10f,basic?.255f:blade?.35f:.63f,travel)):0;
            history=Min(history+1,Samples);
            if(history<3)return;
            int active=0;
            for(int i=0;i<history;i++)if(rush[History(i)]>.001f)active=i+1;
            if(active==0)return;
            const int steps=5;
            // A rolled cross-section catches light when the plane of the
            // swing points into the camera. Use a consistent binormal through
            // the contact freeze, including samples with coincident tips.
            float phaseAge=blade?k.BladeAge/10f:0;
            float beat=blade?Clamp01(1-Abs(k.BladeAge-PickleCombat.Contact(k.Combo))*.21f):0;
            Vector3 curl=Vector3.zero;
            int end=Min(history-1,active+1)*steps;
            for(int i=0;i<=end;i++)
            {
                float t=i/(float)steps;
                int j=FloorToInt(t+.5f);
                float u=t-j+.5f;
                int a=History(j-1),b=History(j),c=History(j+1);
                float x=.5f*(1-u)*(1-u),z=.5f*u*u,y=1-x-z;
                Vector3 origin=grips[a]*x+grips[b]*y+grips[c]*z;
                var da=tips[a]-grips[a]; var db=tips[b]-grips[b]; var dc=tips[c]-grips[c];
                Vector3 axis=(da*x+db*y+dc*z).normalized*(da.magnitude*x+db.magnitude*y+dc.magnitude*z);
                float age=t/(Samples-1);
                float speed=x*rush[a]+y*rush[b]+z*rush[c];
                float alpha=SmoothStep(0,1,speed)*SmoothStep(0,1,(end-i)/7f);
                int n=verts.Count;
                float width=(blade?(.34f+.51f*speed)*(k.EmpoweredSwing?1.32f:1.13f):.51f)*(1-age*.63f);
                if(blade)
                {
                    var side=Vector3.Cross(axis,tips[a]-tips[c]);
                    if(side.sqrMagnitude>.0001f)
                    {
                        if(Vector3.Dot(curl,side)<0)side=-side;
                        curl=Vector3.Lerp(curl,side.normalized,.48f).normalized;
                    }
                }
                var bow=curl*((k.EmpoweredSwing?.87f:.59f)*speed*(1-age)*(1+.35f*beat));
                int rows=3;
                for(int row=0;row<rows;row++)
                {
                    float v=row*.5f;
                    verts.Add(origin+axis*(.84f+(v-.5f)*width)+bow*.24f);
                    mapping.Add(new Vector3(age,v,blade?(k.EmpoweredSwing?9:8):4));
                    colors.Add(blade?new Color(beat,phaseAge,0,alpha):new Color(1,.54f,.14f,alpha));
                    if(i==0 || row==0)continue;
                    int q=n+row,prior=q-rows;
                    indices.Add(prior-1);indices.Add(q-1);indices.Add(q);
                    indices.Add(prior-1);indices.Add(q);indices.Add(prior);
                }
            }
        }

        // Low, broken dust fans. Feather the outside edges and fold flat as the
        // shock passes. Keep all of them in the same mesh as the chipped bark.
        void Dust(Vector3 at,Vector3 outward,float scale,float age)
        {
            if(age<=0 || age>=1)return;
            float spread=scale*(.28f+.72f*age);
            float lift=scale*Sin(age*PI);
            var core=at+outward*spread;
            var side=Vector3.Cross(outward,Vector3.up);
            int n=verts.Count;
            mapping.Add(new Vector3(.5f,.5f,5));
            verts.Add(core+Vector3.up*(.21f*lift));
            colors.Add(new Color(.41f,.24f,.095f,.47f*(1-age)));
            for(int i=0;i<7;i++)
            {
                float a=2*PI*i/7;
                mapping.Add(new Vector3(.5f+.5f*Cos(a),.5f+.5f*Sin(a),5));
                verts.Add(core+side*(Cos(a)*spread*.88f)+outward*(Sin(a)*spread*.61f)+
                    Vector3.up*(Max(0,Sin(a))*.71f*lift));
                colors.Add(new Color(.71f,.53f,.28f,0));
                indices.Add(n);indices.Add(n+1+i);indices.Add(n+1+(i+1)%7);
            }
        }
        // The court sedge comes from BriarSpring. Keep the centre clear of the grass.
        void GroundWave(Vector3 origin,float t,bool vault,float radius)
        {
            float blast=Clamp01(t*4);
            if(t<.48f)
            {
                for(int i=0;i<14;i++)
                {
                    float angle=i*2.39996f;
                    var d=new Vector3(Cos(angle),0,Sin(angle));
                    Dust(origin+d*(.67f+.92f*Abs(Sin(i*9))),d,(vault?1.37f:1.09f)+.21f*Cos(i*4),
                         (t-.014f*(i%5))/.42f);
                }
            }
            if(blast>=1)return;
            float fade=1-blast;
            float reach=radius*(1-fade*fade*fade);
            var dust=new Color(.61f,.39f,.14f,.64f*fade);
            Arc(origin,V.UnitY,reach,PI,dust,.25f*fade);
            Arc(origin+Vector3.up*.06f,V.UnitY,reach*.88f,PI,Straw*fade,.058f*fade);
            for(int i=0;i<13;i++)
            {
                float a=i*2.39996f;
                Vector3 d=new Vector3(Cos(a),0,Sin(a));
                float h=Sin(PI*blast)*(.61f+.14f*Sin(i*7))*(vault?1.64f:1);
                var end=origin+d*reach*(.62f+.33f*Cos(i*8))+Vector3.up*h;
                Petal(end,end+d*.24f+Vector3.up*.22f,Vector3.Cross(d,Vector3.up)*.097f,
                    new Color(.069f,.042f,.02f,fade),dust);
            }
        }
        // Jagged seams open behind the shock front. Bark lips lift then settle.
        void Fractures(Vector3 p,float t,float radius,int count)
        {
            for(int i=0;i<count;i++)
            {
                float a=i*2.39996f;
                var ray=new Vector3(Cos(a),0,Sin(a));
                var side=Vector3.Cross(ray,Vector3.up);
                var last=p+ray*.24f;
                float reach=radius*(.77f+.22f*Cos(i*31));
                for(int j=1;j<=6;j++)
                {
                    float age=t-.019f*(j-1);
                    if(age<0)break;
                    var end=p+ray*(reach*j/6)+side*(.23f*Sin(i*13+j*7));
                    float breadth=(.24f-.023f*j)*(1-SmoothStep(0,1,t));
                    float lift=Max(0,1-age*4);
                    var peak=end+Vector3.up*(breadth*lift*(2+Sin(i+j)));
                    Petal(last,peak,side*breadth,new Color(.035f,.018f,.009f,1-t),
                        new Color(.32f,.17f,.08f,1-t));
                    last=end;
                }
            }
        }
        // Shoots lean into the planting point and close as the sword arrives.
        void LandingPin(Vector3 point,float t)
        {
            for(int i=0;i<9;i++)
            {
                float a=i*2.4f;
                var ray=new Vector3(Cos(a),0,Sin(a));
                var root=point+ray*(.24f+.22f*Sin(i*4)+.32f*(1-t));
                var tip=root-ray*.25f+Vector3.up*(.18f+t*(.34f+.13f*Cos(i)));
                Petal(root,tip,Vector3.Cross(ray,Vector3.up)*.11f,Leaf,owner.Hostile?Edge:Straw);
                Sprig(root,ray*.69f+Vector3.up*.57f,.38f,false);
            }
        }
        Mesh stoneMesh;
        Material stoneBark;
        Transform stone;
        int lastHurl;
        Vector3 release;
        void BuildStone()
        {
            using(var file=new System.IO.BinaryReader(new System.IO.MemoryStream(Resources.Load<TextAsset>("Stonecast").bytes)))
            {
                int count=file.ReadInt32();
                var vertices=new Vector3[count];
                var strata=new Color[count];
                var order=new int[count];
                for(int i=0;i<count;i++)
                {
                    vertices[i]=new Vector3(file.ReadSingle(),file.ReadSingle(),file.ReadSingle());
                    strata[i]=new Color(file.ReadSingle(),file.ReadSingle(),file.ReadSingle(),file.ReadSingle());
                    order[i]=i%3==0?i:i%3==1?i+1:i-1;
                }
                stoneMesh=new Mesh{name="Stonecast",vertices=vertices,colors=strata,triangles=order};
                stoneMesh.SetUVs(1,vertices);
                stoneMesh.RecalculateNormals();
            }
            stoneBark=new Material(Resources.Load<Shader>("HeartwoodBark"));
            stoneBark.SetTexture("_Grain",owner.GrainMap);
            stoneBark.SetFloat("_Stone",1);
            stone=new GameObject("Stonecast").transform;
            stone.SetParent(owner.transform,false);
            stone.gameObject.AddComponent<MeshFilter>().sharedMesh=stoneMesh;
            stone.gameObject.AddComponent<MeshRenderer>().sharedMaterial=stoneBark;
        }
        void ThrowStone(PickleCombat k)
        {
            int age=PickleCombat.HurlTicks-k.Hurl;
            int prior=lastHurl;
            lastHurl=k.Hurl;
            if(k.Hurl<=PickleCombat.HurlImpact || age<16 || k.Life<=0)
            {
                if(stone)stone.gameObject.SetActive(false);
                return;
            }
            if(!stone)BuildStone();
            var target=owner.World(k.HurlTarget,.28);
            var hand=owner.HurlHand;
            if(!stone.gameObject.activeSelf)stone.gameObject.SetActive(true);
            if(age>=20 && prior>PickleCombat.HurlTicks-20)
            {
                var dirt=new Vector3(hand.x,owner.Origin.y+.12f,hand.z);
                owner.Growth.Splinter(dirt,1.2f,26);
                SloanMix.Play(sound,"Heave",.55f,1.25f);
            }
            if(k.Hurl>=PickleCombat.HurlRelease || prior==0 || prior>PickleCombat.HurlRelease)release=hand;
            if(prior>PickleCombat.HurlRelease && k.Hurl<=PickleCombat.HurlRelease)SloanMix.Play(sound,"Pull",.9f);
            float t=InverseLerp(PickleCombat.HurlRelease,PickleCombat.HurlImpact,k.Hurl);
            float lift=1.7f+.11f*Vector3.Distance(target,release);
            Vector3 ArcPoint(float u)=>Vector3.Lerp(release,target,u)+Vector3.up*(4*lift*u*(1-u));
            float take=SmoothStep(0,1,InverseLerp(16,26,age));
            var pos=ArcPoint(t)-Vector3.up*(1-take)*.47f;
            stone.SetPositionAndRotation(pos,owner.transform.rotation*Quaternion.Euler(age*2+485*t,57*t,22+74*t));
            stone.localScale=Vector3.one*take;
            stoneBark.SetFloat("_Heat",1.25f+take*.72f+t*.82f);
            for(int j=1;j<=10 && t>0;j++)
            {
                float u=t-j*.013f;
                if(u<0)break;
                var chip=ArcPoint(u)+new Vector3(Sin(33*u+j),Cos(4*j+u*26),Sin(41*u))*.49f;
                Petal(chip,chip+(ArcPoint(u)-ArcPoint(u+.012f))*.62f,Vector3.up*.049f,Straw,Gold*(1-j*.076f));
            }
        }
        void Telegraph(PickleCombat k)
        {
            V d=k.Forward;
            var p=owner.World(k.Position,.065);
            if(k.AirCatch)
            {
                Wreath(owner.World(k.Landing,.065),d,Rootstock.SlamRadius,PI,30,
                    k.CatchAge/(float)(PickleCombat.Lift+PickleCombat.Descent));
                return;
            }
            if(k.Life>0)
            {
                if(k.Hurl>PickleCombat.HurlImpact)
                {
                    float progress=InverseLerp(PickleCombat.HurlTicks,PickleCombat.HurlImpact,k.Hurl);
                    var mark=owner.World(k.HurlTarget,.065);
                    Wreath(mark,d,PickleCombat.HurlRadius,PI,30,progress);
                    LandingPin(mark,progress);
                }
                if(k.Leap>0)Wreath(owner.World(k.LeapTarget,.065),d,PickleCombat.LeapRadius,PI,36,1-k.Leap/45f);
                if(k.Heavy>PickleCombat.HeavyImpact)
                {
                    var center=owner.World(k.Position+d*3f,.065);
                    float progress=(PickleCombat.HeavyTicks-k.Heavy)/48f;
                    Wreath(center,d,PickleCombat.HeavyRadius,PI,42,progress);
                    for(int i=0;i<18;i++)
                    {
                        float a=i*PI/9;
                        var radial=new Vector3(Cos(a),0,Sin(a));
                        var stem=center+radial*PickleCombat.HeavyRadius*(1-.76f*progress);
                        Sprig(stem,-radial,.48f+.28f*progress);
                    }
                }
                if(k.Smash>22)Wreath(owner.World(k.Position+d*2.1f,.065),d,PickleCombat.SmashRadius,PI,26,(52-k.Smash)/30f);
                return;
            }
            if(k.Action==ActionId.Blade && k.Wind>0)
            {
                if(k.Combo>0)Footprint(p,d,k.Combo,Clamp01(k.BladeAge/(float)PickleCombat.Contact(k.Combo)),charge:k.ChargeAge);
            }
            if(k.Action==ActionId.Roots && k.EFrame<52)
            {
                var end=owner.World(k.AimPoint,.065);
                Footprint(end,d,0,Clamp01(k.EFrame/52f),radius:2.2f);
                if(k.EFrame<37)LandingPin(end,Clamp01(k.EFrame/37f));
                if(k.EFrame>=37)
                {
                    float pull=InverseLerp(37,52,k.EFrame);
                    float bloom=Clamp01((k.WaitTicks+k.EFrame-36)/12f);
                    VineCrown(end,bloom*(1-.41f*pull),pull);
                    if(k.EFrame>38 && k.Tick%2==0)
                        owner.Growth.Wake(p+Vector3.up*.25f,(p-end).normalized*2,.32f);
                }
                else if(k.EFrame>23 && k.Tick%2==0)
                    owner.Growth.Wake(owner.BladeTip,-owner.transform.forward*1.7f,.21f);
            }
            if(!k.Vaulting)return;
            var axis=new Vector3(d.X,0,d.Y);
            if(k.QFrame>=94 && k.QFrame<PickleCombat.CatchHit)
            {
                var center=owner.World(k.AimPoint,.065);
                float progress=(k.QFrame-94)/12f;
                Wreath(center,d,Rootstock.SlamRadius,PI,28,progress);
                Arc(center+Vector3.up*.026f,d,Rootstock.CoreRadius,PI,owner.Hostile?Edge:Gold,.072f);
                for(int i=0;i<8;i++)
                {
                    var ray=Quaternion.Euler(0,i*45,0)*axis;
                    Sprig(center+ray*(Rootstock.CoreRadius-.07f),-ray+Vector3.up*.52f,.3f+.53f*progress);
                }
            }
        }
        void Pulse(Cue c,float t,bool vault,bool warden)
        {
            var p=owner.World(c.Point,.1);
            V d=c.Forward;
            float fade=1-t;
            bool slam=c.Kind==ActionId.Slam;
            if(warden)
            {
                bool heavy=c.Kind==ActionId.Quake;
                float radius=c.Kind==ActionId.Meteor?PickleCombat.HurlRadius:heavy?PickleCombat.HeavyRadius:slam?PickleCombat.LeapRadius:PickleCombat.SmashRadius;
                GroundWave(p,t,slam || heavy,radius);
                Fractures(p,t,radius,heavy?17:slam?13:9);
                return;
            }
            Color tint=slam?Gold:Leaf;
            tint.a=fade;
            var dir=new Vector3(d.X,0,d.Y);
            var side=new Vector3(d.Y,0,-d.X);
            if(c.Kind==ActionId.Spin)
            {
                var line=Line(35,.099f*fade,tint);
                if(!line)return;
                line.startWidth=.003f;
                line.endColor=new Color(.84f,.58f,.25f,fade);
                for(int j=0;j<35;j++)
                {
                    float a=2*PI*(j/34f-.5f)+t*3;
                    line.SetPosition(j,p+(dir*Cos(a)+side*Sin(a))*4.8f+Vector3.up*(.93f+.37f*Sin(2*a)));
                }
                for(int i=0;i<24;i++)
                {
                    float a=2.4f*i+t*5;
                    float r=2.8f+1.88f*Repeat(i*.371f+t*.45f,1);
                    var radial=dir*Cos(a)+side*Sin(a);
                    var tangent=side*Cos(a)-dir*Sin(a);
                    var basePt=p+radial*r+Vector3.up*(.14f+t*(1.2f+.74f*Sin(i*8)));
                    Petal(basePt,basePt+tangent*(.59f+.46f*fade)+Vector3.up*.32f,
                        (radial+Vector3.up)*.105f,Leaf*fade,Straw*fade);
                }
                return;
            }
            if(slam)
            {
                GroundWave(p,t,vault,Rootstock.SlamRadius);
                Footprint(p,d,0,1,RoundToInt(t*81),Rootstock.SlamRadius);
            }
            if(c.Kind!=ActionId.Roots)return;
            Footprint(p,d,0,1,RoundToInt(t*20),2.2f);
            Fractures(p,t,2.16f,11);
            VineCrown(p,1-t*t,t+1);
            for(int i=0;i<11;i++)
            {
                var axis=new Vector3(Sin(i*2.4f),0,Cos(i*2.4f));
                Dust(p+axis*.88f,axis,.95f+.22f*Sin(i*2),t);
            }
        }
        // Thorn roots unfurl from the hilt, flex under tension and tear out on arrival.
        // All strands share the tether's ridged bark and dynamic mesh.
        void VineCrown(Vector3 p,float spread,float tension)
        {
            for(int i=0;i<8;i++)
            {
                float a=i*2.39996f;
                var ray=new Vector3(Cos(a),0,Sin(a));
                var side=Vector3.Cross(ray,Vector3.up);
                float growth=SmoothStep(0,1,Clamp01(spread*1.34f-.28f*Abs(Sin(i*7))));
                if(growth<.02f)continue;
                float reach=(1.64f+.38f*Sin(i*14))*growth;
                float lift=.15f+.14f*Min(1,tension)+.73f*Sin(PI*Clamp01(tension-1));
                for(int pass=0;pass<2;pass++)
                for(int j=0;j<=10;j++)
                {
                    if(pass==1 && j!=4 && j!=7)continue;
                    float t=j*.1f;
                    float wave=Sin(PI*t);
                    var at=p+ray*(.09f+reach*t)+side*(.23f*wave*Sin(t*7+i))+
                        Vector3.up*growth*(wave*lift*(1+.55f*Cos(i+t*8))+.32f*(1-t)*(1-t));
                    float sap=Max(0,1-Abs(t-Repeat(tension*1.7f+i*.27f,1))*5);
                    if(pass==0)
                    {
                        BarkRing(at,side,Vector3.up,(.117f-.112f*t)*growth,2*t,sap,j==0);
                        continue;
                    }
                    var thorn=at+(Vector3.up*(.29f+.16f*Cos(i))+side*(j==4?.16f:-.16f)-ray*.17f)*growth;
                    Petal(at,thorn,side*.074f*growth,new Color(.083f,.047f,.018f),owner.Hostile?Edge:Straw);
                    Sprig(at,(ray+side*Sin(i*5)+Vector3.up*.6f).normalized,.32f*growth,false);
                }
            }
        }
        // Each ring shares the same frame along the stem so the bark stays
        // attached as the hand and hilt move. Duplicate the seam for the UVs.
        const int Sides=10;
        void BarkRing(Vector3 at,Vector3 side,Vector3 up,float r,float v,float sap,bool first)
        {
            for(int i=0;i<=Sides;i++)
            {
                float u=i/(float)Sides;
                float a=u*2*PI+.19f*Sin(2*v);
                var radial=side*Cos(a)+up*Sin(a);
                float ridge=.5f+.5f*Cos(4*a+Sin(v*4));
                float light=Clamp01(.33f+.61f*radial.y+.22f*ridge);
                var wood=Color.Lerp(new Color(.063f,.027f,.012f),new Color(.44f,.27f,.064f),light);
                int n=verts.Count;
                verts.Add(at+radial*r*(.86f+.23f*ridge));
                mapping.Add(new Vector3(u,v,6));
                colors.Add(Color.Lerp(wood,Straw,sap*ridge));
                if(first || i==0)continue;
                int p=n-Sides-1;
                indices.Add(p-1);indices.Add(p);indices.Add(n);
                indices.Add(p-1);indices.Add(n);indices.Add(n-1);
            }
        }
        void Tether(int frame)
        {
            if(frame<=Rootstock.Throw || frame>=Rootstock.Arrive+4)return;
            var state=owner.State;
            var end=owner.SwordGrip;
            var span=owner.ThrowHand-end;
            float length=span.magnitude;
            if(length<.06f)return;
            var axis=span/length;
            var side=Vector3.Cross(Abs(axis.y)>.98f?Vector3.forward:Vector3.up,axis).normalized;
            var up=Vector3.Cross(axis,side);
            float age=state.WaitTicks;
            float warning=SmoothStep(0,1,InverseLerp(Rootstock.MaxWait-24,Rootstock.MaxWait,age));
            float phase=HeartPhase(age);
            float beat=state.Waiting?Pow(Max(0,Cos(phase*PI*2)),5):0;
            float pull=state.AirCatch?state.CatchAge/(float)PickleCombat.Lift:Rootstock.Pull(frame);
            float tension=SmoothStep(0,1,Max(warning,pull*4));
            float scale=SmoothStep(0,1,InverseLerp(Rootstock.Throw,Rootstock.Throw+4,frame))*
                SmoothStep(0,1,length/.78f)*(1-SmoothStep(0,1,InverseLerp(.78f,1,pull)));
            if(scale<.001f)return;

            // Keep both endpoints pinned. Slack settles under gravity, then
            // straightens on recall. A pulse travels from the hilt to the hand.
            float slack=(1-tension)*Min(.54f,length*.12f);
            for(int pass=0;pass<2;pass++)
            for(int j=0;j<=48;j++)
            {
                if(pass==1 && j%5!=2)continue;
                float t=j/48f;
                float wave=state.Waiting?phase:pull;
                float sap=Clamp01(1-Abs(t-wave)*6);
                var at=end+span*t+slack*Sin(PI*t)*
                    (side*(.25f*Sin(t*11+age*.035f)+.09f*Sin(t*27))-Vector3.up*(.75f+.13f*Sin(t*15)));
                float radius=scale*(.086f+.022f*Cos(t*31)+.018f*sap+.034f*beat*(1-t));
                if(pass==0)
                {
                    BarkRing(at,side,up,radius,4*t,sap,j==0);
                    continue;
                }
                float a=j*2.4f;
                var outwards=side*Cos(a)+up*Sin(a);
                var wing=Vector3.Cross(axis,outwards);
                float size=scale*Min(1,length*.4f)*(.86f+.21f*Sin(j)+.23f*sap);
                var bud=at+size*(outwards*.23f+axis*.085f);
                Petal(at,bud,wing*.061f*size,new Color(.081f,.04f,.018f),Straw);
                Sprig(bud,(axis*.75f+outwards*.62f+wing*.39f).normalized,.42f*size,false);
                Sprig(bud,(axis*.53f+outwards*.42f-wing*.86f).normalized,.31f*size,false);
            }
        }
        struct Print
        {
            public Vector3 point;
            public float force;
            public int age;
        }
        readonly Print[] prints=new Print[4];
        int nextPrint;
        void WardenSteps(Heartwood tree,bool running)
        {
            if(tree.Touchdown(out var point,out var knuckle))
            {
                point.y=owner.Origin.y+.055f;
                float force=(knuckle?1.08f:.72f)*(running?1.16f:1);
                prints[nextPrint++%prints.Length]=new Print{point=point,force=force};
                owner.Growth.Footfall(point,running && knuckle);
                if(knuckle)owner.Growth.Chips(point,Vector3.up*.37f,force*.74f,7);
                SloanMix.WardenHit(sound,"Step",stepIndex++%3,.52f*force,knuckle?.84f:.98f);
            }
            // Retain the impact in world space as the body moves beyond it.
            for(int i=0;i<prints.Length;i++)
            {
                ref var mark=ref prints[i];
                if(mark.force<=0)continue;
                float t=++mark.age/32f;
                if(t>=1){mark.force=0;continue;}
                Fractures(mark.point,t,1.18f*mark.force,mark.force>=1?7:4);
                if(t>.7f)continue;
                for(int j=0;j<8;j++)
                {
                    var ray=new Vector3(Cos(j*2.4f),0,Sin(j*2.4f));
                    Dust(mark.point+ray*(.28f*mark.force),ray,mark.force*(.97f+.23f*Cos(j*5)),t*1.45f);
                }
            }
        }
        void WardenWake(PickleCombat k)
        {
            var at=owner.transform.position;
            var up=Vector3.up;
            var growth=owner.Growth;
            if(k.Return>0)
            {
                float f=k.ReturnPose;
                float age=f<56?12*f/56:f<96?Lerp(12,35,(f-56)/40):f<111?Lerp(35,68,(f-96)/15):f<209?Lerp(68,103,(f-111)/98):103+(f-209)*.55f;
                var seat=at+owner.transform.TransformVector(.49f,.09f,.81f);
                if(Crossed(previousReturn,k.Return,PickleCombat.ReturnAt(56)))
                    growth.Footfall(at,true);
                if(age>=12 && age<35)
                {
                    float tension=InverseLerp(12,35,age);
                    if(k.Return%4==0)growth.Chips(seat,Vector3.zero,.36f+tension*.7f,4);
                    Fractures(seat,(1-tension)*.42f,.75f+1.24f*tension,8);
                }
                if(Crossed(previousReturn,k.Return,PickleCombat.ReturnAt(96)))
                {
                    growth.GroundBurst(seat,true);
                    growth.Chips(seat,up,1.22f,27);
                    growth.Splinter(seat,1.18f,21);
                }
                if(age>=35 && age<90)GroundWave(seat,(age-35)/55f,true,4.2f);
                // The sword bites into its own patch of ground in front of Sloan.
                // Keep this spray small and pull it back towards his hand on release.
                var bite=owner.transform.TransformPoint(.54f,.055f,2.63f);
                if(Crossed(previousReturn,k.Return,PickleCombat.ReturnAt(111)))
                {
                    growth.Chips(bite,up*.46f,.76f,16);
                    growth.Splinter(bite,.63f,10);
                }
                if(age>=68 && age<115)
                {
                    Fractures(bite,(age-68)/47f,1.08f,6);
                    for(int i=0;i<8;i++)
                    {
                        var ray=new Vector3(Cos(i*2.4f),0,Sin(i*2.4f));
                        Dust(bite+ray*.09f,ray,.66f+.11f*Cos(i*7),Clamp01((age-67)/17f));
                    }
                }
                if(Crossed(previousReturn,k.Return,PickleCombat.ReturnAt(209)))
                {
                    var pull=(owner.SwordGrip-bite).normalized;
                    growth.Chips(bite,up*1.45f+pull*1.1f,.52f,10);
                    growth.Wake(bite,up*.86f+pull*1.5f,.19f);
                }
                if(age>=12 && age<=91)
                {
                    float a=age*2.4f;
                    var ray=new Vector3(Cos(a),0,Sin(a));
                    growth.Wake(at+ray*(.87f+.25f*Sin(age))+.25f*up,-ray*.54f+up*(age<35?2.89f:5.3f),.27f);
                }
            }
            if(k.Life>0 && owner.Warden!=null)
            {
                var tree=owner.Warden;
                WardenSteps(tree,k.Sprinting);
                if(k.Leap>0 && previousLeap==0)
                {
                    growth.Footfall(at,true);
                    SloanMix.Play(sound,"Heave",.56f,1.19f);
                }
                if(k.Leap>0 || k.Heavy>0 || k.Smash>0)
                {
                    if(k.Tick%2==0)
                    {
                        var dir=owner.transform.forward;
                        growth.Wake(tree.RightFist,-dir*1.72f,.34f);
                        growth.Wake(tree.LeftFist,-dir*1.57f,.31f);
                    }
                    if(k.Leap>0)growth.Wake(at,Vector3.down*1.3f,.27f);
                }
            }
            else if(nextPrint!=0)
            {
                System.Array.Clear(prints,0,prints.Length);
                nextPrint=0;
            }
            previousLeap=k.Leap;
        }
        public void Tick(PickleCombat k)
        {
            used=0;
            verts.Clear();mapping.Clear();colors.Clear();indices.Clear();
            Sweep(k);
            if(k.Charging)BindWind(k);
            WardenWake(k);
            ThrowStone(k);
            surge.Tick(owner,k,stone);

            Telegraph(k);
            if(k.EFrame>=0 && k.CatchAge<PickleCombat.Lift)Tether(k.EFrame+89);
            if(k.CatchAge==PickleCombat.Lift)
            {
                owner.Growth.Burst(owner.SwordGrip,12);
                SloanMix.Play(sound,"Heart",.89f);
            }
            Foley(k);
            bool hit=false;
            int targets=0;
            foreach(var e in k.Events)
            {
                if(e.Raw>0)
                {
                    if(targets++<4 && e.Kind!=ActionId.Blade)owner.Growth.Splinter(owner.World(e.Point,1.16),.72f,9);
                    hit|=e.Kind==ActionId.Blade;
                    continue;
                }
                if(e.Kind==ActionId.Blade)
                {
                    pulses[next++%pulses.Length]=new Bloom{cue=e,stroke=k.Combo,charge=k.ChargeAge};
                    continue;
                }
                // Fault is also the Warden standard punch. Human Fault has its
                // own presentation, so only the transformed motor owns this hit.
                if(e.Kind==ActionId.Fault && k.Life>0)
                    SloanMix.WardenHit(sound,"Fist",fistIndex++%3,.78f);
                if(e.Kind==ActionId.Shrink || e.Kind==ActionId.Fault)continue;
                bool warden=e.Kind==ActionId.Quake || k.Life>0;
                pulses[next++%pulses.Length]=new Bloom{cue=e,vault=k.Vaulting,warden=warden};
                var at=owner.World(e.Point,.075);
                if(warden)
                {
                    bool crush=e.Kind==ActionId.Quake || e.Kind==ActionId.Meteor, leap=e.Kind==ActionId.Slam;
                    SloanMix.Play(sound,"Break",crush?.87f:.74f,leap?1.12f:e.Kind==ActionId.Meteor?1.06f:.94f);
                    if(e.Kind==ActionId.Meteor)SloanMix.Play(sound,"Fracture",.31f);
                    owner.Growth.Splinter(at,crush?1.68f:leap?1.45f:1.17f,crush?54:leap?40:28);
                    owner.Growth.GroundBurst(at,crush || leap);
                    owner.Growth.Chips(at,Vector3.up*.5f,crush?1.85f:1.23f,crush?34:18);
                    continue;
                }
                if(e.Kind==ActionId.Slam)
                {
                    SloanMix.Play(sound,k.Vaulting?"Bloom":"Quake",.76f);
                    SloanMix.Play(sound,"Fracture",.46f);
                    owner.Growth.GroundBurst(at,k.Vaulting);
                    owner.Growth.Splinter(at,1.23f,23);
                }
                else if(e.Kind==ActionId.Roots)
                {
                    SloanMix.Play(sound,"Quake",.62f);
                    owner.Growth.Chips(at,Vector3.up*.62f,1.26f,20);
                    owner.Growth.Splinter(at,.98f,14);
                }
                else if(e.Kind==ActionId.Spin)SwordSounds.Play(sound,false,.47f);
            }
            if(hit)Hit();
            else if(targets>0)SloanMix.Play(sound,"Contact",.53f);
            for(int i=0;i<pulses.Length;i++)
            {
                var kind=pulses[i].cue.Kind;
                if(kind==ActionId.Blade)
                {
                    ref var strike=ref pulses[i];
                    const int shardLife=13;
                    int duration=strike.stroke==6?36:strike.stroke==4?PickleCombat.SlamWaveTicks+shardLife:16;
                    if(strike.age>=duration){strike=default;continue;}
                    if(strike.stroke==4)
                    {
                        var axis=new Vector3(strike.cue.Forward.X,0,strike.cue.Forward.Y);
                        var across=Vector3.Cross(Vector3.up,axis);
                        var foot=owner.World(strike.cue.Point,.14);
                        float end=(float)PickleCombat.Reach(4,strike.charge);
                        int steps=CeilToInt((end-2)*1.45f);
                        var prev=foot+axis*2;
                        for(int j=1;j<=steps;j++)
                        {
                            float u=j/(float)steps;
                            float age=(strike.age-CeilToInt(PickleCombat.SlamWaveTicks*u))/(float)shardLife;
                            var point=foot+axis*Lerp(2,end,u)+across*(.17f*Sin(42*j)*(1-u));
                            if(age<0 || age>=1){prev=point;continue;}
                            if(age==0)owner.Growth.Splinter(point,.75f,5);
                            float peak=Sin(PI*Pow(age,.61f));
                            for(int side=-1;side<=1;side+=2)
                            {
                                var direction=axis*.24f+side*across;
                                var high=point+direction*(.28f+peak*.33f)+Vector3.up*(peak*(.77f+.37f*Cos(j*7+side)));
                                Petal(prev,high,axis*.44f,new Color(.14f,.085f,.052f,1-age),new Color(.64f,.46f,.23f,1-age));
                                Petal(point,high,across*.22f,new Color(.33f,.22f,.1f,1-age),new Color(1.92f,1.06f,.26f,1-age));
                                Dust(point,direction,.71f,age);
                            }
                            Segment(prev,point,.076f*(1-age),Color.Lerp(new Color(2.76f,1.87f,.38f,1),new Color(.08f,.96f,.52f,0),age));
                            prev=point;
                        }
                    }
                    if(strike.age<(strike.stroke==6?36:16))
                        BreakWind(strike);
                    Footprint(owner.World(strike.cue.Point,.09),strike.cue.Forward,strike.stroke,1,strike.age++,charge:strike.charge);
                    continue;
                }
                int life=pulses[i].warden || kind==ActionId.Slam?81:kind==ActionId.Spin?24:20;
                if(kind==ActionId.Idle || pulses[i].age>=life)continue;
                Pulse(pulses[i].cue,pulses[i].age++/(float)life,pulses[i].vault,pulses[i].warden);
            }
            DrawLeaves();
            for(int i=used;i<strokes.Length && strokes[i];i++) strokes[i].enabled=false;
        }
        public void Dispose()
        {
            surge.Dispose();
            Object.Destroy(voice);
            if(stone)Object.Destroy(stone.gameObject);
            if(stoneMesh)Object.Destroy(stoneMesh);
            if(stoneBark)Object.Destroy(stoneBark);
            if(fronds)Object.Destroy(fronds);
            Object.Destroy(ink); Object.Destroy(soil); Object.Destroy(drag); Object.Destroy(sound);
        }
    }
}
