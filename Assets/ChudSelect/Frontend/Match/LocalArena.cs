namespace ChudSelect.Frontend
{
    // Solo practice uses the same combat rules as online play.
    public sealed partial class SharedBattle
    {
        public bool CanDrill=>Practice && party.IsHost && Players.Count==2 && Players[1].Id<=-100;
        public int Drill {get;private set;}
        public int DrillTick {get;private set;}
        public string DrillResult {get;private set;}
        int previousCast,previousContact;
        public const int ContactTick=90, DrillDuration=300;
        public bool Gauntlet {get;private set;}
        public int Attempts {get;private set;}
        public int Defences {get;private set;}
        // Fixed pattern lets two reviewers repeat the same trial and compare inputs.
        static readonly int[] contactTimes={90,126,70,104,114,80,98,122};
        static readonly int[] drills={1,3,1,2,1,2,1,3};
        public int ContactAt {get;private set;}=ContactTick;

        public void ToggleGauntlet()
        {
            if(!CanDrill)return;
            Gauntlet=!Gauntlet;
            Attempts=Defences=0;
            StartDrill(Gauntlet?drills[0]:0);
        }

        public void NextDrill()
        {
            if(!CanDrill)return;
            if(Gauntlet){ToggleGauntlet();return;}
            StartDrill((Drill+1)%4);
        }

        void StartDrill(int drill)
        {
            Drill=drill;
            ContactAt=Gauntlet?contactTimes[Attempts%contactTimes.Length]:ContactTick;
            DrillTick=0;
            DrillResult=null;
            // Switching drills is an explicit kit reset, not a return to base.
            Me.Spawn(keepGroundPosition:true);
            if(Drill==0){Players[1]=LocalArena.PracticeTarget();return;}
            PreparePartner();
        }

        void PreparePartner()
        {
            var partner=Players[1];
            if(partner.Id!=-100-Drill)
            {
                string hero=Drill==1?"rat":"kaiser";
                partner=new BattlePlayer{Id=-100-Drill,Team=1,Champion=hero,Name=Drill==1?"Daniel":"Crickykaiser",
                    MaxHp=Drill==1?1670:1950,Build=new AramBuild(hero)};
                Players[1]=partner;
            }
            // Keep the original +Z setup unless the partner would start beyond the arena.
            // Place the partner at the combined reach of the two authored poses.
            // The mace binds farther out than the incisor socket.
            float range=Drill==1?2.4f:Me.Champion=="kaiser"?4.28f:Me.Champion=="rat"?3.9f:3.73f;
            bool reverse=Me.Z+range>Me.Depth;
            partner.BaseX=Me.X;
            partner.BaseZ=Me.Z+(reverse?-range:range);
            partner.BaseYaw=reverse?0:180;
            partner.Spawn();
        }

        void TickDrill()
        {
            if(Drill==0)return;
            if(++DrillTick>DrillDuration)
            {
                if(Gauntlet)
                {
                    Drill=drills[Attempts%drills.Length];
                    ContactAt=contactTimes[Attempts%contactTimes.Length];
                }
                // Anchor the next attack to the player. Do not clear held input, a
                // jump, an active ability or guard recovery at an automatic boundary.
                if(Me.Hp>0)
                {
                    Me.Hp=Me.MaxHp;
                    Me.Build.Refill();
                }
                PreparePartner();
                DrillTick=1;
                DrillResult=null;
            }
            var partner=Players[1];
            if(DrillTick==1)
            {
                previousCast=partner.Cast;
                previousContact=partner.Hits;
            }
            if(DrillTick==ContactAt-(Drill==1?ChompTicks:Drill==2?MaceAutoContact:MaceQContact))
                partner.Controls(0,0,partner.BaseYaw,Drill==2,false,false,Drill==2?0:1,0,false);
            else partner.Controls(0,0,partner.BaseYaw,false,false,false,0,0,false);
            if(DrillTick==ContactAt+1)
            {
                DrillResult=Me.ClashTicks>0?"BLOCKED":partner.Hits>previousContact?"HIT":partner.Cast==previousCast?"INTERRUPTED":"DODGED";
                if(Gauntlet)
                {
                    Attempts++;
                    if(DrillResult=="BLOCKED" || DrillResult=="DODGED")Defences++;
                }
            }
        }
    }

    internal static class LocalArena
    {
        internal static BattlePlayer PracticeTarget()
        {
            var target=new BattlePlayer {Id=-100, Name="Training dummy", Champion="dummy",
                Team=1, BaseYaw=180, BaseZ=2, MaxHp=1670};
            target.Spawn();
            return target;
        }
    }
}

