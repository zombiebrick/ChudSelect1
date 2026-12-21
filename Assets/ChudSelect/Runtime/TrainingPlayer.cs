using UnityEngine;
using static ChudSelect.RatCombat;

namespace ChudSelect
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class TrainingPlayer : MonoBehaviour
    {
        public Animator model;
        public Camera view;
        public Transform dummy;
        public AnimationClip[] clips;
        public RatCombat Kit { get; private set; }
        public int Hits => Kit.Hits;
        [System.NonSerialized] public int TargetMaxHp=1670;
        [System.NonSerialized] public float LookSensitivity=1;
        [System.NonSerialized] public bool CameraShake=true;
        public const float DefaultZoom = 8.55f;

#if UNITY_EDITOR
        [System.NonSerialized] public bool testMode, testCrouch, testJump, testAttack, testConfirm, testSprint;
        [System.NonSerialized] public Skill testCast;
        [System.NonSerialized] public Vector2 testMove;
        [System.NonSerialized] public float testYaw;
#endif
        CharacterController motor;
        Frontend.RollPose roll;
        readonly Frontend.BattlePlayer dodge=new Frontend.BattlePlayer{Hp=1,Champion="rat"};
        bool rollPressed;
        float normalHeight,normalRadius,stance;
        Vector3 normalCenter;
        bool lowCapsule,previousCrouch;
        void SetCapsule(bool low)
        {
            if(low==lowCapsule) return;
            lowCapsule=low;
            float height=low?normalHeight*.65f:normalHeight;
            if(low) motor.radius=Mathf.Min(normalRadius,height*.49f);
            motor.height=height;
            if(!low) motor.radius=normalRadius;
            motor.center=normalCenter+Vector3.up*((height-normalHeight)*.5f);
        }
        RatActions actions;
        RatTail tail;
        RatSmoke smoke;
        SwingMotion swing;
        ChampionStatuses statuses;
        Transform torso;
        public int SwingDirection=>swing.Direction;
        public bool friendly=true;
        RatHud hud;
        RatPackHud packHud;
        RatPortrait portrait;
        RatEffects effects;
        RatAudio sound;
        Vector3 spawn, dummyScale, dummyOrigin;
        bool movingDummy;
        float patrol;
        float yaw,pitch,zoom,accumulator,run;
        float channelShot;
        [Header("Free-look camera")]
        public ChampionOrbit.Settings cameraSettings=new ChampionOrbit.Settings();
        readonly ChampionOrbit.FreeLook freeLook=new ChampionOrbit.FreeLook();
        readonly DanielOrbit orbit=new DanielOrbit();
        internal float OrbitYaw=>yaw;
        internal bool HoldingImpact=>orbit.Holding;
        InputFrame input;
        SkinnedMeshRenderer skin;

        void OnEnable()
        {
            motor=GetComponent<CharacterController>();
            normalHeight=motor.height;
            normalRadius=motor.radius;
            normalCenter=motor.center;
            spawn=transform.position;
            dummyScale=dummy.localScale;
            dummyOrigin=dummy.position;
            skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
            roll=new Frontend.RollPose(model.transform,"rat");
            tail=new RatTail(model);
            actions=new RatActions(model,clips);
            smoke=new RatSmoke(model);
            portrait=new RatPortrait(model);
            var bones=model.GetComponentsInChildren<Transform>(true);
            Transform Bone(string id)=>System.Array.Find(bones,t=>t.name==id);
            torso=Bone("Body");
            swing=new SwingMotion(transform,bones,Bone("Spine2"),Bone("Spine0"),Bone("Head"),"R","CheeseProp");
            statuses=new ChampionStatuses(transform,dummy);
            effects=new RatEffects(transform,view);
            packHud=new RatPackHud(view);
            sound=new RatAudio(transform);
            hud=new RatHud(packHud,statuses);
            ResetTraining();
        }

        void OnDisable()
        {
            roll?.Restore();
            if(motor) SetCapsule(false);
            swing?.Dispose();
            statuses?.Dispose();
            packHud?.Dispose();
            actions?.Dispose();
            smoke?.Dispose();
            portrait?.Dispose();
            effects?.Dispose();
            sound?.Dispose();
            tail?.Disable();
            if (skin) skin.enabled=true;
            if (dummy) { dummy.localScale=dummyScale; dummy.position=dummyOrigin; }
            ReleaseCursor();
        }

        static void ReleaseCursor()
        {
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }

        public void ResetTraining()
        {
            roll?.Restore();
            dodge.RollTicks=dodge.RollCooldown=0;
            rollPressed=false;
            tail.Reset();
            swing.Reset();
            SetCapsule(false);
            previousCrouch=false;
            stance=0;
            motor.enabled=false;
            transform.SetPositionAndRotation(spawn,Quaternion.identity);
            motor.enabled=true;
            Kit=new RatCombat(new RatTarget { Position=Flat(dummyOrigin) }) { Position=Flat(spawn) };
            input=default;
            yaw=accumulator=run=channelShot=0;
            orbit.Reset();
            movingDummy=false;
            patrol=0;
            pitch=21;
            zoom=DefaultZoom;
            freeLook.Reset(yaw,pitch,zoom);
            dummy.localScale=dummyScale;
            dummy.position=dummyOrigin;
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x,v.z);
        static int Key(KeyCode k) => Input.GetKey(k)?1:0;

        void ReadInput()
        {
            Vector2 move;
            Skill cast;
#if UNITY_EDITOR
            if(testMode)
            {
                input.Crouch=testCrouch;
                move=testMove;
                cast=testCast;
                testCast=Skill.None;
                input.Attack=testAttack;
                input.Sprint=testSprint;
                input.Jump|=testJump;
                input.Confirm|=testConfirm;
                testConfirm=false;
                yaw=testYaw;
            }
            else
#endif
            {
                if(Frontend.FrontPrefs.MenuOpen)
                {
                    ReleaseCursor();
                    input=default;
                    input.Forward=Flat(Quaternion.Euler(0,yaw,0)*Vector3.forward);
                    previousCrouch=false;
                    return;
                }
                if(Input.GetKeyDown(KeyCode.M)) movingDummy=!movingDummy;
                if(Input.GetKeyDown(KeyCode.T)) ResetTraining();
                if(Input.GetKeyDown(KeyCode.Escape)) ReleaseCursor();
                bool click=Input.GetMouseButtonDown(0);
                if(click || Input.GetMouseButtonDown(1))
                {
                    Cursor.lockState=CursorLockMode.Locked;
                    Cursor.visible=false;
                }
                freeLook.Sample(LookSensitivity*cameraSettings.lookSensitivity,12,Time.unscaledDeltaTime);
                freeLook.ApplyLook(ref yaw,ref pitch);
                move=new Vector2(Key(KeyCode.D)-Key(KeyCode.A),Key(KeyCode.W)-Key(KeyCode.S));
                input.Crouch=Input.GetKey(KeyCode.X) || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                input.Jump|=Input.GetKeyDown(KeyCode.Space);
                input.Attack=Input.GetMouseButton(0);
                rollPressed|=Input.GetKeyDown(KeyCode.F);
                input.Sprint=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
                input.Confirm|=click && Kit.N.Drag>0;
                cast=Input.GetKeyDown(KeyCode.Q)?Skill.Chomp:Input.GetKeyDown(KeyCode.E)?Skill.Dive:
                    Input.GetKeyDown(KeyCode.C)?Skill.Light:Input.GetKeyDown(KeyCode.R)?Skill.Rush:Skill.None;
            }
            input.CrouchPressed|=input.Crouch && !previousCrouch;
            previousCrouch=input.Crouch;
            if(cast!=Skill.None) input.Cast=cast;
            var facing=Quaternion.Euler(0,yaw,0);
            if(cast!=Skill.None || input.Cast!=Skill.Chomp)input.Forward=Flat(facing*Vector3.forward);
            input.Move=Vector2.ClampMagnitude(Flat(facing*new Vector3(move.x,0,move.y)),1);
        }

        void StepDuel()
        {
            if(dodge.RollTicks>0)dodge.RollTicks--;
            if(dodge.RollCooldown>0)dodge.RollCooldown--;
            if(rollPressed && dodge.RollCooldown==0 && Kit.BeginRoll())
            {
                var direction=input.Move.sqrMagnitude>.0064f?input.Move.normalized:input.Forward;
                dodge.RollX=direction.x;
                dodge.RollZ=direction.y;
                dodge.RollTicks=Frontend.SharedBattle.RollDuration;
                dodge.RollCooldown=Frontend.SharedBattle.RollRecharge;
            }
            rollPressed=false;
            if(dodge.RollTicks<=0){Kit.Step(input);return;}
            var directionHeld=new Vector2(dodge.RollX,dodge.RollZ);
            float delta=Frontend.SharedBattle.RollDelta(Frontend.SharedBattle.RollDuration-dodge.RollTicks);
            float weight=input.Move.sqrMagnitude>.0001f?Frontend.SharedBattle.RollRunWeight(dodge.RollTicks):0;
            if(weight==0){Kit.RollStep(directionHeld,delta);return;}
            var origin=Kit.Position;
            Kit.Step(new InputFrame{Move=input.Move,Forward=input.Forward,Sprint=input.Sprint});
            Kit.Position=Vector2.Lerp(Vector2.ClampMagnitude(origin+directionHeld*delta,Kit.Boundary),Kit.Position,weight);
        }

        void Update()
        {
            roll.Restore();
            ReadInput();
            float dt=Time.deltaTime;
            // Pause only this local duel. Keep orbit input and queued button edges live.
            dt=orbit.Advance(dt);
            if(orbit.Holding) return;
            accumulator+=dt;
            var target=Kit.Targets[0];
            while(accumulator>=Dt)
            {
                accumulator-=Dt;
                if(movingDummy && target.CanAct)
                {
                    patrol+=Dt;
                    target.Position=Flat(dummyOrigin)+Vector2.up*(Mathf.PingPong(patrol*5+3,6)-3);
                }
                int hits=Kit.Hits;
                target.Step();
                StepDuel();
                input.Cast=Skill.None;
                input.Confirm=input.Jump=input.CrouchPressed=false;
                SetCapsule(Kit.Crouching || dodge.RollTicks>0);
                var destination=new Vector3(Kit.Position.x,spawn.y+Kit.Height,Kit.Position.y);
                motor.Move(destination-transform.position);
                Kit.Position=Flat(transform.position);
                if(Kit.Hits>hits && Kit.LastSkill=="Chomp")
                {
                    orbit.Contact(Kit.ChompStacks);
                    accumulator=0;
                    break;
                }
            }
            // Attack aim is always camera-relative. Walking turns the model toward travel.
            transform.rotation=Quaternion.Euler(0,orbit.FaceYaw(transform.eulerAngles.y,Kit,input.Move,dt),0);
            stance=Mathf.Lerp(stance,Kit.Crouching?1:0,1-Mathf.Exp(-dt*16));
            float pulse=Mathf.Clamp01((Kit.Feedback-.29f)*6);
            if(target.Stun>0) pulse=Mathf.Max(pulse,Mathf.Clamp01((target.Stun-.59f)*5));
            dummy.localScale=Vector3.Scale(dummyScale,new Vector3(1+pulse*.09f,1-pulse*.13f,1));
            dummy.position=new Vector3(target.Position.x,dummyOrigin.y,target.Position.y)+Vector3.up*(target.Height-(target.Bury>0?1:target.Alive?0:3));
            skin.enabled=Kit.Dig<=0;
            run=Mathf.MoveTowards(run,input.Move.magnitude,dt*7);
            actions.Sample(dt,run,Kit);
        }

        void LateUpdate()
        {
            var n=Kit.N;
            if(!orbit.Holding) SamplePose(n);
            FrameView(n);
            if(!orbit.Holding)
            {
                effects.Show(Kit,friendly);
                statuses.Sample(Kit);
                roll.Apply(dodge);
            }
        }

        void SamplePose(RatNicotine n)
        {
            float plunge=Kit.Plunge>0?1-Kit.Plunge/.45f:0;
            if(Kit.Plunge>0)
            {
                float t=Kit.RunningDive?plunge:Mathf.Clamp01((plunge-.08f)/.92f);
                float height=.95f*Mathf.Sin(Mathf.PI*Mathf.Pow(t,.74f))-.50f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.67f,1,plunge));
                torso.position+=Vector3.up*(height-Kit.Height);
            }
            bool hidden=Kit.Dig>0;
            bool blocked=Kit.AirDive || Kit.Invincible || Kit.Erupt>0 || n.Drag+n.Channel>0 || n.Exhale>.65f || Kit.Attack>0;
            float reach=Kit.LastSkill=="Slash" && Kit.Feedback>.15f?
                Mathf.Clamp(Vector2.Distance(Kit.Targets[0].Position,Kit.Position)-.35f,1.55f,AutoRange):2.12f;
            swing.Sample(Time.deltaTime,Kit.SwingIndex,1-Kit.Whip/Kit.Period,Kit.Whip>0,blocked,hidden,Kit.Lit,reach);
            tail.Simulate(Time.deltaTime,transform.eulerAngles.y*Mathf.Deg2Rad);
            smoke.Show(n.Drag,n.Exhale,Kit.Dig>0?0:n.Nicotine,Kit.Dig>0?0:n.Rush,n.Channel,n.Pack,hidden,swing.Grip);
            packHud.Sample(n);
            sound.Show(Kit,run,actions.Stride);
            portrait.Sample(n,smoke);
        }

        void FrameView(RatNicotine n)
        {
            float rush=n.Rush>0 ? 1 : 0;
            float inhale=n.Channel>0 ? 1-n.Channel*.5f : 0;
            float kick=Mathf.Clamp01((Kit.Feedback-.29f)/.17f)*(Kit.LastSkill=="Chomp"?1:.18f);
            kick+=.65f*Mathf.Clamp01((Kit.Erupt-.21f)*6);
            if(!CameraShake) kick=0;
            float fov=55+6*rush+9*inhale+4*kick+(Kit.Sprinting?3:0);
            view.fieldOfView=Mathf.Lerp(view.fieldOfView,fov,1-Mathf.Exp(-Time.deltaTime*10));
            channelShot=ChampionOrbit.InhaleShot(channelShot,n.Channel,Time.deltaTime);
            var pivot=transform.position+Vector3.up*(1.23f-stance*.45f-(Kit.Plunge>0?Kit.Height*.92f:0));
#if UNITY_EDITOR
            if(!testMode)
#endif
                freeLook.AdvanceZoom(ref zoom,Time.unscaledDeltaTime);
            pivot=freeLook.Follow(pivot,cameraSettings.followSmoothTime,Time.unscaledDeltaTime);
            ChampionOrbit.ShoulderView(view,pivot,pitch,yaw,zoom,channelShot,kick);
            freeLook.ProtectView(view,pivot,cameraSettings,Time.unscaledDeltaTime);
        }

        void OnGUI()
        {
            if(!Frontend.FrontPrefs.MenuOpen && Event.current.type==EventType.Repaint && Kit!=null)
                hud.Draw(Kit,view,new Vector3(Kit.Targets[0].Position.x,dummyOrigin.y,Kit.Targets[0].Position.y)+Vector3.up*(1.5f+Kit.Targets[0].Height),portrait.Image,TargetMaxHp);
        }
    }
}
