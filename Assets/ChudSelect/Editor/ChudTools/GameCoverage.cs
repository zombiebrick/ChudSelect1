using System;
using System.Text;
using ChudSelect.Frontend;

namespace ChudSelect.Editor
{
    // No GameObjects or scene state. Also runs in the Mono loopback suite.
    public static class GameCoverage
    {
        static void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }

        static void Step(SharedBattle game,int ticks,int key=0)
        {
            for(int i=0;i<ticks;i++)game.Step(1f/60,0,0,0,false,false,false,i==0?key:0);
        }

        static void Exercise(string hero,string mode,Action<SharedBattle> rule)
        {
            using(var party=new PartySession(true))
            {
                party.HostSolo("Review");
                party.SetMode(mode);
                party.Pick(hero);
                party.Ready(true);
                for(int i=0;i<240;i++)party.Tick(1f/60);
                Require(party.Mode==mode && party.Me.Champion==hero,"selection changed");
                using(var game=new SharedBattle(party))
                {
                    var p=game.Me;
                    Require(game.Ready && p.Hp>0 && p.Champion==hero,"spawn");
                    if(game.Lane)game.CanStand=SharedBattle.InLane;
                    if(!game.Practice)
                    {
                        var card=p.Augments.Offer(p,1,0);
                        Require(card!=null && game.Request(2,0,card.Id),"opening draft");
                    }
                    // Keep the Cove boss outside the test lane so its deliberate
                    // stun cannot interrupt the uninterrupted input fixture.
                    if(mode=="cove")game.Players.Find(q=>q.Id==0).Z=20;
                    rule(game);
                }
            }
        }

        static void CheckMap(SharedBattle game,string mode)
        {
            bool lane=mode=="aram",hunt=mode=="titan",training=mode=="training";
            Require(lane || hunt || training || mode=="cove","register map expectations");
            Require(game.Lane==lane && game.Titan==hunt && game.Practice==(training || hunt),"mode flags");
            Require(game.Players.FindAll(q=>q.Champion=="boss").Count==(hunt || mode=="cove"?1:0),"boss count");
            Require(game.Players.Exists(q=>q.Champion=="dummy")==training,"practice target");
            Require((game.Claw!=null)==hunt,"titan rig state");
            if(!lane)
            {
                Require(game.Units.Count==0,"lane units outside ARAM");
                return;
            }
            foreach(var p in game.Players)Require(SharedBattle.InLane(p.X,p.Z),"spawn outside lane");
            foreach(int team in new[]{0,1})
            {
                Require(game.Units.FindAll(q=>q.Team==team && q.Champion=="nexus" && q.Hp>0).Count==1,"nexus");
                Require(game.Units.FindAll(q=>q.Team==team && q.Champion=="turret" && q.Hp>0).Count==2,"towers");
            }
            game.Me.X=1000;
            Step(game,1);
            Require(SharedBattle.InLane(game.Me.X,game.Me.Z),"lane boundary");
        }

        static void Controls(SharedBattle game)
        {
            var p=game.Me;
            float z=p.Z;
            for(int i=0;i<6;i++)game.Step(1f/60,0,1,0,false,false,false,0);
            Require(p.Z>z,"forward movement");
            game.Step(1f/60,0,0,0,false,false,false,0,guard:true);
            Require(p.GuardTicks>0,"guard");
            Step(game,2);
            Require(p.GuardTicks==0,"release");
            game.Step(1f/60,0,0,0,false,false,true,0);
            Step(game,5);
            Require(p.Y>0,"jump");
            Step(game,60);
            Require(p.Y<=.01f,"landing");
        }

        static void Primary(SharedBattle game)
        {
            var p=game.Me;
            int before=p.Cast;
            Step(game,8,1);
            // Upheaval is encoded as blade stroke 5. The embedded follow-up uses Skill 1.
            Require(p.Cast>before && p.Skill==(p.Champion=="pickle"?5:1),"Q onset");
            if(p.Champion=="kaiser")Require(p.MaceWindup && p.MaceSwing==0,"Fault Line windup");
            if(p.Champion=="pickle")Require(p.Cd[1]>0,"Upheaval cooldown");
        }

