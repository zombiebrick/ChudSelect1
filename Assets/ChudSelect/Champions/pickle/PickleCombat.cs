using System;
using System.Collections.Generic;
using V = System.Numerics.Vector2;
using static System.Math;

namespace ChudSelect.Champions.Broccosloan
{
    public enum Button { None, Q, E, C, R }
    public enum ActionId { Idle, Blade, Fault, Roots, Spin, Grow, Claw, Rush, Quake, Meteor, Slam, Shrink, Sweet, Shed, Wave, Meditate }
    public struct Command
    {
        public V Move, Aim; // World XZ. Zero aim retains facing.
        public Button Cast;
        public bool Attack, Click, Spin, RepeatAttack, Sprint, Duck, Jump, Rooted, Stunned, Asleep, Afraid;
        public float Slope, Slow, ThrowRange;
        public V? ThrowPoint; // Validated arena point at the instant of quick cast.
    }

    // One build-up on each victim. A root stops locomotion but allows attacks.
    public struct BriarBind
    {
        public const int Threshold=5,Duration=60,Decay=360;
        public int Stacks,Ticks;
        int remaining;
        public const int BurstMagic=125;
        public bool Mark(int amount=1)
        {
            if(amount<=0)return false;
            remaining=Decay;
            Stacks+=amount;
            if(Stacks<Threshold)return false;
            Stacks-=Threshold;
            Root();
            return true;
        }
        public void Root()=>Ticks=Duration;
        public void Advance()
        {
            if(Ticks>0)Ticks--;
            if(remaining>0 && --remaining==0)Stacks=0;
        }
    }

    public sealed class Enemy
    {
        public readonly int Id;
        public V Position;
        public double Height, Radius=.8, BodyHeight=2.72, Air, AirMax, Slow, SlowBy;
        public int Hp=1670;
        public BriarBind Bind;
        public int RootStacks=>Bind.Stacks;
        public int RootTicks=>Bind.Ticks;
        public bool Champion=true, Structure, Boss, Immune, Elite;
        public Enemy(int id, V position) { Id=id; Position=position; }
        internal bool Valid => Hp>0 && !Immune;
        internal void Launch(double duration)
        {
            if (Hp<=0 || Structure || Boss) return;
            Air=AirMax=duration;
        }
        internal void Chill(double by,double duration)
        {
            if (Structure) return;
            Slow=Max(Slow,duration);
            SlowBy=Max(SlowBy,by);
        }
        public void TickStatus()
        {
            if(Hp<=0)Bind=default;
            else Bind.Advance();
            if ((Slow=Max(0,Slow-PickleCombat.Dt))==0) SlowBy=0;
            if (Air<=0) return;
            Air=Air<=PickleCombat.Dt+1e-7?0:Air-PickleCombat.Dt;
            Height=Air==0 ? 0 : Sin(PI*Air/AirMax)*1.6;
        }
    }

    public struct Cue
    {
        public ActionId Kind;
        public V Point, Forward;
        public int Target, Damage;
        public double Raw;
    }

    public sealed class Projectile
    {
        public V Position, Aim;
        public double Height, Slope, Damage, Left=30, Radius;
        public bool Meteor, Pierce;
        internal readonly List<int> Hit=new List<int>();
    }

    // Shared by training and the host. All times count simulation ticks from the button press.
    public static class Rootstock
    {
        public const float WalkSpeed=3.8f, SwingSpeed=8.7f;
        public const float TravelSpeed=6.2f, SprintSpeed=14.52f, DuckSpeed=3.35f;
        public const int End=147, First=42, Quake=79, Final=126, Cooldown=300;
        public const int Spin=89, Throw=112, Arrive=141;
        public const float Reach=4.5f, MinReach=0;
        public const float UnarmedSpeed=9.3f, UnarmedSprint=17.4f;
        public const int MaxWait=120;
        public const int VaultTicks=27;
        public const float SlamRadius=3.2f, CoreRadius=1.5f;
        public static bool Launches(V offset)=>offset.LengthSquared()<=CoreRadius*CoreRadius;
        public static float Range(float value)=>float.IsNaN(value) || float.IsInfinity(value)?Reach:Max(MinReach,value);
        public const int Recast=180, EStart=89, EEnd=End-EStart;
        public const int QuickCut=8, LinkTicks=21;
        public static int Start(int stage)=>stage==1?0:stage==2?55:94;
        public static int Stop(int frame)=>frame<55?55:frame<94?94:End;
        public static int Contact(int frame)=>frame<55?First:frame<94?Quake:Final;
        public static float Bound(float value)=>Max(-21,Min(21,value));
        public static float Pull(int tick)
        {
            float t=Max(0,Min(1,(tick-Final)/(float)(Arrive-Final)));
            return t*t*(3-2*t);
        }
        public static int Beat(int frame)=>frame==First?1:frame==Quake?2:frame==Final?3:0;
        public static int Damage(int beat)=>beat==1?145:beat==2?105:beat==4?115:275;
        public static int SwingDamage(int combo)=>combo==3?156:114;
        public static int SwingTicks(int combo)=>combo==1?29:combo==2?32:46;
        public static int SwingContact(int combo)=>combo==1?12:combo==2?13:23;

        // Forward and lateral distances in the current attack basis. Test the victim's
        // current position at each contact so walking out during the lift works.
        public static bool Covers(int beat,double forward,double lateral,double radius,double elevation)
        {
            if(elevation>(beat==0?2.2:1.55))return false;
            if(beat==1)return forward>=-radius && forward<=5+radius && Abs(lateral)<=1.25+radius;
            // Final impact distances are relative to the planted sword.
            double d=Sqrt(forward*forward+lateral*lateral);
            if(beat==0)return d<=4.5+radius && forward>=d*.15-radius;
            return d<=(beat==2?4.8:beat==4?2.2:SlamRadius)+radius;
        }
    }

