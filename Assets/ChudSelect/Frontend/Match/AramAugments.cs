using System;
using System.IO;
using static System.Math;

namespace ChudSelect.Frontend
{
    // Area damage and reflections requested by an augment. The host resolves them
    // once per tick as indirect damage, which never triggers augments again.
    public struct AugmentBlast
    {
        public float X,Z,Radius,Amount;
        // Exclude skips the primary target of a splash. Targeted blasts hit only Target.
        public int Exclude,Target;
        public bool Excluding,Targeted;
        public AugmentKind Kind;
    }

    // Runtime state for one player's seven augment slots. Host-only effects:
    // clients rebuild offers from the seed and only read the chosen IDs.
    public sealed class AramAugments
    {
        public static readonly string[] Tiers={"Silver","Gold","Prismatic"};
        internal static readonly string[] Heroes={"rat","burger","crab","pickle","kaiser","zombiebrick"};
        public const int Slots=7;
        public static int Unlock(int index)=>index==0?1:index*3;
        public bool Available(int level)=>Count<Slots && level>=Unlock(Count);
        public static int Total => AramAugmentCatalog.All.Length;
        public static AramCard Lookup(int id) => id>0 && id<=Total ? AramAugmentCatalog.All[id-1] : null;

        // Silver / gold percentages for each of the seven rounds. The rest is prismatic.
        static readonly int[,] Odds={{60,35},{45,40},{45,40},{35,45},{30,45},{25,45},{10,45}};
        public static int Chance(int round,AugmentRarity rarity)
        {
            round=Max(0,Min(Slots-1,round));
            return rarity==AugmentRarity.Silver?Odds[round,0]:rarity==AugmentRarity.Gold?Odds[round,1]:100-Odds[round,0]-Odds[round,1];
        }

        const int Second=60;
        const float MaxHaste=1.35f,MaxReduction=.5f,MaxVamp=.35f;
        const int BlastCapacity=8;

        uint seed;
        readonly AramCard[] chosen=new AramCard[Slots];
        readonly AramCard[] draft=new AramCard[3];
        int drafted=-1;
        string hero;
        // Per-slot timers. Cooldowns, stacks and charges reset on respawn.
        readonly int[] cooldown=new int[Slots],stacks=new int[Slots],timer=new int[Slots],counter=new int[Slots];
        // Kept through death: takedown and time stacks.
        readonly int[] lasting=new int[Slots];
        readonly AugmentBlast[] blasts=new AugmentBlast[BlastCapacity];
        int hits,quiet=600,calm=600,alive,lastSkill=-1,lastSkillAge=999;
        bool lastAuto;
        float appliedHp,appliedMana,prevStun,prevSlow;
        int signal;
        public int Count {get; private set;}
        public int Pending {get; private set;}
        // Seven bits replicated with the progress frame: four-bit serial and the slot that fired.
        public int Signal => signal;
        public AramAugments() : this(unchecked((uint)Guid.NewGuid().GetHashCode())) {}
        public AramAugments(uint seed) { this.seed=seed; }
        public AramCard Owned(int index) => index>=0 && index<Count ? chosen[index] : null;
        public AugmentBlast Blast(int index)=>blasts[index];
        public void ClearBlasts()=>Pending=0;
        public bool Has(AugmentKind kind)=>Slot(kind)>=0;
        public int Stacks(int slot)=>slot>=0 && slot<Count?Max(stacks[slot],lasting[slot]):0;

        int Slot(AugmentKind kind)
        {
            for(int i=0;i<Count;i++)if(chosen[i].Kind==kind)return i;
            return -1;
        }

        static uint Mix(uint value)
        {
            unchecked
            {
                value^=value>>16; value*=0x7feb352d;
                value^=value>>15; value*=0x846ca68b;
                return value^(value>>16);
            }
        }

        public static AugmentRarity RollRarity(uint roll,int round)
        {
            int r=(int)(roll%100);
            return r<Chance(round,AugmentRarity.Silver)?AugmentRarity.Silver:
                r<Chance(round,AugmentRarity.Silver)+Chance(round,AugmentRarity.Gold)?AugmentRarity.Gold:AugmentRarity.Prismatic;
        }