        static void Daniel(SharedBattle game)
        {
            var p=game.Me;
            Step(game,1,1);
            Require(p.ChompWindup,"Chomp onset");
            Step(game,SharedBattle.ChompTicks-1);
            Require(p.ChompWindup,"early Chomp");
            Step(game,1);
            Require(!p.ChompWindup,"Chomp recovery");
            Step(game,79,3);
            Require(p.Rat.N.Drag>0 && !p.Rat.Lit,"Small Cig windup");
            game.Step(1f/60,0,0,0,true,false,false,0,click:true);
            Require(p.Rat.N.Perfect && p.Rat.N.Pack==19 && p.Rat.N.Exhale>0,"click confirmation");
            Step(game,8,2);
            Require(p.Rat.Plunge>0 && p.Y>0,"Sewer Dive");
            Step(game,25);
            Require(p.Rat.Dig>0 || p.Rat.Erupt>0,"landing");
            if(p.Rat.Dig>0)Step(game,1,2);
            Step(game,120,4);
            Require(p.Rat.N.Channel>0 && p.Rat.N.Rush==0,"early Rush");
            Step(game,1);
            Require(p.Rat.N.Rush==10 && p.Cd[1]==0 && p.Cd[2]==0,"Rush refresh");
        }

        static void BiteTitan(SharedBattle game)
        {
            if(!game.Titan){Require(game.Brood.Length==0,"brood outside Hunt");return;}
            Step(game,399-game.HuntTick);
            Require(game.Brood.Length==6 && game.Brood[0].Hp==0,"early hatch");
            Step(game,1);
            var p=game.Me;
            var q=game.Brood[0];
            Require(q.Born==400 && q.Hp>0 && game.Brood[1].Hp>0,"no hatch");
            q.X=p.X;q.Z=p.Z+1;
            Step(game,1);
            Require(q.Bite==30,"bite tell");
            float hp=p.Hp;
            p.X+=4;
            Step(game,30);
            Require(q.Bite==-55 && hp==p.Hp,"sidestep failed");
            q.X=p.X;q.Z=p.Z+1;q.Bite=0;
            Step(game,30);
            float shell=game.Claw.Hp;
            game.Step(1f/60,0,0,0,false,false,false,0,guard:true);
            Require(q.Hp==0 && p.Hp==hp && game.Winner<0,"guard riposte");
            Require(shell-game.Claw.Hp==35,"bite riposte must damage Chuddle");
        }

        static void HuntJoints(SharedBattle game)
        {
            if(!game.Titan)return;
            Step(game,160-game.HuntTick);
            var p=game.Me;
            p.X=game.Limbs[0].X;p.Z=game.Limbs[0].Z-1.5f;
            for(int i=0;i<100;i++)game.Step(1f/60,0,0,0,i<55,false,false,0);
            Require(game.Claw.Hp<game.Claw.MaxHp && game.HuntTick<360 && !game.Riding,"no direct limb damage before tower");
            Require(game.JointLift(0)>0,"hit leg did not flinch");
        }

        static void CourtPrimary(SharedBattle game)
        {
            if(!game.Titan)return;
            Step(game,360-game.HuntTick);
            var p=game.Me;
            p.X=0;p.Z=-57;

            for(int i=0;i<55;i++)game.Step(1f/60,0,0,22,true,false,false,0);
            Step(game,29);
            Require(game.Claw.Hp==game.Claw.MaxHp,"remote damage without claw contact");
        }

        static void BacklashTitan(SharedBattle game)
        {
            if(!game.Titan){Require(!game.Backlash,"ring outside Hunt");return;}
            Step(game,game.Impact+94-game.HuntTick);
            Step(game,game.Impact-game.HuntTick-20);
            var p=game.Me;
            p.X=game.AimX+7*game.Side;p.Z=game.AimZ;
            Require(!game.CatchCue(p),"false catch far down sweep");
            p.X=game.AimX;
            Require(game.CatchCue(p),"catch cue at tip");
            Step(game,28);
            p.X=game.AimX+7;
            float hp=p.Hp;
            Step(game,13);
            Require(game.Backlash && p.Hp>=hp,"damage before crest "+hp+" -> "+p.Hp+" x="+p.X+" z="+p.Z+" age="+game.Age);
            Step(game,11);
            Require(p.Hp<hp && game.Age<SharedBattle.BacklashAt,"crest missed");
            hp=p.Hp;
            Step(game,SharedBattle.BacklashAt-game.Age+1);
            Require(hp<=p.Hp,"crest hit twice");
            Require(!game.Backlash,"ring overstayed");
        }