    // One authoritative step per tick. Enemies are mutable training proxies in stable host order.
    public sealed class PickleCombat
    {
        public const string Hero="pickle";
        // One-based motion IDs. Contact and end are measured in 60 Hz motor ticks.
        public const int SlamWaveTicks=15, SlamAirTicks=22, SlamMarks=2;
        public const int EmbeddedTicks=39, ChargeTicks=90, BotHoldTicks=30, ChainGrace=51, BufferTicks=14;
        static readonly int[] ends={0,66,66,76,93,40,36,0,0,54};
        static readonly int[] contacts={0,42,42,42,41,24,22,0,0,28};
        static readonly int[] power={0,150,170,235,330,175,375,0,0,135};
        public static int StrokeDamage(int stroke)=>power[stroke];
        public static int Length(int stroke)=>ends[stroke];
        public const int TapContactTicks=27;
        public static int Contact(int stroke)=>contacts[stroke];
        public int BladeAge=>(int)Round(Elapsed/Dt);
        public bool Embedded=>Action==ActionId.Blade && Combo==4 && BladeAge>=Contact(4) && BladeAge<Contact(4)+EmbeddedTicks;
        public bool Charging=>Action==ActionId.Blade && Combo==4 && BladeAge==14;
        public bool EmpoweredSwing=>Combo==4 || Combo==6;
        public const int Whirl=9, WhirlInterval=120;
        public int SpinTicks {get;private set;}
        public const float WhirlRadius=3.65f;
        int heldTicks,chain,bufferQ,spinBuffer,spinLink;
        long chainDeadline;
        bool released,alternate,nextAlternate,nextFromLeft;
        bool? replayLeft;
        public bool Flowing {get;private set;}
        bool replayFlow;
        public bool FromLeft { get; private set; }
        public int CutClip=>Combo<1 || Combo>3?Combo:
            FromLeft?(alternate?8:2):Combo==3?3:alternate?7:1;
        bool attackHeld;
        int followHold;
        public int ChargeAge=>heldTicks;
        public int VisualStroke=>alternate && (Combo==1 || Combo==2)?Combo+6:Combo;
        public const float LaneReach=40;
        public int LaneLevel=1;
        public static int RootRank(int level)=>Min(5,1+Max(0,level-1)/4);
        double RootDelay=>4.5-.25*(RootRank(LaneLevel)-1);
        // Skip only anticipation frames. Never skip the authored sound or hit markers.
        static int RootSkip(int f)
        {
            int start=f<55?0:f<94?55:94;
            int early=Rootstock.Contact(f)-start-10;
            return Max(0,(early+2)/4-(f-start+2)/4);
        }
        int FramesLeft(int f,int end)=>end-f-(!Vaulting && jumpTicks==0?RootSkip(f):0);
        int NextPose(int f)=>!Vaulting && jumpTicks==0 &&
            f<Rootstock.Contact(f)-10 && (f-(f<55?0:f<94?55:94))%4==1?f+2:f+1;

        // ARAM only. Advance cooldowns in real time without consuming animation
        // frames, generating another impact, or discarding the recast queue.
        public void PauseLaneCast()
        {
            Events.Clear();
            HealTick=0;
            for(int i=0;i<Cd.Length;i++)Cd[i]=Cd[i]<=Dt+1e-7?0:Cd[i]-Dt;
            HeavyCd=Max(0,HeavyCd-1);
            LeapCd=Max(0,LeapCd-1);
            HurlCd=Max(0,HurlCd-1);
        }
        public const double Dt=1.0/60;
        public readonly double[] Cd=new double[4];
        public readonly List<Cue> Events=new List<Cue>();
        public readonly List<Projectile> Shots=new List<Projectile>();
        public V Position, Forward=V.UnitY;
        V velocity,takeoff,catchFrom;
        public V CatchDirection {get;private set;}
        public const int Recovery=48,Lift=16,Descent=16;
        public int CatchAge {get;private set;}=-1;
        public bool AirCatch=>CatchAge>=0;
        double catchHeight;
        bool carry;
        public int Hp=1550, Combo, Florets;
        public double Shield, Giant, Shrink, Finish, Rush, Quake, Spin, Height, Radius=.67;
        public double AttackCd, CastDelay, Wind, Duration, Elapsed;
        public ActionId Action;
        public bool Sprinting, Duck;
        public long Tick;
        int jumpTicks,jumpCooldown;
        Button landingCast;
        long landingDeadline;
        public bool FastThird {get;private set;}
        public float SwingPhase
        {
            get
            {
                if(Duration<=0)return 1;
                if(Action==ActionId.Blade)
                {
                    return (float)(Elapsed/Duration);
                }
                if(!FastThird)return (float)(Elapsed/Duration);
                // Compress only the lift. Preserve the full downswing's contact and recovery poses.
                double t=Elapsed/Dt, ramp=Min(1,t/(Rootstock.SwingContact(3)-Rootstock.QuickCut));
                return (float)((t+Rootstock.QuickCut*ramp*ramp*(3-2*ramp))/Rootstock.SwingTicks(3));
            }
        }
        // Presentation copies the host's decision even when a release arrives between snapshots.
        public bool ReplayCharge;
        public void MirrorHeavy(int ticks)
        {
            if(Action==ActionId.Blade && (Combo>=1 && Combo<=3))BeginStroke(4,Min(14,BladeAge));
            if(Combo==4)heldTicks=Min(ChargeTicks,Max(0,ticks-(ReplayCharge?1:0)));
        }
        public void BeginStroke(int stroke,int age=0,bool flow=false)
        {
            Flowing=flow;
            if(stroke==Whirl)SpinTicks=WhirlInterval;
            if(stroke==1){alternate=nextAlternate;nextAlternate=!nextAlternate;}

            // The spin returns to its starting side, retaining the next tap's damage step.
            spinLink=stroke==Whirl && Tick<=chainDeadline?chain:0;
            FromLeft=(stroke<=3 || stroke==Whirl) && (replayLeft??nextFromLeft);
            replayLeft=null;
            Combo=stroke;Action=ActionId.Blade;
            Duration=Length(stroke)*Dt;
            Elapsed=age*Dt;
            AttackCd=Duration-Elapsed;
            Wind=CastDelay=Max(0,Contact(stroke)-age)*Dt;
            heldTicks=followHold=0;released=false;
            spinBuffer=bufferedAttack=bufferQ=chain=0;
            if(stroke==5 || stroke==6)Cd[0]=8;
        }
        int mirroredSwing;
        public void PrepareSwing(int number,bool quick,bool? fromLeft=null,bool flow=false)
        {
            bool variant=number==7 || number==8;
            if(variant)number-=6;
            if(number<1 || number>6 && number!=Whirl)return;
            if(number==1)nextAlternate=variant;
            if(number==2)alternate=variant;
            Stop();AttackCd=0;
            replayFlow=flow;replayLeft=fromLeft;mirroredSwing=number;
        }
        public int QFrame { get; private set; }=-1;
        public int EFrame {get;private set;}=-1;
        public int NextQ {get;private set;}=1;
        public int Window {get;private set;}
        public bool Vaulting {get;private set;}
        public int VaultWindow {get;private set;}
        bool pendingVault,arrivedCast;
        int bufferedAttack;
        public float DiveZoom {get;private set;}
        public const int CatchHit=106;
        public bool CatchReady=>!AirCatch && EFrame>=38 && EFrame<52 && !interruptedPull;
        public bool CatchQueued=>CatchReady && pendingVault;
        public int Stage=>QFrame<0 || Vaulting?0:QFrame<55?1:QFrame<94?2:3;
        public float VaultCamera=>0;
        V release;
        bool interruptedPull,recall;
        public float ThrowRange {get;private set;}=Rootstock.Reach;
        public int WaitTicks {get;private set;}
        public bool Waiting=>EFrame==37 && !recall;
        // Catch a local presentation up to host-authoritative throw and pull events.
        // Movement here is visual only, the actor restores its interpolated position.
        public void SyncThrow(int frame,int ticks,V anchor)
        {
            if(EFrame<0 || frame<0)return;
            Landing=anchor;
            if(frame<23)return;
            if(EFrame<23)EFrame=23;
            if(frame>=37 && EFrame<37)EFrame=37;
            if(frame==37)WaitTicks=Max(WaitTicks,ticks-1);
            if(frame>37){recall=true;EFrame=Max(EFrame,frame-1);}
        }
        public V Landing {get;private set;}
        public float Width=21,Depth=21;
        float BoundX(float x)=>Max(-Width,Min(Width,x));
        float BoundZ(float z)=>Max(-Depth,Min(Depth,z));
        V Ahead(float distance)=>new V(BoundX(Position.X+Forward.X*distance),
            BoundZ(Position.Y+Forward.Y*distance));
        public V AimPoint=>EFrame>=0 || Vaulting?Landing:
            QFrame>=117?Landing:Ahead(2.8f);

