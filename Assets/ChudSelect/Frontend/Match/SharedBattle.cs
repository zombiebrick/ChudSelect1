using System;
using P=ChudSelect.Champions.Broccosloan;
using V=System.Numerics.Vector2;
using V3=System.Numerics.Vector3;
using Q3=System.Numerics.Quaternion;
using Rootstock=ChudSelect.Champions.Broccosloan.Rootstock;
using System.Collections.Generic;
using System.IO;
using static System.Math;

namespace ChudSelect.Frontend
{
    public enum DamageKind : byte { Physical, Magic, True, Poison, Burn }
    internal enum BriarImpact : byte { None, Cut, Canopy, Upheaval, Root, Rat, Burger, Crab, Kaiser }

    // HUD coordinates are in scaled screen units. Reserve the aim area in every mode.
    public static class CombatHud
    {
        public const float Centre=.5f;
        public static bool CanStyle(SharedBattle game,bool otherOverlay)=>
            !otherOverlay && game.Ready && game.Winner<0 && game.Me.Hp>0;
        public static float PlateY(float x,float y,float w,float h)
        {
            if(Abs(x-w*Centre)<120 && y<h*Centre+92)y=Min(y,h*Centre-66);
            return Max(54,y);
        }
    }

    public readonly struct SightLine
    {
        // Camera offset projected onto the plane perpendicular to the reticle ray.
        public readonly float Pitch,Side,Lift;
        public readonly bool Scoped;
        public SightLine(float pitch,float side,float lift,bool scoped=false){Pitch=pitch;Side=side;Lift=lift;Scoped=scoped;}
        public bool Valid=>Pitch>=-36 && Pitch<=86 && Abs(Side)<=3 && Abs(Lift)<=5;
    }

    public sealed partial class BattlePlayer
    {
        public AramBuild Build;
        public int Venom;
        public bool RidingTine;
        public readonly AramAugments Augments=new AramAugments();
        public int Level=1,Xp;
        public int Born,Bite,Feeds;
        internal float Width=21,Depth=21;
        public bool CanUndo;
        internal int Purchases;
        internal byte[] priorSlots;
        internal int refund;
        internal float undoHp,undoMana;
        public bool Structure, Bot, Reinforced;
        public int Id, Skill, Cast, Hits, Kills, Deaths, Team;
        public string Name, Champion;
        public float Deck;
        internal int GripTicks;
        internal float Mantle,LandingX,LandingZ,GripBase,GripX,GripZ;
        internal int ClimbAge;
        public const int ChudDuration=1125, BellDuration=180, BellContact=42;
        public const float BellRadius=3.4f;
        public int GlideTicks,ChudTicks,BellTicks;
        public V BellPoint;
        public const int Serving=65;
        public const float RifleDelay=2.4f;
        public int DrumTicks=>GlideTicks>0?(Buff>0?3:4)-(ChudTicks>0?1:0):ChudTicks>0?12:18;
        public int DrumRate=>60/DrumTicks;
        public bool Missile,BlueBolt,InFlight;
        public const float MissileSpeed=96;
        // One shot at a time. The 2.4 s rechamber outlasts a full-range flight.
        internal float FlightYaw,FlightSlope,FlightStep,FlightLeft,FlightDamage;
        internal bool FlightBurn;
        public float Fullness=>Fat/Max(1,MaxHp);
        public float Fat;
        public bool Gunner=>Champion=="zombiebrick" || Champion=="burger" || Champion=="crab";
        public bool Spewing;
        internal int SpewTicks;
        public V ShotPoint;
        public float ShotHeight;
        internal SightLine Sight;
        public int Meals;
        public readonly V?[] Burgers=new V?[2];
        internal readonly int[] Kitchen=new int[2];
        internal void ClearBurgers()
        {
            Fat=Meals=SpewTicks=0;Spewing=false;
            for(int i=0;i<2;i++){Burgers[i]=null;Kitchen[i]=0;}
        }
        int HeavyInterval=>ChudTicks>0?3:6;
        public int ShotsToHeavy=>HeavyInterval-Combo%HeavyInterval;
        public bool HeavyRound=>ShotsToHeavy==HeavyInterval;
        public float X,Y,Z,Yaw,Hp,MaxHp,Respawn,Stun,Slow,Burn,Shield,Speed,Flash,Damage,Buff;
        internal int AirTicks,AirDuration;
        internal int RecoveryCast,RecoveryTicks;
        internal float RecoveryRange;
        internal V? RecoveryPoint;
        public bool Airborne=>AirTicks>0;
        public bool BriarLaunch;
        internal P.BriarBind Bind;
        public int RootStacks=>Bind.Stacks;
        public int RootTicks=>Bind.Ticks;
        internal float Chill,InputYaw,ChompYaw;
        public float Canopy,Bark;
        public int DamageSerial;
        public float LastDamage,LastMagicBonus;
        public DamageKind LastKind;
        internal BriarImpact LastBriar;
        public bool LastHeavy;
        internal bool DamagePending;
        public int Charges,SlamTicks;
        internal int rupture;
        internal P.PickleCombat.SlamWave slam;
        internal V faultOrigin,faultDirection;
        internal readonly HashSet<int> faultHits=new HashSet<int>();
        public byte Burst;
        public int SpinTicks,Grove,Ritual,Life,Return,Leap,Smash,Heavy,Hurl,CatchAge=-1;
        internal bool GuardHeld,RollRequested;
        public int RollTicks,RollCooldown;
        public float RollX,RollZ;
        public bool Evading=>RollTicks>SharedBattle.RollDuration-SharedBattle.RollSafe;
        internal float PressX,PressZ,PressYaw;
        internal void RollInput(bool down,float x,float z,float yaw)
        {
            if(down && !GuardHeld && !RollRequested)
            {
                RollRequested=true;
                PressX=x;PressZ=z;PressYaw=yaw;
            }
            GuardHeld=down;
        }
        // Host-only pursuit history, excluded from the replicated fighter block.
        internal int GuardAge,ParriedHook;
        internal bool LastCatch;
        internal float Threat,LastThreatDamage,LastX,LastZ,RunX,RunZ,EvadeX,EvadeZ,LockX,LockZ;
        public int MaceFrame=-1,MaceSwing;
        internal int AttackBuffer;
        public int MogTicks,FlexTicks,SipFrame=-1,AuraStacks,AuraTicks;
        internal int ChainWindow,StackWindow,FullGrace;
        internal bool FastCut,ChainedQ,LowHeld;
        public bool Crouching;
        internal int AuraPulse;
        public float MonsterShield=>MogPercent*4;
        public int CanHits,CanAge=60;
        public bool CanArmed=>Divine && FlexTicks==0 && CanHits<3;
        public bool Divine,HoldQ,DivineStrike,SecondPair;
        public bool Sipping=>Champion=="kaiser" && SipFrame>=0;
        public bool Charging=>!ChainedQ && MaceSwing==0 && MaceFrame==SharedBattle.ChargeFrame && HoldQ;
        public float MogPercent=>100f*MogTicks/SharedBattle.MogMax;
        public bool CanFlex=>!Divine && MogTicks>=SharedBattle.MogMax;
        public int MaceContact=>MaceSwing==0?SharedBattle.MaceQContact:MaceSwing==3?SharedBattle.WardContact:SharedBattle.MaceAutoContact;
        public bool MacePlanted=>MaceFrame>=0 && (MaceSwing==0 && MaceFrame>=SharedBattle.MaceQContact && MaceFrame<=SharedBattle.MaceQContact+60);
        public bool MaceWindup=>MaceFrame>=0 && MaceFrame<MaceContact;
        public RatCombat Rat { get; private set; }
        public int ChompContact; // zero for miss, 1..4 for confirmed contact with 0..3 stacks
        public bool ChompWindup=>Champion=="rat" && Pending>0;
        public bool BlockableMace=>Champion=="kaiser" && MaceSwing>=0 && MaceSwing<=2;
        // Short windups show on cast. Only a full Q can pause at frame 39.
        public bool WarnGuard(BattlePlayer viewer)=>viewer!=this && viewer.Team!=Team &&
            viewer.Hp>0 && Hp>0 && ClashTicks==0 && viewer.ClashTicks==0 &&
            (ChompWindup || BlockableMace && MaceWindup &&
                (MaceSwing!=0 || ChainedQ || MaceFrame>SharedBattle.ChargeFrame));
        public int GuardStamina,GuardTicks,GuardCooldown,ClashTicks,ClashPartner;
        public bool Defending;
        public bool Protected=>TabGrace || Evading || Rat?.Invincible==true || ClashTicks>0 || Ritual>0 || Return>0 || Id<0 && Respawn>.35f;
        public readonly float[] Cd = new float[5];

        internal float BaseX,BaseZ,BaseYaw,Vertical,MoveX,MoveZ,Timeout,Pose,ShieldTime,Pending,OriginX,OriginZ,Aim;
        internal bool Attack,Click,Spin,Sprint,Jump,BufferedQ;
        internal int Command,Combo,VisualStroke;
        internal P.PickleCombat SwordKit;
        public int NextQ=1,Stage,Window;
        public bool Vaulting,FastThird,FromLeft,Flowing;
        internal V? ThrowPoint;
        public int VaultWindow;
        public float DiveZoom;
        public int EFrame=-1,WaitTicks;
        public float ThrowRange;
        public V SwordPoint;
        internal BattlePlayer FireFrom;
        // Each target's cheese stacks belong to the specific rat that applied them.
        internal readonly Dictionary<int,int> Cheese = new Dictionary<int,int>();
        internal readonly Dictionary<int,float> Expires = new Dictionary<int,float>();
        internal void Spawn(bool keepGroundPosition=false)
        {
            if(!keepGroundPosition){X=BaseX;Z=BaseZ;Yaw=InputYaw=BaseYaw;}
            Y=Respawn=Pose=0; if(Champion=="zombiebrick")ResetBricks();
            Hp=MaxHp;
            if(Champion=="rat")
                Rat=new RatCombat { Boundary=float.MaxValue, N={ Pack=Rat?.N.Pack??20,Lungs=Rat?.N.Lungs??0 } };
            SipFrame=-1;AuraStacks=AuraTicks=ChainWindow=StackWindow=FullGrace=0;
            AuraPulse=0;Crouching=LowHeld=ChainedQ=FastCut=false;CanHits=0;CanAge=60;
            MaceFrame=-1;MaceSwing=AttackBuffer=MogTicks=FlexTicks=0;
            HoldQ=Divine=DivineStrike=SecondPair=false;
            GuardHeld=RollRequested=Defending=false;
            RollTicks=RollCooldown=0;RollX=RollZ=0;
            GuardStamina=SharedBattle.GuardCapacity;
            GuardTicks=GuardCooldown=ClashTicks=ClashPartner=0;
            if(Build!=null){Build.Refill();Augments.Spawn();}
            Bind=default;
            RecoveryCast=RecoveryTicks=0;RecoveryPoint=null;
            Canopy=Bark=0;Charges=SlamTicks=0;
            BriarLaunch=false;
            SpinTicks=AirTicks=Grove=Ritual=Life=Return=Leap=Smash=Heavy=Hurl=0;
            Chill=0;CatchAge=-1;
            DiveZoom=0;
            Stun=Slow=Burn=Shield=Speed=Flash=Buff=Vertical=Pending=0;
            InFlight=Missile=BlueBolt=false;GlideTicks=ChudTicks=BellTicks=0;BellPoint=V.Zero;ClearBurgers();
            Skill=Command=Combo=VisualStroke=Stage=Window=0;
            NextQ=1;Flowing=FromLeft=FastThird=false;ThrowPoint=null;Vaulting=false;VaultWindow=0;EFrame=-1;WaitTicks=0;SwordPoint=V.Zero;
            if(Champion=="pickle")
                SwordKit=new P.PickleCombat{Depth=Depth,Width=Width};
            rupture=0;slam=null;
            Attack=Click=Spin=Jump=Sprint=BufferedQ=false;
            Cheese.Clear(); Expires.Clear();
            Array.Clear(Cd,0,Cd.Length);
        }

        internal void Controls(float x,float z,float yaw,bool attack,bool sprint,bool jump,int skill,float throwRange,bool click,V? point=null)
        {
            if(skill==2 || skill==3 && Life>0)ThrowPoint=point;
            if(Command!=2 || skill==2)ThrowRange=Rootstock.Range(throwRange);
            MoveX=x; MoveZ=z; InputYaw=yaw; if(Champion!="pickle" && ClashTicks==0 && !MaceWindup && !MacePlanted)Yaw=yaw; Attack=attack; Sprint=sprint;
            Jump|=jump;
            Click|=click;
            if(skill>0 && skill<=4)
            {
                // Keep Q's press heading even when another input packet arrives
                // before the next simulation tick or while recovering from stun.
                if(Champion=="rat" && skill==1)ChompYaw=yaw;
                // Two reliable guest packets may reach the host within one tick.
                // Consume E first, then feed the buffered Q to the combo next tick.
                if(Champion=="pickle" && ((Command==2 && skill==1)||(Command==1 && skill==2)))
                { Command=2; BufferedQ=true; }
                else Command=skill;
            }
            Timeout=.35f;
        }
    }

    // The host advances every combatant on the same 60 Hz clock. Clients can submit
    // only directional input and buttons, never position, damage or target identity.
    public sealed partial class SharedBattle : IDisposable
    {
        public readonly List<BattlePlayer> Players = new List<BattlePlayer>();
        public readonly int[] Scores = new int[2];
        public int Winner { get; private set; } = -1;
        public BattlePlayer Me { get; private set; }
        public bool Ready { get; private set; }

        const float Dt=1f/60,Rad=(float)(PI/180);
        readonly PartySession party;
        public bool Practice {get;}
        public bool SoloHunt {get;}
        public bool HuntPaused {get;private set;}
        public bool GodMode {get;private set;}
        public bool Flying {get;private set;}
        public void InspectHunt(bool pause,bool god,bool flight)
        {
            bool allowed=SoloHunt && !disposed && Winner<0 && party.Phase==PartyPhase.Playing;
            HuntPaused=allowed && pause;
            GodMode=allowed && god;
            Flying=allowed && flight;
        }
        bool Invulnerable(BattlePlayer p)=>p==Me && (GodMode || Flying);
        float remaining,sendTimer,time;
        bool disposed;
        readonly MemoryStream stream = new MemoryStream(700);
        readonly BinaryWriter output;

        public SharedBattle(PartySession party)
        {
            this.party=party;
            output=new BinaryWriter(stream);
            Titan=party.Mode=="titan";
            Practice=party.Mode=="training" || Titan;
            SoloHunt=Titan && party.IsHost && !party.ViaRelay && !party.IsPublic &&
                     party.Members.Count==1 && string.IsNullOrEmpty(party.Code);
            for(int i=0;i<party.Members.Count;i++)
            {
                var m=party.Members[i];
                int team=Titan?0:i%2;
                float column=Titan?i:i/2;
                var p=new BattlePlayer
                {
                    Id=m.Id,Name=m.Name,Champion=m.Champion,Team=team,Build=new AramBuild(m.Champion),
                    MaxHp=m.Champion=="rat"?1670:m.Champion=="pickle"?2160:m.Champion=="kaiser"?1950:
                          m.Champion=="crab"?1780:m.Champion=="zombiebrick"?1880:1520,
                    BaseX=(column%2==0?-1:1)*4*(int)((column+1)/2),
                    BaseZ=Titan?-14:team==0?-6:6,BaseYaw=team*180
                };
                if(Titan)p.Width=p.Depth=CourtRadius;
                if(Practice)p.Build.Gold=0;
                p.Spawn();
                Players.Add(p);
                if(m.Id==party.Me.Id) Me=p;
            }
            if(Titan)
            {
                var boss=new BattlePlayer {Id=0,Name="Chuddle Crab",Champion="boss",Team=1,BaseYaw=180,
                                           MaxHp=1600+1600*Players.Count};
                boss.Spawn();
                HuntTick=-Prelude;PrepareBrood();Claw=boss;boss.X=100;boss.Z=100;
                Players.Add(boss);
            }
            if(party.Mode=="aram")StartLane();
            else if(!Titan && Players.Count==1)
            {
                Players.Add(LocalArena.PracticeTarget());
            }
            Ready=party.IsHost;
            party.BattlePacket+=Receive;
        }

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            party.BattlePacket-=Receive;
            output.Dispose();
        }

        public const int PassageTicks=1088, PassageWalkTicks=300;
        public bool EnteringCourt=>Titan && HuntTick<112 && procession;
        bool procession;

        // Stop sending this result before the party begins the new revision.
        public bool RetryHunt()
        {
            if(disposed || !Titan || Winner<0 || !party.IsHost || party.Phase!=PartyPhase.Playing)return false;
            Dispose();
            party.RestartHunt();
            return true;
        }

#if UNITY_EDITOR
        public void WorkshopFinishHunt(bool win)
        {
            if(!Titan || !party.IsHost || party.Members.Count!=1 || Winner>=0 || EnteringCourt)
                throw new InvalidOperationException("Requires an active solo hunt in the court");
            if(win)Hurt(Me,Claw,100000,titanCounter:true);
            else Hurt(Claw,Me,100000);
        }
#endif

        // Retries start on the first controllable frame in the court.
        public void BeginProcession(bool retry=false)
        {
            if(!Titan || procession)return;
            procession=true;
            if(Trial>0)
            {
                HuntTick=retry?112:-Prelude;
                Me.X=GateX;Me.Z=GateZ;Me.Deck=WalkingFloor(GateX,GateZ);
                LocateLimbs();return;
            }
            if(retry){HuntTick=112;LocateLimbs();return;}
            HuntTick=-PassageTicks;
            foreach(var p in Players)if(p.Build!=null)
            {
                p.X=p.BaseX*.49f;
                p.Z=-42;
            }
        }

        void WalkCourt()
        {
            HuntTick++;
            LocateLimbs();
            if(Trial>0)
            {
                Me.RollRequested=Me.Attack=Me.Jump=Me.GuardHeld=Me.Click=false;
                Me.Command=0;Me.Bind.Advance();
                return;
            }
            float u=Min(1,(HuntTick+PassageTicks)/(float)PassageWalkTicks);
            float settle=Max(0,Min(1,(u-.72f)/.28f));
            foreach(var p in Players)
            {
                if(p.Build==null)continue;
                float x=p.X,z=p.Z;
                float lane=p.BaseX*.49f;
                // Steer within the procession. Regroup before the camera pans
                // so a stationary or disconnected friend cannot stall the reveal.
                float centre=-42+28*u;
                p.X=lane+Clamp(x-lane+p.MoveX*.061f,.88f*(1-settle));
                p.Z=centre+Clamp(z+28f/PassageWalkTicks-centre+p.MoveZ*.048f,2.3f*(1-settle));
                p.Speed=Length(p.X-x,p.Z-z)/Dt;
                p.Yaw=p.InputYaw=0;
                p.Command=0;p.Jump=p.Attack=p.Click=p.Spin=p.BufferedQ=false;
                // Discard cutscene presses but keep the held guard edge consumed.
                p.RollRequested=p.HoldQ=p.LowHeld=false;
                p.ThrowPoint=null;
                p.Bind.Advance();
            }
        }

