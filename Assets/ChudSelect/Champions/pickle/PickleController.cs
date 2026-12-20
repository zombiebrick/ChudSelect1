using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using V=System.Numerics.Vector2;

namespace ChudSelect.Champions.Broccosloan
{
    // Attach to an empty, unscaled object at spawn. The host owns the clock.
    public sealed class PickleController : MonoBehaviour
    {
        public PickleCombat State { get; private set; }=new PickleCombat();
        public Vector3 Origin { get; private set; }
        public Vector3 World(V p,double h=0) => Origin+new Vector3(p.X,(float)h,p.Y);
        BriarRig rig;
        BriarEffects fx;
        StoneCut cut;
        public int StoneContacts=>cut?.Strikes??0;
        Stillgrove grove;
        public void ReadyBlade(float power)=>rig.Illuminate(State,power);
        public Vector3 BladeTip=>rig.Tip;
#if UNITY_EDITOR
        public Vector3 TestAnkle=>rig.TestAnkle;
#endif
        public bool TryBranchTip(int seed,out Vector3 point)=>rig.TryTip(seed,out point);
        public float BladeEdgeDown=>rig.EdgeDown;
        internal float BlockBeat { set=>rig.BlockBeat=value; }
        internal float BlockWeight { set=>rig.BlockWeight=value; }
        public Vector3 SwordGrip=>rig.Hilt;
        internal Vector3 WardAnchor=>rig.WardAnchor;
        public Vector3 ThrowHand=>rig.Hand;
        internal Heartwood Warden=>rig.Warden;
        internal Vector3 HurlHand=>rig.HurlHand;
        internal Texture GrainMap=>rig.GrainMap;
        public void ConfirmHit()=>fx?.Hit();
        public int LeafContacts=>rig.LeafContacts;
        public float Holster=>rig.Holster;
        public bool Dragging=>!State.Transformed && !rig.Pulling && Holster<.05f && motion>.05f && State.Height<.025 && State.Action==ActionId.Idle;
        HeartwoodSolo local;
        public BriarSpring Growth {get;private set;}
        ChampionStatuses markers;
        Enemy marked;
        float stride,motion,speed;
        Vector3 previous;
        bool havePosition;
        public bool Hostile {get;set;}
        public float SlamKick
        {
            get
            {
                if(cut!=null && cut.Recoil>0)return cut.Recoil;
                if(State.Life>0)
                {
                    if(State.Hurl>0 && State.Hurl<=PickleCombat.HurlImpact)return State.Hurl*.027f;
                    if(State.Heavy>0 && State.Heavy<=28)return Max(0,.38f-(28-State.Heavy)/60f);
                    if(State.Smash>0 && State.Smash<=22)return Max(0,.19f-(22-State.Smash)/60f);
                    if(State.Leap==0 && State.LeapCd>=270)return Max(0,.24f-(285-State.LeapCd)/60f);
                    return 0;
                }
                int f=State.QFrame;
                if(State.Vaulting)return f<PickleCombat.CatchHit?0:Max(0,.16f-(f-PickleCombat.CatchHit)/60f);
                return 0;
            }
        }

        void Awake()
        {
            Origin=transform.position;
            State.Forward=new V(transform.forward.x,transform.forward.z);
            rig=new BriarRig(transform);
            Growth=gameObject.AddComponent<BriarSpring>();
            fx=new BriarEffects(this);
            rig.Pose(State,0,0,false);
        }

        public void BindTarget(Enemy target,Transform anchor,Camera camera=null)
        {
            if(anchor && !Hostile && !local)
            {
                local=gameObject.AddComponent<HeartwoodSolo>();
                local.Bind(this,camera);
            }
            markers?.Dispose();
            marked=target;
            markers=anchor && target!=null ? new ChampionStatuses(transform,anchor) : null;
        }

        public void Step(Command command,IReadOnlyList<Enemy> targets,bool authoritative=false,bool grounded=false)
        {
            Vector3 before=transform.position;
            State.Step(command,targets);
            if(authoritative)
            {
                State.Position=new V(before.x,before.z);
                // A damped root can remain millimetres above the floor for the
                // entire interval between jumps. Reset flight on host landing.
                State.Height=grounded?0:before.y;
            }
            else
            {
                transform.position=World(State.Position,State.Height);
                var face=Quaternion.LookRotation(new Vector3(State.Forward.X,0,State.Forward.Y));
                // Turn the visible root over the windup, even on a full reversal.
                // Finish before contact for very late casts during a fall.
                bool airborneCut=State.Height>.002 && State.Action==ActionId.Blade;
                transform.rotation=(State.Stage>0 || airborneCut) && State.Wind>0
                    ?Quaternion.RotateTowards(transform.rotation,face,
                        Mathf.Max(airborneCut?12:22.5f,180f/Mathf.Max(1,(float)(State.Wind/PickleCombat.Dt))))
                    :face;
            }
            Vector3 delta=transform.position-(havePosition?previous:before);
            havePosition=true;
            previous=transform.position;
            delta.y=0;
            float distance=delta.magnitude;
            if(distance>1.1f)
            {
                distance=speed=motion=0;
                delta=Vector3.zero;
                if(State.EFrame<38 || State.EFrame>52)rig.ResetTravel();
            }
            // Use actual displacement so diagonal input, slows and network interpolation
            // produce the same cadence. Shared playback may run several ticks per snapshot.
            speed=Lerp(speed,Min(17,distance*60),.23f);
            float period=Lerp(2.05f,3.28f,InverseLerp(3.35f,6.2f,speed));
            period=Lerp(period,5.12f,InverseLerp(6.2f,14.52f,speed));
            if(State.Life>0)period=5.6f;
            stride=Repeat(stride+distance*(2*PI/period),2*PI);
            motion=Lerp(motion,SmoothStep(0,1,InverseLerp(.12f,4.35f,speed)),.29f);
            if(motion<.002f)motion=0;
            // Pause just the contact pose. Motion and simulation keep ticking.
            if(cut==null || !cut.HoldPose)rig.Pose(State,stride,motion,State.Duck,State.Sprinting,new Vector2(delta.x,delta.z),period);
            rig.Illuminate(State);
            cut??=new StoneCut(this);
            cut.Step();
            fx.Footfalls(State,stride,speed,grounded || State.Height<.025);
            fx.Tick(State);
            if(State.Meditating && grove==null)grove=new Stillgrove(transform,Growth);
            grove?.Tick(State,rig.Hilt,rig.Tip);
            if(markers==null) return;
            markers.Target.Clear();
            markers.Target.Add(ChampionStatuses.Kind.Air,(float)marked.Air,(float)marked.AirMax);
            markers.Target.Add(ChampionStatuses.Kind.Slow,(float)marked.Slow,marked.SlowBy>.3 ? 1.5f : .45f);
            markers.RenderBodies(false);
        }

        public void DrawMarkers(Camera camera,float scale=1) => markers?.DrawMarkers(camera,scale);

        void LateUpdate()=>cut?.Draw();

        void OnDestroy()
        {
            cut?.Dispose();
            markers?.Dispose();
            rig?.Dispose();
            fx?.Dispose();
            grove?.Dispose();
        }
    }
}