// Holy Crick. Host clock in combat ticks. All persistent wreckage is derived
// from absolute timestamps, so a missed packet cannot leave an intact tower.
namespace ChudSelect.Frontend
{
    using static System.Math;
    public sealed partial class SharedBattle
    {
        public bool Titan {get;}
        public BattlePlayer Claw {get;}
        public int HuntTick {get;private set;}
        public const int Prelude=180;
        public const float CourtRadius=65;
        public static bool InCourt(float x,float z)=>x*x+z*z<=CourtRadius*CourtRadius+.001f;
        public int Impact {get;private set;}=360;
        // The ten playtest rules are opt-in solo experiments. Normal hunts
        // use the shared combat changes below without any prototype hazards.
        public int Trial {get;private set;}
        public float MarkX,MarkZ;
        public int MarkAt,MarkCount;
        public int CounterUntil,SplitUntil;
        public int SplitJoint=-1;
        bool lateExit;
        public float LastBreak;
        int echoReady;
        public int Resonance {get;private set;}
        public int BroodCharge;
        public float FrostLine=>4.6f*Max(0,Min(1,TrialAge/92f))*(1-Max(0,Min(1,(TrialAge-95)/45f)));
        public bool FrostFallback=>RuinTick[4]>0 && RuinTick[5]>0 && RuinTick[6]>0;
        readonly int[] wounds=new int[4],cuts=new int[4];
        public bool Severed(int i)=>i>=0 && i<4 && cuts[i]>0;
        public bool AllLegsCut=>Severed(0) && Severed(1) && Severed(2) && Severed(3);
        public int CutTick(int i)=>cuts[i];
        public int Wound(int i)=>wounds[i];
        public void ChooseHunt(int id)
        {
            if(!Titan || !party.IsHost || party.Members.Count!=1 || HuntTick!=-Prelude || id<1 || id>10)
                throw new System.InvalidOperationException("Start a new offline Titan Hunt to try a concept.");
            Trial=id;
            if(id==3)Claw.Hp=Claw.MaxHp=2450;
        }
        public float GateX=>Trial==1?-6:Trial==4?-18:Trial==5?18:Trial==6?-40:Trial==7?27:Trial==8?-9:Trial==9?9:0;
        public float GateZ=>Trial==1?-16:Trial==2?3:Trial==3?-6:Trial==4 || Trial==5?-14:Trial==6?-28:Trial==7?-29:Trial==8 || Trial==9?-22:Trial==10?-30:-14;
        public int TrialBeat=>Trial==1?120:Trial==2?168:Trial==3?225:Trial==4?142:Trial==5?155:
            Trial==6?198:Trial==7?150:Trial==8?95:Trial==9?186:150;
        public int TrialAge=>HuntTick-MarkAt;
        public float BeaconRadius=>Trial==6?4.6f:Trial==8?2.8f:Trial==9?3.3f:4;
        public float Tide=>Max(0,TrialAge-20)*.23f;
        void Pulse(float amount)
        {
            Hurt(Me,Claw,amount,slot:0,titanCounter:true);
            LastBreak=HuntTick;
        }
        void TestPattern()
        {
            if(Trial==0 || HuntTick<138 || Winner>=0)return;
            var p=Me;
            if((HuntTick-138)%TrialBeat==0)
            {
                MarkAt=HuntTick;MarkCount++;Resonance=0;lateExit=false;
                int sign=(MarkCount&1)==1?1:-1;
                MarkX=p.X;MarkZ=p.Z;
                switch(Trial)
                {
                    case 1: // Let Chuddle spear his own supporting foot.
                        MarkX+=Clamp(p.RunX*21,4);MarkZ+=Clamp(p.RunZ*21,4);break;
                    case 2: // Race a travelling bell wave back to its source.
                        MarkX=sign*5;MarkZ=10;break;
                    case 3:Swarm(p,sign);break;
                    case 4:MarkX=-18;MarkZ=-14;break;
                    case 5:MarkX=18;MarkZ=-14;break;
                    case 6:
                        MarkX=-40;MarkZ=RuinTick[4]==0?-14:RuinTick[5]==0?6:24;
                        if(FrostFallback){MarkX=p.X;MarkZ=p.Z+3;}
                        break;
                    case 7:
                        MarkX=p.X+sign*4;MarkZ=p.Z+4;
                        if(Abs(WalkingFloor(MarkX,MarkZ)-p.Deck)>2 || !InCourt(MarkX,MarkZ))
                        {MarkX=p.X;MarkZ=p.Z;}
                        break;
                    case 8:MarkX+=Clamp(p.RunX*12,2);MarkZ+=Clamp(p.RunZ*12,2);break;
                    case 9:MarkX=sign*11.85f;MarkZ=-19.6f;break;
                    case 10:Hatch(2,p.X+sign*5,p.Z+6);break;
                }
                if((Trial==4 || Trial==5 || Trial==7 || Trial==10) && (HookAt==0 || HookAge>76))
                {
                    hookTarget=p.Id;HookSide=sign;HookMode=Trial==4?3:Trial==5?1:Trial==7?2:1+MarkCount%3;
                    HookAt=HuntTick+62;hookMask=HookVictim=0;nextHunt=HookAt+100;
                }
            }
            if(Trial==9)
            {
                int pick=(MarkCount&1)==1?1:0;
                for(int j=0;j<4;j++)
                {
                    int k=pick^j;
                    if(Severed(k))continue;
                    MarkX=Limbs[k].X;MarkZ=Limbs[k].Z;break;
                }
            }
            float d=Length(p.X-MarkX,p.Z-MarkZ);
            if(Trial==1 || Trial==8 || Trial==10)
            {
                if(TrialAge>=32 && TrialAge<54 && d<BeaconRadius)lateExit=true;
                if(TrialAge!=54)return;
                Crater(MarkX,MarkZ,BeaconRadius);
                bool bait=false;
                for(int i=0;i<4;i++)
                    if(Limbs[i].Y<.5f && Length(Limbs[i].X-MarkX,Limbs[i].Z-MarkZ)<BeaconRadius+1)
                    {
                        bait=true;SplitJoint=i;SplitUntil=HuntTick+115;
                        soreness[i]=0;break;
                    }
                if(Trial==10)
                {
                    foreach(var add in Brood)
                        if(add.Hp>0 && Length(add.X-MarkX,add.Z-MarkZ)<=BeaconRadius)
                            Hurt(p,add,add.MaxHp*2,slot:0);
                    if(Winner>=0)return;
                }
                if(Trial==8)
                {
                    if(lateExit && d>BeaconRadius && d<BeaconRadius+2.7f)CounterUntil=HuntTick+110;
                }
                else if(bait)Pulse(190);
                if(d<=BeaconRadius && p.Y<1.2f && p.GuardTicks<=0 && Winner<0)Hurt(Claw,p,170);
            }
            else if(Trial==6)
            {
                if(TrialAge==92)
                {
                    if(FrostFallback?p.Y>.6f:p.Deck+p.Y>=FrostLine)
                    {
                        if(d<BeaconRadius || FrostFallback)Pulse(265);
                    }
                    else Hurt(Claw,p,180);
                }
            }
            else if(Trial==2)
            {
                if(Resonance>0 && d<BeaconRadius)
                {
                    Resonance=-1;Pulse(225);return;
                }
                if(Tide>0 && Abs(d-Tide)<.55f && echoReady<MarkAt)
                {
                    echoReady=HuntTick;
                    if(p.Y>.55f || p.GuardTicks>0){Resonance=1;Pulse(95);}
                    else Hurt(Claw,p,110);
                }
            }
            else if(Trial==7 && TrialAge==54 && d<BeaconRadius && Abs(p.Deck-WalkingFloor(MarkX,MarkZ))<2)
            {
                p.Hp=Min(p.MaxHp,p.Hp+140);
                Pulse(110);
            }
        }
        public int Strike {get;private set;}
        public int RelicTick {get;private set;}
        public int BlessingTick {get;private set;}
        public int FrenzyTick {get;private set;}
        public int Catcher {get;private set;}
        public bool Catching=>Catcher!=0 && Age>=0 && Age<ClashDuration;
        // Keep the opening stable if a phase change occurs during a combo.
        public bool BrokenBrace=>Trial==0 && Strike>0 && Severed(Side<0?2:3) && CutTick(Side<0?2:3)<Impact;
        public int ExposureTicks=>(Catcher!=0?ClashDuration:0)+(BrokenBrace?42:0)+
            (FoldsDown?202:FrenzyTick>0 && FrenzyTick<=Impact?92:RelicTick>0 && RelicTick<=Impact?105:120);
        // A committed vertical strike creates a short ramp. Never rotate a sweep.
        public bool FoldsDown=>Trial==3 || Trial==0 && Strike>0 && !SweepAttack;
        // Distances follow the longitudinal sections of Claw/build.py.
        public bool BridgeDown=>FoldsDown && Exposed && Age>=(Catcher!=0?ClashDuration:0)+16;
        public bool OnTine=>Me.RidingTine;
        bool WalkTine(BattlePlayer p)
        {
            bool riding=p.RidingTine;
            p.RidingTine=false;
            if(!BridgeDown || p.Mantle>0)return false;
            float run=(p.X-AimX)*Side;
            float cross=Abs(p.Z-AimZ);
            if(run<0 || run>18)return false;
            float t=1-run/19;
            float width=.44f+2.15f*(float)Pow(1-t,.65);
            if(cross>width)return false;
            float top=AimY-1.35f-.087f*run+4.45f-2.45f*t*t*t*t+
                5.2f*(float)Pow(1-t,.66)-1.68f*(float)Pow(t,1.8)
                -.68f*cross*cross/(width*width);
            if(top<WalkingFloor(p.X,p.Z) || top<p.Deck-.55f || top>p.Deck+(riding?.9f:.56f))return false;
            p.Deck=top;
            p.RidingTine=true;
            return true;
        }
        public float AimX {get;private set;}=-23;
        public float AimZ {get;private set;}=13;
        public int Age=>HuntTick-Impact;
        public const int GuardWindow=20;
        public int Pattern {get;private set;}
        public float Heading {get;private set;}
        public float SweepWidth {get;private set;}=3.6f;
        public float SlamRadius {get;private set;}=6;
        public int TargetId {get;private set;}
        public float AimY {get;private set;}
        public int[] RuinTick {get;}=new int[13];
        public struct Scar
        {
            public float X,Z,Radius;
            public int Tick;
        }
        public readonly System.Collections.Generic.List<Scar> Scars=new System.Collections.Generic.List<Scar>();

