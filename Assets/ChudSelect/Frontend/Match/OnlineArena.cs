using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    [DefaultExecutionOrder(180)]
    public sealed partial class OnlineArena : MonoBehaviour
    {
#if UNITY_EDITOR
        public static int SloanRecording=-1;
        // Only the dedicated Editor training worker installs this callback.
        public static System.Action<SharedBattle> WorkshopInput;
        public SharedBattle WorkshopBattle=>battle;
        public Transform WorkshopBody=>own?.Body;
        public Camera WorkshopCamera=>lens;
        public void WorkshopLook(float heading,float elevation){yaw=heading;pitch=elevation;}
        public float LightWeight=>own?.LightWeight??0;
        public float InhaleWeight=>own?.InhaleWeight??0;
#endif
        static float PresentationDelta
        {
            get
            {
#if UNITY_EDITOR
                if(Time.captureFramerate>0)return Time.deltaTime;
#endif
                return Time.unscaledDeltaTime;
            }
        }
        readonly List<BattleActor> actors=new List<BattleActor>();
        SharedBattle battle;
        AramDistrict district;
        TitanCourt hunt;
        HunterRim hunterRim;
        SwordAudition audition;
        BattleActor own;
        ArenaGrade swordGrade;
        Camera lens;
        Transform trainingDummy;
        Material stroke;
        readonly BriarHitSparks sparks=new BriarHitSparks();
        MatchParticles particles;
        GroveAudio soundscape;
        float bodyYaw,yaw,pitch=18,zoom=12f,kick;
        int previousDeaths;
        readonly VineAim vine=new VineAim();
        readonly ChampionOrbit.Tracker tracker=new ChampionOrbit.Tracker();
        internal SharedBattle HuntResult=>battle!=null && battle.Titan && battle.Winner>=0?battle:null;
        bool waitForRetryRelease;
        public void Begin(TrainingPlayer source,PartySession session,bool retry=false)
        {
            lens=source.view;
            trainingDummy=source.dummy;
            inventory=new AramInventory(session.Me.Champion);
            frameArt=ParishAssets.Hud(session.Me.Champion);
            battle=new SharedBattle(session){CanStand=VineAim.CanStand};
#if UNITY_EDITOR
            int concept=UnityEditor.SessionState.GetInt("Chud.HuntTrial",0);
            if(concept>0 && battle.Titan && session.IsHost && session.Members.Count==1 && session.Code=="")battle.ChooseHunt(concept);
#endif
            if(battle.Titan)battle.BeginProcession(retry);
            if(retry && Application.isFocused)
            {
                Cursor.lockState=CursorLockMode.Locked;
                Cursor.visible=false;
                waitForRetryRelease=Input.GetMouseButton(0);
            }
            if(battle.Titan){vine.Titan=true;battle.CanStand=SharedBattle.InCourt;}
            ArenaGrade.Attach(gameObject,lens,battle.Me.Champion,battle.Lane);
            if(battle.Titan)
            {
                GetComponent<ArenaGrade>()?.HuntLook();

            }
            zoom=battle.Titan?11.5f:7.6f;
            pitch=battle.Titan?11:14;
            if(battle.Me.Champion=="pickle")swordGrade=GetComponent<ArenaGrade>();
            if(battle.Lane)
            {
                battle.CanStand=SharedBattle.InLane;
                vine.Lane=true;
                district=AramDistrict.Build(transform,lens);
                BeginLane();
            }
            ArmSentries();
            stroke=CombatArt.Paint(Motif.Border);
            particles=new MatchParticles(transform,stroke);
            bodyYaw=yaw=battle.Me.Yaw;
            audition=gameObject.AddComponent<SwordAudition>();
            soundscape=new GroveAudio(transform);
            RenderPlayers(1f/60);
        }

        IdolBeat idolBeat;
        MogInset mogInset;
        public void Shutdown()
        {
            if(battle==null)return;
            mogInset?.Dispose();mogInset=null;
            idolBeat?.Dispose();idolBeat=null;
            dancer?.Dispose();dancer=null;
            hunt?.Dispose();hunt=null;
            hunterRim?.Dispose();hunterRim=null;
            ReleaseStage();
            SetScoreboard(false,false);
            inventory?.Dispose();inventory=null;
            soundscape.Dispose();
            battle.Dispose();
            battle=null;
            foreach(var actor in actors)actor.Dispose();
            actors.Clear();
            sparks.Dispose();
            particles?.Dispose();
            Destroy(stroke);

        }

        void OnDestroy()=>Shutdown();

        void RenderPlayers(float dt)
        {
            foreach(var actor in actors)actor.Present=false;
            foreach(var p in battle.Players)
            {
                if(battle.Titan && p.Id==0)continue;
                BattleActor current=null;
                foreach(var a in actors)if(a.Id==p.Id){current=a;break;}
                if(current==null)
                {
                    current=new BattleActor(p,transform,lens,stroke,battle.Me,trainingDummy,particles,battle.Titan?battle:null);
                    if(p.Id==battle.Me.Id && p.Champion=="zombiebrick")
                    {
                        sugar??=new DreamSheet();
                        idolBeat??=new IdolBeat(lens,p);
                    }
                    actors.Add(current);
                }

                current.Sample(p,dt);
                sparks.Sample(p,current.Position,current.Height,particles);
                if(current.Id==battle.Me.Id)own=current;
            }
            for(int i=actors.Count-1;i>=0;i--)
                if(!actors[i].Present)
                {
                    actors[i].Dispose();
                    actors.RemoveAt(i);
                }
        }

        void Update()
        {
            if(battle==null)return;
            RestoreStageFrame();
            soundscape.Sample(battle.Me);
            if(!audition.Open && !FrontPrefs.MenuOpen && battle.Winner<0 && battle.Ready)market.InputTick(battle);
            bool canInspect=!audition.Open && battle.Ready && !FrontPrefs.MenuOpen && !market.Open && (Application.isFocused || ReviewScoreboard);
            SetScoreboard(canInspect && (ReviewScoreboard || Input.GetKey(KeyCode.Tab)),canInspect && battle.Me.Hp>0 && battle.Winner<0);
            bool block=market.Open || FrontPrefs.MenuOpen || !Application.isFocused || battle.Winner>=0 || battle.Me.Hp<=0;
            bool sword=battle.Me.Champion=="pickle";
            if(audition && audition.Controls(!block))block=true;
            bool locked=sword && (battle.Me.Protected || battle.Me.CatchAge>=0);
            if(locked)vine.Cancel();
            bool throwNow=!block && sword && !locked && own!=null && (battle.Me.Life>0
                ?vine.ReadHurl(lens,own.Position):vine.Read(lens,battle.Me.EFrame,battle.Me.Cd[2]<=0));
            if(block)
            {
                vine.Cancel();
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
            }
            else
            {
                if(previousDeaths!=battle.Me.Deaths)
                {
                    previousDeaths=battle.Me.Deaths;
                    bodyYaw=yaw=battle.Me.Yaw;
                }
                if(!scoreVisible && (Input.GetMouseButtonDown(0)||Input.GetMouseButtonDown(1)))
                {
                    Cursor.lockState=CursorLockMode.Locked;
                    Cursor.visible=false;
                }
                if(!battle.EnteringCourt && !battle.Mutating && !scoreVisible && battle.Me.ClashTicks==0)ChampionOrbit.Read(ref yaw,ref pitch,ref zoom,FrontPrefs.Sensitivity*(sword && battle.Me.Charges==1?.8f:1f),sword || battle.Me.Champion=="kaiser",battle.Titan?18f:12f);
            }
            var move=block?Vector3.zero:CameraMove(yaw,Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            var skill=block?0:Input.GetKeyDown(KeyCode.Q)?1:(sword?throwNow:Input.GetKeyDown(KeyCode.E))?2:
                (sword && battle.Me.Life>0 ? own!=null && vine.ReadHurl(lens,own.Position,true) : Input.GetKeyDown(KeyCode.C))?3:battle.Me.Champion!="kaiser" && Input.GetKeyDown(KeyCode.R)?4:0;
            bool spin=!block && !scoreVisible && sword && battle.Me.Life==0 && skill==0 && Input.GetMouseButtonDown(1);
            if(waitForRetryRelease && !Input.GetMouseButton(0))waitForRetryRelease=false;
            bool brick=battle.Me.Champion=="zombiebrick";
            aimHeld=brick && !block && !scoreVisible && !battle.EnteringCourt &&
                battle.Me.Stun<=0 && Input.GetMouseButton(1);
            bool attack=!block && !scoreVisible && !waitForRetryRelease && Input.GetMouseButton(0);
            bool stormInput=brick && (attack || battle.Me.StormCharge>0 || skill==1);
            bool guard=!block && !scoreVisible && Input.GetKey(KeyCode.F);
            if(guard && sword && battle.Me.RollCooldown==0)vine.Cancel();
            if(!block && !scoreVisible && battle.CanDrill && (Input.GetKeyDown(KeyCode.F8) || Input.GetKeyDown(KeyCode.F9)))
            {
                if(Input.GetKeyDown(KeyCode.F9))battle.ToggleGauntlet();
                else battle.NextDrill();
                vine.Cancel();
            }
            bool mace=battle.Me.Champion=="kaiser";
            if(sword || mace)
                bodyYaw=ChampionOrbit.SwordFace(bodyYaw,yaw,move.x,move.z,attack||spin||skill==1||skill==2||
                    battle.Me.Cd[0]>0 || (own?.SwordState!=null && own.SwordState.Action!=Champions.Broccosloan.ActionId.Idle),PresentationDelta);
            else bodyYaw=ChampionOrbit.Face(bodyYaw,yaw,move.x,move.z,attack||skill!=0||battle.Me.ChompWindup,PresentationDelta);
            if(!block && own!=null && battle.Me.ClashTicks==0 && (mace && (attack || skill==1 || battle.Me.Charging) ||
                sword && (skill==1 || battle.Me.Stage>0 || battle.Me.Life>0 && (attack || skill==3))))
                bodyYaw=VineAim.StrikeYaw(lens,own.Position,yaw);
            bool channelQ=brick && attack;
            if(brick && (aimHeld || stormInput || skill==3 || skill==4 || battle.Me.Cd[0]>0))bodyYaw=DeltaAngle(0,lens.transform.eulerAngles.y);
            if(guard && !battle.Me.GuardHeld && battle.Me.RollCooldown==0)bodyYaw=yaw;
            float range=sword && (skill==2 || skill==3 && battle.Me.Life>0) && own!=null?vine.Resolve(own.Position,ref bodyYaw):0;
#if UNITY_EDITOR
            int reel=SloanRecording;
            if(WorkshopInput!=null && (battle.Practice || battle.Lane && battle.Players.Count==2 && battle.Players[1].Bot) && battle.Ready && reel<0)
                WorkshopInput(battle);
            else
            if(reel>=0 && battle.Me.Champion=="pickle" && battle.Practice)
            {
                bool tap=reel==0 || reel==34 || reel==68;
                bool hold=reel>=114 && reel<180;
                int action=reel==199?1:reel==252?3:reel==372?4:
                    reel==685?1:reel==733?2:reel==789?3:0;
                float walk=reel>=579 && reel<643?1:0;
                battle.Step(PresentationDelta,0,walk,0,tap || hold || reel==651,
                    reel>=618 && reel<643,reel==268 || reel==333,action,6,tap || reel==114 || reel==651);
            }
            else
#endif
            battle.Step(PresentationDelta,move.x,move.z,battle.Me.Champion=="rat"?DeltaAngle(0,bodyYaw):bodyYaw,attack,
                !block&&Input.GetKey(KeyCode.LeftShift),!block&&Input.GetKeyDown(KeyCode.Space),skill,
                range,!block && !scoreVisible && (sword || mace || battle.Me.Champion=="rat" || brick) && Input.GetMouseButtonDown(0),vine.Target,spin,guard,channelQ || mace && !block && !scoreVisible && Input.GetKey(KeyCode.Q),
                (mace || battle.Me.Champion=="rat") && !block && !scoreVisible && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) || Input.GetKey(KeyCode.X)),battle.Me.Gunner?Crosshair():(SightLine?)null);
            if(skill==2 || skill==3)vine.Cancel();
            particles.Tick(PresentationDelta);
            RenderPlayers(Min(.08f,PresentationDelta));
            if(sugar!=null)UpdateDancer();
            inventory.Tick(PresentationDelta);
            Sentries();
            if(battle.Lane)RenderLane();
            if(battle.Lane)
                for(int i=0;i<battle.Units.Count;i++)
                    sparks.Sample(battle.Units[i],pieces[i].position,battle.Units[i].Structure?4:1.65f,particles);
        }

        public SightLine Crosshair()
        {
            if(!lens || battle==null)return new SightLine(0,0,1.35f);
            var p=battle.Me;
            var t=lens.transform;
            var delta=t.position-new Vector3(p.X,p.Deck+p.Y,p.Z);
            return new SightLine(Clamp(DeltaAngle(0,t.eulerAngles.x),-35,84),
                Clamp(Vector3.Dot(delta,t.right),-3,3),Clamp(Vector3.Dot(delta,t.up),-5,5));
        }

        public static Vector3 CameraMove(float yaw,float horizontal,float vertical) =>
            Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(horizontal,0,vertical),1);

        float channelShot,masonryZoom,aimBlend;
        bool aimHeld;
        void LateUpdate()
        {
            if(battle==null||own==null||!lens)return;
            Champions.Broccosloan.HeartwoodSolo.ShakeEnabled=FrontPrefs.Shake;
            bool cinematic=own.SwordState?.Protected==true;
            foreach(var actor in actors)actor.ConcealPracticeTarget(cinematic);
            if(district)district.Focus(own.Position);
            var focus=own.Position+Vector3.up*(own.SwordState!=null?1.45f:1.47f);
            kick=FrontPrefs.Shake?Max(own.MaceKick,Max(own.SlamKick,own.HitTime-.46f)):0;
            float viewZoom=zoom;
            if(battle.Me.Champion=="zombiebrick")
            {
                var caster=battle.Me;
                aimBlend=Lerp(aimBlend,aimHeld?1:0,1-Exp(-17*PresentationDelta));
                float mass=caster.BrickRecall>0?caster.FieldCount:
                    caster.BoulderReady || caster.BoulderTicks>0?caster.BoulderCount:0;
                float pull=mass>0?Min(12,1.08f*Pow(mass,1f/3)):caster.StormTicks>0?3.4f:0;
                masonryZoom=Lerp(masonryZoom,pull,1-Exp(-(pull>0?7:4)*PresentationDelta));
                viewZoom=Lerp(zoom+masonryZoom,Max(3,zoom*.61f),aimBlend);
            }
            if(battle.Titan)HuntView(focus,viewZoom);
            else if(own.SwordState!=null || own.kingView)
            {
                focus.y-=.36f*(own.Position.y-battle.Me.Deck);
                float boom=zoom;
                if(own.kingView && battle.Me.MaceSwing==0 && battle.Me.MaceFrame>=0)
                {
                    float frame=battle.Me.MaceFrame;
                    float lift=Ramp(frame,0,36)*(1-Ramp(frame,56,73));
                    focus.y+=lift*1.06f;
                    boom+=lift*1.62f;
                }
                focus.y=elevation.Follow(focus.y,PresentationDelta);
                tracker.Tick(lens,focus,pitch,yaw,boom,kick,(own.kingView?battle.Me.Speed>6.4f:battle.Me.Speed>10 && own.SwordState.Sprinting),
                    PresentationDelta,battle.Me.Hp>0?battle.Me.DiveZoom:0,true);

            }
            else if(battle.Me.Rat!=null)
            {
                var k=battle.Me.Rat;
                channelShot=battle.Titan?0:ChampionOrbit.InhaleShot(channelShot,battle.Me.Hp>0?k.N.Channel:0,PresentationDelta);
                focus.y-=k.Plunge>0?(own.Position.y-battle.Me.Deck)*.92f:0;
                focus.y=elevation.Follow(focus.y,PresentationDelta);
                ChampionOrbit.ShoulderView(lens,focus,pitch,yaw,zoom,channelShot,kick);
            }
            else
            {
                focus.y=elevation.Follow(focus.y,PresentationDelta);
                ChampionOrbit.ShoulderView(lens,focus,pitch,yaw,viewZoom,0,kick);
            }


            if(battle.Titan && hunt==null)hunt=new TitanCourt(transform,lens,battle);
            hunt?.Present();
            if(district)ClearView(focus);
            sparks.Draw(transform,lens.transform,stroke);
            if(swordGrade && !battle.Titan)swordGrade.SwordFeedback(own.SwordState,battle.Me);
            foreach(var actor in actors)
            {
                actor.FinishRoll();
            }
            if(own.kingView && mogInset==null && (battle.Me.Sipping || battle.Me.FlexTicks>0))mogInset=new MogInset(lens);
            mogInset?.Sample(battle.Me,PresentationDelta);

            hunt?.Procession(own.Position);
            if(battle.Titan)(hunterRim??=new HunterRim(lens)).Follow(own.Body,battle);
        }

        // Move the boom, never the heading. Forward input and the optical axis
        // share yaw even when the character is traversing a bank diagonally.
        bool followingGround;
        ChampionOrbit.Elevation elevation;
        float viewDistance,viewRise,riseVelocity,boomVelocity;
        // Sweep the near plane from the hunter toward the requested camera.
        // CourtSolid follows destroyed structures. A deck has an underside,
        // so an arched crossing must not be treated as a solid tower.
        float ClearBoom(Vector3 anchor,Vector3 axis,float limit)
        {
            const float pad=.31f;
            for(float d=.25f;d<limit+.25f;d+=.25f)
            {
                Vector3 p=anchor+axis*Min(d,limit);
                float deck=SharedBattle.Floor(p.x,p.z,battle.RuinTick);
                bool slab=deck>.1f && p.y>deck-1.12f-pad && p.y<deck+pad;
                if(slab || battle.CourtSolid(p.x,p.z,p.y-pad,2*pad,pad))
                    return Min(limit,Max(5.4f,d-.5f));
            }
            return limit;
        }
        void HuntView(Vector3 focus,float viewZoom)
        {
            float dt=Min(.08f,PresentationDelta);
            float height=focus.y+.68f;
            bool reset=!followingGround;
            followingGround=!battle.EnteringCourt && !battle.Mutating;
            focus.y=elevation.Follow(height,dt,reset);
            var side=Quaternion.Euler(0,yaw,0)*Vector3.right;
            focus+=side*(.43f*(1-InverseLerp(42,74,pitch)));
            // Sight from the shoulders, below the reticle. Lifting just the
            // eye leaves a steep bank between the hunter and the lens.
            float bank=0;
            var away=Quaternion.Euler(0,yaw,0)*Vector3.back;
            var edge=side*.38f;
            for(float d=.6f;d<viewZoom*Cos(pitch*Deg2Rad)+.4f;d+=.4f)
            {
                var point=focus+away*d;
                float floor=Max(battle.ScarHeight(point.x,point.z),
                    Max(battle.ScarHeight(point.x+edge.x,point.z+edge.z),battle.ScarHeight(point.x-edge.x,point.z-edge.z)));
                float slope=Atan2(floor+.45f-(height-1.06f),d)*Rad2Deg;
                bank=Max(bank,Min(12,slope-pitch));
            }
            if(reset)riseVelocity=boomVelocity=0;
            // Ease over the crest while keeping the player's horizontal input
            // and requested pitch intact. Restore the orbit as the bank clears.
            viewRise=reset?bank:SmoothDamp(viewRise,bank,ref riseVelocity,bank>viewRise?.14f:.32f,54,dt);
            var rotation=Quaternion.Euler(Min(78,pitch+viewRise),yaw,0);
            var back=rotation*Vector3.back;
            float clear=ClearBoom(focus,back,viewZoom);
            viewDistance=reset?clear:SmoothDamp(viewDistance,clear,ref boomVelocity,clear<viewDistance?.095f:.34f,22,dt);
            // Limit the inward step while the obstruction dissolves in the
            // sight corridor. A sudden orbit must never cause a full zoom cut.
            // Keep the hunter above the HUD when masonry shortens the arm.
            float shoulder=1-SmoothStep(0,1,InverseLerp(4.5f,9f,viewDistance));
            var eye=focus+back*viewDistance-Vector3.up*(.86f*shoulder);
            eye.y=Max(eye.y,battle.ScarHeight(eye.x,eye.z)+.62f);
            lens.transform.SetPositionAndRotation(eye,rotation);
        }
        void DrawRoll(float x,float h,BattlePlayer me)
        {
            if(me.Hp<=0 || battle.Winner>=0)return;
            if(battle.CanDrill)
            {
                int index=battle.Drill;
                if(index==0)Label(x,82,420,"F8   /   Practice      •      F9   /   Roll gauntlet",Gold,14);
                else
                {
                    string mode=battle.Gauntlet?"F9   /   Gauntlet   "+battle.Defences+" / "+battle.Attempts:
                        "F8   /   "+(index==1?"CHOMP":index==2?"MACE SWING":"MACE SLAM");
                    string result=battle.DrillResult;
                    Box(x,79,398,32,Ink);
                    Label(x,83,390,result==null?mode:mode+"     •     "+result,Gold,16);
                }
            }
            if(me.RollCooldown==0 && battle.Drill==0)return;
            float y=Min(h*.68f,h-190);
            float fill=1-me.RollCooldown/(float)SharedBattle.RollRecharge;
            string label=me.Evading?"DODGE":me.RollCooldown>0?"F   ROLL    "+(me.RollCooldown/60f).ToString("0.0")+"s":"F   ROLL";
            var tint=me.Evading?Ally:Gold;
            Box(x,y-3,132,27,Ink);
            Caption(x,y,132,label,tint,13);
            Box(x-59*(1-fill),y+21,118*fill,2,tint);
        }
        GUIStyle text;
        static readonly Color Gold=new Color(1,.82f,.51f), Ink=new Color(.03f,.04f,.065f,.94f),
            Ally=new Color(.23f,.95f,.72f),Enemy=new Color(1,.31f,.22f);
        static void Box(float x,float y,float w,float h,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(new Rect(x-w*.5f,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        void Label(float x,float y,float w,string value,Color tint,int size=15)
        {
            text.normal.textColor=tint;
            text.fontSize=size;
            GUI.Label(new Rect(x-w*.5f,y,w,size+8),value,text);
        }

        readonly List<Rect> nameplates=new List<Rect>(5);
        void OnGUI()
        {
            if(battle==null || HuntResult!=null || battle.EnteringCourt || own==null || FrontPrefs.MenuOpen || audition && audition.Open)return;
            text??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,richText=false};
            var saved=GUI.matrix;
            Color color=GUI.color;
            float scale=Min(Screen.width/1140f,Screen.height/660f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale,x=w*.5f;
            var me=battle.Me;
            if(battle.Winner<0)market.Draw(battle,w,h);
            if(Event.current.type!=EventType.Repaint || market.Open && battle.Winner<0)
            {GUI.matrix=saved;GUI.color=color;return;}
            if(battle.Titan && battle.Mutating && battle.Winner<0)
            {
                Caption(x,38,540,"CHUDDLE   •   THE SECOND CLAW AWAKENS",Gold,18);
                GUI.matrix=saved;GUI.color=color;return;
            }
            if(scoreVisible)
            {
                DrawScoreboard(w,h);
                GUI.matrix=saved;GUI.color=color;return;
            }
            if(me.ClashTicks>0 && battle.Winner<0)
            {
                GUI.matrix=saved;GUI.color=color;return;
            }
            if(own.SwordState?.Protected==true)
            {
                GUI.matrix=saved;GUI.color=color;return;
            }
            if(battle.Winner<0 && me.Champion=="zombiebrick" && me.Hp>0)
            {
                if(me.Overdrive || me.PawTicks>0)DrawPickleDream(me,w,h);
                if(me.PawTicks>0)DrawIdol(me,w,h);
            }
            nameplates.Clear();
            if(battle.Lane)LaneHud(w,h,scale);
            else if(battle.Titan)HuntHud(w,h);
            else TopStrip(w,h,scale,me);
            // Reserve the local plate before placing targets, independent of party order.
            var playerHead=lens.WorldToScreenPoint(own.Position+Vector3.up*own.Height);
            float plateX=Clamp(playerHead.x/scale,100,w-100);
            float plateY=Max(54,h-playerHead.y/scale-43)+33;
            plateY=CombatHud.PlateY(plateX,plateY,w,h);
            foreach(var actor in actors)
            {
                var p=actor.State;

                var pos=lens.WorldToScreenPoint(actor.Position+Vector3.up*actor.Height);
                if(pos.z<=0 || pos.z>46)continue;
                float u=pos.x/scale,v=Max(54,h-pos.y/scale-43);
                if(u<0 || u>w || v>h)continue;
                u=Clamp(u,100,w-100);
                // Keep the plate on its own actor when the camera crosses another player.
                v+=actor==own?33:5;
                if(!actor.HasPlate || Abs(actor.PlateY-v)>88)actor.PlateY=v;
                else actor.PlateY=Lerp(actor.PlateY,v,1-Exp(-21*PresentationDelta));
                actor.HasPlate=true;
                v=Round(actor.PlateY);
                v=CombatHud.PlateY(u,v,w,h);
                if(me.Hp>0 && actor!=own && Abs(u-plateX)<143 && Abs(v-plateY)<41)
                    v=Max(54,plateY-41);
                if(p.Hp<=0){damageBursts.DrawHero(actor,u,v);continue;}
                HealthPlate(actor,u,v);
                if(p.Team!=me.Team && p.ChompWindup)Caption(u,v-45,160,"CHOMP  !",Enemy);
                else if(p.Team!=me.Team && p.Champion=="kaiser" && p.MaceSwing==0 && p.MaceWindup)Caption(u,v-45,160,"SLAM  !",Enemy);

                if(p.RootStacks>0 && p.RootTicks==0)
                    Champions.Broccosloan.BriarMeter.RootMeter(u,v+31,p.RootStacks,p.RootTicks,RatHud.Stamp);
                string status=p.Canopy>0?"LEAFBURST   "+(Ceil(p.Canopy*10)*.1f).ToString("0.0")+"s":
                    p.Burn>0?"BURN":p.Slow>0?"SLOW":p.Shield+p.Bark>0?"SHIELD":"";
                if(status!="" && p.Stun<=0 && p.RootTicks==0)Caption(u,v-23,144,status,Gold);
                damageBursts.DrawHero(actor,u,v);
            }
            if(me.Hp>0 && me.RootTicks==0)Champions.Broccosloan.BriarMeter.RootMeter(x,54,me.RootStacks,me.RootTicks,RatHud.Stamp);
            if(me.Champion=="rat" && battle.Winner<0)
                own.DrawCigaretteHud(w,h,me.RollCooldown>0 || battle.Drill!=0);
            DrawLoadout(w,h,me);
            DrawRoll(x,h,me);
            if(me.Hp>0 && battle.Winner<0)damageBursts.Hitmarker(me,w,h);
            if(own.SwordState!=null)vine.Draw();
            if(battle.Titan && me.TabDown==0 && battle.Winner<0)RescueHud(w,h);
            if(battle.Winner>=0||!battle.Titan && me.Respawn>0)
            {
                Box(x,h*.4f,430,68,Ink);
                Label(x,h*.4f+12,420,battle.Winner>=0?(battle.Winner==me.Team?"VICTORY":"DEFEAT"):
                    "Respawning in "+CeilToInt(me.Respawn),Gold,30);
            }
            GUI.matrix=saved;
            GUI.color=color;
        }
    }
}