        static void RideTitan(SharedBattle game)
        {
            var p=game.Me;
            if(!game.Titan){Require(!game.Riding && !game.CanBoard(p),"ride outside hunt");return;}
            Require(game.HuntTick==-SharedBattle.Prelude,"prelude");
            for(int i=0;i<360;i++)game.Step(1f/60,1,0,0,false,true,false,0);
            Require(p.X>21 && SharedBattle.InCourt(p.X,p.Z),"extended deck");
            Step(game,game.Impact+94-game.HuntTick);
            p.X=0;
            Step(game,game.Impact-game.HuntTick-32);
            Require(game.AimX==0,"lock on");
            p.X=2;Step(game,32);
            Require(game.AimX==0 && game.CanBoard(p),"last dodge");
            game.Step(1f/60,0,0,0,false,false,true,0);
            Require(game.Rider==p.Id && game.RideAge==0 && !game.Exposed,"boarding");
            float hp=game.Claw.Hp;
            for(int i=0;i<95;i++)game.Step(1f/60,0,1,0,true,false,false,0);
            for(int i=0;i<8;i++)game.Step(1f/60,0,0,0,true,false,false,0,guard:true);
            Require(game.EyeAligned && game.Gripping,"climb and grip");
            game.Step(1f/60,0,0,0,true,false,false,0);
            Require(!game.EyeHit,"pre-held input cannot strike the eye");
            Step(game,1);
            Require(game.EyeOpen && game.Claw.Hp==hp,"eye opens");
            for(int i=game.RideAge;i<SharedBattle.EyeEnd;i++)game.Step(1f/60,0,0,0,true,false,false,0);
            Require(game.EyeHit && hp-game.Claw.Hp==440,"one eye hit");
            if(game.Riding)Step(game,game.DropAt+72-game.RideAge);
            Require(!game.Riding && game.Age<0 && p.Y==0 && p.Hp>0,"safe landing");
            Step(game,-game.Age-1);
            game.Step(1f/60,0,0,0,false,false,false,0,guard:true);
            Step(game,SharedBattle.ClashDuration);
            game.Step(1f/60,0,0,0,false,false,true,0);
            Require(game.Riding,"reboard");
            hp=game.Claw.Hp;
            Step(game,SharedBattle.EyeStart);
            game.Step(1f/60,0,0,0,true,false,false,0);
            Require(!game.EyeHit && game.Claw.Hp==hp,"unaligned eye strike fails");
            float before=p.X;
            game.Step(1f/60,1,0,0,false,false,true,0);
            Require(game.DropAt<SharedBattle.EyeEnd,"early leap");
            for(int i=0;i<72;i++)game.Step(1f/60,1,0,0,false,false,false,0);
            Require(p.X>before+5 && !game.Riding,"steer landing");
            if(game.Riding)Step(game,game.DropAt+72-game.RideAge);
            Require(!game.Riding && game.Winner<0,"missed ride returns to combat");
        }
        static void DistrictTitan(SharedBattle game)
        {
            if(!game.Titan)return;
            var p=game.Me;
            p.X=-40;p.Z=-34;
            for(int i=0;i<500 && p.Z<22;i++)
                game.Step(1f/60,0,1,0,false,true,false,0);
            Require(p.Z>=22 && p.Deck==10,"nave to north roof");
            Require(SharedBattle.InCourt(-54,24) && !SharedBattle.InCourt(66,0),"ward limits");
            p.X=40;p.Z=-24;p.Deck=0;
            p.Z=-14;
            Step(game,1);
            Require(p.Deck==0,"undercroft inaccessible");
            p.X=40;p.Z=23;p.Deck=10;
            Step(game,game.Impact+94-game.HuntTick);
            Step(game,-game.Age+1);
            Require(game.RuinTick[10]==game.Impact && game.RuinTick[6]==0,"ward collapse crossed sides");
            p.X=SharedBattle.StoneX(10,0);p.Z=SharedBattle.StoneZ(10,0);p.Deck=0;
            float hp=p.Hp;
            Step(game,SharedBattle.StoneTime(0)-1);
            Require(p.Hp<hp && game.BehindStone(p.X-2,p.Z,p.X+3,p.Z),"stone impact or cover");
        }