        // Presentation can receive a later stage after a skipped network snapshot.
        public void PrepareCast(int stage,bool vault,bool arrived=false)
        {
            Stop();
            AttackCd=0; arrivedCast=arrived; Cd[0]=Cd[1]=0;
            NextQ=stage; Window=stage==1?0:Rootstock.Recast; pendingVault=vault;

        }

        // A menu pose samples the same overhead cycle without committing an attack.
        public void GalleryPose(int frame,int skill)
        {
            Preview(skill==1?frame:-1,skill==1);
            Ritual=skill==3?Max(0,RitualTicks-frame):0;
            if(frame<0)return;
            if(skill!=0)return;
            if(frame<42)BeginStroke(1,frame*Length(1)/42);
            else if(frame<82)BeginStroke(2,(frame-42)*Length(2)/40);
            else if(frame<148)BeginStroke(4,frame-82);
            else if(frame<184)BeginStroke(6,frame-148);
        }
        public void Preview(int frame,bool tether)
        {
            Vaulting=false;
            QFrame=!tether && frame>=0 && frame<Rootstock.End?frame:-1;
            EFrame=tether && frame>=0 && frame<Rootstock.EEnd?frame:-1;
            Action=QFrame>=0?ActionId.Fault:EFrame>=0?ActionId.Roots:ActionId.Idle;
            Landing=Ahead(tether?Rootstock.Reach:2.8f);
        }
        public int Receive(double n)
        {
            if(Protected)return 0;
            if(Life>0)n*=.72;
            if(Meditating)n*=MeditationDamage;
            int loss=(int)Min(Hp,Max(0,Floor(n+.5)));
            Hp-=loss;
            if(Hp<=0){Stop();Life=Leap=Smash=Heavy=Hurl=0;Height=0;Radius=.67;}
            return loss;
        }

        public const int ChannelTicks=180, PulseTicks=30, GroveCooldown=16;
        public const float MeditationDamage=.5f;
        public int Grove {get;private set;}
        public bool Meditating=>Grove>0;
        public int HealTick {get;private set;}
        public int HealthCap=1550;
        // Called only by the visual replica after the host confirms a grounded channel.
        public void SyncLanding()
        {
            Stop();
            jumpTicks=0;
            Height=0;
        }
        public void SyncGrove(int left,float cooldown)
        {
            Grove=Max(0,Min(ChannelTicks,left));
            Cd[2]=cooldown;
        }
        public const int RitualTicks=396,LifeTicks=1080,ReturnTicks=240;
        // Cue times are simulation ticks from the start of the separation.
        public float ReturnPose=>ReturnTicks-Return;
        public static int ReturnAt(int pose)=>ReturnTicks-pose;
        public int Ritual {get;private set;}
        public int Life {get;private set;}
        public int Return {get;private set;}
        public int Leap {get;private set;}
        public int Smash {get;private set;}
        public float RitualPose=>216f*(RitualTicks-Ritual)/RitualTicks;
        public const int HeavyTicks=76,HeavyImpact=28;
        public int Heavy {get;private set;}
        public int HeavyCd {get;private set;}
        public int LeapCd {get;private set;}
        // Countdown. Rip up the stone for 46 ticks, then give opponents 28 ticks to dodge.
        public const int HurlTicks=80,HurlRelease=34,HurlImpact=6;
        public const float HurlRange=22f,HurlRadius=4.2f;
        public int Hurl {get;private set;}
        public int HurlCd {get;private set;}
        public V HurlTarget {get;private set;}
        Button wardenNext;
        V? queuedStone;
        bool queuedMaul,returnRequested;
        public bool Protected=>Ritual>0 || Return>0;
        public bool Transformed=>Protected || Life>0;
        V leapStart,leapEnd;
        public V LeapTarget=>leapEnd;
        public const float LeapRange=12f, LeapRadius=5.4f, SmashRadius=3.65f, HeavyRadius=6f;

