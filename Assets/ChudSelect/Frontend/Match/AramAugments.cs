using System;
using System.IO;
using System.Globalization;
using static System.Math;

namespace ChudSelect.Frontend
{
    public sealed class AramCard
    {
        public readonly int Id;
        public readonly string Name, Description, Tier, Exclusive;
        internal readonly int Trigger, First, Second, Power, Seconds;

        internal AramCard(int id, int trigger, int first, int second, int tier)
        {
            Id=id; Trigger=trigger; First=first; Second=second;
            Tier=AramAugments.Tiers[tier];
            Power=4+tier;
            Seconds=trigger==0 || trigger==12 ? 5 : 4;
            Exclusive=trigger<AramAugments.Shared ? null : AramAugments.Heroes[trigger-AramAugments.Shared];
            Name=AramAugments.Seals[trigger]+" "+AramAugments.Inks[first]+" "+AramAugments.Relics[second];
            Description=AramAugments.Conditions[trigger]+": "+Effect(first)+" and "+Effect(second)+" ("+Seconds+"s CD)";
        }

        string Effect(int effect)
        {
            int n=Power;
            switch(effect)
            {
                case 0: return "+"+n*7+" damage";
                case 1: return "+"+n*4+"% hit damage";
                case 2: return "deal "+n+"% of foe's missing HP";
                case 3: return "heal "+n*8+" HP";
                case 4: return "recover "+n*2+"% missing HP";
                case 5: return "+"+n*10+" shield for 3s";
                case 6: return "slow for "+n*150+"ms";
                case 7: return "burn for "+n*200+"ms";
                case 8: return "stun for "+n*40+"ms";
                case 9: return "cleanse slows and burns";
                case 10: return "heal "+n*2+" HP/s for 4s";
                case 11: return "next auto +"+n*11+" damage";
                case 12: return "next skill +"+n*14+" damage";
                case 13: return "break up to "+n*32+" shield";
                default: return "deal "+(n*.4f).ToString("0.0",CultureInfo.InvariantCulture)+"% own max HP";
            }
        }
    }

    // The wire ID is the one-based index in the trigger × unordered effect-pair table.
    // A tier changes strength but never creates another entry for the same mechanics.
    public sealed class AramAugments
    {
        internal static readonly string[] Tiers={"Common","Rare","Epic","Emerald","Deluxe","Perk Sipper"};
        internal static readonly string[] Heroes={"rat","burger","crab","pickle","kaiser"};
        internal static readonly string[] Seals={
            "Iron","Hallowed","First","Second","Triune","Last","Golden","Pale","Dawn",
            "Winged","Close","Outer","Echoing","Split","Twinned","Silent","Foreign","Home",
            "Market","Crown","Hedge","Beggars'","Royal","Vesper","Pilgrim",
            "Carrier's","Ben's","Kacper's","Warden's","Kaiser's"
        };
        internal static readonly string[] Conditions={
            "On auto","On skill","On Q","On E","Every third hit","Below 40% HP","Above 80% HP",
            "Foe below 40% HP","Foe above 75% HP","Airborne","Within 3m","Beyond 4m",
            "Repeat target within 2s","Skill after auto within 2s","Auto after skill within 2s",
            "First hit after 4s quiet","In enemy territory","In allied territory","In central plaza",
            "Within 3m of lane axis","Over 7m from lane axis","Lower HP % than foe","Higher HP % than foe",
            "Strike from behind","Move 6m since last hit",
            "Daniel only, Q hits for 250+","Ben only, sixth shot","Kacper only, third page",
            "Sloan only, Warden hits","Crickykaiser only, R form"
        };
        internal static readonly string[] Inks={"Steel","Fury","Ash","Rose","Mercy","Oak","Rime","Coal","Bell","Salt","Moss","Thorn","Rune","Glass","Blood"};
        internal static readonly string[] Relics={"Blade","Fang","Urn","Cup","Well","Ward","Veil","Pyre","Gong","Font","Vine","Spur","Tome","Pick","Heart"};
        internal const int Shared=25;
        public const int Slots=7;
        const int Pairs=105;
        public static int Unlock(int index)=>index==0?1:index*3;
        public bool Available(int level)=>Count<Slots && level>=Unlock(Count);
        static readonly AramCard[] Catalogue=Generate();
        public static int Total => Catalogue.Length-1;
        public static AramCard Lookup(int id) => id>0 && id<Catalogue.Length ? Catalogue[id] : null;

