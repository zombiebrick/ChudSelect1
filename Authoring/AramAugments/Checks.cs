using System;
using System.IO;
using System.Collections.Generic;

namespace ChudSelect.Frontend
{
    // Keep isolated from Unity. The host owns cooldowns, targets and queued blasts.
    public class AramBuild
    {
        public float Mana;
        public int Gold,BonusMana;
        public float MaxMana=>350+BonusMana;
    }
    public class BattlePlayer
    {
        public AramBuild Build=new AramBuild();
        public string Champion="rat";
        public int Id,Combo,Life,Team;
        public bool Structure;
        public float Hp=1000,MaxHp=1000,X,Y,Z,Yaw,Shield,ShieldTime,Slow,Chill,Burn,Stun,Buff,Bark;
        public BattlePlayer FireFrom;
    }
    static class Checks
    {
        static int failures;
        static void Verify(bool condition,string name)
        {
            if(condition)return;
            failures++;
            Console.WriteLine("FAIL "+name);
        }
        static bool Near(float a,float b)=>Math.Abs(a-b)<.01f;
        static AramCard Card(AugmentKind kind)=>Array.Find(AramAugmentCatalog.All,c=>c.Kind==kind);
        // Build a host-side state that owns exactly these cards by replaying a snapshot.
        static AramAugments Grant(BattlePlayer p,params AugmentKind[] kinds)
        {
            var a=new AramAugments(0);
            var packet=new MemoryStream(new byte[18]);
            var w=new BinaryWriter(packet);
            packet.Position=4;
            foreach(var k in kinds)w.Write((ushort)Card(k).Id);
            packet.Position=0;
            a.Read(new BinaryReader(packet));
            a.Tick(p);
            return a;
        }
        static int Shared(AugmentRarity r)=>Array.FindAll(AramAugmentCatalog.All,c=>c.Rarity==r && c.Exclusive==null).Length;
        static void Main()
        {
            var all=AramAugmentCatalog.All;
            var names=new HashSet<string>();
            for(int i=0;i<all.Length;i++)
            {
                var c=all[i];
                Verify(c.Id==i+1 && AramAugments.Lookup(c.Id)==c && (int)c.Kind==i,"catalogue order "+c.Name);
                Verify(names.Add(c.Name),"unique name "+c.Name);
                Verify(c.Description.Length>20 && c.Stats.Length>0 && c.Flavor.Length>0,"card text "+c.Name);
                Verify(c.Icon>=0 && c.Icon<64,"icon slot "+c.Name);
            }
            Verify(Shared(AugmentRarity.Silver)>=15 && Shared(AugmentRarity.Gold)>=20 && Shared(AugmentRarity.Prismatic)>=15,"library size");
            Verify(AramAugments.Lookup(0)==null && AramAugments.Lookup(all.Length+1)==null,"lookup bounds");
            for(int round=0;round<7;round++)
                Verify(AramAugments.Chance(round,AugmentRarity.Silver)+AramAugments.Chance(round,AugmentRarity.Gold)+
                    AramAugments.Chance(round,AugmentRarity.Prismatic)==100,"odds total");

            // Drafts: three cards of one rarity, unique, never owned, champion rules respected and
            // reproducible on a guest from the 18-byte snapshot.
            var seen=new HashSet<int>();
            var rarities=new int[3];
            foreach(string hero in new[]{"rat","burger","crab","pickle","kaiser","zombiebrick"})
            for(uint seed=0;seed<3000;seed++)
            {
                var p=new BattlePlayer{Champion=hero};
                var a=new AramAugments(seed);
                var guest=new AramAugments(seed+1);
                for(int n=1;n<=7;n++)
                {
                    Verify(a.Offer(p,AramAugments.Unlock(n-1)-1,0)==null,"locked round");
                    var packet=new MemoryStream();
                    a.Write(new BinaryWriter(packet));
                    Verify(packet.Length==18,"snapshot size");
                    packet.Position=0;
                    guest.Read(new BinaryReader(packet));
                    for(int i=0;i<3;i++)
                    {
                        var card=a.Offer(p,AramAugments.Unlock(n-1),i);
                        Verify(card!=null && card==guest.Offer(p,18,i),"guest offer");
                        if(card==null)continue;
                        Verify(card.Exclusive==null || card.Exclusive==hero,"exclusive");
                        Verify(card.Rarity==a.Offer(p,18,0).Rarity,"one rarity per round");
                        for(int j=0;j<i;j++)Verify(card!=a.Offer(p,18,j),"distinct offers");
                        for(int j=0;j<a.Count;j++)Verify(card!=a.Owned(j),"owned excluded");
                        seen.Add(card.Id);
                    }
                    if(n==1)rarities[(int)a.Offer(p,1,0).Rarity]++;
                    int slot=(int)(seed%3);
                    int id=a.Offer(p,18,slot).Id;
                    Verify(!a.Pick(p,18,slot,id+1) && a.Pick(p,18,slot,id) && !a.Pick(p,18,slot,id),"expected id check");
                    a.Spawn();
                    Verify(a.Count==n,"count");
                }
                Verify(a.Offer(p,18,0)==null,"seven picks");
            }
            Verify(seen.Count==all.Length,"every card reachable "+seen.Count);
            Verify(rarities[2]>0 && rarities[0]>rarities[1] && rarities[1]>rarities[2],"opening odds");

            // ---- Effects ----
            var me=new BattlePlayer{Id=1};
            var foe=new BattlePlayer{Id=2,Team=1};
            var minion=new BattlePlayer{Id=-7,Team=1,Build=null};
            var tower=new BattlePlayer{Id=-1,Team=1,Build=null,Structure=true};
            var whet=Grant(me,AugmentKind.Whetstone);
            Verify(Near(whet.Hit(me,foe,0,100),108) && Near(whet.Hit(me,foe,1,100),100),"whetstone basic only");
            Verify(Near(whet.Hit(me,minion,0,100),108) && whet.Hit(me,tower,0,100)==100,"minions yes, towers no");

            me=new BattlePlayer{Id=1};
            var glass=Grant(me,AugmentKind.GlassCannon);
            Verify(Near(me.MaxHp,700) && Near(glass.Hit(me,foe,0,100),135),"glass cannon");
            for(int i=0;i<120;i++)glass.Tick(me);
            Verify(Near(me.MaxHp,700),"glass cannon idempotent");
            me.MaxHp+=72*10/7f;   // a level-up adds to the base, the percentage follows
            glass.Tick(me);
            Verify(Near(me.MaxHp,700+72),"glass cannon tracks growth");

            me=new BattlePlayer{Id=1,Hp=500};
            Grant(me,AugmentKind.Vigor,AugmentKind.TitansHeart);
            Verify(Near(me.MaxHp,1740) && Near(me.Hp,1240),"flat health");

            me=new BattlePlayer{Id=1};
            var iron=Grant(me,AugmentKind.Ironhide,AugmentKind.Thornforged,AugmentKind.Juggernaut);
            float taken=iron.Take(me,foe,100,true);
            Verify(taken<100*.94f*.9f+.01f && taken>=50,"damage reduction stacks multiplicatively");
            Verify(iron.Pending==1 && iron.Blast(0).Targeted && iron.Blast(0).Target==foe.Id,"thorns reflect to attacker");
            iron.ClearBlasts();
            iron.Take(me,foe,100,false);
            Verify(iron.Pending==0,"no reflection of damage over time");

            me=new BattlePlayer{Id=1,Hp=100};
            var phoenix=Grant(me,AugmentKind.PhoenixRite);
            Verify(Near(phoenix.Take(me,foe,5000,true),99),"phoenix cheats death");
            me.Hp=1;
            Verify(Near(phoenix.Take(me,foe,5000,true),0),"reprieve window");
            for(int i=0;i<30;i++)phoenix.Tick(me);
            Verify(me.Shield>=290 && phoenix.Pending==1,"phoenix shield and scorch");
            phoenix.ClearBlasts();
            Verify(phoenix.Take(me,foe,5000,true)==5000,"phoenix cooldown");

            me=new BattlePlayer{Id=1};
            var verdict=Grant(me,AugmentKind.Sovereign);
            var weak=new BattlePlayer{Id=3,Team=1,Hp=100,Shield=50};
            Verify(verdict.Hit(me,weak,0,10)>weak.MaxHp,"execute");
            Verify(Near(verdict.Hit(me,foe,0,10),10),"no execute above threshold");

            me=new BattlePlayer{Id=1};
            var shock=Grant(me,AugmentKind.Shockwave,AugmentKind.Ricochet);
            for(int i=0;i<3;i++)shock.Hit(me,foe,1,10);
            Verify(shock.Pending==0,"shockwave waits");
            shock.Hit(me,foe,1,10);
            Verify(shock.Pending==1 && Near(shock.Blast(0).Amount,100),"fourth hit shockwave");
            shock.Hit(me,foe,0,100);
            Verify(shock.Pending==2 && shock.Blast(1).Excluding && shock.Blast(1).Exclude==foe.Id && Near(shock.Blast(1).Amount,35),"ricochet");
            for(int i=0;i<40;i++)shock.Hit(me,foe,0,100);
            Verify(shock.Pending==8,"blast queue bounded");
            shock.Hit(me,minion,0,100);

            me=new BattlePlayer{Id=1};
            var reaper=Grant(me,AugmentKind.SoulReaper,AugmentKind.TankEngine,AugmentKind.BountyHunter);
            for(int i=0;i<25;i++)reaper.Takedown(me,foe,true);
            reaper.Spawn();
            float reaped=reaper.Hit(me,foe,0,100);
            Verify(Near(reaped,140) && Near(me.MaxHp,1900),"takedown stacks capped and kept "+reaped+" "+me.MaxHp);
            reaper.Takedown(me,minion,true);
            reaper.Takedown(me,minion,false);
            Verify(me.Build.Gold==25*60+12,"bounty");

            me=new BattlePlayer{Id=1};
            var fast=Grant(me,AugmentKind.MobilityBoots,AugmentKind.Featherfoot,AugmentKind.TimeWarp,AugmentKind.CosmicOverdrive);
            fast.Takedown(me,foe,true);
            Verify(Near(fast.Haste,1.35f),"haste cap");

            me=new BattlePlayer{Id=1};
            var fort=Grant(me,AugmentKind.Fortitude);
            me.Stun=1;
            fort.Tick(me);
            Verify(Near(me.Stun,.8f),"tenacity");

            me=new BattlePlayer{Id=1,Hp=200};
            var vamp=Grant(me,AugmentKind.BloodMoon);
            vamp.Dealt(me,foe,1000);
            Verify(Near(me.Hp,420),"omnivamp");
            me.Hp=me.MaxHp;
            vamp.Dealt(me,foe,500);
            Verify(me.Shield>0 && me.Shield<=me.MaxHp*.2f+.01f,"overheal shield cap");

            me=new BattlePlayer{Id=1,Champion="crab"};
            var mana=Grant(me,AugmentKind.ArcaneReserve,AugmentKind.ArcaneBattery);
            Verify(me.Build.BonusMana==150 && Near(me.Build.Mana,150),"mana reserve");
            mana.Hit(me,foe,1,10);
            Verify(Near(me.Build.Mana,150+350*.08f),"arcane battery");

            me=new BattlePlayer{Id=1};
            var echo=Grant(me,AugmentKind.DoubleTrouble);
            int before=echo.Signal;
            echo.Hit(me,foe,0,100);echo.Hit(me,foe,0,100);
            Verify(Near(echo.Hit(me,foe,0,100),145) && echo.Signal!=before && echo.Signal<128,"double trouble and signal");
            echo.Hit(me,minion,0,100);echo.Hit(me,minion,0,100);echo.Hit(me,minion,0,100);
            Verify(Near(echo.Hit(me,foe,0,100),100),"minions do not count toward procs");

            me=new BattlePlayer{Id=1};
            var spell=Grant(me,AugmentKind.Spellblade);
            Verify(Near(spell.Hit(me,foe,0,100),100),"spellblade idle");
            spell.Hit(me,foe,1,100);
            Verify(Near(spell.Hit(me,foe,0,100),175) && Near(spell.Hit(me,foe,0,100),100),"spellblade one charge");

            if(failures>0){Console.WriteLine(failures+" augment checks failed");Environment.Exit(1);}
            Console.WriteLine("PASS: {0} augments ({1} silver, {2} gold, {3} prismatic), {4} reachable in 105,000 drafts, effects, stacking caps, replication.",
                all.Length,AramAugmentCatalog.Count(AugmentRarity.Silver),AramAugmentCatalog.Count(AugmentRarity.Gold),
                AramAugmentCatalog.Count(AugmentRarity.Prismatic),seen.Count);
        }
    }
}