        void Burst(IReadOnlyList<Enemy> targets,bool landing,bool heavy=false,bool stone=false)
        {
            int raw=stone?280:landing?310:heavy?390:225;
            ActionId kind=stone?ActionId.Meteor:landing?ActionId.Slam:heavy?ActionId.Quake:ActionId.Fault;
            V center=stone?HurlTarget:landing?Position:Position+Forward*(heavy?3f:2.1f);
            float radius=stone?HurlRadius:landing?LeapRadius:heavy?HeavyRadius:SmashRadius;
            Events.Add(new Cue{Kind=kind,Point=center,Forward=Forward,Damage=raw});

            foreach(var t in targets)
            {
                if(!t.Valid || t.Height>2.8 || V.Distance(t.Position,center)>radius+t.Radius)continue;
                int loss=Min(t.Hp,t.Structure?(int)(raw*.66):raw);
                t.Hp-=loss;
                if(landing || heavy)t.Launch(landing?.85:.6);
                else if(stone){if(!t.Structure && t.Hp>0)t.Bind.Root();}
                else t.Chill(.28,.65);
                Events.Add(new Cue{Kind=kind,Point=t.Position,Target=t.Id,Forward=Forward,Raw=raw,Damage=loss});
            }
        }

        void BeginReturn()
        {
            Stop();
            Return=ReturnTicks;
            Action=ActionId.Shrink;
            Life=Leap=Smash=Heavy=Hurl=0;
            Height=0;
        }

        // Presentation clients can receive a voluntary return hundreds of ticks early.
        public void SyncReturn(int remaining)
        {
            if(remaining<=0 || Return>0)return;
            Ritual=0;
            BeginReturn();
            Return=Min(remaining,ReturnTicks);
        }

        bool Warden(Command cmd,bool blocked,IReadOnlyList<Enemy> targets)
        {
            if(Ritual>0)
            {
                if(--Ritual==0){Life=LifeTicks;Action=ActionId.Idle;Radius=1.45;LeapCd=HeavyCd=HurlCd=0;}
                return true;
            }
            if(Return>0)
            {
                if(--Return==0){Action=ActionId.Idle;Radius=.67;Cd[3]=80;}
                return true;
            }
            if(Life==0)
            {
                if(cmd.Cast!=Button.R || Cd[3]>0 || blocked || jumpTicks>0 || Height>0 || QFrame>=0 || EFrame>=0 || Wind>0)return false;
                if(cmd.Aim.LengthSquared()>.0001f)Forward=V.Normalize(cmd.Aim);
                Stop();Window=0;NextQ=1;AttackCd=0;Action=ActionId.Grow;Ritual=RitualTicks;
                return true;
            }
            // Preserve committed flight. Cancel an unthrown stone or a ground swing now.
            if(cmd.Cast==Button.R && !blocked)returnRequested=true;
            if(returnRequested && Leap==0 && !(Hurl<=HurlRelease && Hurl>HurlImpact))
            {
                BeginReturn();
                return true;
            }
            if(LeapCd>0)LeapCd--;
            if(HeavyCd>0)HeavyCd--;
            if(HurlCd>0)HurlCd--;
            int remaining=Leap+Smash+Heavy+Hurl;
            if(blocked){wardenNext=Button.None;queuedMaul=false;}
            else if(remaining>0 && remaining<=12)
            {
                // Accept a late follow-up without clipping the current recovery.
                if(cmd.Cast==Button.Q || cmd.Cast==Button.E || cmd.Cast==Button.C)
                {
                    wardenNext=cmd.Cast;
                    queuedStone=cmd.ThrowPoint;
                }
                if(cmd.Click)queuedMaul=true;
            }
            else if(remaining==0)
            {
                if(cmd.Cast==Button.None && wardenNext!=Button.None)
                {
                    cmd.Cast=wardenNext;
                    cmd.ThrowPoint=queuedStone;
                }
                cmd.Attack|=queuedMaul || cmd.Click;
                // Carry a tap across the leap's short landing recovery, even on a
                // frame where press and release are consumed by the same host tick.
                queuedMaul=cmd.Cast==Button.None && AttackCd>1e-7 && (queuedMaul || cmd.Click);
                wardenNext=Button.None;
            }
            if(Leap>0)
            {
                double t=1-(--Leap)/45.0;
                Position=V.Lerp(leapStart,leapEnd,(float)t);
                Height=20*t*(1-t);
                if(Leap==0){Burst(targets,true);Action=ActionId.Idle;AttackCd=.2;}
            }
            else if(Hurl>0 && (!blocked || Hurl<=HurlRelease))
            {
                if(--Hurl==HurlImpact)Burst(targets,false,stone:true);
                if(Hurl==0)Action=ActionId.Idle;
            }
            else if(blocked){Smash=Heavy=Hurl=0;Action=ActionId.Idle;velocity=V.Zero;}
            else if(Heavy>0)
            {
                if(--Heavy==HeavyImpact)Burst(targets,false,true);
                if(Heavy==0)Action=ActionId.Idle;
            }
            else
            {
                if(Smash==0 && cmd.Aim.LengthSquared()>.0001f)Forward=V.Normalize(cmd.Aim);
                if(Smash>0)
                {
                    if(--Smash==22)Burst(targets,false);
                    if(Smash==0)Action=ActionId.Idle;
                }
                else if(cmd.Cast==Button.Q && HeavyCd==0 && Life>HeavyTicks)
                {
                    Heavy=HeavyTicks;HeavyCd=300;Action=ActionId.Quake;velocity=V.Zero;
                }
                else if(cmd.Cast==Button.E && HurlCd==0 && Life>HurlTicks)
                {
                    var point=cmd.ThrowPoint??Ahead(cmd.ThrowRange>0?Min(cmd.ThrowRange,HurlRange):14);
                    if(!(Abs(point.X)<=Width && Abs(point.Y)<=Depth))point=Ahead(14);
                    var delta=point-Position;
                    if(delta.LengthSquared()>.0001f)Forward=V.Normalize(delta);
                    HurlTarget=delta.LengthSquared()>HurlRange*HurlRange?Ahead(HurlRange):point;
                    Hurl=HurlTicks;HurlCd=360;Action=ActionId.Meteor;velocity=V.Zero;
                }
                else if(cmd.Cast==Button.C && LeapCd==0 && Life>45 && !cmd.Rooted)
                {
                    Action=ActionId.Rush;Leap=45;LeapCd=330;velocity=V.Zero;
                    leapStart=Position;
                    leapEnd=cmd.ThrowPoint??Ahead(LeapRange);
                    if(!(Abs(leapEnd.X)<=Width && Abs(leapEnd.Y)<=Depth))leapEnd=Ahead(LeapRange);
                    var delta=leapEnd-Position;
                    if(delta.LengthSquared()>.0001f)Forward=V.Normalize(delta);
                    if(delta.LengthSquared()>LeapRange*LeapRange)leapEnd=Ahead(LeapRange);
                }
                else if(cmd.Attack && AttackCd<=1e-7 && Life>52)
                {
                    Smash=52;Action=ActionId.Claw;
                }
                Sprinting=Leap==0 && Heavy==0 && Hurl==0 && Smash==0 && cmd.Sprint && !cmd.Rooted && cmd.Move.LengthSquared()>.001f;
                if(Leap==0 && Heavy==0 && Hurl==0)Travel(cmd,Smash>0?2.4f:Sprinting?7.4f:5f);
            }
            if(--Life==0)BeginReturn();
            return true;
        }

