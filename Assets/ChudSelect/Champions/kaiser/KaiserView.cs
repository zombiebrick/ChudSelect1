using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V2=System.Numerics.Vector2;

namespace ChudSelect.Champions.Crickykaiser
{
    // Attach to a dedicated, unit-scale presentation object. No input or gameplay updates here.
    public sealed class KaiserView : MonoBehaviour
    {
        public KaiserController Kit {get; private set;}
        public float Ground;
        // Use the same interpolated world origin as RollPose. The actor's
        // transform itself may still carry a roll offset on a paused frame.
        internal Vector3? MatchPosition;
        // BattleActor supplies the host's accepted attack clock. Standalone
        // previews still drive these same clips with the local controller.
        public float? GuardFacing;
        public float GuardAmount;
#if UNITY_EDITOR
        public static System.Action<string,float,float> ReviewCue;
#endif
        void Play(AudioSource source,string key,float volume)
        {
            if(!clips.TryGetValue(key,out var clip) || !clip)return;
            source.PlayOneShot(clip,volume);
#if UNITY_EDITOR
            ReviewCue?.Invoke(key,volume,source.pitch);
#endif
        }
        public Vector3 ImpactPoint {get;private set;}
        public Vector3 Shaft {get;private set;}
        public Material WakeMaterial=>spirit;
        bool controlled;
        int strike=-1,strikeFrame=-1;
        float strikePhase,phaseClock,linkTime;
        bool controlledWard;
        float returnCut;
        float hitPause;
        // Match contact ticks in SharedBattle. This assembly also runs on its own.
        public void SetStrike(int swing,int frame,bool blocked=false,bool connected=false,bool secondPair=false)
        {
            controlled=true;
            if(frame>=0)warden.SecondPair=secondPair;
            if(controlledWard && (frame<0 || swing!=3)){controlledWard=false;if(pose==Cue.Gate)cast=1;}
            if(frame<0)
            {
                if(!blocked && GuardFacing==null && strike>0 && strike<3 && strikeFrame>=60)
                {
                    linkTime+=Time.deltaTime;
                    if(linkTime<.54f && Kit.Height<=.01)
                    {
                        float loaded=strike==1?.655f:.725f;
                        strikePhase=linkTime<.105f?
                            Lerp(strike==1?.625f:.695f,loaded,linkTime/.105f):
                            Lerp(loaded,1,SmoothStep(0,1,InverseLerp(.105f,.54f,linkTime)));
                        return;
                    }
                }
                strike=strikeFrame=-1;
                return;
            }
            int contact=swing==0?66:swing==3?48:32;
            bool fresh=(controlledWard?3:strike)!=swing || frame<strikeFrame;
            int from=fresh?-1:strikeFrame;
            // Late clicks inherit as much load as remains in the returning arm.
            if(fresh)returnCut=swing>0 && swing<3 && strike==3-swing && strikeFrame>=60
                ?1-SmoothStep(0,1,InverseLerp(.105f,.54f,linkTime)):0;
            linkTime=0;
            phaseClock=fresh?frame:Clamp(phaseClock+Time.deltaTime*60,frame,frame+2);
            if(frame<contact)phaseClock=Min(phaseClock,contact-.1f);
            bool impact=!blocked && from<contact && frame>=contact && frame<=contact+5;
            // A confirmed hit resists the weapon briefly. Empty swings follow through.
            // Only the upper-body sample pauses. Input, legs and attack clocks keep running.
            if(fresh || blocked)hitPause=0;
            if(impact && connected && (swing==1 || swing==2))hitPause=.072f;
            float f=charging?39:impact?contact:phaseClock;
            bool resisting=hitPause>0;
            hitPause=Max(0,hitPause-Time.deltaTime);
            strikeFrame=frame;
            controlledWard=swing==3;
            strike=controlledWard?-1:swing;
            if(fresh)cast=1;
            if(controlledWard)
            {
                pose=Cue.Gate;
                cast=(f<38?Lerp(0,14,f/38):f<48?Lerp(14,20,Pow((f-38)/10,1.45f)):
                    f<58?Lerp(20,26,(f-48)/10):Lerp(26,42,(f-58)/38))/42;
            }
            else if(swing==0)
            {
                strikePhase=f<39?Lerp(0,.335f,f/39):f<55?Lerp(.335f,.394f,(f-39)/16):
                    f<61?Lerp(.394f,.43f,(f-55)/6):f<66?Lerp(.43f,.60f,Pow((f-61)/5,1.4f)):
                    f<126?Lerp(.60f,.725f,(f-66)/60):Lerp(.725f,1,(f-126)/36);
            }
            else
            {
                float entry=returnCut*(swing==1?.175f:.206f);
                float wind=swing==1?.246f:.295f, through=swing==1?.55f:.59f;
                strikePhase=f<22?Lerp(entry,wind,Lerp(f/22,1-Pow(1-f/22,1.4f),returnCut)):f<32?Lerp(wind,.45f,Pow((f-22)/10,1.38f)):
                    resisting?.45f:f<47?Lerp(.45f,through,1-Pow(1-InverseLerp(connected?36:32,47,f),2)):
                    Lerp(through,swing==1?.625f:.695f,(f-47)/19);
            }
            if(swing!=3 && from<contact-14 && frame>=contact-14 && frame<contact)
                Play(sounds,"sweep",.48f);
            if(impact && swing!=3 && (swing==0 || connected))
                Play(sounds,swing==0?"fault":"strike",swing==0?.72f:swing==3?.68f:.65f);
        }
        public int TestFrame=-1;
        public void BraceMace(Vector3 point,float weight,bool heavy)
        {
            if(warden.Root.gameObject.activeSelf)warden.Brace(point,weight,heavy);
        }
        static Vector3 World(V2 p,float y=0)=>new Vector3(p.X,y,p.Y);
        static readonly Color Mint=new Color(.15f,1,.69f), Gold=new Color(1,.44f,.09f);
        Material armor,shade,spirit;
        IronMotion warden,ghost;
        MogStyle style;
        float crownRise=-1,crownAge;
        int crownHits;
        public void CanState(float rise,int hits,float hitAge)
        {
            crownRise=rise;
            crownHits=hits;
            crownAge=Max(0,hitAge);
        }
        bool charging;
        public void MogState(float sip,float flex,bool divine,bool empowered,bool held)
        {
            if((sip>=.25f || sip<0 && warden.Sip>=0) && warden.Sip<.25f)Play(sounds,"divine",.68f);
            if(sip>=0 && sip<.1f && warden.Sip<0)Play(sounds,"sip",.90f);
            warden.Sip=sip;warden.Flex=flex;warden.Divine=divine || empowered && strike>=0;
            charging=held;
        }
        FaultStone fractures;
        AudioSource sounds,boots;
        float stepPhase,wardAge=2,drainAge=2;
        bool wasAir,wasMoving;
        Vector3 wardCenter;
        public void WardOrDrain(bool ward)
        {
            strike=strikeFrame=-1;
            OnCue(ward?Cue.Gate:Cue.Vortex,Kit.Position,7);
        }
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        readonly Band[] flashes=new Band[12];
        readonly Band[] rings=new Band[25];
        readonly float[] ages=new float[12], sizes=new float[12];
        readonly Vector3[] centers=new Vector3[12];
        int cursor;
        float clock,cast=1,bolt;
        Cue pose;
        Vector3 previous;

