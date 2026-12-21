using System;
using System.Collections.Generic;
using System.IO;
using static System.Math;

namespace ChudSelect.Frontend
{
    public sealed partial class SharedBattle
    {
        public bool Lane {get;private set;}
        public readonly List<BattlePlayer> Units=new List<BattlePlayer>();
        readonly List<BattlePlayer> combatants=new List<BattlePlayer>();
        List<BattlePlayer> Targets=>Lane || Titan?combatants:Players;
        int ticks,wave;
        public static float Width(float z)=>11+7*Max(0,Min(1,(30-Abs(z))/18));
        public static bool InLane(float x,float z)=>Abs(z)<=100 && Abs(x)<=Width(z);
        void BoundLane(BattlePlayer p)
        {
            p.Z=Clamp(p.Z,100);
            p.X=Clamp(p.X,Width(p.Z));
            // Slide around living pedestals. Dead objectives open the route.
            for(int i=0;i<6;i++)
            {
                var tower=Units[i];
                float dz=p.Z-tower.Z;
                if(tower.Hp<=0 || Abs(dz)>2.15f)continue;
                float distance=Length(p.X,dz);
                if(distance>=2.15f)continue;
                if(Abs(p.X)<.035f)p.X=.035f;
                float scale=2.15f/Length(p.X,dz);
                p.X*=scale;p.Z=tower.Z+dz*scale;
            }
        }
        static int SignOf(BattlePlayer p)=>p.Team==0?-1:1;
        public static bool Market(BattlePlayer p)=>p.TabDown==0 && (p.Hp<=0 || (p.Depth>21?p.Z*SignOf(p)>=79:DistanceFromSpawn(p)<=4));
        static float DistanceFromSpawn(BattlePlayer p)=>Length(p.X-p.BaseX,p.Z-p.BaseZ);
        public bool Locked(BattlePlayer u)=>u.Structure && u.Id!=-1 && u.Id!=-4 && Units[-u.Id-2].Hp>0;
        public BattlePlayer Objective(int team)
        {
            int i=3*team;
            return Units[i].Hp>0?Units[i]:Units[i+1].Hp>0?Units[i+1]:Units[i+2];
        }
        void StartLane()
        {
            Lane=true;
            if(Players.Count%2!=0)
                Players.Add(new BattlePlayer{Id=int.MaxValue,Bot=true,Team=1,BaseYaw=180,BaseX=Players.Count==1?0:Players.Count==3?-4:4,
                    MaxHp=1950,Name="Bellwarden",Champion="kaiser"});
            foreach(var p in Players)
            {
                p.Depth=100;
                if(p.Build==null)p.Build=new AramBuild(p.Champion);
                p.BaseZ=SignOf(p)*92;
                if(p.BaseX==0)p.BaseX=-SignOf(p)*3;
                else p.BaseX*=1.75f;
                p.Spawn();
            }
            // Stable negative IDs keep handles and render instances valid between waves.
            for(int i=0;i<30;i++)
            {
                int team=i<6?i/3:i%2;
                float z=(team==0?-1:1)*(30+28*(i%3));
                var u=new BattlePlayer{Team=team,Id=-1-i,Structure=i<6,BaseZ=z,BaseYaw=180*team,
                    Champion=i>=6?(team==0?"chuddle":"knight"):i%3==2?"nexus":"turret",MaxHp=i%3==2?4500:3100};
                if(i<6)u.Spawn();
                Units.Add(u);
            }
        }