        // End anticipation only. The last six ticks of a sword stroke, the
        // released blade/stone and an airborne vault belong to the attack.
        public bool GuardWindup =>
            Action==ActionId.Blade && BladeAge<Contact(Combo)-6 ||
            QFrame>=0 && !Vaulting && QFrame<Rootstock.Contact(QFrame)-6 ||
            EFrame>=0 && EFrame<22 ||
            Smash>28 || Heavy>HeavyImpact+6 || Hurl>HurlRelease;

        public void CancelForGuard()
        {
            if(Wind>0 || QFrame>=0 || EFrame>=0)AttackCd=0;
            if(QFrame>=0){Window=0;NextQ=1;Cd[0]=Max(Cd[0],RootDelay);}
            Stop();
            Smash=Heavy=Hurl=0;
            heldTicks=spinLink=0;
            ReplayCharge=false;
        }

        void Stop()
        {
            followHold=0;returnRequested=false;
            wardenNext=Button.None;queuedMaul=false;
            Grove=0;
            if(AirCatch || Vaulting)Height=0;
            CatchAge=-1;carry=false;
            velocity=V.Zero;
            FastThird=false;
            QFrame=EFrame=-1;
            landingCast=Button.None;
            VaultWindow=0;pendingVault=Vaulting=false;
            Action=ActionId.Idle; Wind=CastDelay=Elapsed=Duration=0;
            spinBuffer=bufferedAttack=bufferQ=chain=0;arrivedCast=false;
        }

        public static double Reach(int stroke,int chargeAge=0)=>stroke>=1 && stroke<=3?4.1:
            stroke==4?4.9+6.6*Min(ChargeTicks,Max(0,chargeAge))/ChargeTicks:stroke==5?4.3:3.9;
        public static double HalfWidth(int stroke)=>stroke>=1 && stroke<=3?3.7:stroke==4?2.7:stroke==5?2.15:1.7;
        public static bool Covers(int beat,int stroke,double forward,double side,double radius,double y,int chargeAge=0)
        {
            if(beat!=0)return Rootstock.Covers(beat,forward,side,radius,y);
            if(stroke==Whirl)return Abs(y)<3.3+radius && forward*forward+side*side<=(WhirlRadius+radius)*(WhirlRadius+radius);
            double reach=Reach(stroke,chargeAge);
            double width=HalfWidth(stroke);
            return Abs(y)<3.3+radius && forward>=-radius && Abs(side)<=width+radius &&
                forward*forward+side*side<=(reach+radius)*(reach+radius);
        }

        // A fully held tether and its optional vault can overlap the same victim.
        readonly HashSet<int> chargedTargets=new HashSet<int>();
        public int MarksFor(int beat,int victim)
        {
            if(beat==4 || Vaulting && beat==3)
                return (beat==3 || WaitTicks>=Rootstock.MaxWait) && chargedTargets.Add(victim)?2:0;
            return 1;
        }

        // An independent contact sweep survives an immediate embedded Q. Only the
        // leading edge can deal damage. The two visual echoes are cosmetic.
        internal sealed class SlamWave
        {
            readonly HashSet<int> hit=new HashSet<int>();
            internal V direction;
            V origin;
            double height;
            int charge;
            internal int age=SlamWaveTicks+1;
            internal bool Active=>age<=SlamWaveTicks;
            internal void Start(V from,V aim,double elevation,int ticks)
            {
                origin=from;direction=aim;height=elevation;charge=ticks;
                age=0;hit.Clear();
            }
            internal bool Crosses(int id,V position,double y,double radius)
            {
                V delta=position-origin;
                double z=V.Dot(delta,direction),x=delta.X*direction.Y-delta.Y*direction.X;
                if(!Covers(0,4,z,x,radius,y-height,charge))return false;
                double stride=(Reach(4,charge)-2)/SlamWaveTicks;
                double front=2+age*stride;
                // The blade itself covers the first three metres. Farther away,
                // the crest must reach the target centre or the tip of the lane.
                if(age<SlamWaveTicks && z>Max(3,front)+1e-5 || age>0 && z<front-stride-radius)return false;
                return hit.Add(id);
            }
        }

        readonly SlamWave slam=new SlamWave();
        void AdvanceSlam(IReadOnlyList<Enemy> targets)
        {
            foreach(var t in targets)
            {
                if(!t.Valid || !slam.Crosses(t.Id,t.Position,t.Height,t.Radius))continue;
                int raw=power[4],loss=Min(t.Hp,raw);
                t.Hp-=loss;
                if(t.Hp>0 && !t.Structure && t.Bind.Mark(SlamMarks))
                {
                    int burst=Min(t.Hp,BriarBind.BurstMagic);
                    t.Hp-=burst;loss+=burst;
                }
                if(t.Air<SlamAirTicks*Dt)t.Launch(SlamAirTicks*Dt);
                Events.Add(new Cue{Kind=ActionId.Blade,Point=t.Position,Target=t.Id,Damage=loss,Raw=raw,Forward=slam.direction});
            }
            slam.age++;
        }