        // Two eroded shoulders meet the choir at the head of the stair.
        // Leave the underside of the crossing and the rear arcade open.
        static float Grade(float t)
        {
            t=Max(0,Min(1,t));
            return t*t*(3-2*t);
        }
        public static float Relief(float x,float z)
        {
            float a=Abs(x);
            if(z< -28 || z>37 || a>34)return 0;
            float u=Grade((z-(x<0?-1:4))/(x<0?21:16));
            float spine=11-5*u+(x<0?1:-1)*u*(1-u)*5;
            float flank=Grade((a-2.55f)/2.25f)*Grade((9-Abs(a-spine))/6);
            float outcrop=(float)(Sin(.83*x+z*.35)+.53*Sin(1.79*z-x*.61)+.3*Sin(2.7*x+z));
            float choir=(5.97f*u+outcrop*u*(1-u)*1.36f)*flank*Grade((23-z)/2.6f);
            float gully=(a-9.5f-.19f*z)/6,drain=(z+3)/10;
            float ditch=1.52f*Grade(1-gully*gully-drain*drain);
            float bank=(a-24)/9,run=(z-4)/9;
            float downs=(a-27)/6,brook=(z+14)/11;
            return choir-ditch+3.5f*Grade(1-bank*bank-run*run)
                   -1.38f*Grade(1-downs*downs-brook*brook);
        }

        public float ScarHeight(float x,float z)
        {
            // Overlapping cuts keep the deepest floor. Ejecta never fills a previous cut.
            float height=0;
            foreach(var scar in Scars)
            {
                float dx=x-scar.X,dz=z-scar.Z,d2=dx*dx+dz*dz;
                if(d2>=scar.Radius*scar.Radius)continue;
                float r=(float)Sqrt(d2)/scar.Radius;
                float t=r<.8f?r/.8f:(1-r)*5;
                float depth=r<.8f?Min(1.35f,.6f+.12f*scar.Radius):0;
                float h=(depth+.4f)*t*t*(3-2*t)-depth;
                height=h<0 || height<0?Min(h,height):Max(h,height);
            }
            return Relief(x,z)+height;
        }

        public float WalkingFloor(float x,float z)
        {
            float h=Floor(x,z,RuinTick);
            return h>0?h:ScarHeight(x,z);
        }

        void Crater(float x,float z,float radius)
        {
            Scars.Add(new Scar{X=x,Z=z,Radius=radius,Tick=HuntTick});
            BreakRoute(x,z,radius);
        }

        // Host-only learning. Decay old aggression and sample actual motion,
        // including slides and dashes, without reading future input commands.
        void ObserveHunters()
        {
            foreach(var p in Players)
            {
                if(p.Build==null)continue;
                p.GuardAge=p.GuardTicks>0?Min(GuardWindow+1,p.GuardAge+1):0;
                p.Threat=p.Threat*.996f+Max(0,p.Damage-p.LastThreatDamage);
                p.LastThreatDamage=p.Damage;
                float dx=p.X-p.LastX,dz=p.Z-p.LastZ;
                p.LastX=p.X;p.LastZ=p.Z;
                if(Length(dx,dz)>1 || p.Hp<=0)p.RunX=p.RunZ=0;
                else
                {
                    p.RunX=.88f*p.RunX+.12f*dx;
                    p.RunZ=.88f*p.RunZ+.12f*dz;
                }
            }
        }
        BattlePlayer PickHunter()
        {
            BattlePlayer best=null;
            float score=float.NegativeInfinity;
            foreach(var p in Players)
            {
                if(p.Build==null || p.Hp<=0)continue;
                float danger=p.Threat
                    +(p.Deck>0?65:0)-(p.Id==TargetId?130:0);
                if(danger<=score)continue;
                score=danger;best=p;
            }
            TargetId=best?.Id??0;
            return best;
        }

        void PlanStrike()
        {
            var target=PickHunter();
            int windup=FrenzyTick>0?60:RelicTick>0?78:104;
            if(target==null)Pattern=0;
            else if(Strike==1 && target.Threat<18 && Length(target.RunX,target.RunZ)<.09f)Pattern=0;
            else
            {
                // Dive across a sprint or a firing position. Punish habitual
                // guards by delaying the release rather than shortening the tell.
                float pace=Length(target.RunX,target.RunZ);
                bool dive=pace>.085f || target.Deck>0;
                if(Strike==1)Pattern=dive?3:target.EvadeX>0?2:1;
                else if(Strike==2 && target.LastCatch)Pattern=dive?3:1;
                else if(dive && Pattern!=3)Pattern=3;
                else if(Pattern==1 || Pattern==3)Pattern=target.EvadeX<0?2:0;
                else Pattern=target.GuardAge>0 || pace>.045f?3:1;
                if(target.GuardAge>0 || target.LastCatch)windup+=14;
                // Fit the next cut to the runner's route and last evasive step.
                // Quantize here so simulation and remote warning use the same plane.
                float leadX=target.RunX*28+target.EvadeX;
                float leadZ=target.RunZ*28+target.EvadeZ;
                float skew=(float)Atan2(leadZ*Side,4+Abs(leadX))/Rad;
                Heading=(float)Round(Clamp(skew,35)*2)*.5f;
                float cross=Abs(leadZ*(float)Cos(Heading*Rad)-leadX*(float)Sin(Heading*Rad));
                float force=Min(1,target.Threat/350);
                SweepWidth=(float)Round(Min(5,3.35f+.32f*cross+.5f*force)*20)/20;
                SlamRadius=(float)Round(Min(7.5f,5.85f+.24f*Length(leadX,leadZ)+.65f*force)*20)/20;
            }
            // The close pair stabilizes low rakes. Losing that foot forces
            // a vertical plant on that side on subsequent attacks.
            if(Trial==0 && SweepAttack && Severed(Side<0?0:1))Pattern=1;
            if(Trial==4)Pattern=3;
            if(Trial==5)Pattern=Strike%2==0?0:2;
            if(Trial==10)windup=Max(55,windup-25);
            Impact=HuntTick+windup;
        }

