using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V = System.Numerics.Vector2;

namespace ChudSelect.Champions.Ben
{
    // Attach to an empty, unit-scale actor. Present after each authoritative Step.
    public sealed class BenView : MonoBehaviour
    {
        readonly Dictionary<string,Transform> parts=new Dictionary<string,Transform>();
        readonly Dictionary<string,Quaternion> bind=new Dictionary<string,Quaternion>();
        readonly Dictionary<string,AudioClip> sounds=new Dictionary<string,AudioClip>();
        readonly List<Transform> burgers=new List<Transform>();
        Transform model;
        Material cloth,face,paint;
        SkinnedMeshRenderer everyday,glider;
        AnimationClip relaxed,confident;
        float idleWeight=1;
        static readonly string[] Upper={"Spine","Chest","Neck","Head","Clavicle1","Clavicle-1",
            "Arm1","Arm-1","Glove1","Glove-1","Fist1","Fist-1"};
        readonly Quaternion[] sampled=new Quaternion[Upper.Length];
        AudioSource speaker;
        BenSignals signals;
        V last;
        int tick=-1, shot=-100, cast=-100, nextMod, nextRush, mod, rush;
        Skill slot;
        float phase, pace;
        Vector3 bodyHome,modelHome;
        float footHeight;
        float LowestAnkle() => Min(parts["Foot1"].position.y,parts["Foot-1"].position.y);
        static Vector3 World(V p,float y=0) => new Vector3(p.X,y,p.Y);

        void Awake()
        {
            model=Instantiate(Resources.Load<GameObject>("Ben/Tailored"),transform,false).transform;
            var shader=Shader.Find("ChudSelect/Coat");
            paint=new Material(shader);
            cloth=new Material(shader);
            cloth.SetTexture("_BaseMap",Resources.Load<Texture2D>("Ben/Twill"));
            foreach(var clip in Resources.LoadAll<AnimationClip>("Ben/Tailored"))
            {
                if(clip.name.EndsWith("BEN_GliderIdle")) confident=clip;
                else if(clip.name.EndsWith("BEN_Idle")) relaxed=clip;
            }
            if(!relaxed || !confident) Debug.LogWarning("Ben idle clips missing. Check Generic FBX animation import.",this);
            face=new Material(shader);
            face.SetFloat("_Paint",0);
            face.SetTexture("_BaseMap",Resources.Load<Texture2D>("Ben/Face"));
            foreach(var part in model.GetComponentsInChildren<Transform>(true))
            {
                parts[part.name]=part;
                bind[part.name]=part.localRotation;
                homes[part.name]=part.localPosition;
                var renderer=part.GetComponent<MeshRenderer>();
                if(renderer) renderer.sharedMaterial=paint;
                var skin=part.GetComponent<SkinnedMeshRenderer>();
                if(!skin) continue;
                // Slot order is verified by inspect_export.py after a clean FBX reimport.
                skin.sharedMaterials=new[]{cloth,paint,face};
                skin.localBounds=new Bounds(skin.localBounds.center,skin.localBounds.size*1.65f);
                if(part.name=="BenEveryday") everyday=skin;
                if(part.name=="BenGlider") glider=skin;
            }
            glider.enabled=false;
            parts["Treat"].gameObject.SetActive(false);
            Vector3 arm=parts["Arm1"].position-parts["Arm-1"].position;
            Vector3 front=Vector3.ProjectOnPlane(parts["Vintage"].position-parts["Arm-1"].position,arm);
            model.rotation=Quaternion.FromToRotation(Vector3.ProjectOnPlane(front,transform.up).normalized,
                transform.forward)*model.rotation;
            bodyHome=parts["Body"].localPosition;
            modelHome=model.localPosition;
            footHeight=LowestAnkle()-transform.position.y;
            speaker=gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake=false;
            speaker.spatialBlend=.65f;
            speaker.minDistance=5;
            foreach(string key in new[]{"mod","mod2","rush1","rush2","rush3"})
                sounds[key]=Resources.Load<AudioClip>("Ben/"+key);
            foreach(string key in new[]{"snap","clack","glass","imp_deep","whoosh_med","riser","pop_big_out","rwhoosh"})
                sounds[key]=Resources.Load<AudioClip>("RatAudio/"+key);
            signals=new BenSignals(transform);
        }
        void Play(string name,float volume)
        {
            if(sounds[name]) speaker.PlayOneShot(sounds[name],volume);
        }
        void React(Skill kind)
        {
            if(kind>=Skill.Q && kind<=Skill.R) { slot=kind; cast=tick; }
            switch(kind)
            {
                case Skill.Q: Play("whoosh_med",.54f); break;
                case Skill.E:
                    Play("rwhoosh",.38f);
                    if(tick>=nextMod) { Play(mod++%2==0?"mod":"mod2",.85f); nextMod=tick+720; }
                    break;
                case Skill.C: Play("clack",.35f); break;
                case Skill.R:
                    Play("riser",.44f);
                    if(tick>=nextRush) { rush=(rush+1)%3; Play("rush"+(rush+1),.82f); nextRush=tick+360; }
                    break;
                case Skill.Sauce: shot=tick; Play("snap",.13f); break;
                case Skill.Heavy: shot=tick; Play("imp_deep",.32f); break;
                case Skill.Splash: Play("pop_big_out",.18f); break;
                case Skill.Stomp: Play("imp_deep",.55f); break;
                case Skill.Bell: Play("glass",.24f); break;
                case Skill.Shatter: Play("glass",.44f); break;
            }
        }
        void Pose(string key,float pitch,float yaw=0,float roll=0)
        {
            Transform part=parts[key];
            part.localRotation=bind[key];
            part.rotation=transform.rotation*Quaternion.Euler(pitch,yaw,roll)*
                Quaternion.Inverse(transform.rotation)*part.rotation;
        }