        void AwardKill(BattlePlayer source,BattlePlayer target)
        {
            if(target.Id==-100){target.Respawn=2;return;}
            if(target.Champion=="nexus"){Winner=source.Team;return;}
            // The second turret is the inhibitor. Drop the beam even on a killing
            // blow later than the Nexus in the simulation update order.
            if(target.Structure && target==Units[target.Team*3+1])Units[target.Team*3+2].Command=0;
            if(target.Build!=null)
            {
                target.Respawn=5+target.Level*.45f;
                target.Deaths++; Scores[source.Team]++;
                if(source.Build!=null)source.Kills++;
            }
            // Augment takedowns: the killer, plus allies within 20 m of a champion kill.
            if(!target.Structure)
                foreach(var p in Players)
                    if(p.Build!=null && p.Team==source.Team && (p==source || target.Build!=null && p.Hp>0 && Distance(p,target)<=20))
                        p.Augments.Takedown(p,target,p==source);
            foreach(var p in Players)
            {
                if(p.Build==null || p.Team!=source.Team || (!target.Structure && target.Build==null && Distance(p,target)>32 && p!=source))continue;
                if(!Practice)p.Build.Gold+=target.Structure?210:target.Build!=null?(source==p?180:65):p==source?35:15;
                Experience(p,target.Structure?130:target.Build!=null?75:16);
            }
        }
        static void Experience(BattlePlayer p,int amount)
        {
            if(p.Level>=18)return;
            p.Xp+=amount;
            while(p.Level<18 && p.Xp>=90+17*p.Level)
            {
                p.Xp-=90+17*p.Level;
                p.Level++;
                p.MaxHp+=72;
                if(p.Hp>0)p.Hp+=72;
            }
        }

