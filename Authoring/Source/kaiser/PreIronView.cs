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
        Rig warden,mog,ghost;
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
            warden=new Rig(transform,"Kaiser/Warden",armor);
            mog=new Rig(transform,"Kaiser/Mog",armor);
            mog.Root.gameObject.SetActive(false);
            ghost=new Rig(transform,"Kaiser/Warden",shade);
            ghost.Root.gameObject.SetActive(false);
            for(int i=0;i<rings.Length;i++)rings[i]=new Band(transform,spirit);
            for(int i=0;i<flashes.Length;i++){flashes[i]=new Band(transform,spirit);ages[i]=1;}
            sounds=gameObject.AddComponent<AudioSource>();
            voice=gameObject.AddComponent<AudioSource>();
            foreach(string key in new[]{"guard","crash","crypt","ascension","ward","strike","soul","sweep"})
                clips.Add(key,Resources.Load<AudioClip>("Kaiser/"+key));
        }

        void OnDestroy()
        {
            if(Kit!=null)Kit.Effect-=OnCue;
            Destroy(armor);Destroy(shade);Destroy(spirit);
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
            cast=Min(1,cast+dt/.6f);
            bolt=Max(0,bolt-dt*3);
            Vector3 flat=World(Kit.Position,Ground),at=flat+Vector3.up*(float)Kit.Height;
            Vector3 delta=flat-previous;delta.y=0;previous=flat;
            float power=SmoothStep(0,1,Min((11.1f-(float)Kit.Mog)/.74f,(float)Kit.Mog/.38f));
            float scale=1+power*1.5f;
            armor.SetFloat("_Fire",power);
            float attack=Kit.SwingTime>0?1-(float)(Kit.AttackCd/Kit.SwingTime):1;
            float slam=Kit.Slam>0?1-(float)Kit.Slam/.92f:Kit.Combo==3?attack:1;
            float sweep=Kit.Combo==3||Kit.Slam>0||cast<1?1:attack;
            float arc=Sin(PI*sweep)*(Kit.Combo==2?-1:1);
            float gesture=Sin(PI*cast);
            bool crowned=power>.001f;
            warden.Root.gameObject.SetActive(!crowned);
            mog.Root.gameObject.SetActive(crowned);
            var hero=crowned?mog:warden;
            hero.Pose(at,World(Kit.Facing),scale,clock,delta,Kit.Sprinting,Kit.Duck,slam,arc,
                pose==Cue.Gate?gesture:0,pose==Cue.Gate?0:gesture,(float)Kit.Height,Kit.Health<=0);
            if(!crowned && TestFrame>=0 && TestFrame<=78)warden.Stomp(TestFrame);
            if(crowned)mog.Regalia(power);
            bool active=Kit.GhostTime>0;
            ghost.Root.gameObject.SetActive(active);
            if(active)ghost.Pose(World(Kit.Ghost,Ground+.19f+.09f*Sin(clock*4)),World(Kit.GhostFacing),.78f,
                clock,Vector3.zero,false,false,1,0,0,bolt,.4f,false);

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
            rings[6].Show(Kit.Prime>0,at+Vector3.up*3.8f*scale,.49f,.14f,Gold,clock,(float)Kit.Prime*PI/1.2f);
            float yaw=Atan2(Kit.Facing.X,Kit.Facing.Y);
            rings[7].Show(Abs(arc)>.15f,at+Vector3.up*scale,(float)Kit.Range*.88f,.32f*Abs(arc),Mint,
                yaw-.85f+(sweep-.45f)*2.6f*Sign(arc),1.7f,.28f);
            rings[10].Show(Kit.NeedSoul>0,at+Vector3.up*3.6f*scale,.38f,.13f,Color.red);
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

        sealed class Rig
        {
            public readonly Transform Root;
            readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
            readonly Dictionary<string,Quaternion> rest=new Dictionary<string,Quaternion>();
            readonly Vector3 body;
            float phase,run,idleWeight;
            readonly GameObject mesh;
            readonly AnimationClip idle;
            readonly Vector3 maceHead;
            readonly Vector3[] hipRest=new Vector3[2];
            Transform[] joints;
            Quaternion[] turns;
            float[] heights;
            bool sampling;
            public void Brace(Vector3 point,float weight,bool heavy)
            {
                var hand=bones["Hand-1"];
                var arm=bones["Arm-1"];
                var target=point-hand.position;
                if(target.sqrMagnitude<.001f)return;
                arm.rotation=Quaternion.Slerp(Quaternion.identity,
                    Quaternion.FromToRotation(hand.position-arm.position,target),weight*(heavy?.21f:.43f))*arm.rotation;
                var head=bones["Mace"].TransformPoint(maceHead);
                var turn=Quaternion.FromToRotation(head-hand.position,point-hand.position);
                hand.rotation=Quaternion.Slerp(Quaternion.identity,turn,weight)*hand.rotation;
            }
            // Read once on first use. The two FBX prefabs have distinct unit transforms.
            // Convert Blender's joint axes to this rig's facing before applying the turns.
            void LoadStomp()
            {
                var asset=Resources.Load<TextAsset>("Kaiser/Stomp");
                using(var r=new System.IO.BinaryReader(new System.IO.MemoryStream(asset.bytes)))
                {
                    int frames=r.ReadInt32(),count=r.ReadInt32();
                    heights=new float[frames];
                    turns=new Quaternion[count*frames];
                    joints=new Transform[count];
                    for(int j=0;j<count;j++)joints[j]=bones[r.ReadString()];
                    float sign=Sign(Vector3.Dot(bones["Arm1"].position-bones["Arm-1"].position,Root.right));
                    for(int f=0;f<frames;f++)
                    {
                        heights[f]=r.ReadSingle();
                        for(int j=0;j<count;j++)
                        {
                            float x=r.ReadSingle(),y=r.ReadSingle(),z=r.ReadSingle(),w=r.ReadSingle();
                            turns[f*count+j]=new Quaternion(x,sign*z,-sign*y,w);
                        }
                    }
                }
            }
            public void Stomp(int frame)
            {
                if(joints==null)LoadStomp();
                var basis=Root.rotation;
                var inverse=Quaternion.Inverse(basis);
                for(int j=0;j<joints.Length;j++)
                {
                    var joint=joints[j];
                    joint.localRotation=rest[joint.name];
                    joint.rotation=basis*turns[frame*joints.Length+j]*inverse*joint.rotation;
                }
                bones["Body"].localPosition=body;
                var shift=Vector3.up*heights[frame];
                bones["Body"].position+=shift;
                for(int i=0;i<2;i++)bones[hip[i]].position+=shift;
                sampling=true;
            }
            readonly Dictionary<string,Quaternion> sampled=new Dictionary<string,Quaternion>();
            static readonly string[] hip={"Hip-1","Hip1"},knee={"Knee-1","Knee1"},foot={"Foot-1","Foot1"},arm={"Arm-1","Arm1"};
            public Rig(Transform parent,string path,Material material)
            {
                Root=new GameObject("Regalia pose").transform;
                Root.SetParent(parent,false);
                var pivot=new GameObject("FBX facing").transform;
                pivot.SetParent(Root,false);
                mesh=Object.Instantiate(Resources.Load<GameObject>(path),pivot,false);
                foreach(var clip in Resources.LoadAll<AnimationClip>(path))
                    if(!clip.name.StartsWith("__")&&Abs(clip.length-4)<.1f){idle=clip;break;}
                if(!idle)Debug.LogWarning("Missing 4s idle for "+path);
                foreach(var node in mesh.GetComponentsInChildren<Transform>(true))
                {
                    bones[node.name]=node;
                    rest[node.name]=node.localRotation;


                }
                foreach(var skin in mesh.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skin.sharedMaterial=material;
                    skin.updateWhenOffscreen=true;

                }
                // Use the knee bend to resolve FBX forward without changing import settings.
                Vector3 forward=Root.InverseTransformPoint(bones[knee[0]].position)-Root.InverseTransformPoint(bones[hip[0]].position);
                forward.y=0;
                if(forward.sqrMagnitude>.00001f)pivot.localRotation=Quaternion.FromToRotation(forward,Vector3.forward);
                body=bones["Body"].localPosition;
                for(int i=0;i<2;i++)hipRest[i]=bones[hip[i]].localPosition;
                var mace=bones["Mace"];
                var lateral=(bones["Arm-1"].position-bones["Arm1"].position).normalized;
                maceHead=mace.InverseTransformPoint(mace.position+lateral*.65f+Root.forward*.3f+Vector3.up*1.42f);
            }
            static readonly string[] ornaments={"Eclipse","Infernal-1","Infernal1","Mantle-1","Mantle1"};
            public void Regalia(float power)
            {
                // Guard geometry was exported at the source maximum of 147 percent.
                foreach(var key in ornaments)bones[key].localScale=Vector3.one*Max(.0001f,power);
                bones["Guard-1"].localScale=bones["Guard1"].localScale=Vector3.one*((1+.47f*power)/1.47f);
            }
            void Turn(string name,float x,float y=0,float z=0)
            {
                Transform t=bones[name];
                t.localRotation=rest[name];
                t.rotation=Root.rotation*Quaternion.Euler(x,y,z)*Quaternion.Inverse(Root.rotation)*t.rotation;
            }
            public void Pose(Vector3 pos,Vector3 forward,float size,float time,Vector3 delta,bool sprint,bool duck,
                float slam,float arc,float spin,float raise,float height,bool dead)
            {
                if(sampling)
                {
                    for(int i=0;i<2;i++)bones[hip[i]].localPosition=hipRest[i];
                    sampling=false;
                }
                Root.position=pos;
                if(forward.sqrMagnitude>.001f)Root.rotation=Quaternion.LookRotation(forward);
                Root.localScale=Vector3.one*size;
                float step=delta.magnitude/size;
                phase+=step*2.8f;
                run=MoveTowards(run,step>.001f?1:0,Time.deltaTime*9);
                // Sample before the procedural pass. Blend local rotations after it so
                // the shoulders and head settle smoothly when returning to idle.
                bool resting=step<.001f && !duck && !dead && height<.01f && slam>=1 && Abs(arc)+Abs(spin)+Abs(raise)<.001f;
                idleWeight=MoveTowards(idleWeight,resting?1:0,Time.deltaTime*7);
                if(idle && idleWeight>0)
                {
                    idle.SampleAnimation(mesh,Repeat(time,idle.length));
                    foreach(var pair in bones)sampled[pair.Key]=pair.Value.localRotation;
                }
                foreach(var pair in bones)pair.Value.localRotation=rest[pair.Key];
                float gait=Sin(phase)*run,breath=Sin(time*2.32f);
                float weight=Sin(PI*slam),down=SmoothStep(0,1,(slam-.34f)/.26f);
                float lift=weight*(1-down),crush=weight*down;
                float pitch=breath*1.6f+run*(sprint?18:9)+crush*36-lift*15+(duck?13:0)+(dead?-80:0);
                float twist=9*gait+arc*56+spin*38;
                Transform trunk=bones["Body"];
                trunk.localPosition=body;
                trunk.position+=Vector3.up*size*(.019f*breath-.16f*crush-.055f*gait*gait-(duck?.22f:0)-(dead?.65f:0));
                Turn("Body",pitch,twist);
                Turn("Helm",-pitch*.61f,-twist*.62f);
                Turn("Cape",8*run+4*breath,-twist*.24f,4*gait);
                if(bones.ContainsKey("Eclipse"))Turn("Eclipse",0,0,time*13);
                for(int i=0;i<2;i++)
                {
                    float side=2*i-1;
                    float bend=Max(0,side*Cos(phase))*run*42+Min(1,height)*33+(duck?44:0);
                    float swing=side*gait*(sprint?46:32);
                    Turn(hip[i],swing-bend*.5f);
                    Turn(knee[i],bend);
                    Turn(foot[i],-swing-bend*.5f);
                    Turn(arm[i],-swing*.55f-99*lift+31*crush-40*raise,arc*29,side*(spin*54+raise*30));
                }
                Turn("Hand-1",-33*lift+66*crush+Abs(arc)*53,arc*27,arc*31);
                Turn("Hem",4*Sin(time*3-1)+run*12,3*gait);
                if(idle && idleWeight>0)
                {
                    foreach(var pair in bones)
                    {
                        var joint=pair.Value;
                        joint.localRotation=Quaternion.Slerp(joint.localRotation,sampled[pair.Key],idleWeight);
                    }
                    trunk.localPosition=Vector3.Lerp(trunk.localPosition,body,idleWeight);
                }
            }
        }
    }
}