        bool Eligible(AramCard card,AugmentRarity rarity)
        {
            if(card.Rarity!=rarity || card.Exclusive!=null && card.Exclusive!=hero)return false;
            for(int j=0;j<Count;j++)if(chosen[j]==card)return false;
            return true;
        }

        // All three choices in a round share one rarity and never repeat an owned card.
        public AramCard Offer(BattlePlayer p,int level,int slot)
        {
            if(slot<0 || slot>2 || !Available(level)) return null;
            if(drafted!=Count || hero!=p.Champion)
            {
                hero=p.Champion;
                drafted=Count;
                uint roll=Mix(seed^Mix((uint)(Count+1)));
                var rarity=RollRarity(roll,Count);
                var all=AramAugmentCatalog.All;
                for(int i=0;i<3;i++)
                {
                    draft[i]=null;
                    // Fall back to another rarity only if a pool is exhausted.
                    for(int attempt=0;attempt<3 && draft[i]==null;attempt++)
                    {
                        var tier=(AugmentRarity)(((int)rarity+attempt)%3);
                        int size=0;
                        foreach(var card in all)if(Eligible(card,tier) && Array.IndexOf(draft,card,0,i)<0)size++;
                        if(size==0)continue;
                        int pick=(int)(Mix(roll^(uint)(i+101))%(uint)size);
                        foreach(var card in all)
                        {
                            if(!Eligible(card,tier) || Array.IndexOf(draft,card,0,i)>=0)continue;
                            if(pick--==0){draft[i]=card;break;}
                        }
                    }
                }
            }
            return draft[slot];
        }

        public bool Pick(BattlePlayer p,int level,int slot,int expectedId)
        {
            var card=Offer(p,level,slot);
            if(card==null || card.Id!=expectedId) return false;
            chosen[Count++]=card;
            Refresh(p);
            return true;
        }
        public bool Pick(BattlePlayer p,int level,int slot) => Pick(p,level,slot,Offer(p,level,slot)?.Id ?? 0);

        public void Write(BinaryWriter w)
        {
            w.Write(seed);
            foreach(var card in chosen) w.Write((ushort)(card?.Id ?? 0));
        }

        public void Read(BinaryReader r)
        {
            uint incoming=r.ReadUInt32();
            if(incoming!=seed) drafted=-1;
            seed=incoming;
            int count=0;
            for(int i=0;i<Slots;i++)
            {
                int id=r.ReadUInt16();
                if(id>Total || id!=0 && count!=i) throw new InvalidDataException("Invalid ARAM card");
                chosen[i]=Lookup(id);
                if(id!=0) count++;
            }
            if(count!=Count)drafted=-1;
            Count=count;
        }

        // Guests derive presentation-only values from the replicated card IDs.
        public void Mirror(BattlePlayer p)
        {
            int mana=0;
            for(int i=0;i<Count;i++)if(chosen[i].Kind==AugmentKind.ArcaneReserve)mana+=(int)chosen[i].A;
            if(p.Build is AramBuild build)build.BonusMana=mana;
        }

        // Guests mirror the host's last proc in the spare bits of the XP word.
        public void ReadSignal(int value)=>signal=value&127;

        void Fire(int slot)
        {
            signal=((((signal>>3)+1)&15)<<3)|slot;
        }

        public void Spawn()
        {
            hits=0; quiet=calm=600; lastSkill=-1; lastSkillAge=999;
            prevStun=prevSlow=0;
            Array.Clear(cooldown,0,Slots);
            Array.Clear(stacks,0,Slots);
            Array.Clear(timer,0,Slots);
            Array.Clear(counter,0,Slots);
            Pending=0;
        }

        void Queue(AugmentKind kind,float x,float z,float radius,float amount,BattlePlayer exclude=null,BattlePlayer target=null)
        {
            if(Pending>=BlastCapacity || amount<=0)return;
            blasts[Pending++]=new AugmentBlast{Kind=kind,X=x,Z=z,Radius=radius,Amount=amount,
                Excluding=exclude!=null,Exclude=exclude?.Id??0,Targeted=target!=null,Target=target?.Id??0};
        }

        // ---------------- Passive modifiers ----------------