        void Predict()
        {
            BattlePlayer target=null;
            foreach(var p in Players)
                if(p.Id==TargetId && p.Hp>0){target=p;break;}
            if(target==null)target=PickHunter();
            if(target==null)return;
            float dx=0,dz=0;
            if(Strike>1 || Pattern!=0)
            {
                float lead=Pattern==3?32:21;
                dx=lead*target.RunX+.55f*target.EvadeX;
                dz=lead*target.RunZ+.55f*target.EvadeZ;
                float scale=Max(1,Length(dx,dz)/5.4f);
                dx/=scale;dz/=scale;
            }
            AimX=target.X+dx;AimZ=target.Z+dz;
            // Break an occupied fort or intercept a runner about to reach one.
            for(int i=0;i<3 && Strike>1;i++)
            {
                if(RuinTick[i]!=0)continue;
                float x=(i==0?-18:i==1?18:0),z=i==2?24:-14;
                if(Length(AimX-x,AimZ-z)>4.5f)continue;
                AimX=x;AimZ=z;break;
            }
            float bound=Max(1,Length(AimX,AimZ)/CourtRadius);
            AimX/=bound;AimZ/=bound;
            // A sweep follows the occupied level, including the open arch
            // below a roof. Do not redirect a gable strike to the choir.
            AimY=SweepAttack || target.Deck>WalkingFloor(target.X,target.Z)+.35f
                ?target.Deck:WalkingFloor(AimX,AimZ);
            if(Age==-32)
            {
                target.LockX=target.X;
                target.LockZ=target.Z;
            }
        }
        void RememberImpact()
        {
            foreach(var p in Players)
            {
                if(p.Id!=TargetId)continue;
                p.LastCatch=Catching;
                p.EvadeX=.5f*p.EvadeX+.5f*Clamp(p.X-p.LockX,5);
                p.EvadeZ=.5f*p.EvadeZ+.5f*Clamp(p.Z-p.LockZ,5);
            }
        }
        internal void BreakRoute(float x,float z,float radius=0)
        {
            int ward=WardAt(x,z,out _);
            for(int i=0;i<RuinTick.Length;i++)
                if(RuinTick[i]==0 && (i==ward || Length(x-SiteX(i),z-SiteZ(i))<=Max(i==12?4.8f:6,radius+2)))RuinTick[i]=HuntTick;
        }
        public static float StoneX(int i,int j)=>SiteX(i)+(j==0?-4.6f:j==1?4.6f:0);
        public static float StoneZ(int i,int j)=>SiteZ(i)+(j==2?5.1f:-2.7f);
        public static int StoneTime(int j)=>42+9*j;
        void Masonry()
        {
            for(int i=0;i<RuinTick.Length;i++)
            {
                if(RuinTick[i]==0)continue;
                for(int j=0;j<3;j++)
                {
                    if(HuntTick-RuinTick[i]!=StoneTime(j))continue;
                    foreach(var p in Players)
                    {
                        if(p.Build==null || p.Hp<=0 || p.GuardTicks>0 || p.Deck+p.Y>1.2f)continue;
                        if(Length(p.X-StoneX(i,j),p.Z-StoneZ(i,j))<=1.6f)Hurt(Claw,p,92);
                    }
                }
            }
        }
        public bool BehindStone(float x,float z,float fromX,float fromZ)
        {
            float dx=x-fromX,dz=z-fromZ;
            float len=Max(.001f,dx*dx+dz*dz);
            for(int i=0;i<RuinTick.Length;i++)
            {
                if(RuinTick[i]==0)continue;
                for(int j=0;j<3;j++)
                {
                    if(HuntTick-RuinTick[i]<StoneTime(j))continue;
                    float rx=StoneX(i,j)-fromX,rz=StoneZ(i,j)-fromZ;
                    float t=(rx*dx+rz*dz)/len;
                    if(t>.01f && t<1 && Length(rx-dx*t,rz-dz*t)<1.25f)return true;
                }
            }
            return false;
        }

        public int Side=>Pattern==2?-1:Pattern==0 && Strike>0?1:Strike%2==0?-1:1;
        public bool SweepAttack=>Pattern==0 || Pattern==2;
        public bool Exposed=>Titan && Strike>0 && Age>=0 && !Catching && Age<ExposureTicks;
        public bool Danger(float x,float z)
        {
            float dx=x-AimX,dz=z-AimZ;
            if(!SweepAttack)return dx*dx+dz*dz<=SlamRadius*SlamRadius;
            float c=(float)Cos(Heading*Rad),s=(float)Sin(Heading*Rad);
            return (dx*c+dz*s)*Side>=-2 && Abs(dz*c-dx*s)<=SweepWidth;
        }

        // Reachable anatomy, never separate health bars. Rebuild target
        // positions from the same clock on the host and each renderer.
        public BattlePlayer[] Limbs {get;}=new BattlePlayer[5];
        readonly int[] soreness=new int[4];

        public bool LoadedLeg(int i)=>i<4 && !Severed(i) && (Severed(i^1) || soreness[i^1]>HuntTick) && soreness[i]<=HuntTick;
        public int StompIn(int i)=>soreness[i]-HuntTick;
        const int LiftTicks=246;
        public float JointLift(int i)
        {
            if(i==4)return 0;
            float u=Max(0,Min(1,StompIn(i)/(float)LiftTicks));
            if(u==0 || u==1)return 0;
            return (float)Sin(PI*u)*8;
        }
        ushort jointLights;
        public void LocateLimbs()
        {
            for(int i=0;i<5;i++)
            {
                bool hook=i==4;
                int side=(i&1)==0?-1:1;
                float stride=(float)Sin((Severed(i)?cuts[i]:HuntTick)*.009+i*1.9);
                var q=Limbs[i];
                if(q==null)q=Limbs[i]=new BattlePlayer {Id=-301-i,Team=1,Champion="joint",Name="Chuddle",MaxHp=9999};
                q.X=hook?HookTipX:side*(i<2?11.85f+.6f*stride:40+stride);
                q.Z=hook?HookTipZ:i<2?((Trial==4 || Trial==5)?-5:-19.6f)+stride:-14+stride*2;
                q.Deck=hook?HookDeck:WalkingFloor(q.X,q.Z);
                if(Severed(i))
                {
                    q.Hp=q.Y=0;
                    q.Flash=party.IsHost?Down(q.Flash):((jointLights>>(3*i))&7)/38f;
                    continue;
                }
                q.Y=JointLift(i);
                if(!hook && party.IsHost && soreness[i]>0 && StompIn(i)==0)
                {
                    foreach(var p in Players)
                    {
                        if(p.Build==null || p.Hp<=0 || p.Y>1 || Abs(p.Deck-q.Deck)>2 ||
                            Length(p.X-q.X,p.Z-q.Z)>3.9f)continue;
                        if(p.GuardTicks>0 && p.GuardAge<=GuardWindow)Hurt(p,Claw,82,slot:0,titanCounter:true);
                        else Hurt(Claw,p,p.GuardTicks>0?71:310);
                    }
                }
                q.Hp=(hook?HookAt>0 && HookAge>=-9 && HookAge<=48:HuntTick>=132 && q.Y<2 && (StompIn(i)<=0 || StompIn(i)>LiftTicks-15)) && Winner<0?9999:0;
                q.Flash=party.IsHost?Down(q.Flash):((jointLights>>(3*i))&7)/38f;
            }
        }
        static float SpendVenom(BattlePlayer hunter)
        {
            int charges=hunter.Venom;
            hunter.Venom=0;
            return charges*38;
        }

