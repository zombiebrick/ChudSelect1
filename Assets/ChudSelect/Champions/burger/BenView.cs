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
        Texture neutral;
        internal void SetFace(Texture mask)=>face.SetTexture("_BaseMap",mask?mask:neutral);
        internal Transform MeshRoot=>model;
        internal Transform Treat=>parts["Treat"];
        internal Vector3 Mouth=>parts["Head"].position+transform.forward*.29f;
        internal Vector3 Palm=>parts["Fist1"].position+transform.up*.14f+transform.right*.055f-transform.forward*.035f;
        float feast,hungry;
        int eat=-200;
        internal void Impact(Vector3 position,bool strong,bool piercing)=>signals.Impact(position,strong,piercing);
        public void Eat()
        {
            eat=tick;
            Play("Devour",.76f);
        }
        internal float Meal=>Clamp01((tick-eat)/99f);
        internal static float Jaw(float u)
        {
            float inhale=SmoothStep(0,1,InverseLerp(.09f,.28f,u))*(1-SmoothStep(0,1,InverseLerp(.34f,.40f,u)));
            float chew=u>.4f && u<.78f?.84f*Pow(Abs(Sin((u-.4f)/.38f*3*PI)),1.2f):0;
            return inhale+chew;
        }
        internal static float Cheeks(float u)=>SmoothStep(0,1,InverseLerp(.34f,.41f,u))*
            (1-SmoothStep(0,1,InverseLerp(.77f,.89f,u)))*(.68f+.32f*Cos((u-.4f)*6*PI/.38f));
        internal void BodyShape(float fat,float health,float dt)
        {
            // Apply after clip sampling, since FBX takes include neutral shape curves.
            float blend=1-Exp(-10*dt);
            feast=Lerp(feast,100*Clamp01(fat),blend);
            hungry=Lerp(hungry,100*Clamp01(1-health/.8f)*(1-Clamp01(fat)),blend);
            Shape(everyday,dailyFeast);Shape(glider,coatFeast);
        }
        int[] dailyFeast,coatFeast;
        internal static int[] FeastIndex(Mesh mesh)
        {
            string[] names={"Feast","Hungry","Inhale","Stuffed"};
            var result=new int[4];
            for(int k=0;k<4;k++)
            {
                result[k]=-1;
                for(int i=0;i<mesh.blendShapeCount;i++)
                    if(mesh.GetBlendShapeName(i).EndsWith(names[k]))result[k]=i;
                if(result[k]<0)Debug.LogError("Missing Ben blend shape "+names[k]+" on "+mesh.name);
            }
            return result;
        }
        internal static void Expression(SkinnedMeshRenderer skin,int[] indices,float u)
        {
            if(indices[2]>=0)skin.SetBlendShapeWeight(indices[2],100*Jaw(u));
            if(indices[3]>=0)skin.SetBlendShapeWeight(indices[3],100*Cheeks(u));
        }
        void Shape(SkinnedMeshRenderer skin,int[] indices)
        {
            if(indices[0]>=0)skin.SetBlendShapeWeight(indices[0],feast);
            if(indices[1]>=0)skin.SetBlendShapeWeight(indices[1],hungry);
            Expression(skin,indices,Meal);
        }
        SkinnedMeshRenderer everyday,glider;
        readonly Dictionary<string,AnimationClip> clips=new Dictionary<string,AnimationClip>();
        static readonly string[] Joints={"Body","Spine","Chest","Neck","Head","Clavicle1","Clavicle-1",
            "Arm1","Arm-1","Glove1","Glove-1","Fist1","Fist-1","Hip1","Hip-1","Knee1","Knee-1","Foot1","Foot-1"};
        readonly Quaternion[] gait=new Quaternion[Joints.Length], previous=new Quaternion[Joints.Length];
        float previousY;
        int airborne=-100,landing=-100,fallen=-100;
        bool heavy,wasDown;
        Vector3 modelHome,muzzleLocal,portLocal;
        Vector3 leftRest,rightRest;
        static readonly string[] SpellClips={"","Toss","Chud","Alarm","Launch"};
        AudioSource speaker;
        readonly AudioClip[] rounds=new AudioClip[4];
        int variation;
        BenSignals signals;
        V last;
        int tick=-1, shot=-100, cast=-100, nextMod, nextRush, mod, rush;
        Skill slot;
        float phase,pace,lowBulk;
        Vector3 localBore;
        public Vector3? ShotEnd;
        public Vector3 FlightHead;
        internal float Deck;
        Vector3 strideDirection=Vector3.forward,brakeVelocity;
        int brake=-100;
        float brakingSpeed;
        string brakeClip;
        // Synchronized contact phases across all four directions per stance.
        static readonly string[,] travel={
            {"Walk","WalkBack","WalkLeft","WalkRight"},
            {"Sprint","SprintBack","SprintLeft","SprintRight"},
            {"Low","LowBack","LowLeft","LowRight"},
            {"Skate","SkateBack","SkateLeft","SkateRight"}};
        static readonly float[] lengths={4.1f,5.25f,2.9f,6};
        void Travel(int mode)
        {
            float side=Abs(strideDirection.x);
            float blend=side/Max(.001f,side+Abs(strideDirection.z));
            int along=strideDirection.z<0?1:0,across=strideDirection.x<0?2:3;
            if(blend>.98f){Sample(travel[mode,across],phase);return;}
            Sample(travel[mode,along],phase);
            if(blend<.02f)return;
            for(int i=0;i<Joints.Length;i++)gait[i]=parts[Joints[i]].localRotation;
            Sample(travel[mode,across],phase);
            for(int i=0;i<Joints.Length;i++)
            {
                var part=parts[Joints[i]];
                part.localRotation=Quaternion.Slerp(gait[i],part.localRotation,blend);
            }
        }
        internal bool Aiming;
        internal float Shield;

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
                int index=clip.name.LastIndexOf("BEN_",System.StringComparison.Ordinal);
                if(index>=0)clips[clip.name.Substring(index+4)]=clip;
            }
            if(clips.Count<33)Debug.LogWarning("Ben motion bank incomplete. Check Generic FBX import.",this);
            face=new Material(shader);
            face.SetFloat("_Paint",0);
            neutral=Resources.Load<Texture2D>("Ben/Face");SetFace(null);
            foreach(var part in model.GetComponentsInChildren<Transform>(true))
            {
                parts[part.name]=part;
                bind[part.name]=part.localRotation;

                var renderer=part.GetComponent<MeshRenderer>();
                if(renderer) renderer.sharedMaterial=paint;
                var skin=part.GetComponent<SkinnedMeshRenderer>();
                if(!skin) continue;
                // Slot order is verified by inspect_export.py after a clean FBX reimport.
                skin.sharedMaterials=new[]{cloth,paint,face};
                skin.localBounds=new Bounds(skin.localBounds.center,skin.localBounds.size*2.6f);
                if(part.name=="BenEveryday"){everyday=skin;dailyFeast=FeastIndex(skin.sharedMesh);}
                if(part.name=="BenGlider"){glider=skin;coatFeast=FeastIndex(skin.sharedMesh);}
            }
            glider.enabled=false;
            parts["Treat"].gameObject.SetActive(false);
            Vector3 arm=parts["Arm1"].position-parts["Arm-1"].position;
            Vector3 front=Vector3.ProjectOnPlane(parts["Vintage"].position-parts["Arm-1"].position,arm);
            model.rotation=Quaternion.FromToRotation(Vector3.ProjectOnPlane(front,transform.up).normalized,
                transform.forward)*model.rotation;

            modelHome=model.localPosition;
            leftRest=parts["Clavicle1"].localPosition;
            rightRest=parts["Clavicle-1"].localPosition;
            var gun=parts["Vintage"];
            localBore=gun.InverseTransformDirection(transform.forward);
            muzzleLocal=gun.InverseTransformPoint(gun.position+transform.forward*.555f+transform.up*.104f);
            portLocal=gun.InverseTransformPoint(gun.position+transform.forward*.066f+transform.up*.15f);
            footHeight=LowestAnkle()-transform.position.y;
            speaker=gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake=false;
            for(int i=0;i<rounds.Length;i++)rounds[i]=Resources.Load<AudioClip>("Ben/Tommy"+i);
            speaker.spatialBlend=.65f;
            speaker.minDistance=5;
            foreach(string key in new[]{"Devour","Skid","mod","mod2","rush1","rush2","rush3"})
                sounds[key]=Resources.Load<AudioClip>("Ben/"+key);
            foreach(string key in new[]{"snap","clack","glass","imp_deep","whoosh_med","riser","pop_big_out","rwhoosh"})
                sounds[key]=Resources.Load<AudioClip>("RatAudio/"+key);
            signals=new BenSignals(transform);
        }
        void Play(string name,float volume)
        {
            if(sounds[name]) speaker.PlayOneShot(sounds[name],volume);
        }
        void React(Skill kind,bool arena)
        {
            if(kind>=Skill.Q && kind<=Skill.R) { slot=kind; cast=tick; }
            switch(kind)
            {
                case Skill.Q: if(!arena)Play("whoosh_med",.54f); break;
                case Skill.E:
                    Play("rwhoosh",.38f);
                    if(!arena && tick>=nextMod) { Play(mod++%2==0?"mod":"mod2",.85f); nextMod=tick+720; }
                    break;
                case Skill.C: Play("clack",.35f); break;
                case Skill.R:
                    Play("riser",.44f);
                    if(tick>=nextRush) { rush=(rush+1)%3; Play("rush"+(rush+1),.82f); nextRush=tick+360; }
                    break;
                case Skill.Sauce:
                case Skill.Heavy:
                    shot=tick;
                    var round=rounds[heavy?3:variation++%3];
                    if(round)speaker.PlayOneShot(round,(heavy?.68f:.52f)*(glider.enabled?.55f:1));
                    break;
                case Skill.Splash: Play("pop_big_out",.18f); break;
                case Skill.Stomp: Play("imp_deep",.55f); break;
                case Skill.Bell: Play("glass",.24f); break;
                case Skill.Shatter: Play("glass",.44f); break;
            }
        }
        void Sample(string name,float normalized)
        {
            foreach(string k in Joints)parts[k].localRotation=bind[k];
            if(!clips.TryGetValue(name,out var clip))return;
            var facing=model.localRotation;
            clip.SampleAnimation(model.gameObject,Clamp01(normalized)*clip.length);
            model.localRotation=facing;
            model.localPosition=modelHome;
        }

        void AdjustCrouch(string side,float sign)
        {
            // Open the knee to clear the belly but keep the shoe facing down.
            var hip=parts["Hip"+side];
            var foot=parts["Foot"+side];
            var flat=foot.rotation;
            hip.rotation=Quaternion.AngleAxis(sign*11*lowBulk,transform.up)*
                Quaternion.AngleAxis(sign*5*lowBulk,transform.forward)*hip.rotation;
            foot.rotation=Quaternion.AngleAxis(sign*5*lowBulk,transform.up)*flat;
        }

        void ElevateWeapon(Transform gun,Vector3 end)
        {
            // Rotate both shoulder chains together so the support hand stays
            // on the foregrip. The GameObject yaw still comes from the host.
            var right=parts["Clavicle-1"];
            var left=parts["Clavicle1"];
            var axis=(right.position-left.position).normalized;
            var muzzle=gun.TransformPoint(muzzleLocal);
            var target=Vector3.ProjectOnPlane(end-muzzle,axis);
            if(target.sqrMagnitude<.001f)return;
            var bore=Vector3.ProjectOnPlane(gun.TransformDirection(localBore),axis);
            float degrees=Vector3.SignedAngle(bore,target,axis);
            var correction=Quaternion.AngleAxis(Clamp(degrees,-48,75),axis);
            right.rotation=correction*right.rotation;
            left.rotation=correction*left.rotation;
        }

        public void Present(BenController b,IReadOnlyList<BenTarget> foes)
        {
            if(tick==b.Tick)return;
            V delta=tick<0?V.Zero:b.Position-last;
            tick=b.Tick;last=b.Position;
            parts["Clavicle1"].localPosition=leftRest;
            parts["Clavicle-1"].localPosition=rightRest;
            transform.SetPositionAndRotation(World(b.Position,b.Y+Deck),Quaternion.LookRotation(World(b.Aim)));
            foreach(var e in b.Events)
            {
                if(e.Damage!=0)continue;
                if(e.Kind==Skill.Heavy || e.Kind==Skill.Sauce)
                {
                    heavy=e.Kind==Skill.Heavy;
                    slot=Skill.None;
                }
                React(e.Kind,b.Arena);
                if(b.Arena && (e.Kind==Skill.Heavy || e.Kind==Skill.Sauce))
                {
                    if(b.Missile){Play("imp_deep",.85f);Play("rwhoosh",.48f);}
                    if(b.BlueBolt || b.Missile)Play("glass",b.Missile?.38f:.24f);
                }
            }
            if(b.Down || b.Interrupted){shot=cast=-100;slot=Skill.None;}
            bool glide=b.Glide>0;
            everyday.enabled=!glide;glider.enabled=glide;
            if(b.Down && !wasDown)fallen=tick;
            wasDown=b.Down;
            if(b.Y>.01f && previousY<=.01f)airborne=tick;
            if(b.Y<=.01f && previousY>.01f)landing=tick;
            previousY=b.Y;
            float distance=Min(.32f,delta.Length());
            var dir=transform.InverseTransformDirection(World(delta).normalized);
            bool ground=b.Y<=.01f;
            if(distance>.022f)strideDirection=dir;
            int mode=b.Duck?2:glide?3:b.Sprint?1:0;
            pace=MoveTowards(pace,Clamp01(distance*9),.19f);
            phase=Repeat(phase+distance/lengths[mode],1);
            // Ordinary crouch travel is 4.32 m/s, below the skid trigger.
            // Discard standing momentum on entry, even if sprint was held.
            if(!ground || b.Interrupted || b.Down || b.Duck || delta.LengthSquared()>1)brake=-100;
            else if(brakingSpeed>5.5f && distance*60<4.6f && tick-landing>14 && tick-brake>28)
            {
                brake=tick;
                var slideDir=transform.InverseTransformDirection(brakeVelocity);
                brakeClip=Abs(slideDir.x)>Abs(slideDir.z)?(slideDir.x<0?"BrakeLeft":"BrakeRight"):
                    (slideDir.z<0?"BrakeBack":"BrakeForward");
                Play("Skid",.34f);
            }
            if(distance*60>5)
            {
                if(tick-brake>2)brake=-100;
                brakeVelocity=World(delta)*60;
            }
            brakingSpeed=ground && !b.Duck && !b.Down && !b.Interrupted?Max(distance*60,brakingSpeed-.85f):0;
            float skid=tick-brake<29?(tick-brake)/29f:-1;
            if(b.Down){Sample("Fall",(tick-fallen)/26f);eat=-200;}
            else if(!ground)Sample("Jump",(tick-airborne)/48f);
            else if(skid>=0)Sample(brakeClip,skid);
            else if(tick-landing<12)Sample("Land",(tick-landing)/12f);
            else if(pace>.05f)Travel(mode);
            else if(b.Duck)Sample("Low",.14f);
            else Sample(glide?"GliderIdle":"Idle",Repeat(tick/360f,1));
            for(int i=0;i<Joints.Length;i++)gait[i]=parts[Joints[i]].localRotation;

            float f=slot==Skill.None?1:Clamp01((tick-cast)/(slot==Skill.C?42f:slot==Skill.R?40f:slot==Skill.E?36f:34f));
            if(b.Arena && slot==Skill.Q)f=1;
            bool spew=b.Arena && b.Spewing && !b.Interrupted && !b.Down;
            bool firing=tick-shot<26 && (shot>=cast || spew);
            bool maximum=b.Maximum>0 && !b.Interrupted && !b.Down && (slot==Skill.E || f>=1);
            bool eating=Meal<1 && !spew && !firing && !b.Interrupted && f>=1 && !Aiming;
            if(spew)
            {
                if(firing || Aiming)Sample(heavy?"Sixth":"Fire",firing?(tick-shot)/(glide?4f:heavy?20f:16f):0);
                else Sample("Idle",Repeat(tick/360f,1));
                float pulse=Sin(tick*PI/6);
                var spine=parts["Spine"];
                var head=parts["Head"];
                spine.rotation=Quaternion.AngleAxis((firing || Aiming?8:16)+2*pulse,transform.right)*spine.rotation;
                head.rotation=Quaternion.AngleAxis((firing || Aiming?-7:-15)-5*pulse,transform.right)*head.rotation;
            }
            else if(eating)Sample("Eat",Meal);
            else if(firing)Sample(heavy?"Sixth":"Fire",(tick-shot)/(glide?4f:heavy?20f:16f));
            else if(Aiming && f>=1 && !b.Down && !b.Interrupted)Sample("Fire",0);
            else if(maximum)
            {
                Sample("Chud",Repeat(tick/54f,1));
                var head=parts["Head"];
                head.rotation=Quaternion.AngleAxis(-29,transform.right)*head.rotation;
            }
            else if(f<1)Sample(slot==Skill.E?"Chud":SpellClips[(int)slot],f);
            float action=spew?1:eating?SmoothStep(0,1,Min(Meal*15,(1-Meal)*9)):firing?Clamp01((26+shot-tick)/7f):maximum || Aiming && f>=1 && !b.Interrupted && !b.Down?1:Clamp01((1-f)*6);
            for(int i=0;i<Joints.Length;i++)
            {
                var part=parts[Joints[i]];
                // Locomotion and airborne contacts retain control of both legs.
                float overlay=i<13?action:!ground || b.Duck || tick-landing<16 || firing || Aiming || eating || spew || skid>=0?0:action*(1-pace);
                var goal=Quaternion.Slerp(gait[i],part.localRotation,overlay);
                previous[i]=tick<=1?goal:Quaternion.Slerp(previous[i],goal,firing && i<13?.72f:i>=13 && pace>.05f?.67f:.43f);
                part.localRotation=previous[i];
            }
            lowBulk=MoveTowards(lowBulk,b.Duck && ground && !b.Down?feast*.01f:0,.14f);
            if(ground && !b.Down)
            {
                if(lowBulk>.001f)
                {
                    AdjustCrouch("1",-1);
                    AdjustCrouch("-1",1);
                    var spine=parts["Spine"];
                    spine.rotation=Quaternion.AngleAxis(-10*lowBulk*(1-action),transform.right)*spine.rotation;
                }
                var axis=Vector3.up;
                float flight=0;
                if(skid<0 && tick-landing>=12 && mode<2)
                {
                    float swing=InverseLerp(mode==1?.24f:.29f,.5f,Repeat(phase,.5f));
                    flight=pace*(mode==1?.135f:.036f)*Pow(Sin(PI*swing),2);
                }
                model.position+=axis*(transform.position.y+footHeight+flight-LowestAnkle());
            }
            if(skid>=0)
                model.position+=brakeVelocity.normalized*(Min(.58f,brakeVelocity.magnitude*.05f)*Sin(PI*Pow(skid,.61f)));
            signals.Slide(skid,parts["Foot1"].position,parts["Foot-1"].position,brakeVelocity);
            var treat=parts["Treat"];
            treat.gameObject.SetActive(!b.Arena && slot==Skill.Q && f<.37f);
            treat.position=parts["Meal"].position+Vector3.up*.064f;
            int used=0;
            foreach(var p in b.Shots)
            {
                if(b.Arena || p.Kind!=Skill.Q) continue;
                if(used==burgers.Count) burgers.Add(Instantiate(treat,transform,false));
                var ball=burgers[used++];
                ball.gameObject.SetActive(true);
                ball.position=World(p.Position,p.Y);
                ball.rotation=Quaternion.Euler(tick*13,tick*7,15)*treat.rotation;
                ball.localScale=treat.lossyScale*4.5f;
            }
            for(int n=used;n<burgers.Count;n++) burgers[n].gameObject.SetActive(false);
            var gun=parts["Vintage"];
            // Keep both hands and the receiver together ahead of the expanded hoodie.
            float clearance=feast*.01f*(eating?.25f:1);
            var reach=(transform.forward*(firing || Aiming?.31f:.46f)+transform.up*.045f)*clearance;
            parts["Clavicle1"].position+=reach;
            parts["Clavicle-1"].position+=reach;
            signals.ShotEnd=ShotEnd;
            signals.FlightHead=FlightHead;
            if(ShotEnd.HasValue && (firing || Aiming && f>=1 && !b.Down && !b.Interrupted))
                ElevateWeapon(gun,ShotEnd.Value);
            if(tick==shot)signals.Eject(tick,gun.TransformPoint(portLocal),transform.right,heavy);
            signals.Muzzle=gun.TransformPoint(muzzleLocal);
            signals.Flash=tick-shot<2;
            signals.Heavy=heavy;
            signals.Shield=Shield;
            signals.Capture(b);
            signals.Draw(b,foes,parts["Fist1"],slot==Skill.C && !b.Arena?f:1);
        }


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



