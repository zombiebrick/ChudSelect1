using System;
using UnityEngine;
using static UnityEngine.Mathf;
using B=ChudSelect.Champions.Ben;
using P=ChudSelect.Champions.Broccosloan;
using K=ChudSelect.Champions.Kacper;
using L=ChudSelect.Champions.Crickykaiser;
using V=System.Numerics.Vector2;

namespace ChudSelect.Frontend
{
    // Read-only snapshot consumer. The empty target collections let native rigs play their
    // one-shot cues without ever writing combat results back to the shared battle.
    sealed class BattleActor : IDisposable
    {
        public readonly Transform Body;
        public readonly int Id;
        public bool Present;
        public BattlePlayer State;
        public Vector3 Position;
        public float Damage,HitTime;
        public float Height=>dummy || brick?2.55f:State.Champion=="kaiser"?3.7f:3;
        readonly Transform dummy;
        readonly BattlePlayer trainee;
        Vector3 recoilAxis=Vector3.right;
        readonly Vector3 dummyScale,dummyOrigin;
        readonly Quaternion dummyRest;
        readonly B.BenController ben;
        readonly B.BenView benView;
        internal readonly BenEncore Encore;
        readonly K.KacperController cat;
        readonly P.PickleController pickle;
        CanopyWard ward;
        readonly Camera matchCamera;
        readonly ZombieBrickView brick;
        readonly L.KaiserController king;
        internal readonly L.KaiserView kingView;
        bool faultPending,deflected,autoContact;
        readonly MaceWake wake;
        readonly CrickDivinity divinity;
        readonly MaceArea area;
        readonly MogAura aura;
        readonly CanBurst burst;
        readonly AudioSource anthem,kick;
        int lastFlex,lastCanHits;
        bool wardPending;
        int previousSip=-1;
        float wakeDelta;
        int strikeHits;
        int lastMace=-1;
        int strikeCast=-1;
        public float MaceKick {get;private set;}
        readonly RatCombat rat;
        readonly SkinnedMeshRenderer ratSkin;
        readonly RatActions actions;
#if UNITY_EDITOR
        public float LightWeight=>actions?.LightWeight??0;
        public float InhaleWeight=>actions?.InhaleWeight??0;
#endif
        internal readonly Transform Mouth;
        internal readonly Transform Knife, KnifeHand;
        internal readonly float KnifeAcross;
        internal bool SwordGuard=>pickle && !pickle.State.Transformed && State.EFrame<0;
        internal bool MetalGuard=>kingView || SwordGuard;
        internal Vector3? TitanBrace=>null;
        internal Vector3 GuardPoint(float slide)=>SwordGuard ?
            Vector3.Lerp(pickle.SwordGrip,pickle.BladeTip,.45f+.035f*slide):Body.position+Vector3.up*1.25f;
        readonly RollPose roll;
        readonly RatTail tail;
        readonly SwingMotion swing;
        readonly RatSmoke smoke;
        readonly RatPortrait lightPortrait;
        readonly RatPackHud packet;
        readonly RatHud cigaretteHud;
        public void DrawCigaretteHud(float w,float h,bool guardVisible)
        {
            if(cigaretteHud!=null && State.Hp>0)
            {
                cigaretteHud.DrawArena(State.Rat.N,lightPortrait.Image,w,h,guardVisible);
                cigaretteHud.Reticle(rat,w*CombatHud.Centre,h*CombatHud.Centre,true);
            }
        }
        readonly RatAudio audio;
        readonly RatEffects particles;
        readonly LineRenderer arc,halo;
        readonly Color color;
        readonly bool local;
        int serial,slot,previousHits;
        V walking;
        float collapseHold,yaw,health,life=1,age=2,phase,move,clock;
        Vector3 castPoint,heading;
        bool jump;
        int pending;
        float chargeFlash;
        bool wasReady;
        public float PlateY;
        public bool HasPlate;
        public float SlamKick=>pickle?pickle.SlamKick:0;
        public P.PickleCombat SwordState=>pickle?pickle.State:null;
        readonly MatchParticles matchParticles;
        Vector3 previousSwordRoot;
        internal bool BenAiming;
        readonly BenSpew spew=new BenSpew();
        readonly SharedBattle court;
        public BattleActor(BattlePlayer p,Transform root,Camera camera,Material material,BattlePlayer me,Transform trainingDummy=null,
            MatchParticles effects=null,SharedBattle hunt=null)
        {
            court=hunt;
            matchParticles=effects;
            Id=p.Id;
            matchCamera=camera;
            local=p.Id==me.Id;
            State=p;
            color=p.Team==me.Team?new Color(.18f,1,.73f):new Color(1,.2f,.1f);
            Body=new GameObject(p.Champion+" • "+p.Name).transform;
            Body.SetParent(root,false);
            halo=Line("Team",root,material);
            arc=Line("Cast",root,material);
            arc.enabled=false;
            switch(p.Champion)
            {
                case "dummy":
                    trainee=me;
                    if(!trainingDummy)
                    {
                        var pilot=UnityEngine.Object.FindObjectOfType<TrainingPlayer>(true);
                        if(pilot)trainingDummy=pilot.dummy;
                    }
                    if(!trainingDummy)throw new InvalidOperationException("Practice target missing from RatTraining.");
                    dummy=UnityEngine.Object.Instantiate(trainingDummy,Body,false);
                    dummy.localPosition=Vector3.up*trainingDummy.position.y;
                    dummyScale=dummy.localScale;dummyOrigin=dummy.localPosition;dummyRest=dummy.localRotation;
                    dummy.gameObject.SetActive(true);
                    break;
                case "burger":
                    ben=new B.BenController(Id);
                    benView=Body.gameObject.AddComponent<B.BenView>();
                    Encore=new BenEncore(benView,root,camera,local);
                    break;
                case "zombiebrick":
                    brick=Body.gameObject.AddComponent<ZombieBrickView>();
                    if(local)brick.BindOwner();
                    break;
                case "kaiser":
                    king=new L.KaiserController();
                    kingView=Body.gameObject.AddComponent<L.KaiserView>();
                    kingView.Bind(king);
                    wake=new MaceWake(root,kingView.WakeMaterial);
                    divinity=new CrickDivinity(root);
                    aura=new MogAura(Body,camera);
                    burst=new CanBurst(root);
                    if(local)
                    {
                        anthem=Body.gameObject.AddComponent<AudioSource>();
                        anthem.playOnAwake=false;anthem.clip=Resources.Load<AudioClip>("Kaiser/drop");
                        anthem.volume=.48f;anthem.pitch=1;
                    }
                    kick=Body.gameObject.AddComponent<AudioSource>();
                    kick.playOnAwake=false;kick.clip=Resources.Load<AudioClip>("Kaiser/kick");
                    kick.spatialBlend=local?0:1;kick.minDistance=5;kick.maxDistance=22;
                    kick.volume=local?.64f:.34f;kick.pitch=1;
                    area=new MaceArea(root,kingView.WakeMaterial);
                    matchParticles?.PrepareFault(camera?camera.transform:null);
                    break;
                case "pickle":
                    pickle=Body.gameObject.AddComponent<P.PickleController>();
                    pickle.Hostile=p.Team!=me.Team;
                    ward=new CanopyWard(root,camera,p.Burst,pickle.Hostile,pickle);

                    if(local)Body.gameObject.AddComponent<P.HeartwoodSolo>().Bind(pickle,camera);

                    break;
                case "crab":
                    cat=Body.gameObject.AddComponent<K.KacperController>();
                    break;
                default:
                    var d=Resources.Load<StageDaniel>("StageDaniel");
#if UNITY_EDITOR
                    bool temporary=!d;
                    if(temporary)d=StageDaniel.Collect();
#endif
                    var model=UnityEngine.Object.Instantiate(d.model,Body,false);
                    var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
                    ratSkin=skin;
                    skin.sharedMaterials=d.coat;
                    if(skin.bounds.center.z>0)model.transform.Rotate(0,180,0,Space.World);
                    var animator=model.GetComponentInChildren<Animator>();
                    animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                    actions=new RatActions(animator,d.actions);
                    tail=new RatTail(animator);
                    smoke=new RatSmoke(animator);
                    if(local && p.Champion=="rat")
                    {
                        lightPortrait=new RatPortrait(animator);
                        packet=new RatPackHud(camera);
                        cigaretteHud=new RatHud(packet,null);
                    }
                    var bones=model.GetComponentsInChildren<Transform>(true);
                    Transform Bone(string name)=>Array.Find(bones,t=>t.name==name);
                    Mouth=Bone("SocketMouth");
                    swing=new SwingMotion(Body,bones,Bone("Spine2"),Bone("Spine0"),Bone("Head"),"R","CheeseProp");
                    Knife=Body.Find("CheeseProp • carry");
                    KnifeHand=Bone("SocketPalmR");
                    var braceHand=Bone("SocketPalmL");
                    if(KnifeHand && braceHand)
                        KnifeAcross=Vector3.Dot(braceHand.position-KnifeHand.position,Body.right)<0?-1:1;
                    rat=new RatCombat(new RatTarget{Position=new Vector2(999,999)});
                    audio=new RatAudio(Body,local);
                    particles=new RatEffects(Body,camera);
#if UNITY_EDITOR
                    if(temporary)UnityEngine.Object.Destroy(d);
#endif
                    break;
            }
            serial=p.Cast;
            previousHits=p.Hits;
            health=p.Hp;
            yaw=p.Yaw;
            Position=new Vector3(p.X,p.Y+p.Deck,p.Z);
            previousSwordRoot=Position;
            ClashMotion.Bind(Body,p.Champion);
            if(brick || p.Champion=="rat" || p.Champion=="pickle" || p.Champion=="kaiser" || p.Champion=="burger")roll=new RollPose(Body,p.Champion);
        }

