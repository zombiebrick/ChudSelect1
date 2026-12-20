using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static UnityEngine.Object;

namespace ChudSelect.Frontend
{
    // A match-local extension of the loaded Fallow Court. The original scene
    // remains the owner of the ground, collision, foliage and lantern rig.
    sealed class TitanCourt
    {
        readonly Camera lens;
        readonly SharedBattle b;
        readonly Transform root,shell,claw,relic,spray;
        readonly SkinnedMeshRenderer face,jaw,shards;
        readonly Skybox sky;
        readonly Material priorSky;
        readonly float far;
        Material carapace;
        readonly Light sun;
        readonly Quaternion sunrise;
        readonly float daylight;
        readonly HashSet<Material> grove=new HashSet<Material>();
        readonly List<Renderer> hidden=new List<Renderer>();
        readonly List<Ruin> ruins=new List<Ruin>();
        readonly Dictionary<string,Material> finishes=new Dictionary<string,Material>();
        readonly LineRenderer danger,goal,inner,outer,pulse;
        readonly TitanBrood brood;
        readonly TitanReach forearm;
        readonly Transform oculus,ground,fault;
        readonly SkinnedMeshRenderer iris,otherIris;
        readonly Vector3 groundScale;
        readonly TitanImpact impact;
        readonly TitanDeflect deflect;
        readonly Dictionary<string,string> colours=new Dictionary<string,string>{
            {"Ashlar","897365"},{"Limestone","C5AB8E"},{"Slate","463D48"},{"Bronze","BA703E"},
            {"Votive","FF9226"},{"Damask","9B1B22"},{"Jade","38695E"},{"Verdigris","49816A"},
            {"Kelp","1B3934"},{"Obsidian","161627"},{"Ivory","FBD796"},{"Honey","F4A83C"},
            {"Lantern","FFF129"},{"Brass","B48649"},{"Moss","819046"},{"FarCrag","84757A"},
            {"Maple","D33713"},{"Russet","8A180C"},{"Cider","FF731D"},{"Straw","C1933E"},{"Bark","462E29"},{"Wax","FFF0AA"},
            {"River","67839A"},{"Castle","685153"},{"Spire","453A49"},{"Pines","414248"}
        };
        public TitanCourt(Transform parent,Camera camera,SharedBattle battle)
        {
            lens=camera;b=battle;
            root=new GameObject("The Holy Crick").transform;
            root.SetParent(parent,true);
            far=lens.farClipPlane;lens.farClipPlane=850;
            sky=lens.GetComponent<Skybox>();
            if(sky)
            {
                priorSky=sky.material;
                sky.material=finishes["Sky"]=new Material(Resources.Load<Shader>("Titan/Evensong"));
            }
            sun=RenderSettings.sun;
            if(sun)
            {
                sunrise=sun.transform.rotation;daylight=sun.intensity;
                sun.transform.rotation=Quaternion.Euler(26,182,0);
            }
            var deck=GameObject.Find("Breakwater • practice deck");
            if(deck){
                var meadow=deck.GetComponentsInChildren<MeshRenderer>();
                foreach(var m in meadow)if(m.enabled && m.name=="Meadow"){
                    ground=m.transform.parent;groundScale=ground.localScale;
                    ground.localScale=Vector3.Scale(groundScale,new Vector3(3.25f,1,3.25f));break;
                }
            }
            if(deck)foreach(var r in deck.GetComponentsInChildren<MeshRenderer>())
            {
                if(r.enabled && r.sharedMaterial && r.sharedMaterial.HasProperty("_Hunt") && grove.Add(r.sharedMaterial))
                    {
                        r.sharedMaterial.SetFloat("_Hunt",1);
                        if(r.sharedMaterial.HasProperty("_Pavers"))r.sharedMaterial.SetTexture("_Pavers",Resources.Load<Texture2D>("Titan/Flagstones"));
                    }
                string id=r.name;
                if(!r.enabled || !(id.StartsWith("Abbey") || id.StartsWith("Ridge") ||
                    id=="Lagoon" || id=="Minster" || id=="Priory" || id.StartsWith("Fir0")))continue;
                hidden.Add(r);r.enabled=false;
            }
            Model("Autumn",Vector3.zero);
            Model("Basin",Vector3.zero);
            Model("Precinct",Vector3.zero).localScale=new Vector3(1.7f,1.12f,1.7f);
            Model("Ward",Vector3.zero,7);
            Model("Ward",Vector3.zero,11);
            Model("City",new Vector3(0,-10,115));
            Model("Abbey",new Vector3(0,0,27),3);
            Model("Bell",new Vector3(-23,0,13),1);
            Model("Bell",new Vector3(13,0,13),2);
            for(int i=0;i<3;i++)
            {
                var place=i==2?new Vector3(0,0,24):new Vector3(i==0?-18:18,0,-14);
                Model("Keep",place,4+i);
            }
            shell=Model("Shell",new Vector3(74,63,192));
            face=shell.GetComponentInChildren<SkinnedMeshRenderer>();
            claw=Model("Claw",Vector3.zero);
            jaw=claw.GetComponentInChildren<SkinnedMeshRenderer>();
            spray=Model("Splinters",new Vector3(-23,0,13));
            shards=spray.GetComponentInChildren<SkinnedMeshRenderer>();
            shards.localBounds=new Bounds(new Vector3(0,5,0),Vector3.one*60);
            relic=Model("Relic",new Vector3(0,2,17));
            danger=Ring("Impact",new Color(3,.12f,.015f),.17f);
            goal=Ring("Sanctuary",new Color(3,1.65f,.18f),.12f);
            fault=Model("Fault",Vector3.zero);
            forearm=new TitanReach(root);
            for(int i=0;i<4;i++){
                talons[i]=Model("Talon",Vector3.zero);
                legs[i]=new TitanReach(root);
                stepZone[i]=Ring("Footstep "+i,Color.white,.12f);
            }
            hook=Model("Claw",Vector3.zero);
            hook.localScale=Vector3.one*.76f;
            secondJaw=hook.GetComponentInChildren<SkinnedMeshRenderer>();
            secondArm=new TitanReach(root);
            hookWarning=Ring("Pursuit",new Color(3,.24f,.025f),.19f);
            oculus=Model("Oculus",Vector3.zero);
            iris=oculus.GetComponentInChildren<SkinnedMeshRenderer>();
            var other=Model("Oculus",Vector3.zero);
            otherIris=other.GetComponentInChildren<SkinnedMeshRenderer>();
            for(int side=-1;side<=1;side+=2)
            {
                var socket=side<0?oculus:other;
                socket.SetParent(shell,false);
                socket.localPosition=new Vector3(side*11.75f,-1.18f,-3.6f);
                socket.localRotation=Quaternion.Euler(0,-side*6,0);
                socket.localScale=new Vector3(-side*.469f,.454f,.41f);
            }
            brood=new TitanBrood(root);
            inner=Ring("Shock • inner",new Color(3,.13f,.02f),.11f);
            outer=Ring("Shock • outer",new Color(3,.13f,.02f),.11f);
            pulse=Ring("Shock • crest",new Color(3,1.16f,.04f),.21f);
            impact=new TitanImpact(root);
            deflect=new TitanDeflect(root);
        }
        Transform Model(string name,Vector3 pos,int stage=0)
        {
            var asset=Resources.Load<GameObject>("Titan/"+name);
            if(!asset){Debug.LogWarning("Hunt asset missing "+name);return null;}
            var t=new GameObject(name).transform;
            t.SetParent(root,false);
            Instantiate(asset,t,false);
            t.position=pos;
            if(stage==7)t.localScale=new Vector3(-1,1,1);
            if(stage==4 || stage==5)t.rotation=Quaternion.Euler(0,180,0);
            if(stage==2)t.localScale=new Vector3(.88f,.61f,.88f);
            foreach(var r in t.GetComponentsInChildren<Renderer>())
            {
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    string id=mats[i]?mats[i].name:"Ashlar";
                    string key=name+id;
                    if(!finishes.TryGetValue(key,out var m))
                    {
                        finishes[key]=m=new Material(Resources.Load<Shader>("Titan/Vespers"));
                        m.SetTexture("_Patina",Resources.Load<Texture2D>("DanielHarbour/Patina"));
                        if(name=="Claw")
                        {
                            m.SetTexture("_Paint",Resources.Load<Texture2D>("Titan/ClawPaint"));
                            m.SetFloat("_Kind",1);
                        }
                        else
                        {
                            if(name=="Autumn")m.SetFloat("_Kind",9);
                            if(name=="Talon")m.SetFloat("_Kind",8);
                            if(name=="Basin")m.SetFloat("_Kind",7);
                            if(name=="Oculus")m.SetFloat("_Kind",6);
                            if((stage>0 || name=="Precinct") && (id=="Ashlar" || id=="Limestone" || id=="Slate")) m.SetFloat("_Kind",3);
                            if(name=="Shell")
                            {
                                carapace=m;
                                m.SetFloat("_Kind",2);
                                m.SetTexture("_Paint",Resources.Load<Texture2D>("Titan/ChuddlePortrait"));
                            }
                            ColorUtility.TryParseHtmlString("#"+(colours.TryGetValue(id,out var hex)?hex:"BD9455"),out var c);
                            if(name=="Relic" && id=="Jade")c=new Color(.15f,.91f,.70f);
                            m.SetColor("_Tint",name=="Shell"?Color.white:c);
                            m.SetFloat("_Glow",id=="Wax"?4f:(id=="Maple" || id=="Cider")?.12f:id=="Lantern"?2.8f:id=="Votive"?3.4f:name=="Relic"?.85f:0);
                        }
                    }
                    mats[i]=m;
                }
                r.sharedMaterials=mats;
                if(name=="Shell" || name=="City" || name=="Basin" || r.name.StartsWith("Panorama"))r.shadowCastingMode=ShadowCastingMode.Off;
                if(stage>0 && r.name.StartsWith("Fracture")){
                    int group=stage;
                    if(name=="Ward" && r.name.Length>9)group+=Clamp(r.name[9]-'0',0,3);
                    ruins.Add(new Ruin(r.transform,group,ruins.Count));
                }
            }
            return t;
        }
        readonly Transform[] stones=new Transform[39];
        readonly LineRenderer[] landing=new LineRenderer[39];
        void DropStones()
        {
            for(int i=0;i<b.RuinTick.Length;i++)
            {
                if(b.RuinTick[i]==0)continue;
                int age=b.HuntTick-b.RuinTick[i];
                for(int j=0;j<3;j++)
                {
                    int k=i*3+j;
                    var end=new Vector3(SharedBattle.StoneX(i,j),0,SharedBattle.StoneZ(i,j));
                    if(!stones[k])
                    {
                        stones[k]=Model("Keystone",end);
                        landing[k]=Ring("Stone "+k,new Color(2.6f,.33f,.04f),.08f);
                        Circle(landing[k],end,1.6f);
                    }
                    float t=Clamp01(age/(float)SharedBattle.StoneTime(j));
                    landing[k].enabled=t<1;
                    if(t>=1 && stones[k].position==end)continue;
                    var start=new Vector3(SharedBattle.SiteX(i),i>=11?13:7,SharedBattle.SiteZ(i));
                    var pos=Vector3.Lerp(start,end,t);
                    pos.y+=17*t*(1-t);
                    stones[k].SetPositionAndRotation(pos,Quaternion.Euler((1-t)*203,k*37+110*t,(1-t)*88));
                }
            }
        }
        sealed class Ruin
        {
            readonly Transform piece;
            readonly Vector3 start,flight,originalScale;
            readonly Quaternion rotation;
            readonly int stage,index;
            public Ruin(Transform t,int s,int i)
            {
                piece=t;stage=s;index=i;
                start=t.position;rotation=t.rotation;originalScale=t.localScale;
                flight=new Vector3((s==1?1:s==2?-1:0)*3+Sin(i*7)*4,0,Cos(i*5)*3.6f);
            }
            public void Fall(SharedBattle battle,int residualTicks)
            {
                int hit=stage>=4?battle.RuinTick[stage-4]:stage==1?360:stage==2?battle.RuinTick[11]:battle.RuinTick[12];
                if(hit==0 || battle.HuntTick<hit)return;
                // High fragments fall longer. Stagger across the arch away from the keystone.
                int delay=stage==3?(int)(Abs(start.x)*1.4f):index%8;
                float u=Clamp01((battle.HuntTick+residualTicks-hit-delay)/(38+Sqrt(Max(0,start.y))*10+index%11));
                float y=Lerp(start.y,.12f+index%4*.14f,u*u)+(3+index%7)*u*(1-u);
                var p=start+flight*(1-Pow(1-u,2));p.y=y;
                if(stage>=4)
                {
                    // Blow the deck outwards. Bury the long columns as the
                    // player drops through, leaving a low, legible rubble field.
                    var delta=start-new Vector3(SharedBattle.SiteX(stage-4),0,SharedBattle.SiteZ(stage-4));
                    delta.y=0;
                    float scatter=SmoothStep(0,1,InverseLerp(0,26,battle.HuntTick-hit-delay));
                    p+=(delta.normalized*5.4f-flight*.72f)*scatter;
                    float sink=SmoothStep(0,1,InverseLerp(.23f,.85f,u));
                    piece.localScale=originalScale*Lerp(1,.32f,sink);
                    p.y-=sink*(.49f+index%4*.14f);
                }
                piece.SetPositionAndRotation(p,Quaternion.Euler((78+index%5*7)*u*Sign(Cos(index)),77*u*Sin(index),u*flight.x*23)*rotation);
            }
        }
        LineRenderer Ring(string id,Color colour,float width)
        {
            var line=new GameObject(id).AddComponent<LineRenderer>();
            line.transform.SetParent(root,false);
            var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            finishes[id]=m;
            m.SetColor("_BaseColor",colour);
            line.sharedMaterial=m;line.loop=true;line.widthMultiplier=width;
            line.shadowCastingMode=ShadowCastingMode.Off;
            return line;
        }
        static void Circle(LineRenderer line,Vector3 centre,float radius)
        {
            line.positionCount=80;
            for(int i=0;i<80;i++)
            {
                float a=i*PI/40;
                line.SetPosition(i,centre+new Vector3(Cos(a)*radius,.095f,Sin(a)*radius));
            }
        }
        static void Morph(SkinnedMeshRenderer r,string id,float weight)
        {
            if(!r)return;
            int i=r.sharedMesh.GetBlendShapeIndex(id);
            if(i>=0)r.SetBlendShapeWeight(i,weight);
        }