        public void Step(float dt,float x,float z,float yaw,bool attack,bool sprint,bool jump,int skill,float throwRange=Rootstock.Reach,bool click=false,V? point=null,bool spin=false,bool guard=false,bool holdQ=false,bool crouch=false,SightLine? sight=null)
        {
            if(disposed || HuntPaused || party.Phase!=PartyPhase.Playing) return;
            dt=Min(.25f,Max(0,dt));
            for(int i=Players.Count-1;i>=0;i--)
            {
                var p=Players[i];
                if(p.Id<=0 || p.Bot) continue;
                var member=party.Members.Find(m=>m.Id==p.Id);
                if(member==null)
                {
                    if(Titan)ForgetHunter(i);
                    Players.RemoveAt(i);
                    if(Titan && Winner<0 && party.IsHost && !Players.Exists(q=>q.Build!=null && (q.Hp>0 || q.TabDown>0)))
                        Winner=1;
                }
                else p.Name=member.Name;
            }
            Me.Sight=sight.HasValue && sight.Value.Valid?sight.Value:new SightLine(0,0,1.35f);
            Me.HoldQ=Winner<0 && (Me.Champion=="kaiser" || Me.Champion=="burger" || Me.Champion=="zombiebrick") && holdQ;
            Me.LowHeld=Winner<0 && (Me.Champion=="kaiser" || Me.Champion=="rat" || Me.Champion=="burger") && crouch;
            if(party.IsHost)Me.RollInput(Winner<0 && guard,x,z,yaw);
            else Me.GuardHeld=Winner<0 && guard;
            if(Winner<0 && spin && Me.Champion=="pickle" && Me.Life==0)Me.Spin=true;
            if(Winner<0)
                Me.Controls(Clamp(x,1),Clamp(z,1),yaw%360,attack,sprint,jump,skill,throwRange,click,point);
            sendTimer-=dt;
            if(!party.IsHost)
            {
                if(sendTimer<=0 || Me.HoldQ!=lastHoldQ || Me.GuardHeld!=lastGuard || Me.Jump || Me.Spin || Me.Click || Me.Command!=0 || Me.Attack!=lastAttack)
                {
                    SendInput();
                    sendTimer=1f/30;
                }
                return;
            }
            remaining+=dt;
            while(remaining>=Dt && Winner<0)
            {
                remaining-=Dt;
                time+=Dt;
                if(EnteringCourt){WalkCourt();continue;}
                TickDrill();
                if(Titan && (Cinematic || Draining || Retreating))
                {
                    TickTitan();
                    foreach(var hunter in Players)
                    {
                        hunter.Command=0;
                        hunter.Jump=hunter.Spin=hunter.Click=hunter.RollRequested=hunter.BufferedQ=false;
                        // Remember held F so the cut cannot manufacture a fresh roll.
                        hunter.Attack=hunter.HoldQ=false;
                        hunter.ThrowPoint=null;
                    }
                    continue;
                }
                // Start all rolls before resolving any contacts, regardless of roster order.
                foreach(var fighter in Players)TickRoll(fighter);
                foreach(var fighter in Players)
                    if(fighter.Champion=="zombiebrick")AdvanceBrickDeath(fighter);
                TickMatch();
                if(Titan)
                {
                    TickTitan();
                    if(Winner<0 && !Cinematic)TickRescues();
                }
                foreach(var p in Players)
                {
                    if(Winner>=0)break;
                    if(Titan && (Cinematic || Draining || Retreating || p.Hp<=0))continue;
                    float oldX=p.X,oldZ=p.Z;
                    if(Titan && p.Jump && p.Y<=0 && p.RootTicks==0 && p.Mantle==0)p.GripTicks=28;
                    Simulate(p);
                    if(p.RollTicks>0 && p.Hp>0)
                    {
                        float weight=RunWeight(p);
                        if(weight>0 && weight<1)
                        {
                            float drift=RollDelta(RollDuration-p.RollTicks)*(1-weight);
                            p.X=Clamp(oldX+(p.X-oldX)*weight+p.RollX*drift,p.Width);
                            p.Z=Clamp(oldZ+(p.Z-oldZ)*weight+p.RollZ*drift,p.Depth);
                            p.Speed=Length(p.X-oldX,p.Z-oldZ)/Dt;
                        }
                    }
                    if(Titan && p.Build!=null){BoundCourt(p);CheckTower(p,oldX,oldZ);UpdateDeck(p,oldX,oldZ);}
                    if(Lane)BoundLane(p);
                    if(p.Champion=="burger" && p.Hp>0 && p.Build!=null && (Practice || p.Augments.Count>0))BurgerTrail(p);
                    p.Bind.Advance();
                    if(Winner>=0) break;
                }
                // Advance after movement so a target can dodge or enter the path.
                if(Winner<0)foreach(var gunner in Players)
                    if(gunner.InFlight)AdvanceMissile(gunner);
            }
            if(sendTimer<=0)
            {
                Frame();
                sendTimer=Winner<0?1f/30:.25f;
            }
        }

        // Height relative to the walkable surface stays independent of kit jump physics.
        public static float SiteX(int i)
        {
            if(i<3)return i==0?-18:i==1?18:0;
            if(i>=11)return i==11?13:0;
            return (i<7?-1:1)*((i-3)%4==0?28.5f:40);
        }
        public static float SiteZ(int i)
        {
            if(i<3)return i==2?24:-14;
            if(i>=11)return i==11?13:29;
            int part=(i-3)%4;
            return part<2?-14:part==2?6:24;
        }
        public static int WardAt(float x,float z,out float height)
        {
            int side=x<0?3:7;
            float a=Abs(x);
            height=6;
            if(a>=23 && a<34 && z>=-17 && z<=-11)return side;
            if(a>=34 && a<=46 && z>=-22 && z<=-6)return side+1;
            if(a>=37 && a<=43 && z>=-34 && z< -22){height=(z+34)*.5f;return side+1;}
            if(a>=37 && a<=43 && z> -6 && z<18){height=6+(z+6)/6;return side+2;}
            height=10;
            if(a>=34 && a<=46 && z>=18 && z<=30)return side+3;
            if(a>=14 && a<34 && z>=21 && z<=27){height=(a-14)*.5f;return side+3;}
            height=0;return -1;
        }

        public static float Floor(float x,float z,int[] ruinTick)
        {
            int ward=WardAt(x,z,out float height);
            if(ward>=0)return ruinTick[ward]==0?height:0;
            int site=z>=10?2:x<0?0:1;
            if(ruinTick[site]!=0)return 0;
            float across=site==2?Abs(x):Abs(Abs(x)-18);
            float along=site==2?z-24:-z-14;
            if(across<=5 && Abs(along)<=4)return 6;
            return across<=2.5f && along>=-14 && along< -4?(along+14)*.6f:0;
        }
        // LadyChapel belongs to the static Ward, independent of Abbey collapse.
        static float ChapelCap(float a,float z,float margin)
        {
            if(Abs(z-29.5f)>.92f+margin)return 0;
            if(Abs(a-5.68f)<=.97f+margin)return 11.97f;
            if(Abs(a-9.18f)<=.97f+margin)return 9.27f;
            if(Abs(a-12.68f)<=.97f+margin)return 7.67f;
            return 0;
        }

        // Abbey/abbey.py shrine and Ward/district.py LadyChapel caps.
        // The gilded door is open below the crown, above the six metre choir.
        float Ledge(float x,float z)
        {
            float a=Abs(x);
            if(RuinTick[12]==0 && a<=5.5f && Abs(z-27)<=1.1f)
                return 21+(x>2.75f?.32f:1)*Max(0,3.35f-a*.618f);
            float cap=ChapelCap(a,z,0);
            if(cap>0)return cap;
            return WalkingFloor(x,z);
        }

        // Hold outside the face until the shoulders clear it. Keep kit-specific
        // jump physics in Y and carry only the change in footing in Deck.
        bool MantleStep(BattlePlayer p,float x,float z)
        {
            if(p.Hp<=0 || p.Stun>0 || p.Airborne || p.RootTicks>0 || p.Timeout<=0)
            {
                p.Mantle=p.GripTicks=0;
                return false;
            }
            if(p.Mantle==0 && p.GripTicks>0)
            {
                p.GripTicks--;
                float len=Length(p.MoveX,p.MoveZ);
                if(len<.1f || p.Y<=0 && p.Vertical<=0)return false;
                float dx=p.MoveX/len,dz=p.MoveZ/len;
                float tx=p.X+dx*.86f,tz=p.Z+dz*.86f;
                float top=Ledge(tx,tz);
                if(top<=ScarHeight(tx,tz)+.1f || top<=.4f || top<=p.Deck+.85f || top<=Ledge(x-dx*.85f,z-dz*.85f)+.85f)return false;
                p.LandingX=tx;p.LandingZ=tz;
                p.GripBase=p.Deck;p.GripX=x;p.GripZ=z;p.ClimbAge=0;
                p.Mantle=top;
                p.GripTicks=0;
            }
            if(p.Mantle<=0)return false;
            if(Ledge(p.LandingX,p.LandingZ)<p.Mantle-.01f || Length(p.X-x,p.Z-z)>1)
            {
                p.Mantle=0;
                return false;
            }
            // Ease into the climb, then pull across the lip as the feet clear.
            float span=p.Mantle-p.GripBase;
            float t=Min(1,++p.ClimbAge/Max(18,span/.18f));
            float lift=t*t*(3-2*t);
            float pull=Grade((t-.66f)/.34f);
            p.Deck=p.GripBase+span*lift;
            p.X=p.GripX+(p.LandingX-p.GripX)*pull;
            p.Z=p.GripZ+(p.LandingZ-p.GripZ)*pull;
            if(t>=1){p.Deck=p.Mantle;p.Mantle=0;}
            return true;
        }
        // Analytic collision for Blender Keep/build.py, Ward/district.py and Abbey/abbey.py.
        // The host tests a champion capsule. Camera probes may use a smaller margin.
        public bool CourtSolid(float x,float z,float feet,float height,float margin)
        {
            float a=Abs(x), head=feet+height;
            int side=x<0?3:7;
            for(int i=0;i<3;i++)
            {
                if(RuinTick[i]!=0)continue;
                float dx=Abs(x-SiteX(i)),dz=Abs(z-SiteZ(i));
                if(dx>6+margin || dz>15+margin)continue;
                float pier=feet>=5.4f?.51f:.91f;
                if(Abs(dx-4.44f)<pier+margin && Abs(dz-3.47f)<pier+margin && feet<6.68f)return true;
                if(dx<=5 && dz<=4 && feet<5.64f && head>5.33f)return true;
                float along=14+(z-SiteZ(i))*(i==2?1:-1);
                if(along< -margin || along>10+margin)continue;
                // Side entry into the stair slab. Preserve clearance beneath its high end.
                float top=along*.6f;
                if(along>.55f && dx<2.5f+margin && head>top-1.1f && feet<top-.36f)return true;
                if(Abs(dx-2.68f)>.44f+margin)continue;
                for(int j=0;j<3;j++)
                {
                    float post=.5f+4.25f*j;
                    if(Abs(along-post)<.54f+margin && feet<post*.6f+(j==1?.45f:2.1f))return true;
                }
            }
            if(a>=12 && a<48)
            {
                if(RuinTick[side]==0 && feet<7 &&
                    (Abs(a-23.3f)<.91f+margin || Abs(a-33.7f)<.91f+margin) &&
                    Abs(Abs(z+14)-2.64f)<.91f+margin)return true;
                for(int k=1;k<=3;k+=2)
                {
                    if(RuinTick[side+k]!=0)continue;
                    float h=k==1?6:10,dz=Abs(z-SiteZ(side+k));
                    if(feet<h+1.1f && Abs(Abs(a-40)-5)<1.04f+margin && Abs(dz-5)<1.04f+margin)return true;
                    if(feet>=h-.36f && feet<h+3 && Abs(a-45.43f)<.43f+margin && dz<5+margin)return true;
                }
                // Outer stairs have 0.92 m slabs and support posts on a 6 m pitch.
                for(int k=1;k<=3;k++)
                {
                    if(RuinTick[side+k]!=0)continue;
                    float run=k==1?z+34:k==2?z+6:a-14;
                    float width=k==3?Abs(z-24):Abs(a-40);
                    if(run<0 || run>(k==1?12:k==2?24:20) || width>3+margin)continue;
                    float level=k==2?6+run/6:run*.5f;
                    if(head>level-.92f && feet<level-.36f)return true;
                    if(Abs(width-2.95f)<.57f+margin && Abs((run%6)-.75f)<.57f+margin && feet<level+.45f)return true;
                }
            }
            if(z>24 && z<33)
            {
                float cap=ChapelCap(a,z,margin);
                if(cap>0 && feet<cap)return true;
                if(Abs(z-27)<1.12f+margin && a>2.39f-margin && a<6.13f+margin && feet<5.9f)return true;
                if(RuinTick[12]==0)
                {
                    if(Abs(z-27)<1.1f+margin && a>.74f-margin && a<5.5f+margin && feet<21)return true;
                    if(Abs(a-11.4f)<.78f+margin && Abs(z-28.75f)<1+margin && feet<14.84f)return true;
                    if(Abs(a-16.94f)<.78f+margin && Abs(z-30.48f)<1+margin && feet<10.84f)return true;
                }
            }
            return false;
        }

        // Sweep rolls and kit movement as well as ordinary strides. Slide along
        // a clear axis instead of cancelling movement against a wall.
        bool BlockedStride(float x,float z,float feet,float air,float height,float radius)
        {
            // The hill rises underneath the choir. Account for ground contact
            // this tick, including the current jump arc, before stepping uphill.
            if(RuinTick[2]==0 && Abs(x)<=5 && Abs(z-24)<=4 && feet<5.64f &&
                ScarHeight(x,z)+air+height>5.33f)return true;
            return CourtSolid(x,z,feet,height,radius);
        }

        void ConstrainCourt(BattlePlayer p,float x,float z)
        {
            const float height=1.65f,radius=.32f;
            if(RuinTick[2]==0 && Abs(x)<=5 && Abs(z-24)<=4 && p.Deck<3.68f)
                p.Y=Min(p.Y,3.68f-p.Deck);
            float dx=p.X-x,dz=p.Z-z,feet=p.Deck+p.Y;
            int pieces=(int)Ceiling(Max(Abs(dx),Abs(dz))/.16f);
            if(pieces==0)return;
            if(CourtSolid(x,z,feet,height,radius))return; // Allow recovery after displacement.
            bool hitX=false,hitZ=false;
            dx/=pieces;dz/=pieces;
            for(int j=0;j<pieces;j++)
            {
                if(!BlockedStride(x+dx,z,feet,p.Y,height,radius))x+=dx;else hitX=true;
                if(!BlockedStride(x,z+dz,feet,p.Y,height,radius))z+=dz;else hitZ=true;
            }
            // Keep the exact simulated stride when unobstructed.
            if(hitX)p.X=x;
            if(hitZ)p.Z=z;
        }

        void UpdateDeck(BattlePlayer p,float x,float z)
        {
            if((Trial==3 || Trial==0) && WalkTine(p))return;
            // Spend the same stride on the surface as on level ground. Preserve
            // the input heading and do not attenuate jumps, rolls or kit dashes.
            if(Trial==0 && p.Mantle<=0 && p.Y<=.01f && !p.Airborne && p.RollTicks==0)
            {
                float dx=p.X-x,dz=p.Z-z,step=Length(dx,dz);
                if(step>.0001f && step<.42f)
                {
                    float start=ScarHeight(x,z);
                    if(Abs(start-p.Deck)<.28f)
                    {
                        float rise=ScarHeight(p.X,p.Z)-start;
                        // A near-vertical cut is a wall, even at very small input speeds.
                        if(rise>.001f && Floor(p.X,p.Z,RuinTick)<=0)
                        {
                            // Test the face itself so a diagonal approach cannot
                            // reduce its apparent steepness. Allow downhill travel.
                            float gx=ScarHeight(p.X+.12f,p.Z)-ScarHeight(p.X-.12f,p.Z);
                            float gz=ScarHeight(p.X,p.Z+.12f)-ScarHeight(p.X,p.Z-.12f);
                            float slope=gx*gx+gz*gz,uphill=gx*dx+gz*dz;
                            if(slope>.444f*.444f && uphill>0)
                            {
                                // Keep the component along the bank, then check
                                // masonry and floor as for any other stride.
                                dx-=gx*uphill/slope;dz-=gz*uphill/slope;
                                step=Length(dx,dz);
                                if(step<.0001f){p.X=x;p.Z=z;return;}
                                rise=ScarHeight(x+dx,z+dz)-start;
                            }
                        }
                        float scale=step/Length(step,rise);
                        p.X=x+dx*scale;p.Z=z+dz*scale;
                    }
                }
            }
            if(MantleStep(p,x,z))return;
            ConstrainCourt(p,x,z);
            // Keep/build.py: 20 half-metre treads with 30 cm risers. The
            // six-metre platform behind them has an open passage below it.
            // Test the slope before falling back to the lower floor, even if
            // the hero started below the first riser in a fresh impact pit.
            int keep=p.Z>=10?2:p.X<0?0:1;
            float sx=SiteX(keep),dir=keep==2?1:-1;
            float toe=SiteZ(keep)-dir*14;
            float along=(p.Z-toe)*dir;
            float across=Abs(p.X-sx);
            // A foot still resting on the outer tread must not sink into its
            // closed side when the capsule centre crosses the visual edge.
            bool onEdge=across<=2.82f && p.Deck>=along*.6f-.35f;
            if(RuinTick[keep]==0 && (across<=2.5f || onEdge) && along>=0 && along<10)
            {
                float top=along*.6f;
                if(p.Deck+.35f<top)
                {
                    float previous=(z-toe)*dir;
                    bool embedded=Abs(x-sx)<=2.5f && previous>=0 && previous*.6f<3.2f;
                    if(embedded || top<=.5f && previous<=along)
                    {
                        // Step out of the pit before consuming uphill motion.
                        // Recover a hunter displaced inside the lower flight.
                        p.Z=z;
                        p.Deck=Min(top,p.Deck+.23f);
                        return;
                    }
                    // Slide along a closed side instead of tunnelling through.
                    // From the open landing, keep clearance under the high end.
                    if(Abs(x-sx)>2.5f)p.X=x;
                    else if(top<3.2f)p.Z=z;
                }
                else
                {
                    p.Deck=Max(top,p.Deck-.21f);
                    return;
                }
            }
            for(int i=0;i<RuinTick.Length;i++)
            {
                if(RuinTick[i]==0)continue;
                for(int j=0;j<3;j++)
                {
                    if(HuntTick-RuinTick[i]<StoneTime(j))continue;
                    float d=Length(p.X-StoneX(i,j),p.Z-StoneZ(i,j));
                    if(d>1.65f || p.Deck>1.8f)continue;
                    p.Deck=Min(1.45f,Min(p.Deck+.23f,(1.65f-d)*1.65f));
                    return;
                }
            }
            float h=Ledge(p.X,p.Z);
            if(h<.01f && p.Deck>0)
            {
                float a=Abs(p.X);
                if(a>=36.68f && a<=43.32f && p.Z>=-34 && p.Z<=18)
                {
                    float ramp=Floor(Min(43,Max(a,37))*Sign(p.X),p.Z,RuinTick);
                    if(ramp>0 && p.Deck>=ramp-.35f)h=ramp;
                }
                if(a>=14 && a<34 && Abs(p.Z-24)<=3.32f)
                {
                    float ramp=Floor(p.X,24,RuinTick);
                    if(ramp>0 && p.Deck>=ramp-.35f)h=ramp;
                }
            }
            if(h>p.Deck+.35f)
            {
                float a=Abs(p.X);
                // Walk under raised arches, but not through masonry. The south
                // gallery shafts are at +/-5 from the centre just like the north.
                int site=WardAt(p.X,p.Z,out _);
                bool pier=site>=0 && RuinTick[site]==0 && (site-3)%2==1 &&
                    Abs(Abs(a-40)-5)<.9f && Abs(Abs(p.Z-SiteZ(site))-5)<.9f;
                bool chapel=Abs(p.Z-29.5f)<=.92f && h>7;
                bool facade=h>=21 && a>.74f;
                if(pier || chapel || facade){p.X=x;p.Z=z;}
                h=WalkingFloor(p.X,p.Z);
                if(h>p.Deck+.35f)h=ScarHeight(p.X,p.Z);
            }
            // Never snap onto a tall face during a roll or on jump descent.
            if(h>p.Deck+.35f && h>ScarHeight(x,z)+.35f && p.Mantle==0)
            {
                p.X=x;p.Z=z;
                return;
            }
            p.Deck=Max(h,p.Deck-.21f);
        }
        static float Clamp(float value,float limit=21)=>Max(-limit,Min(limit,value));
        static float Down(float value)=>Max(0,value-Dt);
        static float Dx(float yaw)=>(float)Sin(yaw*Rad);
        static float Dz(float yaw)=>(float)Cos(yaw*Rad);
        static float Length(float x,float z)=>(float)Sqrt(x*x+z*z);
        static float Distance(BattlePlayer a,BattlePlayer b)=>Length(a.X-b.X,a.Z-b.Z);
        public const float ChompRange=3.6f;
        public const int ChompTicks=RatCombat.BiteTicks, DrillBiteTicks=RatCombat.DrillBiteTicks;
        // Keep authored contact at pose 32. Only compress the initial lift,
        // leaving the final downswing, contact hold and network pose IDs intact.
        public const int MaceLiftSkip=10, MaceAutoTicks=MaceAutoContact-MaceLiftSkip;
        public const int MaceQContact=66,MaceQEnd=162,MaceAutoContact=32,MaceAutoEnd=66,WardContact=48,WardEnd=192,ChargeFrame=39,MogMax=1200,FlexDuration=366;
        static readonly int[] DropTicks={0,132,157,182,206,231,256,281,306};
        public static float DropSeconds(BattlePlayer p)=>(FlexDuration-p.FlexTicks)/60f;
        public static int DropBeat(BattlePlayer p)
        {
            int i=8;
            while(i>0 && FlexDuration-p.FlexTicks<DropTicks[i])i--;
            return i;
        }
        public static float BeatAge(BattlePlayer p)=>(FlexDuration-p.FlexTicks-DropTicks[DropBeat(p)])/60f;
        public const float MaceReach=5,AuraRadius=4.5f,FaultLength=8f,FaultHalfWidth=1.8f,WardRadius=6.65f;
        static float ContactRadius(BattlePlayer q,float normal=.76f)
        {
            if(q.Id==0 || q.Structure)return 1.8f;
            return q.Champion!="joint"?normal:q.Id==-305?1.55f:2.32f;
        }