        public void Bind(KaiserController kit)
        {
            if(Kit!=null)Kit.Effect-=OnCue;
            Kit=kit;
            Kit.Effect+=OnCue;
            previous=World(kit.Position);
            cast=1;
            for(int i=0;i<flashes.Length;i++)ages[i]=1;
        }

        void Awake()
        {
            armor=new Material(Resources.Load<Shader>("Kaiser/Regalia"));
            armor.SetColor("_Tint",new Color(1,1,1,0));
            shade=new Material(armor);
            shade.SetColor("_Tint",new Color(.06f,.83f,.69f,.16f));
            spirit=new Material(Resources.Load<Shader>("Kaiser/Spirit")); CombatArt.Bind(spirit);
            armor.SetTexture("_Forge",Resources.Load<Texture2D>("Kaiser/RoyalPatina"));
            shade.SetTexture("_Forge",armor.GetTexture("_Forge"));
            warden=new IronMotion(transform,"Kaiser/RoyalWarden",armor);
            style=new MogStyle(warden.Root);
            ghost=new IronMotion(transform,"Kaiser/RoyalWarden",shade);
            ghost.Root.gameObject.SetActive(false);
            for(int i=0;i<rings.Length;i++)rings[i]=new Band(transform,spirit);
            for(int i=0;i<flashes.Length;i++){flashes[i]=new Band(transform,spirit);ages[i]=1;}
            fractures=new FaultStone(transform,armor);
            sounds=gameObject.AddComponent<AudioSource>();
            boots=gameObject.AddComponent<AudioSource>();
            sounds.spatialBlend=.9f;sounds.minDistance=10;sounds.maxDistance=40;
            boots.spatialBlend=.85f;boots.minDistance=7;boots.maxDistance=34;
            foreach(string key in new[]{"tread","drive","ward","strike","alloy","sweep","divine","fault","drain","sip"})
                clips.Add(key,Resources.Load<AudioClip>("Kaiser/"+key));
        }