        float DamageBonus(BattlePlayer p,BattlePlayer q,bool auto)
        {
            float bonus=0;
            for(int i=0;i<Count;i++)
            {
                var c=chosen[i];
                switch(c.Kind)
                {
                    case AugmentKind.Whetstone: if(auto)bonus+=c.A; break;
                    case AugmentKind.ArcaneFocus: if(!auto)bonus+=c.A; break;
                    case AugmentKind.Executioner: if(q.Hp<q.MaxHp*c.B)bonus+=c.A; break;
                    case AugmentKind.GiantSlayer: bonus+=Min(c.A,Max(0,q.MaxHp-p.MaxHp)*.0001f); break;
                    case AugmentKind.Warmonger: if(timer[i]>0)bonus+=c.A*stacks[i]; break;
                    case AugmentKind.LastStand:
                        bonus+=c.A*Max(0,Min(1,(.7f-p.Hp/Max(1,p.MaxHp))/.6f)); break;
                    case AugmentKind.GlassCannon: bonus+=c.A; break;
                    case AugmentKind.DivineAscension: bonus+=c.A*lasting[i]; break;
                    case AugmentKind.CosmicOverdrive: if(timer[i]>0)bonus+=c.B; break;
                    case AugmentKind.SoulReaper: bonus+=c.A*lasting[i]; break;
                }
            }
            return bonus;
        }

        public float Haste
        {
            get
            {
                float haste=1;
                for(int i=0;i<Count;i++)
                {
                    var c=chosen[i];
                    switch(c.Kind)
                    {
                        case AugmentKind.MobilityBoots: case AugmentKind.TimeWarp: haste+=c.A; break;
                        case AugmentKind.Momentum: if(timer[i]>0)haste+=c.A; break;
                        case AugmentKind.Featherfoot: haste+=c.A+(calm>=5*Second?c.B:0); break;
                        case AugmentKind.Bloodhunter: case AugmentKind.CosmicOverdrive: if(timer[i]>0)haste+=c.A; break;
                    }
                }
                return Min(MaxHaste,haste);
            }
        }

        float Reduction(BattlePlayer p)
        {
            float keep=1;
            for(int i=0;i<Count;i++)
            {
                var c=chosen[i];
                switch(c.Kind)
                {
                    case AugmentKind.Ironhide: case AugmentKind.Thornforged: keep*=1-c.A; break;
                    case AugmentKind.Stoneskin: if(timer[i]>0)keep*=1-c.A*stacks[i]; break;
                    case AugmentKind.Juggernaut: keep*=1-c.A*Max(0,Min(1,1-p.Hp/Max(1,p.MaxHp))); break;
                    case AugmentKind.DivineAscension: keep*=1-c.A*lasting[i]; break;
                }
            }
            return Min(MaxReduction,1-keep);
        }

        float Vamp()
        {
            float vamp=0;
            for(int i=0;i<Count;i++)
            {
                var c=chosen[i];
                if(c.Kind==AugmentKind.Bloodthirst || c.Kind==AugmentKind.BloodMoon)vamp+=c.A;
                if(c.Kind==AugmentKind.Bloodhunter && timer[i]>0)vamp+=c.B;
            }
            return Min(MaxVamp,vamp);
        }

        // Keeps maximum health in step with augments without touching item or level growth.
        void Refresh(BattlePlayer p)
        {
            float flat=0,percent=0;
            int mana=0;
            for(int i=0;i<Count;i++)
            {
                var c=chosen[i];
                switch(c.Kind)
                {
                    case AugmentKind.Vigor: case AugmentKind.TitansHeart: flat+=c.A; break;
                    case AugmentKind.TankEngine: flat+=c.A*lasting[i]; break;
                    case AugmentKind.DivineAscension: flat+=c.B*lasting[i]; break;
                    case AugmentKind.GlassCannon: percent-=c.B; break;
                    case AugmentKind.ArcaneReserve: mana+=(int)c.A; break;
                }
            }
            float baseHp=p.MaxHp-appliedHp;
            float desired=flat+percent*baseHp;
            float delta=desired-appliedHp;
            if(Abs(delta)>.01f)
            {
                appliedHp=desired;
                p.MaxHp=Max(1,p.MaxHp+delta);
                if(p.Hp>0)p.Hp=Max(1,Min(p.MaxHp,p.Hp+Max(0,delta)));
            }
            if(p.Build is AramBuild build && mana!=appliedMana)
            {
                build.BonusMana=mana;
                build.Mana+=Max(0,mana-appliedMana);
                appliedMana=mana;
            }
        }

