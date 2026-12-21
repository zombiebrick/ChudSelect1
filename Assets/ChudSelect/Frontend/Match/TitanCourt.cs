using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static UnityEngine.Object;

namespace ChudSelect.Frontend
{
    // A match-local extension of the loaded Fallow Court. The original scene
    // remains the owner of the ground, collision, foliage and lantern rig.
    sealed partial class TitanCourt
    {
        readonly Camera lens;
        readonly SharedBattle b;
        readonly Transform root,shell,claw,relic,spray;
        readonly SkinnedMeshRenderer face,jaw,shards;
        readonly Skybox sky;
        readonly Material priorSky;
        readonly float far;
        Material carapace;
        readonly Transform mantle;
        readonly Light sun;
        readonly Quaternion sunrise;
        readonly float daylight;
        readonly HashSet<Material> grove=new HashSet<Material>();
        readonly List<Renderer> hidden=new List<Renderer>();
        readonly List<Breakable> props=new List<Breakable>();
        readonly List<Ruin> ruins=new List<Ruin>();
        readonly Dictionary<string,Material> finishes=new Dictionary<string,Material>();
        readonly LineRenderer danger,goal,inner,outer,pulse;
        readonly TitanBrood brood;
        readonly TitanReach forearm;
        readonly Transform oculus,ground,fault;
        readonly SkinnedMeshRenderer iris,otherIris;
        readonly Vector3 groundScale;
        readonly TitanFracture fracture;
        readonly TitanImpact impact;
        readonly TitanIchor ichor;
        public void HitHud(float w,float h)=>ichor.Hud(b,lens,w,h);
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
            Shader.SetGlobalVector("_HuntCloud",b.Trial==0?new Vector4(1,0,1,0):Vector4.zero);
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
                sun.transform.rotation=Quaternion.Euler(21,159,0);
            }
            // The regular encounter shares the Choir sky, never its solo rules.
            TitanWeather.Apply(b.Trial==0?3:b.Trial,sun);
            var deck=GameObject.Find("Breakwater • practice deck");
            if(deck){
                var meadow=deck.GetComponentsInChildren<MeshRenderer>();
                foreach(var m in meadow)if(m.enabled && m.name=="Meadow"){
                    ground=m.transform.parent;groundScale=ground.localScale;
                    ground.localScale=Vector3.Scale(groundScale,new Vector3(3.25f,1,3.25f));
                    fracture=new TitanFracture(m,b);break;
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
            passage=Model("CastlePassage",Vector3.up*.038f,3);
            arrivalField=lens.fieldOfView;arrivalNear=lens.nearClipPlane;
            BuildGrove(Model("Autumn",Vector3.zero));
            Model("Escarpment",Vector3.zero);
            Model("Basin",Vector3.down*1.6f);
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
            Model("Caldera",Vector3.zero);
            shell=Model("Shell",new Vector3(74,63,192));
            if(b.Trial==0)mantle=Model("Mantle",shell.position);
            face=shell.GetComponentInChildren<SkinnedMeshRenderer>();
            claw=Model("Claw",Vector3.zero);
            jaw=claw.GetComponentInChildren<SkinnedMeshRenderer>();
            // The climb surface must remain opaque even when another pincer crosses it.
            var tread=new MaterialPropertyBlock();
            tread.SetFloat("_Tine",1);
            jaw.SetPropertyBlock(tread);
            spray=Model("Splinters",new Vector3(-23,0,13));
            shards=spray.GetComponentInChildren<SkinnedMeshRenderer>();
            shards.localBounds=new Bounds(new Vector3(0,5,0),Vector3.one*60);
            relic=Model("Relic",new Vector3(0,2,17));
            if(b.Trial==0 && b.EnteringCourt)MakeReliquary();
            danger=Ring("Impact",new Color(3,.12f,.015f),.17f);
            goal=Ring("Sanctuary",new Color(1.15f,.58f,.085f),.12f);
            fault=Model("Fault",Vector3.zero);
            forearm=new TitanReach(root,b.Trial==0);
            if(b.Trial==0)muscle=BuildMuscle(jaw);
            for(int i=0;i<4;i++){
                talons[i]=Model("Talon",Vector3.zero);
                talons[i].localScale=new Vector3(1.5f,1.16f,1.5f);
                legs[i]=new TitanReach(root);
                stepZone[i]=Ring("Footstep "+i,Color.white,.12f);
            }
            hook=Model("Claw",Vector3.zero);
            hook.localScale=Vector3.one*.76f;
            secondJaw=hook.GetComponentInChildren<SkinnedMeshRenderer>();
            secondArm=new TitanReach(root,b.Trial==0);
            if(b.Trial==0)
            {
                idleMuscle=BuildMuscle(secondJaw);
                var quiet=new MaterialPropertyBlock();
                quiet.SetFloat("_Glow",0);
                secondJaw.SetPropertyBlock(quiet);
            }
            hookWarning=Ring("Pursuit",new Color(3,.24f,.025f),.19f);
            oculus=Model("Oculus",Vector3.zero);
            iris=oculus.GetComponentInChildren<SkinnedMeshRenderer>();
            var other=Model("Oculus",Vector3.zero);
            otherIris=other.GetComponentInChildren<SkinnedMeshRenderer>();
            for(int side=-1;side<=1;side+=2)
            {
                var socket=side<0?oculus:other;
                socket.SetParent(shell,false);
                socket.localPosition=new Vector3(side*11.75f,-1.74f,-3.25f);
                socket.localRotation=Quaternion.Euler(0,-side*6,0);
                socket.localScale=new Vector3(-side*.481f,.473f,.41f);
            }
            brood=new TitanBrood(root);
            inner=Ring("Shock • inner",new Color(3,.13f,.02f),.11f);
            outer=Ring("Shock • outer",new Color(3,.13f,.02f),.11f);
            pulse=Ring("Shock • crest",new Color(1.6f,.48f,.045f),.21f);
            impact=new TitanImpact(root,lens);
            ichor=new TitanIchor(root);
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
                if(name=="Autumn" && (r.name.StartsWith("Maple") || r.name.StartsWith("Lantern")))
                {
                    var seat=GroveSeat(r.name);
                    if(r.name.StartsWith("Maple"))
                    {
                        r.transform.position=seat+(r.transform.position-seat)*CrownScale;
                        r.transform.localScale*=CrownScale;
                    }
                    r.transform.position+=Vector3.up*SharedBattle.Relief(seat.x,seat.z);
                    props.Add(new Breakable(r,r.name.StartsWith("Maple")));
                }
                if(name=="Autumn" && r.name.StartsWith("Maple")){canopies.Add(r);piers.Add(r);}
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    string id=mats[i]?mats[i].name:"Ashlar";
                    bool leaf=name=="Autumn" && (r.name.StartsWith("Maple") || r.name.StartsWith("Litter")) &&
                        (id=="Maple" || id=="Cider" || id=="Russet" || id=="Straw");
                    string key=(leaf?"October":name)+id;
                    if(leaf)
                    {
                        if(!finishes.TryGetValue(key,out var maple))
                        {
                            finishes[key]=maple=new Material(Resources.Load<Shader>("Titan/Maple"));
                            maple.SetTexture("_Leaf",Resources.Load<Texture2D>("Titan/October"));
                            ColorUtility.TryParseHtmlString("#"+colours[id],out var tint);
                            maple.SetColor("_Tint",tint);
                        }
                        mats[i]=maple;
                        continue;
                    }
                    if(!finishes.TryGetValue(key,out var m))
                    {
                        finishes[key]=m=new Material(Resources.Load<Shader>("Titan/Vespers"));
                        m.SetTexture("_Patina",Resources.Load<Texture2D>("DanielHarbour/Patina"));
                        m.SetTexture("_Stone",Resources.Load<Texture2D>("Titan/Fossil"));
                        if(id=="Damask")m.SetFloat("_Kind",10);
                        if(id=="Brass" || id=="Bronze")m.SetFloat("_Kind",11);
                        if(id=="Votive" || id=="Wax")m.SetFloat("_Kind",12);
                        if(name=="Claw")
                        {
                            m.SetTexture("_Paint",Resources.Load<Texture2D>("Titan/ClawPaint"));
                            m.SetFloat("_Kind",1);
                        }
                        else
                        {
                            if(name=="Autumn" && id!="Bronze")m.SetFloat("_Kind",9);
                            if(name=="Escarpment")
                            {
                                m.SetFloat("_GroundCover",1);
                                m.SetFloat("_Kind",id=="Slate" || id=="Ashlar"?3:9);
                            }
                            if(name=="Talon")m.SetFloat("_Kind",8);
                            if(name=="Basin")m.SetFloat("_Kind",7);
                            if(name=="Caldera")m.SetFloat("_Kind",14);
                            if(name=="Oculus"){
                                m.SetFloat("_Kind",6);
                                m.SetFloat("_HuntEyes",b.Trial==0?1:0);
                            }
                            if((stage>0 || name=="Precinct" || name=="Autumn" || name=="Keystone") && (id=="Ashlar" || id=="Limestone" || id=="Slate")) m.SetFloat("_Kind",3);
                            if(name=="Mantle")
                            {
                                m.SetFloat("_Kind",18);
                                m.SetTexture("_Paint",Resources.Load<Texture2D>("Titan/MantlePaint"));
                            }
                            if(name=="Shell")
                            {
                                carapace=m;
                                m.SetFloat("_Kind",2);
                                m.SetTexture("_Paint",Resources.Load<Texture2D>("Titan/ChuddlePortrait"));
                            }
                            ColorUtility.TryParseHtmlString("#"+(colours.TryGetValue(id,out var hex)?hex:"BD9455"),out var c);
                            if(name=="CastlePassage" && id=="Votive")c=new Color(.87f,.28f,.048f);
                            if(name=="CastlePassage" && id=="Wax")c=new Color(.68f,.41f,.16f);
                            if(name=="Relic" || name=="Reliquary")
                            {
                                if(id=="Jade")c=new Color(.022f,.78f,.48f);
                                if(id=="Obsidian")c=new Color(.018f,.038f,.057f);
                                m.SetTexture("_Paint",Resources.Load<Texture2D>("Titan/"+name+"Paint"));
                                m.SetFloat("_Kind",id=="Jade"?17:16);
                            }
                            m.SetColor("_Tint",name=="Shell"?Color.white:c);
                            m.SetFloat("_Glow",id=="Wax"?4f:(id=="Maple" || id=="Cider")?.12f:id=="Lantern"?2.8f:id=="Votive"?3.4f:name=="Relic"?.85f:0);
                        }
                    }
                    if(name=="TrialSoul" && id=="Jade"){m.SetColor("_Tint",new Color(.12f,1,.44f));m.SetFloat("_Glow",1.4f);}
                    mats[i]=m;
                }
                r.sharedMaterials=mats;
                if(name=="Shell" || name=="Mantle" || name=="City" || name=="Basin" || r.name.StartsWith("Panorama"))r.shadowCastingMode=ShadowCastingMode.Off;
                if(stage>0 && r.name.StartsWith("Fracture")){
                    if(name=="Ward" && r.name.Contains("_Pier"))piers.Add(r);
                    int group=stage;
                    // FBX axis conversion can mirror X before the parent scale.
                    // Bind each section by its actual side in Unity world space.
                    if(name=="Ward" && r.name.Length>9)
                        group=(r.bounds.center.x<0?7:11)+Clamp(r.name[9]-'0',0,3);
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
                    end.y=b.ScarHeight(end.x,end.z);
                    if(!stones[k])
                    {
                        stones[k]=Model("Keystone",end);
                        landing[k]=Ring("Stone "+k,new Color(2.6f,.33f,.04f),.08f);
                        Circle(landing[k],end,1.6f);
                    }
                    float t=Clamp01(age/(float)SharedBattle.StoneTime(j));
                    landing[k].enabled=t<1 && !b.Mutating;
                    if(t>=1 && stones[k].position==end)continue;
                    var start=new Vector3(SharedBattle.SiteX(i),i>=11?13:7,SharedBattle.SiteZ(i));
                    var pos=Vector3.Lerp(start,end,t);
                    pos.y+=17*t*(1-t);
                    stones[k].SetPositionAndRotation(pos,Quaternion.Euler((1-t)*203,k*37+110*t,(1-t)*88));
                }
            }
        }
        // The Blender props share an export origin. Rotate the entire assembly
        // about its footprint and keep it down for the rest of this hunt.
        sealed class Breakable
        {
            readonly Transform part;
            readonly Vector3 start,pivot;
            readonly Quaternion rest;
            readonly bool tree;
            Vector3 away;
            int seen,hit;
            public Breakable(Renderer r,bool tree)
            {
                this.tree=tree;part=r.transform;start=part.position;rest=part.rotation;
                pivot=GroveSeat(r.name);pivot.y=SharedBattle.Relief(pivot.x,pivot.z);

            }
            public void Fall(SharedBattle game,int extra)
            {
                while(hit==0 && seen<game.Scars.Count)
                {
                    var scar=game.Scars[seen++];
                    var ray=pivot-new Vector3(scar.X,pivot.y,scar.Z);
                    if(ray.magnitude>scar.Radius+(tree?2.4f:1.9f))continue;
                    away=ray.sqrMagnitude<.01f?Vector3.forward:ray.normalized;
                    hit=scar.Tick;
                }
                if(hit==0)return;
                float t=Clamp01((game.HuntTick+extra-hit)/(tree?52f:33f));
                float tilt=tree?93*t*t:108*(1-Pow(1-t,2));
                var spin=Quaternion.AngleAxis(tilt,Vector3.Cross(Vector3.up,away));
                var end=pivot+away*((tree?1.4f:3.1f)*t);
                end.y=(1-t)*pivot.y+t*(game.ScarHeight(end.x,end.z)-(tree?.16f:.48f))+(tree?1:6)*t*(1-t);
                part.SetPositionAndRotation(end+spin*(start-pivot),spin*rest);
            }
        }
        sealed partial class Ruin
        {
            readonly Transform piece;
            readonly Vector3 start,flight,originalScale;
            readonly Quaternion rotation;
            readonly int stage,index;
            public Ruin(Transform t,int s,int i)
            {
                piece=t;stage=s;index=i;
                start=t.position;rotation=t.rotation;originalScale=t.localScale;
                BindArcade(t.name);
                flight=new Vector3((s==1?1:s==2?-1:0)*3+Sin(i*7)*4,0,Cos(i*5)*3.6f);
            }
            public void Fall(SharedBattle battle,int residualTicks)
            {
                int hit=stage>=4?battle.RuinTick[stage-4]:stage==1?360:stage==2?battle.RuinTick[11]:battle.RuinTick[12];
                if(arcade)hit=ArcadeImpact(battle,hit);
                if(hit==0 || battle.HuntTick<hit)return;
                // High fragments fall longer. Stagger across the arch away from the keystone.
                int delay=localBreak?breakDelay:stage==3?(int)(Abs(start.x)*1.4f):index%8;
                float u=Clamp01((battle.HuntTick+residualTicks-hit-delay)/(38+Sqrt(Max(0,start.y))*10+index%11));
                float y=Lerp(start.y,.12f+index%4*.14f,u*u)+(3+index%7)*u*(1-u);
                var p=start+flight*(1-Pow(1-u,2));p.y=y;
                if((stage==2 || stage==3 && hit==battle.FrenzyTick+SharedBattle.BellCrash) &&
                    battle.MutationAge>=SharedBattle.BellCrash)
                {
                    // Re-throw settled rubble if the tower was already down.
                    float age=battle.MutationAge-SharedBattle.BellCrash;
                    float f=Clamp01((age-index%4)/(46f+index%21));
                    float arc=4*f*(1-f);
                    float angle=index*2.39996f;
                    float launch=1-Pow(1-f,3);
                    p+=new Vector3(Cos(angle),0,Sin(angle))*(7+index%10)*launch;
                    p.y+=arc*(4+index%10);
                    piece.localScale=originalScale*(1-.62f*Ease(.58f,1,f));
                    p.y-=Ease(.62f,1,f)*(.29f+index%4*.14f);
                    piece.SetPositionAndRotation(p+Vector3.up*(Max(f,u)*battle.ScarHeight(p.x,p.z)),
                        Quaternion.Euler(100*f,Sign(Cos(angle))*(85+index%7*18)*f,125*f)*Quaternion.Euler((78+index%5*7)*u*Sign(Cos(index)),77*u*Sin(index),u*flight.x*23)*rotation);
                    return;
                }
                if(localBreak)p+=impulse*(1-Pow(1-u,3));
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
                p.y+=u*battle.ScarHeight(p.x,p.z);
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
            line.positionCount=0;
            line.shadowCastingMode=ShadowCastingMode.Off;
            return line;
        }
        void Strip(LineRenderer line,Vector3 start,Vector3 span,Vector3 across)
        {
            int length=Max(1,CeilToInt(span.magnitude/.48f));
            int width=Max(1,CeilToInt(2*across.magnitude/.48f));
            line.positionCount=(length+width)*2;
            int index=0;
            void Edge(Vector3 from,Vector3 delta,int count)
            {
                for(int i=0;i<count;i++)
                {
                    Vector3 point=from+delta*(i/(float)count);
                    if(start.y<=b.ScarHeight(start.x,start.z)+.41f)point.y=b.ScarHeight(point.x,point.z);
                    line.SetPosition(index++,point+Vector3.up*.13f);
                }
            }
            Edge(start-across,span,length);
            Edge(start+span-across,across*2,width);
            Edge(start+span+across,-span,length);
            Edge(start+across,-across*2,width);
        }
        void Circle(LineRenderer line,Vector3 centre,float radius)
        {
            line.positionCount=80;
            for(int i=0;i<80;i++)
            {
                float a=i*PI/40;
                var at=centre+new Vector3(Cos(a)*radius,.095f,Sin(a)*radius);
                if(centre.y<=b.ScarHeight(centre.x,centre.z)+.41f)at.y=b.ScarHeight(at.x,at.z)+.095f;
                line.SetPosition(i,at);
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
        // A per-renderer override keeps a cut leg from pulsing with its siblings.
        readonly Renderer[] footSkin=new Renderer[4];
        readonly int[] woundShown={-1,-1,-1,-1};
        readonly MaterialPropertyBlock woundPaint=new MaterialPropertyBlock();
        void ShowWound(int i,Transform foot,int wound)
        {
            if(woundShown[i]==wound)return;
            woundShown[i]=wound;
            if(!footSkin[i])footSkin[i]=foot.GetComponentInChildren<Renderer>();
            var surface=footSkin[i];
            if(!surface)return;
            woundPaint.Clear();
            if(wound>=3)woundPaint.SetFloat("_Glow",0);
            else
            {
                woundPaint.SetColor("_Tint",wound==1?new Color(.38f,.88f,.15f):new Color(.76f,1,.17f));
                woundPaint.SetFloat("_Glow",wound==1?1.35f:2.15f);
            }
            if(finishes.TryGetValue("TalonVotive",out var tissue))
            {
                var slots=surface.sharedMaterials;
                for(int j=0;j<slots.Length;j++)
                    if(slots[j]==tissue)surface.SetPropertyBlock(wound==0?null:woundPaint,j);
            }
        }
        void FallenTalon(Transform foot,int side,float age)
        {
            // Rebuild the fall at the current simulation tick, including a
            // late guest snapshot or a lethal cut followed by the victory pose.
            float t=Clamp01(age/55);
            float bounce=Sin(PI*InverseLerp(55,76,age));
            float roll=Ease(0,55,age);
            float slide=1-(1-t)*(1-t);
            float pitch=side*(94+7*bounce);
            var p=foot.position;
            p.x+=side*(2.8f*slide+.62f*Ease(55,80,age));
            p.z+=1.15f*slide;
            float floor=b.WalkingFloor(p.x+side*4.3f,p.z);
            // Do not lift a detached leg onto a gallery above the cut.
            p.y=Lerp(p.y,Min(p.y+.65f,floor)+1.48f,t*t)+11*t*(1-t)+.48f*bounce;
            var fall=Quaternion.Slerp(foot.rotation,Quaternion.Euler(0,180+side*4,pitch),roll);
            foot.SetPositionAndRotation(p,fall*Quaternion.AngleAxis(side*(202*roll+8*bounce),Vector3.up));
        }
        SkinnedMeshRenderer muscle,idleMuscle;
        Material tissue;
        readonly MaterialPropertyBlock wound=new MaterialPropertyBlock();
        SkinnedMeshRenderer BuildMuscle(SkinnedMeshRenderer jaw)
        {
            // Reuse the actual Blender pincer, including the animated jaw and wrist.
            // Bounds, weights and transforms stay identical across both layers.
            var obj=new GameObject("Subdermal filaments");
            obj.transform.SetParent(jaw.transform,false);
            var muscle=obj.AddComponent<SkinnedMeshRenderer>();
            muscle.sharedMesh=jaw.sharedMesh;
            muscle.bones=jaw.bones;
            muscle.rootBone=jaw.rootBone;
            muscle.localBounds=jaw.localBounds;
            muscle.shadowCastingMode=ShadowCastingMode.Off;
            if(!tissue)tissue=new Material(Resources.Load<Shader>("Titan/Vespers"));
            tissue.SetTexture("_Paint",Resources.Load<Texture2D>("Titan/SystolePaint"));
            tissue.SetFloat("_Kind",15);
            muscle.sharedMaterial=tissue;
            muscle.enabled=false;
            return muscle;
        }
        // Cut from Chuddle's eyes to the eastern belfry. The jaw closes
        // around the bell on the same host tick as the masonry breaks.
        bool moltShot;
        float rupture;
        static float Surge(float t,float at,float span)
        {
            float x=(t-at)/span;
            return Exp(-x*x);
        }

        void MoltPose(float t,float grow)
        {
            float age=b.MutationAge;
            float charge=Ease(SharedBattle.HardenEnd,SharedBattle.BellDrop,age);
            float drop=SharedBattle.FallFraction(age-SharedBattle.BellCrash,SharedBattle.BellCrash-SharedBattle.BellDrop);
            float pull=Ease(102,157,t);
            float thump=Surge(t,57,1.35f)+Surge(t,71,1.35f);
            float snap=Ease(82,84,t)-Ease(112,151,t);
            float recoil=Max(0,age-SharedBattle.BellCrash);
            float ripple=Sin(recoil*.37f)*Exp(-recoil*.068f);
            rupture=Surge(age,SharedBattle.BellCrash,7)+.32f*thump;
            var hinge=new Vector3(13,b.MutationBreaksTower?11.8f:4.4f,13);
            hinge+=Vector3.up*((43+15*charge+thump)*(1-drop)-2*snap+1.6f*ripple);
            hinge.y-=(b.MutationBreaksTower?10:3)*Ease(0,10,recoil)*(1-pull);
            hinge+=new Vector3(-24,39,38)*pull;
            elbow=.86f*charge-.97f*snap;
            Quaternion turn=Quaternion.Euler(-9+9*drop, -14+14*drop-19*pull,
                -37-28*charge+29*drop+3*thump+4*ripple);
            float swell=(.21f*grow+.06f*thump)*(1-pull);
            claw.localScale=new Vector3(1+.35f*swell,1+swell,1+1.38f*swell);
            float open=Ease(43,64,t);
            claw.SetPositionAndRotation(hinge-turn*Vector3.Scale(claw.localScale,new Vector3(28,.25f,0)),turn);
            jaw.SetBlendShapeWeight(0,Clamp(79-74*open+14*thump+95*snap+6*ripple,0,100));
            if(jaw.sharedMesh.blendShapeCount>1)jaw.SetBlendShapeWeight(1,Clamp(73*snap+18*thump,0,100));
            jaw.sharedMaterial.SetFloat("_Glow",.25f*grow+1.6f*rupture);
        }

        // Face, paired regrowth, then a wide tilt that leads the impact.
        void MoltView(float age)
        {
            moltShot=true;
            var cam=lens.transform;
            float rise=Ease(0,98,age),pan=Ease(174,SharedBattle.HardenStart,age);
            float orbit=Ease(215,466,age),wide=Ease(455,531,age);
            float tilt=Ease(475,543,age),pull=Ease(578,651,age);
            var high=new Vector3(12,31,-12);
            // The tips face inward at x=13 and 29. Frame both wrists
            // symmetrically, allowing room for their growing outer ridges.
            var close=new Vector3(16+10*orbit,52+7*orbit,-42-3*orbit);
            var eye=Vector3.Lerp(high,Vector3.Lerp(close,new Vector3(29,19,-16),wide),pan);
            var bell=new Vector3(13,b.MutationBreaksTower?11:5,13);
            var pincer=Vector3.Lerp(new Vector3(21,bell.y+52,11),bell+new Vector3(-6,68,0),wide);
            // Establish the belfry before the descending claw fills the lens.
            eye+=new Vector3(-4,-5,6)*tilt*(1-pull);
            eye+=new Vector3(4,10,1)*pull;
            var tower=bell+new Vector3(-1,-4-6*pull,0);
            var aim=Quaternion.Slerp(Quaternion.LookRotation(pincer-eye),Quaternion.LookRotation(tower-eye),tilt);
            var gaze=Quaternion.Slerp(Quaternion.LookRotation(shell.position-eye),aim,pan);
            float back=Ease(638,SharedBattle.MutationHandoff,age);
            float mix=rise*(1-back);
            // Clear the gallery horizontally before lowering the crane.
            // Descend over the collision-tested orbit, away from the roof.
            var origin=Vector3.Lerp(cam.position,eye,rise*(1-Ease(608,686,age)));
            float height=rise*(1-Ease(652,SharedBattle.MutationHandoff,age));
            origin.y=Lerp(cam.position.y,eye.y,height)+Sin(PI*height)*4;
            float shock=Max(0,age-SharedBattle.BellCrash);
            if(FrontPrefs.Shake)origin.y+=.6f*Sin(shock*.48f)*Exp(-shock*.08f);
            cam.SetPositionAndRotation(origin,Quaternion.Slerp(cam.rotation,gaze,mix));
            float pairField=Max(46-2*orbit,2*Rad2Deg*Atan(.72f/Max(.5f,lens.aspect)));
            float field=Lerp(Lerp(21,pairField,pan),62,wide)+4*pull;
            lens.fieldOfView=Lerp(arrivalField,field,mix);
        }

        float shotClock,returnAge;
        bool shotActive;
        Vector3 returnOffset,trackedFeet;
        Quaternion returnTurn;
        float returnField;
        void FinishShot(float seconds,float dt)
        {
            var cam=lens.transform;
            if(shotActive)
            {
                shotActive=false;
                returnAge=0;
                lens.nearClipPlane=arrivalNear;
            }
            else if(!moltShot && !arriving)return;
            returnAge+=dt;
            float remaining=1-Ease(0,Max(.01f,seconds),returnAge);
            cam.SetPositionAndRotation(cam.position+returnOffset*remaining,
                Quaternion.Slerp(Quaternion.identity,returnTurn,remaining)*cam.rotation);
            lens.fieldOfView=Lerp(arrivalField,returnField,remaining);
            if(remaining<=0)arriving=moltShot=false;
        }
        // One byte per shell fragment, no per-chip Unity objects or mesh
        // rebuilds. Only send the 1 KiB atlas to the GPU after a changed hit.
        readonly Skin activeSkin=new Skin(),restSkin=new Skin();
        sealed class Skin
        {
            public readonly ulong[] lastMask=new ulong[SharedBattle.ShellRegions];
            readonly byte[] shellBits=new byte[SharedBattle.ShellRegions*64];
            public Texture2D holes;
            public void UpdateFractures(SharedBattle b,TitanReach forearm,int side)
            {
                bool dirty=!holes;
                for(int i=0;i<lastMask.Length;i++)
                {
                    ulong mask=b.MoltFrame<76?b.GreenMask(side,i):b.RedMask(side,i);
                    if(mask==lastMask[i])continue;
                    dirty=true;
                    lastMask[i]=mask;
                    for(int cell=0;cell<64;cell++)
                        shellBits[i*64+cell]=(byte)(((mask>>cell)&1)*255);
                }
                if(!dirty)return;
                if(!holes)
                {
                    holes=new Texture2D(16,4*lastMask.Length,TextureFormat.R8,false,true){
                        name="Chuddle • chipped enamel",filterMode=FilterMode.Bilinear,
                        wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp};
                    forearm.BindShell(holes);
                }
                holes.LoadRawTextureData(shellBits);
                holes.Apply(false,false);
            }
        }
        void Cardiac()
        {
            float mutation=b.MoltFrame;
            float grow=Ease(44,76,mutation);
            float phase=Repeat(b.HuntTick,b.SecondClaw?38:54);
            float Beat(float t)=>Exp(-t*t*.087f);
            float beat=Beat(phase-6)+.73f*Beat(phase-17);
            DressHand(activeSkin,forearm,jaw,muscle,b.Side,beat,grow,mutation);
            DressHand(restSkin,secondArm,secondJaw,idleMuscle,-b.Side,beat,grow,mutation);
            Biomech(beat,mutation,grow);
        }
        void DressHand(Skin skin,TitanReach arm,SkinnedMeshRenderer jaw,SkinnedMeshRenderer muscle,
            int side,float beat,float grow,float mutation)
        {
            float seal=mutation<76?grow:0;
            arm.Harden(beat,grow,seal);
            skin.UpdateFractures(b,arm,side);
            bool gashed=false;
            for(int i=0;i<SharedBattle.ShellSections;i++)gashed|=skin.lastMask[i]!=0;
            wound.Clear();
            wound.SetFloat("_Tine",1);
            wound.SetTexture("_Chips",skin.holes);
            wound.SetVector("_Ecdysis",new Vector4(0,beat,0,seal));
            if(side!=b.Side)wound.SetFloat("_Glow",0);
            wound.SetVector("_Throb",new Vector4(beat,grow,Clamp01(b.Claw.Flash*5),gashed?1:0));
            jaw.SetPropertyBlock(wound);
            muscle.enabled=gashed;
            if(!gashed)return;
            muscle.SetPropertyBlock(wound);
            for(int i=0;i<jaw.sharedMesh.blendShapeCount;i++)
                muscle.SetBlendShapeWeight(i,jaw.GetBlendShapeWeight(i));
        }
        void Limbs()
        {
            for(int i=0;i<4;i++)
            {
                var q=b.Limbs[i];
                var foot=talons[i];
                bool visible=b.Trial!=0 && q!=null && b.HuntTick>83;
                foot.gameObject.SetActive(visible);
                bool cut=visible && b.Severed(i);
                int wound=visible?b.Wound(i):0;
                bool stomp=b.StompIn(i)>0 && b.StompIn(i)<=40;
                stepZone[i].enabled=visible && !cut && (stomp || b.LoadedLeg(i));
                if(stepZone[i].enabled)
                {
                    stepZone[i].sharedMaterial.SetColor("_BaseColor",stomp?new Color(3,.18f,.04f):new Color(2,1.28f,.24f));
                    Circle(stepZone[i],new Vector3(q.X,q.Deck,q.Z),stomp?3.9f:2.32f);
                }
                int side=i%2==0?-1:1;
                if(visible)
                {
                    float rise=1-SmoothStep(0,1,InverseLerp(83+i*9,132+i*9,b.HuntTick));
                    ShowWound(i,foot,wound);
                    float poseTick=cut?b.CutTick(i):b.HuntTick;
                    float y=q.Deck+q.Y+rise*rise*48-(cut?0:14*death);
                    float lean=side*(17+1.5f*Sin(.014f*poseTick+i)+q.Y+Min(2,wound)*2.8f);
                    var rotation=Quaternion.Euler(3,180+side*17,lean);
                    foot.SetPositionAndRotation(new Vector3(q.X,y,q.Z+rise*62),rotation);
                    if(cut)
                    {
                        float age=Max(0,b.HuntTick-poseTick)+death*176;
                        // The upper stump departs from the original socket,
                        // independently of the tumbling lower segment.
                        legs[i].Pose(foot,shell,side,true,0,age);
                        FallenTalon(foot,side,age);
                        continue;
                    }
                    ichor.Recoil(b,i,foot);
                }
                legs[i].Pose(foot,shell,side,true);
            }
            if(finishes.TryGetValue("TalonVotive",out var fire))fire.SetFloat("_Glow",1.3f+.52f*Sin(b.HuntTick*.11f)+b.Claw.Flash*7);
            if(b.Trial==0)return;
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
                        var w=Vector3.Cross(delta.normalized,Vector3.up)*b.HookRadius;
                        Strip(hookWarning,q,delta,w);
                    }
                    else Circle(hookWarning,q,b.HookRadius);
                }
                float take=Ease(-68,-19,a);
                float lift=Ease(43,57,a);
                float fly=1-take+Ease(52,76,a);
                float wind=Sin(PI*take);
                float strike=1-Pow(InverseLerp(-17,0,a),3);
                float crush=Ease(0,4,a)-Ease(4,13,a);
                bool hammer=b.HookMode==3;
                float depth=b.HookDeck-q.y;
                var point=q+delta*b.HookPath+new Vector3(b.HookSide*(fly*35+strike*(hammer?5:13)+lift*3),
                    .72f+depth+fly*17+strike*(hammer?18:4)+wind*7-.63f*crush+lift*7,fly*12+wind*9);
                var turn=Quaternion.Euler(0,(b.HookSide>0?180:0)+b.HookSide*(-12+38*wind-21*strike+19*lift),
                    (hammer?-51:-12)-15*strike+12*crush-14*lift)*Quaternion.AngleAxis(31*wind-19*crush,Vector3.right);
                hook.SetPositionAndRotation(point-turn*new Vector3(29.98f,.14f,0)*.76f,turn);
                ichor.Recoil(b,4,hook);
                secondJaw.SetBlendShapeWeight(0,96-58*strike-54*lift);
            }
            secondArm.Pose(hook,shell,b.HookSide,false,Ease(-44,-19,a)-Ease(-8,3,a));
        }
        float death,elbow;
        // Both chelae stay attached between attacks. Carry the wrist back
        // through the sky rather than toggling the pincer and arm renderers.
        Vector3 woundedWrist;
        Quaternion woundedTurn;
        float woundedClose,woundedLoad;
        int trackedSide,switchedAt;
        public Vector3 ArmFocus(int side)=>(side==b.Side?claw:hook).TransformPoint(Vector3.right*18);

        // The reveal and the first plunge share the playable guard pose.
        static void ReadyPose(int tick,int side,bool injured,out Vector3 wrist,out Quaternion turn,out float breath)
        {
            float time=tick*.023f+side*1.4f;
            breath=Sin(time);
            float flex=Cos(.77f*time);
            wrist=new Vector3(38+side*(73+3*breath),51+3*flex,156);
            if(injured)wrist+=new Vector3(18,-13,31);
            turn=Quaternion.Euler(6*flex,(side>0?180:0)-side*(18+6*flex),
                (injured?-27:-12)+4*breath);
        }
        float RestPose(Transform limb,SkinnedMeshRenderer skin,int side,float effort,float load,bool injured)
        {
            ReadyPose(b.HuntTick,side,injured,out var wrist,out var turn,out var breath);
            float start=SharedBattle.FirstRise+(side>0?SharedBattle.RiseStagger:0);
            float end=SharedBattle.CrownShot+(start-SharedBattle.FirstRise);
            if(b.Trial==0 && b.HuntTick<end)
            {
                // Lead with closed tips below the ridge. The wrist follows an
                // S-curve, rolls over the crest and sinks into the live guard.
                float u=InverseLerp(start,end,b.HuntTick);
                float draw=SmoothStep(0,1,u);
                float swell=Sin(PI*u);
                float coil=swell*swell*Sin(2*PI*(u+.16f));
                float crest=Ease(.12f,.73f,u)-Ease(.73f,1,u);
                wrist+=new Vector3(side*(-34*(1-draw)-28*swell+14*crest)+23*(1-draw),
                    -107*(1-draw)+45*crest,56*(1-draw));
                float curl=89*(1-Ease(.35f,.84f,u))-21*crest;
                turn*=Quaternion.Euler(14*coil,-side*23*coil,curl);
            }
            wrist+=new Vector3(0,-102,35)*death;
            float flight=Sin(PI*effort);
            var lift=new Vector3(side*7,b.Mutating?12:2,1)*flight;
            limb.SetPositionAndRotation(Vector3.Lerp(wrist,limb.position,effort)+lift,
                Quaternion.Slerp(turn,limb.rotation,effort));
            limb.localScale=Vector3.Lerp(Vector3.one,limb.localScale,effort);
            float closed=Lerp(93,42+11*breath,Ease(start+97,start+183,b.HuntTick));
            skin.SetBlendShapeWeight(0,Lerp(injured?92:closed,skin.GetBlendShapeWeight(0),effort));
            if(skin.sharedMesh.blendShapeCount>1)
                skin.SetBlendShapeWeight(1,skin.GetBlendShapeWeight(1)*effort);
            return Lerp(.21f*breath,load,effort)+.43f*flight;
        }
        const int TowerLead=135;
        void TowerPlunge(float age)
        {
            ReadyPose(b.Impact-TowerLead,b.Side,false,out var from,out var orientation,out var breath);
            float charge=Ease(-TowerLead,-60,age);
            float travel=SharedBattle.FallFraction(age,60);
            var local=new Vector3(29.98f,.14f,0);
            var contact=claw.TransformPoint(local);
            var high=contact+Vector3.up*68;
            var tip=Vector3.Lerp(Vector3.Lerp(from+orientation*local,high,charge),contact,travel);
            var raised=Quaternion.Euler(0,b.Side>0?180:0,-52);
            var turn=Quaternion.Slerp(Quaternion.Slerp(orientation,raised,charge),claw.rotation,travel);
            claw.localScale=Vector3.Lerp(Vector3.one,claw.localScale,charge);
            claw.SetPositionAndRotation(tip-turn*Vector3.Scale(claw.localScale,local),turn);
            jaw.SetBlendShapeWeight(0,Lerp(42+11*breath,jaw.GetBlendShapeWeight(0),travel));
            if(jaw.sharedMesh.blendShapeCount>1)
                jaw.SetBlendShapeWeight(1,jaw.GetBlendShapeWeight(1)*travel);
            elbow=Lerp(Lerp(.21f*breath,.86f,charge),elbow,travel);
        }
        void Articulate(float age,bool first,float reach)
        {
            int side=b.Side;
            float t=b.MoltFrame;
            if(b.Reacting)elbow=RestPose(claw,jaw,side,0,0,false);
            else if(!b.Mutating && (first || !b.SweepAttack) && age<0)
            {
                if(!first && age< -SharedBattle.LockLead)
                {
                    float load=Ease(b.SecondClaw && b.Impact-b.FrenzyTick==SharedBattle.MutationTicks+SharedBattle.HammerWindup?
                        -SharedBattle.HammerWindup:b.SecondClaw?-65:-104,-SharedBattle.LockLead,age);
                    var turn=Quaternion.Euler(0,side>0?180:0,-66);
                    var tip=new Vector3(b.AimX,b.AimY+b.HammerHeight,b.AimZ);
                    claw.SetPositionAndRotation(tip-turn*new Vector3(29.98f,.14f,0),turn);
                    jaw.SetBlendShapeWeight(0,92);
                    elbow=RestPose(claw,jaw,side,load,.86f,false);
                }
                else if(!first)
                {
                    // The host supplies the descending tip and rotation below.
                    float fall=SharedBattle.FallFraction(age,SharedBattle.LockLead);
                    jaw.SetBlendShapeWeight(0,Lerp(92,jaw.GetBlendShapeWeight(0),fall));
                    elbow=Lerp(.86f,elbow,fall);
                }
                else if(age< -TowerLead)elbow=RestPose(claw,jaw,side,0,elbow,false);
                else TowerPlunge(age);
            }
            else
            {
                float effort=b.Mutating?Ease(12,42,t)*(1-Ease(111,163,t)):
                    first || !b.SweepAttack?reach:Ease(-65,-44,age)*reach;
                elbow=RestPose(claw,jaw,side,effort,elbow,false);
            }
            // When the hand is in play, draw it at the exact rotation and tip
            // used by the host. Keep the short recoil cosmetic and local.
            if(b.ClawInReach && b.Winner<0)
            {
                b.PoseJaw();
                var t0=b.jawTip;
                var q=b.jawTurn;
                var turn=new Quaternion(q.X,q.Y,q.Z,q.W);
                claw.SetPositionAndRotation(new Vector3(t0.X,t0.Y,t0.Z)-turn*new Vector3(29.98f,.14f,0),turn);
                ichor.Recoil(b,5,claw);
            }
            if(trackedSide!=side)
            {
                switchedAt=trackedSide==0?-10000:b.HuntTick;
                trackedSide=side;
            }
            float withdraw=1-Ease(0,49,b.HuntTick-switchedAt);
            if(withdraw>0)
            {
                hook.SetPositionAndRotation(woundedWrist,woundedTurn);
                secondJaw.SetBlendShapeWeight(0,woundedClose);
            }
            else
            {
                woundedWrist=claw.position;woundedTurn=claw.rotation;
                woundedClose=jaw.GetBlendShapeWeight(0);woundedLoad=elbow;
            }
            hook.localScale=Vector3.one;
            float idleLoad=RestPose(hook,secondJaw,-side,withdraw,woundedLoad,b.SecondGreen);
            if(b.Mutating)
            {
                float pose=Ease(14,42,t)*(1-Ease(75,84,t));
                var turn=Quaternion.Euler(9,194,-37+3*Sin(t*.54f));
                var tip=new Vector3(29,54+Sin(t*.54f),13);
                hook.localScale=Vector3.Lerp(Vector3.one,claw.localScale,pose);
                hook.SetPositionAndRotation(Vector3.Lerp(hook.position,tip-turn*Vector3.Scale(hook.localScale,new Vector3(28,.25f,0)),pose),
                    Quaternion.Slerp(hook.rotation,turn,pose));
                secondJaw.SetBlendShapeWeight(0,Lerp(secondJaw.GetBlendShapeWeight(0),jaw.GetBlendShapeWeight(0),pose));
            }
            if(b.SecondClaw && b.CellHealth(1-b.ActiveCell)<=0)
            {
                float sink=Ease(0,136,b.HuntTick-switchedAt);
                hook.position+=new Vector3(-side*42,-58,99)*sink;
                secondJaw.SetBlendShapeWeight(0,Lerp(secondJaw.GetBlendShapeWeight(0),99,sink));
            }
            if(b.Reacting)
            {
                float ageInShot=b.ReactionAge;
                float inspect=Ease(0,64,ageInShot)*(1-Ease(108,164,ageInShot));
                float curl=Ease(53,92,ageInShot);
                var wrist=new Vector3(72-4*curl,65+3*curl,76);
                hook.SetPositionAndRotation(Vector3.Lerp(hook.position,wrist,inspect),
                    Quaternion.Slerp(hook.rotation,Quaternion.Euler(27-18*curl,193,-24+7*curl),inspect));
                secondJaw.SetBlendShapeWeight(0,Lerp(secondJaw.GetBlendShapeWeight(0),35+32*curl,inspect));
                idleLoad=Lerp(idleLoad,.5f,inspect);
            }
            secondArm.Pose(hook,shell,-side,false,idleLoad);
        }
        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
        // The tip is the pivot while pinned. The elbow continues driving past
        // contact, buckles, and levers against the socket before tearing free.
        float Stroke(Vector3 target,float age,bool first,float side,float release)
        {
            // Build a single destination pose for the flight. Aim is locked
            // before launch. The planted pincer hinges around the same tip.
            if(b.Trial==0 && (first || !b.SweepAttack))age=Max(0,age);
            var retract=Ease(0,first?48:27,release);
            float gather=Ease(first?-136:-79,first?-42:-29,age);
            float high=Ease(-53,-22,age);
            float cut=InverseLerp(first?-26:-21,0,age);
            float drive=cut*cut*cut*(first?1:cut);
            float punch=Ease(-1,2,age)-Ease(4,17,age);
            float drag=Ease(0,10,age);
            float tear=Ease(-17,0,release)-Ease(0,7,release);
            float heave=Ease(0,11,release);
            float recoil=age>0?Sin(age*.51f)*Exp(-age*.095f):0;
            elbow=high*(1-drive)-.64f*punch+.44f*heave-.31f*tear;
            if(first)
            {
                // Sweep the bell sideways through its supports and twist it out.
                float reach=1-gather+retract;
                claw.SetPositionAndRotation(target+new Vector3(
                    side*(35+52*reach+12*(1-drive)-3*drag),
                    12.65f+15*reach+6*high*(1-drive)-1.35f*punch-2*drag+5*heave,
                    1+17*reach+7*(1-drive)-2*drag),
                    Quaternion.Euler(side*(12*(1-drive)-10*drag),180*Max(0,side)+side*(14*(1-drive)-6*drag),
                        1+7*(1-drive)-5*punch+8*tear+16*heave));
                return 65-19*high+54*Ease(-10,3,age)-32*heave;
            }
            bool sweep=b.SweepAttack;
            float free=1-drive;
            float sky=1-gather+retract;
            float roll=Sin(PI*gather);
            float wrench=Sin(age*.14f)*Ease(12,27,age)*(1-heave);
            float arc=b.Pattern==3?1:b.Pattern==2?-1:side;
            float backswing=free*high;
            float lateral=sky*43+free*(sweep?11:4)+roll*9-drag*.48f+tear*.32f+heave*4;
            float height=sky*19+free*(sweep?3:9)+backswing*(sweep?3:11.5f)
                +(sweep?.93f:.32f)-punch*(sweep?1.28f:3.78f)-.15f*drag+.44f*recoil+heave*8;
            float pitch=(sweep?6:46)+free*(sweep?15:7)+backswing*(sweep?-8:16)
                -18*punch-4*drag+3*wrench+13*tear-19*heave;
            float yaw=(side>0?180:0)-b.Heading+arc*(31*roll-20*backswing+8*drag+9*tear-28*heave);
            float twist=side*(36*roll-21*backswing+12*punch+4*wrench-18*tear+32*heave);
            var turn=Quaternion.Euler(0,yaw,-pitch)*Quaternion.AngleAxis(twist,Vector3.right);
            var tip=target+Quaternion.Euler(0,-b.Heading,0)*new Vector3(side*lateral,height,
                .38f+sky*18+free*(sweep?7:22)-roll*6+.18f*wrench+heave*5);
            float gape=(sweep?57:38)*backswing+15*roll+14*Ease(12,38,age)+4*wrench;
            if(b.Trial==0 && sweep && !first)
            {
                // Skim through the marked strip and carry the momentum away.
                // A rake never plants a climbable claw.
                float rake=Ease(-42,0,age),fly=Ease(0,26,age);
                float line=Ease(-69,-44,age)*(1-Ease(-14,0,age));
                var guard=target+new Vector3(side*(10-6*rake),4+2*rake,23-12*rake);
                tip=Vector3.Lerp(tip,guard,line)+new Vector3(side*16,7,8)*fly;
                turn=Quaternion.Slerp(turn,Quaternion.Euler(0,side>0?211:-31,-6),line);
                gape=Lerp(gape,78-29*rake,line);
            }
            if(b.FoldsDown)
            {
                float fold=Ease(0,16,age)*(1-Ease(0,12,release));
                turn=Quaternion.Slerp(turn,Quaternion.Euler(0,side>0?180:0,b.Trial==0?-9:5),fold);
                tip=Vector3.Lerp(tip,target-Vector3.up*(b.Trial==0?.57f:1.35f),fold);
                if(b.Trial==0 && release<0)tip=target-Vector3.up*.57f;
                gape=Lerp(gape,0,fold);
                tear*=1-fold;
            }
            claw.SetPositionAndRotation(tip-turn*new Vector3(29.98f,.14f,0),turn);
            return Clamp(99-gape+12*tear-40*heave+Min(10,b.Claw.Flash*60),0,100);
        }
        public void Present()
        {
            float time=b.HuntTick/60f;
            // The skyline stays planted while the brow rises. The eye movement
            // leads each small head turn, with a pause to fix on the courtyard.
            float clock=b.HuntTick;
            // Finish the wake before the crane returns. The earlier timeline
            // only opened the lids as the camera was already leaving the sky.
            float wake=b.Trial==0?Lerp(-169,72,Ease(SharedBattle.RidgeShot,-256,clock)):clock;
            float rise=Ease(-169,72,wake);
            float chin=Ease(-132,78,wake);
            float stare=b.Trial==0?Ease(-307,-260,clock):Ease(-42,39,wake);
            float sweep=(b.Trial>0 && b.Trial%2==0?-1:1)*(Ease(-8,84,clock)-Ease(103,216,clock));
            float search=Ease(-21,39,clock)-Ease(79,153,clock);
            float gaze=Lerp(-.65f,.97f,search)+Ease(69,118,clock)*(.65f+.52f*Sin(time*.48f));
            float breath=Ease(86,152,clock);
            if(sun)sun.intensity=daylight*(1.04f-.34f*rise+.29f*death);
            float reaction=b.ReactionAge;
            float scowl=Ease(12,57,reaction)*(1-Ease(195,SharedBattle.ReactionTicks,reaction));
            float lookDown=Ease(111,152,reaction);
            float fury=Ease(16,31,b.MoltFrame)+.36f*scowl;
            float snarl=Surge(b.MoltFrame,32,16)*fury+.53f*Surge(reaction,104,38)*scowl;
            shell.localScale=Vector3.one*(1.66f+.37f*fury);
            shell.position=new Vector3(130+2*breath*Sin(time*.32f),69+116*rise+breath*Sin(time),339);
            shell.rotation=Quaternion.Euler(-50+26*chin+breath*Sin(time*.55f),
                19+3*rise+3.5f*sweep+breath*1.8f*Sin(time*.45f),-4-sweep);
            float flinch=b.Strike==0?0:Sin(PI*InverseLerp(1,54,b.Age));
            float recoil=Clamp01(b.Claw.Flash*5);
            shell.position+=new Vector3(-48,3,-31)*fury+new Vector3(-4,11,-8)*snarl;
            shell.Rotate(4*snarl,-3*snarl,3*snarl);
            gaze=Lerp(gaze,-.63f,Ease(18,38,b.MoltFrame)-Ease(110,167,b.MoltFrame));
            shell.Rotate(-6*flinch-2*recoil,3*b.Side*flinch,1.5f*b.Side*recoil);
            float blink=b.Mutating?0:Max(breath*Pow(Max(0,Cos(time*1.51f)),180),Pow(flinch,4));
            Morph(face,"Blink",23*blink);
            float follow=SmoothStep(0,1,InverseLerp(-85,-22,b.Age))*(1-SmoothStep(0,1,InverseLerp(25,90,b.Age)));
            shell.Rotate(follow*Clamp(b.AimZ*.085f-1,-4,3),follow*Clamp(b.AimX*.14f,-5,5),follow*b.Side*1.2f);
            gaze=Lerp(gaze,Clamp(b.AimX*.04f,-1,1),follow);
            // Lead the head with the pupils. The face points along -Z,
            // so negative pitch dips the brow towards the arena floor.
            gaze=Lerp(gaze,.94f-1.06f*Ease(95,121,reaction),scowl);
            shell.Rotate(scowl*Lerp(6,-9,lookDown),scowl*Lerp(-12,-2,lookDown),scowl*Lerp(-6,3,lookDown));
            Morph(face,"Watch",gaze*76);
            Morph(face,"Feelers",95-rise*52+stare*18*Sin(time*1.3f)+38*snarl);
            if(b.FinaleAge>=0)
            {
                float t=b.FinaleAge-SharedBattle.DrainTicks;
                float rear=Ease(-22,72,t);
                death=Ease(78,244,t);
                shell.position+=new Vector3(35*death,5*rear-288*death,82*death);
                shell.Rotate(-13*rear+28*death,19*death,-8*rear+26*death);
                Morph(face,"Blink",100*Ease(62,170,t));
            }
            else if(b.Winner==0)
            {
                death=Clamp01(death+Time.unscaledDeltaTime*.34f);
                shell.position-=Vector3.up*(death*death*140);
                shell.Rotate(0,0,death*31);
                Morph(face,"Blink",100);
            }
            if(mantle)
            {
                // The hanging body remains in the distant ridge, never on
                // a gameplay collider. The head turns independently.
                mantle.SetPositionAndRotation(shell.position+new Vector3(14,27,38),
                    Quaternion.Euler(-6+5*chin,22,-3+2*chin));
                mantle.localScale=Vector3.one*(1.06f+.2f*fury);
                Shader.SetGlobalVector("_HuntMass",new Vector4(130,185,339,2));
                // Only the dark backing follows the silhouette. Cloud texture
                // coordinates stay fixed while the shell rises and sinks.
                var centre=shell.position;
                Shader.SetGlobalVector("_HuntFace",new Vector4(centre.x,centre.y,centre.z,(1-death)*shell.localScale.x));
            }
            carapace.SetFloat("_Altitude",shell.position.y);
            carapace.SetFloat("_Glow",rise+fury);
            carapace.SetMatrix("_FaceSpace",shell.worldToLocalMatrix);
            float lids=b.Winner==0?100:b.FinaleAge>=0?100*Ease(99,151,b.FinaleAge-SharedBattle.DrainTicks):b.MutationCinematic?0:100*Max(1-stare,.22f+.78f*blink);
            lids=Lerp(lids,12+26*lookDown+46*Surge(reaction,108,8),scowl);
            Morph(iris,"Flinch",lids);
            Morph(otherIris,"Flinch",lids);
            Morph(iris,"Focus",48+42*gaze);
            Morph(otherIris,"Focus",48-42*gaze);
            // Let the wet eyes catch the sunset just as the lids part.
            float glint=b.Trial==0?Ease(-300,-255,clock)*(1-Ease(26,95,clock)):0;
            iris.sharedMaterial.SetFloat("_Glow",rise+fury+.58f*glint);
            iris.sharedMaterial.SetMatrix("_FaceSpace",shell.worldToLocalMatrix);
            iris.sharedMaterial.SetFloat("_Altitude",shell.position.y);
            int residualTicks=b.FinaleAge>=0?0:RoundToInt(death*176);
            foreach(var ruin in ruins)ruin.Fall(b,residualTicks);
            foreach(var prop in props)prop.Fall(b,residualTicks);
            TrialEffects();
            fracture?.Present();impact.Tick(b);brood.Tick(b);
            ichor.Tick(b,residualTicks);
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
            float damageAge=age;
            fault.gameObject.SetActive((!b.Reacting && !b.Mutating && !first && damageAge>=0 && damageAge<100 && b.Winner<0));
            if(fault.gameObject.activeSelf){
                float burst=SmoothStep(0,1,damageAge/8);
                float decay=SmoothStep(0,1,InverseLerp(43,100,damageAge));
                fault.position=p-Vector3.up*(decay*1.25f);
                float size=(b.SweepAttack?.76f:b.SecondClaw?1.55f:1.25f)*(.29f+.71f*burst);
                fault.localScale=new Vector3(size,burst*(1.2f-.45f*decay),size);
                if(finishes.TryGetValue("FaultVotive",out var cracks))cracks.SetFloat("_Glow",.2f+4*Exp(-damageAge*.07f));
            }
            float release=age-(first?17:b.ExposureTicks);
            float reach=(1-Ease(0,first?48:27,release))*(1-death);
            float side=b.Side;

            if(b.Trial!=0)claw.gameObject.SetActive(reach>.001f && age>(first?-136:-79));
            claw.localScale=first?new Vector3(1.94f,1.26f,1.59f):Vector3.one;
            float close=Stroke(p,age,first,side,release);
            if(!b.ClawInReach)ichor.Recoil(b,5,claw);
            if(jaw && jaw.sharedMesh.blendShapeCount>0)
                jaw.SetBlendShapeWeight(0,close*reach);
            if(jaw && jaw.sharedMesh.blendShapeCount>1)jaw.SetBlendShapeWeight(1,first?100:0);
            if(jaw)jaw.sharedMaterial.SetFloat("_Glow",b.Claw.Flash*3+(!first ? 2.4f*(1-SmoothStep(0,1,InverseLerp(0,24,Abs(age)))):0));
            if(muscle && b.Mutating)MoltPose(b.MoltFrame,Ease(44,76,b.MoltFrame));
            if(b.Trial==0)Articulate(age,first,reach);
            if(muscle)Cardiac();
            if(b.FinaleAge>=0)WithdrawHands();
            else {lastJaw=claw.position;lastJawRotation=claw.rotation;}
            ichor.Molt(claw);
            danger.enabled=!b.Reacting && b.Winner<0 && (age<0 && age>=-SharedBattle.LockLead || b.Exposed);
            danger.sharedMaterial.SetColor("_BaseColor",b.Exposed?new Color(1.48f,.82f,.12f):b.RollCue(b.Me)?new Color(1.9f,.64f,.19f):new Color(3,.12f,.015f));
            outer.enabled=false;
            inner.enabled=b.Trial==0 && b.Pattern==3 && age<0 && danger.enabled;
            if(inner.enabled)
            {
                // Keep the true impact perimeter fixed as the thin ring
                // contracts with the diving pincer.
                float remaining=Clamp01(-age/SharedBattle.LockLead);
                Circle(inner,p,b.SlamRadius*remaining);
                inner.widthMultiplier=.075f;
            }
            bool charging=b.SecondClaw && b.Exposed && age>=60 && age<100;
            pulse.enabled=(charging || b.Backlash && !b.EvadedSlam(b.Me)) && b.Winner<0;
            pulse.sharedMaterial.SetColor("_BaseColor",charging || b.Rebound?new Color(3,.13f,.045f):new Color(1.6f,.48f,.045f));
            if(charging){
                float charge=InverseLerp(60,100,age);
                Circle(pulse,new Vector3(p.x,0,p.z),Lerp(2.8f,.4f,charge));
                pulse.widthMultiplier=.08f+.21f*charge;
                jaw.sharedMaterial.SetFloat("_Glow",.4f+charge*charge*3);
            }
            if(b.Backlash){
                float advance=b.Rebound?InverseLerp(100,149,age):InverseLerp(9,SharedBattle.BacklashAt,age);
                Circle(pulse,new Vector3(p.x,0,p.z),b.WaveRadius);
                pulse.widthMultiplier=.17f+.075f*advance;
            }
            if(b.RollCue(b.Me) && jaw)
                jaw.sharedMaterial.SetFloat("_Glow",2.6f+2*Exp(-(age+SharedBattle.RollLead)*.32f));
            if(b.Exposed)Circle(danger,p,1.85f);
            else if(danger.enabled && b.SweepAttack)
            {
                var axis=Quaternion.Euler(0,-b.Heading,0);
                var along=axis*Vector3.right*side;
                var across=axis*Vector3.forward*b.SweepWidth;
                float projection=Vector3.Dot(p,along);
                float length=Sqrt(Max(0,SharedBattle.CourtRadius*SharedBattle.CourtRadius-p.x*p.x-p.z*p.z+projection*projection))-projection;
                Strip(danger,p-along*2,along*(length+2),across);
            }
            else if(danger.enabled)Circle(danger,p,b.SlamRadius);
            if(b.Trial==0 && b.Strike>0)
            {
                danger.enabled=b.Exposed && b.Winner<0;
                danger.widthMultiplier=.058f;
                inner.enabled=pulse.enabled=false;
            }
            if(b.FinaleAge>=0){ReturnAmulet(time);return;}
            goal.enabled=b.Trial!=0 && b.RelicTick>0 && b.BlessingTick==0 && b.Winner<0 && !b.MutationCinematic;
            float shrine=b.WalkingFloor(0,17);
            if(goal.enabled)Circle(goal,new Vector3(0,shrine,17),3);
            if(relic)
            {
                bool theft=b.Trial==0 && b.EnteringCourt && b.HuntTick< -350;
                if(theft)return;
                relic.gameObject.SetActive(goal.enabled);
                relic.position=new Vector3(0,shrine+2+.25f*Sin(3*time),17);
                relic.rotation=Quaternion.Euler(0,70*time,0);
            }
        }
        Transform beacon;
        LineRenderer boundary,surge;
        static readonly string[] studyNames={"","Fault Hunter","The Drowned Bell","The Ravenous Choir","Thunder Keep","Red Guillotine","Crown of Winter","The Soul Well","Ash Dancer","The Jade Vein","Black Sun"};
        static readonly string[] intent={"","Lead eruptions to a foot, then get clear","Jump the tide and reach the bell","Cut down the brood to wound Chuddle","Roll clear as the tower falls","Sidestep the rake and cut the moving pincer","Climb into the bell circle and jump the frost wave","Stand in green to heal, then dodge the grab","Dodge late into gold, then hit Chuddle","Strike the foot marked in green","Lead the swarm into the eruption"};
        public string StudyName=>studyNames[b.Trial];
        public string StudyHint=>b.AllLegsCut && !b.BridgeDown?"Finish Chuddle  •  Strike the pincers":b.BridgeDown?"Venom ×"+b.BroodCharge+(b.OnTine?"  •  Strike higher for more damage":"  •  Walk up the buried claw"):
            b.Trial==8 && b.CounterUntil>b.HuntTick?"Counter primed  •  Hit Chuddle now":
            b.SplitUntil>b.HuntTick?"Broken armor  •  Strike the exposed foot":
            b.Trial==2 && b.Resonance>0?"Reach the bell  •  "+((b.TrialBeat-b.TrialAge)/60f).ToString("0.0")+" s":
            b.Trial==2 && b.Resonance<0?"Bell shattered  •  Strike a leg":
            b.Trial==4 && b.RuinTick[0]!=0?"Dodge the crusher and strike the claw":
            b.Trial==6?(b.FrostFallback?"Jump at the frost crest":"Take high ground before the freeze  •  Hold the bell"):
            b.Trial==7 && b.MarkAt>0 && b.TrialAge>=54?"Next soul in "+((b.TrialBeat-b.TrialAge)/60f).ToString("0.0")+" s":
            b.Trial==3 && b.BroodCharge>0?"Venom ×"+b.BroodCharge+"  •  Strike a joint to discharge":intent[b.Trial];
        void TrialEffects()
        {
            int id=b.Trial;
            if(id==0 || b.MarkAt==0 || id==3 || id==4 || id==5)return;
            bool tide=id==2 || id==6,soul=id==7 || id==9;
            Color ink=tide?new Color(.24f,1.4f,2.1f):soul?new Color(.24f,1.92f,.42f):new Color(2,.26f,.04f);
            if(!boundary)
            {
                boundary=Ring("Trial radius",id==6?new Color(2,1.45f,.21f):ink,.11f);
                surge=Ring("Trial crest",id==8?new Color(2,1,.14f):ink,.18f);
                beacon=Model(tide?"TrialBell":soul?"TrialSoul":"TrialFault",Vector3.zero);
            }
            int age=b.TrialAge;
            bool open=b.Winner<0 && (id!=9 || !b.AllLegsCut) && b.Resonance>=0 && (tide || id==9 || age<54 || age==54 && id!=7);
            var at=new Vector3(b.MarkX,b.WalkingFloor(b.MarkX,b.MarkZ),b.MarkZ);
            boundary.enabled=open;
            if(open)Circle(boundary,at,b.BeaconRadius);
            surge.enabled=open && (id==8 || tide && b.Tide>0 || !tide && !soul);
            if(surge.enabled)Circle(surge,at,id==8?b.BeaconRadius+2.7f:tide?b.Tide:b.BeaconRadius*(1-age/55f));
            if(id==6 && open)
            {
                surge.enabled=age<140;
                surge.positionCount=96;
                surge.widthMultiplier=.38f;
                for(int j=0;j<96;j++){
                    float a=j*PI/48;
                    surge.SetPosition(j,at+new Vector3(Cos(a)*12,b.FrostLine-at.y,Sin(a)*12));
                }
            }
            if(!beacon)return;
            bool rock=!tide && !soul;
            float burst=Ease(52,57,age)*(1-Ease(68,90,age));
            beacon.gameObject.SetActive(rock?burst>0 && b.Winner<0:open);
            beacon.position=at+Vector3.up*(rock?-.22f:soul && id==9?3.5f:.7f+.28f*Sin(age*.07f));
            beacon.rotation=Quaternion.Euler(0,rock?b.MarkCount*71:age*1.75f,0);
            beacon.localScale=rock?new Vector3(1.9f,burst*1.7f,1.9f):Vector3.one*(id==6?1.8f:1.25f);
        }
        void TrialArrival(float t,Vector3 feet)
        {
            // Different sightlines for each district. Hand back the current
            // gameplay camera without changing where player input is aimed.
            float u=Ease(-180,5,t),release=Ease(39,112,t);
            int id=b.Trial;
            Vector3 shot;
            switch(id)
            {
                case 1:shot=new Vector3(6-5*u,7-2*u,-4);break;
                case 2:shot=new Vector3(5-11*u,11-8*u,-13);break;
                case 3:shot=new Vector3(2,.65f+3*u,-5-6*u);break;
                case 4:shot=new Vector3(-4+9*u,14-9*u,-12);break;
                case 5:shot=new Vector3(10-15*u,3+4*u,-10);break;
                case 6:shot=new Vector3(-8+4*u,2+4*u,-9);break;
                case 7:shot=new Vector3(-4+6*u,4-2*u,-7);break;
                case 8:shot=new Vector3(-4,13-11*u,-3-8*u);break;
                case 9:shot=new Vector3(7-9*u,4,-10);break;
                default:shot=new Vector3(0,2+9*u,-10+7*u);break;
            }
            var cam=lens.transform;
            var dolly=feet+shot;
            float side=(id%2==0?1:-1)*(id%5)*14;
            var ridge=shell.position+new Vector3(side,(id%3-1)*18,0);
            var target=Vector3.Lerp(feet+Vector3.up*1.5f+Vector3.forward*3,ridge,Ease(-119,-41,t));
            cam.position=Vector3.Lerp(dolly,cam.position,release);
            cam.rotation=Quaternion.Slerp(Quaternion.LookRotation(target-dolly),cam.rotation,release);
            lens.fieldOfView=Lerp(Lerp(64,27+id%4*5,Ease(-142,-25,t)),arrivalField,release);
        }
        readonly Transform passage;
        readonly HashSet<Renderer> canopies=new HashSet<Renderer>();
        readonly List<Renderer> piers=new List<Renderer>();
        readonly MaterialPropertyBlock cutaway=new MaterialPropertyBlock();
        void ClearPiers(Vector4 focus)
        {
            Vector3 from=lens.transform.position;
            Vector3 span=(Vector3)focus-from;
            float length2=Max(.01f,span.x*span.x+span.z*span.z);
            foreach(var pier in piers)
            {
                if(!pier || !pier.enabled)continue;
                var bounds=pier.bounds;
                Vector3 d=bounds.center-from;
                float t=Clamp01((span.x*d.x+span.z*d.z)/length2);
                var closest=from+t*span;
                float r=Vector2.Distance(new Vector2(bounds.center.x,bounds.center.z),new Vector2(closest.x,closest.z));
                float fade=focus.w>0 && bounds.max.y>closest.y-1 && bounds.min.y<closest.y+1?
                    1-SmoothStep(0,1,InverseLerp(1.8f,2.65f,r)):0;
                if(canopies.Contains(pier))
                {
                    // Fade the whole crown and trunk behind the hero. Keep the
                    // opposing trees, even when they frame a distant wind-up.
                    float along=(span.x*d.x+span.z*d.z)/length2;
                    float corridor=b.Trial==5?6:Min(4.5f,Max(bounds.extents.x,bounds.extents.z)+.85f);
                    fade=focus.w>0 && bounds.max.y>closest.y-.35f
                        ? (1-Ease(corridor,corridor+1.2f,r))*(1-Ease(.89f,1.13f,along)):0;
                    // The cinematic lens faces the bell, not the hunter. Cut
                    // away only the foreground maples in that narrow shot.
                    if(b.MutationCinematic && b.MoltFrame>=44)
                    {
                        var seat=GroveSeat(pier.name);
                        if(seat.x>6 && seat.z>=-10 && seat.z<13)
                            fade=Max(fade,1-Ease(698,SharedBattle.MutationHandoff,b.MutationAge));
                    }
                }
                if(fade<=0){if(pier.HasPropertyBlock())pier.SetPropertyBlock(null);continue;}
                cutaway.SetFloat("_PierFade",fade);
                pier.SetPropertyBlock(cutaway);
            }
        }
        readonly float arrivalField,arrivalNear;
        bool arriving=true;
        public void Procession(Vector3 feet,float blendTime,float dt)
        {
            forearm.Pose(claw,shell,b.Side,false,elbow);
            // Only materials owned by this encounter use the sightline cutout.
            Vector4 focus=new Vector4(feet.x,feet.y+1.06f,feet.z,b.HuntTick>=112 && (!b.MutationCinematic || b.MutationAge<60 || b.MoltFrame>=110)?(b.BridgeDown?2:1):0);
            Shader.SetGlobalVector("_TitanSight",focus);
            float bounce=0;
            for(int i=b.Scars.Count-1;i>=0;i--)
            {
                var scar=b.Scars[i];
                int age=b.HuntTick-scar.Tick;
                if(age>54)break;
                float dx=feet.x-scar.X,dz=feet.z-scar.Z;
                if(dx*dx+dz*dz<(scar.Radius+3)*(scar.Radius+3))
                    bounce=Max(bounce,1-Ease(5,54,age));
            }
            Shader.SetGlobalVector("_TitanBounce",new Vector4(feet.x,feet.y+1,feet.z,b.Winner<0?bounce:0));
            ClearPiers(focus);
            AnimateGrove();
            BrushLeaves();
            AnimateLeaves();
            if(passage && passage.gameObject.activeSelf!=(b.Trial==0 && b.HuntTick<SharedBattle.RidgeShot))
                passage.gameObject.SetActive(b.Trial==0 && b.HuntTick< -402);
            bool retreat=b.Draining || b.Retreating;
            if(!retreat && !b.Cinematic && b.HuntTick>=112){FinishShot(blendTime,dt);return;}

            var cam=lens.transform;
            var orbitPosition=cam.position;
            var orbitRotation=cam.rotation;
            // Interpolate at regular playback speed between host snapshots.
            float tick=retreat?b.FinaleAge:b.Reacting?b.ReactionAge:b.MutationCinematic?b.MutationAge:b.HuntTick;
            if(!shotActive){shotClock=tick;trackedFeet=feet;shotActive=true;}
            else shotClock=Clamp(shotClock+60*dt,tick-3,tick+3);
            trackedFeet=Vector3.Lerp(trackedFeet,feet,1-Exp(-16*dt));
            float t=shotClock;
            if(retreat)RetreatView(t);
            else if(b.Reacting)ReactionView(t);
            else if(b.MutationCinematic)MoltView(t);
            else if(b.Trial>0)TrialArrival(t,trackedFeet);
            else Opening(t,orbitPosition,orbitRotation);
            returnOffset=cam.position-orbitPosition;
            returnTurn=cam.rotation*Quaternion.Inverse(orbitRotation);
            returnField=lens.fieldOfView;
        }
        public void Dispose()
        {
            Shader.SetGlobalFloat("_JadeLight",0);
            Shader.SetGlobalVector("_HuntCloud",Vector4.zero);
            Shader.SetGlobalVector("_HuntMass",Vector4.zero);
            Shader.SetGlobalVector("_HuntFace",Vector4.zero);
            Shader.SetGlobalVector("_TitanSight",Vector4.zero);
            Shader.SetGlobalVector("_TitanBounce",Vector4.zero);
            TitanWeather.Reset(sun);
            Shader.SetGlobalInt("_GroveCount",0);
            DisposeLeaves();
            DisposeBiomech();
            fracture?.Dispose();
            if(ground)ground.localScale=groundScale;
            foreach(var leg in legs)leg.Dispose();secondArm.Dispose();
            if(tissue)Destroy(tissue);
            if(activeSkin.holes)Destroy(activeSkin.holes);
            if(restSkin.holes)Destroy(restSkin.holes);
            forearm.Dispose();brood.Dispose();impact.Dispose();
            ichor.Dispose();
            if(sky)sky.material=priorSky;
            if(lens && (arriving || b.Mutating)){lens.fieldOfView=arrivalField;lens.nearClipPlane=arrivalNear;}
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
        void JointGuide(float w,float h)
        {
            var b=battle;
            if(b.HuntTick<112 || b.Winner>=0 || b.Me.Hp<=0 ||
               b.Backlash || b.Exposed || b.Strike>0 && b.Age<0 && b.Age>=-50 ||
               b.HookAt>0 && b.HookAge>=-36 && b.HookAge<12)return;
            bool jade=b.Trial==9;
            if(jade && b.MarkAt==0)return;
            float closest=float.MaxValue;
            int selected=-1;
            for(int i=0;i<4;i++)
            {
                var q=b.Limbs[i];
                if(q.Hp<=0 && b.HuntTick>=132)continue;
                if(jade && Vector2.Distance(new Vector2(q.X,q.Z),new Vector2(b.MarkX,b.MarkZ))>=b.BeaconRadius)continue;
                float d=Vector2.Distance(new Vector2(q.X,q.Z),new Vector2(b.Me.X,b.Me.Z));
                if(d>=closest)continue;
                selected=i;closest=d;
            }
            if(selected<0 || closest<4)return;
            var joint=b.Limbs[selected];
            var point=lens.WorldToViewportPoint(new Vector3(joint.X,joint.Deck+joint.Y+2,joint.Z));
            bool left=point.z<0?point.x>.5f:point.x<.5f;
            if(point.z>0 && point.x>.06f && point.x<.94f && point.y>.18f && point.y<.88f)return;
            if(!left && b.Me.Champion=="rat")
            {
                var n=b.Me.Rat.N;
                if(n.Drag+n.Misfire+n.Exhale>0)return;
            }
            float x=left?78:w-78;
            string label=(jade?"Jade foot":selected>=2?"Upper leg":"Joint")+"  "+CeilToInt(closest)+" m";
            RatHud.Stamp(0,x-108,h*.48f-6,216,34,HuntWine);
            Caption(x,h*.48f,148,left?"<  "+label:label+"  >",Gold,14);
        }
        // A hover hint must never mask the champion during an incoming attack.
        bool UrgentCombatCue=>battle.Titan && (battle.Backlash ||
            battle.Strike>0 && battle.Age>=-SharedBattle.LockLead && battle.Age<=8 ||
            battle.HookAt>0 && battle.HookAge>=-28 && battle.HookAge<=8 ||
            battle.HookVictim==battle.Me.Id);
        Texture2D huntRose;
        void HuntPin(Vector3 world,float w,float h,string title,float fill,Color tint)
        {
            var v=lens.WorldToViewportPoint(world);
            if(v.z<0){v.x=v.x<.5f?1:0;v.y=.5f;}
            float x=Clamp(v.x*w,102,w-102),y=Clamp((1-v.y)*h,120,h-198);
            if(Abs(x-w*.5f)<120 && Abs(y-h*.5f)<62)y=h*.5f-74;
            Box(x,y,196,28,Ink);
            Caption(x,y+2,194,title,tint,14);
            float length=194*Clamp01(fill);
            Box(x-97+length*.5f,y+25,length,3,tint);
        }

        void RescueHud(float w,float h)
        {
            var me=battle.Me;
            foreach(var fallen in battle.Players)
            {
                if(fallen.Build==null || fallen.Hp>0)continue;
                float progress=fallen.Respawn/SharedBattle.RescueSeconds;
                if(fallen==me)
                {
                    Box(w*.5f,h*.57f,400,42,Ink);
                    Caption(w*.5f,h*.57f+6,394,progress>0?"Being revived":"Downed   •   Awaiting a teammate",Gold,18);
                    Box(w*.5f-192+192*progress,h*.57f+36,384*progress,3,Ally);
                    continue;
                }
                if(me.Hp<=0)continue;
                var pos=new Vector3(fallen.X,fallen.Deck,fallen.Z);
                float d=Vector3.Distance(pos,new Vector3(me.X,me.Deck,me.Z));
                string hint=d>SharedBattle.RescueReach?"Revive   •   "+CeilToInt(d)+" m":progress>0?"Reviving   "+RoundToInt(progress*100)+"%":"Stand still to revive";
                HuntPin(pos+Vector3.up*1.5f,w,h,hint,progress,Ally);
            }
        }

        void HuntHud(float w,float h)
        {
            var b=battle;
            float x=w/2;
            if(b.AmuletReady)
            {
                float metres=Vector2.Distance(new Vector2(b.Me.X,b.Me.Z),new Vector2(SharedBattle.AmuletX,SharedBattle.AmuletZ));
                Box(x,18,414,38,Ink);
                Caption(x,24,406,"Collect the amulet at the centre   •   "+CeilToInt(metres)+" m",Gold,17);
                return;
            }
            if(b.Trial!=0)JointGuide(w,h);

            if(b.Trial>0 && hunt!=null && b.HuntTick>=112 && b.Winner<0)
            {
                RatHud.Stamp(0,x-244,55,488,46,Ink);
                Caption(x,54,482,hunt.StudyName,Gold,15);
                Caption(x,75,482,hunt.StudyHint,Parchment,13);
            }
            if(b.HuntTick<(b.Trial==0?SharedBattle.ScoutTick:112))
            {
                hunt?.HitHud(w,h);
                if(b.Trial==0 && b.HuntTick>0)Caption(x,45,570,"Brood approaching   •   Watch the centre",Parchment,16);
                return;
            }
            bool threatened=b.Strike>0 && b.Age<0 && b.Age>=-SharedBattle.LockLead && b.Danger(b.Me.X,b.Me.Z) && (!b.SweepAttack || Abs(b.Me.Deck+b.Me.Y-b.AimY)<=1.1f);

            bool hooked=b.HookVictim==b.Me.Id;
            bool hookWarning=b.HookAt>0 && b.HookAge>=-28 && b.HookAge<0;
            float distance=Vector2.Distance(new Vector2(b.Me.X,b.Me.Z),new Vector2(b.AimX,b.AimZ));
            bool crest=b.Backlash && !b.EvadedSlam(b.Me) && !b.AboveCrest(b.Me) &&
                (b.Rebound?distance+.22f>=b.WaveRadius && distance<=b.OuterRadius+.22f:
                distance-.22f<=b.WaveRadius && distance>=b.InnerRadius-.22f);
            bool reboundWarning=b.SecondClaw && b.Exposed && b.Age>=60 && b.Age<100;
            bool combat=threatened || crest || hooked || hookWarning || reboundWarning;
            bool frenzy=b.FrenzyTick>0;
            Box(x,12,424,41,Brass);
            Box(x,13,422,39,HuntWine);
            if(!huntRose)huntRose=Resources.Load<Texture2D>("Menu/Rose");
            for(int sign=-1;sign<=1;sign+=2)
            {
                float end=x+sign*212;
                if(huntRose)GUI.DrawTexture(new Rect(end-19,13,38,38),huntRose);
                else Jewel(end,32,18,Gold);
            }
            Caption(x,12,180,"C H U D D L E",Gold,18);
            Caption(x-138,16,112,b.Trial==0?(b.BlueCellsVisible?"III   Relay":b.SecondClaw?(b.Side>0?"III   Red right":"III   Red left"):b.SecondGreen?"II   Left claw":"I   Right claw"):frenzy?"IV   Frenzy":b.RelicTick>0?"III   Broken shell":b.Strike==0?"I   Watcher":"II   Hunt",Gold,12);
            float remainingHp=b.Trial!=0?Clamp01(b.Claw.Hp/b.Claw.MaxHp):b.BlueCellsVisible?
                .5f*(b.CellHealth(0)+b.CellHealth(1)):Clamp01((b.ShellHealth-.125f)/.875f);
            Caption(x+144,16,96,b.Trial==0?CeilToInt(remainingHp*100)+"%":CeilToInt(b.Claw.Hp)+" HP",Parchment,12);
            float fill=380*remainingHp;
            Box(x,37,384,11,Ink);
            Box(x-190+fill/2,38,fill,8,frenzy?new Color32(239,95,28,255):new Color32(207,27,30,255));
            Box(x-190+fill/2,38,fill,2,frenzy?Gold:new Color(1,.41f,.32f));
            if(b.Trial==0)
            {
                Box(x,37,2,10,Gold);
                int count=b.BlueCellsVisible?2:1;
                for(int plate=0;plate<count;plate++)
                {
                    float width=378f/count;
                    float left=x-189+plate*width;
                    float remaining=b.BlueCellsVisible?b.CellHealth(plate):remainingHp;
                    Box(left+width*.5f,48,width-2,4,new Color32(78,21,32,255));
                    if(remaining>0)Box(left+width*remaining*.5f,48,(width-2)*remaining,4,b.BlueCellsVisible?Color.cyan:Gold);
                }
            }
            hunt?.HitHud(w,h);

            if(b.Me.Hp<=0)return;
            bool hookThreat=hookWarning && b.HookMode!=1 && b.HookDanger(b.Me);
            bool hookNow=hookThreat && b.HookAge>=-SharedBattle.RollLead &&
                b.CanRoll(b.Me);
            if(!hooked && (hookNow || b.RollCue(b.Me) && !b.Me.Evading && (b.Trial!=0 || threatened)))
            {
                float t=Clamp01(-(hookNow?b.HookAge:b.Age)/(float)SharedBattle.RollLead);
                float y=b.Trial==0?57:h*.4f-67;
                Box(x,y,156,36,Color.Lerp(Gold,Parchment,Pow(t,6)));
                Box(x+18,y+2,116,32,HuntWine);
                Label(x-59,y+3,36,"F",HuntWine,21);
                Caption(x+18,y+6,114,"ROLL NOW",Parchment,16);
                Box(x,y+36,156*t,3,Parchment);
                return;
            }
            bool pack=false;
            if(b.Trial==0 && b.Strike==0)
                foreach(var larva in b.Brood)if(larva.Hp>0){pack=true;break;}
            string goal=b.Mutating?"Reposition   •   Overhead smash incoming":
                hooked?"SPACE    Break free":
                b.Trial==0 && b.Strike>0 && b.Age<0 && b.SweepAttack?(b.Age< -SharedBattle.LockLead?"Low sweep incoming":"Low sweep   •   Jump or sidestep"):
                b.Trial==0 && b.Strike>0 && b.Age<0 && b.Pattern==3?(b.Age< -SharedBattle.LockLead?"Chuddle is lining up a dive":threatened?"Diving strike   •   Leave the circle":"Diving strike"):
                threatened?(b.Me.Evading?"Rolling":b.Me.RollCooldown>0?"Sprint clear":b.SweepAttack?"Cross the sweep":"Leave the impact zone"):
                hookWarning?(b.HookMode==1?"Jump the rake":b.HookMode==2?"Evade the grab":"Clear the crushing claw"):
                reboundWarning?(b.AboveCrest(b.Me)?"Aftershock building   •   Stay high":"Aftershock building   •   Climb the claw"):
                crest && b.Rebound?"Outward shock   •   Jump the crest":
                crest?(b.CanRoll(b.Me)?"Jump or roll through the crest":"Jump the crest"):
                b.Trial==0 && b.Strike>0 && b.SweepAttack && b.Age>=0?"Sweep passing   •   Prepare for the plunge":
                b.BlueCellsVisible && b.Exposed?("Destroy the blue cell at the tip"):
                b.Trial==0 && b.Exposed?(b.SecondClaw?"Crack the red shell":"Strip the green shell")+"   •   "+CeilToInt((b.ExposureTicks-b.Age)/60f)+"s":
                b.Trial==0 && b.Strike==0?(pack?"Kill brood to charge venom":b.HuntTick<360?"Keep clear of the west tower":"Watch for the plunge"):
                b.BridgeDown?(b.OnTine?"Push higher for a stronger hit":"Walk up the claw or strike its side"):
                b.Me.Venom>0 && (b.Exposed || b.Age< -64)?"Venom ×"+b.Me.Venom+"   •   Strike Chuddle":
                b.Exposed?"Strike the claw":b.Strike==0?"Avoid the tower":
                b.Age< -44?(b.TargetId==b.Me.Id?"Chuddle is tracking you":"Chuddle is tracking an ally"):b.Age<0?(b.SweepAttack?"Low sweep":b.Pattern==3?"Diving strike":"Overhead strike"):"";
            if(b.Trial>0 && !combat)return;
            if(goal!="")
            {
                float top=b.Trial>0?101:51;
                RatHud.Stamp(0,x-206,top,412,31,Ink);
                bool punish=b.Trial==0 && b.Exposed && !combat;
                Color signal=punish?Gold:combat?new Color32(255,153,103,255):Parchment;
                Caption(x,top+3,370,goal,signal,15);
                if(b.Trial==0 && b.Strike>0 && !b.Mutating)
                {
                    float left=punish?1-b.Age/(float)b.ExposureTicks:
                        b.Age<0 && b.Age>=-SharedBattle.LockLead?-b.Age/(float)SharedBattle.LockLead:0;
                    if(left>0)Box(x,top+29,410*left,2,signal);
                }
            }
            if(b.Trial!=0 && b.RelicTick>0 && !combat && !b.Mutating && !b.Exposed && b.Age>=0 && (!b.SweepAttack || b.Age>SharedBattle.BacklashAt))
                Caption(x,78,500,b.BlessingTick>0?(b.Trial==0?"Holy Crick    •    +20% party damage":"Holy Crick    •    +35% party damage"):"Rose window   •   Amulet heals and empowers the party",Gold,13);
        }
    }
}