        static AramCard[] Generate()
        {
            var cards=new AramCard[Seals.Length*Pairs+1];
            int id=0;
            for(int t=0;t<Seals.Length;t++)
            for(int a=0;a<Inks.Length;a++)
            for(int b=a+1;b<Inks.Length;b++)
            {
                // Each trigger has all six tiers, with fewer rare variants.
                int roll=(id*37+t*13)%Pairs;
                int tier=roll<32?0:roll<58?1:roll<78?2:roll<91?3:roll<99?4:5;
                id++;
                cards[id]=new AramCard(id,t,a,b,tier);
            }
            return cards;
        }

        uint seed;
        readonly AramCard[] chosen=new AramCard[Slots];
        readonly AramCard[] draft=new AramCard[3];
        readonly int[] cooldown=new int[Slots];
        int drafted=-1, hits, quiet=240;
        string hero;
        BattlePlayer last;
        bool wasAuto;
        float x,z;
        readonly float[] autoBonus=new float[Slots], skillBonus=new float[Slots];
        readonly int[] regens=new int[Slots];
        public int Count {get; private set;}
        public AramAugments() : this(unchecked((uint)Guid.NewGuid().GetHashCode())) {}
        public AramAugments(uint seed) { this.seed=seed; }
        public AramCard Owned(int index) => index>=0 && index<Count ? chosen[index] : null;

        static uint Mix(uint value)
        {
            unchecked
            {
                value^=value>>16; value*=0x7feb352d;
                value^=value>>15; value*=0x846ca68b;
                return value^(value>>16);
            }
        }