        static void KeepTitan(SharedBattle game)
        {
            if(!game.Titan)return;
            var p=game.Me;
            p.X=18;p.Z=0;
            Require(SharedBattle.Floor(p.X,p.Z,game.RuinTick)==0,"ramp starts above court");
            float height=0;
            for(int i=0;i<300 && p.Z>-14;i++)
            {
                game.Step(1f/60,0,-1,0,false,true,false,0);
                float next=SharedBattle.Floor(p.X,p.Z,game.RuinTick);
                Require(next>=height && next-height<1,"broken keep ascent");
                height=next;
            }
            Require(height==6 && p.Deck==6 && p.Y==0,"cannot reach battlements");
            Step(game,game.Impact+94-game.HuntTick);
            Require(game.TargetId==p.Id && game.Pattern==0,"first sweep lost its target");
            Step(game,-game.Age-21);
            Require(game.AimY==6 && game.RuinTick[1]==0,"raised target lock");
            float hp=p.Hp;
            for(int i=0;i<21;i++)game.Step(1f/60,0,0,0,false,false,false,0,guard:true);
            Require(!game.Catching && p.Hp<hp && game.Claw.Hp==game.Claw.MaxHp,"stale guard caught claw");
            Require(game.RuinTick[1]==game.HuntTick && game.RuinTick[0]==0 && game.RuinTick[2]==0,"wrong keep collapsed");
            Require(SharedBattle.Floor(18,-14,game.RuinTick)==0,"unreachable floor after collapse");
            Step(game,game.ExposureTicks+29-32);
            Require(p.Deck==0,"floating over ruined keep");
            for(int i=0;i<32;i++)game.Step(1f/60,-1,0,0,false,true,false,0);
            Require(game.Pattern==3 && game.AimX<p.X-1,"dive must lead a sprint");
            Step(game,-game.Age-32);
            Require(game.SlamRadius>6 && game.Danger(game.AimX+game.SlamRadius-.02f,game.AimZ)
                && !game.Danger(game.AimX+game.SlamRadius+.02f,game.AimZ),"dive radius disagrees with strike");
            float locked=game.AimX;
            for(int i=0;i<16;i++)game.Step(1f/60,1,0,0,false,true,false,0);
            Require(game.AimX==locked,"dive turned after lock");
        }

        static void CatchTitan(SharedBattle game)
        {
            if(!game.Titan)
            {
                Require(game.Claw==null && !game.Catching && !game.Exposed,"hunt leaked into another mode");
                return;
            }
            var p=game.Me;
            Step(game,game.Impact+94-game.HuntTick);
            Step(game,game.Impact-game.HuntTick-20);
            float before=p.Hp;
            for(int i=0;i<20;i++)game.Step(1f/60,0,0,0,false,false,false,0,guard:true);
            Require(game.Catching && game.Catcher==p.Id && p.Defending && p.ClashPartner==0,"titan bind");
            Require(game.Claw.MaxHp-game.Claw.Hp==70,"catch must damage Chuddle");
            Require(p.Hp>=before && !game.Exposed && p.GuardCooldown==SharedBattle.GuardDelay,"guard cost");
            Step(game,SharedBattle.BacklashAt);
            Require(!game.Backlash,"catch did not cancel ring");
            Step(game,SharedBattle.ClashDuration-SharedBattle.BacklashAt);
            Require(game.Exposed && p.ClashTicks==0 && !p.Defending,"repel opens counter");
            Step(game,game.ExposureTicks+29-game.Age);
            Require(game.Age==-118,"did not delay release after caught sweep");
            Step(game,game.Impact-game.HuntTick-1);
            float shell=game.Claw.Hp;
            game.Step(1f/60,0,0,0,false,false,false,0,guard:true);
            Require(!game.SweepAttack && game.Catching && p.ClashTicks>0,"overhead catch");
            Require(shell-game.Claw.Hp==70,"overhead damage");
        }

        // Add shared rules without a hero filter. Scope exceptions explicitly.
        static void Rule(StringBuilder report,string name,Action<SharedBattle> test,string onlyHero=null)
            =>Rule(report,name,(game,mode)=>test(game),onlyHero);

        static void Rule(StringBuilder report,string name,Action<SharedBattle,string> test,string onlyHero=null)
        {
            int cases=0;
            foreach(var hero in PartySession.Heroes)
            foreach(var mode in PartySession.Modes)
            {
                if(onlyHero!=null && onlyHero!=hero)continue;
                cases++;
                string label=name+" / "+hero+" / "+mode;
                try {Exercise(hero,mode,game=>test(game,mode));report.AppendLine("PASS "+label);}
                catch(Exception e){report.AppendLine("FAIL "+label+" — "+e.Message);}
            }
            if(cases==0)report.AppendLine("FAIL no cases for "+name);
        }

        public static string Run()
        {
            var report=new StringBuilder();
            Rule(report,"Map setup and ARAM bounds",CheckMap);
            Rule(report,"Q cast",Primary);
            Rule(report,"Board and strike eye",RideTitan);
            Rule(report,"Catch sweep and overhead",CatchTitan);
            Rule(report,"Ward traversal and debris",DistrictTitan);
            Rule(report,"Climb keep and miss catch by one tick",KeepTitan);
            Rule(report,"Hatch, evade, block bite",BiteTitan);
            Rule(report,"Early joint strike",HuntJoints);
            Rule(report,"Ground attacks require contact",CourtPrimary);
            Rule(report,"Uncaught claw shockwave",BacklashTitan);
            Rule(report,"Move, guard, jump, land",Controls);
            Rule(report,"Chomp, C, E, Rush",Daniel,"rat");
            return report.ToString();
        }
    }
}
