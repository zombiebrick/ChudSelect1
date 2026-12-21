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
            Add(lines,phys,"% attack damage");
            if(magic>0 && magic==essence) Add(lines,magic,"% ability power");
            else
            {
                Add(lines,magic,"% magic");
                Add(lines,essence,"% essence");
            }
            Add(lines,hp," HP");
            Add(lines,mana," mana");
            Add(lines,ward," armor");
            Add(lines,drain,"% lifesteal");
            Add(lines,aid,"% heal/shield");
            Add(lines,finish,"% vs targets below 40% HP");
            Add(lines,open,"% vs targets above 75% HP");
            Add(lines,siege,"% vs towers");
            Add(lines,auto,"% basic attacks");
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
        // Parody shop: well-known League of Legends item names with slimmed-down
        // stats on this game's channels. Ability power items raise magic and essence
        // equally, so every champion's ability mix scales the same way.
        // Slot zero represents an empty pocket on the wire. Both builds in a party
        // must carry the same table.
        public static readonly AramItem[] All={
            new AramItem(0,"Empty",0),

            // Basic components (1-16).
            new AramItem(1,"Long Sword",350,phys:6),
            new AramItem(2,"Amplifying Tome",400,magic:6,essence:6),
            new AramItem(3,"Ruby Crystal",400,hp:150),
            new AramItem(4,"Cloth Armor",300,ward:6),
            new AramItem(5,"Null-Magic Mantle",400,ward:7),
            new AramItem(6,"Dagger",300,auto:6),
            new AramItem(7,"Sapphire Crystal",300,mana:120),
            new AramItem(8,"Faerie Charm",250,aid:8),
            new AramItem(9,"Vampiric Scepter",900,phys:6,drain:5),
            new AramItem(10,"B. F. Sword",1300,phys:16),
            new AramItem(11,"Needlessly Large Rod",1200,magic:16,essence:16),
            new AramItem(12,"Giant's Belt",900,hp:350),
            new AramItem(13,"Chain Vest",800,ward:14),
            new AramItem(14,"Cloak of Agility",600,auto:10),
            new AramItem(15,"Blasting Wand",850,magic:11,essence:11),
            new AramItem(16,"Pickaxe",875,phys:11),

            // Attack damage (17-26).
            new AramItem(17,"Infinity Edge",3400,10,14,phys:24,auto:16),
            new AramItem(18,"The Bloodthirster",3400,10,9,phys:22,drain:12),
            new AramItem(19,"Kraken Slayer",3100,16,6,phys:13,auto:20),
            new AramItem(20,"Black Cleaver",3000,16,3,phys:14,hp:300,siege:25),
            new AramItem(21,"Trinity Force",3333,1,6,phys:11,hp:200,auto:10,spell:10),
            new AramItem(22,"Lord Dominik's Regards",3000,1,14,phys:14,auto:8,open:28),
            new AramItem(23,"Youmuu's Ghostblade",2900,16,1,phys:19,finish:22),
            new AramItem(24,"Death's Dance",3300,16,13,phys:15,ward:15,drain:4),
            new AramItem(25,"Blade of the Ruined King",3200,9,6,phys:10,auto:14,drain:8),
            new AramItem(26,"Sterak's Gage",3200,1,12,phys:10,hp:420,aid:14),

            // Ability power (27-36).
            new AramItem(27,"Rabadon's Deathcap",3600,11,15,magic:32,essence:32),
            new AramItem(28,"Luden's Companion",2900,2,7,magic:17,essence:17,mana:220,spell:10),
            new AramItem(29,"Zhonya's Hourglass",3250,2,13,magic:15,essence:15,ward:18),
            new AramItem(30,"Void Staff",3000,15,2,magic:20,essence:20,open:20),
            new AramItem(31,"Liandry's Torment",3000,11,3,magic:19,essence:19,hp:300),
            new AramItem(32,"Rylai's Crystal Scepter",2600,2,3,magic:14,essence:14,hp:350),
            new AramItem(33,"Shadowflame",3200,11,2,magic:22,essence:22,finish:22),
            new AramItem(34,"Archangel's Staff",2900,15,7,magic:17,essence:17,mana:360,aid:8),
            new AramItem(35,"Malignance",2700,15,7,magic:15,essence:15,mana:200,ult:32),
            new AramItem(36,"Nashor's Tooth",3000,15,6,magic:15,essence:15,auto:15),

            // Tank (37-46).
            new AramItem(37,"Sunfire Aegis",2700,12,13,hp:380,ward:16,spell:8),
            new AramItem(38,"Thornmail",2450,3,13,hp:220,ward:24),
            new AramItem(39,"Warmog's Armor",3000,12,3,hp:820,aid:10),
            new AramItem(40,"Heartsteel",3000,12,4,hp:600,ward:7,open:15),
            new AramItem(41,"Randuin's Omen",2700,3,4,hp:360,ward:17),
            new AramItem(42,"Force of Nature",2800,12,5,hp:380,ward:20),
            new AramItem(43,"Spirit Visage",2900,3,5,hp:400,ward:12,aid:22),
            new AramItem(44,"Frozen Heart",2500,4,7,ward:20,mana:300),
            new AramItem(45,"Jak'Sho, The Protean",3200,13,5,hp:200,ward:28),
            new AramItem(46,"Iceborn Gauntlet",2600,13,7,ward:16,mana:200,auto:10),

            // Support (47-56).
            new AramItem(47,"Moonstone Renewer",2200,8,3,hp:200,aid:26),
            new AramItem(48,"Redemption",2300,8,12,hp:300,aid:20,ult:15),
            new AramItem(49,"Mikael's Blessing",2300,8,5,ward:10,aid:22),
            new AramItem(50,"Locket of the Iron Solari",2200,5,4,ward:18,aid:15),
            new AramItem(51,"Ardent Censer",2300,8,2,magic:10,essence:10,aid:22),
            new AramItem(52,"Staff of Flowing Water",2300,8,15,magic:13,essence:13,aid:18),
            new AramItem(53,"Knight's Vow",2300,3,13,hp:300,ward:12,aid:12),
            new AramItem(54,"Zeke's Convergence",2200,4,7,ward:12,mana:200,auto:10),
            new AramItem(55,"Shurelya's Battlesong",2200,8,7,mana:250,aid:18,spell:8),
            new AramItem(56,"Echoes of Helia",2300,8,9,phys:5,drain:9,aid:18),

            // Boots (57-62). Only one pair fits in the inventory; upgrades consume Boots.
            new AramItem(57,"Boots",300,haste:8),
            new AramItem(58,"Berserker's Greaves",1100,57,6,haste:12,auto:12),
            new AramItem(59,"Plated Steelcaps",1100,57,4,haste:12,ward:12),
            new AramItem(60,"Mercury's Treads",1250,57,5,haste:12,ward:9,hp:120),
            new AramItem(61,"Sorcerer's Shoes",1100,57,2,haste:12,magic:9,essence:9),
            new AramItem(62,"Ionian Boots of Lucidity",950,57,7,haste:12,mana:120,ult:15)
        };

        // Shop classes: 0 basic, 1 attack, 2 mage, 3 tank, 4 support, 5 boots.
        public static readonly string[] Classes={"Basic","Attack","Mage","Tank","Support","Boots"};
        public static int Class(int id)=>id<=16?0:id<=26?1:id<=36?2:id<=46?3:id<=56?4:5;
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