        // One world pose for the host and the visible striking hand. The off
        // hand waits behind the skyline and never becomes an invisible target.
        public bool ClawInReach=>Titan && Trial==0 && Strike>0 && !Mutating && !Reacting && finaleStart==0 && (!SecondClaw || cells[ActiveCell]>0) &&
            Age>=-LockLead && Age<ExposureTicks+14;
        int jawTick=int.MinValue;
        public V3 HammerTip { get { PoseJaw();return jawTip; } }
        internal V3 jawTip;
        internal Q3 jawTurn;
        V3 jawAxis;
        readonly V3[] armPath=new V3[25];
        static Q3 Turn(float yaw,float pitch,float roll)=>Q3.CreateFromYawPitchRoll(yaw*Rad,pitch*Rad,roll*Rad);
        static float Blend(float start,float end,float t)=>Grade((t-start)/(end-start));
        internal float HammerHeight=>SecondClaw?72:58;
        internal static float FallFraction(float age,int duration)
        {
            float t=Max(0,Min(1,1+age/duration));
            return t*t*(.35f+.65f*t);
        }
        internal void PoseJaw()
        {
            if(jawTick==HuntTick)return;
            jawTick=HuntTick;
            int side=Side;
            float age=SweepAttack?Age:Max(0,Age),release=age-ExposureTicks;
            float drag=Blend(0,10,age),punch=Blend(-1,2,age)-Blend(4,17,age);
            float tear=Blend(-17,0,release)-Blend(0,7,release),lift=Blend(0,11,release);
            float wrench=(float)Sin(age*.14f)*Blend(12,27,age)*(1-lift);
            float recoil=age>0?(float)(Sin(age*.51f)*Exp(-age*.095f)):0;
            float free=1-(float)Pow(Max(0,Min(1,1+age/21)),4);
            float retreat=Blend(0,27,release);
            float pitch=(SweepAttack?6+7*free:46)-18*punch-4*drag+3*wrench+13*tear-19*lift;
            float yaw=(side>0?180:0)-Heading+(Pattern==3?1:side)*(-20*free+8*drag+9*tear-28*lift);
            jawTurn=Turn(yaw,0,-pitch)*Turn(0,side*(-21*free+12*punch+4*wrench-18*tear+32*lift),0);
            var target=new V3(AimX,AimY,AimZ);
            var offset=new V3(side*(43*retreat+11*free-.48f*drag+.32f*tear+4*lift),
                19*retreat+6*free+(SweepAttack?.93f-1.28f*punch:.32f-3.78f*punch)-.15f*drag+.44f*recoil+8*lift,
                .38f+18*retreat+7*free+.18f*wrench+5*lift);
            jawTip=target+V3.Transform(offset,Turn(-Heading,0,0));
            if(SweepAttack)
            {
                float rake=Blend(-42,0,age),line=1-Blend(-14,0,age);
                var guard=target+new V3(side*(10-6*rake),4+2*rake,23-12*rake);
                jawTip=V3.Lerp(jawTip,guard,line)+new V3(side*16,7,8)*Blend(0,26,age);
                jawTurn=Q3.Slerp(jawTurn,Turn(side>0?211:-31,0,-6),line);
            }
            else
            {
                float fold=Blend(0,16,age)*(1-Blend(0,12,release));
                jawTip=V3.Lerp(jawTip,target-V3.UnitY*.57f,release<0?1:fold);
                jawTurn=Q3.Slerp(jawTurn,Turn(side>0?180:0,0,-9),fold);
            }
            if((!SweepAttack && Age<0) || release>0)
            {
                if(Age<0)
                {
                    float fall=FallFraction(Age,LockLead);
                    jawTip=V3.Lerp(target+V3.UnitY*HammerHeight,jawTip,fall);
                    jawTurn=Q3.Slerp(Turn(side>0?180:0,0,-66),jawTurn,fall);
                }
                else
                {
                    float clock=HuntTick*.023f+side*1.4f;
                    float breath=(float)Sin(clock),flex=(float)Cos(.77f*clock);
                    var home=new V3(38+side*(73+3*breath),51+3*flex,156);
                    var rest=Turn((side>0?180:0)-side*(18+6*flex),6*flex,-12+4*breath);
                    var socket=new V3(29.98f,.14f,0);
                    home=V3.Lerp(home,jawTip-V3.Transform(socket,jawTurn),1-retreat)+
                         new V3(side*7,2,1)*(float)Sin(PI*(1-retreat));
                    jawTurn=Q3.Slerp(rest,jawTurn,1-retreat);
                    jawTip=home+V3.Transform(socket,jawTurn);
                }
            }
            jawAxis=V3.Transform(-V3.UnitX,jawTurn);
            // TitanReach's wrist-to-elbow Bezier. Index by authored metres
            // (station * 240), not by stretched world distance along the arm.
            var wrist=jawTip+jawAxis*28.18f-V3.Transform(V3.UnitY*.14f,jawTurn);
            var shoulder=Side<0?new V3(50,182,337):new V3(173,176,350);
            float span=V3.Distance(shoulder,wrist),load=free-.64f*punch+.44f*lift-.31f*tear;
            var a=wrist+jawAxis*Min(62,span*.18f);
            var elbow=V3.Lerp(wrist,shoulder,.43f)+new V3(side*(.27f+.044f*load),-.09f+.145f*load,-.071f)*span;
            var c=elbow-(shoulder-wrist)*.084f;
            for(int i=0;i<armPath.Length;i++)
            {
                float t=i/(float)(armPath.Length-1),u=1-t;
                armPath[i]=wrist*(u*u*u)+a*(3*u*u*t)+c*(3*u*t*t)+elbow*(t*t*t);
                float sky=Max(0,Min(1,(t*.46f-.105f)/.285f));
                armPath[i].Y+=95*sky*sky;
            }
        }

        const float ArmStep=.46f*240/24;
        public V3 JawPoint(float run)
        {
            PoseJaw();
            if(run<=30)return jawTip+jawAxis*run;
            float f=Min(armPath.Length-1,(run-30)/ArmStep);
            int i=Min((int)f,armPath.Length-2);
            return V3.Lerp(armPath[i],armPath[i+1],f-i);
        }
        internal float ClawRun(float x,float z)
        {
            PoseJaw();
            float run=((x-jawTip.X)*jawAxis.X+(z-jawTip.Z)*jawAxis.Z)/Max(.001f,1-jawAxis.Y*jawAxis.Y);
            if(run<=30)return run;
            float best=float.MaxValue,result=30;
            for(int i=1;i<armPath.Length;i++)
            {
                var a=armPath[i-1];var v=armPath[i]-a;
                float dx=x-a.X,dz=z-a.Z;
                float t=Max(0,Min(1,(dx*v.X+dz*v.Z)/Max(.001f,v.X*v.X+v.Z*v.Z)));
                dx-=v.X*t;dz-=v.Z*t;
                float d=dx*dx+dz*dz;
                if(d<best){best=d;result=30+(i-1+t)*ArmStep;}
            }
            return result;
        }
        internal float ClawCross(float x,float z)
        {
            float run=ClawRun(x,z);
            var center=JawPoint(run);
            var axis=run<=30?jawAxis:JawPoint(run+.1f)-JawPoint(run-.1f);
            return Side*((z-center.Z)*axis.X-(x-center.X)*axis.Z)/Max(.001f,Length(axis.X,axis.Z));
        }
        internal float ClawHeight(float run)=>JawPoint(run).Y;
        internal int ClawPlate(float x,float z)=>Max(0,Min(7,(int)(ClawRun(x,z)/PlateLength)));

        // Project each attack onto the planted blade. Keep a single combatant
        // and damage ledger even when one swing intersects the tip and shaft.
        public V ContactPoint(BattlePlayer q,float x,float z)
        {
            var tip=new V(q.X,q.Z);
            if(!Titan || q!=Claw || Trial==3 && BridgeDown && OnTine)return tip;
            if(Trial==0)
            {
                if(!ClawInReach)return new V(100,100);
                float run=Max(0,ClawRun(x,z));
                var center=JawPoint(run);
                var delta=new V(x-center.X,z-center.Z);
                // ContactRadius already accounts for 1.8 m. Bring the proxy
                // to the visible flank of the much broader palm and forearm.
                float edge=Max(0,ArmWidth(run)-1.8f);
                return new V(center.X,center.Z)+delta*Min(1,edge/Max(.001f,delta.Length()));
            }
            if(!Exposed)return tip;
            // Match the eight-degree settling twist and the steeper overhead.
            float drag=Min(1,Age*.1f);
            float arc=Pattern==3?1:Pattern==2?-1:Side;
            float yaw=Heading-arc*8*drag;
            var axis=Side*new V(Dz(yaw),Dx(yaw));
            float reach=BridgeDown?18:SweepAttack?20:5;
            if(BridgeDown)axis=new V(Side,0);
            return tip+axis*Max(0,Min(reach,V.Dot(new V(x,z)-tip,axis)));
        }

        float ContactDistance(BattlePlayer q,float x,float z)=>V.Distance(ContactPoint(q,x,z),new V(x,z));

        // Closest point on the telegraphed rectangle against the target disc.
        internal static bool FaultArea(BattlePlayer p,BattlePlayer q)
        {
            return FaultArea(p,q,new V(q.X,q.Z));
        }
        static bool FaultArea(BattlePlayer p,BattlePlayer q,V point)
        {
            float x=point.X-p.X,z=point.Y-p.Z,dx=Dx(p.Aim),dz=Dz(p.Aim);
            float along=x*dx+z*dz,side=Abs(x*dz-z*dx);
            float a=Max(0,Max(-along,along-FaultLength)),b=Max(0,side-FaultHalfWidth);
            float radius=ContactRadius(q);
            return a*a+b*b<=radius*radius;
        }
        public const int GuardCapacity=240, GuardDelay=120, ClashDuration=75;

        static void InterruptForRoll(BattlePlayer p)
        {
            // Release the pose, never refund a spell or a hit already delivered.
            if(p.SwordKit!=null)
            {
                p.SwordKit.CancelForGuard();
                p.Cd[0]=(float)p.SwordKit.AttackCd;
                p.EFrame=-1;p.WaitTicks=p.Charges=p.SlamTicks=p.Grove=0;
                p.Smash=p.Heavy=p.Hurl=0;
            }
            if(p.MaceWindup || p.MacePlanted)p.Cd[0]=0;
            p.MaceFrame=p.SipFrame=-1;p.ChainWindow=0;
            p.ChainedQ=p.DivineStrike=p.FastCut=false;
            p.Skill=0;p.Pending=p.Pose=0;
        }

        public const int RollDuration=32,RollSafe=19,RollRecharge=60;
        const int RollTravel=26;
        public const float RollDistance=6.3f;
        public bool CanRoll(BattlePlayer p)=>p.RollCooldown==0 && p.Timeout>0 && p.Hp>0 &&
            p.Stun<=0 && p.RootTicks<=0 && !p.Airborne && p.Y<=.001f && p.Vertical<=0 &&
            !p.Protected && p.Mantle<=0 && p.Build!=null && (Practice || p.Augments.Count>0) &&
            p.Leap==0 && p.SwordKit?.Vaulting!=true && p.SwordKit?.AirCatch!=true;

        void TickRoll(BattlePlayer p)
        {
            if(p.RollTicks>0)
            {
                p.RollTicks--;
                // A fresh tap commits before this tick's contacts. Holding LMB
                // across the dodge must not silently remove its protection.
                if(p.Click && p.Timeout>0 && p.Stun<=0 && p.Cd[0]<=Dt && p.Hp>0)
                {
                    p.RollTicks=0;
                    p.Yaw=p.InputYaw;
                    sendTimer=0;
                }
            }
            if(p.RollCooldown>0)p.RollCooldown--;
            bool pressed=p.RollRequested;
            p.RollRequested=false;
            if(!pressed || !CanRoll(p))return;
            InterruptForRoll(p);
            float d=Length(p.PressX,p.PressZ);
            p.RollX=d>.08f?p.PressX/d:Dx(p.PressYaw);
            p.RollZ=d>.08f?p.PressZ/d:Dz(p.PressYaw);
            p.RollTicks=RollDuration;p.RollCooldown=RollRecharge;
            p.Crouching=false;
            p.GripTicks=p.AttackBuffer=p.RecoveryTicks=p.RecoveryCast=0;
            p.ThrowPoint=p.RecoveryPoint=null;
            sendTimer=0;
        }

        // Crossfade the last five travel ticks into each champion's actual motor.
        // Neutral input still completes the original roll without extra distance.
        public static float RollRunWeight(int ticks)
        {
            float u=Max(0,Min(1,(RollDuration-ticks-RollTravel+6)/5f));
            return u*u*(3-2*u);
        }
        static float RunWeight(BattlePlayer p)=>p.Timeout>0 && p.MoveX*p.MoveX+p.MoveZ*p.MoveZ>.0001f?
            RollRunWeight(p.RollTicks):0;

        public static float RollDelta(int age)
        {
            float a=Min(1,age/(float)RollTravel),b=Min(1,(age+1)/(float)RollTravel);
            return RollDistance*(b*b*(3-2*b)-a*a*(3-2*a));
        }

        void AdvanceRoll(BattlePlayer p)
        {
            float delta=RollDelta(RollDuration-p.RollTicks);
            if(p.Rat!=null)Daniel(p,false);
            if(p.SwordKit!=null)
            {
                p.SwordKit.PauseLaneCast();
                p.SwordKit.AttackCd=p.Cd[0];
            }
            if(p.Stun>0 || p.RootTicks>0 || p.Airborne){p.RollTicks=0;return;}
            p.X=Clamp(p.X+p.RollX*delta,p.Width);
            p.Z=Clamp(p.Z+p.RollZ*delta,p.Depth);
            p.Speed=delta/Dt;
            p.Yaw=(float)Atan2(p.RollX,p.RollZ)/Rad;
        }

        // The normal respawn snapshot carries elapsed rescue time for a fallen hunter.
        public const float RescueSeconds=2,RescueReach=3;
        internal void DownHunter(BattlePlayer p,bool exhausted=false)
        {
            if(!Titan || p.Build==null || Winner>=0 || (!exhausted && Invulnerable(p)))return;
            p.Deck=WalkingFloor(p.X,p.Z);
            p.Hp=p.Respawn=p.Speed=p.Y=p.Vertical=0;
            p.RollTicks=p.Command=p.GripTicks=0;p.Mantle=0;
            p.Deaths++;
            p.RidingTine=false;
            sendTimer=0;
            if(!Players.Exists(q=>q.Build!=null && (q.Hp>0 || q.TabDown>0)))Winner=1;
        }

        static bool Helping(BattlePlayer ally,BattlePlayer fallen)=>
            ally.Build!=null && ally.Hp>0 && ally.Timeout>0 && ally.Y<.15f && ally.Stun<=0 &&
            ally.RollTicks==0 && ally.Speed<.75f && !ally.Attack && !ally.Jump && ally.Command==0 &&
            ally.Pose<=0 && ally.Flash<=0 && Abs(ally.Deck-fallen.Deck)<1.65f &&
            Distance(ally,fallen)<=RescueReach;

        void TickRescues()
        {
            foreach(var fallen in Players)
            {
                if(fallen.Build==null || fallen.Hp>0 || fallen.TabDown>0)continue;
                fallen.Deck=WalkingFloor(fallen.X,fallen.Z);
                bool helping=false;
                foreach(var ally in Players)
                    if(Helping(ally,fallen)){helping=true;break;}
                fallen.Respawn=helping?fallen.Respawn+Dt:Max(0,fallen.Respawn-2*Dt);
                if(fallen.Respawn<RescueSeconds-.0001f)continue;
                fallen.Spawn(true);
                fallen.Hp=fallen.MaxHp*.45f;
                fallen.Shield=fallen.MaxHp*.12f;
                sendTimer=0;
            }
        }