        void OnDestroy()
        {
            if(Kit!=null)Kit.Effect-=OnCue;
            style?.Dispose();warden?.Release();ghost?.Release();
            fractures?.Dispose();Destroy(armor);Destroy(shade);Destroy(spirit);
        }

        void OnCue(Cue cue,V2 p,double radius)
        {
            if(controlled && (cue==Cue.Swing || cue==Cue.Crush || cue==Cue.Fault || cue==Cue.Impact))return;
            string sound=null;
            switch(cue)
            {
                case Cue.Swing: cast=1;sound="sweep";break;
                case Cue.Fault: sound="sweep";break;
                case Cue.Gate: wardAge=0;sound="sweep";break;
                case Cue.Vortex: drainAge=0;sound="drain";break;
                case Cue.Shade: sound="ward";break;
                case Cue.Bolt: bolt=1;sound="alloy";break;
                case Cue.Impact:case Cue.Crush:case Cue.Counter:case Cue.Throne:sound="strike";break;
                case Cue.Block:case Cue.Break:sound="ward";break;
            }
            if(cue==Cue.Gate||cue==Cue.Shade||cue==Cue.Vortex){pose=cue;cast=0;}
            if(sound!=null)Play(sounds,sound,sound=="drain"?.76f:.5f);
            if(cue==Cue.Gate || cue==Cue.Vortex)return;
            if(cue==Cue.Fault||cue==Cue.Swing||cue==Cue.NeedSoul)return;
            if(cue==Cue.Impact||cue==Cue.Crush)fractures.Strike(World(p,Ground),(float)radius);
            bool hot=cue==Cue.Counter||cue==Cue.Impact||cue==Cue.Crush||cue==Cue.Throne;
            Flash(World(p,Ground+(cue==Cue.Hit?1:.12f)),(float)radius,hot?Gold:Mint);
            if(hot)Flash(World(p,Ground+.21f),(float)radius*.81f,Mint);
        }

        void Flash(Vector3 at,float radius,Color color)
        {
            int i=cursor++%flashes.Length;
            centers[i]=at;sizes[i]=radius;ages[i]=0;flashes[i].Color=color;
        }

