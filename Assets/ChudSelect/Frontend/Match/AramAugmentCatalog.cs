using System;
using System.Collections.Generic;
using System.Globalization;

namespace ChudSelect.Frontend
{
    // Rarity is a presentation tier and a draft weight. Every round offers
    // three cards of one rarity, like the original Abbey drafts.
    public enum AugmentRarity { Silver, Gold, Prismatic }

    public enum AugmentCategory { Offense, Arcane, Defense, Sustain, Mobility, Economy, Chaos }

    // Append only. The enum value is never sent. The wire carries the card ID,
    // which is the one-based position in AramAugmentCatalog.All.
    public enum AugmentKind
    {
        // Silver
        Whetstone, ArcaneFocus, Ironhide, Vigor, MobilityBoots, SecondWind, Bloodthirst, ArcaneReserve,
        Executioner, OpeningStrike, Bulwark, BountyHunter, GiantSlayer, SpikedMail, Momentum, Fortitude,
        // Gold
        DoubleTrouble, ArcaneBattery, Bloodhunter, Shockwave, Warmonger, BladeWaltz, Stoneskin, SearingTouch,
        Frostbite, CoupDeGrace, TankEngine, Juggernaut, Featherfoot, Spellblade, Riposte, SiphonStrike,
        Ricochet, AegisPulse, Ambush, LastStand, ColossusWard,
        // Prismatic
        ChaosEngine, EndlessCycle, GlassCannon, DivineAscension, ChainReaction, CosmicOverdrive, PhoenixRite,
        TitansHeart, Thornforged, SoulReaper, Starfall, BloodMoon, EclipseVortex, TimeWarp, Sovereign
    }

    public sealed class AramCard
    {
        public readonly int Id;
        public readonly AugmentKind Kind;
        public readonly AugmentRarity Rarity;
        public readonly AugmentCategory Category;
        public readonly string Name, Description, Tier, Exclusive, Flavor;
        // Short numeric highlights for the card face, such as "+35% damage".
        public readonly string[] Stats;
        // Host tuning. A and B are effect magnitudes, Cooldown is in 60 Hz ticks.
        internal readonly float A, B;
        internal readonly int Cooldown;
        public float CooldownSeconds => Cooldown/60f;
        // Index in Resources/Aram/Augments/Icons, an 8 x 8 sheet in catalogue order.
        public int Icon => Id-1;

        internal AramCard(int id,AugmentKind kind,AugmentRarity rarity,AugmentCategory category,string name,
            string description,string flavor,float a,float b,float cooldown,string exclusive,string[] stats)
        {
            Id=id; Kind=kind; Rarity=rarity; Category=category; Name=name;
            Description=description; Flavor=flavor; A=a; B=b; Cooldown=(int)Math.Round(cooldown*60);
            Exclusive=exclusive; Stats=stats;
            Tier=AramAugments.Tiers[(int)rarity];
        }
    }

    public static class AramAugmentCatalog
    {
        static string P(float v)=>(v*100).ToString("0.#",CultureInfo.InvariantCulture)+"%";
        static string N(float v)=>v.ToString("0.#",CultureInfo.InvariantCulture);

        public static readonly AramCard[] All=Build();

        static List<AramCard> list;
        static void Add(AugmentKind kind,AugmentRarity rarity,AugmentCategory category,string name,string text,string flavor,
            float a,float b=0,float cooldown=0,string exclusive=null,string stats="")
        {
            if((int)kind!=list.Count)throw new InvalidOperationException("Augment catalogue out of order: "+kind);
            list.Add(new AramCard(list.Count+1,kind,rarity,category,name,text,flavor,a,b,cooldown,exclusive,stats.Split('|')));
        }