        void Shield(BattlePlayer p,float amount,float seconds)
        {
            if(amount<=0)return;
            p.Shield=Max(p.Shield,Min(p.MaxHp*.6f,amount));
            p.ShieldTime=Max(p.ShieldTime,seconds);
        }

        void Heal(BattlePlayer p,float amount)
        {
            if(p.Hp<=0 || amount<=0)return;
            float room=p.MaxHp-p.Hp;
            p.Hp=Min(p.MaxHp,p.Hp+amount);
            int moon=Slot(AugmentKind.BloodMoon);
            if(moon>=0 && amount>room)
            {
                p.Shield=Min(Max(p.Shield,p.MaxHp*chosen[moon].B),p.Shield+amount-room);
                p.ShieldTime=Max(p.ShieldTime,3);
            }
        }

        // ---------------- Events ----------------

        public void Tick(BattlePlayer p)
        {
            if(Count==0)return;
            if(quiet<100000)quiet++;
            if(calm<100000)calm++;
            if(lastSkillAge<999)lastSkillAge++;
            alive++;
            for(int i=0;i<Count;i++)
            {
                var c=chosen[i];
                if(cooldown[i]>0)cooldown[i]--;
                if(timer[i]>0 && --timer[i]==0 && c.Kind!=AugmentKind.Spellblade && c.Kind!=AugmentKind.Riposte)stacks[i]=0;
                switch(c.Kind)
                {
                    case AugmentKind.SecondWind:
                        if(calm>=c.B*Second && p.Hp>0 && p.Hp<p.MaxHp)p.Hp=Min(p.MaxHp,p.Hp+p.MaxHp*c.A/Second);
                        break;
                    case AugmentKind.Bulwark:
                        if(cooldown[i]==0 && p.Hp>0 && p.Hp<p.MaxHp*.4f)
                        {
                            Shield(p,c.A+c.B*p.MaxHp,3);cooldown[i]=c.Cooldown;Fire(i);
                        }
                        break;
                    case AugmentKind.AegisPulse:
                        if(cooldown[i]==0 && (quiet<3*Second || calm<3*Second))
                        {
                            Shield(p,c.A*p.MaxHp,3);cooldown[i]=c.Cooldown;Fire(i);
                        }
                        break;
                    case AugmentKind.DivineAscension:
                        if(lasting[i]<10 && ++counter[i]>=c.Cooldown){counter[i]=0;lasting[i]++;Fire(i);}
                        break;
                    case AugmentKind.EclipseVortex:
                        if(cooldown[i]==0 && (quiet<3*Second || calm<3*Second))
                        {
                            Queue(c.Kind,p.X,p.Z,4.5f,c.A+c.B*p.MaxHp);
                            cooldown[i]=c.Cooldown;
                        }
                        break;
                    case AugmentKind.PhoenixRite:
                        // Hold the reprieve for half a second so simultaneous hits cannot kill.
                        if(timer[i]==29)
                        {
                            Shield(p,c.A*p.MaxHp,3);
                            Queue(c.Kind,p.X,p.Z,5,c.B);
                        }
                        break;
                }
            }
            // Tenacity trims new crowd control as it arrives.
            int fort=Slot(AugmentKind.Fortitude);
            if(fort>=0)
            {
                float keep=1-chosen[fort].A;
                if(p.Stun>prevStun+.001f)p.Stun=prevStun+(p.Stun-prevStun)*keep;
                if(p.Slow>prevSlow+.001f)p.Slow=prevSlow+(p.Slow-prevSlow)*keep;
            }
            prevStun=Max(0,p.Stun-1f/Second);
            prevSlow=Max(0,p.Slow-1f/Second);
            Refresh(p);
        }