        static LineRenderer Line(string name,Transform root,Material mat)
        {
            var tr=new GameObject(name).transform;
            tr.SetParent(root,false);
            var line=tr.gameObject.AddComponent<LineRenderer>();
            line.positionCount=48;
            line.useWorldSpace=true;
            line.sharedMaterial=mat;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        // Replay only presentation ticks. The host supplies position, HP and accepted phases.
        void SwordPose(V pos,V fwd,int key,bool auto)
        {
            var kit=pickle.State;
            kit.LaneLevel=State.Level;
            kit.ReplayCharge=State.Charges==1;
            if(State.Combo==4)kit.MirrorHeavy(State.SlamTicks);
            var empty=Array.Empty<P.Enemy>();
            kit.Position=pos;
            kit.HealthCap=(int)State.MaxHp;
            kit.Hp=Max(1,CeilToInt(State.Hp));
            var cmd=new P.Command { Move=walking*move,Sprint=State.Speed>12,ThrowRange=State.ThrowRange,
                ThrowPoint=State.SwordPoint,Stunned=State.Stun>0,Aim=fwd,Attack=auto,Jump=jump };
            bool giant=State.Hp>0 && (State.Ritual>0 || State.Return>0 || State.Life>0);
            if(!giant && kit.Transformed)
            {
                // A death may skip the entire shrink sequence.
                int protectedTicks=kit.Ritual+kit.Return;
                for(int i=0;i<protectedTicks;i++)kit.Step(default,empty);
                if(kit.Life>0) { kit.Receive(100000);kit.Hp=Max(1,CeilToInt(State.Hp)); }
            }
            if(giant)
            {
                if(State.Return>0 && kit.Return==0)kit.SyncReturn(State.Return+1);
                if(!kit.Transformed)
                {
                    kit.PrepareCast(1,false);
                    kit.SyncLanding();kit.Cd[3]=0;
                    kit.Step(new P.Command{Cast=P.Button.R},empty);
                }
                // Catch up after delayed packets without restarting the cinematic.
                int Remaining(int ritual,int life,int shrink)=>ritual>0?ritual+P.PickleCombat.LifeTicks+
                    P.PickleCombat.ReturnTicks:life>0?life+P.PickleCombat.ReturnTicks:shrink;
                int gap=Remaining(kit.Ritual,kit.Life,kit.Return)-Remaining(State.Ritual,State.Life,State.Return);
                if(gap<=0 && kit.Return==1)return;
                for(int i=1;i<gap;i++)kit.Step(default,empty);
                cmd.Attack=State.Smash>0 && kit.Smash==0;
                if(State.Leap>0 && kit.Leap==0)cmd.Cast=P.Button.C;
                if(State.Hurl>0 && kit.Hurl==0)cmd.Cast=P.Button.E;
                if(State.Heavy>0 && kit.Heavy==0)cmd.Cast=P.Button.Q;
                cmd.Jump=false;
            }
            else if(State.Grove>0)
            {
                if(!kit.Meditating)kit.SyncLanding();
                kit.Action=P.ActionId.Meditate;
                kit.SyncGrove(State.Grove+1,State.Cd[3]);
                cmd=default;
            }
            else
            {
                if(kit.Meditating)kit.Action=P.ActionId.Idle;
                kit.SyncGrove(0,State.Cd[3]);
                if(key==1 || key==2)kit.PrepareCast(key==1 && !State.Vaulting?Max(1,State.Stage):Max(1,State.NextQ),
                    State.Vaulting,State.Vaulting && State.Pose<=P.PickleCombat.Recovery/60f+.01f);
                if(auto)kit.PrepareSwing(State.VisualStroke,State.FastThird,State.FromLeft,State.Flowing);
                if(key==0)kit.SyncThrow(State.EFrame,State.WaitTicks,State.SwordPoint);
                cmd.Cast=key==1 && !State.Vaulting?P.Button.Q:key==2?P.Button.E:P.Button.None;
                if(State.Hp>0 && State.CatchAge>=0 && !kit.AirCatch)
                {
                    // Rebuild the pull if interpolation already ran past its click window.
                    kit.PrepareCast(Max(1,State.NextQ),false);
                    cmd.Cast=P.Button.E;cmd.Jump=false;
                    kit.Step(cmd,empty);
                    kit.SyncThrow(38,0,State.SwordPoint);
                    cmd.Cast=P.Button.None;cmd.Click=true;
                    kit.Step(cmd,empty);
                    cmd.Click=false;
                    while(kit.AirCatch && kit.CatchAge<State.CatchAge-1)kit.Step(default,empty);
                }
            }
            kit.Position=pos;
            pickle.Step(cmd,empty,authoritative:true,grounded:State.Y<=.002f);
            // Catch the impact even when several simulated frames are presented at once.
            if(kit.Combo==5)
                foreach(var cue in kit.Events)
                    if(cue.Kind==P.ActionId.Blade && cue.Raw==0)
                        matchParticles?.Upheaval(pickle.World(cue.Point,.08),new Vector3(cue.Forward.X,0,cue.Forward.Y));
            kit.Cd[3]=State.Cd[4];
        }

        internal void ConcealPracticeTarget(bool hidden)
        {
            if(hidden && halo)halo.enabled=false;
            if(dummy && dummy.gameObject.activeSelf==hidden)dummy.gameObject.SetActive(!hidden);
        }

        void Pose(float dt)
        {
            if(dummy)
            {
                float pulse=Clamp01(Max(State.Flash/.18f,(HitTime-.44f)/.16f));
                dummy.localScale=Vector3.Scale(dummyScale,new Vector3(1+.065f*pulse,1-.08f*pulse,1));
                float ageHit=.6f-HitTime;
                float recoil=Sin(ageHit*24)*Exp(-9*ageHit)*Clamp01(HitTime*10);
                if(ageHit<=.001f)
                {
                    recoilAxis=Vector3.right;
                    if(trainee.Champion=="kaiser" && trainee.MaceFrame>=0)
                    {
                        float across=trainee.MaceSwing==1?-1:trainee.MaceSwing==2?1:0;
                        var force=Quaternion.Euler(0,trainee.Yaw,0)*new Vector3(across,0,.48f);
                        recoilAxis=Body.InverseTransformDirection(Vector3.Cross(force.normalized,Vector3.up));
                    }
                }
                var rock=Quaternion.AngleAxis(-24*recoil,recoilAxis);
                dummy.localRotation=rock*dummyRest;
                dummy.localPosition=rock*dummyOrigin;
                return;
            }
            var pos=new V(Position.x,Position.z);
            var fwd=new V(Body.forward.x,Body.forward.z);
            clock+=dt;
            // Distribute visible travel over every pending pose tick. Sampling
            // the whole displacement on the first tick spikes speed and can
            // trip the teleport guard, then leave the legs stationary.
            int remaining=FloorToInt(clock*60);
            if((pickle || ben!=null) && (previousSwordRoot-Position).sqrMagnitude>36)previousSwordRoot=Position;
            while(clock>=1f/60)
            {
                clock-=1f/60;
                bool auto=pending==5;
                int key=auto?0:pending;
                pending=0;
                if(ben!=null)
                {
                    previousSwordRoot=Vector3.Lerp(previousSwordRoot,Position,1f/Max(1,remaining--));
                    benView.Aiming=BenAiming;
                    benView.Deck=State.Deck;
                    ben.Spewing=State.Spewing;
                    ben.Missile=State.Missile;ben.BlueBolt=State.BlueBolt;ben.InFlight=State.InFlight;
                    benView.FlightHead=new Vector3(State.ShotPoint.X,State.ShotHeight,State.ShotPoint.Y);
                    benView.ShotEnd=State.Skill==5
                        ?new Vector3(State.ShotPoint.X,State.ShotHeight,State.ShotPoint.Y)
                        :BenAiming?matchCamera.transform.position+matchCamera.transform.forward*26:(Vector3?)null;
                    benView.Shield=State.Shield;
                    ben.Mirror(new V(previousSwordRoot.x,previousSwordRoot.z),fwd,State.Y,State.Crouching,State.Speed,State.GlideTicks,State.Buff,
                        State.Combo,State.ChudTicks,State.Hp<=0,State.RollTicks>0 || State.GuardTicks>0 || State.Stun>0,
                        (B.Skill)key,auto);
                    benView.Present(ben,Array.Empty<B.BenTarget>());
                }
                else if(pickle)
                {
                    previousSwordRoot=Vector3.Lerp(previousSwordRoot,Position,1f/Max(1,remaining--));
                    Body.position=previousSwordRoot;
                    SwordPose(new V(previousSwordRoot.x,previousSwordRoot.z),fwd,key,auto);
                }
                else if(cat)
                {
                    cat.Combat.Position=pos;
                    cat.Step(new K.Command { Aim=fwd,Attack=auto,Cast=(K.Cast)key,Distance=7,Jump=jump });
                }
                else if(king!=null)
                {
                    king.Position=pos;
                    king.Disabled=State.Stun>0;
                    // The shared host owns both mace clocks. Never start a second
                    // local swing or a second dash from the presentation simulator.
                    auto=false;
                    key=0;
                    king.Rooted=State.RootTicks>0;
                    king.Step(new L.Command { Aim=fwd,Attack=auto,Cast=(L.Spell)key,Distance=7,Jump=jump,Duck=State.Crouching },Array.Empty<L.Enemy>());
                    king.Position=pos;
                    king.Height=State.Y;
                }
                else
                {
                    rat.Position=new Vector2(pos.X,pos.Y);
                    rat.Facing=key==1 ? new Vector2(heading.x,heading.z)
                        : State.ChompWindup ? new Vector2(Sin(State.Yaw*Deg2Rad),Cos(State.Yaw*Deg2Rad))
                        : new Vector2(fwd.X,fwd.Y);
                    rat.SampleMelee(auto,key==1,State.RollTicks>0 || key>=2,State.ChompWindup);
                    if(key==1)rat.ShowBite(State.ChompWindup,State.ChompContact,SharedBattle.ChompRange);
                }
                jump=false;
            }
            if(king!=null)
            {
                // Every rendered frame owns its interpolated root. Fixed simulation
                // steps may be skipped or doubled at different display rates.
                king.Position=pos;
                king.Height=State.Y;
                king.Facing=fwd;
                king.Duck=State.Crouching;
                king.Sprinting=!king.Duck && State.Speed>6.4f;
            }
            if(rat==null)return;
            rat.CopyPose(State.Rat);
            var n=rat.N;
            bool hidden=rat.Dig>0;
            ratSkin.enabled=!hidden;
            rat.Height=Position.y;
            actions.Sample(dt,move,rat);
            swing.Sample(dt,rat.SwingIndex,1-rat.Whip/rat.Period,rat.Whip>0,rat.Attack>0 || rat.Invincible || rat.AirDive || rat.Erupt>0 || n.Channel+n.Drag>0 || n.Exhale>.65f,hidden,rat.Lit,3.4f);
            tail.Simulate(dt,yaw*Deg2Rad);
            smoke.Show(n.Drag,n.Exhale,hidden?0:n.Nicotine,hidden?0:n.Rush,n.Channel,n.Pack,hidden || State.RollTicks>0,swing.Grip);
            packet?.Sample(n);
            lightPortrait?.Sample(n,smoke);
            rat.Q=State.Cd[1];
            if(rat.BitePending>0)rat.ShowBite(State.ChompWindup,State.Skill==1?State.ChompContact:0,SharedBattle.ChompRange);
            particles.Show(rat,local,State.ClashTicks>0,SharedBattle.ChompRange,State.Deck);
            audio.Show(rat,move,actions.Stride);
        }

        public void Sample(BattlePlayer p,float dt)
        {
            State=p;
            roll?.Restore();
            ClashMotion.Restore(Body);
            Present=true;
            if(pickle && p.Hits>previousHits && p.Skill==5 && pickle.State.QFrame<0)pickle.ConfirmHit();
            previousHits=p.Hits;
            phase+=dt;
            age+=dt;
            HitTime=Max(0,HitTime-dt);
            if(p.Hp<health) { Damage=health-p.Hp; HitTime=.6f; }
            bool healthWasPositive=health>0;
            bool alive=p.Hp>0;
            bool respawn=health<=0&&alive;
            if(p.RollTicks>0)
            {
                pending=slot=0;
                if(pickle && pickle.State.Action!=P.ActionId.Idle)pickle.State.CancelForGuard();
            }
            health=p.Hp;
            Vector3 destination=new Vector3(p.X,p.Y+p.Deck,p.Z);
            if(respawn||(Position-destination).sqrMagnitude>36)
            {
                Position=destination;
                HasPlate=false;
                tail?.Reset();
            }
            jump|=p.Y>.15f&&Position.y<.15f && !p.Airborne;
            bool frozen=pickle && alive && p.Stun>0 && !p.Protected;
            var travel=destination-Position;
            walking=new V(travel.x,travel.z);
            if(walking.LengthSquared()>.0001f)walking=V.Normalize(walking);
            Position=Vector3.Lerp(Position,destination,1-Exp(-(local?29:18)*dt));
            yaw=p.Gunner && (p.Skill==5 || p.Spewing || BenAiming) || p.ChompWindup || rat!=null && serial!=p.Cast && p.Skill==1?p.Yaw:LerpAngle(yaw,p.Yaw,1-Exp(-24*dt));
            move=MoveTowards(move,Clamp01(p.Speed/8),dt*7);
            if(brick)collapseHold=alive?0:healthWasPositive?.76f:Max(0,collapseHold-dt);
            life=MoveTowards(life,alive || p.TabDown>0 || collapseHold>0?1:0,dt*(king!=null && !alive?.83f:3.8f));
            if(serial!=p.Cast)
            {
                serial=p.Cast;
                slot=p.Skill;
                pending=slot;
                age=0;
                castPoint=Position;
                heading=Quaternion.Euler(0,p.Yaw,0)*Vector3.forward;
                if(alive && slot>0 && !brick && rat==null && !(ben!=null && (slot==5 || slot==1)) && !(kingView && (slot==1 || slot==2 || slot==3 || slot==5)))matchParticles?.Cast(p.Champion,slot,destination,heading);
            }
            if(!alive)
            {
                age=1;
                pending=0;
                jump=false;
            }
            if(king!=null)king.Health=Max(0,p.Hp);
            var rot=Quaternion.Euler(king!=null?0:(1-life)*-73,yaw,0);
            Body.gameObject.SetActive(life>0);
            Body.SetPositionAndRotation(Position,rot);
            Body.localScale=Vector3.one*Max(.01f,king!=null && !alive?SmoothStep(0,1,life*6):life);
            if(life>0)
            {
                if(pickle)
                {
                    pickle.BlockBeat=-1;
                    pickle.BlockWeight=0;
                }
                if(kingView)MacePose(p,dt);
                if(brick)brick.Present(p,dt);
                else if(!frozen)Pose(dt);
                if(benView)benView.BodyShape(p.Fullness,p.Hp/Max(1,p.MaxHp),dt);
                Body.SetPositionAndRotation(Position,rot);
                if(benView)spew.Tick(Body,p,dt);
            }
            // Only allocate a victim's foliage on an actual Rootbreaker launch.
            if(ward==null && p.Airborne && p.BriarLaunch)
                ward=new CanopyWard(Body.parent,matchCamera,p.Burst,false);
            ward?.Sample(p,Position,dt);
            Encore?.Sample(p,court,dt);
            DrawFx();
        }

        // IronWarden samples in LateUpdate, after BattleActor.Sample. Apply the
        // tuck after the authored gait and before weapon effects.
        internal void FinishRoll()
        {
            roll?.Apply(State);
            if(kingView)
            {
                wake.Sample(State,kingView.ImpactPoint,kingView.Shaft,wakeDelta);
                aura.Sample(State,kingView.ImpactPoint,kingView.Shaft,wakeDelta);
                divinity.Sample(State,kingView.ImpactPoint,kingView.Shaft.normalized,wakeDelta);
                burst.Sample(kingView.ImpactPoint,State.Hp>0?State.CanHits:0,State.CanAge/60f,matchCamera);
                if(wardPending){wardPending=false;matchParticles?.Ward(Position);}
                if(autoContact)
                {
                    autoContact=false;
                    matchParticles?.MaceHit(kingView.ImpactPoint,kingView.Shaft,State.MaceSwing);
                }
            }
            if(!faultPending)return;
            faultPending=false;
            var point=kingView.ImpactPoint;
            point.y=0;
            matchParticles?.Fault(point,State.Yaw,Position);
        }

        void Drop(BattlePlayer p)
        {
            bool active=p.Divine && p.Hp>0;
            float rise=active?Clamp01(1-p.FlexTicks/60f):-1;
            kingView.CanState(rise,p.CanHits,p.CanAge/60f);
            if(anthem && anthem.clip)
            {
                float elapsed=SharedBattle.DropSeconds(p);
                if(!active || p.FlexTicks<=0)
                {
                    if(anthem.isPlaying)anthem.Stop();
                }
                else if(p.FlexTicks>lastFlex && elapsed<anthem.clip.length)
                {
                    anthem.time=elapsed;anthem.Play();
#if UNITY_EDITOR
                    L.KaiserView.ReviewCue?.Invoke("drop",anthem.volume,1);
#endif
                }
                else if(anthem.isPlaying && elapsed<anthem.clip.length && Abs(anthem.time-elapsed)>.10f)
                    anthem.time=elapsed;
            }
            if(active && p.CanHits>lastCanHits && p.CanAge<10 && kick.clip)
            {
                kick.Play();
#if UNITY_EDITOR
                L.KaiserView.ReviewCue?.Invoke("kick",kick.volume,1);
#endif
            }
            lastFlex=p.FlexTicks;lastCanHits=p.CanHits;
        }

        void MacePose(BattlePlayer p,float dt)
        {
            kingView.Ground=p.Deck;
            kingView.MatchPosition=Position;
            wakeDelta=dt;
            int frame=p.Hp>0?p.MaceFrame:-1;
            bool slam=p.MaceSwing==0;
            int contact=p.MaceContact;
            kingView.GuardFacing=(p.GuardTicks>0 || p.MaceFrame>=0)?p.Yaw:(float?)null;
            // Hold the descending mace above the caught blade. Once the pair
            // separate, blend out to locomotion without completing a floor hit.
            bool caught=p.ClashTicks>0 && !p.Defending;
            if(frame<0 || frame<contact || strikeCast!=p.Cast)deflected=false;
            if(caught)deflected=true;
            int pose=p.GuardTicks>0 || p.Defending || deflected && !caught?-1:frame;
            if(caught && slam)pose=61;
            if(caught && p.ClashTicks<=SharedBattle.ClashDuration*.3f)pose=-1;
            if((p.SipFrame>=SharedBattle.WardContact || previousSip>=0 && !p.Sipping && frame>=0 && !slam) && previousSip<SharedBattle.WardContact && p.Hp>0)
            {
                wardPending=true;MaceKick=.56f;
            }
            previousSip=p.SipFrame;
            kingView.MogState(p.Sipping && p.Hp>0?p.SipFrame/(float)SharedBattle.WardEnd:-1,
                p.FlexTicks>SharedBattle.FlexDuration-90 && p.Hp>0?SharedBattle.DropSeconds(p)/1.5f:-1,
                p.Divine && p.Hp>0,p.DivineStrike,p.Charging);
            Drop(p);
            if(strikeCast!=p.Cast){strikeCast=p.Cast;lastMace=-1;strikeHits=p.Hits;}
            kingView.SetStrike(p.MaceSwing,pose,caught,p.Hits>strikeHits,p.SecondPair);
            MaceKick=Max(0,MaceKick-dt*3.6f);
            if(!deflected && frame>=contact && lastMace<contact && p.ClashTicks==0 && frame<=contact+5)
            {
                if(slam)
                {
                    faultPending=true;
                    MaceKick=.65f;
                }
                else if(p.MaceSwing!=3)
                {
                    autoContact=p.Hits>strikeHits;
                    if(autoContact)MaceKick=.27f;
                }
            }
            lastMace=frame;
        }

        void Footprint(float radius)
        {
            float deck=court==null?0:State.Deck;
            bool contour=court!=null && !State.RidingTine && Abs(court.ScarHeight(Position.x,Position.z)-deck)<.4f;
            for(int i=0;i<48;i++)
            {
                float a=i*2*PI/47;
                float x=Position.x+Cos(a)*radius,z=Position.z+Sin(a)*radius;
                float y=contour?Clamp(court.ScarHeight(x,z),deck-.72f,deck+.72f):deck;
                halo.SetPosition(i,new Vector3(x,y+.09f,z));
            }
        }

        void DrawFx()
        {
            halo.enabled=State.ClashTicks==0 && life>0 && !(pickle && State.Canopy>0);
            bool shielded=State.Shield+State.Bark>0;
            bool rolling=State.RollTicks>0;
            halo.widthMultiplier=(rolling?.070f:shielded?.11f:.046f)*life;
            halo.startColor=halo.endColor=HitTime>.49f?Color.white:rolling?new Color(.5f,.91f,1):State.Burn>0?new Color(1,.42f,.03f):color;
            float size=shielded?1.4f:1.02f;
            float t=Clamp01(age/(slot==5?.24f:.46f));
            if(pickle && local)
            {
                bool ready=State.Cd[1]<=0 && State.EFrame<0 && State.CatchAge<0 &&
                    State.Stage==0 && State.Grove==0 && !State.Protected && State.Life==0 &&
                    State.Hp>0 && State.Stun<=0 && !State.Vaulting;
                if(ready && !wasReady)chargeFlash=phase;
                wasReady=ready;
                float glow=.38f+.09f*Sin(phase*4)+.87f*Exp(-5*(phase-chargeFlash));
                bool charged=State.Charges==2 && State.Stage==0 && State.Life==0 && !State.Protected && State.Stun<=0 && State.EFrame<0;
                pickle.ReadyBlade(charged?glow+.49f:ready?glow:0);
            }
            area?.Sample(State,color);
            if(halo.enabled)Footprint(size);
            if(kingView && State.MaceFrame>=0)
            {
                arc.enabled=false;
                return;
            }
            arc.enabled=!brick && State.ClashTicks==0 && !pickle && rat==null && ben==null && t<1 && slot>0 && !(kingView && (slot==1 || slot==2 || slot==3 || slot==5));
            if(arc.enabled)
            {
                arc.widthMultiplier=.055f*(1-t);
                arc.startColor=arc.endColor=color;
            }
            if(!arc.enabled)return;
            for(int j=0;j<48;j++)
            {
                float f=j/47f;
                bool sweep=slot==1||slot==5;
                float a=sweep?Lerp(-67,67,f)+38*(t-.5f):f*360;
                float reach=sweep?Lerp(1.3f,4.6f,t):Lerp(.6f,slot==4?6.4f:3.8f,t);
                var p=castPoint+Quaternion.Euler(0,a,0)*heading*reach;
                p.y+=sweep?1+(f-.5f)*1.5f:.15f+.18f*Sin(f*PI*6+t*5);
                arc.SetPosition(j,p);
            }
        }

        public void Dispose()
        {
            roll?.Restore();
            wake?.Dispose();area?.Dispose();divinity?.Dispose();aura?.Dispose();burst?.Dispose();
            ClashMotion.Release(Body);
            ward?.Dispose();
            Encore?.Dispose();
            lightPortrait?.Dispose();packet?.Dispose();
            actions?.Dispose(); tail?.Disable(); smoke?.Dispose(); swing?.Dispose();
            audio?.Dispose(); particles?.Dispose();
            if(Body)UnityEngine.Object.Destroy(Body.gameObject);
            if(halo)UnityEngine.Object.Destroy(halo.gameObject);
            if(arc)UnityEngine.Object.Destroy(arc.gameObject);
        }
    }
}
