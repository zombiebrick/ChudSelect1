using System;
using System.Collections.Generic;

namespace ChudSelect.Frontend
{
    public sealed class AramItem
    {
        public readonly int Id, Price;
        public readonly int[] Parts;
        public readonly string Name, Description;
        internal readonly int Physical, Magic, Essence, Health, Mana, Ward, Drain, Aid;
        internal readonly int Finish, Open, Siege, Auto, Spell, Ultimate, Haste;
        public bool Boots => Haste>0;

        internal AramItem(int id, string name, int price, int a=0, int b=0,
            int phys=0, int magic=0, int essence=0, int hp=0, int mana=0, int ward=0,
            int drain=0, int aid=0, int finish=0, int open=0, int siege=0,
            int auto=0, int spell=0, int ult=0, int haste=0)
        {
            Id=id; Name=name; Price=price;
            Parts=a==0 ? Array.Empty<int>() : new[]{a,b};
            Physical=phys; Magic=magic; Essence=essence; Health=hp; Mana=mana;
            Ward=ward; Drain=drain; Aid=aid; Finish=finish; Open=open;
            Siege=siege; Auto=auto; Spell=spell; Ultimate=ult; Haste=haste;
            var lines=new List<string>();
            Add(lines,phys,"% phys");
            Add(lines,magic,"% magic");
            Add(lines,essence,"% essence");
            Add(lines,hp," HP");
            Add(lines,mana," mana");
            Add(lines,ward," ward");
            Add(lines,drain,"% leech");
            Add(lines,aid,"% heal/shield");
            Add(lines,finish,"% vs <40% HP");
            Add(lines,open,"% vs >75% HP");
            Add(lines,siege,"% siege");
            Add(lines,auto,"% basics");
            Add(lines,spell,"% abilities");
            Add(lines,ult,"% ultimate");
            Add(lines,haste,"% move speed");
            Description=string.Join(", ",lines);
        }

        static void Add(List<string> lines,int value,string label)
        {
            if(value>0) lines.Add("+"+value+label);
        }
    }