        bool JointDamage(BattlePlayer source,BattlePlayer limb,float amount,bool direct,int slot)
        {
            int i=-301-limb.Id;
            if(i<0 || i>=Limbs.Length || limb!=Limbs[i])return false;
            if(limb.Hp<=0 || source.Build==null || Abs(source.Deck+source.Y-limb.Deck-limb.Y)>4.5f)return true;
            // Higher joints give a better angle. The first blow makes the
            // leg recoil after a short combo window and exposes its opposite.
            float scale=i==4?1.25f:(i>=2?.88f:.66f)*(LoadedLeg(i)?1.45f:1);
            if(i<4)
            {
                if(soreness[i]<=HuntTick)
                {
                    // Re-engaging the foot immediately after a stomp tears the
                    // old wound. A hunter can commit to one leg or change sides.
                    if(soreness[i]>0 && HuntTick-soreness[i]<100)
                    {
                        amount+=105;
                        source.Hp=Min(source.MaxHp,source.Hp+85);
                    }
                    soreness[i]=HuntTick+LiftTicks+61;
                }
                if(direct && ++wounds[i]==3)
                {
                    // Finish a joint across multiple openings, even with different hunters.
                    // Keep committed blows and guard windows intact. Delay the next tell.
                    cuts[i]=HuntTick;soreness[i]=0;
                    limb.Hp=limb.Y=0;
                    amount+=85;
                    if(Strike>0 && Age< -32)Impact+=36;
                    nextHunt=Max(nextHunt,HuntTick+88);
                }
                // The outer pair already carries a higher base damage factor.
                if(Trial==9 && Length(limb.X-MarkX,limb.Z-MarkZ)<BeaconRadius)scale*=2.5f;
                if(Trial==1 && source.Y>.6f)scale*=1.6f;
                if(SplitJoint==i && HuntTick<SplitUntil)scale*=2.1f;
            }
            if(i==4 && (Trial==4 || Trial==5 || Trial==7))scale*=1.65f;
            if(Trial==3 && BroodCharge>0 && direct){amount+=65*BroodCharge;BroodCharge=0;}
            if(Trial==0 && direct)amount+=SpendVenom(source);
            limb.Flash=.18f;
            Hurt(source,Claw,amount*scale,direct,slot,titanCounter:true);
            return true;
        }

