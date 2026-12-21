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
                // jump, an active ability or roll recovery at an automatic boundary.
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
            if(DrillTick==ContactAt-(Drill==1?DrillBiteTicks:Drill==2?MaceAutoTicks:MaceQContact))
                partner.Controls(0,0,partner.BaseYaw,Drill==2,false,false,Drill==2?0:1,0,false);
            else partner.Controls(0,0,partner.BaseYaw,false,false,false,0,0,false);
            if(DrillTick==ContactAt+1)
            {
                DrillResult=partner.Hits>previousContact?"HIT":partner.Cast==previousCast?"INTERRUPTED":"DODGED";
                if(Gauntlet)
                {
                    Attempts++;
                    if(DrillResult=="DODGED")Defences++;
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
            Claw.Hp=Claw.MaxHp=id==3?2450:1660;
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
                if(d<=BeaconRadius && p.Y<1.2f && !p.Evading && Winner<0)Hurt(Claw,p,170);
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
                    if(p.Y>.55f || p.Evading){Resonance=1;Pulse(95);}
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
        // Reserved snapshot field for older presentation probes. A roll never arrests a strike.
        public int Catcher=>0;
        int clearOfCrest;
        // Both masks use roster order on the host and replicas. Closing the slot
        // of a disconnected ally must not transfer a dodge to another hunter.
        void ForgetHunter(int i)
        {
            int lower=(1<<i)-1;
            hookMask=(hookMask&lower)|((hookMask>>1)&~lower);
            clearOfCrest=(clearOfCrest&lower)|((clearOfCrest>>1)&~lower);
        }
        public bool EvadedSlam(BattlePlayer p)
        {
            int index=Players.IndexOf(p);
            return index>=0 && (clearOfCrest&(1<<index))!=0;
        }
        public bool Catching=>false;
        // The two claws have independent HP pools. Each landing preserves the
        // plate state on that side, with a fresh shell only after mutation.
        public bool SecondClaw=>Trial==0 && FrenzyTick>0;
        // Opening beats share the authoritative 60 Hz procession clock.
        public const int RidgeShot=-402, FirstRise=-220, SecondRise=-116, CrownShot=-12;
        public const int RiseStagger=10;
        // Only the leading left wrist is moving alone. SecondRise is the
        // outer crest of the paired lift, not a second camera cut.
        public static int RisingSide(float tick)=>tick>=FirstRise && tick<FirstRise+RiseStagger?-1:0;
        public int MutationAge=>SecondClaw?HuntTick-FrenzyTick:-1;
        public const int MutationHandoff=720, MutationTicks=MutationHandoff+78, BellCrash=576,
            HardenStart=252, HardenEnd=462, BellDrop=520, HammerWindup=110;
        // Keep the authored jaw, eye and rupture keys in sync with the bell.
        // The playable lead-in retains its original one-frame-per-tick clock.
        public float MoltFrame
        {
            get
            {
                int age=MutationAge;
                if(age<0)return -1;
                if(age<=HardenStart)return age*44f/HardenStart;
                if(age<=HardenEnd)return 44+(age-HardenStart)*32f/(HardenEnd-HardenStart);
                if(age<=BellDrop)return 76+(age-HardenEnd)*2f/(BellDrop-HardenEnd);
                if(age<=BellCrash)return 78+(age-BellDrop)*6f/(BellCrash-BellDrop);
                if(age<=MutationHandoff)return 84+(age-BellCrash)*48f/(MutationHandoff-BellCrash);
                return 132+age-MutationHandoff;
            }
        }
        public bool MutationCinematic=>Mutating && MutationAge<MutationHandoff;
        public bool MutationBreaksTower=>SecondClaw && (RuinTick[11]==0 || RuinTick[11]==FrenzyTick+BellCrash);
        public bool Mutating=>SecondClaw && MutationAge<MutationTicks;
        public const int ShellSections=8;
        public float PlateLength=>4f;
        int reactionStart;
        public const int ReactionTicks=240;
        public bool SecondGreen=>reactionStart>0 && !SecondClaw;
        public bool Reacting=>SecondGreen && HuntTick-reactionStart<ReactionTicks;
        public int ReactionAge=>Reacting?HuntTick-reactionStart:-1;
        public bool Cinematic=>Reacting || MutationCinematic;
        int redSide=-1;
        public int ActiveCell=>Side<0?0:1;
        int ShellBank=>(SecondClaw?2:0)+ActiveCell;
        readonly float[][] supports={new float[ShellSections],new float[ShellSections],new float[ShellSections],new float[ShellSections]};
        float[] removed=>supports[ShellBank];
        public float HandShellHealth(int side)
        {
            if(side==Side)return ShellHealth;
            if(!party.IsHost)return remoteShell;
            var bank=supports[(SecondClaw?2:0)+(side<0?0:1)];
            float sum=0;
            for(int i=0;i<ShellSections;i++)sum+=bank[i];
            return Max(0,1-sum/(ShellSections*PlateCapacity));
        }
        float remoteShell=1;
        float PlateCapacity=>(float)Round((160+Claw.MaxHp/40)*(SecondClaw?1.4f:1));
        // Seven eighths of the supports must buckle. A hunter can chase
        // intact armour directly or spread fractures out from a breach.
        public bool BareEnough=>Titan && Trial==0 && ShellHealth<=.125f;
        public const int DrainTicks=180, RetreatTicks=340;
        public const float AmuletX=0, AmuletZ=0, PickupRadius=2;
        int finaleStart;
        readonly float[] cells={1,1};
        public int FinaleAge=>finaleStart==0?-1:HuntTick-finaleStart;
        public bool Draining=>FinaleAge>=0 && FinaleAge<DrainTicks;
        public bool Retreating=>FinaleAge>=DrainTicks && FinaleAge<DrainTicks+RetreatTicks;
        public bool AmuletReady=>FinaleAge>=DrainTicks+RetreatTicks && Winner<0;
        public bool BlueCellsVisible=>SecondClaw && BareEnough && cells[ActiveCell]>0 && finaleStart==0;
        public float CellHealth(int i)=>cells[i];
        public float BlueCellX(int i)=>AimX+Side*1.5f;
        public float BlueCellZ(int i)=>AimZ-1.42f;
        int CellTarget(BattlePlayer source)
        {
            // Each grounded hand carries its own relay, reachable from either flank.
            return cells[ActiveCell]>0?ActiveCell:-1;
        }

        internal float DamageCell(int socket,float amount)
        {
            float dealt=Min(amount,cells[socket]*Claw.MaxHp*.25f);
            cells[socket]=Max(0,cells[socket]-dealt*4/Claw.MaxHp);
            if(cells[socket]<.000001f)cells[socket]=0;
            return dealt;
        }

        internal float BreakSupport(int section,int region,int cell,float amount)
        {
            int support=section;
            if(removed[section]>=PlateCapacity)
            {
                for(int d=1;d<ShellSections;d++)
                {
                    if(section>=d && removed[section-d]<PlateCapacity){support=section-d;break;}
                    if(section+d<ShellSections && removed[section+d]<PlateCapacity){support=section+d;break;}
                }
                // Support HP can spill over. Surface damage stays at the contact.
            }
            float dealt=Min(amount,PlateCapacity-removed[support]);
            removed[support]+=dealt;
            if(dealt>0)
            {
                ChipShell(region,cell,(int)Ceiling(20*dealt/PlateCapacity));
                if(removed[support]>=PlateCapacity)Shed(support,true);
            }
            return dealt;
        }

        void BeginDrain()
        {
            finaleStart=HuntTick;
            Claw.Burn=0;Claw.FireFrom=null;
            clearOfCrest=0;
            foreach(var q in Brood)q.Hp=0;
            foreach(var p in Players)
            {
                p.ClashTicks=p.ClashPartner=p.RollTicks=0;
                p.Defending=p.RidingTine=false;
                if(p.Build!=null)p.Deck=WalkingFloor(p.X,p.Z);
            }
            sendTimer=0;
        }

        void TickFinale()
        {
            if(!AmuletReady)return;
            if(RelicTick==0)RelicTick=HuntTick;
            foreach(var p in Players)
            {
                if(p.Build==null || p.Hp<=0 || p.Y>.75f || Abs(p.Deck-WalkingFloor(AmuletX,AmuletZ))>1.4f ||
                    Length(p.X-AmuletX,p.Z-AmuletZ)>PickupRadius)continue;
                Winner=p.Team;
                Scores[p.Team]++;
                sendTimer=0;
                return;
            }
        }
        public int HitPlate {get;private set;}
        public int HitCell {get;private set;}
        public int HitSection {get;private set;}
        int burningPlate,burningCell,burningSection;
        public const int ShellRegions=16;
        readonly ulong[][] scarsByHand={new ulong[ShellRegions],new ulong[ShellRegions],new ulong[ShellRegions],new ulong[ShellRegions]};
        ulong[] brokenShell=>scarsByHand[ShellBank];
        readonly uint[] dirtyShell=new uint[4];
        public ulong GreenMask(int side,int section)=>scarsByHand[side<0?0:1][section];
        public ulong RedMask(int side,int section)=>scarsByHand[side<0?2:3][section];
        public ulong ShellMask(int section)=>brokenShell[section];
        public bool ShellGone(int section,int row,int spoke)=>
            (brokenShell[section]&(1UL<<(row*16+spoke)))!=0;
        int ShellContact(BattlePlayer source,int section,float run)
        {
            // The last section ends at 30 m. Its four bands are half-width.
            float start=section<8?section*4:30+(section-8)*4;
            int row=Max(0,Min(3,(int)((run-start)*(section==7?2:1))));
            // A ranged hit can cross the forearm beyond the shooter's
            // nearest point. Take the tangent at the actual hit station.
            var centre=JawPoint(Max(0,run));
            var axis=run<=30?jawAxis:JawPoint(run+.1f)-JawPoint(Max(30.001f,run-.1f));
            float across=((source.Z-centre.Z)*axis.X-(source.X-centre.X)*axis.Z)/
                Max(.001f,Length(axis.X,axis.Z));
            float up=source.Deck+source.Y+1-centre.Y;
            int spoke=(int)Round(Atan2(up,across)*8/PI)&15;
            return row*16+spoke;
        }
        // Walk outward from the actual strike on one continuous 64 x 16
        // cylinder. The 64-bit packet boundaries have no geometric meaning.
        void ChipShell(int section,int cell,int count,bool workshop=false)
        {
            int origin=section*4+(cell>>4),spoke=cell&15;
            int seed=unchecked(HuntTick*7919+origin*271+spoke*53);
            var mask=brokenShell;
            int first=workshop?section*4:0,end=workshop?section*4+3:63;
            // Bias the advancing edge toward one of two diagonal faults.
            // A fresh impact always opens its own cell first. Repeated blows
            // extend the nearest lip instead of cutting a rectangular band.
            int rake=(seed&4)==0?1:-1;
            for(int radius=0;radius<=74 && count>0;radius++)
            {
                int lo=Max(first,origin-radius),hi=Min(end,origin+radius);
                for(int y=lo;y<=hi && count>0;y++)
                {
                    int word=y>>2,dy=y-origin;
                    if(mask[word]==ulong.MaxValue)continue;
                    int span=Min(8,radius-Abs(dy));
                    for(int dx=-span;dx<=Min(7,span) && count>0;dx++)
                    {
                        int x=(spoke+dx)&15;
                        ulong bit=1UL<<((y&3)*16+x);
                        if((mask[word]&bit)!=0)continue;
                        uint hash=unchecked((uint)(seed+y*977+x*3571)*2654435761u);
                        int delay=(int)(hash>>30);
                        if(dx==0 && dy==0)delay=0;
                        else if(dx*dy*rake>0)delay/=2;
                        if(Abs(dx)+Abs(dy)+delay!=radius)continue;
                        mask[word]|=bit;
                        dirtyShell[ShellBank]|=1u<<word;
                        count--;
                    }
                }
            }
        }
        float ClawBase=>SecondClaw?0:Claw.MaxHp*.5f;
        public float PlateHealth(int i)=>Titan && i>=0 && i<ShellSections?Max(0,1-removed[i]/PlateCapacity):1;
        public int PlateAt(float x)=>Max(0,Min(ShellSections-1,(int)((x-AimX)*Side/PlateLength)));
        public float PlateX(int i)=>AimX+Side*(i+.5f)*PlateLength;
        public bool ShellOpen
        {
            get
            {
                for(int i=0;i<ShellSections;i++)if(PlateHealth(i)<=0)return true;
                return false;
            }
        }
        public float ShellHealth
        {
            get
            {
                float health=0;
                for(int i=0;i<ShellSections;i++)health+=PlateHealth(i);
                return health/ShellSections;
            }
        }
        public float FleshHealth=>Titan?Max(0,Min(1,(Claw.Hp-ClawBase)*2/Claw.MaxHp)):0;
        public float WeakX=>PlateX(HitPlate);
        public float WeakZ=>AimZ;
#if UNITY_EDITOR || !UNITY_5_3_OR_NEWER
        public void WorkshopReadyQ()
        {
            if(party.IsHost && party.Members.Count==1 && Me.SwordKit!=null)Me.SwordKit.Cd[0]=0;
        }
        public void WorkshopCell(int index,float fraction)
        {
            if(!SecondClaw || !party.IsHost || party.Members.Count!=1 || index<0 || index>1 || finaleStart!=0)return;
            cells[index]=Max(0,Min(1,fraction));
            Claw.Hp=(cells[0]+cells[1])*.25f*Claw.MaxHp;
        }
        public void WorkshopPlate(int index,float fraction)
        {
            if(!Titan || Trial!=0 || !party.IsHost || party.Members.Count!=1 || index<0 || index>=ShellSections)return;
            removed[index]=PlateCapacity*(1-Max(0,Min(1,fraction)));
            HitSection=HitPlate=index;
            HitCell=Side>0?8:0;
            brokenShell[index]=0;
            ChipShell(index,HitCell,(int)Ceiling(56*removed[index]/PlateCapacity),true);
        }
#endif
        public bool BrokenBrace=>Trial==0 && Strike>0 && Severed(Side<0?2:3) && CutTick(Side<0?2:3)<Impact;
        public int ExposureTicks=>Trial==0?(Strike>0 && SweepAttack?BacklashAt:SecondClaw?210:255):(BrokenBrace?42:0)+
            (FoldsDown?202:FrenzyTick>0 && FrenzyTick<=Impact?92:RelicTick>0 && RelicTick<=Impact?105:120);
        // A committed vertical strike creates a short ramp. Never rotate a sweep.
        public bool FoldsDown=>Trial==3 || Trial==0 && Strike>0 && !SweepAttack;
        // Distances follow the longitudinal sections of Claw/build.py.
        public bool BridgeDown=>FoldsDown && Exposed && Age>=16;
        public bool OnTine=>Me.RidingTine;
        static float TineWidth(float run)=>.66f+2.15f*(float)Pow(Max(0,run/19),.65);
        // CathedralSweep.blend folded pose, sampled at metre intervals along the claw.
        static readonly float[] tineProfile={-.26f,.87f,2.12f,3.46f,4.4f,5.18f,5.87f,6.5f,7.1f,
            7.6f,8.07f,8.44f,8.78f,9.06f,9.22f,9.3f,9.26f,9.01f,8.94f,7.76f,8.06f,8.38f,
            8.79f,9.02f,9.13f,9.16f,9.11f,9.07f,8.75f,8.81f,8.59f};
        public float TineTop(float run,float cross=0)
        {
            float s=Max(0,Min(run,tineProfile.Length-1));
            int i=Min((int)s,tineProfile.Length-2);
            float ratio=cross/TineWidth(run);
            return AimY+tineProfile[i]+(s-i)*(tineProfile[i+1]-tineProfile[i])-.68f*ratio*ratio;
        }
        bool WalkTine(BattlePlayer p)
        {
            bool riding=p.RidingTine;
            p.RidingTine=false;
            if(!BridgeDown || p.Mantle>0)return false;
            float run=(p.X-AimX)*Side;
            float cross=Abs(p.Z-AimZ);
            if(Trial==0)
            {
                if(run<0 || run>ShellSections*PlateLength || cross>TineWidth(run))return false;
                float level=TineTop(run,cross);
                if(level<WalkingFloor(p.X,p.Z) || level<p.Deck-.65f || level>p.Deck+(riding?.95f:run<1?1.85f:.65f))return false;
                p.Deck=level;
                p.RidingTine=true;
                return true;
            }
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
        public const int LockLead=44,RollLead=16;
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
            if(z< -28 || z>37 || a>37)return 0;
            float u=Grade((z-(x<0?-1:4))/(x<0?21:16));
            float spine=11-5*u+(x<0?1:-1)*u*(1-u)*5;
            float flank=Grade((a-2.55f)/(2.25f+2.6f*(1-Grade((z-12)/7))))*Grade((9-Abs(a-spine))/6);
            float outcrop=(float)(Sin(.83*x+z*.35)+.53*Sin(1.79*z-x*.61)+.3*Sin(2.7*x+z));
            float choir=(5.97f*u+outcrop*u*(1-u)*.38f)*flank*Grade((26-z)/5.5f);
            float gully=(a-9.5f-.19f*z)/6,drain=(z+3)/10;
            float ditch=1.34f*Grade(1-gully*gully-drain*drain);
            float bank=(a-24)/9,run=(z-4)/9;
            // Slopes beside the entry nave, interrupted by an ancient streambed.
            float slope=(a-9-.11f*(z+19))/6.7f,south=(z+19)/8.5f;
            float ridge=(float)(3.3+.24*Sin(.67*x-.38*z)+.15*Cos(.41*x+.58*z));
            float orchard=(a-12.7f)/7.7f,spur=(z-5)/7;
            float downs=(a-27)/6,brook=(z+14)/11;
            // Broad vegetated channels. Use this same surface for feet, meadow and scars.
            float channel=(a-8-.45f*(float)Sin(.45f*z))/3.8f;
            float bend=(z-(x<0?4:-6))/7.2f;
            float hollow=.58f*Grade(1-channel*channel-bend*bend);
            return Max(choir,4.65f*Grade(1-orchard*orchard-spur*spur))
                   +ridge*Grade(1-slope*slope-south*south)
                   -hollow-ditch+5.94f*Grade(1-bank*bank-run*run)
                   -1.38f*Grade(1-downs*downs-brook*brook);
        }

        public float ScarHeight(float x,float z)
        {
            // The lowest bowl clips every overlapping rim up to the crest.
            // Switching from minimum to maximum at sea level instead would
            // create a vertical .4 m step where the planted claw cuts twice.
            float rim=0,bowl=.4f,bank=Relief(x,z);
            foreach(var scar in Scars)
            {
                float dx=x-scar.X,dz=z-scar.Z,d2=dx*dx+dz*dz;
                if(d2>=scar.Radius*scar.Radius)continue;
                float r=(float)Sqrt(d2)/scar.Radius;
                float t=r<.8f?r/.8f:(1-r)*5;
                float depth=r<.8f?Min(1.35f,.6f+.12f*scar.Radius):0;
                if(scar.Radius==NaveRadius)
                {
                    // Cut through the raised orchard too. Keep a walkable lip
                    // and a single shared height for actors and the terrain.
                    bank*=Grade((r-.27f)/.73f);
                    if(r<.8f)depth=4.8f;
                }
                float h=(depth+.4f)*t*t*(3-2*t)-depth;
                if(r<.8f)bowl=Min(bowl,h);
                rim=Max(rim,h);
            }
            return bank+Min(bowl,rim);
        }

        public float WalkingFloor(float x,float z)
        {
            float h=Floor(x,z,RuinTick);
            return h>0?h:ScarHeight(x,z);
        }

        public const float NaveRadius=17;
        void CollapseNave()
        {
            Crater(SiteX(11),SiteZ(11),NaveRadius);
            // The long tine rakes the arcade beyond the wrist's impact circle.
            if(RuinTick[12]==0)RuinTick[12]=HuntTick;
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
            bool afterSweep=Strike>1 && SweepAttack;
            var target=PickHunter();
            int windup=FrenzyTick>0?60:RelicTick>0?78:104;
            if(target==null)Pattern=0;
            else if(Strike==1 && target.Threat<18 && Length(target.RunX,target.RunZ)<.09f)Pattern=0;
            else
            {
                // Read sustained movement before committing. Never retarget after lock.
                float pace=Length(target.RunX,target.RunZ);
                bool dive=pace>.085f || target.Deck>0;
                if(Strike==1)Pattern=dive?3:target.EvadeX>0?2:1;
                else if(dive && Pattern!=3)Pattern=3;
                else if(Pattern==1 || Pattern==3)Pattern=target.EvadeX<0?2:0;
                else Pattern=pace>.045f?3:1;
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
            if(Trial==0)
            {
                // The first hit always presents a climb. Rake the hunter's escape
                // lane between landings. Never repeat a rake without a punish.
                bool opener=MutationAge==MutationTicks || SecondGreen && HuntTick-reactionStart==ReactionTicks;
                // A hunter still running or perched above the last impact
                // draws a second overhead. Stationary groups get a low rake.
                bool chase=SecondClaw && target!=null &&
                    (Length(target.RunX,target.RunZ)>.085f || target.Deck>1.5f);
                bool rake=!opener && (!SecondClaw || cells[ActiveCell]>0) && Strike>1 && !afterSweep &&
                    (SecondClaw?!chase || Pattern==3:Pattern!=3 || Strike%3==0);
                if(rake)
                {
                    Pattern=Side>0?0:2;
                    windup=SecondClaw?68:86;
                }
                else
                {
                    // Alternate planted strikes, so a rake cannot consume a
                    // hand's damage window. A drained hand stays withdrawn.
                    if(SecondClaw && !opener && cells[1-ActiveCell]>0)
                    {
                        redSide=-redSide;
                        Claw.Burn=0;Claw.FireFrom=null;
                        HitPlate=HitCell=HitSection=0;
                    }
                    Pattern=SecondClaw?(opener || afterSweep?3:1):Pattern==3?3:1;
                    Heading=0;
                    if(SecondClaw)windup=opener?HammerWindup:afterSweep?76:65;
                }
            }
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
            // Keep the puncture and first plate inside the arena.
            if(Trial==0)
            {
                float limit=(float)Sqrt(Max(0,CourtRadius*CourtRadius-AimZ*AimZ));
                if(limit>=3)AimX=Side*Min(AimX*Side,limit-3);
            }
            // A sweep follows the occupied level, including the open arch
            // below a roof. Do not redirect a gable strike to the choir.
            AimY=SweepAttack || target.Deck>WalkingFloor(target.X,target.Z)+.35f
                ?target.Deck:WalkingFloor(AimX,AimZ);
            if(Age==-LockLead)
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
                        if(p.Build==null || p.Hp<=0 || p.Evading || p.Deck+p.Y>1.2f)continue;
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

        public int Side=>Trial==0?(SecondClaw?redSide:SecondGreen?-1:1):Pattern==2?-1:Pattern==0 && Strike>0?1:Strike%2==0?-1:1;
        public bool SweepAttack=>Pattern==0 || Pattern==2;
        public bool Exposed=>Titan && finaleStart==0 && !Mutating && !Reacting && Strike>0 && (Trial!=0 || !SweepAttack) && Age>=0 && Age<ExposureTicks;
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
                // Keep planted talons anchored. The weight shift occurs only while lifted.
                float stride=JointLift(i)*.24f*(i%2==0?-1:1);
                int side=i%2==0?-1:1;
                var q=Limbs[i];
                if(q==null)q=Limbs[i]=new BattlePlayer {Id=-301-i,Team=1,Champion="joint",Name="Chuddle",MaxHp=9999};
                if(Trial==0){q.Hp=q.Y=q.Flash=0;continue;}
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
                        if(!p.Evading)Hurt(Claw,p,310);
                    }
                }
                q.Hp=(hook?HookAt>0 && HookAge>=-9 && HookAge<=48:HuntTick>=132+i*9 && q.Y<2 && (StompIn(i)<=0 || StompIn(i)>LiftTicks-15)) && Winner<0?9999:0;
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
                    // Keep committed blows and roll windows intact. Delay the next tell.
                    cuts[i]=HuntTick;soreness[i]=0;
                    limb.Hp=limb.Y=0;
                    amount+=85;
                    if(Strike>0 && Age< -LockLead)Impact+=36;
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
        public float HookRadius=>HookMode==3?5.25f:2.65f;
        public bool HookDanger(BattlePlayer p)=>Length(p.X-HookTipX,p.Z-HookTipZ)<=HookRadius &&
            (HookMode==3 || Abs(p.Deck+p.Y-HookDeck)<=1.1f && !BehindStone(p.X,p.Z,HookTipX,HookTipZ));
        int nextHunt,hookMask;
        int hookTarget;
        void CrossHunt()
        {
            if((Strike==0 && Trial==0) || Winner>=0)return;
            if(HuntTick>=nextHunt && Exposed && Age>18)
            {
                BattlePlayer prey=null;
                float best=-999;
                foreach(var p in Players)
                {
                    if(p.Build==null || p.Hp<=0)continue;
                    // Early solo: reserve an uninterrupted opportunity to learn
                    // the recovery unless the hunter attacks first.
                    if(Strike==1 && Players.Count==2 && p.Threat<95)continue;
                    float score=p.Threat*.25f+(p.Deck>5?120:0)+(p.Id!=TargetId?90:0)+p.Deck*5;
                    if(score>best){prey=p;best=score;}
                }
                if(prey!=null)
                {
                    hookTarget=prey.Id;HookSide=-Side;
                    HookMode=prey.Deck>2?3:
                        Length(prey.RunX,prey.RunZ)>.048f?1:2;
                    HookAt=HuntTick+(FrenzyTick>0?53:73);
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
                if(p.Jump || p.Evading){p.Jump=false;HookVictim=0;return;}
                p.X=x;p.Z=z;BoundCourt(p);
                return;
            }
            if(HookAge>(HookMode==1?40:0))return;
            if(HookMode==3)
            {
                bool sacrifice=Trial==4 && RuinTick[0]==0;
                Crater(x,z,HookRadius);
                if(sacrifice && Length(Me.X-x,Me.Z-z)>HookRadius)Pulse(320);
            }
            else if(HookMode==1 && HookAge%6==0 && (Trial!=5 || HookAge>=24))Crater(x,z,HookRadius);
            for(int i=0;i<Players.Count;i++)
            {
                var p=Players[i];
                if((hookMask&(1<<i))!=0 || p.Build==null || p.Hp<=0 || (p.Protected && !p.Evading))continue;
                if(!HookDanger(p))continue;
                hookMask|=1<<i;
                if(p.Evading)continue;
                Hurt(Claw,p,HookMode==3?280:HookMode==1?210:145);
                if(HookMode==2 && p.Hp>0){HookVictim=p.Id;break;}
                if(Winner>=0)return;
            }
        }
        void TickTitan()
        {
            HuntTick++;
            if(finaleStart!=0){TickFinale();return;}
            if(Reacting)return;
            if(Mutating)
            {
                // Collapse is scenery during the cut. Its rubble becomes cover
                // without resolving unseen falling-stone hits on the party.
                // Even a belfry broken earlier takes a fresh, replicated ground hit.
                if(MutationAge==BellCrash)CollapseNave();
                return;
            }
            if(MutationAge==MutationTicks || SecondGreen && HuntTick-reactionStart==ReactionTicks)
            {
                Strike++;
                PlanStrike();
            }
            Masonry();
            if(Winner>=0)return;
            TestPattern();
            if(Winner>=0)return;
            ObserveHunters();
            if(Trial!=0)CrossHunt();
            LocateLimbs();
            if(Winner>=0)return;
            TickBacklash();
            TickBrood();
            if(Winner>=0)return;
            // Optional blessing remains exclusive to the alternate trials.
            if(Trial!=0 && RelicTick>0 && BlessingTick==0)
            {
                foreach(var p in Players)
                {
                    float dz=p.Z-17;
                    if(p.Build==null || p.Hp<=0 || p.X*p.X+dz*dz>9)continue;
                    BlessingTick=HuntTick;
                    foreach(var ally in Players)
                        if(ally.Build!=null && ally.Hp>0)ally.Hp=Min(ally.MaxHp,ally.Hp+ally.MaxHp*(Trial==0?.25f:.4f));
                    break;
                }
            }
            if(Age>=(Strike==0?94:ExposureTicks+29))
            {
                Strike++;
                PlanStrike();
            }
            if(Strike>0 && Age<=-LockLead)Predict();
            if(Age==0 && Strike>0)RememberImpact();
            if(Age==0)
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
            if(Age!=0)return;
            clearOfCrest=0;
            foreach(var p in Players)
            {
                if(p.Build==null || p.Hp<=0)continue;
                // An outward roll can leave the imprint before contact. Its own crest
                // would otherwise punish the correct dodge during forced recovery.
                bool direct=Danger(p.X,p.Z) && (!SweepAttack || Abs(p.Deck+p.Y-AimY)<=1.1f);
                if(p.Evading && (direct || Length(p.X-AimX,p.Z-AimZ)<=OuterRadius))
                    clearOfCrest|=1<<Players.IndexOf(p);
                else if(direct)Hurt(Claw,p,SweepAttack?430:605);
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
                // Sweep to first contact and retain the tangential part of the
                // remaining stride. Even a displaced hunter can walk back out.
                const float radius=3.45f;
                float approach=-(rx*dx+rz*dz);
                if(approach<=0)continue;
                float stride2=dx*dx+dz*dz;
                float gap=Max(0,rx*rx+rz*rz-radius*radius);
                float discriminant=approach*approach-stride2*gap;
                if(discriminant<=0)continue;
                float t=gap/(approach+(float)Sqrt(discriminant));
                if(t>=1)continue;
                float nx=rx+t*dx,nz=rz+t*dz;
                float push=-(1-t)*(nx*dx+nz*dz)/Max(.000001f,nx*nx+nz*nz);
                p.X+=nx*push;p.Z+=nz*push;
            }
        }
        public const int BroodLimit=12, ScoutTick=180;
        public struct Morsel
        {
            public float X,Z;
            public int Born,Plate;
            public bool Eaten;
        }
        public readonly Morsel[] Meat=new Morsel[6];
        int nextMeat,lastMeat;
        public const int FeedingAge=78; // 30 ticks in flight, then a visible pulse before consumption.
        void Shed(int plate,bool split)
        {
            if(!split && HuntTick-lastMeat<32)return;
            lastMeat=HuntTick;
            float x=PlateX(plate);
            float z=AimZ+((nextMeat&1)==0?-1:1)*(2.8f+.22f*plate);
            float distance=Length(x,z);
            if(distance>CourtRadius-1)
            {
                float scale=(CourtRadius-1)/distance;
                x*=scale;z*=scale;
            }
            Meat[nextMeat]=new Morsel{X=x,Z=z,Born=HuntTick,Plate=plate};
            nextMeat=(nextMeat+1)%Meat.Length;
        }

        // Only the closest scavenger commits to a scrap. Others keep hunting.
        bool Scavenge(BattlePlayer q)
        {
            if(q.Feeds>=2 || q.Bite>0)return false;
            float best=13;
            int pick=-1;
            for(int i=0;i<Meat.Length;i++)
            {
                var m=Meat[i];
                int age=HuntTick-m.Born;
                if(m.Eaten || m.Born<=0 || age<0 || age>=480)continue;
                float d=Length(q.X-m.X,q.Z-m.Z);
                if(d>=best)continue;
                bool closest=true;
                foreach(var r in Brood)
                {
                    if(r==q || r.Hp<=0 || r.Feeds>=2 || r.Bite>0)continue;
                    if(Length(r.X-m.X,r.Z-m.Z)<d){closest=false;break;}
                }
                if(closest){pick=i;best=d;}
            }
            if(pick<0)return false;
            var food=Meat[pick];
            q.Yaw=(float)Atan2(food.X-q.X,food.Z-q.Z)/Rad;
            if(best>.84f)
            {
                float pace=(q.Slow>0?2:7)*Dt;
                q.X+=Dx(q.Yaw)*pace;q.Z+=Dz(q.Yaw)*pace;
                BoundCourt(q);
            }
            else
            {
                if(HuntTick-food.Born<FeedingAge)return true;
                Meat[pick].Eaten=true;
                q.Feeds++;
                q.MaxHp=q.Hp=BroodBaseHp+59*q.Feeds;
                q.Bite=-88;
            }
            return true;
        }

        int BroodBaseHp=>SecondClaw?72:48;
        public BattlePlayer[] Brood {get;private set;}=System.Array.Empty<BattlePlayer>();
        static BattlePlayer Hatchling(int slot)=>new BattlePlayer { Id=-201-slot,Team=1,Champion="hatchling",Name="Chuddle spawn",MaxHp=85 };
        void PrepareBrood()
        {
            Brood=new BattlePlayer[BroodLimit];
            for(int i=0;i<Brood.Length;i++)Brood[i]=Hatchling(i);
        }

        void Hatch(int count,float x,float z)
        {
            for(int i=0;i<Brood.Length && count>0;i++)
            {
                if(Brood[i].Hp>0 || HuntTick<broodReturns[i])continue;
                var q=Brood[i]=Hatchling(i);
                if(Trial==0)q.MaxHp=BroodBaseHp;
                q.Hp=q.MaxHp;q.Born=HuntTick;
                q.X=x+(i%2==0?-1:1)*(1+i*.44f);q.Z=z-i*.48f;
                if(Trial==0)
                {
                    float arc=i*2.4f+HuntTick*.017f;
                    q.X=x+(1+i%4)*(float)Cos(arc);
                    q.Z=z+(1+i%4)*(float)Sin(arc);
                }
                BoundCourt(q);
                q.Yaw=180;count--;
            }
        }

        readonly int[] broodReturns=new int[BroodLimit];
        void Swarm(BattlePlayer p,int side)
        {
            // Two compact files. Change the angle of each reinforcement,
            // keeping the six network slots and their death animations intact.
            float heading=side*(MarkCount%3-1)*38;
            if(Length(p.X,p.Z)>CourtRadius-12)
                heading=(float)Atan2(-p.X,-p.Z)/Rad;
            float dx=Dx(heading),dz=Dz(heading);
            for(int i=0;i<6;i++)
            {
                var old=Brood[i];
                if(old.Hp>0 || HuntTick<broodReturns[i])continue;
                float across=(i%3-1)*1.46f+(i<3?-1:1)*1.9f*side;
                float ahead=(i<3?7:8.4f)+.31f*(i%3);
                var q=Brood[i]=Hatchling(i);
                q.Hp=q.MaxHp=BroodBaseHp;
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
                if(q==first || q.Hp<=0 || Distance(first,q)>(Trial==0?3.05f:3.85f) ||
                    Abs(WalkingFloor(q.X,q.Z)+q.Y-floor)>1.65f)continue;
                Hurt(source,q,Trial==0?(q.Feeds>0?18:33):q.MaxHp*2,slot:slot,broodSplash:true);
            }
        }

        // Reserve two lunges per nearby pack. Others keep encircling as the
        // first attackers recoil. Never home after a bite telegraph has begun.
        bool BiteLane(BattlePlayer hunter)
        {
            // Plan around contact, not the beginning of the bite. A clean
            // hammer landing buys a full second to reach and punish the claw.
            if(Strike>0 && !Mutating && !Reacting)
            {
                int contact=Age+30;
                if(contact>=-24 && contact<=(SweepAttack?28:60))return false;
                if(SecondClaw && !SweepAttack && contact>=96 && contact<=126)return false;
            }
            int attackers=0;
            foreach(var r in Brood)
            {
                if(r.Hp<=0 || r.Bite<=0 || Distance(r,hunter)>=5.6f)continue;
                // Leave a readable gap between neighbouring lunges. Never
                // allow all nearby mouths to snap on the same simulation tick.
                if(r.Bite>12 || ++attackers>=2)return false;
            }
            return true;
        }

        public bool IsSentry(BattlePlayer q)=>Trial==0 && BridgeDown && ShellOpen && (-q.Id-201)%6==2;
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
                    // Scouts cross the centre during the bell wind-up. The west
                    // tower releases the rest, preserving the opening pack budget.
                    int scouts=Min(4,Players.Count+1);
                    if(HuntTick==ScoutTick)Hatch(scouts,-4,-1);
                    if(HuntTick==400)Hatch(Min(10,Players.Count+6)-scouts,-8,2);
                    if(Exposed && (Age==18 || Age==147))
                    {
                        float flank=Age==18?1:-1;
                        Hatch(Min(BroodLimit,Players.Count+(SecondClaw?11:8)),AimX-Side*4,AimZ+flank*6);
                    }
                }
                else if(HuntTick==400)Hatch(Players.Count,-23,9);
                if(RelicTick>0 && HuntTick==RelicTick+26)Hatch(Trial==0?4:Players.Count,13,9);
                if(Trial!=0 && FrenzyTick>0 && HuntTick==FrenzyTick+19)Hatch(6,0,18);
            }
            combatants.Clear();combatants.AddRange(Players);combatants.AddRange(Brood);combatants.AddRange(Limbs);
            foreach(var q in Brood)
            {
                if(q.Hp<=0 || Winner>=0)continue;
                q.Flash=Down(q.Flash);q.Slow=Down(q.Slow);q.Stun=Down(q.Stun);q.Bind.Advance();
                if(q.Burn>0){q.Burn=Down(q.Burn);Hurt(q.FireFrom,q,45*Dt,false);}
                if(q.Hp<=0)continue;
                if(AdvanceLaunch(q) || q.Stun>0 || q.RootTicks>0)
                {
                    q.Bite=0;continue;
                }
                if(q.Bite>0)
                {
                    // Facing locks during the tell. Jump, sidestep, roll or interrupt.
                    if(Trial==0 && q.Bite<=10)
                    {
                        float advance=SecondClaw?.232f:.193f;
                        foreach(var p in Players)
                        {
                            if(p.Build==null || p.Hp<=0)continue;
                            float along=(p.X-q.X)*Dx(q.Yaw)+(p.Z-q.Z)*Dz(q.Yaw);
                            if(along>=0 && Distance(p,q)<1.2f)advance=0;
                        }
                        q.X+=Dx(q.Yaw)*advance;q.Z+=Dz(q.Yaw)*advance;
                        BoundCourt(q);
                    }
                    if(--q.Bite!=0)continue;
                    q.Bite=-55;
                    foreach(var p in Players)
                    {
                        if(p.Build==null || p.Hp<=0 || Abs(p.Deck+p.Y-WalkingFloor(q.X,q.Z))>(Trial==0?1.06f:.74f) || !HitArea(p,q.X,q.Z,q.Yaw,Trial==0?1.75f:2.15f,.48f))continue;
                        if(p.Evading)continue;
                        // Crick can weather a swarm during his long mace
                        // commitment. Fed brood still pierce the armour.
                        int bite=SecondClaw?59:39;
                        if(p.Champion=="kaiser")bite=bite*2/3;
                        Hurt(q,p,Trial==0?bite+q.Feeds*30:52);
                        break;
                    }
                    continue;
                }
                if(q.Bite< -55){if(++q.Bite==-55)q.Bite=-35;continue;}
                if(q.Bite<0 && ++q.Bite< -38)
                {
                    if(Trial==0){q.X-=Dx(q.Yaw)*.055f;q.Z-=Dz(q.Yaw)*.055f;BoundCourt(q);}
                    continue;
                }
                // Two hatchlings per full clutch defend the open side rather
                // than racing their siblings to every scrap. A close hunter
                // can pull them out of position and interrupt the ambush.
                bool sentry=IsSentry(q);
                if(Trial==0 && !sentry && Scavenge(q))continue;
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
                if(Trial==0 && best>2.1f)
                {
                    float lead=Min(2.4f,prey.Speed*.24f);
                    q.Yaw=(float)Atan2(prey.X+lead*prey.MoveX-q.X,prey.Z+lead*prey.MoveZ-q.Z)/Rad;
                }
                if(best<(Trial==0?3.55f:1.55f))
                {
                    // Keep the final claw tell and its first recovery frames readable.
                    // A bite already in flight always resolves at its advertised time.
                    if(q.Bite==0 && (Trial!=0 || BiteLane(prey))){q.Bite=30;continue;}
                    if(Trial!=0)continue;
                }
                float pace=(q.Slow>0?2.2f:Trial==3?6.4f:Trial==0?(SecondClaw?11.2f:8.6f)+.32f*(-q.Id%4)+q.Feeds*.7f:4.65f)*Dt;
                float heading=q.Yaw+12*(float)Sin(HuntTick*.095+q.Id*2);
                // Scatter out of a descending jaw's footprint instead of
                // stacking over the hunter and concealing the landing.
                if(Trial==0 && Strike>0 && !SweepAttack && Age>=-LockLead && Age<=42 &&
                    Length(q.X-AimX,q.Z-AimZ)<SlamRadius+1)
                {
                    heading=(float)Atan2(q.X-AimX,q.Z-AimZ)/Rad;
                    q.Yaw=heading;
                }
                else if(Trial==0)heading+=(q.Id%2==0?1:-1)*(best<2.8f?114:best<5?71:best<8?26:11);
                if(sentry && best>4.25f)
                {
                    int opening=0;
                    while(opening<ShellSections-1 && PlateHealth(opening)>0)opening++;
                    float ox=PlateX(opening)-q.X,oz=AimZ+(q.Id==-203?-2.35f:2.35f)-q.Z;
                    heading=q.Yaw=(float)Atan2(ox,oz)/Rad;
                    pace=Min(pace,Length(ox,oz));
                }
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
                float nx=Clamp(q.X+dx*scale,CourtRadius),nz=Clamp(q.Z+dz*scale,CourtRadius);
                q.X=nx;q.Z=nz;
                BoundCourt(q);
            }
        }
        int HuntBytes=>30+4+28+BroodLimit*9+Meat.Length*5+23+2*(Players.Count-1);
        // Six actors plus the swarm must fit 720 raw bytes (960 base64).
        // Two signed 12-bit coordinates at 5 cm precision cover the whole court.
        void WriteFloorPoint(float x,float z)
        {
            int packed=((int)Round(x*20)+2048)|(((int)Round(z*20)+2048)<<12);
            output.Write((byte)packed);output.Write((ushort)(packed>>8));
        }
        static void ReadFloorPoint(System.IO.BinaryReader r,out float x,out float z)
        {
            int packed=r.ReadByte()|(r.ReadUInt16()<<8);
            x=((packed&4095)-2048)*.05f;
            z=((packed>>12)-2048)*.05f;
        }
        void WriteHunt()
        {
            // Standard hunts have no cross-hook. Reuse its ten bytes so a
            // five-hunter snapshot stays within the existing transport cap.
            if(Trial==0)
            {
                output.Write(finaleStart);
                output.Write((byte)Ceiling(cells[0]*255));
                output.Write((byte)Ceiling(cells[1]*255));
                output.Write(FrenzyTick); // decode red plate capacity before the support bytes
            }
            else {output.Write(HookAt);output.Write((byte)HookMode);output.Write((sbyte)HookSide);output.Write(HookVictim);}
            if(Trial==0)
            {
                output.Write(reactionStart);
                output.Write((sbyte)redSide);
                output.Write((byte)Ceiling(HandShellHealth(-Side)*255));
                output.Write(0); // reserved in the legacy hook block
            }
            else {Coord(HookX);Coord(HookZ);Coord(HookY);Coord(HookDX);Coord(HookDZ);}
            // Default fight reuses eight leg bytes and the flash word.
            if(Trial==0)
            {
                for(int i=0;i<ShellSections;i++)output.Write((byte)Ceiling(PlateHealth(i)*255));
                output.Write((ushort)(HitPlate|(HitCell<<3)|(HitSection<<9)));
            }
            else
            {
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
            }
            output.Write((sbyte)Round(Heading*2));output.Write((byte)Round(SweepWidth*20));output.Write((byte)Round(SlamRadius*20));
            output.Write(TargetId);output.Write((byte)Pattern);Coord(AimY);
            // Fragment flight completes well within 254 ticks. Preserve
            // exact recent times and a persistent collapsed state after that.
            output.Write(HuntTick);
            foreach(var tick in RuinTick)output.Write((byte)(tick==0?0:Min(255,1+HuntTick-tick)));
            foreach(var p in Players)if(p.Build!=null)Coord(p.Deck);
            output.Write(clearOfCrest);output.Write(BlessingTick);output.Write(Impact);output.Write(Strike);
            output.Write(RelicTick);output.Write(FrenzyTick);
            output.Write((short)Round(AimX*100));output.Write((short)Round(AimZ*100));
            // Five hunters, twelve brood slots. Flash <= .18 occupies the low five bits.
            int hunter=0;
            foreach(var q in Brood)
            {
                int state=0;
                if(hunter<Players.Count)
                {
                    var h=Players[hunter++];
                    state=h.Venom|(h.RidingTine?4:0);
                }
                output.Write((byte)(q.Born==0?0:1+Min(254,Max(0,HuntTick-q.Born))));
                WriteFloorPoint(q.X,q.Z);
                output.Write((byte)((q.Feeds<<6)|Min(63,Max(0,(int)Round(q.Y*6)))));
                output.Write((byte)((int)Round(q.Yaw*256/360)&255));
                output.Write((byte)Ceiling(Max(0,Min(q.MaxHp,q.Hp))));output.Write((sbyte)q.Bite);output.Write((byte)(Min(31,(int)Round(q.Flash*100))|(state<<5)));
            }
            foreach(var m in Meat)
            {
                WriteFloorPoint(m.X,m.Z);
                int age=m.Born==0?0:Min(481,1+Max(0,HuntTick-m.Born));
                output.Write((ushort)(age|(m.Plate<<9)|(m.Eaten?4096:0)));
            }
        }
        void ReadHunt(System.IO.BinaryReader r)
        {
            if(Trial==0)
            {
                finaleStart=r.ReadInt32();
                cells[0]=r.ReadByte()/255f;
                cells[1]=r.ReadByte()/255f;
                FrenzyTick=r.ReadInt32();
            }
            else {HookAt=r.ReadInt32();HookMode=r.ReadByte();HookSide=r.ReadSByte();HookVictim=r.ReadInt32();}
            if(Trial==0)
            {
                reactionStart=r.ReadInt32();
                redSide=r.ReadSByte()<0?-1:1;
                remoteShell=r.ReadByte()/255f;
                r.ReadInt32();
            }
            else {HookX=r.ReadInt16()*.01f;HookZ=r.ReadInt16()*.01f;HookY=r.ReadInt16()*.01f;
            HookDX=r.ReadInt16()*.01f;HookDZ=r.ReadInt16()*.01f;}
            if(Trial==0)
            {
                for(int i=0;i<ShellSections;i++)removed[i]=PlateCapacity*(1-r.ReadByte()/255f);
                int hit=r.ReadUInt16();
                HitPlate=hit&7;HitCell=(hit>>3)&63;HitSection=(hit>>9)&(ShellRegions-1);
            }
            else
            {
                for(int i=0;i<4;i++)soreness[i]=r.ReadUInt16();
                jointLights=r.ReadUInt16();
            }
            Heading=r.ReadSByte()*.5f;SweepWidth=r.ReadByte()/20f;SlamRadius=r.ReadByte()/20f;
            TargetId=r.ReadInt32();Pattern=r.ReadByte();AimY=r.ReadInt16()*.01f;
            HuntTick=r.ReadInt32();
            if(Trial!=0)for(int i=0;i<4;i++)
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
            clearOfCrest=r.ReadInt32();BlessingTick=r.ReadInt32();Impact=r.ReadInt32();Strike=r.ReadInt32();
            RelicTick=r.ReadInt32();FrenzyTick=r.ReadInt32();
            AimX=r.ReadInt16()*.01f;AimZ=r.ReadInt16()*.01f;
            Claw.Deck=Exposed?AimY:0;
            int hunter=0;
            foreach(var q in Brood)
            {
                int age=r.ReadByte();
                if(age<255 || q.Born<=0 || HuntTick-q.Born<254)q.Born=age==0?0:HuntTick-age+1;
                ReadFloorPoint(r,out q.X,out q.Z);
                int height=r.ReadByte();q.Feeds=height>>6;q.MaxHp=Trial==0?BroodBaseHp+59*q.Feeds:85;
                q.Y=(height&63)/6f;q.Yaw=r.ReadByte()*360f/256;
                q.Hp=r.ReadByte();q.Bite=r.ReadSByte();int state=r.ReadByte();
                q.Flash=(state&31)*.01f;
                if(hunter<Players.Count)
                {
                    var h=Players[hunter++];
                    h.Venom=(state>>5)&3;
                    h.RidingTine=(state&128)!=0;
                }
            }
            for(int i=0;i<Meat.Length;i++)
            {
                ReadFloorPoint(r,out Meat[i].X,out Meat[i].Z);
                int bits=r.ReadUInt16(),age=bits&511;
                Meat[i].Born=age==0 || age>480?0:HuntTick-age+1;
                Meat[i].Plate=(bits>>9)&7;Meat[i].Eaten=(bits&4096)!=0;
            }
        }
    }
}