        // Direct hits only. Structures ignore augments. Minions receive passive
        // damage bonuses, while procs require a champion target.
        public float Hit(BattlePlayer p,BattlePlayer q,int skill,float amount)
        {
            if(q==null || Count==0 || p.Hp<=0 || amount<=0 || q.Structure) return amount;
            if(skill==5) skill=0;
            bool auto=skill==0;
            bool alternated=lastSkill>=0 && lastSkillAge<=3*Second && lastAuto!=auto;
            lastAuto=auto;lastSkill=skill;lastSkillAge=0;
            float bonus=DamageBonus(p,q,auto);
            float extra=0;
            bool champion=q.Build!=null;
            if(!champion)
            {
                quiet=0;
                return amount*(1+bonus);
            }
            hits++;
            float dx=p.X-q.X,dz=p.Z-q.Z;
            for(int i=0;i<Count;i++)
            {
                var c=chosen[i];
                switch(c.Kind)
                {
                    case AugmentKind.OpeningStrike:
                        if(quiet>=c.B*Second){extra+=c.A;Fire(i);}
                        break;
                    case AugmentKind.Momentum: timer[i]=(int)(c.B*Second); break;
                    case AugmentKind.DoubleTrouble:
                        if(auto && ++counter[i]%3==0){extra+=amount*c.A;Fire(i);}
                        break;
                    case AugmentKind.ArcaneBattery:
                        if(!auto && p.Build is AramBuild b)b.Mana=Min(b.MaxMana,b.Mana+(b.MaxMana-b.Mana)*c.A);
                        break;
                    case AugmentKind.Shockwave:
                        if(++counter[i]%4==0){Queue(c.Kind,q.X,q.Z,4,c.A+c.B*q.MaxHp);Fire(i);}
                        break;
                    case AugmentKind.Warmonger:
                        stacks[i]=Min((int)c.B,(timer[i]>0?stacks[i]:0)+1);timer[i]=4*Second;
                        break;
                    case AugmentKind.BladeWaltz: if(alternated)bonus+=c.A; break;
                    case AugmentKind.SearingTouch:
                        if(cooldown[i]==0){q.FireFrom=p;q.Burn=Max(q.Burn,c.A);cooldown[i]=c.Cooldown;}
                        break;
                    case AugmentKind.Frostbite:
                        if(!auto && cooldown[i]==0){q.Slow=Max(q.Slow,c.A);cooldown[i]=c.Cooldown;Fire(i);}
                        break;
                    case AugmentKind.CoupDeGrace:
                        if(q.Hp<q.MaxHp*.3f){bonus+=c.A;extra+=c.B;}
                        break;
                    case AugmentKind.Spellblade:
                        if(auto && timer[i]>0){extra+=c.A+amount*c.B;timer[i]=0;Fire(i);}
                        else if(!auto)timer[i]=3*Second;
                        break;
                    case AugmentKind.Riposte:
                        if(timer[i]>0){extra+=c.A;timer[i]=0;Fire(i);}
                        break;
                    case AugmentKind.SiphonStrike:
                        if(++counter[i]%5==0){Heal(p,c.A+c.B*p.MaxHp);Fire(i);}
                        break;
                    case AugmentKind.Ricochet:
                        if(auto)Queue(c.Kind,q.X,q.Z,c.B,amount*c.A,q);
                        break;
                    case AugmentKind.Ambush:
                        if(dx*Sin(q.Yaw*PI/180)+dz*Cos(q.Yaw*PI/180)<0)bonus+=c.A;
                        break;
                    case AugmentKind.ColossusWard:
                        if(!auto && cooldown[i]==0){Shield(p,c.A*p.MaxHp,3);cooldown[i]=c.Cooldown;Fire(i);}
                        break;
                    case AugmentKind.ChaosEngine:
                        if(!auto && ++counter[i]%3==0){Queue(c.Kind,q.X,q.Z,4.5f,c.A+c.B*q.MaxHp);Fire(i);}
                        break;
                    case AugmentKind.ChainReaction:
                        if(cooldown[i]==0){Queue(c.Kind,q.X,q.Z,c.B,amount*c.A,q);cooldown[i]=c.Cooldown;Fire(i);}
                        break;
                    case AugmentKind.TitansHeart: extra+=p.MaxHp*c.B; break;
                    case AugmentKind.Starfall:
                        if(cooldown[i]==0){Queue(c.Kind,q.X,q.Z,4,c.A+c.B*q.MaxHp);cooldown[i]=c.Cooldown;Fire(i);}
                        break;
                    case AugmentKind.TimeWarp:
                        if(cooldown[i]==0){q.Slow=Max(q.Slow,c.B);cooldown[i]=c.Cooldown;}
                        break;
                    case AugmentKind.Sovereign:
                        if(q.Hp>0 && q.Hp<q.MaxHp*c.A && cooldown[i]==0)
                        {
                            // Overkill survives any mitigation, shield or damage reduction.
                            extra+=(q.Hp+q.Shield+q.Bark)*20+q.MaxHp;cooldown[i]=c.Cooldown;Fire(i);
                        }
                        break;
                }
            }
            quiet=0;
            return amount*(1+bonus)+extra;
        }