        // Only blend the upper body so movement and jump height remain authoritative.
        void SampleIdle(AnimationClip clip,bool active)
        {
            idleWeight=MoveTowards(idleWeight,active?0:1,active?.18f:.055f);
            if(clip && idleWeight>0)
            {
                var facing=model.localRotation;
                clip.SampleAnimation(model.gameObject,Repeat(tick/60f,clip.length));
                model.localRotation=facing;
                for(int i=0;i<Upper.Length;i++) sampled[i]=parts[Upper[i]].localRotation;
            }
            foreach(string name in Upper) parts[name].localRotation=bind[name];
        }
        void BlendIdle(AnimationClip clip)
        {
            if(!clip || idleWeight<=0) return;
            for(int i=0;i<Upper.Length;i++)
            {
                var part=parts[Upper[i]];
                part.localRotation=Quaternion.Slerp(part.localRotation,sampled[i],idleWeight);
            }
        }
        void Leg(string side,float swing,float lift,float bend,float strafe)
        {
            float knee=bend+lift*52;
            Pose("Hip"+side,-swing*36-knee*.52f,0,strafe*27);
            Pose("Knee"+side,knee);
            Pose("Foot"+side,swing*29-knee*.48f,0,-strafe*27);
        }
        public void Present(BenController b,IReadOnlyList<BenTarget> foes)
        {
            if(tick==b.Tick) return;
            V delta=tick<0?V.Zero:b.Position-last;
            tick=b.Tick; last=b.Position;
            transform.SetPositionAndRotation(World(b.Position,b.Y),Quaternion.LookRotation(World(b.Aim)));
            foreach(var e in b.Events) if(e.Damage==0) React(e.Kind);
            bool glide=b.Glide>0;
            everyday.enabled=!glide;
            glider.enabled=glide;
            var idle=glide?confident:relaxed;
            float distance=Min(.4f,delta.Length());
            pace=MoveTowards(pace,Clamp01(distance*6),.16f);
            phase=(phase+distance*2.05f)%(PI*2);
            float step=Sin(phase)*pace, lift=Cos(phase)*pace;
            Vector3 dir=transform.InverseTransformDirection(World(delta).normalized);
            float breath=Sin(tick*.049f);
            float jump=Clamp01(b.Y*.6f);
            float bend=b.Duck?86:jump*52;
            float recoil=Clamp01(1-(tick-shot)/(glide?5f:10f));
            float f=Clamp01((tick-cast)/33f);
            float action=Sin(PI*f);
            float toss=slot==Skill.Q?action:0;
            float bell=slot==Skill.C?action:0;
            float slam=slot==Skill.E?action:0;
            float lean=(b.Duck?21:0)+pace*dir.z*10-5*recoil+slam*12;
            float drop=(b.Duck?.29f:0)+.042f*Abs(lift);
            model.localPosition=modelHome;
            SampleIdle(idle,pace>.02f || b.Duck || jump>0 || recoil>0 || f<1);
            parts["Body"].localPosition=bodyHome;
            parts["Body"].position+=Vector3.up*(.013f*breath*(1-idleWeight)-drop);
            Pose("Body",lean,step*6-16*toss,-6*dir.x*pace+2*breath*(1-idleWeight));
            Pose("Head",-lean*.65f,3*breath);
            Pose("Arm-1",-10-17*recoil+2*breath);
            Pose("Glove-1",12+9*recoil);
            Pose("Arm1",step*31-93*toss-58*bell-72*slam,0,18*jump+24*slam);
            Pose("Glove1",-7-20*pace-60*bell-40*toss);
            Pose("Fist1",0,0,bell*35*Sin(f*21));
            BlendIdle(idle);
            foreach(string key in HipNames)
            {
                var hip=parts[key];
                hip.localPosition=homes[key];
                hip.position-=Vector3.up*drop;
            }
            if(glide) { step*=.27f; lift*=.23f; }
            Leg("1",step*dir.z,Max(0,lift),bend,step*dir.x);
            Leg("-1",-step*dir.z,Max(0,-lift),bend,-step*dir.x);
            // Keep the grounded stance at the original shoe height through the knee bend.
            if(b.Duck && b.Y<=0)
                model.position+=Vector3.up*(transform.position.y+footHeight-LowestAnkle());
            var treat=parts["Treat"];
            treat.gameObject.SetActive(slot==Skill.Q && f<.37f);
            treat.position=parts["Meal"].position+Vector3.up*.064f;
            int used=0;
            foreach(var p in b.Shots)
            {
                if(p.Kind!=Skill.Q) continue;
                if(used==burgers.Count) burgers.Add(Instantiate(treat,transform,false));
                var ball=burgers[used++];
                ball.gameObject.SetActive(true);
                ball.position=World(p.Position,p.Y);
                ball.rotation=Quaternion.Euler(tick*13,tick*7,15)*treat.rotation;
                ball.localScale=treat.lossyScale*4.5f;
            }
            for(int n=used;n<burgers.Count;n++) burgers[n].gameObject.SetActive(false);
            signals.Capture(b);
            signals.Draw(b,foes,parts["Fist1"],slot==Skill.C?f:1);
        }
        static readonly string[] HipNames={"Hip1","Hip-1"};
        readonly Dictionary<string,Vector3> homes=new Dictionary<string,Vector3>();
        void OnDestroy()
        {
            signals?.Dispose();
            if(model) Destroy(model.gameObject);
            foreach(var ball in burgers) if(ball) Destroy(ball.gameObject);
            if(speaker) Destroy(speaker);
            Destroy(cloth); Destroy(face); Destroy(paint);
        }
    }
}