        void LateUpdate()
        {
            if(Kit==null)return;
            float dt=Time.deltaTime;

            clock+=dt;
            if(!controlledWard)cast=Min(1,cast+dt/(pose==Cue.Gate?.76f:.65f));
            bolt=Max(0,bolt-dt*3);
            Vector3 flat=World(Kit.Position,Ground);
            Vector3 at=MatchPosition ?? (flat+Vector3.up*(float)Kit.Height);
            Vector3 delta=flat-previous;delta.y=0;previous=flat;
            float power=0;
            float scale=1+power*1.5f;
            armor.SetFloat("_Fire",power);
            float attack=Kit.SwingTime>0?1-(float)(Kit.AttackCd/Kit.SwingTime):1;

            float sweep=controlled?1:Kit.Combo==3||Kit.Slam>0||cast<1?1:attack;
            float arc=Sin(PI*sweep)*(Kit.Combo==2?-1:1);

            var hero=warden;
            var facing=GuardFacing.HasValue?Quaternion.Euler(0,GuardFacing.Value,0)*Vector3.forward:World(Kit.Facing);
            hero.GuardAmount=GuardAmount;
            hero.Pose(at,facing,scale,clock,delta,Kit,controlled?-1:TestFrame,pose,cast,
                controlled:controlled,strike:strike,strikePhase:strikePhase);
            Footfalls(hero);
            armor.SetMatrix("_HeadSpace",hero.HeadSpace);
            ImpactPoint=hero.BellPosition;
            Shaft=hero.Shaft;
            float heat=0;
            if(strike>=0)
            {
                float t=strikeFrame;
                heat=strike==0?SmoothStep(0,1,InverseLerp(24,60,t))*(1-SmoothStep(0,1,InverseLerp(66,98,t))):
                    .65f*SmoothStep(0,1,InverseLerp(8,28,t))*(1-SmoothStep(0,1,InverseLerp(32,46,t)));
            }
            if(hero.Divine)heat=Max(heat,.87f+.13f*Sin(clock*7));
            var gleam=ImpactPoint;
            if(crownRise>=0 && crownRise<.52f)
            {
                gleam-=Shaft*(1.8f*scale*(1-SmoothStep(0,1,crownRise/.52f)));
                heat=1.4f;
            }
            armor.SetVector("_Bell",new Vector4(gleam.x,gleam.y,gleam.z,heat));
            fractures.Tick(dt);
            style.Sample(hero.Sip,hero.Flex,hero.Divine,hero.CanCenter,hero.CanRotation);
            hero.CrownWeight(style.Crown(crownRise<0?-1:InverseLerp(.42f,1,crownRise),crownHits,crownAge,ImpactPoint,Shaft,Ground));
            bool active=Kit.GhostTime>0;
            ghost.Root.gameObject.SetActive(active);
            if(active)ghost.Pose(World(Kit.Ghost,Ground+.19f+.09f*Sin(clock*4)),World(Kit.GhostFacing),
                .78f,clock,Vector3.zero,Kit,-1,pose,cast,true);

            for(int i=0;i<flashes.Length;i++)
            {
                float f=ages[i]=Min(1,ages[i]+dt*2.65f);
                flashes[i].Draw(centers[i]+Vector3.up*f*.36f,sizes[i]*Sqrt(f),.36f*(1-f),0,2*PI,.08f);
            }
            Vector3 floor=flat+Vector3.up*.09f;
            SpiritWaves(dt,floor);
            rings[0].Show(!controlled && Kit.FaultDelay>0,World(Kit.Forecast,Ground+.1f),(float)Kit.FaultRadius,.15f,Gold);
            rings[1].Show(Kit.Draining,floor,(float)Kit.DrainRange,.11f,Kit.Surge>0?Gold:Mint);
            for(int i=0;i<2;i++)
            {
                rings[2+i].Show(Kit.Draining,floor,(float)Kit.DrainRange*(1-Repeat(clock*.95f,.87f)),.17f,Mint,clock*5+i*PI,2.4f,.55f);
                rings[4+i].Show(Kit.Shield>0,at+Vector3.up*scale,1.54f*scale,.24f,Gold,-clock*2+i*PI,2.8f,.56f);
                bool live=i<Kit.Shots.Count;
                rings[8+i].Show(live,live?World(Kit.Shots[i].Point,Ground+1.52f):floor,.19f,.42f,Mint);
            }
            rings[6].Show(Kit.Prime>0,at+Vector3.up*4.14f*scale,.49f,.14f,Gold,clock,(float)Kit.Prime*PI/1.2f);
            float yaw=Atan2(Kit.Facing.X,Kit.Facing.Y);
            rings[7].Show(Abs(arc)>.15f,at+Vector3.up*scale,(float)Kit.Range*.88f,.32f*Abs(arc),Mint,
                yaw-.85f+(sweep-.45f)*2.6f*Sign(arc),1.7f,.28f);
            rings[10].Show(Kit.NeedSoul>0,at+Vector3.up*4.01f*scale,.38f,.13f,Color.red);
        }