    public static class AramItems
    {
        // Append only. Slot zero represents an empty pocket on the wire.
        public static readonly AramItem[] All={
            new AramItem(0,"Empty",0),
            new AramItem(1,"Greasy Cleaver",350,phys:6),
            new AramItem(2,"Chapel Primer",350,magic:7),
            new AramItem(3,"Crickykaiser's Seal",350,essence:8),
            new AramItem(4,"Sesame Plate",350,hp:125),
            new AramItem(5,"Sea Glass",250,mana:100),
            new AramItem(6,"Onion Cloak",350,ward:6),
            new AramItem(7,"Daniel's Fang Pendant",400,drain:3),
            new AramItem(8,"Briar Poultice",300,aid:8),

            new AramItem(9,"Brine Blade",950,1,7,phys:10,drain:4),
            new AramItem(10,"Kacper's Atlas",900,2,5,magic:14,mana:130),
            new AramItem(11,"Book of Eight Vows",950,3,8,essence:16,aid:10),
            new AramItem(12,"Chuddle Carapace",950,4,6,hp:200,ward:10),
            new AramItem(13,"Timber Hatchet",1000,1,4,phys:8,hp:150,siege:18),
            new AramItem(14,"Mourning Censer",950,2,3,magic:11,essence:12),
            new AramItem(15,"Vicar's Cup",850,5,8,mana:160,aid:17),
            new AramItem(16,"Gem Alarm",1000,1,2,phys:8,magic:9,auto:5),
            new AramItem(17,"Rootstock Helm",950,6,8,ward:11,aid:14),
            new AramItem(18,"Black Reliquary",1050,3,7,essence:15,drain:5),
            new AramItem(19,"Grillmaster's Bib",950,4,7,hp:230,drain:5),
            new AramItem(20,"Tidewarden's Key",850,5,6,mana:140,ward:12),

            new AramItem(21,"Mace of the Eighth Son",2450,9,12,phys:21,hp:240,ward:12,drain:6),
            new AramItem(22,"Tome of the Drowned",2350,10,18,magic:25,essence:19,mana:160,drain:6),
            new AramItem(23,"Crickykaiser's Gospel",2300,11,10,magic:18,essence:26,mana:150,aid:23),
            new AramItem(24,"Crown of the Tides",2250,12,15,hp:490,mana:175,ward:14,aid:20),
            new AramItem(25,"Bober's Mill Axe",2450,13,14,phys:17,magic:14,essence:16,hp:180,siege:45),
            new AramItem(26,"Moderator Badge",2500,9,14,phys:15,magic:12,essence:14,drain:5,finish:30),
            new AramItem(27,"Sloan's Rootguard",2400,13,17,phys:14,hp:335,ward:16,aid:25,siege:20),
            new AramItem(28,"Ben's Double Axe",2450,16,19,phys:15,magic:15,hp:270,drain:6,auto:19),
            new AramItem(29,"The Eighth Bell",2350,14,20,magic:16,essence:21,mana:170,ward:14,ult:35),
            new AramItem(30,"Rat King's Ledger",2400,9,11,phys:18,essence:20,drain:6,aid:12,spell:12),
            new AramItem(31,"Lantern of First Light",2250,10,17,magic:21,mana:175,ward:13,aid:16,open:25),
            new AramItem(32,"Thornbound Psalter",2350,11,12,hp:305,ward:18,essence:25,aid:25),
            new AramItem(33,"Vesper Shroud",2450,17,18,ward:17,essence:22,drain:9,aid:22),
            new AramItem(34,"Saint's Last Supper",2350,19,15,hp:380,mana:200,drain:9,aid:24),
            new AramItem(35,"Abbey Gatebreaker",2500,13,18,phys:19,hp:245,essence:21,drain:6,siege:32),
            new AramItem(36,"Processional Pike",2500,16,18,phys:13,magic:15,essence:17,drain:6,auto:14),

            // Boots. Only one pair fits in the inventory; upgrades consume the sandals.
            new AramItem(37,"Pilgrim's Sandals",300,haste:8),
            new AramItem(38,"Warden's Greaves",1000,37,6,haste:12,ward:12),
            new AramItem(39,"Bloodrunner Boots",1050,37,7,haste:12,drain:4),
            new AramItem(40,"Spellstride Slippers",1000,37,5,haste:12,mana:120,magic:6),
            new AramItem(41,"Berserker's Treads",1050,37,1,haste:12,auto:12)
        };
    }

    public sealed class AramBuild
    {
        readonly string champion;
        readonly int baseMana;
        public readonly byte[] Slots=new byte[6];
        public int Gold=1400;
        public float Mana;
        // Granted by augments on the host and replicated through MaxMana's effect on Mana.
        public int BonusMana;

        public AramBuild(string champion)
        {
            this.champion=champion;
            baseMana=champion=="crab"?350:0;
            Refill();
        }

        public bool Owns(int id) => id>0 && id<AramItems.All.Length && Array.IndexOf(Slots,(byte)id)>=0;

        // Walk the recipe from the top. Each occupied slot is credited at most once,
        // and an owned intermediate stops traversal of its own ingredients.
        int Credit(int id, ref int used)
        {
            var item=AramItems.All[id];
            for(int i=0;i<Slots.Length;i++)
                if(Slots[i]==id && (used & (1<<i))==0)
                {
                    used|=1<<i;
                    return item.Price;
                }
            int sum=0;
            foreach(int part in item.Parts) sum+=Credit(part,ref used);
            return sum;
        }

        int Quote(int id,out int used)
        {
            used=0;
            if(id<1 || id>=AramItems.All.Length || Owns(id)) return -1;
            int price=AramItems.All[id].Price-Credit(id,ref used);
            if(AramItems.All[id].Boots)
                for(int i=0;i<Slots.Length;i++)
                    if((used & (1<<i))==0 && AramItems.All[Slots[i]].Boots)return -1;
            return used==0 && Array.IndexOf(Slots,(byte)0)<0 ? -1 : price;
        }

        public int Price(int id) => Quote(id,out _);