        void Simulate(BattlePlayer p)
        {
            if(p.StormCharge>0 && (p.Hp<=0 || p.RollTicks>0 || p.Stun>0 || p.Timeout<=Dt))
                p.StormCharge=0;
            if(p.Spewing && (!p.HoldQ || p.RollTicks>0 || p.Stun>0 || p.Timeout<=Dt || !CanSpew(p)))StopSpew(p);

            if(p.Hp<=0)
            {
                if(p.TabDown>0)return;
                p.GlideTicks=p.ChudTicks=p.BellTicks=0;
                p.Respawn=Down(p.Respawn);
                if(p.Respawn<=0) p.Spawn();
                return;
            }
            if(!Practice && p.Build!=null && p.Augments.Count==0)
            {
                // Gate each player independently, including remote movement and dash packets.
                p.X=p.BaseX;p.Z=p.BaseZ;p.Speed=0;
                p.Command=0;p.Attack=p.Spin=p.Click=p.Jump=p.BufferedQ=false;
                p.ThrowPoint=null;
                return;
            }
            if(p.Champion=="kaiser")AdvanceMog(p);
            if(p.Champion!="kaiser" && p.SwordKit==null)
            {
                if(p.AttackBuffer>0)p.AttackBuffer--;
                if(p.Click && (p.Rat==null || p.Rat.N.Drag<=0))p.AttackBuffer=8;
                if(p.Timeout==0)p.AttackBuffer=0;
                if(p.Rat==null)p.Click=false;
            }
            if(p.Divine && --p.MogTicks<=0){p.Divine=false;p.MogTicks=0;}
            if(p.RollTicks>0)
            {
                p.Command=0;
                p.Jump=p.Click=p.Spin=p.Attack=p.BufferedQ=false;
                p.AttackBuffer=p.RecoveryTicks=0;
            }
            if(p.rupture>0)AdvanceFault(p);
            if(p.slam?.Active==true)AdvanceSlam(p);
            if(p.Build!=null){p.Build.Tick(Dt);p.Augments.Tick(p);}
            p.Chill=Down(p.Chill); p.Stun=Down(p.Stun); p.Slow=Down(p.Slow); p.Flash=Down(p.Flash);
            if(p.GlideTicks>0)p.GlideTicks--;
            if(p.ChudTicks>0)p.ChudTicks--;
            if(p.Missile && p.Cd[0]<=Dt)p.Missile=false;
            if(p.BellTicks>0 && --p.BellTicks==BattlePlayer.BellDuration-BattlePlayer.BellContact)
                BellImpact(p);
            if(p.Champion=="zombiebrick")TickBricks(p);
            p.Buff=Down(p.Buff); p.ShieldTime=Down(p.ShieldTime); p.Pose=Down(p.Pose);
            if(p.Canopy>0)
            {
                p.Canopy=Down(p.Canopy);
                if(p.Canopy<Dt*.5f)
                {
                    p.Canopy=p.Bark=0;
                    unchecked {p.Burst++;}
                    foreach(var q in Targets)
                        if(q.Team!=p.Team && q.Hp>0 && !q.Structure && !q.Protected &&
                           ContactDistance(q,p.X,p.Z)<=4.5f)Hurt(p,q,180,true,3,briar:BriarImpact.Canopy);
                }
            }
            if(p.ShieldTime<=0) p.Shield=0;
            if(p.Pose<=0 && p.MaceFrame<0) p.Skill=0;
            for(int i=0;i<5;i++) p.Cd[i]=Down(p.Cd[i]);
            if(p.Burn>0)
            {
                p.Burn=Down(p.Burn);
                Hurt(p.FireFrom,p,45*Dt,false,section:burningPlate);
                if(p.Hp<=0) return;
            }
            if(Titan && p==Claw)
            {
                // Damage over time uses the normal kit clock. The limb stays grounded.
                p.Y=p.Speed=0;p.AirTicks=0;p.BriarLaunch=false;
                return;
            }
            bool launched=AdvanceLaunch(p);
            if(p.Pending>0)
            {
                if(p.ChompWindup)
                {
                    p.OriginX=p.X;p.OriginZ=p.Z;
                    p.Aim=p.Yaw=p.InputYaw;
                }
                p.Pending=p.ChompWindup && p.Pending<=Dt+.000001f?0:Down(p.Pending);
                if(p.Pending<=0)
                {
                    Bite(p);
                    if(p.ClashTicks>0)return;
                }
            }
            if(!launched)
            {
                p.Vertical-=22*Dt;
                p.Y=Max(0,p.Y+p.Vertical*Dt);
            }
            p.Speed=0;
            p.Timeout=Down(p.Timeout);
            if(p.Id==-100)return;
            if(p.RollTicks>0)
            {
                if(p.Stun>0 || p.RootTicks>0 || p.Airborne || RunWeight(p)==0){AdvanceRoll(p);return;}
            }
            if(p.Champion=="kaiser")
            {
                p.Crouching=p.LowHeld && p.Timeout>0 && !p.Airborne && p.Y<=0 && !p.Jump && p.GuardTicks==0 && p.Stun<=0;
                if(p.FlexTicks>0)p.FlexTicks--;
                // Transformation is orthogonal to the attack clock. Never restart the
                // swing, consume its buffered follow-up, or replace the current aim.
                if(p.Command==3 && p.Stun<=0 && !p.Airborne && p.Timeout>0)
                {
                    p.Command=0;
                    if(p.CanFlex && p.Build.Spend(3))
                    {
                        p.CanUndo=false;p.Divine=true;p.FlexTicks=FlexDuration;
                        p.CanHits=0;p.CanAge=60;
                        if(p.MaceWindup)p.DivineStrike=true;
                    }
                }
                if(p.AttackBuffer>0)p.AttackBuffer--;
                if(p.Click)p.AttackBuffer=P.PickleCombat.BufferTicks+1;
                p.Click=false;
                if(p.Timeout==0)p.AttackBuffer=0;
                // Let even the first swing feed Q. Queue during the arc, never erase contact.
                if(p.Command==1 && p.Cd[1]<=0 && p.MaceSwing>=1 && p.MaceSwing<=2 &&
                    p.MaceWindup && p.Timeout>0 && !p.Sipping)
                {
                    p.RecoveryCast=1;p.RecoveryTicks=MaceAutoTicks+2;p.Command=0;
                }
                if(p.ChainWindow>0 && p.Stun<=0 && !p.Airborne && p.Timeout>0 && !p.Sipping &&
                    p.Cd[1]<=0 && (p.Command==1 || p.Command==0 && p.RecoveryCast==1 && p.RecoveryTicks>0))
                {
                    p.Yaw=p.InputYaw;
                    p.Command=p.RecoveryTicks=0;
                    Cast(p,1);
                    return;
                }
                if(p.MaceFrame>=0 && AdvanceMace(p))return;
            }
            BufferRecovery(p);
            if(p.Rat!=null){Daniel(p,launched);return;}
            if(p.Champion=="pickle"){Sword(p);return;}
            if(p.Stun>0 || p.Timeout==0)
            {
                p.Jump=false; p.Command=0;
                return;
            }
            if(p.Jump && p.Y==0 && p.RootTicks==0) p.Vertical=9;
            p.Jump=false;
            bool sprint=p.Sprint;
            float pace=p.Champion=="kaiser"?(p.Crouching?2.35f:sprint?8.4f:4.4f):(sprint?12:8);
            if(p.Champion=="burger")
            {
                p.Crouching=p.LowHeld && p.Y<=0 && p.Vertical<=0;
                if(p.GlideTicks>0)pace=8*1.55f;
                if(p.Crouching)pace*=.54f;
            }
            if(p.SurfTicks>0)pace=16;
            Move(p,pace*(p.Buff>0 || p.Overdrive?1.25f:1));
            int choice=p.Command;
            p.Command=0;
            if(p.SurfTicks>0)SurfRoad(p);
            if(p.Champion=="zombiebrick" && p.Pending<=0)
            {
                if(choice==3 && p.Cd[3]<=0){CastBrick(p,3);choice=0;}
                if(p.StormCharge>0)
                {
                    p.AttackBuffer=0;
                    if(p.HoldQ)p.StormCharge=Min(BattlePlayer.FullStorm,p.StormCharge+1);
                    else
                    {
                        bool charged=p.StormCharge>=BattlePlayer.HoldThreshold && p.Bricks>=3;
                        CastBrick(p,0,charged);
                        p.StormCharge=0;
                    }
                    return;
                }
                if(choice==0 && p.HoldQ && p.Cd[0]<=0 && p.PawTicks==0 && p.BrickRecall==0 && p.Bricks>=3)
                {
                    p.StormCharge=1;p.AttackBuffer=0;sendTimer=0;
                    return;
                }
            }
            if(p.Champion=="burger" && (p.Spewing || choice==1))
            {
                bool fire=p.Attack || p.AttackBuffer>0;
                if(p.Spewing)Spew(p);
                else Cast(p,1);
                if(fire && p.Cd[0]<=0)Cast(p,0);
                return;
            }
            if(p.Pending>0) return;
            if(choice>0 && p.Cd[choice]<=0) Cast(p,choice);
            else if((p.Attack || p.AttackBuffer>0) && p.Cd[0]<=0) Cast(p,0);
        }

        // Match the source tap grace window. A stun still blocks every new cast.
        // Preserve ground-target coordinates because Sword clears input each step.
        static void BufferRecovery(BattlePlayer p)
        {
            bool spellLock=p.Champion=="kaiser" && (p.MacePlanted || p.MaceWindup || p.Skill>0 && p.Skill<5 && p.Pose>0);
            if(p.Timeout==0 || p.Command!=0)p.RecoveryTicks=0;
            if((p.Stun>0 || spellLock) && p.Command!=0 && p.Timeout>0)
            {
                p.RecoveryCast=p.Command;
                p.RecoveryRange=p.ThrowRange;
                p.RecoveryPoint=p.ThrowPoint;
                p.RecoveryTicks=spellLock?28:
                    p.Champion=="pickle" && p.Command==4?23:13;
                p.Command=0;
                p.BufferedQ=false;
            }
            else if(p.RecoveryTicks>0)
            {
                if(p.Stun<=0 && !spellLock)
                {
                    p.Command=p.RecoveryCast;
                    p.ThrowRange=p.RecoveryRange;
                    p.ThrowPoint=p.RecoveryPoint;
                    p.RecoveryTicks=0;
                }
                else p.RecoveryTicks--;
            }
        }

        // Boots and augments. Augments cap themselves; the combined bonus stays below +50%.
        internal static float Haste(BattlePlayer p)=>Min(1.5f,p.Augments.Haste*(1+(p.Build?.Haste??0)*.01f));
        static void Move(BattlePlayer p,float pace)
        {
            if(p.Timeout==0 || p.RootTicks>0)return;
            pace*=(p.Slow>0?.55f:p.Chill>0?.72f:1)*Haste(p);
            float magnitude=Length(p.MoveX,p.MoveZ);
            p.Speed=Min(1,magnitude)*pace;
            p.X=Clamp(p.X+p.MoveX/Max(1,magnitude)*Dt*pace,p.Width);
            p.Z=Clamp(p.Z+p.MoveZ/Max(1,magnitude)*Dt*pace,p.Depth);
        }

        public Func<float,float,bool> CanStand;
        void Sword(BattlePlayer p)
        {
            var kit=p.SwordKit;
            kit.LaneLevel=p.Level;
            // Freeze the committed pose, including its pending contact. Do not replay
            // Events or spend a new command while the host counts down the launch.
            if(p.Stun>0 && !kit.Protected)
            {
                p.Command=0;p.Spin=p.Click=p.Jump=p.BufferedQ=false;
                p.ThrowPoint=null;
                kit.PauseLaneCast();
                p.Cd[0]=(float)kit.AttackCd;
                p.Cd[1]=kit.Life>0?kit.HeavyCd/60f:(float)kit.Cd[0];
                p.Cd[2]=kit.Life>0?kit.HurlCd/60f:(float)kit.Cd[1];
                p.Cd[3]=kit.Life>0?kit.LeapCd/60f:(float)kit.Cd[2];
                p.Cd[4]=(float)kit.Cd[3];
                return;
            }
            p.Yaw=p.InputYaw;
            bool leap=kit.Life>0 && p.Command==3;
            if((p.Command==2 || leap) && !kit.Protected && kit.EFrame<0)
            {
                var start=new V(p.X,p.Z);
                var target=p.ThrowPoint??start+new V(Dx(p.Yaw),Dz(p.Yaw))*(leap?P.PickleCombat.LeapRange:kit.Life>0 && p.ThrowRange==0?14:p.ThrowRange);
                {
                    var delta=target-start;
                    float reach=kit.Life==0?P.PickleCombat.LaneReach:leap?P.PickleCombat.LeapRange:P.PickleCombat.HurlRange;
                    if(delta.LengthSquared()>reach*reach)
                        target=start+V.Normalize(delta)*reach;
                    target=new V(Clamp(target.X,p.Width),Clamp(target.Y,p.Depth));
                }
                if(!(Abs(target.X)<=p.Width && Abs(target.Y)<=(p.Depth)) || (CanStand!=null && !CanStand(target.X,target.Y)))
                    p.Command=0;
                else p.ThrowPoint=target;
            }
            // Instant abilities run alongside the sword animation and never replace
            // its Cast sequence number, even if both inputs arrive on the same tick.
            if(p.Timeout>0 && !kit.Transformed)
            {
                if(p.Command==3)
                {
                    if(kit.Cd[2]<=Dt+1e-6)
                    {
                        p.Canopy=3;p.Bark=p.Build.Support(.15f*p.MaxHp);
                        kit.Cd[2]=10+Dt;
                    }
                    p.Command=0;
                }
            }
            // A late tap during a basic should not disappear before the blade lands.
            if(!kit.Transformed && kit.Action==P.ActionId.Blade &&
                p.Command==4 && kit.Cd[3]<=0 && kit.Wind>0)
            {
                p.RecoveryCast=p.Command;
                p.RecoveryTicks=1;
                p.RecoveryPoint=null;
                p.Command=0;
            }
            bool live=p.Timeout>0;
            var input=new P.Command{
                Move=live?new V(p.MoveX,p.MoveZ):V.Zero,Aim=new V(Dx(p.Yaw),Dz(p.Yaw)),
                ThrowPoint=p.ThrowPoint,ThrowRange=p.ThrowRange,Rooted=p.RootTicks>0,Stunned=p.Stun>0,Slow=1-(1-(p.Slow>0?.45f:p.Chill>0?.28f:0))*Haste(p),
                // A press and release can arrive together between simulation ticks.
                Spin=live && p.Spin,RepeatAttack=p.Bot,Attack=live && p.RecoveryTicks==0 && (p.Attack||p.Click) && !(p.Bot && kit.Charging && kit.ChargeAge>=P.PickleCombat.BotHoldTicks),Click=live&&p.Click,Sprint=p.Sprint,Jump=live&&p.Jump&&p.Y==0,
                Cast=live?(P.Button)p.Command:P.Button.None
            };
            kit.Position=new V(p.X,p.Z);
            kit.HealthCap=(int)p.MaxHp;
            kit.Hp=p.Hp>0?Max(1,(int)Math.Floor(p.Hp)):0;
            // Let Warden's own Burst resolve its circular hit areas and status effects.
            const int proxyHealth=int.MaxValue;
            var targets=Array.Empty<P.Enemy>();
            if(kit.Leap==1 || kit.Smash==23 || kit.Heavy==P.PickleCombat.HeavyImpact+1 || kit.Hurl==P.PickleCombat.HurlImpact+1)
            {
                targets=Targets.FindAll(q=>q.Team!=p.Team && q.Hp>0 && !q.Protected)
                    .ConvertAll(q=>new P.Enemy(q.Id,ContactPoint(q,p.X,p.Z)){Hp=proxyHealth,Height=q.Y,Radius=ContactRadius(q,.8f),Boss=q.Id==0}).ToArray();
            }
            kit.Step(input,targets);
            p.Hp=Min(p.MaxHp,p.Hp+kit.HealTick);
            p.SpinTicks=kit.SpinTicks;p.Grove=kit.Grove;p.Ritual=kit.Ritual;p.Life=kit.Life;p.Return=kit.Return;
            p.Leap=kit.Leap;p.Smash=kit.Smash;p.Heavy=kit.Heavy;p.Hurl=kit.Hurl;p.CatchAge=kit.CatchAge;
            p.Yaw=p.GuardTicks>0?p.InputYaw:(float)Atan2(kit.Forward.X,kit.Forward.Y)/Rad;
            p.ThrowPoint=null;
            p.Command=p.BufferedQ?1:0;p.BufferedQ=false;p.Jump=p.Click=p.Spin=false;
            var dest=kit.Position;
            if(kit.Action==P.ActionId.Blade && kit.Combo==5 && kit.BladeAge<18)
            {
                // Stop the lunge at blade range instead of crossing a point-blank victim.
                foreach(var q in Targets)
                {
                    if(q.Team==p.Team || q.Hp<=0 || q.Protected)continue;
                    var delta=new V(q.X-p.X,q.Z-p.Z);
                    if(V.Dot(delta,kit.Forward)>=0 && delta.LengthSquared()<1.45f*1.45f)
                    {dest=new V(p.X,p.Z);break;}
                }
                if(CanStand!=null && !CanStand(dest.X,dest.Y))dest=new V(p.X,p.Z);
                kit.Position=dest;
            }
            p.Speed=Min(15,Length(dest.X-p.X,dest.Y-p.Z)/Dt);
            p.X=Clamp(dest.X,p.Width);p.Z=Clamp(dest.Y,p.Depth);
            if(p.AirTicks==0 && p.Stun<=0)p.Y=(float)kit.Height;
            if(p.Grove==P.PickleCombat.ChannelTicks || p.Ritual==P.PickleCombat.RitualTicks || p.Leap==45 || p.Smash==52 || p.Heavy==P.PickleCombat.HeavyTicks || p.Hurl==P.PickleCombat.HurlTicks)
            {
                p.Skill=p.Grove>0 || p.Leap>0?3:p.Ritual>0?4:p.Hurl>0?2:p.Heavy>0?1:5;
                p.Cast++;p.Pose=.45f;
            }
            else if(kit.EFrame==0 || kit.QFrame==0 || kit.QFrame==55 || kit.QFrame==94 ||
                (kit.Vaulting && kit.QFrame==P.PickleCombat.CatchHit && !p.Vaulting) ||
                kit.Action==P.ActionId.Blade && kit.Elapsed==0)
            {
                p.Skill=kit.EFrame==0?2:kit.QFrame>=0?1:5;
                p.Cast++;p.Pose=(float)kit.AttackCd;
            }
            if(p.Stun>0)p.Skill=0;
            p.Cd[0]=(float)kit.AttackCd;
            p.Cd[3]=kit.Life>0?kit.LeapCd/60f:(float)kit.Cd[2];p.Cd[4]=(float)kit.Cd[3];
            p.Cd[1]=kit.Life>0?kit.HeavyCd/60f:(float)kit.Cd[0];
            p.Cd[2]=kit.Life>0?kit.HurlCd/60f:(float)kit.Cd[1];
            p.EFrame=kit.EFrame;p.WaitTicks=kit.WaitTicks;p.SwordPoint=kit.Hurl>0?kit.HurlTarget:kit.Leap>0?kit.LeapTarget:kit.AimPoint;
            if(kit.EFrame>=0){p.Skill=2;p.Pose=(float)kit.AttackCd;}
            p.NextQ=kit.NextQ;p.Stage=kit.Stage;p.Window=kit.Window;
            p.SlamTicks=kit.Action==P.ActionId.Blade && kit.Combo==4?kit.ChargeAge:0;
            p.Charges=kit.Embedded?2:kit.Charging?1:0;
            p.Flowing=kit.Flowing;p.FromLeft=kit.FromLeft;p.FastThird=kit.FastThird;p.Combo=kit.Combo;p.VisualStroke=kit.VisualStroke;p.Vaulting=kit.Vaulting;p.VaultWindow=kit.VaultWindow;
            p.DiveZoom=kit.DiveZoom;
            if(kit.Transformed)
            {
                foreach(var t in targets)
                {
                    if(t.Hp==proxyHealth)continue;
                    var q=Targets.Find(other=>other.Id==t.Id);
                    if(Titan && Trial==0 && q==Claw && !ReachJaw(p))continue;
                    Hurt(p,q,proxyHealth-t.Hp,true,kit.Hurl>0?2:kit.Heavy>0?1:kit.Leap==0 && kit.Smash==0?3:0);
                    if(t.RootTicks>0 && q.Hp>0)q.Bind.Root();
                    if(q.Id==0 || q.Hp<=0)continue;
                    if(t.Air>0)Launch(q,(int)Round(t.Air*60));
                    q.Chill=Max(q.Chill,(float)t.Slow);
                }
                return;
            }
            foreach(var e in kit.Events)
            {
                int beat=e.Kind==P.ActionId.Blade?0:e.Kind==P.ActionId.Fault?1:e.Kind==P.ActionId.Spin?2:e.Kind==P.ActionId.Slam?3:4;
                if(beat==0 && kit.Combo==4)
                {
                    if(p.slam==null)p.slam=new P.PickleCombat.SlamWave();
                    p.slam.Start(e.Point,e.Forward,p.Y,kit.ChargeAge);
                    AdvanceSlam(p);
                    continue;
                }
                if(beat==0 && kit.Combo==6)
                {
                    p.faultOrigin=e.Point;p.faultDirection=e.Forward;p.faultHits.Clear();
                    p.rupture=21;AdvanceFault(p);
                    continue;
                }
                foreach(var q in Targets)
                {
                    if(q.Team==p.Team || q.Hp<=0 || q.Protected)continue;
                    var point=ContactPoint(q,e.Point.X,e.Point.Y);
                    float run=Titan && Trial==0 && q==Claw?ClawRun(point.X,point.Y):float.NaN;
                    if(!float.IsNaN(run) && !JawLevel(p,run))continue;
                    float dx=point.X-e.Point.X,dz=point.Y-e.Point.Y;
                    if(!P.PickleCombat.Covers(beat,kit.Combo,dx*e.Forward.X+dz*e.Forward.Y,dx*e.Forward.Y-dz*e.Forward.X,ContactRadius(q,.8f),q.Y-p.Y,kit.ChargeAge))continue;
                    bool upheaval=beat==0 && kit.Combo==5;
                    Hurt(p,q,e.Damage,true,upheaval?1:beat==0?0:beat==4?2:1,q.Structure?0:kit.MarksFor(beat,q.Id),
                        run:run,briar:upheaval?BriarImpact.Upheaval:beat==0?BriarImpact.Cut:BriarImpact.Root);
                    if(upheaval && q.Hp>0)Launch(q,27,true);
                    if(q.Id!=0 && q.Hp>0 && (beat==1 || beat==3 && Rootstock.Launches(new V(dx,dz))))
                        Launch(q,29);
                }
            }
        }