        // Damage that actually landed after shields. Drives omnivamp.
        public void Dealt(BattlePlayer p,BattlePlayer q,float dealt)
        {
            if(Count==0 || p.Hp<=0 || dealt<=0 || q.Structure)return;
            float vamp=Vamp();
            if(vamp>0)Heal(p,dealt*vamp);
        }

        // Incoming damage after items. Returns the amount to apply.
        public float Take(BattlePlayer p,BattlePlayer source,float amount,bool direct)
        {
            if(Count==0 || p.Hp<=0 || amount<=0)return amount;
            calm=0;
            amount*=1-Reduction(p);
            bool champion=source!=null && source!=p && source.Build!=null;
            if(champion)
            {
                float reflect=0;
                for(int i=0;i<Count;i++)
                {
                    var c=chosen[i];
                    switch(c.Kind)
                    {
                        case AugmentKind.SpikedMail: if(direct)reflect+=amount*c.A; break;
                        case AugmentKind.Thornforged: if(direct)reflect+=amount*c.B; break;
                        case AugmentKind.Stoneskin:
                            stacks[i]=Min((int)c.B,(timer[i]>0?stacks[i]:0)+1);timer[i]=3*Second; break;
                        case AugmentKind.Riposte: timer[i]=(int)(c.B*Second); break;
                    }
                }
                if(reflect>0)Queue(AugmentKind.SpikedMail,p.X,p.Z,0,reflect,target:source);
            }
            int phoenix=Slot(AugmentKind.PhoenixRite);
            if(phoenix>=0)
            {
                float life=p.Hp+p.Shield+p.Bark;
                if(timer[phoenix]>0)amount=Min(amount,Max(0,life-1));
                else if(cooldown[phoenix]==0 && amount>=life)
                {
                    amount=Max(0,life-1);
                    cooldown[phoenix]=chosen[phoenix].Cooldown;
                    timer[phoenix]=30;
                    Fire(phoenix);
                }
            }
            return amount;
        }

        // Called for the killer and nearby allies of the same team.
        public void Takedown(BattlePlayer p,BattlePlayer target,bool killer)
        {
            if(Count==0)return;
            bool champion=target.Build!=null;
            for(int i=0;i<Count;i++)
            {
                var c=chosen[i];
                switch(c.Kind)
                {
                    case AugmentKind.BountyHunter:
                        if(p.Build is AramBuild b)
                        {
                            if(champion)b.Gold+=(int)c.B;
                            else if(killer)b.Gold+=(int)c.A;
                        }
                        break;
                }
                if(!champion)continue;
                switch(c.Kind)
                {
                    case AugmentKind.Bloodhunter: case AugmentKind.CosmicOverdrive:
                        timer[i]=6*Second;Fire(i); break;
                    case AugmentKind.TankEngine: case AugmentKind.SoulReaper:
                        if(lasting[i]<(int)c.B){lasting[i]++;Fire(i);} break;
                    case AugmentKind.EndlessCycle:
                        float scale=timer[i]>0?2:1;
                        if(p.Hp>0)
                        {
                            Heal(p,(p.MaxHp-p.Hp)*Min(1,c.A*scale));
                            Shield(p,c.B*scale*p.MaxHp,4);
                        }
                        timer[i]=10*Second;Fire(i); break;
                }
            }
            Refresh(p);
        }
    }
}
