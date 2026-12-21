using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // A bounded, tick-driven batch shared by both pincers, the legs and brood.
    sealed class TitanIchor
    {
        struct Burst { public Vector3 at,axis; public int start; public float size; public bool cut,pincerHit; }
        readonly Burst[] stains=new Burst[22],fountains=new Burst[6];
        int stainIndex;
        Camera view;
        // 0..3 walking legs, 4 free pincer, 5 embedded pincer.
        readonly Burst[] strikes=new Burst[6];
        float health=-1,chip;
        int lastLoss=-1000,contact=-1000;
        Vector3 contactPoint;
        GUIStyle damageStyle;
        string damageText;
        float damage;
        readonly List<Vector2> offsets=new List<Vector2>(8000);
        readonly Burst[] bursts=new Burst[14];
        int clawBurst=10;
        readonly int[] broodBirth=new int[SharedBattle.BroodLimit];
        readonly float[] broodHealth=new float[SharedBattle.BroodLimit];
        readonly bool[] broodLive=new bool[SharedBattle.BroodLimit];
        readonly int[] woundsSeen=new int[4];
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
            LoadFragments();
            surface.enabled=false;
        }

        Burst Spray(Vector3 at,int tick,float size,int part=-1,bool cut=false)
        {
            var axis=part<0?Vector3.zero:new Vector3(Sign(at.x),0,.44f).normalized;
            var burst=new Burst{at=at,start=tick,size=size,axis=axis,pincerHit=part==5};
            if(part>=0)
            {
                // Keep the original pivot for the reaction. Only project the
                // spray to the near face of the armour at the moment of contact.
                strikes[part]=burst;
                contact=tick;
            }
            if(!view)view=Camera.main;
            var toward=view?(view.transform.position-at).normalized:Vector3.back;
            float shell=part<0?.36f:part<4?2.36f:part==5?0:1.06f;
            if(view)shell=Min(shell,Max(0,Vector3.Distance(view.transform.position,at)-2.6f));
            burst.at+=toward*shell;
            burst.axis=Vector3.ProjectOnPlane(toward,Vector3.up).normalized;
            burst.cut=cut;
            if(part>=0)contactPoint=burst.at;
            if(cut && part>=0)fountains[part]=burst;
            stains[stainIndex]=burst;
            stainIndex=(stainIndex+1)%stains.Length;
            // A cleave can kill ten hatchlings on the same tick as an armour
            // break. Reserve four slots for the claw itself.
            if(part>=0)
            {
                bursts[clawBurst]=burst;
                clawBurst=clawBurst==bursts.Length-1?10:clawBurst+1;
            }
            else
            {
                bursts[next]=burst;
                next=(next+1)%10;
            }
            return burst;
        }

        float Trail(int tick)=>Lerp(chip,health,SmoothStep(0,1,InverseLerp(10,39,tick-lastLoss)));

        int dripAt,dripCell,dripHead,opened;
        struct Leak { public int section,cell,start; public bool active,free; public Vector3 release; }
        readonly Leak[] leaks=new Leak[12];
        readonly ulong[] previousShell=new ulong[SharedBattle.ShellRegions];
        readonly float[] priorPlates=new float[SharedBattle.ShellSections];
        readonly Burst[] seep=new Burst[4];
        int seepHead;
        // Use the same axial row and angular sector as the host. This also
        // puts a guest's fragments at the attack, independent of observer yaw.
        static Vector3 ChipPosition(SharedBattle b,int region,int cell)=>ChipPosition(b,region,cell,out _);
        static Vector3 ChipPosition(SharedBattle b,int region,int cell,out Vector3 outward)
        {
            float row=(cell>>4)+.5f;
            float run=region>=8?30+(region-8)*4+row:region*4+(region==7?.5f:1)*row;
            var a=b.JawPoint(run);
            var next=b.JawPoint(run+.1f);
            var axis=new Vector3(next.X-a.X,next.Y-a.Y,next.Z-a.Z).normalized;
            Vector3 across=Vector3.Cross(axis,Vector3.up).normalized;
            float angle=(cell&15)*(PI/8);
            outward=across*Cos(angle)+Vector3.Cross(across,axis)*Sin(angle);
            float width=run<19?.66f+2.15f*Pow(run/19,.65f):Min(4.1f,.34f+run*.137f);
            float height=Min(5,.56f+run*.43f);
            if(run>30)width=4.4f;
            var pos=new Vector3(a.X,a.Y,a.Z)+across*(Cos(angle)*width);
            pos+=Vector3.Cross(across,axis)*(Sin(angle)*height);
            if(run<=30 && b.BridgeDown && Sin(angle)>.42f)
                pos.y=b.TineTop(run,pos.z-b.AimZ)-.08f;
            return pos;
        }
        void Puncture(int section,int cell,int tick)
        {
            foreach(var leak in leaks)
                if(leak.active && leak.section==section && leak.cell==cell && tick-leak.start<24)return;
            leaks[dripHead]=new Leak{section=section,cell=cell,start=tick,active=true};
            dripHead=(dripHead+1)%leaks.Length;
        }

        void Bleed(SharedBattle b,int now)
        {
            // Start at the impact, then revisit individual open cells. An odd
            // stride walks the full 1024-bit map including the reachable arm.
            if(b.ClawInReach && now>=dripAt)
            {
                dripAt=now+7;
                for(int n=0;n<previousShell.Length*64;n++)
                {
                    dripCell=(dripCell+101)%(previousShell.Length*64);
                    int section=dripCell>>6,cell=dripCell&63;
                    if((previousShell[section]&(1UL<<cell))==0)continue;
                    Puncture(section,cell,now);
                    break;
                }
            }
            for(int i=0;i<leaks.Length;i++)
            {
                ref var leak=ref leaks[i];
                if(!leak.active)continue;
                int age=now-leak.start;
                if(age<0 || age>74 || !leak.free && !b.ClawInReach){leak.active=false;continue;}
                float seed=Repeat(leak.cell*.618f+leak.section*.371f,1);
                int hang=17+(int)(seed*12);
                float beat=.5f+.5f*Sin(age*.36f);
                float size=.12f+.10f*seed;
                if(!leak.free)
                {
                    var anchor=ChipPosition(b,leak.section,leak.cell,out var outward);
                    float u=Clamp01((float)age/hang);
                    var neck=anchor+outward*(.20f+u*(.42f+.15f*beat));
                    leak.release=neck+Vector3.down*(u*u*.93f);
                    if(age<hang)
                    {
                        float bulge=size*SmoothStep(0,1,u*3)*(1+.4f*beat);
                        if(view)bulge*=InverseLerp(1.3f,3.1f,Vector3.Distance(view.transform.position,anchor));
                        if(bulge<.005f)continue;
                        for(int j=0;j<6;j++)
                        {
                            float s=j*.2f;
                            var knot=Vector3.Lerp(anchor,neck,s)+Vector3.down*(.93f*s*s*u*u);
                            float width=bulge*(.9f+.25f*Cos(s*8)-.45f*s*u);
                            Drop(knot,Vector3.down,width,.25f,new Color(.39f,.014f,.044f,1));
                        }
                        Drop(leak.release,Vector3.down,bulge,.28f,new Color(.88f,.058f,.096f,1));
                        continue;
                    }
                    leak.free=true;
                }
                // After the strand breaks, leave it in world space as the claw rises.
                float t=(age-hang)/60f;
                var p=leak.release+Vector3.down*(2*t+16*t*t);
                float floor=b.WalkingFloor(p.x,p.z);
                if(p.y<floor){leak.active=false;continue;}
                if(view)size*=InverseLerp(1.3f,3.1f,Vector3.Distance(view.transform.position,p));
                Drop(p,Vector3.down,size*(1-t),.27f+.73f*t,new Color(.71f,.026f,.064f,1-t));
            }
        }
        int previousBank=-1;
        bool firstTorn,lastTorn;
        void ReadHealth(SharedBattle b)
        {
            // Use only confirmed boss HP. Multiple contacts between snapshots
            // (including party damage) count once and never double-count a proc.
            float hp=b.Claw.Hp;
            if(health>hp)
            {
                int tick=b.HuntTick;
                chip=Max(health,Trail(tick));
                // Match the change in the displayed whole-HP bar, including fractional armour scaling.
                damage=(tick-lastLoss<13?damage:0)+CeilToInt(health)-CeilToInt(hp);
                damageText=damage>0?"−"+(int)damage:null;
                lastLoss=tick;
            }
            health=hp;
        }

        public void Hud(SharedBattle b,Camera lens,float w,float h)
        {
            view=lens;
            int age=b.HuntTick-lastLoss;
            if(age<0 || age>47 || damageText==null || b.Winner>=0)return;
            Color old=GUI.color;
            float fade=1-SmoothStep(0,1,InverseLerp(28,47,age));
            if(b.HuntTick>=205)
            {
                float left=w*.5f-190;
                float fill=380*Clamp01(health/b.Claw.MaxHp);
                float lost=380*Clamp01(Trail(b.HuntTick)/b.Claw.MaxHp)-fill;
                if(lost>0)
                {
                    GUI.color=Color.Lerp(Color.white,new Color(1,.69f,.18f),Clamp01(age*.1f));
                    GUI.DrawTexture(new Rect(left+fill,38,lost,8),Texture2D.whiteTexture);
                }
            }
            // Bias the number to the outside shoulder, clear of the reticle,
            // catch cue, hero and ability strip. Never attribute it to a player.
            Vector3 point=lens.WorldToViewportPoint(contactPoint);
            if(Abs(contact-lastLoss)<=4 && point.z>0 && point.x>.03f && point.x<.97f)
            {
                // Incoming hits already occupy the right shoulder of the local hero.
                float x=Clamp(Min(point.x*w-65,w*.5f-106),89,w-89);
                float y=Clamp((1-point.y)*h-109-age*1.1f,104,h-201);
                var rect=new Rect(x-72,y,144,49);
                damageStyle??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
                damageStyle.fontSize=RoundToInt((damage>=140?32:26)+10*(1-SmoothStep(0,1,age/9f)));
                GUI.color=new Color(1,1,1,fade);
                damageStyle.normal.textColor=Color.black;
                for(int i=0;i<4;i++)
                {
                    var shadow=rect;
                    shadow.x+=i%2==0?2:-2;shadow.y+=i<2?2:-2;
                    GUI.Label(shadow,damageText,damageStyle);
                }
                damageStyle.normal.textColor=Color.Lerp(Color.white,new Color(.78f,1,.29f),Clamp01(age*.083f));
                GUI.Label(rect,damageText,damageStyle);
            }
            GUI.color=old;
        }

        // Applied after the current frame's authored pose, before resolving
        // shoulder geometry. Never freeze party time or move the hurt volume.
        public void Recoil(SharedBattle b,int part,Transform limb)
        {
            var hit=strikes[part];
            int age=b.HuntTick-hit.start;
            if(age<0 || age>=23 || hit.size==0 || b.Winner>=0 || (part==5 && !b.Exposed))return;
            float force=(.68f+.32f*SmoothStep(0,1,age/3f))*(1-SmoothStep(0,1,InverseLerp(5,17,age)));
            float flex=(force-.17f*Sin(PI*InverseLerp(13,23,age)))*hit.size;
            // Short compression followed by a slower spring back. Torque
            // around the contact so the tip stays within melee reach.
            limb.RotateAround(hit.at,Vector3.Cross(Vector3.up,hit.axis),flex*(part<4?7:4.5f));
            limb.position+=(hit.axis*.20f+Vector3.up*.23f)*flex;
        }

        void ReadHits(SharedBattle b)
        {
            bool hit=b.Claw.DamageSerial!=serial;
            serial=b.Claw.DamageSerial;
            bool lostHealth=health>b.Claw.Hp;
            ReadHealth(b);
            if(b.Trial==0)
            {
                // Swapping which wrist is active must not replay old wounds.
                int bank=(b.SecondClaw?2:0)+b.ActiveCell;
                if(previousBank!=bank)
                {
                    previousBank=bank;
                    System.Array.Clear(leaks,0,leaks.Length);
                    opened=0;
                    for(int i=0;i<previousShell.Length;i++)previousShell[i]=b.ShellMask(i);
                    for(int i=0;i<priorPlates.Length;i++){
                        priorPlates[i]=b.PlateHealth(i);
                        if(priorPlates[i]<=0)opened|=1<<i;
                    }
                }
                bool first=b.SecondClaw && !firstTorn;
                bool last=b.Winner==0 && !lastTorn;
                int mask=0;
                for(int i=0;i<previousShell.Length;i++)
                {
                    ulong bits=b.ShellMask(i),added=bits&~previousShell[i];
                    previousShell[i]=bits;
                    if(added==0 || !b.ClawInReach)continue;
                    int cell=i==b.HitSection?b.HitCell:0;
                    while((added&(1UL<<cell))==0)cell=(cell+1)&63;
                    Puncture(i,cell,b.HuntTick);
                    Spall(ChipPosition(b,i,cell),b.HuntTick,i,b.PlateHealth(Min(i,7))<=0);
                }
                for(int i=0;i<SharedBattle.ShellSections;i++){
                    float remaining=b.PlateHealth(i);
                    // Guests see quantized armour and health. A strike can
                    // damage an already chipped spot without shedding a piece.
                    if(i==b.HitPlate && remaining<priorPlates[i])hit=true;
                    priorPlates[i]=remaining;
                    float loss=1-remaining;
                    if(loss<.999f)continue;
                    mask|=1<<i;
                    if((opened&(1<<i))==0 && b.ClawInReach)
                    {
                        var split=ChipPosition(b,b.HitSection,b.HitCell);
                        Spray(split,b.HuntTick,b.SecondClaw?1.45f:1.22f,5,true);
                        if(b.SecondClaw && b.Exposed)Rupture(split,b.HuntTick,1,false);
                    }
                }
                hit|=lostHealth && !first && !last;
                firstTorn=b.SecondClaw;lastTorn=b.Winner==0;opened=mask;
            }
            int freshest=-1;
            for(int i=0;i<b.Limbs.Length;i++)
            {
                var q=b.Limbs[i];
                if(q==null)continue;
                // Guest impact and pose packets can arrive on separate frames.
                if(i<4 && b.Severed(i))
                {
                    int cut=b.CutTick(i);
                    if(cut>0 && fountains[i].start!=cut)
                        Spray(new Vector3(q.X,q.Deck+1.5f,q.Z),cut,1.65f,i,true);
                    if(b.HuntTick-cut<=2)hit=false;
                    flash[i]=0;
                    continue;
                }
                if(q.Flash>0 && (q.Flash>flash[i] || i<4 && woundsSeen[i]!=b.Wound(i)))
                {
                    if(i<4)woundsSeen[i]=b.Wound(i);
                    float tear=i<4?b.Wound(i)*.075f:0;
                    Spray(new Vector3(q.X,q.Deck+q.Y+1.35f,q.Z),b.HuntTick,(b.Claw.LastHeavy?1.33f:1)+tear,i);
                    hit=false;
                }
                if(q.Flash>0 && (freshest<0 || q.Flash>flash[freshest]))freshest=i;
                flash[i]=q.Flash;
            }
            if(hit && (b.Exposed || b.ClawInReach))
            {
                var spot=b.ContactPoint(b.Claw,b.Me.X,b.Me.Z);
                if(b.Trial==0){
                    var point=ChipPosition(b,b.HitSection,b.HitCell);
                    // The lower sectors can be embedded in a fresh crater.
                    point.y=Max(point.y,b.WalkingFloor(point.x,point.z)+.32f);
                    float tear=1-b.PlateHealth(b.HitPlate);
                    var fresh=Spray(point,b.HuntTick,(b.Claw.LastHeavy?1.36f:1.08f)+.19f*tear,5);
                    fresh.size*=.76f+.32f*tear;
                    seep[seepHead]=fresh;
                    seepHead=(seepHead+1)%seep.Length;
                }else Spray(b.OnTine?new Vector3(b.Me.X+b.Side*.65f,b.Me.Deck+.55f,b.Me.Z):new Vector3(spot.X+b.Side*.94f,b.AimY+1.8f,spot.Y),b.HuntTick,b.Claw.LastHeavy?1.4f:1.07f,5);
            }
            else if(hit && freshest>=0)
            {
                var q=b.Limbs[freshest];
                Spray(new Vector3(q.X,q.Deck+q.Y+1.35f,q.Z),b.HuntTick,.9f,freshest);
            }
            for(int i=0;i<Min(b.Brood.Length,broodBirth.Length);i++)
            {
                var q=b.Brood[i];
                // HP and birth ticks are replicated, attack serials are host-local.
                bool same=broodLive[i] && q.Born==broodBirth[i];
                bool wounded=same && q.Hp<broodHealth[i];
                bool killed=wounded && q.Hp<=0;
                broodLive[i]=q.Hp>0;
                broodBirth[i]=q.Born;broodHealth[i]=q.Hp;
                if(!wounded)continue;

                Spray(new Vector3(q.X,b.WalkingFloor(q.X,q.Z)+q.Y+.5f,q.Z),b.HuntTick,killed?.69f:.44f,cut:killed);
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

        // Billboard art uses the combat atlas, in the same draw as the shale.
        void Glint(Vector3 at,Motif motif,float width,float height,float angle,Color tint)
        {
            while(offsets.Count<v.Count)offsets.Add(Vector2.zero);
            Vector3 local=space.InverseTransformPoint(at);
            Vector2 right=new Vector2(Cos(angle),Sin(angle)),up=new Vector2(-right.y,right.x);
            int first=v.Count;
            for(int j=0;j<4;j++)
            {
                float x=j==1 || j==2?1:0,y=j>=2?1:0;
                v.Add(local);
                offsets.Add(right*((x-.5f)*width)+up*((y-.5f)*height));
                colors.Add(tint);
                uv.Add(new Vector4(x,y,(float)motif,1));
            }
            indices.Add(first);indices.Add(first+1);indices.Add(first+2);
            indices.Add(first+2);indices.Add(first+3);indices.Add(first);
        }

        void Triangle(int a,int b,int c)
        {
            indices.Add(a);indices.Add(b);indices.Add(c);
        }

        // Sample consecutive moments of a ballistic stream. The narrower
        // bright ridge is offset from the dark outer edge like wet enamel.
        void Jet(Burst wound,int i,float age,bool fountain)
        {
            float t=age-.018f*i;
            if(t<0 || t>.68f)return;
            float seed=Repeat(i*.713f+wound.start*.079f,1);
            float sign=i%2==0?1:-1;
            var side=Vector3.Cross(Vector3.up,wound.axis);
            float lift=(fountain?6+seed*7:3+seed*5)*Min(1,wound.size);
            float bias=Sin(wound.start*1.3f+i*7.56f);
            Vector3 velocity=side*(sign*(fountain?1.1f+seed*5:4+i*.86f)+bias*2.1f)
                +wound.axis*(.7f+seed+bias*2)+Vector3.up*lift;
            float tail=Max(0,t-(fountain?.19f:.12f)-.035f*bias);
            for(int j=0;j<=9;j++)
            {
                float s=j/9f,flight=Lerp(tail,t,s);
                var p=wound.at+velocity*flight-Vector3.up*(flight*flight*19);
                p+=side*(.125f*Sin(flight*25+seed*5)*s);
                var normal=Vector3.Cross(velocity-Vector3.up*(38*flight),wound.axis).normalized;
                float a=1-SmoothStep(0,1,InverseLerp(.25f,.65f,t));
                float width=(fountain?.087f:.098f)*wound.size*a*(.09f+.91f*Sin(PI*s))*(1+.53f*Sin(56*flight+i));
                if(view)width*=InverseLerp(1.2f,3.1f,Vector3.Distance(view.transform.position,p));
                if(j==0)
                {
                    var trail=(velocity-Vector3.up*(38*flight)).normalized;
                    var head=wound.at+velocity*t-Vector3.up*(t*t*19)+side*bias*.19f+trail*.26f;
                    float scale=view?InverseLerp(1.2f,3.1f,Vector3.Distance(view.transform.position,head)):1;
                    Drop(head,trail,wound.size*a*(.026f+.043f*seed)*scale,.22f*a*scale,
                        new Color(.1f,.95f,.012f,a));
                }
                int n=v.Count;
                Vertex(p-normal*width,new Color(.004f,.18f,.032f,a),-1,s);
                Vertex(p+normal*(width*.43f)+wound.axis*(width*.28f),new Color(.17f,.82f+.61f*seed,.065f,a),.4f,s);
                Vertex(p+normal*width,new Color(.019f,.52f,.045f,a),1,s);
                if(j>0)
                {
                    Triangle(n-3,n-2,n);Triangle(n,n-2,n+1);
                    Triangle(n-2,n-1,n+1);Triangle(n+1,n-1,n+2);
                }
            }
        }

        void Pool(Burst wound,int age,SharedBattle b)
        {
            if(wound.size==0 || age<9 || age>=600)return;
            float fade=1-SmoothStep(0,1,InverseLerp(420,600,age));
            var p=wound.at;
            p.y=b.WalkingFloor(p.x,p.z)+.042f;
            float spread=wound.size*SmoothStep(0,1,InverseLerp(9,42,age))*(wound.cut?1.23f:.88f);
            int start=v.Count;
            Vertex(p,new Color(.008f,.11f,.019f,fade),0,0);
            for(int i=0;i<16;i++)
            {
                float angle=i*PI/8+wound.start;
                var ray=new Vector3(Cos(angle),0,Sin(angle));
                float r=spread*(.66f+.56f*Repeat(i*.587f+wound.start*.17f,1));
                var q=p+ray*r;
                q.y=b.WalkingFloor(q.x,q.z)+.041f;
                if(Abs(q.y-p.y)>.43f)q=p;
                Vertex(q,new Color(.013f,.23f,.04f,fade*.76f),ray.x,ray.z);
                Triangle(start,start+1+i,start+1+(i+1)%16);
            }
            for(int i=0;i<6;i++)
            {
                float angle=i*2.4f+wound.start;
                var q=p+new Vector3(Cos(angle),0,Sin(angle))*spread*(1.27f+.19f*i);
                q.y=b.WalkingFloor(q.x,q.z)+.046f;
                if(Abs(p.y-q.y)<1)
                    Drop(q,Vector3.down,spread*(.17f-.018f*i),.015f,new Color(.065f,.34f,.045f,fade));
            }
        }

        // A fast expanding, torn sheet with a darker belly and wet beads along
        // its breaking edge. The leading drops detach and continue on ballistic arcs.
        void Crown(Burst wound,float t)
        {
            if(t>.48f || wound.size<.85f)return;
            float scale=wound.size*(wound.cut?.81f:.53f);
            var side=Vector3.Cross(Vector3.up,wound.axis);
            float fade=1-SmoothStep(0,1,InverseLerp(.14f,.41f,t));
            for(int j=0;j<=28;j++)
            {
                float theta=(j-14)*.122f;
                float tooth=Repeat(j*.7237f+wound.start*.133f,1);
                float fan=Sin(theta);
                var heading=side*fan+Vector3.up*(.17f+Cos(theta))+wound.axis*(.3f+.52f*tooth);
                var speed=heading*((5+6*tooth)*scale);
                var tip=wound.at+speed*t-Vector3.up*(16*t*t);
                float curl=t*(.53f+.23f*tooth);
                var root=wound.at+speed*curl-Vector3.up*(16*curl*curl);
                int n=v.Count;
                float edge=Clamp01(1.23f-Abs(fan));
                Vertex(root,new Color(.008f,.085f,.026f,.76f*fade*edge),0,0);
                Vertex(Vector3.Lerp(root,tip,.81f),new Color(.03f,.59f+.32f*tooth,.04f,fade*edge),0,0);
                Vertex(tip,new Color(.49f,1.38f,.095f,fade*edge),0,0);
                if(j>0 && tooth>.15f && fade>.01f)
                {
                    Triangle(n-3,n-2,n);Triangle(n,n-2,n+1);
                    Triangle(n-2,n-1,n+1);Triangle(n+1,n-1,n+2);
                }
            }
            for(int j=0;j<19;j++)
            {
                float theta=(j-9)*.19f;
                float f=Repeat(j*.866f+wound.start*.323f,1);
                var velocity=(side*Sin(theta)+Vector3.up*(.18f+Cos(theta))+wound.axis*.51f)*((7+f*5)*scale);
                var p=wound.at+velocity*t-Vector3.up*(16*t*t);
                float size=(.028f+.054f*f)*scale*(1-InverseLerp(.25f,.48f,t));
                if(view)size*=InverseLerp(1.2f,3.1f,Vector3.Distance(view.transform.position,p));
                var axis=(velocity-Vector3.up*(32*t)).normalized;
                Drop(p,axis,size,size*(2+f*3),new Color(.03f,.71f,.025f,1));
                Drop(p+size*(Vector3.up+wound.axis)*.53f,axis,size*.33f,size,new Color(1,1.96f,.55f,1));
            }
        }

        void Draw(Burst wound,float t,SharedBattle b)
        {
            if(!wound.pincerHit || wound.cut)Crown(wound,t);
            if(t<.17f && wound.size>.76f)
            {
                float f=1-SmoothStep(0,1,t/.17f);
                float angle=(wound.start%2==0?.67f:-.67f)+t*.7f;
                float size=wound.size*(1+.65f*(1-f));
                var core=wound.at+Vector3.up*.2f;
                Glint(core,Motif.Impact,1.65f*size,1.65f*size,angle,new Color(2.25f,1.67f,.51f,f));
                Glint(core,Motif.Silk,.17f*size,3.4f*size,angle,new Color(2.9f,2.6f,1.64f,f));
            }
            for(int i=0;i<(wound.size<.8f?2:wound.cut?7:wound.pincerHit?1:4);i++)Jet(wound,i,t,false);
            for(int i=0;i<(wound.size<.8f?21:wound.cut?68:38);i++)
            {
                float a=i*2.4f+wound.start*.37f,f=Repeat(i*.741f,1),k=Repeat(i*.319f,1);
                float u=t-f*.055f;
                if(u<0)continue;
                Vector3 ray=(new Vector3(Cos(a),0,Sin(a))+wound.axis*.53f).normalized;
                Vector3 speed=(ray*(2+6*k)+Vector3.up*(2+7*f))*wound.size;
                Vector3 point=wound.at+ray*(wound.size*.31f)+speed*u-Vector3.up*(16*u*u);
                float fade=1-InverseLerp(.42f,1.03f,u);
                float width=(.035f+.073f*f)*wound.size*fade;
                if(view)width*=InverseLerp(1.55f,3.6f,Vector3.Distance(view.transform.position,point));
                if(width<=0)continue;
                float ground=b.WalkingFloor(point.x,point.z);
                if(point.y<ground)
                {
                    if(ground>wound.at.y || i%3!=0)continue;
                    float land=(speed.y+Sqrt(speed.y*speed.y+64*(wound.at.y-ground)))/32;
                    point=wound.at+ray*(wound.size*.31f)+speed*land;
                    point.y=b.WalkingFloor(point.x,point.z)+.027f;
                    Drop(point,Vector3.down,width*1.7f,.025f,wound.pincerHit?new Color(.38f,.015f,.033f,fade):new Color(.09f,.47f,.012f,fade));
                }
                else if(i%7==0 && !wound.cut && !wound.pincerHit)
                {
                    var spin=Quaternion.Euler(360*k+u*530,a*37,360*f-u*300);
                    CombatArt.Place(Relic.Shale,space,point,spin*Vector3.right*width*(3+3*k),spin*Vector3.up*width*2,
                        spin*Vector3.forward*width*.8f,new Color(.18f,.6f,.12f,fade),v,uv,colors,indices);
                    Drop(point+spin*Vector3.up*width,spin*Vector3.right,width*.68f,width*2,
                        new Color(.36f,1.38f,.035f,fade));
                }
                else
                {
                    float hot=1-InverseLerp(.025f,.19f,u);
                    var color=new Color(.008f+.13f*k+.15f*hot,.23f+.72f*k+.48f*hot,.06f+.08f*hot,fade);
                    if(wound.pincerHit && i%5!=0)color=new Color(.35f+.64f*k+.45f*hot,.018f+.05f*hot,.045f+.063f*k,fade);
                    Drop(point,(speed-Vector3.up*(32*u)).normalized,width,width*(1.7f+hot*5),color);
                }
            }
        }

        // Independent high-pressure pulses. Keep two concurrent tears so a wide
        // cleave cannot flood the near plane or fill the shared particle pool.
        readonly Burst[] arteries=new Burst[2];
        readonly Transform[] clots=new Transform[12];
        int arteryHead,previousMolt=-1;
        Transform pincer;
        Light spill;
        public void Molt(Transform limb)=>pincer=limb;

        void Rupture(Vector3 point,int tick,float force,bool cinematic)
        {
            arteries[arteryHead]=new Burst{at=point,start=tick,size=force,cut=cinematic};
            arteryHead=1-arteryHead;
        }

        void Pressure(SharedBattle b,int tick)
        {
            int age=FloorToInt(b.MoltFrame);
            if(b.Mutating && pincer)
            {
                // Spines push out from the wrist to the tips, then the jaws clap.
                if(previousMolt<57 && age>=57 && age<67)
                    Rupture(pincer.TransformPoint(13,4.1f,-3.6f),tick,.78f,true);
                if(previousMolt<71 && age>=71 && age<81)
                    Rupture(pincer.TransformPoint(20,3.2f,-2.65f),tick,.94f,true);
                if(previousMolt<84 && age>=84 && age<96)
                    Rupture(pincer.TransformPoint(26,1.9f,-1.7f),tick,1.3f,true);
            }
            previousMolt=age;
            if(spill)spill.enabled=false;
            for(int slot=0;slot<arteries.Length;slot++)
            {
                var pulse=arteries[slot];
                float t=(tick-pulse.start)/60f;
                bool active=pulse.size>0 && t>=0 && t<1.48f && pulse.cut==b.Mutating;
                for(int j=0;j<6;j++)
                {
                    int index=slot*6+j;
                    float u=t-.03f*j;
                    if(!active || !meat || u<0 || u>1.16f || pulse.cut)
                    {
                        if(clots[index] && clots[index].gameObject.activeSelf)clots[index].gameObject.SetActive(false);
                        continue;
                    }
                    var piece=clots[index]=Piece(clots[index],true);
                    float a=j*2.4f+pulse.start;
                    Vector3 velocity=new Vector3(5*Cos(a),8+.85f*j,4*Sin(a)-1);
                    var pos=pulse.at+velocity*u-Vector3.up*(15*u*u);
                    float floor=b.WalkingFloor(pos.x,pos.z);
                    piece.SetPositionAndRotation(pos,Quaternion.Euler(570*u,31*j,395*u));
                    piece.localScale=new Vector3(.45f,.23f,.39f)*((1-InverseLerp(.72f,1.16f,u))*Clamp01((pos.y-floor)*3));
                }
                if(!active)continue;
                float strength=pulse.size;
                var at=pulse.at;
                float flash=Exp(-t*8)+.55f*Exp(-Abs(t-.25f)*17);
                if(flash>.03f && (!spill || !spill.enabled || spill.intensity<flash*strength*6))
                {
                    if(!spill)
                    {
                        spill=new GameObject("Pincer haemolymph").AddComponent<Light>();
                        spill.transform.SetParent(space,false);
                        spill.type=LightType.Point;
                        spill.shadows=LightShadows.None;
                    }
                    spill.transform.position=at+Vector3.up;
                    spill.color=pulse.cut?new Color(1,.24f,.06f):new Color(.54f,1,.16f);
                    spill.range=8*strength;
                    spill.intensity=flash*strength*6;
                    spill.enabled=true;
                }
                if(flash>.02f)Glint(at,Motif.Glow,5*strength,4*strength,0,
                    pulse.cut?new Color(2.1f,.45f,.05f,.6f*flash):new Color(.65f,1.55f,.05f,.53f*flash));
                for(int i=0;i<66;i++)
                {
                    // First broad outward fan, then a taller second heartbeat.
                    float k=Repeat(i*.618f+.18f,1),angle=i*2.4f+pulse.start*.61f+Sin(i*12.17f);
                    float fragment=Repeat(i*.4142f+pulse.start*.177f,1);
                    float trail=Repeat(i*.3571f*pulse.start+.12f,1);
                    float u=t-(i<42?0:.235f)-fragment*.115f;
                    if(u<0 || u>1.15f)continue;
                    var dir=new Vector3(Cos(angle),0,Sin(angle));
                    var velocity=(dir*(i<42?6+k*6:4)+Vector3.up*(i<42?4+9*k:9+8*k))*strength;
                    velocity*=.65f+.61f*trail;
                    if(pulse.cut)
                    {
                        velocity.z-=4.8f;
                        velocity.y=velocity.y*.68f-4.9f;
                    }
                    var pos=at+velocity*u-Vector3.up*(17*u*u);
                    float fade=1-InverseLerp(.63f,1.15f,u);
                    if(view)fade*=InverseLerp(1.9f,4,Vector3.Distance(view.transform.position,pos));
                    if(fade<.01f)continue;
                    var moving=(velocity-Vector3.up*(34*u)).normalized;
                    if(i%7==0)
                        Glint(pos,Motif.Dust,1+u*3,1+u*2,angle,new Color(.27f,.65f,.04f,.18f*fade));
                    var color=i%5==0?new Color(.58f,.015f,.023f,fade):new Color(.08f+.43f*k,.53f+k,.025f,fade);
                    Drop(pos,moving,(.032f+.11f*fragment)*fade*strength,(.09f+1.23f*k*trail)*fade*strength,color);
                }
            }
        }

        // A short spurt followed by a slower recoil pulse. Each strand
        // stretches along its own ballistic arc and breaks into wet beads.
        // Paired lobes of a torn gill. The stalk stays at the puncture while
        // pressure pushes the folds out, then the heavy tips sag and recoil.
        void Gill(Burst wound,Vector3 across,float age,float size)
        {
            if(age<=0 || age>=.6f || size<.01f)return;
            float open=SmoothStep(0,1,age/.115f)*(1-SmoothStep(0,1,(age-.37f)/.23f));
            float sag=SmoothStep(0,1,age/.42f);
            const int sides=8;
            for(int row=0;row<=12;row++)
            {
                float u=row/12f;
                float bend=Sin(PI*u);
                float swell=.5f+.5f*Cos(u*PI*6-age*7);
                Vector3 centre=wound.at+size*open*(wound.axis*(.72f*u+.24f*bend)
                    +across*(.52f*u+.14f*Sin(u*PI*2))
                    +Vector3.up*(.55f*bend+u*(.65f-.95f*sag)));
                float radius=size*open*bend*(.122f+.136f*swell);
                int first=v.Count;
                for(int j=0;j<sides;j++)
                {
                    float angle=j*2*PI/sides;
                    float x=Cos(angle),y=Sin(angle);
                    Color tissue=Color.Lerp(new Color(.21f,.008f,.028f,1),new Color(.89f,.12f,.18f,1),swell);
                    if(j==2)tissue+=new Color(.44f,.39f,.28f,0);
                    Vertex(centre+radius*(across*x+Vector3.up*y*.78f),tissue,x,y);
                    if(row==0)continue;
                    int a=first+j,b=first+(j+1)%sides;
                    Triangle(a-sides,b-sides,a);
                    Triangle(b-sides,b,a);
                }
            }
        }

        void Sinew(Burst wound,float t)
        {
            if(wound.size<=0 || t<0 || t>.68f)return;
            var across=Vector3.Cross(Vector3.up,wound.axis);
            float size=wound.size;
            if(view)size*=InverseLerp(1.75f,3.5f,Vector3.Distance(view.transform.position,wound.at));
            Gill(wound,across,t,size);
            Gill(wound,-across,t-.06f,size*.74f);
            for(int i=0;i<8;i++)
            {
                float seed=Repeat(wound.start*.037f+i*.618f,1);
                float age=t-(i<5?0:.14f)-seed*.035f;
                if(age<0 || age>.49f)continue;
                var speed=(across*((i%2==0?1:-1)*(1.5f+4*seed))+wound.axis*(1.6f+seed)
                    +Vector3.up*(i<5?4.2f+seed*5:3+seed*3))*wound.size;
                float fade=1-SmoothStep(0,1,InverseLerp(.25f,.49f,age));
                for(int j=0;j<5;j++)
                {
                    float u=age-j*(.014f+.031f*age);
                    if(u<0)break;
                    var at=wound.at+speed*u-Vector3.up*(18*u*u);
                    var tangent=speed-Vector3.up*(36*u);
                    float width=wound.size*fade*(j==0?.105f:.064f-.009f*j);
                    if(view)width*=InverseLerp(1.45f,3.3f,Vector3.Distance(view.transform.position,at));
                    if(width<.003f)continue;
                    var tint=i%3==0?new Color(.66f,1.42f,.09f,fade):new Color(.86f+.52f*seed,.074f,.091f,fade);
                    Drop(at,tangent.normalized,width,width*1.4f+.021f*tangent.magnitude*fade,tint);
                }
            }
        }

        public void Tick(SharedBattle b,int residual)
        {
            ReadHits(b);
            v.Clear();uv.Clear();colors.Clear();indices.Clear();offsets.Clear();
            int now=b.HuntTick+residual;
            Fragments(b,now);
            if(b.Trial==0){Pressure(b,now);Bleed(b,now);}
            foreach(var pulse in seep)Sinew(pulse,(now-pulse.start)/60f);
            foreach(var stain in stains)Pool(stain,now-stain.start,b);
            foreach(var cut in fountains)
            {
                int age=now-cut.start;
                if(!cut.cut || age<0 || age>=102)continue;
                for(int j=0;j<4;j++)
                {
                    var pulse=cut;
                    pulse.start+=13*j;
                    pulse.size*=1-j*.18f;
                    if(!cut.pincerHit)pulse.at+=new Vector3(Sign(cut.at.x)*j*.83f,Sin(j*1.1f)*1.7f,j*.38f);
                    for(int i=0;i<6;i++)Jet(pulse,i,(age-j*13)/60f,true);
                }
            }
            foreach(var wound in bursts)
            {
                int age=b.HuntTick+residual-wound.start;
                if(wound.size>0 && age>=0 && age<66)Draw(wound,age/60f,b);
            }
            surface.enabled=v.Count>0;
            if(!surface.enabled)return;
            mesh.Clear();
            while(offsets.Count<v.Count)offsets.Add(Vector2.zero);
            mesh.SetVertices(v);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetUVs(1,offsets);
            mesh.SetTriangles(indices,0);
        }

        // One reusable pool for the simulated meal slots and falling laminate.
        // Debris is cosmetic. Food follows the host even when packets skip launch.
        struct Chip
        {
            public Vector3 origin,velocity;
            public int birth;
            public float radius;
        }
        readonly Chip[] chips=new Chip[56];
        readonly Transform[] flakes=new Transform[56];
        Transform[] pieces;
        int[] births;
        Vector3[] launch;
        int cursor;
        Mesh chitin,meat;
        Quaternion layFlat;
        Material plateMat,meatMat;
        static Material Finish(string map,float gloss,float glow)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){enableInstancing=true};
            var paint=Resources.Load<Texture2D>("Titan/"+map);
            m.SetTexture("_BaseMap",paint);
            m.SetFloat("_Smoothness",gloss);
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap",paint);
            m.SetColor("_EmissionColor",Color.white*glow);
            return m;
        }
        void LoadFragments()
        {
            var asset=Resources.Load<GameObject>("Titan/Fragments");
            if(!asset)return;
            foreach(var part in asset.GetComponentsInChildren<MeshFilter>(true))
            {
                if(part.name=="Meat")meat=part.sharedMesh;
                if(part.name=="Shard")chitin=part.sharedMesh;
            }
            // Some FBX importers keep Z-up on the mesh and rotate the parent.
            // These shards use the raw Mesh, so settle on the thin axis.
            layFlat=chitin && chitin.bounds.size.z<chitin.bounds.size.y?Quaternion.Euler(-90,0,0):Quaternion.identity;
            plateMat=Finish("ClawPaint",.65f,.38f);
            meatMat=Finish("SystolePaint",.79f,.42f);
        }
        Transform Piece(Transform t,bool edible)
        {
            if(!t)
            {
                t=new GameObject(edible?"Torn mantle":"Spalled shell").transform;
                t.SetParent(space,false);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=edible?meat:chitin;
                var r=t.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterial=edible?meatMat:plateMat;
                if(!edible)r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if(!t.gameObject.activeSelf)t.gameObject.SetActive(true);
            return t;
        }
        void Spall(Vector3 at,int now,int plate,bool torn)
        {
            for(int j=0;j<(torn?16:6);j++)
            {
                float turn=now*1.23f+j*2.4f+plate;
                var ray=new Vector3(Cos(turn),0,Sin(turn));
                float mass=Repeat(j*.619f+now*.101f,1);
                chips[cursor]=new Chip{
                    birth=now+j,origin=at+ray*(.11f+mass*.23f),
                    velocity=ray*(8-3*mass)+Vector3.up*(4+mass*5),
                    radius=(.09f+.32f*mass)*(torn?1.34f:.87f)};
                cursor=(cursor+1)%chips.Length;
            }
        }
        void Fragments(SharedBattle b,int now)
        {
            if(!meat || !chitin || b.Trial!=0)return;
            for(int i=0;i<chips.Length;i++)
            {
                var c=chips[i];
                float age=(now-c.birth)/60f;
                if(c.radius<=0 || age<0 || age>2.6f || b.Mutating)
                {
                    if(flakes[i] && flakes[i].gameObject.activeSelf)flakes[i].gameObject.SetActive(false);
                    continue;
                }
                var obj=flakes[i]=Piece(flakes[i],false);
                float floor=b.WalkingFloor(c.origin.x,c.origin.z);
                float flight=(c.velocity.y+Sqrt(c.velocity.y*c.velocity.y+56*Max(0,c.origin.y-floor)))/28;
                float t=Min(age,flight);
                var point=c.origin+c.velocity*t-Vector3.up*(14*t*t);
                float lift=Max(0,point.y-floor);
                float settled=Max(0,age-flight);
                point.y=b.WalkingFloor(point.x,point.z)+.065f+lift+.22f*Abs(Sin(settled*20))*Exp(-8*settled);
                float spin=t*504+i*103;
                obj.SetPositionAndRotation(point,Quaternion.Slerp(Quaternion.Euler(spin,i*59,-spin*.6f),
                    Quaternion.Euler(0,i*71,5*Sin(i))*layFlat,InverseLerp(0,.17f,settled)));
                float near=view?InverseLerp(1.2f,3.1f,Vector3.Distance(view.transform.position,point)):1;
                obj.localScale=new Vector3(1,.88f,1+.38f*Sin(i))*c.radius*near*(1-SmoothStep(0,1,InverseLerp(1.73f,2.6f,age)));
            }
            pieces??=new Transform[b.Meat.Length];
            births??=new int[b.Meat.Length];
            launch??=new Vector3[b.Meat.Length];
            for(int i=0;i<b.Meat.Length;i++)
            {
                var food=b.Meat[i];
                int age=now-food.Born;
                var end=new Vector3(food.X,b.WalkingFloor(food.X,food.Z)+.37f,food.Z);
                if(food.Born<=0 || food.Eaten || age>=480 || b.Mutating || b.Winner>=0)
                {
                    if(pieces[i] && pieces[i].gameObject.activeSelf)
                    {
                        if(food.Eaten && Abs(births[i])==food.Born)Spray(end,now,.52f);
                        pieces[i].gameObject.SetActive(false);
                    }
                    continue;
                }
                if(Abs(births[i])!=food.Born)
                {
                    births[i]=food.Born;
                    launch[i]=ChipPosition(b,b.HitSection,b.HitCell);
                }
                var obj=pieces[i]=Piece(pieces[i],true);
                float t=Clamp01(age/30f);
                float throb=Repeat(age+i*6,49);
                float beat=Exp(-.09f*Pow(throb-6,2))+.69f*Exp(-.13f*Pow(throb-16,2));
                float squash=Exp(-.048f*Pow(age-31,2));
                var pos=Vector3.Lerp(launch[i],end,t)+Vector3.up*(6*t*(1-t)+.054f*beat);
                // Keep the morsel broadside to a sloped crater rim instead of
                // burying one end in the embankment.
                float dx=b.WalkingFloor(food.X-.4f,food.Z)-b.WalkingFloor(food.X+.4f,food.Z);
                float dz=b.WalkingFloor(food.X,food.Z-.4f)-b.WalkingFloor(food.X,food.Z+.4f);
                var bank=Quaternion.FromToRotation(Vector3.up,new Vector3(dx,.8f,dz).normalized);
                obj.SetPositionAndRotation(pos,Quaternion.Slerp(Quaternion.identity,bank,t)*
                    Quaternion.Euler(360*t,137*i+170*t,180*(1-t)));
                obj.localScale=new Vector3(1+.18f*squash,.98f+.38f*beat-.49f*squash,1+.15f*beat)
                    *(1.49f+.17f*Sin(i))*(1-InverseLerp(450,480,age));
                if(age>=30 && age<43 && births[i]>0)
                {
                    Spray(end,food.Born+30,.68f);
                    births[i]=-food.Born;
                }
            }
        }
        public void Dispose(){if(spill)Object.Destroy(spill.gameObject);Object.Destroy(mesh);Object.Destroy(ink);Object.Destroy(plateMat);Object.Destroy(meatMat);}
    }
}
