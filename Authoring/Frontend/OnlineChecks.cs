using System;
using ChudSelect.Frontend;
using System.Threading;
using Sloan=ChudSelect.Champions.Broccosloan.PickleCombat;
static partial class OnlineChecks
{
    static void Check(bool ok,string name) { if(!ok) throw new Exception(name); Console.WriteLine("PASS "+name); }
    static PartySession host=new PartySession(true),guest=new PartySession(true);
    static SharedBattle a,b;
    static void RetryHunt()
    {
        int previous=guest.Revision;
        Check(!b.RetryHunt() && a.RetryHunt() && !a.RetryHunt(),"only host retries once");
        Pump(24);
        Check(guest.Revision!=previous && guest.Revision==host.Revision && guest.Phase==PartyPhase.Playing,
              "retry reaches guest in game");
        b.Dispose();
        a=new SharedBattle(host);b=new SharedBattle(guest);
        a.BeginProcession(true);b.BeginProcession(true);
        Pump(24);
        Check(a.Scars.Count==0 && b.Scars.Count==0,"retry clears host and guest craters");
        Check(a.Players.TrueForAll(p=>p.Venom==0 && !p.RidingTine) &&
              b.Players.TrueForAll(p=>p.Venom==0 && !p.RidingTine),"retry clears venom and riding for both peers");
        Check(b.Ready && a.Winner<0 && b.Winner<0 && a.Me.Hp==a.Me.MaxHp && b.Me.Hp==b.Me.MaxHp &&
              b.Claw.Hp==b.Claw.MaxHp && b.HuntTick>=112 && b.Me.Champion=="pickle" && a.Me.Champion=="rat",
              "retry restores both hunters and titan at the court");
    }
    static void Pump(int n,bool attack=false,int skill=0,float z=0,bool hostAttack=false,int hostSkill=0,float guestYaw=180,float hostYaw=0,float range=0,bool guard=false,bool hostGuard=false,bool guestQ=false,bool duck=false,bool hop=false,SightLine? sight=null)
    {
        for(int i=0;i<n;i++)
        {
            host.Tick(.0167f);guest.Tick(.0167f);
            if(b!=null)
            {
                b.Step(.0167f,0,z,guestYaw,attack,false,hop && i==0,i==0?skill:0,range,guard:guard,holdQ:guestQ,crouch:duck,sight:sight);
                a.Step(.0167f,0,0,hostYaw,hostAttack,false,false,i==0?hostSkill:0,guard:hostGuard);
            }
            if(i%24==0)Thread.Sleep(2);
        }
    }
    // Isolate the base kit while still using a genuine draft and network pick.
    // Bounty Hunter only changes gold, so combat fixtures measure the base kit.
    static int DraftSlot(BattlePlayer p)
    {
        for(uint seed=1;seed<=2000;seed++)
        {
            var roll=new AramAugments(seed);
            for(int i=0;i<3;i++)
                if(roll.Offer(p,1,i).Kind==AugmentKind.BountyHunter)
                {
                    using(var stream=new System.IO.MemoryStream())
                    {
                        roll.Write(new System.IO.BinaryWriter(stream));
                        stream.Position=0;
                        p.Augments.Read(new System.IO.BinaryReader(stream));
                    }
                    return i;
                }
        }
        throw new Exception("No neutral draft fixture");
    }
    static bool Bare(BattlePlayer p)=>p.Build!=null && p.Build.Gold==0 && p.Augments.Count==0 && !p.CanUndo &&
        Array.TrueForAll(p.Build.Slots,id=>id==0);
    static bool RejectsShop(SharedBattle sim)
    {
        var p=sim.Me;
        int card=p.Augments.Offer(p,1,0)?.Id??0;
        return !sim.Request(0,1) && !sim.Request(1,0,1) && !sim.Request(2,0,card) &&
            !sim.Request(3,0) && !sim.Request(4,28) && Bare(p);
    }
    static void Start(string mode,string h,string g)
    {
        host.SetMode(mode); Pump(24);
        host.Pick(h);guest.Pick(g);Pump(24);
        host.Ready(true);guest.Ready(true);Pump(240);
        Check(guest.Phase==PartyPhase.Playing && host.Phase==PartyPhase.Playing,"phase "+mode);
        a=new SharedBattle(host); b=new SharedBattle(guest);
        int hi=0,gi=0;
        if(mode!="training" && mode!="titan"){hi=DraftSlot(a.Me);gi=DraftSlot(a.Players[1]);}
        Pump(24);
        Check(b.Ready && b.Players[0].Champion==h && b.Me.Champion==g,"snapshot "+mode);
        if(mode=="titan")return;
        if(mode=="training")
        {
            Check(a.Practice && b.Practice && a.Players.TrueForAll(Bare) && b.Players.TrueForAll(Bare),"training starts with empty builds on both peers");
            return;
        }
        {
            Check(a.Me.Build!=null && b.Me.Build!=null,"both heroes have builds");
            float hostZ=a.Me.BaseZ,guestZ=a.Players[1].BaseZ;
            var hostCard=a.Me.Augments.Offer(a.Me,1,hi);
            var guestCard=b.Me.Augments.Offer(b.Me,1,gi);
            Check(guestCard!=null && hostCard!=null && b.Me.Augments.Offer(b.Me,1,3)==null,"opening trio available");
            b.Request(2,2,0);
            Pump(12,true,2,-1,true,1);
            Check(b.Me.Z==guestZ && a.Me.Z==hostZ && a.Me.Cast==0 && b.Me.Cast==0,"opening draft gates movement and casts");
            Check(a.Request(2,hi,hostCard.Id),"opening host pick");
            Pump(6,false,0,-1);
            Check(b.Me.Z==guestZ && b.Me.Augments.Count==0,"guest remains gated after host pick");
            b.Request(2,gi,guestCard.Id);
            Pump(12);
            Check(b.Me.Augments.Count==1 && b.Me.Augments.Owned(0)==guestCard && b.Me.Augments.Offer(b.Me,1,0)==null,"opening guest pick replicated");
        }
    }
    static void End(){a.Dispose();b.Dispose();a=null;b=null;host.ReturnToLobby();Pump(16);}
    static void HunterState(PartySession[] party,SharedBattle[] sim)
    {
        // Send a real frame without advancing the motor. Otherwise it would
        // dismount the test riders before the synthetic state hits the wire.
        var frame=typeof(SharedBattle).GetMethod("Frame",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        var game=sim[0];
        for(int pass=0;pass<2;pass++)
        {
            for(int i=0;i<game.Players.Count;i++)
            {
                var player=game.Players[i];
                if(player.Build==null)continue;
                player.Venom=(i+1+pass)&3;
                player.RidingTine=((i+pass)&1)==0;
            }
            for(int i=0;i<game.Brood.Length;i++)game.Brood[i].Flash=((i*3+pass)%19)*.01f;
            for(int n=0;n<12;n++)
            {
                if(n%3==0)frame.Invoke(game,null);
                foreach(var peer in party)peer.Tick(.0167f);
                Thread.Sleep(2);
            }
            for(int guestIndex=1;guestIndex<sim.Length;guestIndex++)
            {
                var replica=sim[guestIndex];
                foreach(var player in game.Players)
                {
                    if(player.Build==null)continue;
                    var other=replica.Players.Find(p=>p.Id==player.Id);
                    if(other==null || other.Venom!=player.Venom || other.RidingTine!=player.RidingTine)
                        throw new Exception($"guest {guestIndex} mixed up hunter {player.Id} on pass {pass}");
                }
                for(int i=0;i<game.Brood.Length;i++)
                    if(Math.Abs(game.Brood[i].Flash-replica.Brood[i].Flash)>.001f)
                        throw new Exception($"guest {guestIndex} lost brood flash {i} on pass {pass}");
            }
        }
        Check(true,"five hunters replicate distinct venom and riding without corrupting brood flashes");
    }
    static void FullRoom(string mode)
    {
        var party=new PartySession[5];
        var sim=new SharedBattle[5];
        for(int i=0;i<5;i++) party[i]=new PartySession(true);
        party[0].Host("Host");
        for(int i=1;i<5;i++) party[i].Join("Player"+i,party[0].Code);
        for(int frame=0;frame<500+(mode=="titan"?SharedBattle.Prelude:0);frame++)
        {
            if(frame%16==0) Thread.Sleep(3);
            foreach(var p in party) p.Tick(.0167f);
            if(frame==80) party[0].SetMode(mode);
            if(frame==130) foreach(var p in party) p.Ready(true);
            if(frame==340)
            {
                for(int i=0;i<5;i++) sim[i]=new SharedBattle(party[i]);
                party[1].SendBattle("AA==");
                party[1].SendBattle("invalid#");
                party[2].SendBattle(Convert.ToBase64String(new byte[64]));
            }
            if(frame==365 && mode!="titan")
                foreach(var game in sim)
                {
                    var card=game.Me.Augments.Offer(game.Me,1,0);
                    game.Request(2,0,card.Id);
                }
            if(frame>=340) foreach(var b in sim) b.Step(.0167f,0,0,0,false,false,false,0);
        }
        if(mode=="aram")
        {
            Check(sim[4].Players.Count==6 && sim[4].Ready && sim[4].Players[5].Bot,"full ARAM group and balancing AI");
            Check(sim[4].Units[6].Z> -78 && sim[4].Units[6].Champion=="chuddle" && sim[4].Units[7].Champion=="knight","six actor wave snapshot");
        }
        else if(mode=="titan")Check(sim[4].Ready && sim[4].Titan && sim[4].HuntTick>100 && sim[4].Claw.MaxHp==9600,"five hunters share titan clock and armour");
        Check(sim[0].Players.TrueForAll(p=>p.Id==0 || p.Damage==0),"malformed inputs ignored");
        if(mode=="titan")
        {
            HunterState(party,sim);
            var game=sim[0];
            var last=game.Players.Find(p=>p.Id==sim[4].Me.Id);
            foreach(var player in game.Players)
                if(player.Build!=null && player!=last){player.Hp=0;player.Respawn=30;}
            Check(last.Hp>0 && game.Winner<0,"one hunter remains");
            party[4].Leave();
            for(int i=0;i<90 && game.Winner<0;i++)
            {
                for(int j=0;j<4;j++)party[j].Tick(.0167f);
                game.Step(.0167f,0,0,0,false,false,false,0);
                Thread.Sleep(1);
            }
            Check(game.Players.Count==5 && game.Winner==1,"last living hunter departure ends hunt");
        }
        for(int i=0;i<5;i++) { sim[i].Dispose();party[i].Dispose(); }
    }
    static void RescueChecks()
    {
        Start("titan","rat","pickle");
        var ally=a.Players[1];
        ally.X=-8;ally.Z=4;
        Pump(32);
        Check(ally.Hp>0 && b.Me.Hp>0,"guest survives walking into hollow");
        a.DownHunter(ally);Pump(8);
        Check(ally.Hp==0 && b.Me.Hp==0 && b.Winner<0,"guest downed in hollow");
        Pump(300);
        Check(ally.Hp==0 && b.Me.Hp==0 && a.Winner<0,"no timed respawn in co-op");
        a.Me.X=ally.X;a.Me.Z=ally.Z-1;
        Pump(48);
        Check(ally.Respawn>.6f && b.Me.Respawn>.55f && ally.Hp==0,"nearby ally builds replicated rescue progress");
        a.Me.X=0;Pump(36);
        Check(ally.Respawn==0 && b.Me.Respawn==0,"leaving rescue decays progress");
        // The rescue fixture is in the scouts' path. Verify the real
        // approach on both peers before isolating uninterrupted revival.
        Check(Array.Exists(a.Brood,q=>q.Hp>0 && q.Born==SharedBattle.ScoutTick) &&
              Array.Exists(b.Brood,q=>q.Hp>0 && q.Born==SharedBattle.ScoutTick),"advance scouts replicated");
        foreach(var scout in a.Brood)scout.Hp=0;
        a.Me.X=ally.X;Pump(128);
        Check(ally.Hp>0 && ally.Hp<ally.MaxHp && b.Me.Hp>0 && ally.Deaths==1 && ally.Respawn==0,"friend rescued in place");
        End();
        Start("titan","rat","pickle");
        a.Me.X=8;a.Me.Z=-6;Pump(28);
        Check(a.Me.Hp>0,"host survives hollow");
        a.DownHunter(a.Me);Pump(8);
        Check(a.Me.Hp==0 && b.Players[0].Hp==0 && a.Winner<0,"host can be downed too");
        a.Players[1].X=a.Me.X;a.Players[1].Z=a.Me.Z+1;Pump(132);
        Check(a.Me.Hp>0 && b.Players[0].Hp>0,"guest can rescue host");
        End();
    }
    static void Main()
    {
        string coverage=ChudSelect.Editor.GameCoverage.Run();
        Console.Write(coverage);
        Check(!coverage.Contains("FAIL "),"all registered game rules");
        host.HostSolo("Me");
        Check(host.Code=="" && host.Connected,"offline solo");
        host.SetMode("training");host.Pick("pickle");host.Ready(true);Pump(240);
        using(var training=new SharedBattle(host))
        {
            var hero=training.Me;
            var target=training.Players[1];
            Check(training.Players.Count==2 && hero.Build!=null && target.Id==-100 && target.Champion=="dummy" && target.Build==null,"offline training reuses the hero build and an unarmed practice target");
            Check(RejectsShop(training),"solo training rejects shop and augment actions");
            for(int i=0;i<8;i++)training.Step(1f/60,0,1,0,false,false,false,0);
            Check(hero.Z>hero.BaseZ && hero.Cast==0 && Bare(hero),"practice permits movement immediately without a draft");
            target.Z=hero.Z+3;
            for(int i=0;i<Sloan.Contact(5)+2;i++)training.Step(1f/60,0,0,0,false,false,false,i==0?1:0);
            Check(hero.Combo==5 && hero.Hits==1 && target.Hp==target.MaxHp-175 && target.AirTicks>0 && target.Cast==0,"Upheaval launches practice target without granting it actions");
        }
        using(var strafe=new SharedBattle(host))
        {
            for(int i=0;i<12;i++)strafe.Step(1f/60,1,0,154,false,false,false,0,guard:true);
            Check(strafe.Me.X>0 && strafe.Me.RollX==1 && strafe.Me.RollZ==0 && strafe.Me.Evading,"Sloan rolls along movement despite conflicting aim");
        }
        using(var stamina=new SharedBattle(host))
        {
            var hero=stamina.Me;
            Action<int,bool> hold=(count,pressed)=>{
                for(int i=0;i<count;i++)stamina.Step(1f/60,0,0,0,false,false,false,0,guard:pressed);
            };
            float start=hero.Z;
            stamina.Step(1f/60,0,0,0,true,false,true,1,guard:true);
            Check(hero.Cast==0 && hero.Y==0 && hero.RollTicks==32 && hero.RollCooldown==60,"roll takes priority over jump, attack and cast");
            hold(18,true);
            Check(hero.Evading && hero.Protected,"19th tick still evades");
            hold(1,true);
            Check(!hero.Evading && !hero.Protected && hero.RollTicks>0,"recovery is vulnerable");
            hold(6,true);
            Check(Math.Abs(hero.Z-start-6.3f)<.001f,"forward roll travels 6.3m in 26 ticks");
            hold(45,true);
            Check(hero.RollCooldown==0 && hero.RollTicks==0 && Math.Abs(hero.Z-start-6.3f)<.001f,"held F never repeats");
            stamina.Step(1f/60,0,0,0,false,false,false,1);
            hold(5,true);
            Check(hero.Cast>0 && hero.RollTicks>0 && hero.SwordKit.Action==ChudSelect.Champions.Broccosloan.ActionId.Idle,"F cancels Upheaval anticipation");
            hold(50,false);
            Check(hero.Hits==0 && hero.Cd[1]>0,"cancelled Upheaval cannot hit later or refund its cooldown");
        }
        using(var blade=new SharedBattle(host))
        {
            blade.Step(1f/60,0,0,0,true,false,false,0);
            for(int i=0;i<8;i++)blade.Step(1f/60,0,0,0,false,false,false,0);
            blade.Step(1f/60,0,0,112,false,false,false,0,guard:true);
            Check(blade.Me.Evading && Math.Abs(blade.Me.Yaw-112)<.001f && blade.Me.SwordKit.Wind==0,"Sloan auto cancels into aimed roll");
        }
        using(var drill=new SharedBattle(host))
        {
            for(int index=1;index<=3;index++)
            {
                drill.NextDrill();
                var hero=drill.Me;
                var foe=drill.Players[1];
                var ally=new BattlePlayer{Team=foe.Team,Hp=1};
                int firstAlert=0;
                for(int i=1;i<=90;i++)
                {
                    drill.Step(1f/60,0,0,0,false,false,false,0,guard:i==SharedBattle.ContactTick);
                    if(foe.WarnGuard(hero) && firstAlert==0)firstAlert=i;
                    if(foe.WarnGuard(foe) || foe.WarnGuard(ally))throw new Exception("friendly glint");
                }
                Check(firstAlert==(index==1?66:index==2?68:64) && !foe.WarnGuard(hero),
                    "enemy alert starts on cast or Q release and ends at contact "+index);
                drill.Step(1f/60,0,0,0,false,false,false,0);
                Check(hero.Evading && hero.Hp==hero.MaxHp && !foe.Protected && drill.DrillResult=="DODGED",
                    "contact roll avoids drill without locking attacker "+index+" "+hero.Evading+" "+hero.Hp+" "+foe.Protected+" "+drill.DrillResult);
                for(int i=SharedBattle.ContactTick+2;i<=SharedBattle.DrillDuration;i++)
                    drill.Step(1f/60,0,0,0,false,false,false,0);
                for(int i=1;i<=SharedBattle.DrillDuration;i++)
                    drill.Step(1f/60,0,0,0,false,false,false,0);
                Check(hero.Hp<hero.MaxHp && drill.DrillResult=="HIT","no roll fails drill "+index);
                for(int i=1;i<=SharedBattle.ContactTick+1;i++)drill.Step(1f/60,i>30?1:0,0,0,false,false,false,0);
                Check(drill.DrillResult=="DODGED","move clear of drill "+index);
            }
            drill.NextDrill();
            Check(drill.Players[1].Champion=="dummy","restore dummy");
        }
        using(var continuity=new SharedBattle(host))
        {
            var hero=continuity.Me;
            hero.X=7;hero.Z=19;hero.Yaw=hero.InputYaw=155;
            for(int d=1;d<=3;d++)
            {
                continuity.NextDrill();
                var rival=continuity.Players[1];
                Check(hero.X==7 && hero.Z==19 && hero.Yaw==155 && rival.X==7 && rival.Z<19 &&
                    rival.Yaw==0,"switch drill in place near boundary "+d);
                bool steady=true;
                for(int tick=1;tick<=SharedBattle.DrillDuration+1;tick++)
                {
                    continuity.Step(1f/60,0,0,155,false,false,false,0,guard:tick==SharedBattle.ContactTick);
                    if(tick<SharedBattle.ContactTick)steady&=hero.X==7 && hero.Z==19 && hero.Y==0;
                    if(tick==SharedBattle.ContactTick+1)
                        Check(continuity.DrillResult=="DODGED","roll evades reversed drill "+d);
                }
                Check(steady && hero.RollTicks==0,"no drift before roll and recovery by automatic reset "+d);
                hero.X=7;hero.Z=19;hero.Yaw=hero.InputYaw=155;
            }
            continuity.ToggleGauntlet();
            for(int i=1;i<=SharedBattle.DrillDuration;i++)
                continuity.Step(1f/60,0,0,155,false,false,i==SharedBattle.DrillDuration-5,0);
            float height=hero.Y;
            continuity.Step(1f/60,0,0,155,false,false,false,0);
            Check(height>0 && hero.Y>height && hero.X==7 && hero.Z==19,"jump continues across mixed round transition");
        }
        using(var mixed=new SharedBattle(host))
        {
            mixed.NextDrill();
            mixed.ToggleGauntlet();
            Check(mixed.Gauntlet && mixed.Drill==1 && mixed.Attempts==0,"gauntlet starts from fixed drill");
            string prior=null;
            int wins=0;
            for(int round=0;round<10;round++)
            {
                int cooldown=mixed.Me.RollCooldown;
                mixed.Step(1f/60,0,0,0,false,false,false,0);
                var enemy=mixed.Players[1];
                Check(mixed.ContactAt>=70 && mixed.ContactAt<=126 && enemy.Champion!=prior &&
                    enemy.Id==-100-mixed.Drill,"varied opponent and legal timing round "+round);
                prior=enemy.Champion;
                if(round>0)Check(mixed.Me.RollCooldown==Math.Max(0,cooldown-1),"roll recovery crosses round boundary");
                int contact=mixed.ContactAt;
                for(int i=2;i<=SharedBattle.DrillDuration;i++)
                {
                    bool guard=round%3==0 && i>=contact-10 || round%3==2 && i>260;
                    float move=round%3==1 && i<65?(round%2==1?1:-1):0;
                    mixed.Step(1f/60,move,0,0,false,false,false,0,guard:guard);
                }
                if(round%3!=2)wins++;
                Check(mixed.Attempts==round+1 && mixed.Defences==wins && mixed.ContactAt==contact &&
                    mixed.DrillResult==(round%3!=2?"DODGED":"HIT"),"one gauntlet result per round "+round);
            }
            mixed.NextDrill();
            Check(!mixed.Gauntlet && mixed.Drill==0 && mixed.Players[1].Champion=="dummy","F8 exits mixed practice");
            mixed.ToggleGauntlet();
            mixed.ToggleGauntlet();
            Check(!mixed.Gauntlet && mixed.Drill==0 && mixed.Attempts==0 && mixed.ContactAt==90,"F9 exits and clears score");
        }
        host.ReturnToLobby();
        host.SetMode("aram");host.Pick("pickle");host.Ready(true);Pump(240);
        using(var solo=new SharedBattle(host))
        {
            Check(solo.Players[1].Bot,"offline opponent");
            for(int i=0;i<60*360 && solo.Winner<0;i++)
                solo.Step(1f/60,0,0,0,false,false,false,0);
            Check(solo.Winner==1,"AI can finish uncontested siege");
        }
        host.ReturnToLobby();
        host.Host("Player");guest.Join("Two",host.Code);
        Pump(50);
        guest.Rename("Guest");host.Rename("Host");
        Pump(50);
        Check(host.Members[1].Name=="Guest" && guest.Members[0].Name=="Host","rename");
        Start("training","rat","pickle");
        a.Players[1].Z=a.Me.Z+2.4f;
        // Turn after pressing Q but before the next simulation tick.
        a.Step(0,0,0,0,false,false,false,1);
        Pump(1,hostYaw:135);
        Check(!a.Me.ChompWindup && !a.Me.WarnGuard(a.Players[1]) && a.Players[1].Hp<a.Players[1].MaxHp &&
            a.Me.ChompContact==1 && a.Me.Hits==1,"host Chomp hits on the accepted tick without a windup");
        Pump(7,hostGuard:true,hostYaw:135);
        Check(a.Me.Evading && b.Players[0].Evading && b.Me.Hp<b.Me.MaxHp && a.Me.Cd[1]>0 && a.Me.Hits==1 &&
            b.Players[0].Skill==0 && b.Players[0].Hits==1,"roll interrupts recovery and preserves exactly one hit");
        End();
        Start("training","rat","pickle");
        a.Players[1].Z=a.Me.Z+2.4f;
        Pump(1,hostSkill:1,hostYaw:135);
        Pump(27,hostYaw:0);
        Check(b.Me.Hp==b.Me.MaxHp && a.Me.ChompContact==0 && b.Players[0].ChompContact==0,
            "turning into range after Q cannot convert a miss");
        End();
        Start("training","pickle","rat");
        a.Players[1].Z=a.Me.Z+2.4f;
        Pump(5,skill:1,guestYaw:180);
        Pump(3,guestYaw:0);
        Check(a.Me.Hp<a.Me.MaxHp && a.Players[1].ChompContact==1 && b.Me.ChompContact==1,
            "guest Chomp uses the heading at cast and receives host confirmation");
        End();
        Start("training","rat","pickle");
        a.Players[1].Z=a.Me.Z+2.4f;
        Pump(5,guard:true);
        Check(a.Players[1].Evading,"guest is rolling before Q lands");
        Pump(7,guard:true,hostSkill:1);
        Check(!b.Players[0].ChompWindup && b.Players[0].Skill==1 && a.Me.ChompContact==0 &&
            !a.Me.Protected && b.Me.Hp==b.Me.MaxHp,"guest evades instant bite without freezing host");
        Check(a.Players[1].Evading && b.Me.Evading && b.Me.RollZ<-.99f && b.Me.RollCooldown>0,"guest roll direction and recovery replicate");
        Pump(26,guard:true);
        Check(!a.Players[1].Protected && !b.Me.Protected && b.Me.RollCooldown>0,"roll ends before cooldown");
        Pump(80,guard:true);
        Check(a.Players[1].RollTicks==0 && b.Me.RollTicks==0,"guest held key cannot repeat");
        Pump(6);
        Pump(12,guard:true);
        Check(a.Players[1].Evading && b.Me.Evading,"guest can roll again after release");
        for(int i=0;i<26;i++)a.Step(1f/60,0,0,0,false,false,false,0);
        Check(a.Players[1].RollTicks==0,"lost input cannot leave a remote roll active");
        End();
        Start("training","rat","burger");
        Pump(79,hostSkill:3);
        Check(a.Me.Rat.N.Drag>0 && b.Players[0].Rat.N.Drag>0 && a.Me.Buff==0,"Daniel lights before gaining a buff");
        Pump(6,hostSkill:3);
        Check(a.Me.Rat.N.Perfect && b.Players[0].Rat.N.Pack==19 && b.Players[0].Rat.N.Exhale>0,"timed C confirms and replicates smoke and pack");
        Pump(9,hostSkill:2);
        Check(a.Me.Rat.Plunge>0 && b.Players[0].Rat.Plunge>0 && a.Me.Y>0,"Daniel dives instead of teleporting");
        Pump(24);
        Check(a.Me.Rat.Dig>0 || a.Me.Rat.Erupt>0,"dive lands");
        if(a.Me.Rat.Dig>0)Pump(2,hostSkill:2);
        Pump(119,hostSkill:4);
        Check(a.Me.Rat.N.Channel>0 && b.Players[0].Rat.N.Channel>0 && a.Me.Rat.N.Rush==0 && a.Me.Cd[2]>0,"R waits for the inhale");
        Pump(7);
        Check(a.Me.Rat.N.Rush>9 && b.Players[0].Rat.N.Rush>9 && a.Me.Cd[2]==0,"R grants ten seconds and refreshes dive");
        Pump(603);
        Check(a.Me.Buff==0 && b.Players[0].Rat.N.Rush==0,"Rush expires on both peers");
        End();
        Start("training","rat","burger");
        Pump(6);
        var diner=a.Players[1];
        var meal=diner.Burgers[0].Value;
        Check(b.Me.Burgers[0].HasValue && Math.Abs(b.Me.Burgers[0].Value.X-meal.X)<.04,"guest sees own burger");
        diner.X=meal.X;diner.Z=meal.Y;
        Pump(8);
        Check(diner.Fat==65 && b.Me.Fat==65 && !b.Me.Burgers[0].HasValue && b.Me.Meals==1,"host owns burger pickup");
        diner.X=a.Me.X;diner.Z=a.Me.Z+1;
        float fed=diner.Hp;
        Pump(5,hostAttack:true);
        Check(diner.Fat<65 && diner.Fat>0 && diner.Hp==fed && b.Me.Fat==Math.Ceiling(diner.Fat),"fat absorbs before health");
        Pump(24,hostAttack:true);
        Check(diner.Fat==0 && diner.Hp<fed && b.Me.Fat==0,"damage overflows into HP");
        End();
        Start("training","rat","burger");
        Check(a.Players[1].Fat==0 && b.Me.Fat==0,"new battle clears fat");
        var gunner=a.Players[1];
        gunner.Fat=gunner.MaxHp;gunner.Meals=47;
        Pump(5,true,1,guestQ:true,sight:new SightLine(0,0,1.35f,true));
        Check(b.Me.InFlight && gunner.InFlight && gunner.Spewing && b.Me.Spewing && a.Me.Hp==a.Me.MaxHp,"guest missile and spew in flight");
        Pump(7,true,guestQ:true,sight:new SightLine(0,0,1.35f,true));
        Check(b.Me.Missile && gunner.Missile && b.Me.Cd[0]>2 && a.Me.Hp<1200,"guest scoped fire");
        Check(b.Me.Fat==gunner.Fat && gunner.Fat==gunner.MaxHp-26 && b.Me.Meals==47,"two payments and meal sequence");
        Pump(145);
        Pump(8,skill:2);Pump(12);Pump(28,true);
        Check(b.Me.BlueBolt && gunner.BlueBolt && b.Me.Combo==3,"guest third bolt");
        End();
        Start("training","rat","burger");
        Pump(9,skill:2);
        Pump(12,skill:3);
        Check(b.Me.ChudTicks>1080 && b.Me.BellTicks>155 && a.Players[1].BellTicks>155 &&
            Math.Abs(b.Me.BellPoint.Y-a.Players[1].BellPoint.Y)<.02,"guest Chud and bell lock");
        float safe=a.Me.Hp;
        a.Me.X+=7;
        Pump(42);
        Check(a.Me.Hp==safe && b.Me.BellTicks<139,"escaping a locked bell avoids damage");
        End();
        Start("training","rat","burger");
        Pump(6,skill:4);
        Pump(22,attack:true);
        Check(b.Me.GlideTicks>380 && a.Players[1].GlideTicks>380 && a.Players[1].Combo>=5 &&
            b.Me.Cd[4]>22 && b.Me.Damage>0,"guest Spaceglider and host piercing fire");
        Pump(9,duck:true);
        Check(b.Me.Crouching && a.Players[1].Crouching && b.Me.Combo==a.Players[1].Combo%6,"Ben crouch and drum replicated");
        End();
        Start("training","rat","burger");
        Check(b.Me.GlideTicks==0 && b.Me.Combo==0 && a.Players[1].GlideTicks==0,"new game clears Spaceglider");
        Check(RejectsShop(a) && RejectsShop(b),"host and guest reject trading and picks in training");
        // Send well-formed requests directly to exercise the host's own mode check.
        int cardId=a.Players[1].Augments.Offer(a.Players[1],1,0)?.Id??0;
        guest.SendBattle(Convert.ToBase64String(new byte[]{3,0,1,0,0}));
        guest.SendBattle(Convert.ToBase64String(new byte[]{3,4,23,0,0}));
        guest.SendBattle(Convert.ToBase64String(new byte[]{3,2,0,(byte)cardId,(byte)(cardId>>8)}));
        Pump(12);
        Check(a.Players.TrueForAll(Bare) && b.Players.TrueForAll(Bare),
            "training host ignores direct guest purchase and draft packets");
        Pump(55,true);
        Check(a.Me.Hp<1670 && b.Me.Damage>0 && b.Players[0].Hp<1670,"remote shot and replicated damage");
        Pump(26);
        float miss=a.Me.Hp;
        int fired=b.Me.Cast;
        Pump(8,true,sight:new SightLine(42,0,1.35f));
        Check(b.Me.Cast>fired && a.Me.Hp>=miss && Math.Abs(b.Me.ShotHeight)<.02,$"guest ground miss and endpoint ({b.Me.Cast}/{fired}, hp {a.Me.Hp}/{miss}, y {b.Me.ShotHeight})");
        float beforeBokeZ=a.Players[1].Z;
        a.Players[1].Z=a.Me.Z+6;
        a.Players[1].Fat=65;
        Pump(12,false,1,guestQ:true);
        Check(b.Me.Spewing && b.Me.Fat<65 && a.Me.Slow>0,"burger Q channel, cost and slow");
        Pump(8);
        Check(!b.Me.Spewing && b.Me.Fat>0,"guest release preserves remainder");
        a.Players[1].Z=beforeBokeZ;
        Pump(70,false,0,-1);
        Pump(30,true,0,0,true);
        Check(b.Me.Z<0 && a.Me.Hits>0,"movement and slash");
        Pump(28,false,0,0,false,1);
        Check(b.Players[0].Cd[1]>0 && a.Me.Hits>=2,"chomp");
        Pump(620,true);
        Check(a.Me.Deaths>0 && b.Me.Kills>0,"kills");
        Pump(240);
        Check(a.Me.Hp>0 && b.Players[0].Hp>0,"respawn");
        Check(a.Players.TrueForAll(Bare) && b.Players.TrueForAll(Bare),"training builds stay empty after combat and respawn");
        End();
        Start("training","crab","kaiser");
        Pump(13,attack:true);
        Check(a.Players[1].WarnGuard(a.Me) && !b.Me.WarnGuard(b.Me),"host alone sees guest mace warning");
        Pump(7,guard:true);
        Check(a.Players[1].RollTicks>0 && b.Me.RollTicks>0 && b.Me.MaceFrame<0 && !a.Players[1].WarnGuard(a.Me),"guest roll aborts mace and clears telegraph");
        Pump(65);
        Check(b.Me.Hits==0,"interrupted cut never lands");
        Pump(70,skill:1,guestQ:true);
        Check(b.Me.Charging && !a.Players[1].WarnGuard(a.Me),"held Q does not announce a false release");
        Pump(6,guard:true,guestQ:true);
        Check(b.Me.RollTicks>0 && b.Me.MaceFrame<0 && b.Me.Cd[1]>0,"charged Q converts to roll without refund");
        End();
        Start("training","crab","kaiser");
        Pump(20,duck:true,z:1);
        Check(b.Me.Crouching && a.Players[1].Crouching && b.Me.RollTicks==0,"guest crouch independent of F");
        Pump(8);
        Check(!b.Me.Crouching && !a.Players[1].Crouching,"crouch release replicated");
        a.Me.Z=a.Players[1].Z-2.4f;
        Pump(17,attack:true);
        Pump(9,guard:true);
        Check(a.Players[1].Hits==0 && a.Players[1].MaceFrame<0 && b.Me.Evading,"guest F interrupts the downswing before contact");
        End();
        Start("training","crab","kaiser");
        a.Me.X=a.Players[1].X=0;a.Me.Z=-3;a.Players[1].Z=1;
        Pump(20,attack:true,z:-1);
        float windZ=a.Players[1].Z;
        Pump(20,z:-1);
        float followZ=a.Players[1].Z;
        Pump(19,z:1);
        Check(windZ<.2f && followZ<windZ-1 && a.Players[1].Z>followZ+.9f && b.Me.Hits==1,"auto walks through windup, contact and recovery");
        Pump(36);
        a.Players[1].Z=1;
        Pump(100,skill:1,z:-.5f,guestQ:true);
        Check(a.Players[1].Charging && b.Me.MaceFrame==39 && b.Me.Hits==1 && b.Me.Z<.6f,"guest holds Q and walks");
        float place=a.Players[1].Z;
        Pump(36);
        Check(Math.Abs(a.Players[1].Z-place)<.08 && b.Me.Damage==279 && b.Me.MogPercent==52,"guest releases Q at base damage "+place+" to "+a.Players[1].Z+" damage "+b.Me.Damage+" mog "+b.Me.MogPercent);
        Pump(15,z:1);
        Check(a.Players[1].Z>place+.5f && a.Players[1].MaceFrame>126,"moving pulls Q out early");
        Pump(100);a.Players[1].MogTicks=SharedBattle.MogMax;
        Pump(70,skill:2);
        Check(b.Me.Sipping && b.Me.Shield==400 && !b.Me.Divine && b.Me.MogTicks==0,"E drinks at full meter and never triggers C");
        Pump(140);a.Players[1].MogTicks=SharedBattle.MogMax;
        Pump(12,skill:4);
        Check(!b.Me.Divine && b.Me.Cd[4]==0 && b.Me.CanFlex,"R cannot consume a full meter");
        Pump(32,skill:3);
        Check(b.Me.Divine && a.Players[1].FlexTicks>0,"only C enters stance at full meter");
        End();
        Start("training","kaiser","crab");
        a.Players[1].Z=a.Me.Z+2.4f;
        Pump(1,hostAttack:true);
        Pump(21,hostYaw:180);
        Check(a.Me.Hits==0 && a.Me.Yaw==0 && b.Players[0].MaceSwing==1 && b.Players[0].MaceWindup,"first mace swing locks direction without early damage");
        Pump(1,hostYaw:180);
        Check(a.Me.Hits==1 && a.Me.MaceFrame==32 && a.Me.Damage==134,"first mace contact tick 22 pose 32");
        Pump(15);
        a.Step(0,0,0,0,false,false,false,0,click:true);
        Pump(33);
        Check(a.Me.Hits==2 && a.Me.Cast==2 && b.Players[0].MaceSwing==2,"late single click queues second swing exactly once");
        Pump(46,hostAttack:true);
        Check(a.Me.Hits==3 && a.Me.Cast==3 && a.Me.Damage>=300 && b.Players[0].SecondPair && b.Players[0].MaceSwing==1 && !b.Me.Airborne,"third is a horizontal left");
        Pump(46,hostAttack:true);
        Check(a.Me.Hits==4 && a.Me.Cast==4 && a.Me.Damage>400 && b.Players[0].SecondPair && b.Players[0].MaceSwing==2,"fourth is a horizontal right");
        Check(a.Me.MogPercent>80 && a.Me.MogPercent<88 && b.Players[0].AuraStacks==3 && b.Players[0].AuraTicks>0,"third hit enables draining aura on both peers without recursive hits");
        Pump(45);
        Pump(3,hostSkill:3);
        Check(!a.Me.Divine && a.Me.Cast==4,"partial Mog cannot transform");
        float previousZ=a.Players[1].Z;
        Pump(54,hostSkill:2);
        Check(a.Me.Shield>0 && a.Players[1].Z>previousZ && b.Players[0].Sipping,"shield and outward push");
        Check(a.Me.MogTicks==0 && b.Players[0].AuraTicks==0,"sip spends meter and stops aura");
        Pump(28,hostAttack:true);
        Check(a.Me.Hits==5 && !b.Players[0].Sipping && b.Players[0].MaceSwing==1 && a.Me.Shield>260,"attack interrupts drink and retains scaled shield");
        Pump(40,hostAttack:true);
        Check(a.Me.Hits==6 && a.Me.MogPercent==44,"accelerated follow-up during E");
        Pump(78);
        a.Me.MogTicks=SharedBattle.MogMax;
        Pump(8,hostAttack:true);
        Pump(6,hostSkill:3);
        Check(a.Me.Divine && b.Players[0].Divine && b.Players[0].FlexTicks>0,"stance replicated");
        Check((a.Me.MaceFrame==23 || a.Me.MaceFrame==24) && a.Me.DivineStrike,"C preserves swing in progress "+a.Me.MaceFrame+" "+a.Me.DivineStrike);int oldDamage=(int)a.Me.Damage;
        Pump(30,hostAttack:true);
        Check(a.Me.Damage-oldDamage==194 && a.Me.FlexTicks>0,"empowered 176 hit plus 18 aura during C, observed "+(a.Me.Damage-oldDamage));
        Check(b.Players[0].FlexTicks>255 && b.Players[0].Divine,"guest retains ninth bit of portrait clock");
        Pump(340);
        Check(a.Me.CanArmed && b.Players[0].CanArmed && a.Me.CanHits==0,"drop finishes without spending can on early hits");
        a.Players[1].Z=a.Me.Z+12;
        Pump(75,hostAttack:true);
        Check(a.Me.CanHits==0,"empty swing keeps all can hits");
        Pump(76);
        a.Players[1].Z=a.Me.Z+2;
        a.Players[1].Hp=a.Players[1].MaxHp; // isolate can replication from prior combo damage
        for(int n=1;n<=3;n++)
        {
            Pump(26,hostAttack:true);
            Check(a.Me.CanHits==n && b.Players[0].CanHits==n && b.Players[0].CanAge<8,"can stage replicated "+n+" actual "+a.Me.CanHits+" / "+b.Players[0].CanHits+" age "+b.Players[0].CanAge+" frame "+a.Me.MaceFrame+" hp "+a.Players[1].Hp+" mog "+a.Me.MogTicks+" hits "+a.Me.Hits);
            Pump(36);
        }
        Check(!a.Me.CanArmed && a.Me.Divine,"third can strike restores ordinary Divine mace");
        Pump(SharedBattle.MogMax+90);
        Check(!a.Me.Divine && !b.Players[0].Divine && a.Me.MogTicks==0,"stance expires");
        var victim=a.Players[1];
        victim.Z=a.Me.Z+.2f;
        Check(SharedBattle.FaultArea(a.Me,victim),"fault covers feet");
        victim.Z=a.Me.Z-1;
        Check(!SharedBattle.FaultArea(a.Me,victim),"fault excludes behind");
        victim.Z=a.Me.Z+8f;
        Check(SharedBattle.FaultArea(a.Me,victim),"Q extends to 8 metres");
        victim.Z=a.Me.Z+8.8f;
        Check(!SharedBattle.FaultArea(a.Me,victim),"Q excludes a champion beyond end plus collision radius");
        victim.Z=a.Me.Z;victim.X=a.Me.X+4;
        Check(!SharedBattle.FaultArea(a.Me,victim),"fault excludes flank");
        a.Me.Aim=90;
        Check(SharedBattle.FaultArea(a.Me,victim),"rotated fault");
        victim.X=a.Me.X;victim.Z=a.Me.Z+7.95f;
        int priorHits=a.Me.Hits;
        Pump(70,hostSkill:1);
        Check(a.Me.Hits==priorHits+1 && b.Me.Airborne,"guest launched at extended Q range");
        End();
        Start("training","kaiser","crab");
        a.Players[1].Z=a.Me.Z+3;
        Pump(14,hostAttack:true);
        Pump(12,hostSkill:1);
        Check(a.Me.Hits==1 && a.Me.MaceSwing==0 && a.Me.MaceFrame>=34 && a.Me.MaceFrame<40,"first auto flows into Q lift after contact");
        Pump(24);
        Check(b.Players[0].ChainedQ && !b.Players[0].Charging,"guest sees chained draw independently of held key");
        Check(a.Me.Hits==1,"chained Q preserves visible draw");
        Pump(9);
        Check(a.Me.Hits==2 && a.Me.MogPercent==52 && b.Me.Airborne,"single auto Q launches after 32 ticks");
        Pump(250);
        Check(a.Me.AuraStacks==0,"idle stacks expire");
        End();
        Start("training","kaiser","crab");
        a.Players[1].Z=a.Me.Z+2;
        Pump(226,hostAttack:true);
        Check(a.Me.Hits==5 && a.Me.AuraTicks>210 && b.Players[0].AuraStacks==3,"repeated attacks refresh aura");
        Pump(36,hostSkill:1);
        Check(a.Me.Hits==6 && a.Me.AuraTicks>230,"Q refreshes active aura");
        Pump(245);
        Check(a.Me.AuraTicks==0 && b.Players[0].AuraStacks==0,"aura expires after break");
        Pump(2,hostSkill:2);
        Pump(1,hostAttack:true);
        Pump(14);
        Check(a.Me.Sipping && a.Me.Shield>0,"early input respects can pickup");
        Pump(14);
        Check(!a.Me.Sipping && a.Me.MaceSwing>0 && a.Me.MaceSwing<3 && a.Me.Shield>0,"queued auto releases can once");
        End();
        Start("training","kaiser","crab");
        a.Me.MogTicks=SharedBattle.MogMax;
        Pump(15,hostSkill:2);
        a.Me.Stun=.2f;
        Pump(5);
        Check(!a.Me.Sipping && !b.Players[0].Sipping && a.Me.Shield==400 && a.Me.MaceFrame<0,"stun ends sip but keeps shield");
        End();
        Start("aram","kaiser","crab");
        a.Me.X=a.Players[1].X=0;a.Me.Z=-6;a.Players[1].Z=-2;
        Pump(8,false,0,0,false,1);
        Check(a.Me.MaceFrame==7 && b.Players[0].MaceWindup && a.Me.Hits==0,"Q windup replicated before damage");
        Pump(36,hostYaw:90);
        Check(a.Me.Z==-6 && a.Me.Yaw==0,"Q locked direction and no early displacement");
        Pump(6,hostYaw:90);
        Check(a.Me.Z==-6 && b.Players[0].Z==-6 && a.Me.Hits==0,"Q stays planted on host and guest during downswing");
        Pump(22);
        Check(a.Me.Z==-6 && b.Me.Stun>0 && b.Me.Airborne && b.Me.Y>0,"Crick Q launches and stuns on guest");
        Pump(14,false,1,1);
        Check(b.Me.Cast==0 && b.Me.Build.Mana==b.Me.Build.MaxMana && b.Me.Z==-2,"stun blocks early tap, movement and mana spend");
        Pump(5,false,2);
        Check(b.Me.Cast==0,"late tap does not cast during stun");
        Pump(17);
        Check(b.Me.Cast==1 && b.Me.Cd[2]>0 && b.Me.Cd[1]==0 && b.Me.Build.Mana<b.Me.Build.MaxMana && !b.Me.Airborne,"last buffered tap casts once on recovery");
        Pump(24); // Let the returned Literature stun expire before isolating root.
        a.Me.Bind.Root();
        float origin=a.Me.Z;
        a.Me.Cd[1]=0;
        Pump(7+SharedBattle.MaceQContact,false,0,0,false,1);
        Check(a.Me.Z==origin && a.Me.Cd[1]>0 && b.Me.Airborne,"rooted Crick casts in place without dash");
        Pump(60);
        Pump(8,false,0,0,false,4);
        Check(b.Me.Burn==0 && a.Me.Cd[4]==0,"Crick R is disabled");
        a.Me.Combo=2;a.Me.Cd[0]=0;
        Pump(14+SharedBattle.MaceAutoTicks,false,0,0,true);
        Check(a.Me.MaceSwing==1 && !b.Me.Airborne && b.Me.Stun==0,"return to flat swing after R");
        End();
        Start("aram","pickle","burger");
        Pump(9,false,0,0,true,1);
        Pump(10,false,0,0,true,3);
        Check(b.Players[0].Combo==5 && b.Players[0].Canopy>0 && b.Players[0].Bark>0,"guest sees Upheaval and shield");
        Pump(28); // release after Q
        Pump(128,false,0,0,true);
        Check(a.Me.Cast==2 && a.Me.Charges==1 && a.Me.Cd[0]>0,"held charge waits without auto-repeat");
        Pump(104);
        Pump(56,false,0,0,true);
        Check(b.Players[0].Burst==1 && b.Players[0].Bark==0 && b.Players[0].Combo==a.Me.Combo && a.Me.Cast==3 && a.Me.Combo==4,"guest sees explosion and two charged swing cycles");
        End();
        Start("aram","kaiser","burger");
        Pump(30,false,0,0,false,2);
        Check(b.Players[0].Shield==0 && b.Players[0].Sipping,"empty meter grants no free shield");
        Check(b.Me.Z==92 && b.Units[6].Hp>0 && b.Players[0].Build.MaxMana==0 && a.Me.Build.MaxMana==0,"lane spawns, wave and manaless Crick");
        b.Request(0,1); Pump(40);
        Check(a.Players[1].Build.Owns(1) && b.Me.Build.Owns(1),"guest buys component");
        Check(b.Me.CanUndo,"guest undo available");
        b.Request(3,0);Pump(30);
        Check(!b.Me.Build.Owns(1) && !b.Me.CanUndo,"guest undo consumed");
        b.Request(0,1);Pump(30);
        a.Players[1].Z=0;
        b.Request(0,2); Pump(40);
        Check(!b.Me.CanUndo && !b.Me.Build.Owns(2),"no buying mid-lane");
        a.Players[1].Level=3;Pump(30);
        var offer=b.Me.Augments.Offer(b.Me,3,0);
        b.Request(2,0,offer.Id);b.Request(2,0,offer.Id);Pump(40);
        Check(b.Me.Augments.Count==2 && b.Me.Augments.Owned(1).Id==offer.Id,"draft validated and mirrored");
        for(int team=0;team<2;team++)
        {
            int n=team*3;
            Check(Math.Abs(a.Units[n].Z-a.Units[n+1].Z)==28 && Math.Abs(a.Units[n+1].Z-a.Units[n+2].Z)==28,"equal structure spacing");
        }
        a.Players[1].Z=-58;a.Players[1].X=5;
        Pump(15);
        Check(b.Units[1].Command==b.Me.Id && b.Units[1].Cast==0,"inner warning before shot");
        Pump(30);
        Check(b.Units[1].Cast>0 && a.Locked(a.Units[1]),"sealed turret fires");
        a.Scores[1]=5;
        a.Players[1].Z=-81;a.Players[1].X=0;
        Pump(40,true);
        Check(a.Winner<0 && a.Units[2].Hp==4500,"kills do not bypass towers");
        Check(a.Units[2].Cast>0 && b.Units[2].Command==b.Me.Id,"guarded Nexus fires");
        for(int i=0;i<3;i++)
        {
            if(i==2)
            {
                int shots=a.Units[2].Cast;
                a.Players[1].Z=-81;
                Pump(80);
                Check(a.Units[2].Cast==shots && b.Units[2].Command==0,"inhibitor loss silences Nexus");
            }
            a.Units[i].Hp=1;
            a.Players[1].Z=a.Units[i].Z+5;
            Pump(60,true);
            Check(b.Units[i].Hp==0,"objective "+i);
        }
        Check(a.Winner==1 && b.Winner==1,"nexus victory");
        End();
        Start("titan","pickle","crab");
        Pump(SharedBattle.Prelude+12);
        Check(b.Players.Count==3 && b.Players[2]==b.Claw && b.Me.Team==b.Players[0].Team && b.Players[2].Build==null && b.Players[2].Id==0,"Titan co-op skips champion build and draft");
        Pump(28,false,3);
        Check(b.Me.Cd[3]>0,"crab heal");
        Pump(28,false,0,0,false,4);
        Check(b.Players[0].Buff==0 && b.Players[0].Cd[4]==0,"pickup form disabled");
        End();
        Start("training","pickle","burger");
        a.Players[1].Z=-3;
        a.Me.Hp=1000;
        Pump(12,hostSkill:3);
        var remote=b.Players[0];
        Check(remote.Canopy>2.6f && remote.Bark==324 && remote.Cd[3]>9 && remote.Hp==1000,"host shield protects without healing");
        Pump(109);
        Check(remote.Canopy>0 && remote.Canopy<=1.1f && remote.Burst==0 && b.Me.Hp==b.Me.MaxHp,"C warning precedes burst");
        Pump(66);
        Check(a.Me.Hits==1 && remote.Burst==1 && remote.Canopy==0 && remote.Bark==0 && b.Me.Hp==b.Me.MaxHp-180,"C expires once and damages nearby target");
        End();
        Start("training","pickle","burger");
        a.Players[1].Z=-3;
        remote=b.Players[0];
        Pump(9,hostSkill:1);
        Check(remote.Combo==5 && remote.Cd[1]>7.7f && remote.Cast==1 && a.Me.Hits==0,"Upheaval starts an eight-second cooldown before striking");
        Pump(Sloan.Contact(5)-9+6);
        Check(a.Me.Hits==1 && a.Me.Damage==175 && b.Me.Y>0 && b.Me.Stun>0 && b.Me.BriarLaunch,"Upheaval launches on both peers");
        End();
        Start("training","pickle","burger");
        a.Players[1].Z=-3;
        for(int tap=0;tap<5;tap++)
        {
            int swing=tap%3+1;
            Pump(4,hostAttack:true);
            Pump((tap==4?Sloan.Contact(swing)+6:Sloan.Length(swing))-4);
            Check(a.Me.Hits==tap+1 && b.Players[0].Combo==swing && b.Players[0].FromLeft==(tap%2==1) && b.Players[0].VisualStroke==(tap>=3?swing+6:swing),"tap sequence replicated "+swing);
        }
        Check(a.Me.Damage==1000 && b.Me.Hp==b.Me.MaxHp-1000 && b.Me.LastMagicBonus==125 && b.Me.LastHeavy && b.Players[0].Cd[4]==0,"fifth tap bursts for 125 magic without spending ultimate");
        Check(b.Me.RootTicks>0 && b.Me.RootStacks==0 && b.Me.Stun==0,"five marks replicate as a root without stunning");
        float rootedAt=a.Players[1].Z;
        Pump(10,z:1,attack:true,skill:2);
        Check(a.Players[1].Z==rootedAt && b.Me.Skill!=0,"root stops movement and dash but permits attacks");
        Pump(65,z:1);
        Check(b.Me.RootTicks==0 && a.Players[1].Z>rootedAt,"root releases movement");
        End();
        Start("training","pickle","burger");
        remote=b.Players[0];
        a.Players[1].Z=-3;
        float startZ=a.Me.Z;
        Pump(46,hostSkill:2);
        Check(remote.EFrame==37 && remote.WaitTicks>0 && remote.Skill==2 && remote.Cd[2]>0 && a.Me.Hits==0,"host E plants the blade before recall");
        Pump(20,hostSkill:2);
        Check(a.Me.Hits==1 && a.Me.Damage==115 && b.Me.RootStacks==0 && remote.VaultWindow>0,"E arrives once and opens the vault window without spending Q");
        Check(Math.Abs(a.Me.Z-startZ-4.5f)<.01f && Math.Abs(remote.Z-a.Me.Z)<.04f && remote.Cd[1]==0,"host E pulls to the same point on both peers");
        End();
        Start("training","burger","pickle");
        Pump(55,skill:2,range:8);
        Check(b.Me.EFrame==37 && Math.Abs(b.Me.SwordPoint.Y-b.Me.Z+8)<.02,"guest throw range replicated");
        Pump(130);
        Check(Math.Abs(b.Me.Z-a.Players[1].Z)<.03 && b.Me.EFrame<0 && Math.Abs(b.Me.Z-(a.Players[1].BaseZ-8))<.03,"guest forced recall");
        Check(b.Me.VaultWindow>0 && a.Players[1].VaultWindow>0 && b.Me.Cd[4]==0,"post-pull opportunity replicated");
        b.Step(0,0,0,180,true,false,false,0,click:true);
        Pump(15);
        Check(b.Me.Vaulting && a.Players[1].Vaulting && b.Me.Stage==0 && b.Me.VaultWindow==0,"guest click starts vault independently of Q");
        Pump(27);
        Check(b.Me.Damage==340 && b.Me.Cd[1]==0 && b.Me.Hits==1,"guest vault lands once and does not consume Q");
        End();
        Start("training","burger","pickle");
        a.Me.Z=a.Players[1].Z;
        a.Me.X=a.Players[1].X+4;
        Pump(Sloan.Contact(5),skill:1,guestYaw:90);
        Check(a.Players[1].Damage==0 && b.Me.Damage==0 && b.Me.Combo==5,"guest Upheaval holds through windup");
        Pump(6,guestYaw:90);
        Check(a.Players[1].Damage==175 && b.Me.Damage==175 && a.Me.AirTicks>0 && b.Players[0].BriarLaunch,"guest turns and strikes side target with Q");
        Pump(20,guestYaw:90);
        Pump(12,skill:1,guestYaw:90);
        Check(b.Me.Cast==1 && b.Me.Cd[1]>6,"early Q tap cannot recast");
        Pump(430,guestYaw:90);
        Check(b.Me.Cd[1]==0 && b.Me.Damage==175,"Q cooldown expires without an extra hit");
        End();
        Start("training","burger","pickle");
        a.Me.Z=a.Players[1].Z+2;
        b.Step(.0167f,0,0,180,false,false,false,0,spin:true);
        Pump(39);
        Check(b.Me.Combo==9 && a.Players[1].Combo==9 && b.Me.Damage==135 && b.Me.Cd[1]==0,"guest spin hits once behind and leaves Q ready");
        End();
        Start("training","burger","pickle");
        a.Me.Z=a.Players[1].Z-2;
        Pump(3,true);Pump(20);Pump(56,true);
        Check(a.Players[1].Combo==4 && b.Me.Combo==4 && b.Me.Charges==1 && b.Me.Damage==150,"guest re-press and hold during first windup charges next swing");
        Pump(36);
        Check(b.Me.Charges==2 && b.Me.Damage==480,"guest second charged auto embeds exactly once");
        End();
        Start("training","burger","pickle");
        Pump(3,true);Pump(43);Pump(3,true);Pump(10);
        Check(a.Players[1].Flowing && b.Me.Flowing && b.Me.Combo==2,"guest accelerated link replicated");
        End();
        Start("training","burger","pickle");
        a.Me.Z=-2;
        Pump(53,z:-1);
        var caster=a.Players[1];
        Check(caster.Hits==0 && b.Me.Z<3.5f,"remote movement brings caster into range");
        Pump(Sloan.Contact(5)+6,skill:1);
        Check(caster.Hits==1 && b.Me.Damage==175 && a.Me.Y>0,"moving into range enables knockup");
        Check(b.Me.Cd[4]==0 && caster.Cd[4]==0,"guest Q leaves R inactive");
        Pump(30);
        float beforeRecovery=caster.Z;
        Pump(26);
        Check(Math.Abs(caster.Z-beforeRecovery)<.01f && Math.Abs(caster.Z-b.Me.Z)<.04f,"recovery does not pull the caster");
        a.Me.Z=caster.Z-2;
        caster.Shield=83;caster.ShieldTime=2;
        Pump(12,false,0,0,true);
        Check(caster.Hp==caster.MaxHp && caster.Shield==0,"absorbed shot preserves health");
        Pump(17,false,0,0,true);
        Check(b.Me.Hp==caster.MaxHp-83 && b.Me.Cd[4]==0,"guest damage replicated with R inactive");
        Pump(414);
        Check(b.Me.Hp==caster.Hp && b.Me.Cd[4]==0,"guest HP stable");
        caster.Hp=1;
        Pump(15,false,0,0,true);
        Check(caster.Hp==0 && b.Me.Hp==0,"death on both peers");
        End();
        Start("training","burger","pickle");
        a.CanStand=(x,z)=>x<19;
        b.Step(0,0,0,180,false,false,false,2,point:new System.Numerics.Vector2(20,0));
        Pump(8);
        Check(a.Players[1].EFrame<0 && a.Players[1].Cd[2]==0,"host rejects blocked E without cooldown");
        var site=new System.Numerics.Vector2(15,-16);
        b.Step(0,0,0,180,false,false,false,2,point:site);
        Pump(68,z:1);
        Check(b.Me.EFrame==37 && (b.Me.SwordPoint-site).Length()<.03 && a.Players[1].Speed>9,"guest quick cast locks distant ground and moves faster");
        Pump(90);
        Check(b.Me.EFrame==37 && b.Me.WaitTicks>=110,"guest receives full two-second tether");
        Pump(24);
        Check(Math.Abs(b.Me.X-site.X)<.04 && Math.Abs(b.Me.Z-site.Y)<.04,"guest reaches distant anchor");
        End();
        Start("training","burger","pickle");
        Pump(26,attack:true);
        Check(b.Me.Charges==1 && a.Players[1].SwordKit.Charging,"idle hold charges on both peers");
        Check(b.Me.SlamTicks>0 && b.Me.SlamTicks<20,"guest sees partial reach");
        Pump(175,attack:true);
        Check(b.Me.SlamTicks==Sloan.ChargeTicks && a.Players[1].SlamTicks==Sloan.ChargeTicks,"capped reach on both peers");
        Check(b.Me.Charges==1 && a.Players[1].SwordKit.Charging,"sustained hold replicated");
        a.Me.Z=b.Me.Z-10;
        Pump(34);
        Check(b.Me.Damage==0,"slam waits for travelling crest");
        Pump(Sloan.SlamWaveTicks);
        Check(b.Me.Damage==330 && b.Me.Hits==1,"charged slam reaches a target ten metres away");
        Check(b.Me.Combo==4 && b.Me.Charges==2 && a.Players[1].SwordKit.Embedded,"charged sword plants on both peers");
        a.Me.Z=b.Me.Z-2;
        Pump(8,skill:1);
        Check(b.Me.Combo==6 && b.Me.Charges==0 && !a.Players[1].SwordKit.Embedded,"guest Q cancels embedded recovery");
        Pump(Sloan.Contact(6));
        Check(b.Me.Damage==705 && b.Me.Hits==2 && b.Players[0].BriarLaunch,"empowered eruption launches once after charged contact");
        End();
        Start("training","burger","pickle");
        Pump(18,z:-1);
        b.Step(0,0,-1,180,false,false,true,0);
        Pump(12,z:-1);
        Check(b.Me.Y>.2f,"guest airborne before Q");
        float takeoffX=b.Me.X;
        Pump(10,skill:1,z:-1,guestYaw:90);
        Check(b.Me.X>takeoffX+.4f && Math.Abs(b.Me.Yaw-90)<.1f && b.Me.Y>0,"airborne Upheaval lunges along guest facing");
        Check(b.Me.Combo==5 && b.Me.Cast==1 && b.Me.Cd[1]>7,"airborne Q starts before landing");
        Pump(42);
        Check(b.Me.Y==0 && b.Me.Cast==1 && b.Me.DiveZoom==0,"landing does not duplicate Upheaval");
        End();
        Start("training","burger","pickle");
        b.Step(0,0,0,180,false,false,true,0);
        Pump(12);
        a.Me.Z=a.Players[1].Z-8;
        Pump(8,skill:2,range:8);
        Check(b.Me.EFrame>=0 && b.Me.Y>.2f,"guest airborne E");
        Pump(40);
        Pump(6,skill:2);
        b.Step(0,0,0,180,true,false,false,0,click:true);
        Pump(17);
        Check(b.Me.CatchAge>=0 && b.Me.Y>3 && b.Me.Cast==1,"guest catch rises before impact");
        Pump(22);
        Check(b.Me.Vaulting && b.Me.Skill==1 && b.Me.Cast==2 && b.Me.Pose<=1.4f && b.Me.Pose>0,
            "flight click broadcasts one arrival slam");
        Check(b.Me.Hits==2 && b.Me.Damage==455 && a.Me.AirTicks>0 && a.Me.RootStacks==2,"E and catch each hit once at landing");
        End();
        Start("training","burger","pickle");
        var sloan=a.Players[1];
        a.Me.Z=sloan.Z-2;
        Pump(8,skill:3);
        Pump(5,hostAttack:true);
        Check(b.Me.Bark==241 && a.Me.Damage==0 && b.Me.Hp==b.Me.MaxHp,"guest bark absorbs an incoming shot");
        Pump(8,z:-1);
        Check(b.Me.Canopy>0 && b.Me.Cd[3]>0 && b.Me.Z<6,"movement preserves guest canopy");
        Pump(12,skill:4);
        Check(b.Me.Ritual>255 && b.Me.Life==0 && sloan.Protected,"guest ritual replicated");
        Pump(28,hostAttack:true);
        Check(a.Me.Damage==0 && b.Me.Bark==241,"ritual protects guest");
        Pump(248);
        Check(b.Me.Ritual>0 && b.Me.Life==0 && sloan.Protected,"guest stays protected during extended lift");
        Pump(Sloan.RitualTicks-276);
        Check(b.Me.Life>0 && !sloan.Protected && b.Me.Burst==1 && b.Me.Damage==180,"guest giant active after a single canopy burst");
        Pump(36,attack:true);
        Check(b.Me.Smash>0 && b.Me.Damage==405 && a.Me.Chill>0,"giant claw hits and slows");
        Pump(23);
        Pump(26,skill:1);
        Check(b.Me.Heavy>0 && b.Me.Cd[1]>4 && b.Me.Cd[2]==0,"guest Earthfall windup");
        Pump(18);
        Pump(1);
        Check(sloan.Heavy>Sloan.HeavyImpact,"Earthfall downswing precedes impact");
        Pump(10);
        Check(b.Me.Damage==795 && a.Me.AirTicks>0,"unavoided Earthfall launches once");
        Pump(30);
        a.Me.Z=sloan.Z-12;
        Pump(23,skill:3);
        Check(b.Me.Leap>0 && b.Me.Y>4 && b.Me.Cd[3]>4,"giant C leap replicated");
        Pump(30);
        Check(b.Me.Damage==1105 && a.Me.AirTicks>0,"giant landing launches once");
        a.Me.Z=sloan.Z-8;
        Pump(25,skill:2,range:8);
        Check(b.Me.Hurl>0 && b.Me.Leap==0 && b.Me.Cd[2]>5 && Math.Abs(b.Me.SwordPoint.Y-a.Me.Z)<.02f,"guest stone mark");
        Pump(64,guestYaw:90);
        Check(b.Me.Damage==1385 && a.Me.RootTicks>0 && b.Players[0].RootTicks>0 && b.Me.Hurl==0,"Stonecast lands on fixed mark once");
        Pump(796);
        Check(b.Me.Return>0 && sloan.Protected,"return replicated");
        Pump(Sloan.ReturnTicks+6);
        Check(b.Me.Return==0 && b.Me.Cd[4]>78,"R cooldown replicated");
        End();
        Start("training","burger","pickle");
        Pump(Sloan.RitualTicks+14,skill:4);
        a.Me.Z=b.Me.Z;
        var underfoot=new System.Numerics.Vector2(b.Me.X,b.Me.Z);
        b.Step(0,0,0,180,false,false,false,3,point:underfoot);
        Pump(23);
        Check(b.Me.Leap>0 && b.Me.Y>4 && Math.Abs(b.Me.Z-underfoot.Y)<.02f,"guest point blank leap");
        Pump(30);
        b.Step(0,0,0,180,false,false,false,2,point:underfoot);
        Pump(82);
        Check(b.Me.Damage==590 && a.Me.RootTicks>0,"guest point blank stone roots");
        Pump(6,skill:4);
        Check(b.Me.Return>90 && b.Me.Life==0 && a.Players[1].Protected,"early R return replicated");
        End();
        Start("titan","rat","pickle");
        a.BeginProcession();b.BeginProcession();
        Pump(34);
        Check(a.EnteringCourt && b.EnteringCourt && a.Me.Z>-42 && b.Me.Z< -37 && Math.Abs(a.HuntTick-b.HuntTick)<10,"castle walk replicated");
        Pump(300);
        Check(a.EnteringCourt && b.EnteringCourt && a.Me.Z==-14 && b.Me.Z==-14 && a.Me.Hp==a.Me.MaxHp,"party assembled for sky reveal");
        Pump(720);
        Check(a.EnteringCourt && b.EnteringCourt && a.Me.Z==-14 && b.Me.Z==-14 &&
              Math.Abs(a.HuntTick-b.HuntTick)<10,"party stays together through the long reveal");
        Pump(159);
        Check(!a.EnteringCourt && !b.EnteringCourt && a.Limbs[0].Hp==0 && b.Limbs[0].Hp==0,"control returned before tower falls");
        End();
        RescueChecks();
        Start("titan","rat","pickle");
        a.Players[1].X=0;a.Players[1].Z=24;a.Players[1].Deck=6;
        Pump(478+SharedBattle.Prelude);
        Check(a.TargetId==b.Me.Id && b.TargetId==a.TargetId && b.AimY==6 && b.Me.Deck==6,"exposed guest targeted on cathedral roof");
        Pump(92);
        Check(a.Scars.Count>=2 && b.Scars.Count==a.Scars.Count && b.Scars[0].Tick==360 &&
              b.ScarHeight(-23,13)-SharedBattle.Relief(-23,13)<-1 && b.ScarHeight(-23+4.8f,13)-SharedBattle.Relief(-23+4.8f,13)>.39f,"bell crater and raised rim persist on guest");
        Pump(30);
        Check(a.RuinTick[2]==a.Impact && b.RuinTick[2]==a.Impact && b.Me.Deck<-.9f &&
              Math.Abs(b.Me.Deck-b.ScarHeight(0,24))<.01f,"church destruction and descent replicated");
        a.Me.X=a.AimX;a.Me.Z=a.AimZ-1;
        float beforeCut=a.ShellHealth;
        Pump(20,hostAttack:true);
        Check(a.ShellHealth<beforeCut && Math.Abs(b.ShellHealth-a.ShellHealth)<.005f,"direct counterattack and guest health");
        Check(a.HitSection==0 && a.HitSection==b.HitSection && a.HitCell==b.HitCell &&
              a.ShellGone(0,a.HitCell>>4,a.HitCell&15) && a.ShellMask(0)==b.ShellMask(0) &&
              !a.ShellGone(0,a.HitCell>>4,(a.HitCell+8)&15) && b.ShellMask(1)==0,
              "near-side contact removes only the struck patch on both peers");
        Check(a.Exposed && b.Exposed && a.HookAt==0 && b.HookAt==0,"embedded claw remains accessible without detached attacks");
        End();
        Start("titan","rat","pickle");
        Check(a.Titan && b.Titan && a.Me.Team==b.Me.Team && RejectsShop(a),"hunters share a team and base kits");
        Pump(590-a.HuntTick);
        Check(a.Exposed && b.Exposed && a.Me.Hp<a.Me.MaxHp && a.AimZ==b.AimZ,"first plunge replicated");
        Check(Array.Exists(b.Brood,q=>q.Hp>0 && q.Born>a.Impact),"guest receives embedded-claw swarm");
        for(int phase=0;phase<3;phase++)
        {
            a.Me.X=a.AimX;a.Me.Z=a.AimZ-1.5f;
            for(int tick=0;tick<160 && !a.ShellOpen;tick++)Pump(1,hostAttack:true);
            Pump(7);
            Check(a.ShellOpen && b.ShellOpen && a.FleshHealth==1 && b.FleshHealth==1 &&
                  a.PlateHealth(0)==0 && b.PlateHealth(0)==0 && b.PlateHealth(7)==1,
                  "independent crack and intact upper arm on both peers");
            Check(a.ShellMask(0)!=0 && a.ShellMask(0)!=ulong.MaxValue && a.ShellMask(0)==b.ShellMask(0)
                && b.ShellMask(7)==0 && b.ShellMask(8)==0 && b.ShellMask(15)==0,
                "breach leaves individual scales intact on both peers");
            int scrap=Array.FindIndex(a.Meat,m=>m.Born>0 && !m.Eaten);
            Check(scrap>=0 && a.Meat[scrap].Born>0 && b.Meat[scrap].Born==a.Meat[scrap].Born && !b.Meat[scrap].Eaten,"shell dropped edible scrap");
            var feeder=a.Brood[SharedBattle.BroodLimit-1];
            feeder.X=a.Meat[scrap].X;feeder.Z=a.Meat[scrap].Z;
            feeder.Hp=feeder.MaxHp=phase<2?48:72;feeder.Bite=0;feeder.Feeds=0;
            feeder.Born=a.HuntTick;
            Pump(32);
            Check(!a.Meat[scrap].Eaten && !b.Meat[scrap].Eaten,"freshly landed tissue remains visible");
            Pump(SharedBattle.FeedingAge-30);
            var copy=b.Brood[SharedBattle.BroodLimit-1];
            Check(a.Meat[scrap].Eaten && b.Meat[scrap].Eaten && feeder.Feeds==1 && copy.Feeds==1 && copy.Hp==(phase<2?107:131) &&
                copy.Bite< -55,$"last swarm slot ate scrap once, grew and replicated {feeder.Feeds}/{copy.Feeds} HP {copy.Hp} bite {copy.Bite}");
            a.Me.X=a.AimX;a.Me.Z=a.AimZ-1.5f;
            Check(!a.BareEnough && !b.BareEnough && !a.BlueCellsVisible && a.BlessingTick==0,"a single hole cannot skip supports");
            // Exercise normal replicated damage after staging six destroyed supports.
            for(int j=1;j<=5;j++)a.BreakSupport(j,j,0,10000);
            a.BreakSupport(6,6,0,phase<2?279:391);
            Check(!a.BareEnough,"still needs seventh support");
            a.Me.Hp=a.Me.MaxHp;
            Pump(7,hostAttack:true);
            if(phase==0)
            {
                Check(a.Reacting && b.Reacting && b.SecondGreen && !a.ClawInReach && b.Side==-1 && !a.SecondClaw,"first break reaction replicated");
                Check(a.GreenMask(1,6)!=0 && a.GreenMask(1,6)==b.GreenMask(1,6) && b.ShellHealth==1,"first scars survive hand swap");
                Pump(SharedBattle.ReactionTicks+6-a.ReactionAge);
                Pump(-a.Age-10);
                Pump(38,guard:true,hostGuard:true);
                Check(a.Exposed && b.Exposed && b.SecondGreen && !b.Cinematic,"fresh second green claw lands");
            }
            if(phase==1)
            {
                Check(a.GreenMask(-1,6)!=0 && a.GreenMask(-1,6)==b.GreenMask(-1,6) && b.GreenMask(1,6)!=0,"both green shells remembered");
                Check(a.Mutating && b.Mutating && !b.Exposed && a.Winner<0 && b.Side==-1,"second claw destroyed triggers mutation");
                for(int region=0;region<SharedBattle.ShellRegions;region++)
                    Check(a.ShellMask(region)==0 && b.ShellMask(region)==0,"fresh shell region "+region);
                Pump(SharedBattle.HardenEnd+6-a.MutationAge);
                Check(a.MutationCinematic && b.MutationCinematic && a.MoltFrame>=76 && b.MoltFrame>=76 &&
                      a.RuinTick[11]==0 && b.RuinTick[11]==0,"both peers finish hardening before the bell drops");
                Pump(SharedBattle.MutationHandoff+6-a.MutationAge);
                Check(!a.MutationCinematic && !b.MutationCinematic && a.Mutating && b.Mutating &&
                      a.RuinTick[11]==a.FrenzyTick+SharedBattle.BellCrash && a.RuinTick[11]==b.RuinTick[11],"guest sees tower collapse and early handoff");
                Check(b.Scars.Count==a.Scars.Count && b.Scars[b.Scars.Count-1].Tick==a.RuinTick[11] &&
                      b.Scars[b.Scars.Count-1].Radius==SharedBattle.NaveRadius && b.RuinTick[12]>0,"nave crater replicated");
                float oldZ=b.Me.Z;
                Pump(24,z:-1);
                Check(b.Me.Z<oldZ-.5f && Math.Abs(a.Players[1].Z-b.Me.Z)<1,"guest repositions during mutation");
                Pump(SharedBattle.MutationTicks+6-a.MutationAge);
                Check(!a.Mutating && !b.Mutating && a.ShellHealth==1 && b.ShellHealth==1,"second shell intact");
                Check(a.Pattern==3 && b.Pattern==3 && a.Age< -90 && b.Age< -90,"charged overhead replicated with a warning");
                Pump(-a.Age-30);
                Check(!a.SweepAttack && !b.SweepAttack && a.HammerTip.Y>a.AimY+50 && b.HammerTip.Y>b.AimY+50 &&
                      Math.Abs(a.HammerTip.Z-b.HammerTip.Z)<.1f,"hammer high above the same locked point");
                Pump(-a.Age-10);
                Pump(38,guard:true,hostGuard:true);
                Check(a.Exposed && b.Exposed && b.SecondClaw,"mutated claw lands");
            }
        }
        Check(a.BlueCellsVisible && b.BlueCellsVisible && b.CellHealth(0)==1 && b.CellHealth(1)==1,"paired cells visible after harder red supports break");
        a.DamageCell(0,a.Claw.MaxHp*.25f-1);
        a.DamageCell(1,a.Claw.MaxHp*.25f-1);
        for(int i=0;i<2;i++)
        {
            if(i==1)
            {
                for(int t=0;t<700 && !(a.Exposed && a.Side==1 && a.Age>=10);t++)Pump(1,guard:true,hostGuard:true);
                Check(a.Exposed && a.Side==1 && b.Side==1 && a.ShellHealth==1 && !a.BlueCellsVisible && b.RedMask(-1,0)!=0,"surviving red hand has independent armour");
                for(int j=0;j<7;j++)a.BreakSupport(j,j,8,10000);
                Pump(7);
                Check(a.BlueCellsVisible && b.BlueCellsVisible && b.ActiveCell==1,"second relay uncovered");
            }
            a.Me.Cd[0]=0;a.Me.Hp=a.Me.MaxHp;a.Me.X=a.AimX;a.Me.Z=a.AimZ+(i==0?-1.5f:1.5f);
            a.Me.Deck=a.WalkingFloor(a.Me.X,a.Me.Z);
            for(int n=0;n<30 && a.CellHealth(i)>0;n++)Pump(1,hostAttack:true,hostYaw:i==0?0:180);
            Pump(6);
            Check(a.CellHealth(i)==0 && b.CellHealth(i)==0 && a.Winner<0 && b.Winner<0 &&
                  (i==1 || a.CellHealth(1)>0 && b.CellHealth(1)>0),"socket destruction replicated "+i+" age "+a.Age);
        }
        Check(a.Draining && b.Draining && !a.ClawInReach && b.Claw.Hp==0,"both sockets broken, no immediate victory");
        a.Me.X=a.Players[1].X=5;a.Me.Z=a.Players[1].Z=0;
        Pump(SharedBattle.DrainTicks+6-a.FinaleAge);
        Check(a.Retreating && b.Retreating && !a.AmuletReady,"retreat after drain");
        Pump(SharedBattle.DrainTicks+SharedBattle.RetreatTicks+6-a.FinaleAge);
        Check(a.AmuletReady && b.AmuletReady && a.Winner<0 && b.Winner<0,"amulet awaits a physical pickup");
        a.Players[1].X=SharedBattle.AmuletX;a.Players[1].Z=SharedBattle.AmuletZ;
        a.Players[1].Deck=a.WalkingFloor(SharedBattle.AmuletX,SharedBattle.AmuletZ);
        Pump(8);
        Check(a.Winner==0 && b.Winner==0 && b.Claw.Hp==0,"guest collects amulet to win");
        RetryHunt();
        End();
        Start("titan","rat","pickle");
        a.Players[1].X=0;
        Pump(521+SharedBattle.Prelude);
        Pump(-a.Age-9);
        Pump(16,guard:true);
        Check(a.Me.Hp<a.Me.MaxHp && b.Me.Hp==b.Me.MaxHp && b.Me.Evading,"guest roll protects only guest");
        Check(a.Claw.MaxHp==a.Claw.Hp && b.Claw.Hp==a.Claw.Hp,"rolling does not damage boss");
        Pump(40);
        Check(a.Exposed && b.Exposed && !b.Me.Evading,"guest and host share counter window");
        Pump(12,hop:true);
        Check(a.Players[1].Y>0 && b.Me.Y>0 && a.Exposed && b.Exposed,"guest jumps beside exposed claw on both peers");
        End();
        Start("titan","rat","pickle");
        a.Me.Hp=a.Players[1].Hp=1;a.Players[1].X=0;
        Pump(610+SharedBattle.Prelude);
        Check(a.Winner==1 && b.Winner==1,"team wipe ends hunt");
        RetryHunt();
        End();
        GuestCoverage();
        Start("titan","rat","pickle");
        Pump(590-a.HuntTick);
        Check(a.Exposed && b.Exposed,"shared opening before disconnect");
        guest.Leave();
        for(int i=0;i<90 && a.Players.Count>2;i++)
        {
            host.Tick(.0167f);
            a.Step(.0167f,0,0,0,false,false,false,0);
            Thread.Sleep(1);
        }
        Check(a.Players.Count==2 && a.Winner<0,"survivor continues hunt after departure");
        a.Dispose();b.Dispose();
        host.Dispose();guest.Dispose();FullRoom("titan"); FullRoom("aram");
    }
}