        // Damage follows the six visible fronts. Overlap cannot hit a victim twice.
        void AdvanceSlam(BattlePlayer p)
        {
            var wave=p.slam;
            foreach(var q in Targets)
            {
                if(q.Team==p.Team || q.Hp<=0 || q.Protected ||
                    Titan && Trial==0 && q==Claw && !ReachJaw(p) ||
                    !Practice && q.Build!=null && q.Augments.Count==0 ||
                    !wave.Crosses(q.Id,ContactPoint(q,p.X,p.Z),q.Y,ContactRadius(q,.8f)))continue;
                Hurt(p,q,P.PickleCombat.StrokeDamage(4),true,0,q.Structure?0:P.PickleCombat.SlamMarks,briar:BriarImpact.Cut);
                if(q.Id!=0 && q.Hp>0 && !q.Structure && q.AirTicks<P.PickleCombat.SlamAirTicks)
                    Launch(q,P.PickleCombat.SlamAirTicks,true);
            }
            wave.age++;
        }

        void AdvanceFault(BattlePlayer p)
        {
            if(--p.rupture%4!=0)return;
            var center=p.faultOrigin+p.faultDirection*(12-p.rupture/2);
            foreach(var q in Targets)
            {
                float run=Titan && Trial==0 && q==Claw?ClawRun(center.X,center.Y):float.NaN;
                if(!float.IsNaN(run) && !JawLevel(p,run))continue;
                if(q.Team==p.Team || q.Hp<=0 || q.Protected || Abs(q.Y)>4 ||
                    ContactDistance(q,center.X,center.Y)>(q.Structure?4:3) || !p.faultHits.Add(q.Id))continue;
                Hurt(p,q,P.PickleCombat.StrokeDamage(6),true,1,1,run:run);
                if(q.Hp>0 && !q.Structure)Launch(q,42,true);
            }
        }

        static void Launch(BattlePlayer q,int ticks,bool briar=false)
        {
            if(q.Structure || q.Champion=="joint" || ticks<=0)return;
            q.BriarLaunch=briar;
            q.AirDuration=q.AirTicks=ticks;
            q.Speed=0;
            q.Stun=Max(q.Stun,ticks*Dt);
        }

        static bool AdvanceLaunch(BattlePlayer p)
        {
            if(!p.Airborne)return false;
            p.Vertical=0;
            float peak=p.BriarLaunch && p.AirDuration!=P.PickleCombat.SlamAirTicks?2.1f:1.6f;
            p.Y=peak*(float)Sin(PI*--p.AirTicks/p.AirDuration);
            if(!p.Airborne)p.BriarLaunch=false;
            return true;
        }

        static void Cue(BattlePlayer p,int skill,float cooldown)
        {
            p.Cd[skill]=cooldown;
            p.Skill=skill==0?5:skill;
            p.Cast++;
            p.Pose=skill==0?.23f:.45f;
            if(skill!=0 && !(p.Champion=="burger" && skill==1)) p.Cd[0]=Max(p.Build!=null && p.Champion=="kaiser"?p.Pose:.28f,p.Cd[0]);
        }

        void Dash(BattlePlayer p,float length)
        {
            if(p.RootTicks>0)return;
            float x=p.X,z=p.Z;
            p.X=Clamp(p.X+Dx(p.Yaw)*length,p.Width);
            p.Z=Clamp(p.Z+Dz(p.Yaw)*length,p.Depth);
            // Sweep damage is resolved from the dash endpoint in this same tick.
            if(Titan)ConstrainCourt(p,x,z);
        }

        static void Shield(BattlePlayer p,float amount)
        {
            p.Shield=Max(p.Shield,p.Build?.Support(amount)??amount); p.ShieldTime=4;
        }

        static void BeginMace(BattlePlayer p,int swing)
        {
            p.ChainedQ=swing==0 && p.ChainWindow>0;
            p.ChainWindow=0;
            p.FastCut=swing>0 && swing<3 && p.Cd[2]>6;
            p.MaceFrame=p.ChainedQ?34:0;
            p.MaceSwing=swing;
            p.DivineStrike=p.Divine;
            p.SecondPair=(swing==1 || swing==2) && ((p.Combo-1)&2)!=0;
            p.Aim=p.Yaw;
            p.Pose=(swing==0?MaceQContact+1:MaceAutoTicks+1)*Dt;
            if(swing==0 || swing==3)
            {
                p.Pose=(swing==0?MaceQContact+61:WardEnd+1)*Dt;
                p.Pose-=p.MaceFrame*Dt;
                p.Cd[0]=swing==0?(MaceQEnd+1-p.MaceFrame)*Dt:0;
            }
        }

        bool AdvanceMace(BattlePlayer p)
        {
            bool slam=p.MaceSwing==0,ward=p.MaceSwing==3;
            if(!p.MaceWindup && (p.Airborne || p.Stun>0))
            {
                p.MaceFrame=-1;p.Skill=0;p.Pose=0;
                return false;
            }
            if(ward && p.Stun<=0 && !p.Airborne)
            {
                p.MaceFrame=p.SipFrame;p.Jump=false;p.Yaw=p.InputYaw;
                if(!p.Sipping){p.Skill=0;p.Pose=0;return false;}
                Move(p,3.4f);
                // Let the hand take the can, then release it before the two-handed cut.
                const int grab=24;
                if(p.SipFrame<grab && (p.Attack || p.AttackBuffer>0))
                    p.AttackBuffer=Max(p.AttackBuffer,grab-p.SipFrame+1);
                if(p.SipFrame>=grab && (p.Attack || p.AttackBuffer>0) && p.Cd[0]<=0 && p.Timeout>0)
                {
                    if(p.SipFrame<WardContact)Repel(p);
                    p.SipFrame=-1;
                    Cast(p,0);
                    return true;
                }
                BufferRecovery(p);return true;
            }
            if(!p.MaceWindup)
            {
                p.MaceFrame++;
                if(!slam && p.MaceFrame>=39 && p.MaceFrame<=61)p.MaceFrame+=p.FastCut?2:1;
                if(!slam && p.MaceFrame<=MaceAutoEnd)
                {
                    p.Jump=false;Move(p,4.4f);BufferRecovery(p);return true;
                }
                if(p.MacePlanted)
                {
                    // Keep contact visible through a 30 Hz guest snapshot before jumping to recovery.
                    if(p.MaceFrame<MaceQContact+4 || p.Timeout<=0 || p.RootTicks>0 || Length(p.MoveX,p.MoveZ)<.08f)
                    {
                        p.Jump=false;p.Yaw=p.Aim;BufferRecovery(p);return true;
                    }
                    // A movement command pulls the weapon free. Idle keeps the full hold.
                    p.MaceFrame=MaceQContact+61;p.Pose=0;
                    p.Cd[0]=Min(p.Cd[0],(MaceQEnd-p.MaceFrame+1)*Dt);
                }
                if(p.MaceFrame>(slam?MaceQEnd:ward?WardEnd:MaceAutoEnd))
                {
                    p.MaceFrame=-1;
                    p.Skill=0;
                }
                return false;
            }
            if(p.Airborne || p.Stun>0)
            {
                p.MaceFrame=-1;
                p.Skill=0;
                p.Pose=0;
                return false;
            }
            if(slam && p.Charging && p.Timeout>0)
            {
                p.Jump=false;p.Yaw=p.Aim=p.InputYaw;Move(p,1.85f);
                p.Cd[1]=8;p.Cd[0]=(MaceQEnd-ChargeFrame+1)*Dt;
                BufferRecovery(p);return true;
            }
            // Movement never changes a committed strike's damage or reach.
            if(!slam)Move(p,4.4f);
            else if(p.MaceFrame<61)Move(p,1.85f);
            p.Yaw=p.Aim;
            p.Jump=false;
            p.MaceFrame+=!slam && p.MaceFrame<2*MaceLiftSkip?2:1;
            if(slam && !p.ChainedQ && p.MaceFrame==ChargeFrame+1)sendTimer=0;
            if(p.MaceWindup)
            {
                BufferRecovery(p);
                return true;
            }
            // Only the host resolves contact. A
            // committed swing cannot be redirected by later input packets.
            int before=p.Hits;
            if(slam)Sweep(p,FaultLength,-1,p.DivineStrike?190:145,.54f,fault:true);
            else Sweep(p,MaceReach,.18f,p.DivineStrike?176:134);
            if(!slam && p.ClashTicks==0)p.ChainWindow=42;
            if(p.Hits>before)
            {
                if(p.CanArmed){p.CanHits++;p.CanAge=0;}
                if(!p.DivineStrike)GainMog(p,slam?30:22);
                if(p.AuraTicks>0)p.AuraTicks=240;
                else if(++p.AuraStacks==3){p.AuraTicks=240;p.AuraPulse=0;}
                p.StackWindow=240;
            }
            if(p.ClashTicks>0)
            {
                p.Command=p.RecoveryTicks=0;
                return true;
            }
            BufferRecovery(p);
            return true;
        }

        void AdvanceMog(BattlePlayer p)
        {
            if(p.CanAge<60)p.CanAge++;
            if(p.ChainWindow>0)p.ChainWindow--;
            if(p.FullGrace>0)p.FullGrace--;
            if(p.Sipping)
            {
                if(p.Airborne || p.Stun>0)p.SipFrame=-1;
                else if(++p.SipFrame==WardContact)Repel(p);
                if(p.SipFrame>=WardEnd)p.SipFrame=-1;
            }
            if(p.AuraTicks<=0)
            {
                if(p.StackWindow>0 && --p.StackWindow==0)p.AuraStacks=0;
                return;
            }
            // Independent half-second pulses cannot proc attacks, replenish Mog or stagger.
            // Refresh the lifetime on contact without restarting damage cadence.
            bool pulse=p.AuraPulse==0;
            p.AuraPulse=(p.AuraPulse+1)%30;
            if(pulse && p.ClashTicks<=0)
                foreach(var q in Targets)
                    if(q.Team!=p.Team && !q.Structure && q.Hp>0 && !q.Protected &&
                        ContactDistance(q,p.X,p.Z)<=AuraRadius)
                        Hurt(p,q,18,false);
            if(!p.Divine && p.FullGrace==0 && p.AuraTicks%5!=0)p.MogTicks=Max(0,p.MogTicks-1);
            if(--p.AuraTicks==0 || p.MogTicks==0)p.AuraTicks=p.AuraStacks=0;
        }

        static void GainMog(BattlePlayer p,int points)
        {
            p.MogTicks=Min(MogMax,p.MogTicks+points*(MogMax/100));
            if(p.MogTicks==MogMax)p.FullGrace=90;
        }

        void Repel(BattlePlayer p)
        {
            foreach(var q in Targets)
            {
                if(q.Team==p.Team || q.Structure || q.Id==0 || q.Champion=="joint" || q.Hp<=0 || q.Protected)continue;
                float dx=q.X-p.X,dz=q.Z-p.Z,d=Length(dx,dz);
                if(d>WardRadius)continue;
                float distance=1.55f-.55f*d/WardRadius;
                q.X=Clamp(q.X+distance*(d>.001f?dx/d:Dx(p.Yaw)),q.Width);
                q.Z=Clamp(q.Z+distance*(d>.001f?dz/d:Dz(p.Yaw)),q.Depth);
                if(Lane && q.Build!=null)BoundLane(q);
            }
        }

        static byte ClockByte(float value)=>(byte)Min(255,Max(0,Round(value*60)));
        void WriteDaniel(BattlePlayer p)
        {
            var k=p.Rat;
            var n=k.N;
            output.Write((byte)k.PoseFlags);
            output.Write(ClockByte(n.Drag));output.Write(ClockByte(n.Channel));output.Write(ClockByte(n.Exhale));
            Unit(n.Nicotine);Unit(n.Rush);
            output.Write((byte)n.Pack);
            output.Write(ClockByte(k.Plunge));output.Write(ClockByte(k.Dig));output.Write(ClockByte(k.Erupt));
            output.Write(ClockByte(k.Jump));output.Write(ClockByte(k.Slamming?(1-k.DropProgress)*RatCombat.SlamDuration:0));
            output.Write(ClockByte(k.SlamImpact));output.Write(ClockByte(n.Misfire));
            output.Write((byte)((n.Perfect?1:0)|(n.Withdrawal?2:0)|(n.ShortRush?4:0)));
        }

        static void ReadDaniel(BattlePlayer p,BinaryReader r)
        {
            var k=p.Rat;
            var n=k.N;
            int pose=r.ReadByte();
            n.Drag=r.ReadByte()*Dt;n.Channel=r.ReadByte()*Dt;n.Exhale=r.ReadByte()*Dt;
            n.Nicotine=r.ReadUInt16()*.01f;n.Rush=r.ReadUInt16()*.01f;
            n.Pack=r.ReadByte();
            k.Plunge=r.ReadByte()*Dt;k.Dig=r.ReadByte()*Dt;k.Erupt=r.ReadByte()*Dt;
            k.Jump=r.ReadByte()*Dt;k.SetDivePose(pose,r.ReadByte()*Dt,r.ReadByte()*Dt);
            n.Misfire=r.ReadByte()*Dt;
            int state=r.ReadByte();
            n.Perfect=(state&1)!=0;n.Withdrawal=(state&2)!=0;n.ShortRush=(state&4)!=0;
        }

        // Run the same dive and nicotine clocks as Daniel's training rig. Shared
        // melee keeps its per-victim marks and item damage pipeline.
        void Daniel(BattlePlayer p,bool launched)
        {
            var k=p.Rat;
            var n=k.N;
            bool stopped=p.Stun>0 || launched || p.RollTicks>0 && (RunWeight(p)==0 || p.RootTicks>0);
            bool live=!stopped && p.Timeout>0;
            int key=live?p.Command:0;
            bool channel=n.Channel+n.Drag>0;
            bool diving=k.Plunge+k.Dig>0 || k.AirDive || k.Slamming;
            bool low=live && p.LowHeld;
            bool jump=live && p.Jump && p.RootTicks==0;
            var move=live && p.RootTicks==0?new UnityEngine.Vector2(p.MoveX,p.MoveZ):UnityEngine.Vector2.zero;
            move=UnityEngine.Vector2.ClampMagnitude(move,1)*((p.Slow>0?.55f:p.Chill>0?.72f:1)*Haste(p));
            float kStartX=p.X,kStartZ=p.Z;
            k.Position=new UnityEngine.Vector2(p.X,p.Z);
            k.Q=p.Cd[1];
            bool confirm=live && n.Drag>0 && (key==3 || p.Click);
            if(p.Pending>0 || channel || diving && k.Dig<=0 || key>0 && p.Cd[key]>0 && !(key==2 && k.Dig>0))
                key=0;
            if(key>=3 && (k.Jump>0 || jump || n.Rush>0))key=0;
            if(p.RootTicks>0 && key==2 && !diving)key=0;
            bool start=key>=2 && !diving;
            if(start)
            {
                p.CanUndo=false;
                Cue(p,key,0);
                sendTimer=0;
            }

            // Use the motor's landing, sweep and slam tests. Resolve contacts
            // once against the actual combatants, including moving lane units.
            bool contacts=diving || key==2 || k.CanSlam;
            var list=Targets;
            k.PrepareDiveContacts(contacts?list.Count:0);
            for(int i=0;i<k.Targets.Length;i++)
            {
                var q=list[i];
                var t=k.Targets[i];
                var point=ContactPoint(q,p.X,p.Z);
                t.Position=new UnityEngine.Vector2(point.X,point.Y);
                t.Hp=q.Team!=p.Team && q.Hp>0 && !q.Protected && !q.Structure?10000:0;
                t.Bury=t.Air=t.Stun=0;
            }
            float hp=n.Hp=p.Hp/p.MaxHp*RatNicotine.MaxHp;
            float rush=n.Rush;
            k.Step(new RatCombat.InputFrame {
                Forward=new UnityEngine.Vector2(Dx(p.Yaw),Dz(p.Yaw)),Move=move,
                Cast=key>=2?(RatCombat.Skill)key:RatCombat.Skill.None,Confirm=confirm,
                Jump=jump,Sprint=live && p.Sprint,Crouch=low,
                CrouchPressed=low && !p.Crouching,Interrupted=stopped
            });
            p.Crouching=low;
            p.Command=0;p.Click=p.Jump=false;
            p.X=Clamp(k.Position.x,p.Width);p.Z=Clamp(k.Position.y,p.Depth);
            if(!launched)p.Y=k.Height;
            p.Speed=Length(p.X-kStartX,p.Z-kStartZ)/Dt;
            if(k.Plunge>0 || k.AirDive || k.Hyper)p.Yaw=(float)Atan2(k.Facing.x,k.Facing.y)/Rad;
            p.Hp=Min(p.MaxHp,p.Hp+(n.Hp-hp)*p.MaxHp/RatNicotine.MaxHp);
            p.Buff=Max(n.Rush,n.Nicotine);
            p.Cd[2]=k.E;p.Cd[3]=n.C;p.Cd[4]=n.R;
            if(n.Rush>rush)
            {
                p.Cd[1]=0;
                Sweep(p,5,-1,100,0,0,3);
                sendTimer=0;
            }
            for(int i=0;i<k.Targets.Length;i++)
            {
                var t=k.Targets[i];
                var q=list[i];
                // Sewer Dive resolves after the plunge updates height and position.
                if(Titan && Trial==0 && q==Claw && !ReachJaw(p))continue;
                if(t.Stun>0){q.AirTicks=0;q.Y=0;q.Stun=Max(q.Stun,t.Stun);}
                if(t.Bury+t.Air<=0)continue;
                Hurt(p,q,10000-t.Hp,true,2);
                if(q.Hp<=0)continue;
                if(t.Air>0)Launch(q,(int)Round(t.Air*60));
                else q.Stun=Max(q.Stun,t.Bury);
            }
            if(!live || channel || diving || start || p.Pending>0 || k.Slamming)return;
            if(key==1)Cast(p,1);
            else if((p.Attack || p.AttackBuffer>0) && p.Cd[0]<=0)Cast(p,0);
        }