        void Footfalls(IronMotion hero)
        {
            bool air=Kit.Height>.01;
            bool moving=hero.Striding && !air;
            float phase=hero.StepPhase;
            if(wasAir && !air)Play(boots,"drive",.68f);
            else if(moving && wasMoving && (phase<stepPhase || stepPhase<.5f && phase>=.5f))
            {
                boots.pitch=(phase<.5f?.94f:1.04f)+.025f*Sin(clock*7);
                Play(boots,Kit.Sprinting?"drive":"tread",Kit.Sprinting?.62f:.55f);
            }
            wasMoving=moving;wasAir=air;stepPhase=phase;
        }

        void SpiritWaves(float dt,Vector3 floor)
        {
            float previous=wardAge;
            wardAge+=dt;drainAge+=dt;
            const float hit=.76f*20/42;
            if(previous<hit && wardAge>=hit)
            {
                wardCenter=floor;
                Play(sounds,"alloy",.94f);
                Play(sounds,"strike",.55f);
            }
            for(int j=0;j<3;j++)
            {
                float u=Clamp01((wardAge-hit-j*.065f)/.58f);
                float power=(1-u)*Min(1,22*u);
                rings[11+j].Show(power>0,wardCenter+Vector3.up*(.08f+j*.046f),
                    .45f+6.2f*(1-(1-u)*(1-u)),(.52f-j*.13f)*power,
                    Color.Lerp(Gold,Mint,j*.43f)*power,0,2*PI,.06f*power);
            }
            float t=Clamp01(drainAge/1.08f);
            rings[14].Show(t<1,floor,7f,.32f*Sin(t*PI),Mint*.46f);
            for(int j=0;j<10;j++)
            {
                float u=Clamp01((drainAge-.036f*j)/.72f);
                float strength=Sin(PI*u);
                rings[15+j].Show(u>0 && u<1,floor+Vector3.up*(.11f+1.74f*u*u),
                    7*(1-u*u),(.1f+.19f*(j%3)*.5f)*strength,
                    Color.Lerp(Mint,Gold,u*u)*strength,2.4f*j+u*3.8f,.8f*(1-u)+.16f,.15f);
            }
        }

        // Fixed pools for telegraphs, status arcs and impacts. Vertices are world-space.
        sealed class Band
        {
            readonly LineRenderer line;
            readonly Vector3[] points=new Vector3[49];
            public Color Color;
            public Band(Transform parent,Material mat)
            {
                line=new GameObject("Spirit").AddComponent<LineRenderer>();
                line.transform.SetParent(parent,false);
                line.sharedMaterial=mat;line.useWorldSpace=true;
                line.positionCount=points.Length;line.enabled=false;
                line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            public void Show(bool active,Vector3 center,float r,float width,Color color,float start=0,float arc=2*PI,float rise=0)
            {
                Color=color;
                Draw(center,r,active?width:0,start,arc,rise);
            }
            public void Draw(Vector3 center,float r,float width,float start,float arc,float rise)
            {
                line.enabled=width>.001f;
                if(!line.enabled)return;
                line.startColor=line.endColor=Color;
                line.widthMultiplier=width;
                for(int i=0;i<points.Length;i++)
                {
                    float a=start+arc*i/(points.Length-1);
                    points[i]=center+new Vector3(Sin(a)*r,Sin(a*2)*rise,Cos(a)*r);
                }
                line.SetPositions(points);
            }
        }

    }
}