        void Wave()
        {
            wave++;
            for(int team=0;team<2;team++)
            {
                int count=0;
                for(int i=6+team;i<Units.Count && count<4;i+=2)
                {
                    var u=Units[i];
                    if(u.Hp>0)continue;
                    u.Reinforced=count==3 && wave%3==0;
                    u.MaxHp=(u.Reinforced?690:270)+Min(450,wave*14);
                    u.BaseZ=SignOf(u)*(78.5f+count*.38f);
                    u.BaseX=(count%2==0?-1:1)*(count<2?1.75f:4.65f);
                    u.Spawn();
                    u.Respawn=1.1f+count*.13f;
                    count++;
                }
            }
        }
        BattlePlayer Nearest(BattlePlayer u,float reach)
        {
            BattlePlayer best=null;
            float cost=float.MaxValue;
            foreach(var q in Targets)
            {
                if(q.Team==u.Team || q.Hp<=0 || q.Protected || Locked(q))continue;
                float d=Distance(u,q);
                if(d>reach)continue;
                // Keep a valid lock within each priority band even as targets cross.
                if(u.Structure)
                {
                    if(u.Command==q.Id)d-=reach;
                    if(q.Build!=null)d+=40;
                }
                if(d<cost){cost=d;best=q;}
            }
            return best;
        }
        void Bot(BattlePlayer p)
        {
            if(p.Hp<=0)return;
            if(!Practice && ticks%60==1)
            {
                p.Augments.Pick(p,p.Level,0);
                if(Market(p))
                    for(int i=AramItems.All.Length-1;i>0;i--)
                        if(Trade(p,0,i,0))break;
            }
            var q=Nearest(p,24)??Objective(0);
            float dx=q.X-p.X,dz=q.Z-p.Z,d=Max(.01f,Length(dx,dz));
            bool fight=d<(p.Champion=="zombiebrick"?10:4);
            bool wait=q.Structure && d<22 && !Units.Exists(a=>!a.Structure && a.Team==p.Team && a.Hp>0 && Distance(a,q)<16);
            int skill=!fight?0:p.Champion=="kaiser"?(p.CanFlex?3:p.Cd[2]<=0 && !p.Divine?2:p.Cd[1]<=0?1:0):p.Cd[2]<=0?2:p.Cd[3]<=0?3:p.Cd[4]<=0?4:0;
            if(p.Champion=="zombiebrick")
            {
                skill=p.BoulderReady?(fight?3:0):
                    p.Bricks<=6 && p.BoulderCount==0 && p.Cd[3]<=0?3:!fight?0:
                    p.Bricks>=2 && p.Cd[2]<=0?2:p.Bricks>=8 && p.Cd[4]<=0?4:p.Bricks>=3 && d<6 && p.Cd[1]<=0?1:0;
                // Pitch toward the floor only for ground casts. Throw straight
                // through the enemy torso for the rest of the rotation.
                float pitch=skill==4 || skill==3 && p.BoulderReady?
                    (float)Asin(1.35f/Max(2,d))/Rad:0;
                p.Sight=new SightLine(pitch,0,1.35f);
            }
            float pace=wait?(d<20?-1:0):fight?0:1;
            p.Controls(dx/d*pace,dz/d*pace,(float)Atan2(dx,dz)/Rad,fight,d>25,false,skill,0,false);
        }
        void TickMatch()
        {
            ticks++;
            if(Lane)
            {
                if(ticks%840==1)Wave();
                combatants.Clear();combatants.AddRange(Players);combatants.AddRange(Units);
                AugmentBlasts();
            }
            foreach(var p in Players)
            {
                if(p.Build==null)continue;
                if(ticks%60==0)
                {
                    if(!Practice && ticks>15*60)p.Build.Gold+=Scores[p.Team]<Scores[1-p.Team]?8:6;
                    Experience(p,9);
                }
                if(!Market(p))p.CanUndo=false;
                if(p.Bot)Bot(p);
                if(p.Hp>0 && Market(p) && p.Z*SignOf(p)>=89)
                {
                    p.Hp=Min(p.MaxHp,p.Hp+p.MaxHp*.07f*Dt);
                    p.Build.Mana=Min(p.Build.MaxMana,p.Build.Mana+p.Build.MaxMana*.11f*Dt);
                }
            }
            foreach(var u in Units)
            {
                if(u.Hp<=0 || Winner>=0)continue;
                bool launched=AdvanceLaunch(u);
                if(u.Respawn>0)
                {
                    if(launched)u.Stun=Down(u.Stun);
                    u.Respawn=Down(u.Respawn);continue;
                }
                u.Flash=Down(u.Flash);u.Cd[0]=Down(u.Cd[0]);u.Stun=Down(u.Stun);u.Slow=Down(u.Slow);
                u.Bind.Advance();
                if(u.Burn>0){u.Burn=Down(u.Burn);Hurt(u.FireFrom,u,45*Dt,false);if(u.Hp<=0)continue;}
                if(launched || u.Stun>0)continue;
                if(u.Champion=="nexus" && !Locked(u)){u.Command=0;continue;}
                var q=Nearest(u,u.Structure?19:13);
                // Seals prevent damage to a tower, never its targeting or firing.
                if(u.Structure)
                {
                    if(q==null){u.Command=0;continue;}
                    if(u.Command!=q.Id)
                    {
                        u.Command=q.Id;
                        u.Cd[0]=Max(.56f,u.Cd[0]);
                    }
                }
                float dx=q==null?u.BaseX-u.X:q.X-u.X,dz=q==null?-SignOf(u)*6:q.Z-u.Z;
                float d=Max(.01f,Length(dx,dz));
                u.Yaw=(float)Atan2(dx,dz)/Rad;
                u.Speed=0;
                if(q!=null && (u.Structure || d<(q.Structure?3.6f:2.3f)))
                {
                    if(u.Cd[0]>0)continue;
                    u.Cd[0]=u.Structure?.94f:1.14f;
                    u.Cast++;u.Command=q.Id;
                    Hurt(u,q,u.Structure?(u.Champion=="nexus"?240:200):u.Reinforced?92:48);
                }
                else if(u.RootTicks==0)
                {
                    u.Speed=u.Slow>0?3:6;
                    u.X+=dx/d*u.Speed*Dt;u.Z+=dz/d*u.Speed*Dt;
                    BoundLane(u);
                }
            }
        }