        void Impact(int beat,IReadOnlyList<Enemy> targets)
        {
            var kind=beat==0?ActionId.Blade:beat==1?ActionId.Fault:beat==2?ActionId.Spin:beat==4?ActionId.Roots:ActionId.Slam;
            var center=beat>=3?Landing:Position;
            int raw=beat==0?power[Combo]:Rootstock.Damage(beat)+(beat==3 && Vaulting?65:0);
            Events.Add(new Cue{Kind=kind,Point=center,Forward=Forward,Damage=raw});
            if(beat==0 && Combo==4)
            {
                if(targets.Count>0){slam.Start(center,Forward,Height,heldTicks);AdvanceSlam(targets);}
                return;
            }
            for(int i=0;i<targets.Count;i++)
            {
                var t=targets[i];
                if(!t.Valid)continue;
                V v=t.Position-center;
                if(!Covers(beat,Combo,V.Dot(v,Forward),v.X*Forward.Y-v.Y*Forward.X,t.Radius,t.Height-Height,heldTicks))continue;
                int loss=Min(t.Hp,(int)Floor(raw*(t.Structure && beat>0?.66:1)+.5));
                t.Hp-=loss;
                if(t.Hp>0 && !t.Structure && t.Bind.Mark(MarksFor(beat,t.Id)))
                {
                    int burst=Min(t.Hp,BriarBind.BurstMagic);
                    t.Hp-=burst;loss+=burst;
                }
                if(beat==0 && (Combo==5 || Combo==6) && !t.Structure)t.Launch(Combo==6?.7:.45);
                else if(beat==3 && Vaulting)t.Launch(1.32);
                else if(beat==1 || (beat==3 && Rootstock.Launches(v)))t.Launch(.48);
                Events.Add(new Cue{Kind=kind,Point=t.Position,Target=t.Id,Damage=loss,Raw=raw,Forward=Forward});
            }
        }

        // Drive translation from world velocity, independent of where the player looks.
        // This runs at 60 Hz on the host and in solo. No render delta enters the motor.
        void Travel(Command cmd,float pace,bool authored=false)
        {
            // Negative slow carries movement haste from ARAM augments.
            float cap=pace*(1-Min(1,cmd.Slow));
            if(cmd.Rooted || cap<=0){velocity=V.Zero;return;}
            float magnitude=cmd.Move.Length();
            var target=magnitude<.0001f?V.Zero:cmd.Move*(cap/Max(1,magnitude));
            // Preserve hit-frame spacing and instant sidesteps during attacks.
            if(authored)velocity=target;
            else
            {
                bool air=jumpTicks>0;
                V delta=target-velocity;
                float gap=delta.Length();
                // A strong initial push eases into cruise. Change both axes together
                // so strafing turns follow an arc without a diagonal speed boost.
                float step=air?.42f+.11f*gap:.68f+.22f*gap;
                if(target==V.Zero)step=air?1.6f:4.2f;
                else if(V.Dot(velocity,target)<0)step*=1.35f;
                velocity=gap<=step?target:velocity+delta*(step/gap);
                if((Duck || cmd.Slow>0) && velocity.LengthSquared()>cap*cap)
                    velocity=V.Normalize(velocity)*cap;
            }
            Position+=velocity*(float)Dt;
        }

        void WalkDuringQ(Command cmd)
        {
            if(!carry){Travel(cmd,Rootstock.WalkSpeed,true);return;}
            if(cmd.Rooted)takeoff=V.Zero;
            velocity=takeoff;Position+=velocity*(float)Dt;
            if(jumpTicks==0)carry=false;
        }

        void Unarmed(Command cmd)
        {
            carry=false;
            Sprinting=cmd.Sprint && !cmd.Rooted && cmd.Slow<1 && cmd.Move.LengthSquared()>=1e-8f;
            Travel(cmd,Sprinting?Rootstock.UnarmedSprint:Rootstock.UnarmedSpeed);
        }

        void AdvanceJump()
        {
            DiveZoom=Max(0,DiveZoom-1f/16);
            if(jumpTicks<=0)return;
            double f=--jumpTicks/43.0;
            double arc=8.8*f*(1-f);
            Height=arc;
        }

        void AdvanceCatch(Command cmd,IReadOnlyList<Enemy> targets)
        {
            if(cmd.Rooted){Stop();return;}
            int age=++CatchAge;
            double t=Min(1,age/(double)Lift);
            V mid=(release+Landing)*.5f;
            if(age<=Lift)
            {
                Position=V.Lerp(catchFrom,mid,(float)(t*(2-t)));
                Height=3.35-(3.35-catchHeight)*(1-t)*(1-t);
                DiveZoom=(float)t*.45f;
            }
            else
            {
                t=(age-Lift)/(double)Descent;
                Position=V.Lerp(mid,Landing,(float)(t*t));
                Height=3.35*(1-t*t);
                DiveZoom=(float)(.45+.55*t);
            }
            if(age<Lift+Descent)return;
            CatchAge=-1;EFrame=-1;Height=0;
            Impact(4,targets);
            StartCatch(true,targets);
        }

        void StartCatch(bool arrived,IReadOnlyList<Enemy> targets)
        {
            pendingVault=arrivedCast=false;
            Vaulting=true;VaultWindow=0;
            velocity=V.Zero;bufferedAttack=0;
            if(CatchDirection.LengthSquared()>.01f)Forward=CatchDirection;
            jumpTicks=0;Height=0;
            Action=ActionId.Fault;Combo=0;
            QFrame=arrived?CatchHit:94;
            Landing=Position;
            Duration=(CatchHit+Recovery)*Dt;Elapsed=QFrame*Dt;
            AttackCd=CastDelay=Duration-Elapsed;
            Wind=(CatchHit-QFrame)*Dt;
            if(arrived){DiveZoom=1;Impact(3,targets);}
        }

