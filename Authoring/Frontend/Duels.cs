using System;
using Rootstock=ChudSelect.Champions.Broccosloan.Rootstock;
using System.IO;
namespace ChudSelect.Frontend
{
    // Isolate both champions at the lane centre without waves, shops or passive XP.
    public sealed partial class SharedBattle
    {
        static void Draft(BattlePlayer p,int seed)
        {
            var data=new byte[18];
            BitConverter.GetBytes(seed).CopyTo(data,0);
            using(var reader=new BinaryReader(new MemoryStream(data)))p.Augments.Read(reader);
            if(!p.Augments.Pick(p,1,0))throw new Exception("Draft");
        }
        static void Check(bool ok,string message)
        {
            if(!ok)throw new Exception(message);
            Console.WriteLine("PASS "+message);
        }
        static void Regression(PartySession lobby)
        {
            using(var sim=new SharedBattle(lobby))
            {
                var s=sim.Me;var c=sim.Players[1];
                Draft(s,10000);Draft(c,20000);
                sim.combatants.AddRange(sim.Players);
                s.X=c.X=0;s.Z=0;c.Z=2;
                Action<int,bool> step=(key,attack)=>{
                    s.Controls(0,0,0,attack,false,false,key,2,false);
                    sim.Simulate(s);
                };
                step(1,false);
                for(int i=0;i<15;i++)step(0,false);
                double held=s.SwordKit.Elapsed;
                s.Stun=.4f;
                for(int i=0;i<16;i++)step(0,false);
                Check(s.Hits==0 && s.SwordKit.Elapsed==held && s.Combo==5,"stun holds Upheaval before impact");
                while(s.Stun>0)step(0,false);
                for(int i=0;i<10;i++)step(0,false);
                Check(s.Hits==1 && c.AirTicks>0 && c.BriarLaunch,"resumed Upheaval launches once");
                s.Spawn();s.X=s.Z=0;c.Spawn();c.X=0;c.Z=2;
                int previous=s.Hits;
                for(int i=0;i<158;i++)step(0,i==0 || i==66 || i>=132);
                Check(s.SwordKit.Charging && s.Hits==previous+2,"hold charges after two contacts");
                for(int i=0;i<52;i++)step(0,true);
                Check(s.SwordKit.Charging && s.Hits==previous+2,"held third stays ready");
                for(int i=0;i<27;i++)step(0,false);
                Check(s.SwordKit.Embedded && s.Hits==previous+3,"released third embeds");
                var distant=new BattlePlayer{Id=-100,Champion="dummy",Team=c.Team,MaxHp=1000,Hp=1000,Z=14.5f};
                sim.combatants.Add(distant);
                step(1,false);
                Check(s.Combo==6 && !s.SwordKit.Embedded && s.Cd[1]>7.9f,"Q interrupts the planted recovery");
                for(int i=0;i<23;i++)step(0,false);
                Check(s.Hits==previous+4 && c.Airborne && c.BriarLaunch,"empowered Upheaval launches");
                Check(distant.Hp==1000,"distant target untouched before the last eruption");
                for(int i=0;i<19;i++)step(0,false);
                Check(distant.Hp==625 && distant.BriarLaunch && s.Hits==previous+5,"last eruption reaches distant target without repeating close hits");
                sim.combatants.Remove(distant);
                s.Spawn();s.X=s.Z=0;c.Spawn();c.X=0;c.Z=2;
                s.Controls(0,1,0,true,false,false,3,0,false);
                sim.Simulate(s);
                float hp=s.Hp,bark=s.Bark;
                sim.Hurt(c,s,50,false);
                Check(s.Hp==hp && s.Bark<bark && s.Bark>0,"shield absorbs");
                for(int i=0;i<20;i++){
                    s.Controls(0,1,0,true,false,false,0,0,false);
                    sim.Simulate(s);
                }
                Check(s.Canopy>0 && s.Grove==0 && s.Z>0 && s.Combo>0,"mobile Leafburst");
                for(int i=0;i<158;i++)step(0,false);
                Check(s.Burst==0,"no early explosion");
                c.Z=s.Z+2;hp=c.Hp;
                for(int i=0;i<8;i++)step(0,false);
                Check(s.Burst==1 && s.Bark==0 && c.Hp<hp,"single blast on expiry");
                s.Spawn();s.X=s.Z=0;
                s.Controls(0,0,0,false,false,false,2,90,false,new System.Numerics.Vector2(0,90));
                sim.Simulate(s);
                Check(Math.Abs(s.SwordPoint.Y-40)<.001,"host clamps E to 40m");
            }
        }
        public static void Main()
        {
            using(var lobby=new PartySession(true))
            {
                lobby.HostSolo("Duel");lobby.SetMode("training");lobby.Pick("pickle");lobby.Ready(true);
                for(int i=0;i<240;i++)lobby.Tick(.0167f);
                using(var sim=new SharedBattle(lobby))
                {
                    var hero=sim.Me;
                    for(int i=0;i<16*60;i++)sim.Step(Dt,0,0,0,false,false,false,0);
                    Check(sim.Practice && hero.Build.Gold==0 && hero.Augments.Count==0 && hero.Level>1,
                        "practice gains levels without gold or a draft");
                    // Even a funded at-spawn hero cannot trade through the host entry point.
                    hero.Build.Gold=5000;
                    int card=hero.Augments.Offer(hero,hero.Level,0)?.Id??0;
                    Check(Market(hero) && !sim.Trade(hero,0,1,0) && !sim.Trade(hero,4,23,0) && !sim.Trade(hero,2,0,card) &&
                        hero.Build.Gold==5000 && Array.TrueForAll(hero.Build.Slots,id=>id==0) && hero.Augments.Count==0,
                        "practice refuses funded purchases and picks at the host");
                }
                lobby.ReturnToLobby();
                lobby.SetMode("aram");lobby.Pick("pickle");lobby.Ready(true);
                for(int i=0;i<240;i++)lobby.Tick(.0167f);
                Regression(lobby);
                foreach(bool full in new[]{false,true})
                for(int mode=0;mode<4;mode++)
                {
                    int wins=0,losses=0,casts=0,miss=0,land=0,locked=0,total=0;
                    for(int seed=0;seed<120;seed++)
                    using(var sim=new SharedBattle(lobby))
                    {
                        var s=sim.Me;var c=sim.Players[1];
                        Draft(s,10000+seed);Draft(c,20000+seed);
                        sim.combatants.AddRange(sim.Players);
                        if(seed%2!=0)sim.Players.Reverse();
                        s.X=c.X=0;s.Z=0;c.Z=2+(seed/2%9)*.5f;
                        for(int i=0;i<60*40 && s.Hp>0 && c.Hp>0;i++)
                        {
                            total++;sim.time+=Dt;sim.ticks++;
                            float delta=c.Z-s.Z,d=Math.Abs(delta);
                            int key=0;
                            if(mode==2 && i==0 || mode==3 && s.Hp<s.MaxHp*.6f && s.Cd[4]<=0 && !s.Protected && s.Life==0 && s.Stage==0)key=4;
                            else if(s.Life>0 && i%16==0)key=s.Cd[1]<=0?1:s.Cd[2]<=0?2:s.Cd[3]<=0?3:0;
                            else if(mode==3 && s.Life==0 && s.Cd[3]<=0 && d<4)key=3;
                            else if(mode>0 && !s.Protected && s.Life==0 && d<5 && i%(14+seed/18)==seed%13 && s.Cd[1]<=0)key=1;
                            s.Controls(0,d>2.6f?Math.Sign(delta):0,delta<0?180:0,s.SwordKit==null || !s.SwordKit.Charging || s.SwordKit.ChargeAge<Champions.Broccosloan.PickleCombat.BotHoldTicks,false,false,key,d,s.Cd[0]<=0);
                            if(full)
                            {
                                int k=d>8?0:c.Cd[1]<=0?1:c.Cd[2]<=0?2:c.Cd[3]<=0?3:c.Cd[4]<=0?4:0;
                                c.Controls(0,d>3?-Math.Sign(delta):0,delta<0?0:180,d<5,false,false,k,d,false);
                            }
                            else sim.Bot(c);
                            int prior=s.Cast, hits=s.Hits;
                            if(s.Stun>0)locked++;
                            foreach(var p in sim.Players)
                            {
                                if(p.Hp<=0)break;
                                sim.Simulate(p);sim.BoundLane(p);p.Bind.Advance();
                            }
                            if(seed==0 && !full && mode>0 && i%60==0 && Environment.GetEnvironmentVariable("DUEL_TRACE")=="1")
                                Console.WriteLine("{0} Sloan {1:F0} Crick {2:F0} +{3:F0} hits {4} d {5:F1} action {6}",i,s.Hp,c.Hp,c.Shield,s.Hits,d,s.SwordKit.Action);
                            if(s.Cast!=prior && s.SwordKit.Life==0 && s.Combo>=5 && s.SwordKit.Action==Champions.Broccosloan.ActionId.Blade)casts++;
                            if(s.Hits>hits && s.Combo>=5 && s.SwordKit.Action==Champions.Broccosloan.ActionId.Blade && s.SwordKit.BladeAge==Champions.Broccosloan.PickleCombat.Contact(s.Combo))land++;
                        }
                        if(c.Hp<=0)wins++;if(s.Hp<=0)losses++;
                    }
                    Console.WriteLine("{0} {1} Sloan {2} Crick {3} Q starts {4} contacts {6} stunned {7:P1}",full?"full":"solo",new[]{"auto","Q","warden","Q+C+warden"}[mode],wins,losses,casts,miss,land,(double)locked/total);
                }
            }
        }
    }
}