        void Cast(BattlePlayer p,int s)
        {
            if(p.Champion=="kaiser" && (s==4 || s==3))return;
            if(p.Champion=="burger" && s==1 && !CanSpew(p))return;
            if(p.Champion=="zombiebrick"){CastBrick(p,s);return;}
            if(!p.Build.Spend(s))return;
            // Flush the first accepted threat with this host step instead of
            // waiting for the next periodic 30 Hz snapshot.
            if(p.Champion=="rat" && s==1 || p.Champion=="kaiser" && (s==0 || s==1 && p.ChainWindow>0))
                sendTimer=0;
            p.MaceFrame=-1;p.AttackBuffer=0;
            p.CanUndo=false;
            if(s==0)
            {
                p.Combo++;
                switch(p.Champion)
                {
                    case "rat":
                        Cue(p,0,RatCombat.AutoPeriod/(p.Rat.N.Rush>0?2:p.Rat.N.Withdrawal?.75f:p.Rat.Lit?1.35f:1));
                        Sweep(p,RatCombat.AutoRange,.22f,p.Buff>0?70:55,0,.38f);
                        break;
                    case "burger":
                        bool glide=p.GlideTicks>0;
                        p.Missile=p.Sight.Scoped;
                        p.BlueBolt=p.ChudTicks>0 && p.Combo%3==0;
                        // Snap cadence to simulation ticks. A rifle shot locks both fire modes.
                        int ticks=p.DrumTicks;
                        Cue(p,0,p.Missile?BattlePlayer.RifleDelay-.00001f:ticks*Dt-.000001f);
                        Shoot(p,glide && !p.Missile);
                        sendTimer=0;
                        break;
                    case "crab":
                        Cue(p,0,.40f);
                        Shoot(p,false);
                        break;
                    default:
                        Cue(p,0,((p.Cd[2]>6?51.5f:55.5f)-MaceLiftSkip)*Dt);
                        BeginMace(p,1+(p.Combo-1)%2);
                        break;
                }
                return;
            }
            float cooldown=s==1?3.5f:s==2?7:s==3?9:24;
            if(p.Champion=="kaiser")cooldown=s==1?8:s==2?12:0;
            Cue(p,s,cooldown);
            switch(p.Champion)
            {
                case "rat":
                    if(s==1)
                    {
                        p.OriginX=p.X; p.OriginZ=p.Z; p.Aim=p.Yaw=p.ChompYaw;
                        p.ChompContact=0;
                        // The practice partner alone telegraphs a bite for the dodge drill.
                        p.Pending=Drill==1 && p.Id==-101 ? DrillBiteTicks*Dt : 0;
                        p.Pose=p.Pending+RatCombat.BiteDuration;
                        if(p.Pending==0)Bite(p);
                        p.Cd[0]=Max(p.Cd[0],p.Pose);
                        if(p.Rat.N.Rush>0) p.Cd[1]=.5f;
                    }
                    break;
                case "burger":
                    if(s==1){p.Spewing=true;p.SpewTicks=0;Spew(p);}
                    if(s==2) { p.Combo=0;p.ChudTicks=BattlePlayer.ChudDuration; p.Cd[2]=32; }
                    if(s==3)
                    {
                        p.Buff=4;Shield(p,205);
                        if(p.GlideTicks>0 && !p.Missile)p.Cd[0]=0;
                        p.BellTicks=BattlePlayer.BellDuration;
                        var forward=new V(Dx(p.Yaw),Dz(p.Yaw));
                        var origin=new V(p.X,p.Z);
                        p.BellPoint=origin+forward*8;
                        float best=12.01f;
                        foreach(var q in Targets)
                        {
                            if(q.Team==p.Team || q.Hp<=0 || q.Protected)continue;
                            var point=ContactPoint(q,p.X,p.Z);
                            var delta=point-origin;
                            float distance=delta.Length();
                            if(distance>=best || V.Dot(delta,forward)<.86f*distance)continue;
                            p.BellPoint=point;best=distance;
                        }
                    }
                    if(s==4) { p.GlideTicks=420; p.Cd[4]=23; if(!p.Missile)p.Cd[0]=0; }
                    sendTimer=0;
                    break;
                case "crab":
                    if(s==1) Sweep(p,18,.86f,215,0,1);
                    if(s==2) Sweep(p,11,.78f,128,.4f,0,0,true);
                    if(s==3)
                    {
                        foreach(var q in Targets)
                            if(q.Team==p.Team && !q.Structure && q.Hp>0 && Distance(p,q)<10) q.Hp=Min(q.MaxHp,q.Hp+(p.Build?.Support(265)??265));
                        Sweep(p,5,-1,123);
                    }
                    if(s==4) Sweep(p,24,.44f,390,.62f);
                    break;
                case "kaiser":
                    if(s==1)BeginMace(p,0);
                    if(s==2)
                    {
                        if(p.MogTicks>0)Shield(p,p.MonsterShield);
                        p.MogTicks=p.AuraTicks=p.AuraStacks=p.FullGrace=p.FlexTicks=0;
                        p.Divine=false;p.SipFrame=0;p.CanHits=0;p.CanAge=60;
                        BeginMace(p,3);
                    }

                    break;
            }
        }

        // Each Ben has two personal pickups. Walking away eventually relocates
        // uneaten food, so a lane push never strands the passive at spawn.
        void BurgerTrail(BattlePlayer p)
        {
            p.Fat=Min(p.Fat,p.MaxHp);
            var here=new V(p.X,p.Z);
            for(int i=0;i<2;i++)
            {
                if(p.Kitchen[i]>0 && --p.Kitchen[i]>0)continue;
                var snack=p.Burgers[i];
                float distance=snack.HasValue?V.Distance(here,snack.Value):float.MaxValue;
                if(distance>16)
                {
                    p.Burgers[i]=null;
                    for(int j=0;j<12;j++)
                    {
                        float angle=(i==0?53.13f:-53.13f)+p.Meals*67+j*30;
                        var spot=here+new V(Dx(angle),Dz(angle))*5;
                        if(Lane && (!InLane(spot.X,spot.Y) || Units.Exists(q=>q.Structure && q.Hp>0 &&
                            Length(spot.X-q.X,spot.Y-q.Z)<2.6f)))continue;
                        if(Titan && (!InCourt(spot.X,spot.Y) || Abs(WalkingFloor(spot.X,spot.Y)-p.Deck)>1.6f))continue;
                        if(!Titan && !Lane && (Abs(spot.X)>p.Width-1 || Abs(spot.Y)>p.Depth-1))continue;
                        if(CanStand!=null && !CanStand(spot.X,spot.Y))continue;
                        if(p.Burgers[1-i] is V other && V.Distance(spot,other)<3)continue;
                        p.Burgers[i]=spot;break;
                    }
                    if(!p.Burgers[i].HasValue)p.Kitchen[i]=60;
                }
                else if(distance<=1.12f && p.Y<1.3f && (p.Hp<p.MaxHp || p.Fat<p.MaxHp) &&
                    (!Titan || Abs(p.Deck-WalkingFloor(snack.Value.X,snack.Value.Y))<1.6f))
                {
                    p.Burgers[i]=null;p.Kitchen[i]=300;p.Meals++;
                    if(p.Hp<p.MaxHp)p.Hp=Min(p.MaxHp,p.Hp+BattlePlayer.Serving);
                    else p.Fat=Min(p.MaxHp,p.Fat+BattlePlayer.Serving);
                    sendTimer=0;
                }
            }
        }

        void BellImpact(BattlePlayer p)
        {
            var center=p.BellPoint;
            foreach(var q in Targets)
            {
                if(q.Team==p.Team || q.Hp<=0 || q.Protected)continue;
                var point=ContactPoint(q,center.X,center.Y);
                if(V.Distance(point,center)>BattlePlayer.BellRadius+ContactRadius(q))continue;
                float run=Titan && Trial==0 && q==Claw?ClawRun(center.X,center.Y):float.NaN;
                Hurt(p,q,172,slot:3,run:run);
                if(q.Hp>0 && !q.Structure && q.Id!=0 && q.Champion!="joint")q.Stun=Max(q.Stun,.55f);
            }
        }

        // Resolve the shared arena's hitscan in encounter order, including the
        // articulated Titan. Stop at a building even if its shield absorbs the hit.
        readonly List<(float distance,BattlePlayer unit,int plate,float run)> tommyLine =
            new List<(float,BattlePlayer,int,float)>();
        static bool CanSpew(BattlePlayer p)=>p.Hp>0 && (p.Fat>0 || p.Hp>p.MaxHp*.5f);

        void StopSpew(BattlePlayer p)
        {
            p.Spewing=false;p.Cd[1]=0;sendTimer=0;
        }

        void Spew(BattlePlayer p)
        {
            if(p.Skill!=5){p.Skill=1;p.Pose=.12f;}
            p.Cd[1]=0;
            if(p.SpewTicks++%6!=0)return;
            // Five pulses per burger. Charge the final fractional pulse proportionally.
            float fat=Min(13,p.Fat);
            p.Fat-=fat;
            float fraction=fat/13;
            float cost=Min(Max(0,p.Hp-p.MaxHp*.5f),(1-fraction)*p.MaxHp*.02f);
            p.Hp-=cost;
            fraction+=cost/(p.MaxHp*.02f);
            Sweep(p,9,.93358f,27*fraction,0,.32f,slot:1);
            if(!CanSpew(p))StopSpew(p);
        }

        void Shoot(BattlePlayer p,bool glide)
        {
            bool crab=p.Champion=="crab",heavy=!crab && p.HeavyRound;
            float range=p.Missile?32:crab || p.Champion=="zombiebrick"?14:glide?24:18,x=Dx(p.Yaw),z=Dz(p.Yaw);
            var sight=p.Sight;
            float ox=p.X+z*sight.Side,oz=p.Z-x*sight.Side;
            float slope=-(float)Tan(sight.Pitch*Rad);
            float height=p.Deck+p.Y+sight.Lift/(float)Cos(sight.Pitch*Rad);
            float end=range;
            if(slope<0 && !Titan)end=Min(end,Max(0,-height/slope));
            if(p.Missile)
            {
                // Freeze the crosshair ray, not a victim or a predicted hit point.
                float cosine=(float)Cos(sight.Pitch*Rad);
                float start=Min(end,Max(0,(p.Deck+p.Y+1.35f-height)*slope*cosine*cosine));
                p.ShotPoint=new V(ox+x*start,oz+z*start);
                p.ShotHeight=height+slope*start;
                p.FlightYaw=p.Yaw;p.FlightSlope=slope;
                p.FlightStep=BattlePlayer.MissileSpeed*Dt*cosine;
                p.FlightLeft=Min(end-start,32*cosine);
                p.FlightDamage=(p.BlueBolt?740:560)*(p.Buff>0?1.15f:1);
                p.FlightBurn=p.Combo%6==0;
                p.InFlight=true;
                return;
            }
            TraceGun(p,glide,crab,heavy,ox,oz,x,z,height,slope,end,range,p.Yaw);
        }

        void AdvanceMissile(BattlePlayer p)
        {
            float step=Min(p.FlightStep,p.FlightLeft);
            p.FlightLeft-=step;
            TraceGun(p,false,false,false,p.ShotPoint.X,p.ShotPoint.Y,Dx(p.FlightYaw),Dz(p.FlightYaw),
                p.ShotHeight,p.FlightSlope,step,step,p.FlightYaw);
            if(tommyLine.Count!=0 || p.FlightLeft<=0)
            {
                p.InFlight=false;
                sendTimer=0;
            }
        }

        void TraceGun(BattlePlayer p,bool glide,bool crab,bool heavy,float ox,float oz,
            float x,float z,float height,float slope,float end,float range,float yaw)
        {
            tommyLine.Clear();
            foreach(var q in Targets)
            {
                if(q.Team==p.Team || q.Hp<=0 || q.Protected)continue;
                int plate=-1;
                float run=float.NaN;
                var point=ContactPoint(q,ox,oz);
                float bottom=q.Deck+q.Y,top=bottom+(q.Structure?5:q.Crouching?1.68f:2.55f);
                float radius=ContactRadius(q,q.Champion=="dummy"?1f:q.Champion=="burger"?.58f+.46f*q.Fullness:.58f);
                if(Titan && Trial==0 && q==Claw)
                {
                    if(!ClawInReach)continue;
                    plate=RangedPlate(ox,oz,yaw,range,out run);
                    if(plate<0)run=Max(0,ClawRun(ox,oz));
                    if(!p.InFlight && !JawLevel(p,run,Min(6,range*.33f)))continue;
                    var jaw=JawPoint(run);
                    point=new V(jaw.X,jaw.Z);
                    radius=Max(1.8f,ArmWidth(run));
                    bottom=jaw.Y-radius;top=jaw.Y+radius;
                    if(run<=30)
                    {
                        int i=Min((int)run,jawFloor.Length-2);
                        float offset=jaw.Y-(AimY-.57f+.1564345f*run);
                        bottom=AimY+jawFloor[i]+(run-i)*(jawFloor[i+1]-jawFloor[i])+offset;
                        top=TineTop(run)+offset;
                    }
                }
                // Intersect horizontal cylinder and vertical slab intervals on the same ray.
                float dx=point.X-ox,dz=point.Y-oz,along=dx*x+dz*z,side=dx*z-dz*x;
                if(Abs(side)>radius)continue;
                float chord=(float)Sqrt(Max(0,radius*radius-side*side));
                float entry=Max(0,along-chord),exit=Min(end,along+chord);
                if(Abs(slope)<.00001f)
                {
                    if(height<bottom || height>top)continue;
                }
                else
                {
                    float a=(bottom-height)/slope,b=(top-height)/slope;
                    entry=Max(entry,Min(a,b));exit=Min(exit,Max(a,b));
                }
                if(entry>exit)continue;
                int index=tommyLine.Count;
                while(index>0 && tommyLine[index-1].distance>entry)index--;
                tommyLine.Insert(index,(entry,q,plate,run));
            }
            if(p.Champion=="zombiebrick"){ThrowBrick(p,ox,oz,x,z,height,slope,end);return;}
            float damage=crab?(p.Combo%3==0?186:96):glide?(heavy?83:28):heavy?220:83;
            bool ignite=p.InFlight?p.FlightBurn:!crab && !glide && p.Combo%6==0;
            for(int i=0;i<Min(glide?4:1,tommyLine.Count);i++)
            {
                var hit=tommyLine[i];
                var q=hit.unit;
                if(!q.Structure && q!=Claw && q.Champion!="joint")
                {
                    if(glide && heavy)q.Slow=Max(q.Slow,.62f);
                    if(crab && p.Combo%3==0)q.Slow=Max(q.Slow,1);
                }
                if(ignite)
                {
                    if(q==Claw)burningPlate=hit.plate>=0?hit.plate:ClawPlate(p.X,p.Z);
                    q.FireFrom=p;q.Burn=Max(q.Burn,2);
                }
                Hurt(p,q,p.InFlight?p.FlightDamage:damage*(p.Buff>0?1.15f:1),slot:0,section:hit.plate,run:hit.run,ignite:ignite);
                if(!glide || q.Structure || i==3){end=hit.distance;break;}
                damage*=.76f;
            }
            p.ShotPoint=new V(ox+x*end,oz+z*end);
            p.ShotHeight=height+slope*end;
        }

        bool HitArea(BattlePlayer q,float x,float z,float yaw,float range,float cosine)
        {
            var point=ContactPoint(q,x,z);
            float dx=point.X-x, dz=point.Y-z, dist=Length(dx,dz), radius=ContactRadius(q);
            return dist<=range+radius && dx*Dx(yaw)+dz*Dz(yaw)>=cosine*dist-radius;
        }

        // Bottom of the closed lower jaw and wrist, from Claw/build.py at
        // the embedded -9 degree pitch. TineTop alone misses the underside.
        static readonly float[] jawFloor={-1,-1.66f,-2.13f,-2.56f,-2.92f,-3.28f,-3.46f,-3.58f,-3.93f,
            -4.08f,-4.1f,-4.23f,-4.39f,-4.39f,-4.12f,-4.08f,-3.81f,-3.57f,-3.56f,-3.24f,-2.92f,
            -3.35f,-3.58f,-3.37f,-3.17f,-3.51f,-3.29f,-2.54f,-2.27f,-2.14f,-1.23f};
        // Half-widths of the closed Blender jaw, then the heavier Reach rings.
        static float ArmWidth(float run)=>run<17?Min(2.5f,.45f+run*.17f):
            run<20?2.85f+(run-17)*.51f:run<=30?4.8f:Min(7.5f,4.9f+(run-30)*.18f);
        bool ReachJaw(BattlePlayer p)=>ClawInReach && JawLevel(p,ClawRun(p.X,p.Z));
        internal bool JawLevel(BattlePlayer p,float run,float extra=0)
        {
            if(!ClawInReach)return false;
            run=Max(0,run);
            float center=ClawHeight(run),feet=p.Deck+p.Y;
            if(run>30)
            {
                float radius=ArmWidth(run);
                return feet+2.65f+extra>=center-radius && feet<=center+radius+1.25f+extra;
            }
            int i=Min((int)run,jawFloor.Length-2);
            float offset=center-(AimY-.57f+.1564345f*run);
            float bottom=AimY+jawFloor[i]+(run-i)*(jawFloor[i+1]-jawFloor[i])+offset;
            return feet+2.65f+extra>=bottom && feet<=TineTop(run)+offset+1.25f+extra;
        }

        void Bite(BattlePlayer p)
        {
            foreach(var q in Targets)
            {
                if(q.Team==p.Team || q.Hp<=0 || q.Protected || !HitArea(q,p.OriginX,p.OriginZ,p.Aim,ChompRange,RatCombat.BiteCos)) continue;

                if(Titan && Trial==0 && q==Claw && !ReachJaw(p))continue;
                int n=Stacks(p,q);
                int hits=p.Hits;
                q.Cheese.Remove(p.Id);
                Hurt(p,q,p.Buff>0?(n==3?353:n==2?183:n==1?112:68):(n==3?278:n==2?149:n==1?90:56));
                if(p.Hits>hits)p.ChompContact=Max(p.ChompContact,1+n);
            }
        }