        public struct Purchase
        {
            internal ulong items;
            internal int used,score;
            public int Cost {get;internal set;}
            public int Count {get;internal set;}
            public bool Includes(int id)=>id>0 && id<AramItems.All.Length && (items & (1UL<<id))!=0;
        }

        // Convert useful stats to roughly one starter component per 300 points.
        // These weights only sort choices. Never use them for pricing or damage.
        int Value(AramItem item)
        {
            int phys=champion=="zombiebrick" || champion=="crab"?14:champion=="burger"?44:53;
            int magic=champion=="zombiebrick" || champion=="crab"?51:champion=="burger"?32:champion=="pickle"?0:7;
            int essence=champion=="kaiser"?45:champion=="pickle" || champion=="crab"?31:12;
            return item.Physical*phys+item.Magic*magic+item.Essence*essence+
                item.Health*2+item.Ward*46+item.Drain*93+item.Aid*(champion=="crab"?41:21)+
                item.Mana*(baseMana>0?2:0)+item.Auto*42+item.Siege*13+item.Haste*35;
        }

        // Explore each branch as a whole upgrade OR its descendants. Owned
        // parents prune the branch. A recipe has at most four leaves today.
        void Explore(ulong pending,int free,Purchase plan,ref Purchase best)
        {
            if(pending==0)
            {
                if(free>=0 && (plan.score>best.score || plan.score==best.score && plan.Cost>best.Cost))
                    best=plan;
                return;
            }
            int id=AramItems.All.Length-1;
            while((pending & (1UL<<id))==0)id--;
            pending&=~(1UL<<id);
            if(Owns(id)){Explore(pending,free,plan,ref best);return;}
            var item=AramItems.All[id];
            int used=plan.used;
            int cost=item.Price-Credit(id,ref used);
            if(plan.Cost+cost<=Gold)
            {
                var next=plan;
                next.items|=1UL<<id;
                next.used=used;
                next.Count++;
                next.Cost+=cost;
                next.score+=Value(item);
                int space=free-1;
                for(int i=0;i<Slots.Length;i++)
                    if(((used^plan.used)&(1<<i))!=0){space++;next.score-=Value(AramItems.All[Slots[i]]);}
                Explore(pending,space,next,ref best);
            }
            foreach(int part in item.Parts)pending|=1UL<<part;
            Explore(pending,free,plan,ref best);
        }

        public Purchase QuickPlan(int id)
        {
            int price=Quote(id,out int used);
            if(price<0)return default;
            if(price<=Gold)return new Purchase{items=1UL<<id,used=used,Cost=price,Count=1};
            int free=0;
            foreach(byte held in Slots)if(held==0)free++;
            Purchase best=default;
            ulong parts=0;
            foreach(int part in AramItems.All[id].Parts)parts|=1UL<<part;
            Explore(parts,free,default,ref best);
            return best;
        }

        public bool QuickBuy(int id)
        {
            var plan=QuickPlan(id);
            if(plan.Count==0)return false;
            float previous=MaxMana;
            Gold-=plan.Cost;
            for(int i=0;i<Slots.Length;i++)if((plan.used & (1<<i))!=0)Slots[i]=0;
            for(int i=1;i<AramItems.All.Length;i++)
                if(plan.Includes(i))Slots[Array.IndexOf(Slots,(byte)0)]=(byte)i;
            Mana=Math.Max(0,Mana+MaxMana-previous);
            return true;
        }

        public bool Buy(int id)
        {
            int price=Quote(id,out int used);
            if(price<0 || Gold<price) return false;
            float previous=MaxMana;
            Gold-=price;
            for(int i=0;i<Slots.Length;i++) if((used & (1<<i))!=0) Slots[i]=0;
            Slots[Array.IndexOf(Slots,(byte)0)]=(byte)id;
            Mana=Math.Max(0,Mana+MaxMana-previous);
            return true;
        }

        public bool Sell(int slot)
        {
            if(slot<0 || slot>=Slots.Length || Slots[slot]==0) return false;
            float previous=MaxMana;
            Gold+=AramItems.All[Slots[slot]].Price*7/10;
            Slots[slot]=0;
            Mana=Math.Max(0,Mana+MaxMana-previous);
            return true;
        }