        // Resolve queued augment explosions, arcs and reflections as indirect magic
        // damage. Indirect damage never re-enters AramAugments.Hit, so procs cannot chain.
        internal void AugmentBlasts()
        {
            foreach(var p in Players)
            {
                var a=p.Augments;
                int pending=a.Pending;
                if(pending==0)continue;
                a.ClearBlasts();
                if(Winner>=0)continue;
                for(int i=0;i<pending;i++)
                {
                    var b=a.Blast(i);
                    if(b.Targeted)
                    {
                        var q=combatants.Find(v=>v.Id==b.Target);
                        if(q!=null && q.Team!=p.Team && q.Hp>0 && !q.Protected)Hurt(p,q,b.Amount,false,type:DamageKind.Magic);
                        continue;
                    }
                    for(int k=0;k<combatants.Count && Winner<0;k++)
                    {
                        var q=combatants[k];
                        if(q.Team==p.Team || q.Hp<=0 || q.Structure || q.Protected || b.Excluding && q.Id==b.Exclude)continue;
                        if(Length(q.X-b.X,q.Z-b.Z)>b.Radius)continue;
                        Hurt(p,q,b.Amount,false,type:DamageKind.Magic);
                    }
                }
            }
        }

        // Requests name a catalogue entry or draft slot, never a price, effect or player.
        public bool Request(int action,int index,int expected=0)
        {
            if(Practice || Winner>=0 || !Ready)return false;
            if(party.IsHost)return Trade(Me,action,index,expected);
            stream.Position=0;output.Write((byte)3);output.Write((byte)action);
            output.Write((byte)index);output.Write((ushort)expected);Send();return true;
        }
        bool Trade(BattlePlayer p,int action,int index,int expected)
        {
            if(Practice)return false;
            if(action==2)
            {
                if(index<0 || index>=3 || !p.Augments.Pick(p,p.Level,index,expected))return false;
                if(p.Augments.Count==1)
                {
                    p.MoveX=p.MoveZ=p.Timeout=0;
                    p.Attack=p.Jump=p.Click=p.BufferedQ=false;
                    p.Command=0;
                }
                return true;
            }
            if(!Market(p))return false;
            var b=p.Build;
            float before=b.BonusHp;
            if(action==3)
            {
                if(!p.CanUndo || p.priorSlots==null || b.Gold+p.refund<0)return false;
                p.CanUndo=false;
                p.priorSlots.CopyTo(b.Slots,0);
                b.Gold+=p.refund;
                p.MaxHp+=b.BonusHp-before;
                if(p.Hp>0)p.Hp=Max(1,Min(p.MaxHp,p.Hp+p.undoHp));
                b.Mana=Max(0,Min(b.MaxMana,b.Mana+p.undoMana));
                return true;
            }
            var slots=(byte[])b.Slots.Clone();
            int gold=b.Gold;
            float hp=p.Hp,mana=b.Mana;
            // The client chooses only the goal. The host prices and commits the
            // entire recipe plan here so it has one undo and one purchase cue.
            if(action==4)
            {
                if(!b.QuickBuy(index))return false;
            }
            else if(action==0 ? index<=0 || index>=AramItems.All.Length || !b.Buy(index)
                : action!=1 || index<0 || index>=6 || b.Slots[index]!=expected || !b.Sell(index))return false;
            float delta=b.BonusHp-before;
            p.MaxHp+=delta;
            if(p.Hp>0)p.Hp=Max(1,Min(p.MaxHp,p.Hp+delta));
            p.priorSlots=slots;
            p.refund=gold-b.Gold;
            p.undoHp=hp-p.Hp;
            p.undoMana=mana-b.Mana;
            p.CanUndo=true;
            if(action==0 || action==4)p.Purchases=(p.Purchases+1)&3;
            return true;
        }
        // Separate ordered frame keeps both packets below the 960 character transport budget.
        int ChampionCount()
        {
            int count=0;
            foreach(var p in Players)if(p.Build!=null)count++;
            return count;
        }
        void SendProgress()
        {
            stream.Position=0;output.Write((byte)4);output.Write((byte)ChampionCount());
            foreach(var p in Players)
            {
                if(p.Build==null)continue;
                output.Write(p.Id);output.Write((byte)(p.Level|(p.Purchases<<5)|(p.CanUndo?128:0)));output.Write((ushort)(p.Xp|(p.Augments.Signal<<9)));
                output.Write((ushort)p.MaxHp);output.Write(p.Build.Gold);output.Write((ushort)p.Build.Mana);
                output.Write(p.Build.Slots);p.Augments.Write(output);
                Unit(p.Canopy);output.Write((ushort)Ceiling(p.Bark));output.Write(p.Burst);
            }
            foreach(var u in Units)
            {
                Coord(u.X);Coord(u.Z);
                // Minion health caps at 1140. Use five spare bits in each HP
                // word for height in cm and launch flags. Towers keep all 16 bits.
                int air=!u.Structure && u.Airborne?256 | (u.BriarLaunch?512:0) | (int)Round(u.Y*100):0;
                output.Write((ushort)((int)Ceiling(u.Hp) | ((air&31)<<11)));
                output.Write((ushort)((int)u.MaxHp | ((air>>5)<<11)));
                output.Write((sbyte)(u.Yaw/2));output.Write((byte)u.Cast);
                output.Write((byte)((u.Reinforced?1:0)|(u.Speed>0?2:0)|((int)Round(u.Respawn*40)<<2)));
                output.Write(u.Command);
            }
            Send();
        }
        void ReceiveProgress(int sender,int kind,BinaryReader r,int length)
        {
            if(party.IsHost)
            {
                if(kind!=3 || length!=5 || Winner>=0)return;
                var p=Players.Find(v=>v.Id==sender && !v.Bot && v.Build!=null);
                if(p!=null)Trade(p,r.ReadByte(),r.ReadByte(),r.ReadUInt16());
                return;
            }
            if(sender!=1 || kind!=4 || length<2)return;
            int count=r.ReadByte();
            if(count!=ChampionCount() || count>6 || length!=2+44*count+15*Units.Count)return;
            for(int i=0;i<count;i++)
            {
                int id=r.ReadInt32();var p=Players.Find(v=>v.Id==id);
                if(p?.Build==null)return;
                int level=r.ReadByte();p.Level=level&31;p.Purchases=(level>>5)&3;p.CanUndo=(level&128)!=0;int xp=r.ReadUInt16();p.Xp=xp&511;p.Augments.ReadSignal(xp>>9);p.MaxHp=r.ReadUInt16();
                p.Build.Gold=r.ReadInt32();p.Build.Mana=r.ReadUInt16();
                for(int k=0;k<6;k++)
                {
                    byte item=r.ReadByte();
                    if(item>=AramItems.All.Length)return;
                    p.Build.Slots[k]=item;
                }
                p.Augments.Read(r);
                p.Augments.Mirror(p);
                p.Canopy=r.ReadUInt16()*.01f;p.Bark=r.ReadUInt16();p.Burst=r.ReadByte();
            }
            foreach(var u in Units)
            {
                u.X=r.ReadInt16()*.01f;u.Z=r.ReadInt16()*.01f;
                int hp=r.ReadUInt16(),maxHp=r.ReadUInt16();
                if(!u.Structure)
                {
                    int air=(hp>>11) | ((maxHp>>11)<<5);
                    hp&=2047;maxHp&=2047;
                    u.Y=(air&255)*.01f;u.AirTicks=(air>>8)&1;u.BriarLaunch=(air&512)!=0;
                }
                u.Hp=hp;u.MaxHp=maxHp;u.Yaw=r.ReadSByte()*2;
                u.Cast=r.ReadByte();int flags=r.ReadByte();u.Reinforced=(flags&1)!=0;u.Speed=(flags&2)!=0?6:0;u.Respawn=(flags>>2)/40f;
                u.Command=r.ReadInt32();if(u.Command< -Units.Count)u.Command=0;
            }
            Ready=true;
        }
    }
}