        int Stacks(BattlePlayer p,BattlePlayer q)
        {
            return q.Cheese.TryGetValue(p.Id,out int n) && q.Expires[p.Id]>time?n:0;
        }

        public int RangedPlate(float x,float z,float yaw,float range)=>RangedPlate(x,z,yaw,range,out _);
        public int RangedPlate(float x,float z,float yaw,float range,out float run)
        {
            run=float.NaN;
            if(!ClawInReach || range<=0)return -1;
            PoseJaw();
            float dx=Dx(yaw),dz=Dz(yaw),nearest=range;
            // Resolve the shot along the silhouette's spine. In particular
            // don't extend the aiming line past the weapon's actual range.
            for(int i=0;i<armPath.Length;i++)
            {
                var start=i==0?jawTip:armPath[i-1];
                var axis=i==0?jawAxis*30:armPath[i]-start;
                float det=dx*axis.Z-dz*axis.X;
                if(Abs(det)<.0001f)continue;
                float sx=start.X-x,sz=start.Z-z;
                float distance=(sx*axis.Z-sz*axis.X)/det;
                float t=(sx*dz-sz*dx)/det;
                if(distance<0 || distance>nearest || t<0 || t>1)continue;
                nearest=distance;
                run=i==0?t*30:30+(i-1+t)*ArmStep;
            }
            return float.IsNaN(run)?-1:Min(7,(int)(run/PlateLength));
        }

        void Sweep(BattlePlayer p,float range,float cosine,float amount,float stun=0,float slow=0,float burn=0,bool pull=false,bool fault=false,int slot=-1)
        {
            foreach(var q in Targets)
            {
                if(q.Team==p.Team || q.Hp<=0 || q.Protected)continue;
                int section=-1;
                float run=float.NaN;
                // The closest point may be outside a narrow ranged cone even
                // when the shot crosses the arm farther along its length.
                if(Titan && Trial==0 && q==Claw && ClawInReach && range>10 && cosine>0)
                    section=RangedPlate(p.X,p.Z,p.Yaw,range,out run);
                if(section<0 && !(fault?FaultArea(p,q,ContactPoint(q,p.X,p.Z)):HitArea(q,p.X,p.Z,p.Yaw,range,cosine)))continue;

                if(Titan && Trial==0 && q==Claw)
                {
                    if(float.IsNaN(run))run=ClawRun(p.X,p.Z);
                    if(!JawLevel(p,run,range>10?Min(6,range*.33f):0))continue;
                }
                if(p.Champion=="rat" && p.Skill==5)
                {
                    q.Cheese[p.Id]=Min(3,Stacks(p,q)+1);
                    q.Expires[p.Id]=time+4;
                }
                if(q.Id!=0 && !q.Structure && q.Champion!="joint")
                {
                    if(pull) { q.X+=(p.X-q.X)*.65f; q.Z+=(p.Z-q.Z)*.65f; }
                    if(p.Champion=="kaiser" && stun>0 && q.Build!=null)
                        Launch(q,p.Skill==1?33:24);
                    else q.Stun=Max(q.Stun,stun);
                    q.Slow=Max(q.Slow,slow);
                }
                if(burn>0) { if(q==Claw)burningPlate=section>=0?section:ClawPlate(p.X,p.Z); q.FireFrom=p; q.Burn=Max(q.Burn,burn); }
                Hurt(p,q,amount*(p.Buff>0 && p.Champion!="zombiebrick"?1.15f:1),slot:slot,section:section,run:run,ignite:burn>0);
            }
        }

        public static float RangedBossScale(string hero,float metres)
        {
            if(hero!="burger" && hero!="crab" && hero!="zombiebrick")return 1;
            return 1-.65f*Max(0,Min(1,(metres-5)/10));
        }

        void Hurt(BattlePlayer source,BattlePlayer target,float amount,bool direct=true,int slot=-1,int marks=0,DamageKind? type=null,
            BriarImpact briar=BriarImpact.None,bool titanCounter=false,bool broodSplash=false,int section=-1,float run=float.NaN,bool ignite=false)
        {
            if(finaleStart!=0 || Invulnerable(target))return;
            if((Trial==3 || Trial==0 && Titan) && target.Id<=-201 && target.Id>=-200-BroodLimit && target.Hp<=0)return;
            if(Titan && JointDamage(source,target,amount,direct,slot))return;
            bool bypass=titanCounter && Titan && target==Claw;
            int cell=0,region=0;
            if(Titan && target==Claw)
            {
                if(Trial==0 && !bypass)
                {
                    if(!ClawInReach)return;
                    if(float.IsNaN(run))run=ClawRun(source.X,source.Z);
                    if(section<0)section=Max(0,Min(ShellSections-1,(int)(run/PlateLength)));
                    region=direct?(run>30?Min(15,8+(int)((run-30)/4)):Max(0,Min(7,(int)(run/4)))):burningSection;
                    cell=direct?ShellContact(source,region,run):burningCell;
                    if(!direct && !ShellGone(region,cell>>4,cell&15))return;
                    if(BlueCellsVisible && (!direct || section!=0 || CellTarget(source)<0))return;
                    if(ignite)
                    {burningCell=cell;burningSection=region;}
                }
                if(Trial!=0 && !bypass && !Exposed && (direct || target.FireFrom!=source))return;
                if(direct && !bypass && source.Gunner)
                {
                    float distance=ContactDistance(target,source.X,source.Z);
                    if(Trial==0)
                    {
                        var impact=JawPoint(run);
                        distance=Max(0,Length(impact.X-source.X,impact.Z-source.Z)-ArmWidth(run));
                    }
                    amount*=RangedBossScale(source.Champion,distance);
                }
                if(Trial==0 && direct && !bypass && source.Build!=null)
                {
                    // Weight committed mace hits against the plated target.
                    // Repeated fast hits retain their full venom bonus.
                    if(source.Champion=="kaiser")amount*=1.6f;
                    else if(source.Champion=="crab" || source.Champion=="burger")amount*=.72f;
                    else if(source.Champion=="pickle")amount*=.92f;
                    if(BridgeDown && source.RidingTine)amount*=Abs(source.X-AimX)>6?1.75f:1.18f;
                    amount+=SpendVenom(source);
                }
                if(Trial==3 && BridgeDown && OnTine && direct && !bypass && source==Me)
                {
                    amount*=Abs(Me.X-AimX)>6?2.4f:1.3f;
                    amount+=BroodCharge*120;BroodCharge=0;
                }
                if(Trial==8 && CounterUntil>HuntTick && direct && source.Build!=null)
                {
                    amount+=175;CounterUntil=0;
                }
                if(BlessingTick>0)amount*=Trial==0?1.2f:1.35f;
            }
            if(Winner>=0 || target.Hp<=0 || (target.Protected && !bypass) || !Practice && target.Build!=null && target.Augments.Count==0) return;
            int skill=slot>=0?slot:source.Skill==5?0:source.Skill;
            var kind=type??(!direct?DamageKind.Burn:source.Build?.School(skill)??DamageKind.Physical);
            float bonus=0;
            {
                if(target.Structure && Locked(target))return;
                if(!target.Structure && marks>0 && target.Bind.Mark(marks))
                    bonus=source.Build?.Deal(P.BriarBind.BurstMagic,6,target.Hp/target.MaxHp)??P.BriarBind.BurstMagic;
                source.CanUndo=target.CanUndo=false;
                if(source.Build!=null)
                {
                    if(source.Overdrive && direct)amount*=1.35f;
                    amount=source.Build.Deal(amount,direct?skill:6,target.Hp/target.MaxHp,target.Structure);
                    if(direct)amount=source.Augments.Hit(source,target,skill,amount);
                }
                if(target.Build!=null)
                {
                    if(kind!=DamageKind.True)amount=target.Build.Take(amount)*target.BrickFactor;
                    if(bonus>0)bonus=target.Build.Take(bonus)*target.BrickFactor;
                    amount=target.Augments.Take(target,source,amount,direct);
                }
            }
            float baseAmount=amount;
            amount+=bonus;
            if(target.Rat?.N.Channel>0)amount*=.65f;
            if(target.Grove>0)amount*=P.PickleCombat.MeditationDamage;
            if(target.Life>0)amount*=.72f;
            float bark=Min(target.Bark,amount);
            target.Bark-=bark;amount-=bark;
            float blocked=Min(amount,target.Shield);
            target.Shield-=blocked;
            float absorbed=Min(amount-blocked,target.Fat);
            target.Fat-=absorbed;
            blocked+=absorbed;
            float dealt=Min(target.Hp,amount-blocked);
            bool shellHit=false;
            if(Titan && Trial==0 && target==Claw && !bypass)
            {
                HitPlate=section;HitCell=cell;HitSection=region;
                if(BlueCellsVisible)
                {
                    int socket=CellTarget(source);
                    // Direct strike on an intact socket, validated before spending venom.
                    dealt=DamageCell(socket,amount-blocked);
                }
                else
                {
                    shellHit=true;
                    dealt=BreakSupport(section,region,cell,amount-blocked);
                }
            }
            if(dealt>0 && (!target.DamagePending || direct))
            {
                // Apply absorption to the weapon first. The burst shares one impact and proc.
                float factor=(target.Grove>0?P.PickleCombat.MeditationDamage:1)*(target.Life>0?.72f:1);
                float carried=!direct && target.DamagePending && target.LastKind==kind?target.LastDamage:0;
                target.LastDamage=carried+Min(dealt,Max(0,baseAmount*factor-bark-blocked));
                target.LastMagicBonus=bonus>0?dealt-target.LastDamage:0;
                target.LastKind=kind;
                target.LastBriar=direct && briar==BriarImpact.None?ImpactFor(source.Champion):briar;
                target.LastHeavy=direct && (dealt>=300 || target.LastMagicBonus>0);
                target.DamageSerial++;
                target.DamagePending=true;
            }
            if(!shellHit)target.Hp-=dealt;
            if(Titan && target==Claw)
            {
                if(Trial!=0 && RelicTick==0 && target.Hp<=target.MaxHp*.60f)RelicTick=HuntTick;
                if(Trial==0 && !bypass)
                {
                    if(SecondClaw && !shellHit)
                    {
                        target.Hp=(cells[0]+cells[1])*Claw.MaxHp*.25f;
                        if(target.Hp<=0)BeginDrain();
                        else if(cells[ActiveCell]<=0)
                        {
                            // Withdraw immediately, skipping any remaining
                            // rebound or brood events on the spent hand.
                            Impact=HuntTick-ExposureTicks;
                            target.Burn=0;target.FireFrom=null;
                            sendTimer=0;
                        }
                    }
                    if(!SecondClaw && BareEnough)
                    {
                        if(SecondGreen)
                        {
                            target.Hp=target.MaxHp*.5f;
                            FrenzyTick=HuntTick;
                        }
                        else reactionStart=HuntTick;
                        sendTimer=0;
                        Array.Clear(Meat,0,Meat.Length);
                        HitPlate=burningPlate=HitCell=burningCell=HitSection=burningSection=0;
                        target.Burn=0;target.FireFrom=null;
                        Impact=HuntTick;
                        target.X=target.Z=100;
                        foreach(var q in Brood)q.Hp=0;
                        // The winning strike removes the bridge without warning.
                        // Land riders on the bank during the camera cut.
                        foreach(var p in Players)
                        {
                            if(p.RidingTine)
                            {
                                p.X=AimX;
                                p.Z=AimZ;
                                p.Deck=WalkingFloor(p.X,p.Z);
                            }
                            p.RidingTine=false;
                        }
                    }

                }
                else if(FrenzyTick==0 && target.Hp<=target.MaxHp*.25f)FrenzyTick=HuntTick;
            }
            source.Damage+=dealt;
            if(source.Build!=null && source.Hp>0 && !target.Structure)
            {
                source.Hp=Min(source.MaxHp,source.Hp+source.Build.Restore(dealt));
                source.Augments.Dealt(source,target,dealt);
            }
            if(direct) { source.Hits++; target.Flash=.18f; }
            if(target.Hp>0 || finaleStart!=0) return;
            if(target.Champion=="zombiebrick")
            {
                target.BrickRecall=target.PawTicks=0;
                if(CollapseBricks(target))return;
            }
            target.Bark=target.Canopy=0;target.Charges=target.SlamTicks=0;
            target.AirTicks=0;target.BriarLaunch=false;
            target.Speed=target.Y=0;
            target.Bind=default;
            if(target.Id!=0)
            {
                if((Trial==3 || Trial==0 && Titan) && target.Id<=-201 && target.Id>=-200-BroodLimit)
                    broodReturns[-201-target.Id]=HuntTick+35;
                if(Titan && target.Id<=-201 && target.Id>=-200-BroodLimit && source.Build!=null && source.Hp>0 && !titanCounter)
                {
                    if(Trial!=0)Hurt(source,Claw,Trial==3?10:60,slot:0,titanCounter:true);
                    if(Trial==0)
                    {
                        source.Venom=Min(3,source.Venom+1);
                        if(direct && !broodSplash)CleaveBrood(source,target,slot);
                    }
                    if(Trial==3)
                    {
                        BroodCharge=Min(3,BroodCharge+1);
                        if(direct && !broodSplash)CleaveBrood(source,target,slot);
                    }
                    if(Winner>=0)return;
                }
                if(Titan && target.Build!=null)DownHunter(target);
                // Brood already grant venom. Do not also farm lane levels
                // (and the associated max-HP refill) from repeated hatches.
                else if(!Titan || Trial!=0 || target.Id> -201 || target.Id< -200-BroodLimit)
                    AwardKill(source,target);
                if(target.Champion=="burger")
                {
                    target.GlideTicks=target.ChudTicks=target.BellTicks=0;
                    target.ClearBurgers();
                }
                if(Titan && Players.TrueForAll(q=>q.Id==0 || q.Hp<=0 && q.TabDown==0)) Winner=1;
                return;
            }
            if(Titan)
            {
                Claw.Hp=0;
                foreach(var q in Brood)q.Hp=0;
                foreach(var hunter in Players)
                {
                    hunter.ClashTicks=hunter.ClashPartner=0;
                    hunter.Defending=false;
                }
                clearOfCrest=0;
            }
            target.Respawn=3;
            target.Deaths++; source.Kills++;
            Scores[source.Team]++;
            Winner=source.Team;
        }

        bool lastAttack,lastGuard,lastHoldQ;
        void SendInput()
        {
            stream.Position=0;
            output.Write((byte)1);
            output.Write((sbyte)(Me.MoveX*100)); output.Write((sbyte)(Me.MoveZ*100));
            output.Write((short)(Me.InputYaw*80));
            output.Write((byte)((Me.Attack?1:0)|(Me.Sprint?2:0)|(Me.Jump?4:0)|(Me.Click?8:0)|((Me.Spin || Me.Champion=="burger" && Me.Sight.Scoped)?16:0)|(Me.GuardHeld?32:0)|(Me.HoldQ?64:0)|(Me.LowHeld?128:0)));
            output.Write((byte)Me.Command);
            if((Me.Command==2 || Me.Command==3 && Me.Life>0) && Me.ThrowPoint.HasValue)
            {
                Coord(Me.ThrowPoint.Value.X);Coord(Me.ThrowPoint.Value.Y);
            }
            else Unit(Me.ThrowRange);
            if(Me.Gunner){Coord(Me.Sight.Pitch);Coord(Me.Sight.Side);Coord(Me.Sight.Lift);}
            Me.ThrowPoint=null;
            lastAttack=Me.Attack;
            lastGuard=Me.GuardHeld;lastHoldQ=Me.HoldQ;
            Me.Command=0; Me.Jump=Me.Click=Me.Spin=false;
            Send();
        }

