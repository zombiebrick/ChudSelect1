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
        public const int Prelude=180,EyeStart=100,EyeEnd=168,RideDuration=240;
        public const float CourtRadius=65;
        public static bool InCourt(float x,float z)=>x*x+z*z<=CourtRadius*CourtRadius+.001f;
        public int Rider {get;private set;}
        public int RideAge {get;private set;}
        public bool Riding=>Rider!=0;
        public float Climb {get;private set;}
        public float Balance {get;private set;}
        public int DropAt {get;private set;}=EyeEnd;
        public bool Gripping {get;private set;}
        bool holdingEdge;
        public bool EyeOpen=>Riding && !EyeHit && RideAge>=EyeStart && RideAge<DropAt;
        public bool EyeAligned=>Climb>=.7f && Abs(Balance)<=.5f;
        public string RideHint=>RideAge>=DropAt?"WASD   Steer the landing":
            EyeHit?"Eye struck   •   Space   Leap":
            Abs(Balance)>.5f?(Balance>0?"A   Lean left   •   F   Grip":"D   Lean right   •   F   Grip"):
            Climb<.7f?"W   Climb   •   A/D   Balance   •   Space   Leap":
            !EyeOpen?"F   Grip   •   Watch the iris":Gripping?"Release grip   •   LMB   Strike":
            "Tap LMB   •   Strike the eye";
        public bool EyeHit {get;private set;}
        public bool CanBoard(BattlePlayer p)=>Exposed && Winner<0 && p!=null && p.Build!=null &&
            p.Hp>0 && p.Stun<=0 && p.RootTicks==0 && !p.Protected && p.Y<=.001f && p.Vertical<=0 &&
            p.Id!=HookVictim && p.ClashTicks==0 && Length(p.X-AimX,p.Z-AimZ)<=4;

        void ReleaseRide()
        {
            Rider=RideAge=0;
            Climb=Balance=0;DropAt=EyeEnd;Gripping=holdingEdge=false;
            EyeHit=false;
        }
        // Riding is a temporary combat state. Retain the host's footprint for landing.
        // The client computes the cinematic transport from the shared age.
        bool Carry()
        {
            if(!Riding && Exposed)
            {
                BattlePlayer nearest=null;
                float best=float.PositiveInfinity;
                foreach(var p in Players)
                {
                    if(!p.Jump || p.Timeout<=0 || !CanBoard(p))continue;
                    float gap=Length(p.X-AimX,p.Z-AimZ);
                    if(gap>best || (gap==best && nearest!=null && p.Id>=nearest.Id))continue;
                    nearest=p;best=gap;
                }
                if(nearest==null)return false;
                // Resolve simultaneous inputs against the same pre-movement positions.
                Rider=nearest.Id;holdingEdge=nearest.Attack;
                nearest.Speed=0;nearest.GuardTicks=0;
            }
            else if(Riding)RideAge++;
            if(!Riding)return false;
            var hunter=Players.Find(p=>p.Id==Rider);
            if(hunter==null || hunter.Hp<=0 || RideAge>=DropAt+(RideDuration-EyeEnd))
            {
                ReleaseRide();
                return true;
            }
            bool live=hunter.Timeout>0;
            float x=live?hunter.MoveX:0,z=live?hunter.MoveZ:0;
            if(RideAge>=24 && RideAge<DropAt && live && hunter.Jump)DropAt=RideAge;
            Gripping=RideAge<DropAt && live && hunter.GuardHeld;
            if(RideAge>=DropAt)
            {
                float step=.23f/Max(1,Length(x,z));
                hunter.X+=step*x;hunter.Z+=step*z;
                BoundCourt(hunter);
                hunter.Deck=Floor(hunter.X,hunter.Z,RuinTick);
                return false;
            }
            if(RideAge>=12)
            {
                // The wrist banks on the ascent and reverses when the eye opens.
                float crosswind=RideAge<65?.008f:RideAge<104?-.003f:-.011f;
                if(Gripping)Balance*=.87f;
                else
                {
                    Balance=Clamp(Balance+x*.036f+crosswind*Side,1);
                    Climb=Max(0,Min(1,Climb+z*.016f-(Abs(Balance)>.78f?.025f:0)));
                    if(Abs(Balance)>=1)DropAt=RideAge;
                }
            }
            bool pressed=hunter.Click || (hunter.Attack && !holdingEdge);
            holdingEdge=hunter.Attack;
            if(EyeOpen && EyeAligned && !Gripping && live && pressed)
            {
                EyeHit=true;
                Hurt(hunter,Claw,440,true,0);
            }
            return false;
        }
        public int Impact {get;private set;}=360;
        public int Strike {get;private set;}
        public int RelicTick {get;private set;}
        public int BlessingTick {get;private set;}
        public int FrenzyTick {get;private set;}
        public int Catcher {get;private set;}
        public bool Catching=>Catcher!=0 && Age>=0 && Age<ClashDuration;
        // Keep the opening stable if a phase change occurs during a combo.
        public int ExposureTicks=>(Catcher!=0?ClashDuration:0)+
            (FrenzyTick>0 && FrenzyTick<=Impact?92:RelicTick>0 && RelicTick<=Impact?105:120);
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
                if(Length(dx,dz)>1 || p.Hp<=0 || p.Id==Rider)p.RunX=p.RunZ=0;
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
            AimY=Floor(AimX,AimZ,RuinTick);
            if(WardAt(AimX,AimZ,out _)>=0 && target.Deck<.5f && SweepAttack)AimY=0;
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
            if(!Catching)BreakRoute(AimX,AimZ);
        }
        internal void BreakRoute(float x,float z)
        {
            int ward=WardAt(x,z,out _);
            for(int i=0;i<RuinTick.Length;i++)
                if(RuinTick[i]==0 && (i==ward || Length(x-SiteX(i),z-SiteZ(i))<=(i==12?4.8f:6)))RuinTick[i]=HuntTick;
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
                        if(p.Build==null || p.Hp<=0 || p.Id==Rider || p.GuardTicks>0 || p.Deck+p.Y>1.2f)continue;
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
        public bool Exposed=>Titan && !Riding && Strike>0 && Age>=0 && !Catching && Age<ExposureTicks;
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
        readonly float[] strain=new float[4];
        public bool LoadedLeg(int i)=>i<4 && soreness[i^1]>HuntTick && soreness[i]<=HuntTick;
        public int StompIn(int i)=>soreness[i]-HuntTick;
        const int LiftTicks=246;
        public float JointLift(int i)
        {
            if(i==4)return 0;
            float u=Max(0,Min(1,StompIn(i)/(float)LiftTicks));
            if(u==0 || u==1)return 0;
            return (float)Sin(PI*u)*8;
        }
        public void LocateLimbs()
        {
            for(int i=0;i<5;i++)
            {
                bool hook=i==4;
                int side=(i&1)==0?-1:1;
                float stride=(float)Sin(HuntTick*.009+i*1.9);
                var q=Limbs[i];
                if(q==null)q=Limbs[i]=new BattlePlayer {Id=-301-i,Team=1,Champion="joint",Name="Chuddle",MaxHp=9999};
                q.X=hook?HookTipX:side*(i<2?11.85f+.6f*stride:40+stride);
                q.Z=hook?HookTipZ:i<2?-16.6f+stride:-14+stride*2;
                q.Deck=hook?HookY:Floor(q.X,q.Z,RuinTick);
                q.Y=JointLift(i);
                if(!hook && party.IsHost && soreness[i]>0 && StompIn(i)==0)
                {
                    foreach(var p in Players)
                    {
                        if(p.Build==null || p.Id==Rider || p.Hp<=0 || p.Y>1 || Abs(p.Deck-q.Deck)>2 ||
                            Length(p.X-q.X,p.Z-q.Z)>3.9f)continue;
                        if(p.GuardTicks>0 && p.GuardAge<=GuardWindow)Hurt(p,Claw,82,slot:0,titanCounter:true);
                        else Hurt(Claw,p,p.GuardTicks>0?71:310);
                    }
                }
                q.Hp=(hook?HookAt>0 && HookAge>=-9 && HookAge<=48:HuntTick>=132 && q.Y<2 && (StompIn(i)<=0 || StompIn(i)>LiftTicks-15)) && Winner<0?9999:0;
                q.Flash=Down(q.Flash);
            }
        }
        bool JointDamage(BattlePlayer source,BattlePlayer limb,float amount,bool direct,int slot)
        {
            int i=-301-limb.Id;
            if(i<0 || i>=Limbs.Length || limb!=Limbs[i])return false;
            if(limb.Hp<=0 || source.Build==null || source.Id==Rider || Abs(source.Deck+source.Y-limb.Deck-limb.Y)>4.5f)return true;
            // Higher joints give a better angle. The first blow makes the
            // leg recoil after a short combo window and exposes its opposite.
            float scale=i==4?1.25f:(i>=2?.88f:.66f)*(LoadedLeg(i)?1.45f:1);
            if(i<4)
            {
                if(soreness[i]<=HuntTick){soreness[i]=HuntTick+LiftTicks+35;strain[i]=0;}
                strain[i]+=amount*scale;
                if(strain[i]>160+45*(Players.Count-2))soreness[i]=Min(soreness[i],HuntTick+LiftTicks-15);
            }
            limb.Flash=.18f;
            Hurt(source,Claw,amount*scale,direct,slot,titanCounter:true);
            return true;
        }

        // The other pincer can hunt a flanker or lead a retreat while the
        // party works on the embedded claw. Its own clock survives boarding.
        public int HookAt {get;private set;}
        public int HookAge=>HuntTick-HookAt;
        public int HookMode {get;private set;}
        public int HookSide {get;private set;}
        public int HookVictim {get;private set;}
        public float HookX,HookZ,HookY,HookDX,HookDZ;
        public float HookPath=>HookMode==1?Min(1,Max(0,HookAge/40f)):HookMode==2?Min(1,Max(0,HookAge/36f)):0;
        public float HookTipX=>HookX+HookDX*HookPath;
        public float HookTipZ=>HookZ+HookDZ*HookPath;
        int nextHunt,hookMask;
        int hookTarget;
        void CrossHunt()
        {
            if(Strike==0 || Winner>=0)return;
            if(HuntTick>=nextHunt && !Catching && (Exposed || Riding) && Age>18)
            {
                BattlePlayer prey=null;
                float best=-999;
                foreach(var p in Players)
                {
                    if(p.Build==null || p.Hp<=0 || p.Id==Rider)continue;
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
                    HookAt=HuntTick+(FrenzyTick>0?53:73);
                    nextHunt=HuntTick+(FrenzyTick>0?181:RelicTick>0?219:267);
                    hookMask=0;HookVictim=0;
                }
            }
            if(HookAt==0 || HookAge>60)return;
            if(HookAge<=-28)
            {
                var p=Players.Find(a=>a.Id==hookTarget);
                if(p==null || p.Hp<=0 || p.Id==Rider){HookAt=0;return;}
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
            }
            if(HookAge<0)return;
            float x=HookTipX,z=HookTipZ;
            if(HookMode==2 && HookVictim!=0)
            {
                var p=Players.Find(a=>a.Id==HookVictim);
                if(p==null || p.Hp<=0 || p.Id==Rider || HookAge>=36){HookVictim=0;return;}
                if(p.Jump){p.Jump=false;HookVictim=0;return;}
                p.X=x;p.Z=z;BoundCourt(p);
                return;
            }
            if(HookAge>(HookMode==1?40:0))return;
            if(HookMode==3 || HookMode==1 && HookAge%6==0)BreakRoute(x,z);
            for(int i=0;i<Players.Count;i++)
            {
                var p=Players[i];
                if((hookMask&(1<<i))!=0 || p.Build==null || p.Id==Rider || p.Hp<=0 || p.Protected)continue;
                if(Length(p.X-x,p.Z-z)>(HookMode==3?5.25f:2.65f))continue;
                if(HookMode!=3 && (Abs(p.Deck+p.Y-HookY)>1.1f || BehindStone(p.X,p.Z,x,z)))continue;
                hookMask|=1<<i;
                if(p.GuardTicks>0)
                {
                    if(p.GuardAge<=GuardWindow)Hurt(p,Claw,70,slot:0,titanCounter:true);
                    else Hurt(Claw,p,55);
                    HookAt=HuntTick-49;return;
                }
                Hurt(Claw,p,HookMode==3?280:HookMode==1?210:145);
                if(HookMode==2 && p.Hp>0){HookVictim=p.Id;break;}
                if(Winner>=0)return;
            }
        }
        void TickTitan()
        {
            HuntTick++;
            Masonry();
            if(Winner>=0)return;
            ObserveHunters();
            CrossHunt();
            LocateLimbs();
            if(Winner>=0)return;
            bool landed=Carry();
            if(Winner>=0){ReleaseRide();return;}
            TickBacklash();
            TickBrood();
            if(Winner>=0)return;
            // The amulet is optional. There is no extraction or survival timer.
            if(RelicTick>0 && BlessingTick==0)
            {
                foreach(var p in Players)
                {
                    float dz=p.Z-17;
                    if(p.Build==null || p.Id==Rider || p.Hp<=0 || p.X*p.X+dz*dz>9)continue;
                    BlessingTick=HuntTick;
                    foreach(var ally in Players)
                        if(ally.Build!=null && ally.Hp>0)ally.Hp=Min(ally.MaxHp,ally.Hp+ally.MaxHp*.4f);
                    break;
                }
            }
            if(landed || (!Riding && Age>= (Strike==0?94:ExposureTicks+29)))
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
            if(Age>0 && !Riding)AimY=Min(AimY,Max(Floor(AimX,AimZ,RuinTick),AimY-.21f));
            Claw.Deck=Exposed || Riding?AimY:0;
            Claw.X=Exposed || Riding?AimX:100;
            Claw.Z=Exposed || Riding?AimZ:100;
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
                if(Brood[i].Hp>0)continue;
                var q=Brood[i]=Hatchling(i);
                q.Hp=q.MaxHp;q.Born=HuntTick;
                q.X=x+(i%2==0?-1:1)*(1+i*.44f);q.Z=z-i*.48f;
                q.Yaw=180;count--;
            }
        }

        void TickBrood()
        {
            if(HuntTick==400)Hatch(Players.Count,-23,9);
            if(RelicTick>0 && HuntTick==RelicTick+26)Hatch(Players.Count,13,9);
            if(FrenzyTick>0 && HuntTick==FrenzyTick+19)Hatch(6,0,18);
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
                        if(p.Build==null || p.Id==Rider || p.Hp<=0 || Abs(p.Deck+p.Y-Floor(q.X,q.Z,RuinTick))>.74f || !HitArea(p,q.X,q.Z,q.Yaw,2.15f,.48f))continue;
                        if(p.GuardTicks>0)
                        {
                            Hurt(p,q,q.Hp);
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
                    if(p.Build==null || p.Id==Rider || p.Hp<=0)continue;
                    float d=Distance(p,q);
                    if(d<best){prey=p;best=d;}
                }
                if(prey==null)continue;
                q.Yaw=(float)Atan2(prey.X-q.X,prey.Z-q.Z)/Rad;
                if(best<1.55f)
                {
                    if(q.Bite==0)q.Bite=30;
                    continue;
                }
                float pace=(q.Slow>0?2.2f:4.65f)*Dt;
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
        int HuntBytes=>30+4+32+6*15+6+23+2*(Players.Count-1);
        void WriteHunt()
        {
            output.Write(HookAt);output.Write((byte)HookMode);output.Write((sbyte)HookSide);output.Write(HookVictim);
            Coord(HookX);Coord(HookZ);Coord(HookY);Coord(HookDX);Coord(HookDZ);
            foreach(int until in soreness)output.Write((ushort)Max(0,until-HuntTick));
            output.Write((ushort)0);
            output.Write((sbyte)Round(Heading*2));output.Write((byte)Round(SweepWidth*20));output.Write((byte)Round(SlamRadius*20));
            output.Write(TargetId);output.Write((byte)Pattern);Coord(AimY);
            // Fragment flight completes well within 254 ticks. Preserve
            // exact recent times and a persistent collapsed state after that.
            output.Write(HuntTick);
            foreach(var tick in RuinTick)output.Write((byte)(tick==0?0:Min(255,1+HuntTick-tick)));
            foreach(var p in Players)if(p.Build!=null)Coord(p.Deck);
            output.Write(Rider);output.Write((byte)RideAge);output.Write(EyeHit);
            output.Write((byte)Round(Climb*100));output.Write((sbyte)Round(Balance*100));
            output.Write((byte)DropAt);output.Write(Gripping);
            output.Write(Catcher);output.Write(BlessingTick);output.Write(Impact);output.Write(Strike);
            output.Write(RelicTick);output.Write(FrenzyTick);
            output.Write((short)Round(AimX*100));output.Write((short)Round(AimZ*100));
            foreach(var q in Brood)
            {
                output.Write(q.Born);output.Write((short)Round(q.X*100));output.Write((short)Round(q.Z*100));
                output.Write((short)Round(q.Y*100));output.Write((short)Round(q.Yaw*80));
                output.Write((byte)Ceiling(Max(0,Min(q.MaxHp,q.Hp))));output.Write((sbyte)q.Bite);output.Write((byte)Round(q.Flash*100));
            }
        }
        void ReadHunt(System.IO.BinaryReader r)
        {
            HookAt=r.ReadInt32();HookMode=r.ReadByte();HookSide=r.ReadSByte();HookVictim=r.ReadInt32();
            HookX=r.ReadInt16()*.01f;HookZ=r.ReadInt16()*.01f;HookY=r.ReadInt16()*.01f;
            HookDX=r.ReadInt16()*.01f;HookDZ=r.ReadInt16()*.01f;
            for(int i=0;i<4;i++)soreness[i]=r.ReadUInt16();
            r.ReadUInt16();
            Heading=r.ReadSByte()*.5f;SweepWidth=r.ReadByte()/20f;SlamRadius=r.ReadByte()/20f;
            TargetId=r.ReadInt32();Pattern=r.ReadByte();AimY=r.ReadInt16()*.01f;
            HuntTick=r.ReadInt32();
            for(int i=0;i<4;i++)soreness[i]+=HuntTick;
            for(int i=0;i<RuinTick.Length;i++){
                int age=r.ReadByte();
                RuinTick[i]=age==0?0:HuntTick-age+1;
            }
            foreach(var p in Players)if(p.Build!=null)p.Deck=r.ReadInt16()*.01f;
            Rider=r.ReadInt32();RideAge=r.ReadByte();EyeHit=r.ReadBoolean();
            Climb=r.ReadByte()*.01f;Balance=r.ReadSByte()*.01f;
            DropAt=r.ReadByte();Gripping=r.ReadBoolean();
            Catcher=r.ReadInt32();BlessingTick=r.ReadInt32();Impact=r.ReadInt32();Strike=r.ReadInt32();
            RelicTick=r.ReadInt32();FrenzyTick=r.ReadInt32();
            AimX=r.ReadInt16()*.01f;AimZ=r.ReadInt16()*.01f;
            Claw.Deck=Exposed || Riding?AimY:0;
            foreach(var q in Brood)
            {
                q.Born=r.ReadInt32();q.X=r.ReadInt16()*.01f;q.Z=r.ReadInt16()*.01f;
                q.Y=r.ReadInt16()*.01f;q.Yaw=r.ReadInt16()/80f;
                q.Hp=r.ReadByte();q.Bite=r.ReadSByte();q.Flash=r.ReadByte()*.01f;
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
        public bool Backlash=>Titan && !Riding && Strike>0 && Catcher==0 && Age>=9 && Age<=BacklashAt;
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