        readonly Transform[] talons=new Transform[4];
        readonly LineRenderer[] stepZone=new LineRenderer[4];
        readonly TitanReach[] legs=new TitanReach[4];
        readonly Transform hook;
        readonly SkinnedMeshRenderer secondJaw;
        readonly TitanReach secondArm;
        readonly LineRenderer hookWarning;
        void Limbs()
        {
            for(int i=0;i<4;i++)
            {
                var q=b.Limbs[i];
                var foot=talons[i];
                bool visible=q!=null && b.HuntTick>83;
                foot.gameObject.SetActive(visible);
                bool stomp=b.StompIn(i)>0 && b.StompIn(i)<=40;
                stepZone[i].enabled=visible && (stomp || b.LoadedLeg(i));
                if(stepZone[i].enabled)
                {
                    stepZone[i].sharedMaterial.SetColor("_BaseColor",stomp?new Color(3,.18f,.04f):new Color(2,1.28f,.24f));
                    Circle(stepZone[i],new Vector3(q.X,q.Deck,q.Z),stomp?3.9f:1.45f);
                }
                int side=i%2==0?-1:1;
                if(visible)
                {
                    float rise=1-SmoothStep(0,1,InverseLerp(83,132,b.HuntTick));
                    float y=q.Deck+q.Y+rise*rise*48-14*death;
                    float lean=side*(17+4*Sin(.039f*b.HuntTick+i)+q.Y);
                    var rotation=Quaternion.Euler(3,180+side*17,-lean);
                    foot.SetPositionAndRotation(new Vector3(q.X,y,q.Z),rotation);
                }
                legs[i].Pose(foot,shell,side,true);
            }
            if(finishes.TryGetValue("TalonVotive",out var fire))fire.SetFloat("_Glow",1.3f+.52f*Sin(b.HuntTick*.11f)+b.Claw.Flash*7);
            int a=b.HookAge;
            bool active=b.HookAt>0 && a<=76 && b.Winner<0;
            hook.gameObject.SetActive(active);
            hookWarning.enabled=active && a>=-28 && a<0;
            if(active)
            {
                var q=new Vector3(b.HookX,b.HookY,b.HookZ);
                var delta=new Vector3(b.HookDX,0,b.HookDZ);
                if(hookWarning.enabled)
                {
                    if(b.HookMode==1)
                    {
                        hookWarning.positionCount=4;
                        var w=Vector3.Cross(delta.normalized,Vector3.up)*2.65f;
                        var v=q+Vector3.up*.15f;
                        hookWarning.SetPosition(0,v-w);hookWarning.SetPosition(1,v+w);
                        hookWarning.SetPosition(2,v+w+delta);hookWarning.SetPosition(3,v-w+delta);
                    }
                    else Circle(hookWarning,q,b.HookMode==3?5.25f:2.65f);
                }
                float withdraw=SmoothStep(0,1,InverseLerp(42,76,a));
                float fly=1-SmoothStep(0,1,InverseLerp(-70,-14,a))+withdraw;
                float strike=1-Pow(InverseLerp(-18,0,a),2.6f);
                float slide=b.HookPath;
                var point=q+delta*slide+new Vector3(b.HookSide*(fly*35+strike*3),.88f+fly*24+strike*(b.HookMode==3?11:4),fly*12);
                var turn=Quaternion.Euler(0,(b.HookSide>0?180:0)-12*b.HookSide,b.HookMode==3?-51:-15);
                hook.SetPositionAndRotation(point-turn*new Vector3(29.98f,.14f,0)*.76f,turn);
                secondJaw.SetBlendShapeWeight(0,96-58*strike-54*withdraw);
            }
            secondArm.Pose(hook,shell,b.HookSide);
        }
        float death;
        public void Present(float pitch)
        {
            float time=b.HuntTick/60f;
            float rise=SmoothStep(0,1,InverseLerp(80,265,b.HuntTick));
            if(sun)sun.intensity=daylight*(1.35f-.41f*rise+.35f*death);
            shell.localScale=Vector3.one*1.56f;
            shell.position=new Vector3(147+2*Sin(time*.32f),-73+228*rise+1.1f*Sin(time),339);
            shell.rotation=Quaternion.Euler(-24+1.2f*Sin(time*.55f),22+1.8f*Sin(time*.45f),-9);
            // A parry pulls the head back before the shell settles into the mist.
            float flinch=b.Catcher==0?0:Sin(PI*InverseLerp(49,115,b.Age));
            float recoil=Clamp01(b.Claw.Flash*5);
            shell.Rotate(-6*flinch-2*recoil,3*b.Side*flinch,1.5f*b.Side*recoil);
            Morph(face,"Blink",100*Max(Pow(Max(0,Cos(time*1.51f)),180),Pow(flinch,4)));
            float follow=SmoothStep(0,1,InverseLerp(-85,-22,b.Age))*(1-SmoothStep(0,1,InverseLerp(25,90,b.Age)));
            shell.Rotate(follow*(b.AimZ*.19f-2),follow*b.AimX*.33f,follow*b.Side*3);
            Morph(face,"Watch",Lerp(Sin(time*.64f)*90,Clamp(b.AimX*4,-100,100),follow));
            Morph(face,"Feelers",50+45*Sin(time*2));
            if(b.Winner==0)
            {
                death=Clamp01(death+Time.unscaledDeltaTime*.34f);
                shell.position-=Vector3.up*(death*death*140);
                shell.Rotate(0,0,death*31);
                Morph(face,"Blink",100);
            }
            carapace.SetFloat("_Altitude",shell.position.y);
            float lids=b.Winner==0?100:100*Max(Pow(Max(0,Cos(time*1.51f)),180),Pow(flinch,4));
            Morph(iris,"Flinch",lids);
            Morph(otherIris,"Flinch",lids);
            Morph(iris,"Focus",48+42*Sin(time*.64f));
            Morph(otherIris,"Focus",48-42*Sin(time*.64f));
            iris.sharedMaterial.SetFloat("_Glow",0);
            iris.sharedMaterial.SetFloat("_Altitude",shell.position.y);
            int residualTicks=RoundToInt(death*176);
            foreach(var ruin in ruins)ruin.Fall(b,residualTicks);
            impact.Tick(b);brood.Tick(b);
            var p=new Vector3(b.AimX,b.AimY,b.AimZ);
            DropStones();Limbs();
            int collapse=Max(360,Max(b.RuinTick[11],b.RuinTick[12]));
            bool west=collapse==360,abbey=collapse==b.RuinTick[12];
            float flight=(b.HuntTick+residualTicks-collapse)/8f;
            spray.position=abbey?new Vector3(0,0,24):!west?new Vector3(13,-3,13):new Vector3(-23,0,13);
            spray.localScale=abbey?new Vector3(2,1.18f,1):new Vector3(1.31f,1.08f,1.2f);
            spray.rotation=Quaternion.Euler(0,0,abbey?0:!west?11:-12);
            shards.gameObject.SetActive(flight>=0 && flight<10);
            if(shards.gameObject.activeSelf)
                for(int i=0;i<shards.sharedMesh.blendShapeCount;i++)
                    shards.SetBlendShapeWeight(i,100*Clamp01(1-Abs(flight-i-1)));
            float age=b.Age;
            bool first=b.Strike==0;
            float damageAge=age-(b.Catcher!=0?SharedBattle.ClashDuration:0);
            fault.gameObject.SetActive(b.Riding || (!first && damageAge>=0 && damageAge<100 && b.Winner<0));
            if(fault.gameObject.activeSelf && !b.Riding){
                float burst=SmoothStep(0,1,damageAge/8);
                float decay=SmoothStep(0,1,InverseLerp(43,100,damageAge));
                fault.position=p-Vector3.up*(decay*1.25f);
                float size=(b.SweepAttack?.76f:1.19f)*(.29f+.71f*burst);
                fault.localScale=new Vector3(size,burst*(1.2f-.45f*decay),size);
                if(finishes.TryGetValue("FaultVotive",out var cracks))cracks.SetFloat("_Glow",.2f+4*Exp(-damageAge*.07f));
            }
            float retreat=SmoothStep(0,1,InverseLerp(first?15:b.ExposureTicks,first?65:b.ExposureTicks+27,age));
            float reach=(1-retreat)*(1-death);
            float side=b.Side;
            float close;
            float draw=SmoothStep(0,1,InverseLerp(-59,-21,age));
            float fall=Pow(InverseLerp(-22,0,age),2.85f);
            float settle=age>0?Sin(age*.48f)*Exp(-age*.14f):0;
            claw.gameObject.SetActive(b.Riding || (reach>.001f && age>(first?-125:-60)));
            claw.localScale=first?new Vector3(1.94f,1.26f,1.59f):Vector3.one;
            if(first)
            {
                // Let the audience see daylight between the jaws before the bell is crushed.
                float enter=SmoothStep(0,1,InverseLerp(-125,-28,age))*reach;
                float bite=Pow(InverseLerp(-21,0,age),2.4f);
                claw.position=p+new Vector3(side*(43+37*(1-enter)+2*(1-bite)),
                    12.65f+13*(1-enter)+2.1f*(1-bite)-settle*.44f,1+12*(1-enter));
                claw.rotation=Quaternion.Euler(0,180*Max(0,side),1+8*(1-enter)-settle);
                close=63+33*bite;
            }
            else
            {
                // Animate around the distal cap, so the buried weak point holds still.
                float sky=1-draw*reach;
                float lift=(1-fall)*reach;
                float wind=Sin(PI*draw)*lift;
                float above=b.SweepAttack?1.12f:.4f;
                float height=above+(b.SweepAttack?1.5f:7.5f)*lift+sky*13-.48f*settle;
                float distance=(b.SweepAttack?10:1.75f)*lift+34*sky;
                float angle=b.SweepAttack?4+14*lift:43+20*lift;
                angle+=4*settle+6*wind;
                float rake=b.Pattern==3?28:b.Pattern==2?-21:0;
                var turn=Quaternion.Euler(0,(side>0?180:0)-b.Heading+rake*wind,-angle-rake*.55f*wind);
                var tip=p+Quaternion.Euler(0,-b.Heading,0)*new Vector3(side*distance,height,.55f+sky*12+lift*(b.SweepAttack?2:7));
                claw.SetPositionAndRotation(tip-turn*new Vector3(29.98f,.14f,0),turn);
                close=b.SweepAttack?30+69*fall:85+15*fall;
                // The shell flexes against the ground, then opens around the attack point.
                close-=15*SmoothStep(0,1,InverseLerp(8,42,age));
                if(b.Claw.Flash>0)close+=Min(10,b.Claw.Flash*60);
            }
            if(jaw && jaw.sharedMesh.blendShapeCount>0)
                jaw.SetBlendShapeWeight(0,close*reach);
            if(jaw && jaw.sharedMesh.blendShapeCount>1)jaw.SetBlendShapeWeight(1,first?100:0);
            if(jaw)jaw.sharedMaterial.SetFloat("_Glow",b.Claw.Flash*3+(!first && !b.Riding ? 2.4f*(1-SmoothStep(0,1,InverseLerp(0,24,Abs(age)))):0));
            danger.enabled=b.Winner<0 && (age<0 && age>=-32 || b.Exposed);
            danger.sharedMaterial.SetColor("_BaseColor",b.Exposed?new Color(3,1.65f,.18f):b.CatchCue(b.Me)?new Color(4,2,.8f):new Color(3,.12f,.015f));
            inner.enabled=outer.enabled=false;
            pulse.enabled=b.Backlash && b.Winner<0;
            if(b.Backlash){
                float advance=InverseLerp(9,SharedBattle.BacklashAt,age);
                Circle(pulse,new Vector3(p.x,0,p.z),b.WaveRadius);
                pulse.widthMultiplier=.32f+.12f*advance;
            }
            if(b.CatchCue(b.Me) && jaw)
                jaw.sharedMaterial.SetFloat("_Glow",2.6f+2*Exp(-(age+SharedBattle.GuardWindow)*.32f));
            if(b.Exposed)Circle(danger,p,1.85f);
            else if(danger.enabled && b.SweepAttack)
            {
                danger.positionCount=4;
                var axis=Quaternion.Euler(0,-b.Heading,0);
                var along=axis*Vector3.right*side;
                var across=axis*Vector3.forward*b.SweepWidth;
                Vector3 origin=p+Vector3.up*.1f;
                float projection=Vector3.Dot(p,along);
                float length=Sqrt(Max(0,SharedBattle.CourtRadius*SharedBattle.CourtRadius-p.x*p.x-p.z*p.z+projection*projection))-projection;
                danger.SetPosition(0,origin-along*2-across);
                danger.SetPosition(1,origin+along*length-across);
                danger.SetPosition(2,origin+along*length+across);
                danger.SetPosition(3,origin-along*2+across);
            }
            else if(danger.enabled)Circle(danger,p,b.SlamRadius);
            goal.enabled=b.RelicTick>0 && b.BlessingTick==0 && b.Winner<0;
            float shrine=SharedBattle.Floor(0,17,b.RuinTick);
            if(goal.enabled)Circle(goal,new Vector3(0,shrine,17),3);
            if(relic)
            {
                relic.gameObject.SetActive(goal.enabled);
                relic.position=new Vector3(0,shrine+2+.25f*Sin(3*time),17);
                relic.rotation=Quaternion.Euler(0,70*time,0);
            }
            // Let the sky fill the upper third at the low end of the normal orbit.
            float establish=1-SmoothStep(0,1,InverseLerp(376,475,b.HuntTick));
            float level=1-InverseLerp(3,23,pitch);
            float trim=b.Me.Champion=="pickle"?3.4f:1.3f;
            lens.transform.Rotate(-(10+3*establish-trim)*level,-6.5f*establish*level,0);
            if(!first && !b.SweepAttack && b.Winner<0 && !b.Catching)
            {
                float look=draw*(1-SmoothStep(0,1,InverseLerp(-8,5,age)));
                lens.transform.Rotate(-look*level*7,0,0);
                // Offset the silhouette while the point lands. Keep the aim axis
                // unchanged so mouse targeting still follows the ordinary orbit.
                float boom=draw*(1-SmoothStep(0,1,InverseLerp(14,49,age)));
                if(!b.Riding)lens.transform.position+=lens.transform.right*(side*1.27f*boom)+Vector3.up*(.51f*boom);
            }
            if(b.Winner<0 && FrontPrefs.Shake && age>=0 && age<28)
                lens.transform.position+=lens.transform.up*((b.SweepAttack?.28f:.53f)*Sin(age*1.14f)*Exp(-age*.128f)*(1-age/28));
        }
        // The Blender distal cap is 29.98 m along +X, just above the
        // hinge axis at full closure. Transform its tip onto the animated edge.
        public void Catch(List<BattleActor> actors)
        {
            BattleActor hero=null;
            if(b.Catching && b.Winner<0)
                foreach(var actor in actors)if(actor.Id==b.Catcher){hero=actor;break;}
            if(hero==null){deflect.Clear();return;}
            float u=b.Age/(float)SharedBattle.ClashDuration;
            float strain=Sin(u*PI*9)*Sin(u*PI);
            float repel=SmoothStep(0,1,InverseLerp(.74f,.94f,u));
            float release=SmoothStep(0,1,InverseLerp(.82f,1,u));
            // Resist the initial compression, then drive up through the tip.
            // The regular actor pass restores the root pose every frame.
            float load=SmoothStep(0,1,InverseLerp(.125f,.24f,u))*(1-repel);
            float dip=load*(.68f+.15f*strain+.32f*Sin(PI*InverseLerp(.46f,.78f,u)));
            float lift=Sin(PI*InverseLerp(.74f,1,u));
            hero.Body.position=hero.Position+Vector3.up*(.15f*lift-.105f*dip);
            hero.Body.rotation=Quaternion.AngleAxis(11*dip-13*lift,hero.Body.right)*hero.Body.rotation;
            var point=TitanGrip.Point(hero,strain);
            var hand=hero.Body.forward;
            var wrist=new Vector3(b.Side*.78f,b.SweepAttack?.82f:1.46f,.18f)+hand*.52f;
            wrist.y+=.052f*strain+.32f*repel-.16f*dip;
            wrist.Normalize();
            var rot=Quaternion.LookRotation(Vector3.Cross(-wrist,Vector3.up),Vector3.ProjectOnPlane(Vector3.up,wrist));
            float approach=1-SmoothStep(0,1,InverseLerp(0,.14f,u));
            var tip=point+wrist*(5.6f*repel+approach*approach*4.7f);
            // Interpolate the point of contact, never the far end of a 30 m lever.
            var cap=new Vector3(29.98f,.14f,0);
            var freeTip=claw.TransformPoint(cap);
            float free=Max(release,1-SmoothStep(0,1,InverseLerp(0,.09f,u)));
            var pose=Quaternion.Slerp(rot,claw.rotation,free);
            claw.SetPositionAndRotation(Vector3.Lerp(tip,freeTip,free)-pose*cap,pose);
            if(jaw && jaw.sharedMesh.blendShapeCount>0)jaw.SetBlendShapeWeight(0,100-16*release);
            float fracture=SmoothStep(0,1,InverseLerp(.13f,.34f,u))*(1-release);
            if(fracture>0){
                fault.gameObject.SetActive(true);
                fault.position=hero.Position-Vector3.up*(.29f-.18f*fracture);
                float extent=.22f+.29f*fracture+.16f*lift;
                fault.localScale=new Vector3(extent,.41f*fracture,extent);
                if(finishes.TryGetValue("FaultVotive",out var cracks))cracks.SetFloat("_Glow",.36f+.8f*load+1.3f*lift);
            }
            if(hero.Id==b.Me.Id)
                TitanCamera.Frame(lens,hero,point,claw.position,u,FrontPrefs.Shake);
            deflect.Sample(u,point,wrist,TitanGrip.Ward(hero),lens,hero.Position);
        }
        int hitAt=-1;
        // Contact space is derived from the same host tick on every client.
        // Only the rider gets the travelling shot. Everyone sees the moving claw.
        public void Transport(List<BattleActor> actors)
        {
            if(!b.Riding){hitAt=-1;forearm.Pose(claw,shell,b.Side);return;}
            BattleActor rider=null;
            foreach(var a in actors)if(a.Id==b.Rider){rider=a;break;}
            if(rider==null){forearm.Pose(claw,shell,b.Side);return;}
            float t=b.RideAge;
            float board=SmoothStep(0,1,InverseLerp(0,18,t));
            float lift=SmoothStep(0,1,InverseLerp(14,99,Min(t,b.DropAt)));
            // Leave a breakable fragment on the ground while the party's
            // rider ascends, so allies retain a visible melee target.
            
            fault.position=new Vector3(b.AimX,b.AimY,b.AimZ);
            fault.localScale=new Vector3(.51f,1.3f+b.Claw.Flash*3,.51f);
            if(finishes.TryGetValue("FaultVotive",out var vein))vein.SetFloat("_Glow",2+Sin(t*.12f)+b.Claw.Flash*6);
            float drop=InverseLerp(b.DropAt,b.DropAt+71,t);
            float tip=SmoothStep(0,1,InverseLerp(b.DropAt,b.DropAt+13,t));
            
            float kick=b.EyeHit?1:0;
            if(b.EyeHit && hitAt<0)hitAt=b.RideAge;
            float blink=kick*Sin(PI*InverseLerp(0,30,t-hitAt));
            var gaze=shell.position+new Vector3(-17,1,-39);
            if(rider.Id==b.Me.Id)
            {
                // Chuddle leans in. Register the forged near spectacle against
                // the existing left socket, keeping cheek, brows and nose in
                // frame across the transition. The party retains the far rig.
                float lean=SmoothStep(0,1,InverseLerp(49,87,Min(t,b.DropAt)))*
                    (1-SmoothStep(0,1,InverseLerp(b.DropAt+7,b.DropAt+49,t)));
                var examine=Quaternion.Euler(-5-6*blink,4,4);
                var centre=gaze-examine*(oculus.localPosition*2.09f)+Vector3.forward*blink*3;
                shell.rotation=Quaternion.Slerp(shell.rotation,examine,lean);
                shell.position=Vector3.Lerp(shell.position,centre,lean);
                shell.localScale=Vector3.one*Lerp(1.56f,2.09f,lean);
                carapace.SetFloat("_Altitude",shell.position.y);
            }
            Morph(iris,"Focus",100*Sin(PI*InverseLerp(70,147,t)));
            Morph(iris,"Flinch",93*blink);
            iris.sharedMaterial.SetFloat("_Glow",blink);
            var start=new Vector3(b.AimX,b.AimY,b.AimZ);
            var summit=gaze+new Vector3(0,-5,-11);
            var track=Vector3.Lerp(start,summit,lift);
            track.y+=lift*Sin(t*.13f)*.27f;
            float side=b.Side;
            var turn=Quaternion.Euler(0,side>0?180:0,Lerp(b.SweepAttack?-4:-24,13,board)-61*tip);
            var cap=new Vector3(26.8f,4.86f,0);
            var rest=track+new Vector3(2.5f*side*(1-lift),3.1f*(1-lift),.5f);
            var socket=rest-turn*cap;
            claw.gameObject.SetActive(true);
            claw.SetPositionAndRotation(Vector3.Lerp(claw.position,socket,board),Quaternion.Slerp(claw.rotation,turn,board));
            if(jaw)jaw.SetBlendShapeWeight(0,92-12*tip);
            forearm.Pose(claw,shell,b.Side);
            float traverse=(1-b.Climb)*board;
            var saddle=rest+turn*new Vector3(-3.7f*traverse,-.55f*traverse,0);
            saddle.x+=1.35f*b.Balance;
            saddle.y-=.3f*Abs(b.Balance)+(b.Gripping?.36f:0);
            var feet=Vector3.Lerp(rider.Position,saddle,board);
            feet.y+=1.9f*Sin(PI*board);
            feet=Vector3.Lerp(feet,rider.Position,drop*drop);
            feet.y+=Lerp(2,12,lift)*Sin(drop*PI);
            feet.x-=side*4*lift*Sin(drop*PI);
            float lunge=kick*Sin(PI*InverseLerp(0,32,t-hitAt));
            // Follow the weapon's striking side through the vault. Heavy
            // weapons lead overhead, Daniel springs from below the frame.
            var kit=rider.State.Champion;
            bool heavy=kit=="kaiser" || kit=="pickle";
            float thrust=heavy?7.4f:kit=="rat"?9.2f:8.45f;
            float swing=kit=="crab"?-46:kit=="burger"?22:heavy?60:31;
            float vault=kit=="rat"?4.7f:heavy?3.4f:4;
            feet+=Vector3.forward*(lunge*thrust)+Vector3.up*(lunge*vault);
            feet+=Vector3.right*(side*lunge*(1-lunge)*(heavy?3:-2));
            var pose=Quaternion.Euler(-9*Sin(t*.2f)*board+(heavy?45:24)*lunge+(b.Gripping?35:0),side*swing*lunge,side*10*Sin(t*.15f)-b.Balance*23+45*Sin(drop*PI));
            rider.Body.SetPositionAndRotation(feet,Quaternion.Slerp(rider.Body.rotation,pose,Min(board,1-InverseLerp(.86f,1,drop))));
            if(rider.Id!=b.Me.Id)return;
            var cam=lens.transform;
            float inspect=SmoothStep(0,1,InverseLerp(58,100,t));
            float blend=SmoothStep(0,1,InverseLerp(0,21,t))*(1-SmoothStep(0,1,InverseLerp(.77f,1,drop)));
            var back=Vector3.Lerp(new Vector3(-side*7,4,-13),new Vector3(side*2.5f,3,-14),inspect);
            var target=feet+Vector3.up*(1.85f+inspect*1.3f);
            target=Vector3.Lerp(target,gaze,.34f*inspect*(1-SmoothStep(0,1,drop*4)));
            var view=feet+back+new Vector3(0,10,-10)*Sin(PI*drop);
            float tumble=Sin(drop*PI);
            view=Vector3.Lerp(view,feet+new Vector3(6,10,14),tumble);
            target=Vector3.Lerp(target,feet+new Vector3(-3,-7,-7),tumble);
            cam.position=Vector3.Lerp(cam.position+feet-rider.Position,view,blend);
            cam.rotation=Quaternion.Slerp(cam.rotation,Quaternion.LookRotation(target-view),blend);
        }
        public void Dispose()
        {
            if(ground)ground.localScale=groundScale;
            foreach(var leg in legs)leg.Dispose();secondArm.Dispose();
            forearm.Dispose();brood.Dispose();deflect.Dispose();impact.Dispose();
            if(sky)sky.material=priorSky;
            if(lens)lens.farClipPlane=far;
            if(sun){sun.transform.rotation=sunrise;sun.intensity=daylight;}
            foreach(var material in grove)if(material){material.SetFloat("_Hunt",0);if(material.HasProperty("_Pavers"))material.SetTexture("_Pavers",null);}
            foreach(var r in hidden)if(r)r.enabled=true;
            foreach(var m in finishes.Values)Destroy(m);
            Destroy(root.gameObject);
        }
    }
    public sealed partial class OnlineArena
    {
        void HuntHud(float w)
        {
            var b=battle;
            float x=w/2;
            if(b.HuntTick<205)
            {
                if(b.HuntTick>0)Caption(x,45,570,"Strike the glowing joints   •   Climb to the upper legs",Parchment,16);
                return;
            }
            bool threatened=b.Strike>0 && b.Age<0 && b.Age>=-32 && b.Danger(b.Me.X,b.Me.Z) && (!b.SweepAttack || Abs(b.Me.Deck+b.Me.Y-b.AimY)<=1.1f);
            bool reach=Vector2.Distance(new Vector2(b.Me.X,b.Me.Z),new Vector2(b.AimX,b.AimZ))<=6 && Abs(b.Me.Deck-b.AimY)<=2;
            bool rider=b.Riding && b.Rider==b.Me.Id;
            bool combat=threatened || b.Catching || rider || b.Backlash || b.CanBoard(b.Me);
            Strip(x,8,448,62);
            bool frenzy=b.FrenzyTick>0;
            string goal=b.Winner==0?"Chuddle has fallen":b.Winner==1?"The party fell":
                rider?b.RideHint:
                b.HookVictim==b.Me.Id?"Space   Break free":
                b.HookAt>0 && b.HookAge>=-28 && b.HookAge<0?(b.HookMode==1?"Jump the rake":b.HookMode==2?"Evade the grab":"Clear the crushing claw"):
                threatened?(!reach?"Move clear":b.Me.GuardCooldown>0?"Guard recovering   •   Dodge":b.Me.GuardTicks>0?"Guard raised":b.CatchCue(b.Me)?"F   Catch now":b.Age< -SharedBattle.GuardWindow?"Wait for the flash":"Dodge"):
                b.Catching?"Claw caught!":b.CanBoard(b.Me)?"Space   Ride    •    LMB   Cut":
                b.Riding?"Hit the broken shell":
                b.Backlash?"Jump or guard the moving crest":b.Exposed?"Cut or ride the claw":b.Strike==0?"Attack the legs   •   Avoid the tower":
                b.Age< -44?(b.TargetId==b.Me.Id?"Chuddle is tracking you":"Chuddle is tracking an ally"):b.Age<0?(b.SweepAttack?"Low sweep":b.Pattern==3?"Diving strike":"Overhead strike"):"Watch the clouds";
            Caption(x,10,420,frenzy?"IV    •    CHUDDLE   /   FRENZY":b.RelicTick>0?"III    •    CHUDDLE   /   BROKEN SHELL":
                b.Strike==0?"I    •    CHUDDLE   /   THE WATCHER":"II    •    CHUDDLE",Gold,18);
            float fill=426*Clamp01(b.Claw.Hp/b.Claw.MaxHp);
            Box(x,36,430,8,Ink);
            Box(x-213+fill/2,37,fill,6,frenzy?Gold:Enemy);
            Caption(x,45,430,goal+"    •    "+CeilToInt(b.Claw.Hp)+" HP",Parchment,15);
            if(b.RelicTick>0 && b.Winner<0 && !b.Riding && !combat)
                Caption(x,75,500,b.BlessingTick>0?"Holy Crick    •    +35% party damage":"Optional    •    Touch the amulet at the rose window to heal and empower your party",Gold,13);
        }
    }
}