        // The other pincer can hunt a flanker or lead a retreat while the
        // party works on the embedded claw.
        public int HookAt {get;private set;}
        public int HookAge=>HuntTick-HookAt;
        public int HookMode {get;private set;}
        public int HookSide {get;private set;}
        public int HookVictim {get;private set;}
        public float HookX,HookZ,HookY,HookDX,HookDZ;
        public float HookPath=>HookMode==1?Min(1,Max(0,HookAge/40f)):HookMode==2?Min(1,Max(0,HookAge/36f)):0;
        public float HookDeck
        {
            get
            {
                if(HookAt<=0 || HookAge<=0 || HookMode==2)return HookY;
                float t=Min(1,HookAge/(HookMode==1?6f:18f));
                float surface=WalkingFloor(HookTipX,HookTipZ);
                return HookY+Min(0,surface-HookY)*t*t*(3-2*t);
            }
        }
        public float HookTipX=>HookX+HookDX*HookPath;
        public float HookTipZ=>HookZ+HookDZ*HookPath;
        int nextHunt,hookMask;
        int hookTarget;
        void CrossHunt()
        {
            if((Strike==0 && Trial==0) || Winner>=0)return;
            if(HuntTick>=nextHunt && !Catching && Exposed && Age>18)
            {
                BattlePlayer prey=null;
                float best=-999;
                foreach(var p in Players)
                {
                    if(p.Build==null || p.Hp<=0)continue;
                    // Early solo: reserve an uninterrupted opportunity to learn
                    // the catch unless the hunter attacks first.
                    if(Strike==1 && Players.Count==2 && p.Threat<95)continue;
                    float score=p.Threat*.25f+(p.Deck>5?120:0)+(p.Id!=TargetId?90:0)+p.Deck*5;
                    if(score>best){prey=p;best=score;}
                }
                if(prey!=null)
                {
                    hookTarget=prey.Id;HookSide=-Side;
                    HookMode=prey.Deck>2?3:
                        Length(prey.RunX,prey.RunZ)>.048f || prey.GuardAge>0?1:2;
                    // Remember the defender, even if another hunter drew the
                    // pincer. Change the next read once, before showing its tell.
                    int parried=prey.ParriedHook;
                    prey.ParriedHook=0;
                    if(HookMode==parried && HookMode!=3)HookMode=3-HookMode;
                    HookAt=HuntTick+(FrenzyTick>0?53:73)+(parried==3 && HookMode==3?14:0);
                    nextHunt=HuntTick+(FrenzyTick>0?181:RelicTick>0?219:267);
                    hookMask=0;HookVictim=0;
                }
            }
            if(HookAt==0 || HookAge>60)return;
            if(HookAge<=-28)
            {
                var p=Players.Find(a=>a.Id==hookTarget);
                if(p==null || p.Hp<=0){HookAt=0;return;}
                float vx=p.RunX*33+p.EvadeX,vz=p.RunZ*33+p.EvadeZ;
                float d=Max(.001f,Length(vx,vz));
                float lead=Min(7,d)/d;
                HookX=p.X+lead*vx;HookZ=p.Z+lead*vz;
                if(HookMode==1)
                {
                    // Scissor across the predicted escape, crossing the
                    // runner's path halfway through a continuous rake.
                    float across=Max(.5f,d);
                    HookDX=-vz/across*16;HookDZ=vx/across*16;
                    if(d<.5f){HookDX=HookSide*16;HookDZ=0;}
                    HookX-=HookDX*.5f;HookZ-=HookDZ*.5f;
                }
                else {HookDX=HookSide*9;HookDZ=4;}
                HookY=p.Deck;
                if(Trial==4 && RuinTick[0]==0)
                {
                    HookX=-18;HookZ=-14;HookY=6;
                }
                if(Trial==5 && RuinTick[1]==0)
                {
                    HookX=12;HookZ=-14;HookY=6;HookDX=19;HookDZ=0;
                }
            }
            if(HookAge<0)return;
            float x=HookTipX,z=HookTipZ;
            if(HookMode==2 && HookVictim!=0)
            {
                var p=Players.Find(a=>a.Id==HookVictim);
                if(p==null || p.Hp<=0 || HookAge>=36){HookVictim=0;return;}
                if(p.Jump){p.Jump=false;HookVictim=0;return;}
                p.X=x;p.Z=z;BoundCourt(p);
                return;
            }
            if(HookAge>(HookMode==1?40:0))return;
            const float crusherRadius=5.25f;
            if(HookMode==3)
            {
                // A timed counter saves the roof and everybody beneath the
                // blow, independent of where the defender sits in party order.
                foreach(var p in Players)
                    if(p.Build!=null && p.Hp>0 && !p.Protected &&
                       p.GuardTicks>0 && p.GuardAge<=GuardWindow && Length(p.X-x,p.Z-z)<=crusherRadius)
                    {
                        ParryHook(p);
                        return;
                    }
                bool sacrifice=Trial==4 && RuinTick[0]==0;
                Crater(x,z,crusherRadius);
                if(sacrifice && Length(Me.X-x,Me.Z-z)>crusherRadius)Pulse(320);
            }
            else if(HookMode==1 && HookAge%6==0 && (Trial!=5 || HookAge>=24))Crater(x,z,2.65f);
            for(int i=0;i<Players.Count;i++)
            {
                var p=Players[i];
                if((hookMask&(1<<i))!=0 || p.Build==null || p.Hp<=0 || p.Protected)continue;
                if(Length(p.X-x,p.Z-z)>(HookMode==3?crusherRadius:2.65f))continue;
                if(HookMode!=3 && (Abs(p.Deck+p.Y-HookDeck)>1.1f || BehindStone(p.X,p.Z,x,z)))continue;
                hookMask|=1<<i;
                if(p.GuardTicks>0)
                {
                    if(p.GuardAge<=GuardWindow){ParryHook(p);return;}
                    Hurt(Claw,p,55);
                    HookAt=HuntTick-49;return;
                }
                Hurt(Claw,p,HookMode==3?280:HookMode==1?210:145);
                if(HookMode==2 && p.Hp>0){HookVictim=p.Id;break;}
                if(Winner>=0)return;
            }
        }
        void ParryHook(BattlePlayer defender)
        {
            defender.ParriedHook=HookMode;
            Hurt(defender,Claw,70,slot:0,titanCounter:true);
            HookAt=HuntTick-49;
        }
        void TickTitan()
        {
            HuntTick++;
            Masonry();
            if(Winner>=0)return;
            TestPattern();
            if(Winner>=0)return;
            ObserveHunters();
            CrossHunt();
            LocateLimbs();
            if(Winner>=0)return;
            TickBacklash();
            TickBrood();
            if(Winner>=0)return;
            // The amulet is optional. There is no extraction or survival timer.
            if(RelicTick>0 && BlessingTick==0)
            {
                foreach(var p in Players)
                {
                    float dz=p.Z-17;
                    if(p.Build==null || p.Hp<=0 || p.X*p.X+dz*dz>9)continue;
                    BlessingTick=HuntTick;
                    foreach(var ally in Players)
                        if(ally.Build!=null && ally.Hp>0)ally.Hp=Min(ally.MaxHp,ally.Hp+ally.MaxHp*.4f);
                    break;
                }
            }
            if(Age>=(Strike==0?94:ExposureTicks+29))
            {
                Strike++;Catcher=0;
                PlanStrike();
            }
            if(Strike>0 && Age<=-32)Predict();
            // One physical pincer. The nearest eligible defender catches for everyone.
            // Reuse the normal stamina, cancellation, cooldown and clash snapshots.
            if(Age==0 && Strike>0)
            {
                BattlePlayer defender=null;
                float closest=float.MaxValue;
                foreach(var p in Players)
                {
                    if(p.Build==null || p.Hp<=0 || p.GuardTicks<=0 || p.GuardAge>GuardWindow || Abs(p.Deck-AimY)>2 || !Danger(p.X,p.Z))continue;
                    float distance=Length(p.X-AimX,p.Z-AimZ);
                    if(distance>=closest || distance>6)continue;
                    defender=p;closest=distance;
                }
                if(defender!=null && BlockContact(Claw,defender))
                {
                    Catcher=defender.Id;
                    AimX=defender.X;AimZ=defender.Z;AimY=defender.Deck;
                    Hurt(defender,Claw,70,slot:0,titanCounter:true);
                }
            }
            if(Age==0 && Strike>0)RememberImpact();
            if(Age==0 && !Catching)
            {
                if(FoldsDown && Strike>0)
                {
                    // The falling wrist punches a second bowl through the outer lip.
                    Crater(AimX+Side*8,AimZ,5.6f);
                    BreakRoute(AimX+Side*16,AimZ,7.2f);
                }
                Crater(AimX,AimZ,Strike==0?6:FoldsDown?8:SweepAttack?Max(4.6f,SweepWidth+1):SlamRadius);
                // Rake the earth under the approaching palm. A sweep up on a
                // parapet tears down the parapet without cutting a trench in mid-air.
                if(Strike>0 && SweepAttack && AimY<=.4f)
                {
                    float dx=Side*(float)Cos(Heading*Rad),dz=Side*(float)Sin(Heading*Rad);
                    for(int j=1;j<=4;j++)
                    {
                        float x=AimX+dx*j*3.3f,z=AimZ+dz*j*3.3f;
                        if(Length(x,z)>CourtRadius)break;
                        Crater(x,z,3.95f-j*.32f);
                    }
                }
            }
            if(Age>0)AimY=Min(AimY,Max(Ledge(AimX,AimZ),AimY-.21f));
            Claw.Deck=Exposed?AimY:0;
            Claw.X=Exposed?AimX:100;
            Claw.Z=Exposed?AimZ:100;
            if(Trial==3 && BridgeDown && OnTine)
            {
                // Move the melee contact point along the back of the claw.
                Claw.X=Me.X+Side*.65f;Claw.Z=AimZ;Claw.Deck=Me.Deck;
            }
            if(Age!=0 || Catching)return;
            foreach(var p in Players)
            {
                if(p.Build==null || p.Hp<=0 || !Danger(p.X,p.Z))continue;
                if(SweepAttack && Abs(p.Deck+p.Y-AimY)>1.1f)continue;
                Hurt(Claw,p,p.GuardTicks>0?185:SweepAttack?430:605);
            }
        }

        static void BoundCourt(BattlePlayer p)
        {
            float distance=Length(p.X,p.Z);
            if(distance<=CourtRadius)return;
            p.X*=CourtRadius/distance;p.Z*=CourtRadius/distance;
        }
        // Sweep the movement segment so a dash cannot pass through an intact belfry.
        void CheckTower(BattlePlayer p,float x,float z)
        {
            if(p.Build==null || p.Hp<=0)return;
            for(int side=-1;side<=1;side+=2)
            {
                if(side<0?HuntTick>=360:RuinTick[11]>0)continue;
                float dx=p.X-x,dz=p.Z-z,rx=x-(side<0?-23:13),rz=z-13;
                float t=Max(0,Min(1,-(rx*dx+rz*dz)/Max(.00001f,dx*dx+dz*dz)));
                if(Length(rx+t*dx,rz+t*dz)<3.45f){p.X=x;p.Z=z;}
            }
        }
        public BattlePlayer[] Brood {get;private set;}=System.Array.Empty<BattlePlayer>();
        static BattlePlayer Hatchling(int slot)=>new BattlePlayer { Id=-201-slot,Team=1,Champion="hatchling",Name="Chuddle spawn",MaxHp=85 };
        void PrepareBrood()
        {
            Brood=new BattlePlayer[6];
            for(int i=0;i<Brood.Length;i++)Brood[i]=Hatchling(i);
        }

