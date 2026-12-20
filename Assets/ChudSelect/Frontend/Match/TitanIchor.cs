using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // A bounded, tick-driven batch shared by both pincers, the legs and brood.
    sealed class TitanIchor
    {
        struct Burst { public Vector3 at,axis; public int start; public float size; public bool cut; }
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
        readonly Burst[] bursts=new Burst[10];
        readonly int[] broodBirth=new int[6];
        readonly float[] broodHealth=new float[6];
        readonly bool[] broodLive=new bool[6];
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
            surface.enabled=false;
        }

        void Spray(Vector3 at,int tick,float size,int part=-1,bool cut=false)
        {
            var axis=part<0?Vector3.zero:new Vector3(Sign(at.x),0,.44f).normalized;
            var burst=new Burst{at=at,start=tick,size=size,axis=axis};
            if(part>=0)
            {
                // Keep the original pivot for the reaction. Only project the
                // spray to the near face of the armour at the moment of contact.
                strikes[part]=burst;
                contact=tick;
            }
            if(!view)view=Camera.main;
            var toward=view?(view.transform.position-at).normalized:Vector3.back;
            float shell=part<0?.36f:part<4?2.36f:part==5?.35f:1.06f;
            if(view)shell=Min(shell,Max(0,Vector3.Distance(view.transform.position,at)-2.6f));
            burst.at+=toward*shell;
            burst.axis=Vector3.ProjectOnPlane(toward,Vector3.up).normalized;
            burst.cut=cut;
            if(part>=0)contactPoint=burst.at;
            if(cut && part>=0)fountains[part]=burst;
            stains[stainIndex]=burst;
            stainIndex=(stainIndex+1)%stains.Length;
            bursts[next]=burst;
            next=(next+1)%bursts.Length;
        }

        float Trail(int tick)=>Lerp(chip,health,SmoothStep(0,1,InverseLerp(10,39,tick-lastLoss)));

        int dripAt;
        int opened,lastPlate;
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
            ReadHealth(b);
            if(b.Trial==0)
            {
                bool first=b.SecondClaw && !firstTorn;
                bool last=b.Winner==0 && !lastTorn;
                int mask=0;
                for(int i=0;i<SharedBattle.ShellSections;i++){
                    if(b.PlateHealth(i)>.001f)continue;
                    mask|=1<<i;
                    float run=(i+.5f)*b.PlateLength;
                    var split=new Vector3(b.PlateX(i),b.TineTop(run)-.16f,b.AimZ);
                    if((opened&(1<<i))==0)Spray(split,b.HuntTick,1.22f,5,true);
                    if(b.Exposed && (b.HuntTick+i*7)%23<3 && b.HuntTick>=dripAt){
                        dripAt=b.HuntTick+5;
                        Spray(split,b.HuntTick,.4f);
                    }
                }
                if(first && b.MutationAge<16 || last){
                    float run=((first?lastPlate:b.HitPlate)+.5f)*b.PlateLength;
                    Spray(new Vector3(b.AimX+(first?run:-run),b.TineTop(run),b.AimZ),b.HuntTick,1.91f,5,true);
                }
                firstTorn=b.SecondClaw;lastTorn=b.Winner==0;opened=mask;lastPlate=b.HitPlate;
            }
            bool hit=b.Claw.DamageSerial!=serial;
            serial=b.Claw.DamageSerial;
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
            if(hit && b.Exposed)
            {
                var spot=b.ContactPoint(b.Claw,b.Me.X,b.Me.Z);
                if(b.Trial==0){
                    float run=(b.HitPlate+.5f)*b.PlateLength;
                    float z=Clamp(b.Me.Z-b.AimZ,-Min(3,run*.31f),Min(3,run*.31f));
                    Spray(new Vector3(b.PlateX(b.HitPlate),b.TineTop(run,z)-.1f,b.AimZ+z),b.HuntTick,b.Claw.LastHeavy?1.37f:1,5);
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

                Spray(new Vector3(q.X,b.WalkingFloor(q.X,q.Z)+q.Y+.5f,q.Z),b.HuntTick,killed?1.04f:.64f,cut:killed);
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
            float lift=fountain?8+seed*9:4+seed*6;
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
                if(j==0)
                {
                    var trail=(velocity-Vector3.up*(38*flight)).normalized;
                    Drop(wound.at+velocity*t-Vector3.up*(t*t*19)+side*bias*.19f+trail*.26f,trail,wound.size*a*(.026f+.043f*seed),.22f*a,
                        new Color(.1f,.95f,.012f,a));
                }
                int n=v.Count;
                Vertex(p-normal*width,new Color(.004f,.18f,.032f,a),-1,s);
                Vertex(p+normal*(width*.43f)+wound.axis*(width*.28f),new Color(.29f,1.29f+.39f*seed,.04f,a),.4f,s);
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
                Vertex(q,new Color(.05f,.46f,.037f,fade*.88f),ray.x,ray.z);
                Triangle(start,start+1+i,start+1+(i+1)%16);
            }
            for(int i=0;i<6;i++)
            {
                float angle=i*2.4f+wound.start;
                var q=p+new Vector3(Cos(angle),0,Sin(angle))*spread*(1.27f+.19f*i);
                q.y=b.WalkingFloor(q.x,q.z)+.046f;
                if(Abs(p.y-q.y)<1)
                    Drop(q,Vector3.down,spread*(.17f-.018f*i),.015f,new Color(.13f,.64f,.025f,fade));
            }
        }

        void Draw(Burst wound,float t,SharedBattle b)
        {
            if(t<.17f && wound.size>.6f)
            {
                float f=1-SmoothStep(0,1,t/.17f);
                float angle=(wound.start%2==0?.67f:-.67f)+t*.7f;
                float size=wound.size*(1+.65f*(1-f));
                var core=wound.at+Vector3.up*.2f;
                Glint(core,Motif.Impact,1.65f*size,1.65f*size,angle,new Color(2.25f,1.67f,.51f,f));
                Glint(core,Motif.Silk,.17f*size,3.4f*size,angle,new Color(2.9f,2.6f,1.64f,f));
            }
            for(int i=0;i<(wound.cut?7:4);i++)Jet(wound,i,t,false);
            for(int i=0;i<(wound.cut?68:38);i++)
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
                    Drop(point,Vector3.down,width*1.7f,.025f,new Color(.09f,.47f,.012f,fade));
                }
                else if(i%5==0)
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
                    var color=new Color(.02f+.18f*k+.26f*hot,.48f+.84f*k+1.15f*hot,.026f+.042f*hot,fade);
                    Drop(point,(speed-Vector3.up*(32*u)).normalized,width,width*(1.7f+hot*5),color);
                }
            }
        }

        public void Tick(SharedBattle b,int residual)
        {
            ReadHits(b);
            v.Clear();uv.Clear();colors.Clear();indices.Clear();offsets.Clear();
            int now=b.HuntTick+residual;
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
                    pulse.at+=new Vector3(Sign(cut.at.x)*j*.83f,Sin(j*1.1f)*1.7f,j*.38f);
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

        public void Dispose(){Object.Destroy(mesh);Object.Destroy(ink);}
    }
}