        public void Step(Command cmd,IReadOnlyList<Enemy> targets)
        {
            Tick++; if(SpinTicks>0)SpinTicks--; Events.Clear();HealTick=0;
            bool press=cmd.Click || cmd.Attack && !attackHeld;
            attackHeld=cmd.Attack;
            foreach(var t in targets)t.TickStatus();
            if(slam.Active && Hp>0)AdvanceSlam(targets);
            if(Hp<=0)return;
            Cd[0]=Cd[0]<=Dt+1e-7?0:Cd[0]-Dt;
            Cd[1]=Cd[1]<=Dt+1e-7?0:Cd[1]-Dt;
            if(Window>0 && QFrame<0 && EFrame<0 && --Window==0)
            {
                NextQ=1;Cd[0]=RootDelay;
            }
            AttackCd=Max(0,AttackCd-Dt);
            Sprinting=Duck=false;
            bool blocked=cmd.Stunned||cmd.Asleep||cmd.Afraid;
            Cd[3]=Max(0,Cd[3]-Dt);
            Cd[2]=Cd[2]<=Dt+1e-7?0:Cd[2]-Dt;
            // A grounded channel can be requested in flight. Spend nothing
            // until touchdown and discard stale requests after recovery.
            if(blocked || cmd.Cast!=Button.None || cmd.Click || Tick>landingDeadline)
                landingCast=Button.None;
            if(!blocked && !Transformed && (jumpTicks>0 ||
                cmd.Jump && jumpCooldown<=1 && !cmd.Rooted && QFrame<0 && EFrame<0) &&
                (cmd.Cast==Button.C && Cd[2]==0 || cmd.Cast==Button.R && Cd[3]==0))
            {
                landingCast=cmd.Cast;
                landingDeadline=Tick+(jumpTicks>0?jumpTicks:43)+24;
                cmd.Cast=Button.None;
            }
            if(!Transformed)AdvanceJump();
            if(landingCast!=Button.None && jumpTicks==0 && Height==0 && Action==ActionId.Idle &&
                (!cmd.Jump || jumpCooldown>1))
            {
                cmd.Cast=landingCast;
                cmd.Jump=false;
                landingCast=Button.None;
            }
            bool locked=Action==ActionId.Blade && Combo==4 && BladeAge<Contact(4)+EmbeddedTicks;
            if(locked){cmd.Jump=false;if(cmd.Cast!=Button.Q)cmd.Cast=Button.None;}
            if(Warden(cmd,blocked,targets))return;
            if(jumpCooldown>0)jumpCooldown--;
            if(blocked){Stop();return;}
            // Airborne translation follows takeoff. The sword independently follows the reticle.
            if(!Embedded && !AirCatch && !Vaulting && cmd.Aim.LengthSquared()>1e-8f)Forward=V.Normalize(cmd.Aim);
            if(cmd.Jump && jumpCooldown==0 && !cmd.Rooted && QFrame<0 && EFrame<0)
            {
                jumpTicks=43;jumpCooldown=53;VaultWindow=0;
                takeoff=velocity.LengthSquared()>.01f?velocity:cmd.Move/Max(1,cmd.Move.Length())*
                    ((cmd.Sprint?Rootstock.SprintSpeed:Rootstock.TravelSpeed)*(1-Min(1,cmd.Slow)));
            }
            if(AirCatch){AdvanceCatch(cmd,targets);return;}
            if(cmd.Cast==Button.E && Cd[1]==0 && !Vaulting)
            {
                Stop(); chargedTargets.Clear(); EFrame=0; WaitTicks=0; recall=interruptedPull=false; ThrowRange=Rootstock.Range(cmd.ThrowRange); Action=ActionId.Roots; Cd[1]=7;
                V point=cmd.ThrowPoint??Ahead(ThrowRange);
                Landing=float.IsNaN(point.X)||float.IsNaN(point.Y)||float.IsInfinity(point.X)||float.IsInfinity(point.Y)
                    ?Ahead(ThrowRange):new V(BoundX(point.X),BoundZ(point.Y));
                if(V.Distance(Position,Landing)>LaneReach)
                    Landing=Position+V.Normalize(Landing-Position)*LaneReach;
                ThrowRange=V.Distance(Position,Landing);
                AttackCd=CastDelay=Duration=Rootstock.EEnd*Dt;
                Wind=37*Dt;
                carry=jumpTicks>0 && takeoff.LengthSquared()>.01f;
                WalkDuringQ(cmd);
                return;
            }
            // One fresh input after contact can carry momentum through the follow-through.
            bool carryBlade=Action==ActionId.Blade && Combo!=4 && Wind==0 && AttackCd>1e-7;
            bool receive=Action==ActionId.Blade && (carryBlade || AttackCd<=BufferTicks*Dt+1e-6);
            // A second press may start before recovery. Keep only a continuous
            // hold, never a queue of released pre-contact taps.
            if(!cmd.Attack || cmd.Spin && SpinTicks==0 || Action!=ActionId.Blade || Combo==4)followHold=0;
            else if(press || followHold>0)followHold=press?1:followHold+1;
            if(spinBuffer>0)spinBuffer--;
            if(cmd.Spin && SpinTicks==0 && (Action==ActionId.Idle || receive))
            {
                spinBuffer=BufferTicks+1;
                bufferedAttack=0;
            }
            if(bufferedAttack>0)bufferedAttack--;
            // Accept one fresh press during recovery. A held button can charge
            // that stroke but cannot request another when the stroke finishes.
            if((press || followHold>=12) && receive)
                { bufferedAttack=BufferTicks+1;spinBuffer=0; }
            if(Vaulting && cmd.Click && QFrame>=CatchHit)
                bufferedAttack=Max(bufferedAttack,CatchHit+Recovery-QFrame+1);
            if(bufferQ>0)bufferQ--;
            if(cmd.Cast==Button.Q && Cd[0]<=BufferTicks*Dt)bufferQ=BufferTicks+1;
            if(cmd.Click && QFrame>=0 && !Vaulting && QFrame>=Rootstock.Contact(QFrame)-3)
                bufferedAttack=20;
            if(VaultWindow>0)
            {
                if(cmd.Click){pendingVault=true;VaultWindow=0;}
                else VaultWindow--;
            }
            if(EFrame>=0)
            {
                if(cmd.Cast==Button.E && EFrame>=22)recall=true;
                if(Waiting && WaitTicks<Rootstock.MaxWait)
                {
                    WaitTicks++;
                    Unarmed(cmd);
                    return;
                }
                if(++EFrame<Rootstock.EEnd)
                {
                    if(EFrame>=23 && EFrame<=37)Unarmed(cmd);
                    else if(EFrame<23 || EFrame>52)WalkDuringQ(cmd);
                    if(EFrame==38)
                    {
                        release=Position;velocity=V.Zero;
                        V d=Landing-release;CatchDirection=d.LengthSquared()>.001f?V.Normalize(d):Forward;
                    }
                    if(EFrame>37 && EFrame<=52)
                    {
                        interruptedPull|=cmd.Rooted;
                        if(interruptedPull)pendingVault=false;
                        else if(cmd.Click)
                        {
                            catchFrom=Position;catchHeight=Height;Forward=CatchDirection;
                            CatchAge=0;pendingVault=true;jumpTicks=0;
                            return;
                        }
                        if(pendingVault)DiveZoom=Min(1,(EFrame-37)/12f);
                        if(!interruptedPull)Position=V.Lerp(release,Landing,Rootstock.Pull(EFrame+Rootstock.EStart));
                        if(EFrame==52 && !interruptedPull)
                        {
                            Impact(4,targets);
                            if(pendingVault){EFrame=-1;StartCatch(true,targets);return;}
                            VaultWindow=Rootstock.VaultTicks;
                        }
                    }
                    Elapsed=EFrame*Dt;Wind=Max(0,37-EFrame)*Dt;
                    AttackCd=CastDelay=Duration-Elapsed;
                    return;
                }
                press|=cmd.Attack;
                EFrame=-1;Action=ActionId.Idle;AttackCd=CastDelay=Elapsed=Duration=0;
            }
            if(QFrame>=0)
            {
                int end=Vaulting?CatchHit+Recovery:Rootstock.Stop(QFrame);
                bool weave=!Vaulting && Stage<3 && (bufferedAttack>0 || cmd.Attack)
                    && QFrame>=Rootstock.Contact(QFrame)+5;
                if(!weave)QFrame=NextPose(QFrame);
                if(!weave && QFrame<end)
                {
                    if(!Vaulting)WalkDuringQ(cmd);
                    else velocity=V.Zero;
                    if(!Vaulting && QFrame>=117 && QFrame<=Rootstock.Final)Landing=Ahead(2.8f);
                    Elapsed=QFrame*Dt;
                    int remaining=FramesLeft(QFrame,end);
                    CastDelay=AttackCd=remaining*Dt;
                    int beat=Vaulting?(QFrame==CatchHit?3:0):Rootstock.Beat(QFrame);
                    if(Vaulting && QFrame<=CatchHit)
                    {
                        DiveZoom=(QFrame-94)/12f;
                        Height=5.6*DiveZoom*(1-DiveZoom);
                    }
                    if(beat!=0)
                    {
                        Impact(beat,targets);
                        if(beat<3){NextQ=beat+1;Window=Rootstock.Recast;}
                    }
                    Wind=(Max(0,FramesLeft(QFrame,Vaulting?CatchHit:Rootstock.Contact(QFrame))))*Dt;
                    return;
                }

                Vaulting=false;QFrame=-1;Action=ActionId.Idle;AttackCd=CastDelay=Elapsed=Duration=0;
            }
            if(bufferQ>0 && Cd[0]==0 && Embedded)
                BeginStroke(6);
            else if(Action==ActionId.Blade)
            {
                if(Combo>=1 && Combo<=3)
                {
                    released|=!cmd.Attack || cmd.Click;
                    if(!released && BladeAge==11)BeginStroke(4,11);
                }
                if(Charging && (cmd.Attack || ReplayCharge))
                {
                    heldTicks=Min(ChargeTicks,heldTicks+1);
                    AttackCd=Duration-Elapsed;
                }
                else
                {
                    // Preserve the hold decision and the final contact frames.
                    bool accelerate=Combo<=3 ? BladeAge>=12 && BladeAge<Contact(Combo) : Flowing && BladeAge<12;
                    double advance=accelerate?2*Dt:Dt;
                    Elapsed+=advance;
                    AttackCd=Max(0,Duration-Elapsed);
                    if(Wind>0 && (Wind-=advance)<1e-7)
                    {
                        Wind=0;
                        if(Combo!=Whirl)nextFromLeft=Combo<=3 && !FromLeft;
                        Impact(0,targets);
                    }
                    CastDelay=Wind;
                    bool linking=carryBlade && BladeAge>=Contact(Combo)+8 &&
                        (bufferedAttack>0 || spinBuffer>0 || bufferQ>0 && Cd[0]==0);
                    if(linking || Elapsed>=Duration-1e-7)
                    {
                        chain=Combo==Whirl?spinLink:Combo<3?Combo:0;chainDeadline=Tick+ChainGrace;
                        Action=ActionId.Idle;Duration=Elapsed=AttackCd=0;
                    }
                }
            }
            if(pendingVault && Wind==0){StartCatch(arrivedCast,targets);return;}
            Duck=cmd.Duck && jumpTicks==0;
            if(AttackCd<=1e-7)
            {
                bool link=carryBlade && BladeAge==0;
                if(mirroredSwing!=0){BeginStroke(mirroredSwing,flow:replayFlow);mirroredSwing=0;}
                else if(bufferQ>0 && Cd[0]==0)BeginStroke(5,flow:link);
                else if(spinBuffer>0)BeginStroke(Whirl,flow:link);
                else if(press || bufferedAttack>0 || cmd.RepeatAttack && cmd.Attack)
                {

                    VaultWindow=0;
                    if(followHold>=12)BeginStroke(4);
                    else BeginStroke(Tick<=chainDeadline?chain+1:1,flow:link);
                }
            }
            bool swinging=Action==ActionId.Blade;
            bool canPullFree=swinging && Combo<=3 && BladeAge>=54;
            Sprinting=cmd.Sprint && !Duck && !cmd.Attack && (!swinging || canPullFree) && !cmd.Rooted &&
                      cmd.Slow<1 && cmd.Move.LengthSquared()>=1e-8f;
            float speed=Sprinting?Rootstock.SprintSpeed:Duck?Rootstock.DuckSpeed:Rootstock.TravelSpeed;
            if(swinging && !Sprinting)speed=Rootstock.SwingSpeed*(Duck?.54f:1);
            if(swinging && Combo==5 && BladeAge<18)
            {
                cmd.Move=Forward;
                speed=(Flowing && BladeAge<12?26f:13f)*(float)Sin(PI*BladeAge/18);
            }
            if(Embedded || swinging && Combo==6 && BladeAge<12)speed=0;
            else if(Charging)speed*=.16f;
            Travel(cmd,speed,swinging);
        }
    }
}
