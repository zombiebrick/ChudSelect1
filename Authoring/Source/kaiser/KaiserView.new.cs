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
        // Only the solo defence drill supplies a frame. Normal Q still uses Kit.Slam.
        public int TestFrame=-1;
        public void BraceMace(Vector3 point,float weight,bool heavy)
        {
            if(warden.Root.gameObject.activeSelf)warden.Brace(point,weight,heavy);
        }
        static Vector3 World(V2 p,float y=0)=>new Vector3(p.X,y,p.Y);
        static readonly Color Mint=new Color(.15f,1,.69f), Gold=new Color(1,.44f,.09f);
        Material armor,shade,spirit;
        IronMotion warden,mog,ghost;
        FaultStone fractures;
        AudioSource sounds,voice;
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        readonly Band[] flashes=new Band[12];
        readonly Band[] rings=new Band[11];
        readonly float[] ages=new float[12], sizes=new float[12];
        readonly Vector3[] centers=new Vector3[12];
        int cursor;
        float clock,cast=1,voiceReady,spellReady,bolt;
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
            spirit=new Material(Resources.Load<Shader>("Kaiser/Spirit"));
            armor.SetTexture("_Forge",Resources.Load<Texture2D>("Kaiser/Forged"));
            shade.SetTexture("_Forge",armor.GetTexture("_Forge"));
            warden=new IronMotion(transform,"Kaiser/IronWarden",armor);
            mog=new IronMotion(transform,"Kaiser/IronMog",armor);
            mog.Root.gameObject.SetActive(false);
            ghost=new IronMotion(transform,"Kaiser/IronWarden",shade);
            ghost.Root.gameObject.SetActive(false);
            for(int i=0;i<rings.Length;i++)rings[i]=new Band(transform,spirit);
            for(int i=0;i<flashes.Length;i++){flashes[i]=new Band(transform,spirit);ages[i]=1;}
            fractures=new FaultStone(transform,armor);
            sounds=gameObject.AddComponent<AudioSource>();
            voice=gameObject.AddComponent<AudioSource>();
            foreach(string key in new[]{"guard","crash","crypt","ascension","ward","strike","soul","sweep"})
                clips.Add(key,Resources.Load<AudioClip>("Kaiser/"+key));
        }

        void OnDestroy()
        {
            if(Kit!=null)Kit.Effect-=OnCue;
            fractures?.Dispose();Destroy(armor);Destroy(shade);Destroy(spirit);
        }

        void OnCue(Cue cue,V2 p,double radius)
        {
            string line=null,sound=null;
            switch(cue)
            {
                case Cue.Swing: cast=1;sound="sweep";break;
                case Cue.Fault: if(Kit.Leap)line="crash";sound="sweep";break;
                case Cue.Gate: line="guard";sound="ward";break;
                case Cue.Vortex: line="crypt";sound="soul";break;
                case Cue.Shade: line="ascension";sound="ward";break;
                case Cue.Bolt: bolt=1;sound="soul";break;
                case Cue.Impact:case Cue.Crush:case Cue.Counter:case Cue.Throne:sound="strike";break;
                case Cue.Block:case Cue.Break:sound="ward";break;
            }
            if(cue==Cue.Gate||cue==Cue.Shade||cue==Cue.Vortex){pose=cue;cast=0;}
            if(sound!=null)sounds.PlayOneShot(clips[sound],.64f);
            if(line!=null&&clock>=voiceReady&&(cue==Cue.Shade||cue==Cue.Fault||clock>=spellReady))
            {
                voice.clip=clips[line];voice.Play();voiceReady=clock+2;spellReady=clock+9;
            }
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
            fractures.Tick(dt);
            clock+=dt;
            cast=Min(1,cast+dt/.6f);
            bolt=Max(0,bolt-dt*3);
            Vector3 flat=World(Kit.Position,Ground),at=flat+Vector3.up*(float)Kit.Height;
            Vector3 delta=flat-previous;delta.y=0;previous=flat;
            float power=SmoothStep(0,1,Min((11.1f-(float)Kit.Mog)/.74f,(float)Kit.Mog/.38f));
            float scale=1+power*1.5f;
            armor.SetFloat("_Fire",power);
            float attack=Kit.SwingTime>0?1-(float)(Kit.AttackCd/Kit.SwingTime):1;

            float sweep=Kit.Combo==3||Kit.Slam>0||cast<1?1:attack;
            float arc=Sin(PI*sweep)*(Kit.Combo==2?-1:1);

            bool crowned=power>.001f;
            warden.Root.gameObject.SetActive(!crowned);
            mog.Root.gameObject.SetActive(crowned);
            var hero=crowned?mog:warden;
            hero.Pose(at,World(Kit.Facing),scale,clock,delta,Kit,crowned?-1:TestFrame,pose,cast);
            if(crowned)mog.Regalia(power);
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
            rings[0].Show(Kit.FaultDelay>0,World(Kit.Forecast,Ground+.1f),(float)Kit.FaultRadius,.15f,Gold);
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