        static AramCard[] Build()
        {
            list=new List<AramCard>();
            const AugmentRarity S=AugmentRarity.Silver,G=AugmentRarity.Gold,X=AugmentRarity.Prismatic;
            const AugmentCategory Off=AugmentCategory.Offense,Arc=AugmentCategory.Arcane,Def=AugmentCategory.Defense,
                Sus=AugmentCategory.Sustain,Mob=AugmentCategory.Mobility,Eco=AugmentCategory.Economy,Cha=AugmentCategory.Chaos;

            // ---------------- SILVER ----------------
            Add(AugmentKind.Whetstone,S,Off,"Whetstone",
                $"Basic attacks deal {P(.08f)} more damage.","A patient edge outlasts a sharp one.",.08f,stats:"+8% basic damage");
            Add(AugmentKind.ArcaneFocus,S,Arc,"Arcane Focus",
                $"Abilities deal {P(.08f)} more damage.","Breathe in, aim the spell, breathe out.",.08f,stats:"+8% ability damage");
            Add(AugmentKind.Ironhide,S,Def,"Ironhide",
                $"Take {P(.06f)} less damage from every source.","Leather boiled in abbey brine.",.06f,stats:"-6% damage taken");
            Add(AugmentKind.Vigor,S,Def,"Vigor",
                "Gain 140 maximum health.","Bread, broth and stubbornness.",140,stats:"+140 max HP");
            Add(AugmentKind.MobilityBoots,S,Mob,"Mobility Boots",
                $"Move {P(.07f)} faster at all times, in and out of combat.","Cobblers bless the soles twice.",.07f,stats:"+7% move speed");
            Add(AugmentKind.SecondWind,S,Sus,"Second Wind",
                $"After 5s without taking damage, regenerate {P(.012f)} of maximum health per second.","Catch your breath between bells.",
                .012f,5,stats:"1.2% max HP/s|after 5s unharmed");
            Add(AugmentKind.Bloodthirst,S,Sus,"Bloodthirst",
                $"Heal for {P(.05f)} of the damage you deal to champions and minions.","Every wound feeds the next.",.05f,stats:"5% omnivamp");
            Add(AugmentKind.ArcaneReserve,S,Arc,"Arcane Reserve",
                "Gain 150 maximum mana.","Kacper keeps a spare page.",150,exclusive:"crab",stats:"+150 max mana");
            Add(AugmentKind.Executioner,S,Off,"Executioner",
                $"Deal {P(.12f)} more damage to enemies below 35% health.","Finish what the wave started.",.12f,.35f,stats:"+12% vs below 35% HP");
            Add(AugmentKind.OpeningStrike,S,Off,"Opening Strike",
                "Your first hit on a champion after 6s out of combat deals 60 bonus damage.","The first bell rings loudest.",60,6,
                stats:"+60 damage|after 6s quiet");
            Add(AugmentKind.Bulwark,S,Def,"Bulwark",
                "Dropping below 40% health grants a 90 + 4% max HP shield for 3s.","A wall raised in a hurry still holds.",90,.04f,20,
                stats:"90 + 4% max HP shield|20s cooldown");
            Add(AugmentKind.BountyHunter,S,Eco,"Bounty Hunter",
                "Gain 12 bonus gold for each minion you kill and 60 for each champion takedown.","Coin for every claw.",12,60,
                stats:"+12 gold / minion|+60 gold / takedown");
            Add(AugmentKind.GiantSlayer,S,Off,"Giant Slayer",
                "Deal 1% more damage for every 100 maximum health the target has above yours, up to 15%.","The bigger they are...",.15f,
                stats:"Up to +15% damage|vs larger foes");
            Add(AugmentKind.SpikedMail,S,Def,"Spiked Mail",
                $"Reflect {P(.08f)} of damage taken from champion attacks as magic damage.","Hug a hedgehog once.",.08f,
                stats:"8% damage reflected");
            Add(AugmentKind.Momentum,S,Mob,"Momentum",
                $"Hitting a champion grants {P(.12f)} movement speed for 1.5s.","Never stop moving.",.12f,1.5f,
                stats:"+12% move speed|1.5s on hit");
            Add(AugmentKind.Fortitude,S,Def,"Fortitude",
                $"Stuns and slows on you last {P(.20f)} shorter.","Shake it off.",.20f,stats:"20% tenacity");

            // ---------------- GOLD ----------------
            Add(AugmentKind.DoubleTrouble,G,Off,"Double Trouble",
                "Every third basic attack on a champion strikes twice, adding 45% of its damage.","Two for the price of one.",.45f,
                stats:"Every 3rd attack|+45% echo strike");
            Add(AugmentKind.ArcaneBattery,G,Arc,"Arcane Battery",
                $"Ability hits restore {P(.08f)} of your missing mana.","Kacper's ink never dries.",.08f,exclusive:"crab",
                stats:"8% missing mana|per ability hit");
            Add(AugmentKind.Bloodhunter,G,Sus,"Bloodhunter",
                $"Champion takedowns grant {P(.25f)} movement speed and {P(.20f)} omnivamp for 6s.","The scent of victory.",.25f,.20f,
                stats:"+25% move speed|+20% omnivamp|6s after takedown");
            Add(AugmentKind.Shockwave,G,Cha,"Shockwave",
                "Every fourth hit on a champion releases a shockwave dealing 60 + 4% of their max health to enemies within 4m.",
                "The ground remembers every blow.",60,.04f,stats:"60 + 4% max HP|4m around target");
            Add(AugmentKind.Warmonger,G,Off,"Warmonger",
                $"Hitting a champion grants a stack for 4s, up to 6. Each stack adds {P(.03f)} damage.","Fury builds like a drumroll.",.03f,6,
                stats:"+3% damage / stack|Up to 6 stacks");
            Add(AugmentKind.BladeWaltz,G,Off,"Blade Waltz",
                $"Alternating basic attacks and abilities within 3s deals {P(.18f)} more damage.","Step, strike, spell, repeat.",.18f,
                stats:"+18% damage|when alternating");
            Add(AugmentKind.Stoneskin,G,Def,"Stoneskin",
                $"Taking champion damage grants {P(.02f)} damage reduction for 3s, stacking up to 6 times.","Harden with every hit.",.02f,6,
                stats:"Up to -12% damage taken");
            Add(AugmentKind.SearingTouch,G,Arc,"Searing Touch",
                "Hits on champions set them alight for 1.5s.","Abbey candles burn hottest.",1.5f,0,2,stats:"1.5s burn|2s cooldown");
            Add(AugmentKind.Frostbite,G,Arc,"Frostbite",
                "Ability hits slow champions for 0.8s.","Winter in a single word.",.8f,0,3,stats:"0.8s slow|3s cooldown");
            Add(AugmentKind.CoupDeGrace,G,Off,"Coup de Grâce",
                $"Hits on champions below 30% health deal {P(.20f)} more damage plus 50.","Mercy is a closing blow.",.20f,50,
                stats:"+20% damage +50|vs below 30% HP");
            Add(AugmentKind.TankEngine,G,Def,"Tank Engine",
                "Champion takedowns permanently grant 45 maximum health, up to 20 times. Kept through death.","Grow with every win.",45,20,
                stats:"+45 max HP / takedown|Up to +900");
            Add(AugmentKind.Juggernaut,G,Def,"Juggernaut",
                "Gain up to 18% damage reduction as your health falls.","Bend, never break.",.18f,stats:"Up to -18% damage taken");
            Add(AugmentKind.Featherfoot,G,Mob,"Featherfoot",
                $"Move {P(.10f)} faster, and another {P(.12f)} after 5s without taking damage.","Light as ash on the wind.",.10f,.12f,
                stats:"+10% move speed|+12% out of combat");
            Add(AugmentKind.Spellblade,G,Arc,"Spellblade",
                "After landing an ability, your next basic attack within 3s deals 50 + 25% bonus damage.","Charge the steel with the spell.",
                50,.25f,stats:"+50 + 25% damage|next basic attack");
            Add(AugmentKind.Riposte,G,Off,"Riposte",
                "After a champion damages you, your next hit within 2s deals 70 bonus damage.","Answer every insult.",70,2,
                stats:"+70 damage|after being hit");
            Add(AugmentKind.SiphonStrike,G,Sus,"Siphon Strike",
                "Every fifth hit on a champion heals you for 120 + 6% of your maximum health.","Drink deep, drink often.",120,.06f,
                stats:"120 + 6% max HP heal|every 5th hit");
            Add(AugmentKind.Ricochet,G,Cha,"Ricochet",
                $"Basic attacks on champions bounce {P(.35f)} of their damage to other enemies within 5m.","Nothing flies straight here.",.35f,5,
                stats:"35% bounce damage|5m radius");
            Add(AugmentKind.AegisPulse,G,Def,"Aegis Pulse",
                "Every 10s while you are in combat, gain a shield equal to 10% of your maximum health for 3s.","The abbey's wards answer.",.10f,0,10,
                stats:"10% max HP shield|every 10s in combat");
            Add(AugmentKind.Ambush,G,Off,"Ambush",
                $"Hits on a champion from behind deal {P(.20f)} more damage.","Never face the wolf.",.20f,stats:"+20% damage from behind");
            Add(AugmentKind.LastStand,G,Off,"Last Stand",
                $"Deal up to {P(.25f)} more damage as your health falls below 70%.","Cornered, never caught.",.25f,
                stats:"Up to +25% damage|at low health");
            Add(AugmentKind.ColossusWard,G,Def,"Colossus Ward",
                "Ability hits on champions grant a shield of 6% maximum health for 3s.","Stone answers stone.",.06f,0,5,
                stats:"6% max HP shield|5s cooldown");

            // ---------------- PRISMATIC ----------------
            Add(AugmentKind.ChaosEngine,X,Cha,"Chaos Engine",
                "Every third ability hit on a champion detonates an arcane explosion for 120 + 6% of their max health to all enemies within 4.5m.",
                "Order was never an option.",120,.06f,stats:"120 + 6% max HP|every 3rd ability hit|4.5m explosion");
            Add(AugmentKind.EndlessCycle,X,Sus,"Endless Cycle",
                "Champion takedowns restore 35% of missing health and grant a 15% max HP shield for 4s. Another takedown within 10s doubles both.",
                "Every ending feeds a beginning.",.35f,.15f,stats:"35% missing HP heal|15% max HP shield|x2 when chained");
            Add(AugmentKind.GlassCannon,X,Off,"Glass Cannon",
                $"Deal {P(.35f)} more damage, but your maximum health is reduced by {P(.30f)}.","Brilliant, brittle, brief.",.35f,.30f,
                stats:"+35% damage|-30% max HP");
            Add(AugmentKind.DivineAscension,X,Cha,"Divine Ascension",
                "Every 60s you spend alive grants a stack, up to 10: +2% damage, +2% damage reduction and +30 max HP each. Kept through death.",
                "Patience is a holy weapon.",.02f,30,60,stats:"+2% damage / stack|-2% damage taken / stack|+30 HP / stack");
            Add(AugmentKind.ChainReaction,X,Cha,"Chain Reaction",
                "Damaging a champion arcs 40% of the hit to every other enemy within 6m.","One spark, a hundred fires.",.40f,6,2,
                stats:"40% arc damage|6m radius|2s cooldown");
            Add(AugmentKind.CosmicOverdrive,X,Mob,"Cosmic Overdrive",
                $"Champion takedowns grant {P(.30f)} movement speed and {P(.25f)} damage for 6s.","The stars align for the bold.",.30f,.25f,
                stats:"+30% move speed|+25% damage|6s after takedown");
            Add(AugmentKind.PhoenixRite,X,Def,"Phoenix Rite",
                "Lethal damage leaves you at 1 health, grants a 30% max HP shield for 3s and scorches enemies within 5m for 150. 120s cooldown.",
                "Ash is only a pause.",.30f,150,120,stats:"Cheat death|30% max HP shield|120s cooldown");
            Add(AugmentKind.TitansHeart,X,Def,"Titan's Heart",
                "Gain 600 maximum health. Your hits deal 2.5% of your maximum health as bonus damage.","A heart the size of a belfry.",600,.025f,
                stats:"+600 max HP|+2.5% max HP on hit");
            Add(AugmentKind.Thornforged,X,Def,"Thornforged",
                $"Take {P(.10f)} less damage and reflect {P(.30f)} of champion damage taken.","Every rose remembers.",.10f,.30f,
                stats:"-10% damage taken|30% reflected");
            Add(AugmentKind.SoulReaper,X,Off,"Soul Reaper",
                $"Each champion takedown permanently grants {P(.04f)} damage, up to 10 times. Kept through death.","Collect them all.",.04f,10,
                stats:"+4% damage / takedown|Up to +40%");
            Add(AugmentKind.Starfall,X,Cha,"Starfall",
                "Every 6s your next hit on a champion calls down a star dealing 180 + 8% of their max health within 4m.","Look up.",180,.08f,6,
                stats:"180 + 8% max HP|4m impact|6s cooldown");
            Add(AugmentKind.BloodMoon,X,Sus,"Blood Moon",
                $"Gain {P(.22f)} omnivamp. Healing beyond full health becomes a shield, up to 20% of maximum health.","The red night hungers.",
                .22f,.20f,stats:"22% omnivamp|Overheal shield");
            Add(AugmentKind.EclipseVortex,X,Arc,"Eclipse Vortex",
                "While in combat, an eclipse burns enemies within 4.5m for 30 + 1.5% of your maximum health every second.","Light swallowed whole.",
                30,.015f,1,stats:"30 + 1.5% max HP / s|4.5m aura");
            Add(AugmentKind.TimeWarp,X,Mob,"Time Warp",
                $"Move {P(.15f)} faster. Hits on champions slow them for 0.6s.","Borrowed seconds, never returned.",.15f,.6f,2,
                stats:"+15% move speed|0.6s slow on hit|2s cooldown");
            Add(AugmentKind.Sovereign,X,Off,"Sovereign's Verdict",
                "Hits on champions below 12% health execute them.","The crown decides.",.12f,0,1,stats:"Execute below 12% HP");
            var result=list.ToArray();
            list=null;
            return result;
        }

        public static int Count(AugmentRarity rarity)
        {
            int n=0;
            foreach(var card in All)if(card.Rarity==rarity)n++;
            return n;
        }
    }
}