        void Send()=>party.SendBattle(Convert.ToBase64String(stream.GetBuffer(),0,(int)stream.Position));
        // Two signed 12-bit coordinates per drop (1/16 m across a 256 m map).
        // Zero lies outside every arena and denotes an empty slot.
        void WriteBurger(V? spot)
        {
            int bits=0;
            if(spot.HasValue)
                bits=((int)Round(spot.Value.X*16)+2048) | (((int)Round(spot.Value.Y*16)+2048)<<12);
            output.Write((ushort)bits);output.Write((byte)(bits>>16));
        }
        static V? ReadBurger(BinaryReader r)
        {
            int bits=r.ReadUInt16() | r.ReadByte()<<16;
            if(bits==0)return null;
            return new V(((bits&4095)-2048)/16f,((bits>>12)-2048)/16f);
        }
        void Unit(float v)=>output.Write((ushort)Min(65535,Max(0,(int)Round(v*100))));
        static int FlightCoord(float delta)=>Max(0,Min(1023,512+(int)Round(delta*10)));
        static float FlightOffset(int bits)=>((bits&1023)-512)*.1f;
        void Coord(float v)=>output.Write((short)Round(v*100));
        void Frame()
        {
            stream.Position=0;
            output.Write((byte)2);
            output.Write((sbyte)Winner);
            output.Write(Scores[0]); output.Write(Scores[1]);
            output.Write((byte)Players.Count);
            if(Titan)WriteHunt();
            foreach(var p in Players)
            {
                output.Write(p.Id);
                Coord(p.X); Coord(p.Y); Coord(p.Z); output.Write((short)(p.Yaw*80));
                output.Write((ushort)Ceiling(p.Hp)); output.Write((ushort)Ceiling(p.Shield));
                Unit(p.Speed); Unit(p.Respawn); Unit(p.Stun); Unit(Max(p.Slow,p.Chill)); Unit(p.Burn); Unit(p.Flash); Unit(p.Buff);
                // Titan's shell has no champion cooldowns, cast or pose. Its
                // thirty-byte core and nine bytes of binds/guard remain live.
                if(!Titan || p!=Claw)
                {
                // Replicate the committed bite on the first snapshot, with no client damage prediction.
                output.Write((byte)(p.Skill|(p.InFlight?64:0)|(p.ChompWindup?128:0)|(p.Champion=="rat" && p.Skill==1?p.ChompContact<<4:0)));
                output.Write(p.Cast); output.Write(p.Hits); output.Write((int)p.Damage);
                output.Write(p.Kills); output.Write(p.Deaths);
                // Fixed-width extension keeps the chain bits independent of C/R cooldowns.
                foreach(float cooldown in p.Cd)Unit(cooldown);
                // Daniel uses the same 17 bytes as the sword and mace poses.
                if(p.Champion=="zombiebrick")WriteBricks(p);
                else if(p.Rat!=null)WriteDaniel(p);
                else
                {
                // Warden and mace state are mutually exclusive. Preserve the 87-byte record.
                if(p.Champion=="kaiser")
                {
                    output.Write((byte)(p.MaceSwing|(p.Divine?4:0)|(p.Charging?8:0)|(p.DivineStrike?16:0)|(p.SecondPair?32:0)|(p.Crouching?64:0)|(p.ChainedQ?128:0)));
                    output.Write((byte)(p.MaceFrame+1));
                }
                else if(p.Champion=="burger")
                    output.Write((ushort)(p.GlideTicks | ((p.Combo%6)<<9) | (p.Crouching?4096:0) | (p.Missile?8192:0) | (p.BlueBolt?16384:0) | ((p.Meals&32)<<10)));
                else {output.Write((byte)p.Grove);output.Write((byte)(p.CatchAge+1));}
                if(p.Champion=="kaiser")
                {
                    // Reuse the three bytes reserved for Warden form and swing.
                    output.Write((byte)(p.SipFrame+1));
                    output.Write((byte)p.AuraTicks);
                    output.Write((byte)p.AuraStacks);
                }
                else
                {
                if(p.Champion=="burger")
                {
                    // The timer uses 11 bits. Five meal counter bits live above it and one in the drum.
                    output.Write((ushort)(p.ChudTicks | (p.Meals&31)<<11));output.Write((byte)p.BellTicks);
                }
                else
                {
                output.Write((ushort)(p.Life | (p.Ritual>0?2048+p.Ritual:p.Return>0?4096+p.Return:0)));
                output.Write((byte)(p.Hurl>0?173+p.Hurl:p.Leap>0?128+p.Leap:p.Heavy>0?52+p.Heavy:p.Smash));
                }
                }
                if(p.Champion=="burger")
                {
                    output.Write((ushort)(Min(32767,(int)Ceiling(p.Fat)) | (p.BriarLaunch?32768:0)));
                    WriteBurger(p.Burgers[0]);WriteBurger(p.Burgers[1]);
                    Coord(p.BellPoint.X);Coord(p.BellPoint.Y);
                }
                else
                {
                // High bit remains the shared Rootbreaker mark. Crick uses the low ten bits.
                int flags=p.Champion=="kaiser"
                    ?(p.FlexTicks>>8)|(p.CanHits<<1)|(p.CanAge<<3)
                    :(p.Champion=="pickle"?p.VisualStroke | p.Charges<<4 | (p.FromLeft?64:0) | (p.Flowing?128:0):p.Window)
                        | p.NextQ<<8 | p.Stage<<10 | (p.Vaulting?4096:0) | (p.FastThird?8192:0);
                output.Write((ushort)(flags | (p.BriarLaunch?32768:0)));
                output.Write((ushort)(p.Champion=="kaiser"?p.MogTicks:p.VaultWindow | ((int)Round(p.DiveZoom*255)<<8)));
                output.Write((byte)(p.Champion=="kaiser"?p.FlexTicks&255:p.EFrame+1));// Tether and slam never overlap. Share the duration byte to preserve packet size.
                output.Write((byte)(p.Champion=="pickle" && p.EFrame<0?p.SlamTicks:p.WaitTicks));
                Coord(p.SwordPoint.X);Coord(p.SwordPoint.Y);Unit(p.ThrowRange);
                }
                }
                }
                // Three bits for briar marks, four for remaining spin time in eight-tick steps.
                output.Write((byte)(p.RootStacks|(((p.SpinTicks+7)/8)<<3)|(p.Airborne?128:0)));output.Write((byte)p.RootTicks);
                // Keep the 87-byte unit layout. Seven bits hold the cooldown.
                // Retain the seven-byte defence budget for reliable snapshots.
                // A rifle round can still be airborne after its owner starts a roll.
                // Keep both in seven bytes using a heading and three signed 10-bit offsets.
                if(p.Missile && p.RollTicks>0)
                {
                    output.Write((byte)(64 | p.RollTicks));
                    output.Write((byte)p.RollCooldown);
                    output.Write((byte)((int)Round(Atan2(p.RollX,p.RollZ)*128/PI)&255));
                    output.Write(FlightCoord(p.ShotPoint.X-p.X) | FlightCoord(p.ShotPoint.Y-p.Z)<<10 |
                        FlightCoord(p.ShotHeight-p.Y-p.Deck)<<20);
                    continue;
                }
                if(p.Gunner && p.RollTicks==0)
                {
                    output.Write((byte)(128 | (p.Spewing?64:0) | p.RollCooldown));
                    Coord(p.ShotPoint.X);Coord(p.ShotPoint.Y);Coord(p.ShotHeight);
                    continue;
                }
                output.Write((byte)p.RollTicks);
                output.Write((byte)p.RollCooldown);
                output.Write((byte)0);
                output.Write((short)Round(p.RollX*32000));
                output.Write((short)Round(p.RollZ*32000));
            }
            Send();
            if(party.Members.Count>1){SendBricks();SendProgress();}
            SendImpacts();
            if(Titan && party.Members.Count>1){SendScars();SendShell();}
        }

        // The five-player snapshot already fills the relay budget. Send only
        // changed regions, reliably and in order after the matching snapshot.
        void SendShell()
        {
            for(int bank=0;bank<dirtyShell.Length;bank++)
            {
                uint changed=dirtyShell[bank];
                if(changed==0)continue;
                stream.Position=0;
                output.Write((byte)7);
                output.Write(changed|((uint)bank<<ShellRegions));
                for(int i=0;i<ShellRegions;i++)
                    if((changed&(1u<<i))!=0)output.Write(scarsByHand[bank][i]);
                Send();
                dirtyShell[bank]=0;
            }
        }

        void ReadShell(int sender,BinaryReader r,int length)
        {
            if(!Titan || Trial!=0 || party.IsHost || sender!=1 || length<13)return;
            uint changed=r.ReadUInt32();
            int bank=(int)(changed>>ShellRegions);
            if(bank>=scarsByHand.Length)return;
            changed&=(1u<<ShellRegions)-1;
            int expected=5;
            for(int i=0;i<ShellRegions;i++)if((changed&(1u<<i))!=0)expected+=8;
            if(length!=expected)return;
            for(int i=0;i<ShellRegions;i++)
                if((changed&(1u<<i))!=0)scarsByHand[bank][i]=r.ReadUInt64();
        }

        // Party traffic is reliable and ordered. A replacement battle starts
        // with an empty cursor. Keep large rake bursts below 960 base64 chars.
        int sentScars;
        void SendScars()
        {
            while(sentScars<Scars.Count)
            {
                stream.Position=0;
                output.Write((byte)6);
                output.Write(sentScars);
                int end=Min(sentScars+44,Scars.Count);
                while(sentScars<end)
                {
                    var scar=Scars[sentScars++];
                    output.Write(scar.X);output.Write(scar.Z);output.Write(scar.Radius);output.Write(scar.Tick);
                }
                Send();
            }
        }

        void ReadScars(int sender,BinaryReader r,int length)
        {
            if(!Titan || party.IsHost || sender!=1 || length<21 || (length-5)%16!=0 || r.ReadInt32()!=Scars.Count)return;
            for(int i=5;i<length;i+=16)
            {
                float x=r.ReadSingle(),z=r.ReadSingle(),radius=r.ReadSingle();
                int tick=r.ReadInt32();
                bool nave=radius==NaveRadius && x==SiteX(11) && z==SiteZ(11);
                if(!(Abs(x)<=100 && Abs(z)<=100 && radius>0 && (radius<=8 || nave) && tick>0 && tick<=HuntTick))return;
                Scars.Add(new Scar{X=x,Z=z,Radius=radius,Tick=tick});
            }
            LocateLimbs();
        }

        // Keep the actor and wave snapshots fixed size. Emit only changed readouts.
        static BriarImpact ImpactFor(string champion)
        {
            switch(champion)
            {
                case "rat":return BriarImpact.Rat;
                case "burger":return BriarImpact.Burger;
                case "crab":return BriarImpact.Crab;
                case "kaiser":return BriarImpact.Kaiser;
                case "pickle":return BriarImpact.Root;
                default:return BriarImpact.None;
            }
        }

        void SendImpacts()
        {
            int count=0;
            foreach(var target in Targets)
            {
                if(!target.DamagePending)continue;
                target.DamagePending=false;
                if(party.Members.Count<=1)continue;
                if(count++==0){stream.Position=0;output.Write((byte)5);}
                output.Write(target.Id);
                // Bits 3–6 identify the confirmed strike without growing the impact packet.
                output.Write((byte)((int)target.LastKind|((int)target.LastBriar<<3)|(target.LastHeavy?128:0)));
                output.Write(target.LastDamage);
                output.Write(target.LastMagicBonus);
            }
            if(count>0)Send();
        }

        void ReadImpacts(int sender,BinaryReader r,int length)
        {
            if(party.IsHost || sender!=1 || (length-1)%13!=0)return;
            for(int i=1;i<length;i+=13)
            {
                int id=r.ReadInt32(),flags=r.ReadByte();
                float hit=r.ReadSingle(),bonus=r.ReadSingle();
                int briar=(flags&127)>>3;
                if((flags&7)>4 || briar>(int)BriarImpact.Kaiser || !(hit>=0 && hit<=100000 && bonus>=0 && bonus<=100000))return;
                var target=Players.Find(p=>p.Id==id)??Units.Find(p=>p.Id==id)??Array.Find(Brood,p=>p.Id==id);
                if(target==null)continue;
                target.LastKind=(DamageKind)(flags&7);
                target.LastBriar=(BriarImpact)briar;
                target.LastHeavy=(flags&128)!=0;
                target.LastDamage=hit;target.LastMagicBonus=bonus;
                target.DamageSerial++;
            }
        }

        void Receive(int sender,string packet)
        {
            if(disposed || packet.Length>(party.IsHost?20:960)) return;
            byte[] bytes;
            try { bytes=Convert.FromBase64String(packet); }
            catch(FormatException) { return; }
            if(bytes.Length==0) return;
            using(var r=new BinaryReader(new MemoryStream(bytes)))
            {
                int kind=r.ReadByte();
                if(kind==8){ReadBrickPoints(sender,r,bytes.Length);return;}
                if(kind==7){ReadShell(sender,r,bytes.Length);return;}
                if(kind==6){ReadScars(sender,r,bytes.Length);return;}
                if(kind==5){ReadImpacts(sender,r,bytes.Length);return;}
                if(kind>=3){ReceiveProgress(sender,kind,r,bytes.Length);return;}
                if(party.IsHost)
                {
                    if(kind!=1 || (bytes.Length!=9 && bytes.Length!=11 && bytes.Length!=15) || Winner>=0) return;
                    BattlePlayer p=Players.Find(q=>q.Id==sender);
                    if(p==null || p.Id==0 || p.Hp<=0) return;
                    float x=r.ReadSByte()*.01f,z=r.ReadSByte()*.01f,yaw=r.ReadInt16()/80f;
                    byte buttons=r.ReadByte(),skill=r.ReadByte();
                    if(p.Gunner!=(bytes.Length==15))return;
                    if((buttons&64)!=0 && p.Champion!="kaiser" && p.Champion!="burger" && p.Champion!="zombiebrick" || (buttons&128)!=0 && p.Champion!="kaiser" && p.Champion!="rat" && p.Champion!="burger" || skill>4 || Abs(x)>1 || Abs(z)>1 || Abs(yaw)>360) return;
                    V? point=null;
                    if(bytes.Length==11)
                    {
                        if((skill!=2 && !(skill==3 && p.Life>0)) || p.Champion!="pickle")return;
                        point=new V(r.ReadInt16()*.01f,r.ReadInt16()*.01f);
                    }
                    float range=point.HasValue?V.Distance(point.Value,new V(p.X,p.Z)):r.ReadUInt16()*.01f;
                    if(p.Gunner)
                    {
                        var sight=new SightLine(r.ReadInt16()*.01f,r.ReadInt16()*.01f,r.ReadInt16()*.01f,p.Champion=="burger" && (buttons&16)!=0);
                        if(!sight.Valid)return;
                        p.Sight=sight;
                    }
                    p.RollInput((buttons&32)!=0,x,z,yaw);
                    p.HoldQ=(buttons&64)!=0;p.LowHeld=(buttons&128)!=0;
                    if((buttons&16)!=0 && p.Champion=="pickle" && p.Life==0)p.Spin=true;
                    p.Controls(x,z,yaw,(buttons&1)!=0,(buttons&2)!=0,(buttons&4)!=0,skill,range,(buttons&8)!=0,point);
                    return;
                }

                // Base header, optional host hunt state and 87 bytes per player.
                if(kind!=2 || sender!=1 || bytes.Length<11 || bytes[10]>PartySession.Capacity+1 ||
                   Titan && bytes[10]!=Players.Count || bytes.Length!=11+bytes[10]*87+(Titan?HuntBytes-48:0)) return;
                Winner=r.ReadSByte();
                Scores[0]=r.ReadInt32(); Scores[1]=r.ReadInt32();
                int count=r.ReadByte();
                if(Titan){ReadHunt(r);LocateLimbs();}
                for(int i=0;i<count;i++)
                {
                    int id=r.ReadInt32();
                    BattlePlayer p=Players.Find(q=>q.Id==id);
                    if(p==null) return;
                    p.X=r.ReadInt16()*.01f; p.Y=r.ReadInt16()*.01f; p.Z=r.ReadInt16()*.01f;
                    p.Yaw=r.ReadInt16()/80f;
                    p.Hp=r.ReadUInt16(); p.Shield=r.ReadUInt16();
                    p.Speed=r.ReadUInt16()*.01f; p.Respawn=r.ReadUInt16()*.01f;
                    p.Stun=r.ReadUInt16()*.01f; p.Slow=r.ReadUInt16()*.01f;
                    p.Burn=r.ReadUInt16()*.01f; p.Flash=r.ReadUInt16()*.01f; p.Buff=r.ReadUInt16()*.01f;
                    int flags=0,pull=0;
                    if(!Titan || p!=Claw)
                    {
                    int skillByte=r.ReadByte();
                    p.InFlight=p.Champion=="burger" && (skillByte&64)!=0;
                    p.Skill=skillByte&(p.Champion=="rat"?15:p.Champion=="burger"?63:127);
                    p.ChompContact=p.Champion=="rat"?(skillByte>>4)&7:0;
                    if(p.Champion=="rat")p.Pending=(skillByte&128)!=0?Dt:0;
                    p.Cast=r.ReadInt32(); p.Hits=r.ReadInt32(); p.Damage=r.ReadInt32();
                    p.Kills=r.ReadInt32(); p.Deaths=r.ReadInt32();
                    for(int j=0;j<p.Cd.Length;j++)p.Cd[j]=r.ReadUInt16()*.01f;

                    if(p.Champion=="zombiebrick")ReadBricks(p,r);
                    else if(p.Rat!=null)ReadDaniel(p,r);
                    else
                    {
                    if(p.Champion=="kaiser")
                    {
                        int mace=r.ReadByte();
                        p.MaceSwing=mace&3;p.Divine=(mace&4)!=0;p.DivineStrike=(mace&16)!=0;p.SecondPair=(mace&32)!=0;p.Crouching=(mace&64)!=0;p.ChainedQ=(mace&128)!=0;
                        if(p!=Me)p.HoldQ=(mace&8)!=0;
                        p.MaceFrame=r.ReadByte()-1;
                    }
                    else if(p.Champion=="burger")
                    {
                        int drum=r.ReadUInt16();
                        p.GlideTicks=drum&511;p.Combo=(drum>>9)&7;p.Crouching=(drum&4096)!=0;
                        p.Missile=(drum&8192)!=0;p.BlueBolt=(drum&16384)!=0;p.Meals=(drum>>10)&32;
                    }
                    else {p.Grove=r.ReadByte();p.CatchAge=r.ReadByte()-1;}
                    int form=r.ReadUInt16(),swing=r.ReadByte();
                    if(p.Champion=="burger")
                    {
                        p.Meals|=form>>11;p.ChudTicks=form&2047;p.BellTicks=swing;form=swing=0;
                    }
                    if(p.Champion=="kaiser")
                    {
                        p.SipFrame=(form&255)-1;p.AuraTicks=form>>8;p.AuraStacks=swing;
                        form=swing=0;
                    }
                    p.Life=(form&6144)==0?form&2047:0;p.Ritual=(form&2048)!=0?form&2047:0;p.Return=(form&4096)!=0?form&255:0;
                    // Exclusive Warden actions. 1..52 auto, 53..128 Q, 129..173 C, 174..253 E.
                    p.Hurl=swing>173 && swing<=253?swing-173:0;
                    p.Leap=swing>128 && swing<=173?swing-128:0;p.Smash=swing<=52?swing:0;
                    p.Heavy=swing>52 && swing<=128?swing-52:0;
                    flags=r.ReadUInt16();
                    if(p.Champion=="burger")
                    {
                        p.Fat=flags&32767;
                        p.Burgers[0]=ReadBurger(r);p.Burgers[1]=ReadBurger(r);
                        p.BellPoint=new V(r.ReadInt16()*.01f,r.ReadInt16()*.01f);
                    }
                    else
                    {
                    pull=r.ReadUInt16();
                    p.EFrame=r.ReadByte()-1;p.WaitTicks=r.ReadByte();p.SlamTicks=0;
                    if(p.Champion=="kaiser"){p.MogTicks=pull;p.FlexTicks=(p.EFrame+1)|((flags&1)<<8);p.EFrame=-1;
                        p.CanHits=(flags>>1)&3;p.CanAge=(flags>>3)&63;}
                    if(p.Champion=="pickle" && p.EFrame<0)
                    {
                        p.SlamTicks=Min((int)p.WaitTicks,P.PickleCombat.ChargeTicks);
                        p.WaitTicks=0;
                    }
                    p.SwordPoint=new V(r.ReadInt16()*.01f,r.ReadInt16()*.01f);
                    p.ThrowRange=r.ReadUInt16()*.01f;
                    }
                    }
                    }
                    int marks=r.ReadByte();p.Bind.Stacks=(byte)(marks&7);p.SpinTicks=((marks>>3)&15)*8;p.AirTicks=(marks>>7);p.Bind.Ticks=r.ReadByte();
                    int defence=r.ReadByte();
                    p.Spewing=false;
                    if(p.Missile && (defence&192)==64)
                    {
                        p.RollTicks=defence&63;p.RollCooldown=r.ReadByte();
                        float heading=r.ReadByte()*360f/256;
                        p.RollX=Dx(heading);p.RollZ=Dz(heading);
                        int packedFlight=r.ReadInt32();
                        p.ShotPoint=new V(p.X+FlightOffset(packedFlight),p.Z+FlightOffset(packedFlight>>10));
                        p.ShotHeight=p.Y+p.Deck+FlightOffset(packedFlight>>20);
                    }
                    else if(p.Gunner && (defence&128)!=0)
                    {
                        p.RollTicks=0;p.RollCooldown=defence&63;
                        p.Spewing=(defence&64)!=0;
                        p.ShotPoint=new V(r.ReadInt16()*.01f,r.ReadInt16()*.01f);
                        p.ShotHeight=r.ReadInt16()*.01f;
                    }
                    else
                    {
                        p.RollTicks=defence;
                        p.RollCooldown=r.ReadByte();
                        r.ReadByte();
                        p.RollX=r.ReadInt16()/32000f;
                        p.RollZ=r.ReadInt16()/32000f;
                    }
                    if(p.Champion!="zombiebrick")p.BriarLaunch=(flags&32768)!=0;
                    if(p.Champion=="pickle")
                    {
                        p.NextQ=(flags>>8)&3;p.Stage=(flags>>10)&3;p.Window=flags&255;
                        p.Vaulting=(flags&4096)!=0;p.FastThird=(flags&8192)!=0;
                        p.Flowing=(flags&128)!=0;p.FromLeft=(flags&64)!=0;p.Window=0;p.VisualStroke=flags&15;p.Combo=p.VisualStroke==7 || p.VisualStroke==8?p.VisualStroke-6:p.VisualStroke;p.Charges=(flags>>4)&3;
                        p.VaultWindow=pull&255;
                        p.DiveZoom=(pull>>8)/255f;
                        p.Pose=p.Cd[0];
                    }
                }
                // The accompanying progress packet supplies the host draft seed.
            }
        }
    }
}