        void Hatch(int count,float x,float z)
        {
            for(int i=0;i<Brood.Length && count>0;i++)
            {
                if(Brood[i].Hp>0 || HuntTick<broodReturns[i])continue;
                var q=Brood[i]=Hatchling(i);
                if(Trial==0)q.MaxHp=48;
                q.Hp=q.MaxHp;q.Born=HuntTick;
                q.X=x+(i%2==0?-1:1)*(1+i*.44f);q.Z=z-i*.48f;
                q.Yaw=180;count--;
            }
        }

        readonly int[] broodReturns=new int[6];
        void Swarm(BattlePlayer p,int side)
        {
            // Two compact files. Change the angle of each reinforcement,
            // keeping the six network slots and their death animations intact.
            float heading=side*(MarkCount%3-1)*38;
            if(Length(p.X,p.Z)>CourtRadius-12)
                heading=(float)Atan2(-p.X,-p.Z)/Rad;
            float dx=Dx(heading),dz=Dz(heading);
            for(int i=0;i<Brood.Length;i++)
            {
                var old=Brood[i];
                if(old.Hp>0 || HuntTick<broodReturns[i])continue;
                float across=(i%3-1)*1.46f+(i<3?-1:1)*1.9f*side;
                float ahead=(i<3?7:8.4f)+.31f*(i%3);
                var q=Brood[i]=Hatchling(i);
                q.Hp=q.MaxHp=48;
                q.Born=HuntTick;q.DamageSerial=old.DamageSerial;
                q.X=p.X+dx*ahead+dz*across;
                q.Z=p.Z+dz*ahead-dx*across;
                q.Yaw=heading+180;
            }
        }

        void CleaveBrood(BattlePlayer source,BattlePlayer first,int slot)
        {
            // A single confirmed attack tears through a local pack. Do not
            // chain off splash damage into a second pack across the arena.
            float floor=WalkingFloor(first.X,first.Z)+first.Y;
            foreach(var q in Brood)
            {
                if(Winner>=0)return;
                if(q==first || q.Hp<=0 || Distance(first,q)>3.85f ||
                    Abs(WalkingFloor(q.X,q.Z)+q.Y-floor)>1.65f)continue;
                Hurt(source,q,q.MaxHp*2,slot:slot,broodSplash:true);
            }
        }