namespace ChudSelect.Frontend
{
    public sealed partial class SharedBattle
    {
        // The crest reaches the end of a roll just as its recovery ends.
        // Crossing the hammer itself safely clears its wake for that hunter.
        public const int BacklashAt=58;
        public bool Rebound=>SecondClaw && Exposed && Age>=100 && Age<=149;
        public bool Backlash=>Titan && !Mutating && !Reacting && Strike>0 && (Age>=9 && Age<=BacklashAt || Rebound);
        public float InnerRadius=>SweepAttack?3.8f:6;
        public float OuterRadius=>SweepAttack?9:13;
        public float WaveRadius=>Rebound?.4f+(OuterRadius-.4f)*(Age-100)/49:
            OuterRadius-(OuterRadius-InnerRadius)*(Age-9)/(BacklashAt-9);
        readonly System.Collections.Generic.Dictionary<int,float> waveDistance=new System.Collections.Generic.Dictionary<int,float>();
        readonly System.Collections.Generic.HashSet<int> crossedWave=new System.Collections.Generic.HashSet<int>();
        public bool AboveCrest(BattlePlayer p)=>p.Deck+p.Y>.82f+(Trial==0?System.Math.Min(0,ScarHeight(p.X,p.Z)):0);
        void TickBacklash()
        {
            if(!Backlash)return;
            if(Rebound && Age==100)clearOfCrest=0;
            if(Age==9 || Rebound && Age==100){waveDistance.Clear();crossedWave.Clear();}
            foreach(var p in Players)
            {
                if(p.Build==null || p.Hp<=0 || EvadedSlam(p) || crossedWave.Contains(p.Id))continue;
                float delta=Length(p.X-AimX,p.Z-AimZ)-WaveRadius;
                bool crossed=waveDistance.TryGetValue(p.Id,out float prev) && (prev<0)!=(delta<0);
                waveDistance[p.Id]=delta;
                if(!crossed && System.Math.Abs(delta)>.22f && !(Rebound && Age==100 && delta<0))continue;
                crossedWave.Add(p.Id);
                if(AboveCrest(p) || p.Evading || BehindStone(p.X,p.Z,AimX,AimZ))continue;
                Hurt(Claw,p,SweepAttack?110:155);
            }
        }
        public bool RollCue(BattlePlayer p)=>Strike>0 && Winner<0 && Age<0 && Age>=-RollLead &&
            CanRoll(p) && Danger(p.X,p.Z) &&
            (!SweepAttack || System.Math.Abs(p.Deck-AimY)<=1.1f);
    }
}