        // Movement speed percentage from equipment. Only one pair of boots is allowed.
        public int Haste
        {
            get { int haste=0; foreach(byte i in Slots) haste+=AramItems.All[i].Haste; return haste; }
        }

        public float BonusHp
        {
            get { int hp=0; foreach(byte i in Slots) hp+=AramItems.All[i].Health; return hp; }
        }

        public float MaxMana
        {
            get
            {
                if(baseMana==0) return 0;
                int cap=baseMana+BonusMana;
                foreach(byte i in Slots) cap+=AramItems.All[i].Mana;
                return cap;
            }
        }

        public void Refill() => Mana=MaxMana;
        public void Tick(float dt)
        {
            if(baseMana==0) return;
            float cap=MaxMana;
            Mana=Math.Min(cap,Mana+dt*(2+cap*.008f));
        }

        public int Cost(int skill)
        {
            if(champion=="crab") return skill==1?35:skill==2?40:skill==3?65:skill==4?90:0;
            return 0;
        }

        public bool Spend(int skill)
        {
            int cost=Cost(skill);
            if(Mana<cost) return false;
            Mana-=cost;
            return true;
        }

        public string Stats
        {
            get
            {
                int physical=0,magic=0,essence=0,ward=0;
                foreach(byte i in Slots)
                {
                    var item=AramItems.All[i];
                    physical+=item.Physical; magic+=item.Magic;
                    essence+=item.Essence; ward+=item.Ward;
                }
                return $"Phys +{physical}%   Magic +{magic}%   Essence +{essence}%   Ward {ward}";
            }
        }

        // Basic hits and weapon arts are physical. Burn keeps its own channel
        // after its caster changes pose. A hybrid hit splits the original damage.
        public DamageKind School(int skill)
        {
            Weights(skill,out float magic,out float essence);
            return magic+essence>=.5f?DamageKind.Magic:DamageKind.Physical;
        }

        void Weights(int skill,out float magic,out float essence)
        {
            bool basic=skill==0 || skill==5;
            magic=essence=0;
            if(skill==6) magic=1;
            else if(champion=="zombiebrick") magic=1;
            else if(champion=="crab") magic=basic?.65f:skill==3?.4f:1;
            else if(champion=="kaiser" && !basic && skill!=1) essence=1;
            else if(champion=="burger" && !basic) magic=skill==2?0:.5f;
            else if(champion=="pickle" && !basic) essence=skill==1?.25f:.6f;
            else if(champion=="rat" && skill==4) essence=.75f;
            if(champion=="crab" && skill==3) essence=.6f;
        }

        public float Deal(float damage,int skill,float enemyHpRatio,bool structure=false)
        {
            bool basic=skill==0 || skill==5;
            Weights(skill,out float magic,out float essence);

            float bonus=0;
            foreach(byte i in Slots)
            {
                var item=AramItems.All[i];
                bonus+=item.Physical*(1-magic-essence)+item.Magic*magic+item.Essence*essence;
                bonus+=basic?item.Auto:item.Spell;
                if(skill==4) bonus+=item.Ultimate;
                if(structure) bonus+=item.Siege;
                if(enemyHpRatio<.4f) bonus+=item.Finish;
                if(enemyHpRatio>.75f) bonus+=item.Open;
            }
            return damage*(1+bonus*.01f);
        }

        public float Take(float damage)
        {
            int ward=0;
            foreach(byte i in Slots) ward+=AramItems.All[i].Ward;
            return damage*100/(100+ward);
        }

        public float Restore(float dealt)
        {
            int drain=0;
            foreach(byte i in Slots) drain+=AramItems.All[i].Drain;
            return Math.Max(0,dealt)*Math.Min(25,drain)*.01f;
        }

        public float Support(float amount)
        {
            int aid=0,essence=0;
            foreach(byte i in Slots)
            {
                aid+=AramItems.All[i].Aid;
                essence+=AramItems.All[i].Essence;
            }
            return amount*(1+aid*.01f+essence*.005f);
        }
    }
}