        public AramCard Offer(BattlePlayer p,int level,int slot)
        {
            if(slot<0 || slot>2 || !Available(level)) return null;
            if(drafted!=Count || hero!=p.Champion)
            {
                hero=p.Champion;
                drafted=Count;
                int exclusive=Array.IndexOf(Heroes,hero);
                uint roll=Mix(seed^Mix((uint)(Count+1)));
                int tier=(int)(roll%100);
                tier=tier<30?0:tier<55?1:tier<75?2:tier<88?3:tier<96?4:5;
                // All three choices have the same power budget. Guarantee one bespoke
                // option at spawn and levels 3 and 12. Other rounds have a one-in-four chance.
                for(int i=0;i<3;i++)
                {
                    bool special=i==(int)(roll/100%3) && exclusive>=0 && (Count==0 || Count==1 || Count==4 || roll/300%4==0);
                    int first=special ? (Shared+exclusive)*Pairs : 0;
                    int size=special ? Pairs : Shared*Pairs;
                    uint draw=Mix(roll^(uint)(i+101));
                    int offset=(int)(draw%(uint)size);
                    for(int step=0;step<size;step++)
                    {
                        var card=Catalogue[1+first+(offset+step)%size];
                        if(card.Tier!=Tiers[tier] || Array.IndexOf(chosen,card)>=0) continue;
                        if(i>0 && draft[0].Trigger==card.Trigger || i>1 && draft[1].Trigger==card.Trigger) continue;
                        draft[i]=card;
                        break;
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
            Count=0;
            for(int i=0;i<Slots;i++)
            {
                int id=r.ReadUInt16();
                if(id>Total || id!=0 && Count!=i) throw new InvalidDataException("Invalid ARAM card");
                chosen[i]=Lookup(id);
                if(id!=0) Count++;
            }
        }

        public void Spawn()
        {
            hits=0; last=null; quiet=240;
            Array.Clear(autoBonus,0,Slots);
            Array.Clear(skillBonus,0,Slots);
            Array.Clear(cooldown,0,Slots);
            Array.Clear(regens,0,Slots);
        }

        public void Tick(BattlePlayer p)
        {
            if(quiet<240) quiet++;
            for(int i=0;i<Count;i++)
            {
                if(cooldown[i]>0) cooldown[i]--;
                if(regens[i]>0 && --regens[i]%60==0 && p.Hp>0)
                    p.Hp=Min(p.MaxHp,p.Hp+chosen[i].Power*2);
            }
        }

        bool Matches(int t,BattlePlayer p,BattlePlayer q,int skill,float damage)
        {
            float dx=p.X-q.X,dz=p.Z-q.Z;
            float side=p.Team==0?p.Z:-p.Z;
            switch(t)
            {
                case 0: return skill==0;
                case 1: return skill>0;
                case 2: return skill==1;
                case 3: return skill==2;
                case 4: return hits%3==0;
                case 5: return p.Hp<p.MaxHp*.4f;
                case 6: return p.Hp>p.MaxHp*.8f;
                case 7: return q.Hp<q.MaxHp*.4f;
                case 8: return q.Hp>q.MaxHp*.75f;
                case 9: return p.Y>.1f;
                case 10: return dx*dx+dz*dz<=9;
                case 11: return dx*dx+dz*dz>16;
                case 12: return last==q && quiet<120;
                case 13: return wasAuto && skill>0 && quiet<120;
                case 14: return !wasAuto && skill==0 && quiet<120;
                case 15: return quiet>=240;
                case 16: return side>24;
                case 17: return side< -24;
                case 18: return Abs(side)<=24;
                case 19: return Abs(p.X)<=3;
                case 20: return Abs(p.X)>7;
                case 21: return p.Hp*q.MaxHp<q.Hp*p.MaxHp;
                case 22: return p.Hp*q.MaxHp>q.Hp*p.MaxHp;
                case 23: return dx*Sin(q.Yaw*PI/180)+dz*Cos(q.Yaw*PI/180)<0;
                case 24: return last!=null && (p.X-x)*(p.X-x)+(p.Z-z)*(p.Z-z)>=36;
                case 25: return skill==1 && damage>=250;
                case 26: return skill==0 && p.Combo%6==0;
                case 27: return skill==0 && p.Combo%3==0;
                case 28: return p.Life>0;
                default: return p.Buff>0;
            }
        }

        public float Hit(BattlePlayer p,BattlePlayer q,int skill,float amount)
        {
            if(q==null || q.Build==null || p.Hp<=0 || amount<=0 || Count==0) return amount;
            if(skill==5) skill=0;
            hits++;
            float extra=0;
            var bonus=skill==0?autoBonus:skillBonus;
            for(int i=0;i<Count;i++)
            {
                extra+=bonus[i];
                bonus[i]=0;
                var card=chosen[i];
                if(cooldown[i]>0 || !Matches(card.Trigger,p,q,skill,amount)) continue;
                cooldown[i]=60*card.Seconds;
                extra+=Apply(i,card.First,card.Power,p,q,amount);
                extra+=Apply(i,card.Second,card.Power,p,q,amount);
            }
            last=q; quiet=0; x=p.X; z=p.Z; wasAuto=skill==0;
            return amount+extra;
        }

        float Apply(int i,int effect,int n,BattlePlayer p,BattlePlayer q,float amount)
        {
            switch(effect)
            {
                case 0: return n*7;
                case 1: return amount*n*.04f;
                case 2: return (q.MaxHp-q.Hp)*n*.01f;
                case 3: p.Hp=Min(p.MaxHp,p.Hp+n*8); break;
                case 4: p.Hp+=(p.MaxHp-p.Hp)*n*.02f; break;
                case 5: if(p.Shield<p.MaxHp*.25f) {p.Shield=Min(p.MaxHp*.25f,p.Shield+n*10); p.ShieldTime=Max(p.ShieldTime,3);} break;
                case 6: q.Slow=Max(q.Slow,n*.15f); break;
                case 7: if(q.Burn<n*.2f) { q.FireFrom=p; q.Burn=n*.2f; } break;
                case 8: q.Stun=Max(q.Stun,n*.04f); break;
                case 9: p.Slow=p.Chill=p.Burn=0; break;
                case 10: regens[i]=240; break;
                case 11: autoBonus[i]=n*11; break;
                case 12: skillBonus[i]=n*14; break;
                case 13: q.Shield=Max(0,q.Shield-n*32); break;
                case 14: return p.MaxHp*n/250;
            }
            return 0;
        }
    }
}