        void TickBrood()
        {
            if(Trial==3)
            {
                if(HuntTick>=138 && TrialAge>0 && TrialAge%45==0)
                    Swarm(Me,(TrialAge/45%2==0?1:-1));
            }
            else
            {
                if(Trial==0)
                {
                    // The first pack crosses from the broken west tower. Later
                    // packs spill out of fresh impacts, away from the blade tip.
                    if(HuntTick==400)Hatch(Min(6,Players.Count+2),-8,2);
                    if(Strike>0 && Age==ExposureTicks-18 && Strike%2==1)
                        Hatch(3,Clamp(AimX+Side*7,39),Clamp(AimZ+5,39));
                }
                else if(HuntTick==400)Hatch(Players.Count,-23,9);
                if(RelicTick>0 && HuntTick==RelicTick+26)Hatch(Trial==0?4:Players.Count,13,9);
                if(FrenzyTick>0 && HuntTick==FrenzyTick+19)Hatch(6,0,18);
            }
            combatants.Clear();combatants.AddRange(Players);combatants.AddRange(Brood);combatants.AddRange(Limbs);
            foreach(var q in Brood)
            {
                if(q.Hp<=0 || Winner>=0)continue;
                q.Flash=Down(q.Flash);q.Slow=Down(q.Slow);q.Stun=Down(q.Stun);q.Bind.Advance();
                if(q.Burn>0){q.Burn=Down(q.Burn);Hurt(q.FireFrom,q,45*Dt,false);}
                if(q.Hp<=0)continue;
                if(AdvanceLaunch(q) || q.Stun>0 || q.RootTicks>0 || Catching)
                {
                    q.Bite=0;continue;
                }
                if(q.Bite>0)
                {
                    // Facing locks during the tell. Jump, sidestep, guard or interrupt.
                    if(--q.Bite!=0)continue;
                    q.Bite=-55;
                    foreach(var p in Players)
                    {
                        if(p.Build==null || p.Hp<=0 || Abs(p.Deck+p.Y-WalkingFloor(q.X,q.Z))>.74f || !HitArea(p,q.X,q.Z,q.Yaw,2.15f,.48f))continue;
                        if(p.GuardTicks>0)
                        {
                            Hurt(p,q,q.Hp,titanCounter:true);
                            Hurt(p,Claw,35,slot:0,titanCounter:true);
                        }
                        else Hurt(q,p,52);
                        break;
                    }
                    continue;
                }
                if(q.Bite<0 && ++q.Bite< -38)continue;
                BattlePlayer prey=null;
                float best=float.MaxValue;
                foreach(var p in Players)
                {
                    if(p.Build==null || p.Hp<=0)continue;
                    float d=Distance(p,q);
                    if(d<best){prey=p;best=d;}
                }
                if(prey==null)continue;
                q.Yaw=(float)Atan2(prey.X-q.X,prey.Z-q.Z)/Rad;
                if(best<1.55f)
                {
                    // Keep the final claw tell and its first recovery frames readable.
                    // A bite already in flight always resolves at its advertised time.
                    if(q.Bite==0 && !(Trial==0 && Strike>0 && Age>=-44 && Age<=-15))q.Bite=30;
                    continue;
                }
                float pace=(q.Slow>0?2.2f:Trial==3?6.4f:4.65f)*Dt;
                float heading=q.Yaw+12*(float)Sin(HuntTick*.095+q.Id*2);
                float dx=Dx(heading),dz=Dz(heading);
                foreach(var other in Brood)
                {
                    if(other==q || other.Hp<=0)continue;
                    float gap=Distance(q,other);
                    if(gap>=1.45f)continue;
                    float repel=(1.45f-gap)/Max(.05f,gap);
                    dx+=(q.X-other.X)*repel;dz+=(q.Z-other.Z)*repel;
                }
                float scale=pace/Max(1,Length(dx,dz));
                q.X=Clamp(q.X+dx*scale,CourtRadius);q.Z=Clamp(q.Z+dz*scale,CourtRadius);
                BoundCourt(q);
            }
        }
        int HuntBytes=>30+4+28+6*15+23+2*(Players.Count-1);
        void WriteHunt()
        {
            output.Write(HookAt);output.Write((byte)HookMode);output.Write((sbyte)HookSide);output.Write(HookVictim);
            Coord(HookX);Coord(HookZ);Coord(HookY);Coord(HookDX);Coord(HookDZ);
            // Keep the existing two bytes per leg. Intact joints carry a 9-bit lift
            // timer and wound count. Detached ones carry the age of the break.
            for(int i=0;i<4;i++)
                output.Write((ushort)(Severed(i)?0x8000|Min(32767,HuntTick-cuts[i]):
                    (wounds[i]<<9)|Max(0,soreness[i]-HuntTick)));
            // Five three-bit joint flashes fit the reserved word.
            int flashes=0;
            for(int i=0;i<5;i++)
                flashes|=(int)Min(7,Ceiling((Limbs[i]?.Flash??0)*38))<<(i*3);
            output.Write((ushort)flashes);
            output.Write((sbyte)Round(Heading*2));output.Write((byte)Round(SweepWidth*20));output.Write((byte)Round(SlamRadius*20));
            output.Write(TargetId);output.Write((byte)Pattern);Coord(AimY);
            // Fragment flight completes well within 254 ticks. Preserve
            // exact recent times and a persistent collapsed state after that.
            output.Write(HuntTick);
            foreach(var tick in RuinTick)output.Write((byte)(tick==0?0:Min(255,1+HuntTick-tick)));
            foreach(var p in Players)if(p.Build!=null)Coord(p.Deck);
            output.Write(Catcher);output.Write(BlessingTick);output.Write(Impact);output.Write(Strike);
            output.Write(RelicTick);output.Write(FrenzyTick);
            output.Write((short)Round(AimX*100));output.Write((short)Round(AimZ*100));
            // Five hunters, six brood slots. Flash <= .18 occupies the low five bits.
            int hunter=0;
            foreach(var q in Brood)
            {
                int state=0;
                if(hunter<Players.Count)
                {
                    var h=Players[hunter++];
                    state=h.Venom|(h.RidingTine?4:0);
                }
                output.Write(q.Born);output.Write((short)Round(q.X*100));output.Write((short)Round(q.Z*100));
                output.Write((short)Round(q.Y*100));output.Write((short)Round(q.Yaw*80));
                output.Write((byte)Ceiling(Max(0,Min(q.MaxHp,q.Hp))));output.Write((sbyte)q.Bite);output.Write((byte)(Min(31,(int)Round(q.Flash*100))|(state<<5)));
            }
        }
        void ReadHunt(System.IO.BinaryReader r)
        {
            HookAt=r.ReadInt32();HookMode=r.ReadByte();HookSide=r.ReadSByte();HookVictim=r.ReadInt32();
            HookX=r.ReadInt16()*.01f;HookZ=r.ReadInt16()*.01f;HookY=r.ReadInt16()*.01f;
            HookDX=r.ReadInt16()*.01f;HookDZ=r.ReadInt16()*.01f;
            for(int i=0;i<4;i++)soreness[i]=r.ReadUInt16();
            jointLights=r.ReadUInt16();
            Heading=r.ReadSByte()*.5f;SweepWidth=r.ReadByte()/20f;SlamRadius=r.ReadByte()/20f;
            TargetId=r.ReadInt32();Pattern=r.ReadByte();AimY=r.ReadInt16()*.01f;
            HuntTick=r.ReadInt32();
            for(int i=0;i<4;i++)
            {
                int state=soreness[i];
                if((state&0x8000)!=0)
                {
                    if(cuts[i]==0)cuts[i]=Max(1,HuntTick-(state&32767));
                    wounds[i]=3;soreness[i]=0;
                }
                else
                {
                    cuts[i]=0;wounds[i]=(state>>9)&3;
                    soreness[i]=HuntTick+(state&511);
                }
            }
            for(int i=0;i<RuinTick.Length;i++){
                int age=r.ReadByte();
                RuinTick[i]=age==0?0:HuntTick-age+1;
            }
            foreach(var p in Players)if(p.Build!=null)p.Deck=r.ReadInt16()*.01f;
            Catcher=r.ReadInt32();BlessingTick=r.ReadInt32();Impact=r.ReadInt32();Strike=r.ReadInt32();
            RelicTick=r.ReadInt32();FrenzyTick=r.ReadInt32();
            AimX=r.ReadInt16()*.01f;AimZ=r.ReadInt16()*.01f;
            Claw.Deck=Exposed?AimY:0;
            int hunter=0;
            foreach(var q in Brood)
            {
                q.Born=r.ReadInt32();q.X=r.ReadInt16()*.01f;q.Z=r.ReadInt16()*.01f;
                q.Y=r.ReadInt16()*.01f;q.Yaw=r.ReadInt16()/80f;
                q.Hp=r.ReadByte();q.Bite=r.ReadSByte();int state=r.ReadByte();
                q.Flash=(state&31)*.01f;
                if(hunter<Players.Count)
                {
                    var h=Players[hunter++];
                    h.Venom=(state>>5)&3;
                    h.RidingTine=(state&128)!=0;
                }
            }
        }
    }
}

namespace ChudSelect.Frontend
{
    public sealed partial class SharedBattle
    {
        // A successful catch protects the entire party from the second hit.
        // Players may also cross inside the ring, leap it or spend guard.
        public const int BacklashAt=58;
        public bool Backlash=>Titan && Strike>0 && Catcher==0 && Age>=9 && Age<=BacklashAt;
        public float InnerRadius=>SweepAttack?3.8f:6;
        public float OuterRadius=>SweepAttack?9:13;
        public float WaveRadius=>OuterRadius-(OuterRadius-InnerRadius)*(Age-9)/(BacklashAt-9);
        readonly System.Collections.Generic.Dictionary<int,float> waveDistance=new System.Collections.Generic.Dictionary<int,float>();
        readonly System.Collections.Generic.HashSet<int> crossedWave=new System.Collections.Generic.HashSet<int>();
        void TickBacklash()
        {
            if(!Backlash)return;
            if(Age==9){waveDistance.Clear();crossedWave.Clear();}
            foreach(var p in Players)
            {
                if(p.Build==null || p.Hp<=0 || crossedWave.Contains(p.Id))continue;
                float delta=Length(p.X-AimX,p.Z-AimZ)-WaveRadius;
                bool crossed=waveDistance.TryGetValue(p.Id,out float prev) && (prev<0)!=(delta<0);
                waveDistance[p.Id]=delta;
                if(!crossed && System.Math.Abs(delta)>.22f)continue;
                crossedWave.Add(p.Id);
                if(p.Deck+p.Y>.82f || p.GuardTicks>0 || BehindStone(p.X,p.Z,AimX,AimZ))continue;
                Hurt(Claw,p,SweepAttack?110:155);
            }
        }
        public bool CatchCue(BattlePlayer p)=>Strike>0 && Winner<0 && Age<0 && Age>=-GuardWindow &&
            p.Hp>0 && p.Stun<=0 && !p.Protected && !p.Airborne && p.Y<=.001f && p.Vertical<=0 &&
            p.GuardCooldown==0 && p.GuardStamina>0 && p.GuardTicks==0 && p.ClashTicks==0 &&
            Danger(p.X,p.Z) && System.Math.Abs(p.Deck-AimY)<=2 && Length(p.X-AimX,p.Z-AimZ)<=6;
    }
}
