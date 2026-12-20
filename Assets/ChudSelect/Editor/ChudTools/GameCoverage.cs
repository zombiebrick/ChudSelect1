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
                    rule(game);
                }
            }
        }

        static void CheckMap(SharedBattle game,string mode)
        {
            bool lane=mode=="aram",hunt=mode=="titan",training=mode=="training";
            Require(lane || hunt || training,"register map expectations");
            Require(game.Lane==lane && game.Titan==hunt && game.Practice==(training || hunt),"mode flags");
            Require(game.Players.FindAll(q=>q.Champion=="boss").Count==(hunt?1:0),"boss count");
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
            bool wound=false;
            for(int i=0;i<100;i++)
            {
                int serial=game.Claw.DamageSerial;
                game.Step(1f/60,0,0,0,i<55,false,false,0);
                wound|=game.Claw.DamageSerial!=serial && game.Limbs[0].Flash>0 && game.Claw.LastDamage>0;
            }
            Require(wound,"early damage without joint feedback");
            Require(game.Claw.Hp<game.Claw.MaxHp && game.HuntTick<360,"no direct limb damage before tower");
            Step(game,55);
            Require(game.Wound(0)>0 && (game.JointLift(0)>0 || game.Severed(0) && game.Limbs[0].Hp==0),"joint neither flinched nor broke");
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

        static void JumpTitan(SharedBattle game)
        {
            var p=game.Me;
            if(!game.Titan)return;
            Require(game.HuntTick==-SharedBattle.Prelude,"prelude");
            for(int i=0;i<360;i++)game.Step(1f/60,1,0,0,false,true,false,0);
            Require(p.X>21 && SharedBattle.InCourt(p.X,p.Z),"extended deck");
            Step(game,game.Impact+94-game.HuntTick);
            p.X=0;
            Step(game,game.Impact-game.HuntTick-32);
            Require(game.AimX==0,"lock on");
            p.X=2;Step(game,32);
            Require(game.AimX==0 && game.Exposed,"last dodge");
            game.Step(1f/60,0,0,0,false,false,true,0);
            Step(game,5);
            Require(game.Exposed && p.Y>0,"jump beside exposed claw");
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
            Require(p.Deck<-.9f && Math.Abs(p.Deck-game.ScarHeight(p.X,p.Z))<.01f,"failed to land inside ruined keep crater");
            for(int i=0;i<32;i++)game.Step(1f/60,-1,0,0,false,true,false,0);
            Require(game.Pattern==3 && game.AimX<p.X-1,"dive must lead a sprint");
            Step(game,-game.Age-32);
            Require(game.SlamRadius>6 && game.Danger(game.AimX+game.SlamRadius-.02f,game.AimZ)
                && !game.Danger(game.AimX+game.SlamRadius+.02f,game.AimZ),"dive radius disagrees with strike");
            float locked=game.AimX;
            for(int i=0;i<16;i++)game.Step(1f/60,1,0,0,false,true,false,0);
            Require(game.AimX==locked,"dive turned after lock");
        }

        static void ScarStair(SharedBattle game)
        {
            if(!game.Titan)return;
            Step(game,140-game.HuntTick);
            var p=game.Me;
            game.Scars.Add(new SharedBattle.Scar{X=0,Z=10,Radius=5,Tick=game.HuntTick});
            p.X=0;p.Z=9.9f;p.Deck=game.ScarHeight(0,p.Z);
            for(int i=0;i<80 && p.Z<21;i++)game.Step(1f/60,0,1,0,false,true,false,0);
            Require(p.Deck>=5,"fell through choir stairs from crater");
        }

        static void CatchTitan(SharedBattle game)
        {
            if(!game.Titan)
            {
                Require(game.Claw==null && !game.Catching && !game.Exposed && game.Scars.Count==0,"hunt leaked into another mode");
                return;
            }
            var p=game.Me;
            Step(game,game.Impact+94-game.HuntTick);
            Require(game.Scars.Count==1 && game.Scars[0].Tick==360 && game.ScarHeight(-23,13)<-1 &&
                    game.ScarHeight(-18.2f,13)>.39f,"bell tower strike left no lasting crater or rim");
            Step(game,game.Impact-game.HuntTick-20);
            float before=p.Hp;
            for(int i=0;i<20;i++)game.Step(1f/60,0,0,0,false,false,false,0,guard:true);
            Require(game.Catching && game.Catcher==p.Id && p.Defending && p.ClashPartner==0,"titan bind");
            Require(game.Scars.Count==1,"caught sweep cut the ground");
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
            int previousScars=game.Scars.Count;
            game.Step(1f/60,0,0,0,false,false,false,0,guard:true);
            Require(!game.SweepAttack && game.Catching && p.ClashTicks>0,"overhead catch");
            Require(game.Scars.Count==previousScars,"caught overhead cut the ground");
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
            Rule(report,"Hunt retry requires a result",game=>{
                Require(!game.RetryHunt(),"active match restarted");
                if(!game.Titan)return;
                game.BeginProcession(true);
                Require(!game.EnteringCourt && game.HuntTick==112,"rematch repeated procession");
                game.Me.Hp=1;
                Step(game,500);
                Require(game.Winner==1 && game.RetryHunt() && !game.RetryHunt(),"wipe must allow exactly one restart");
            });
            Rule(report,"Q cast",Primary);
            Rule(report,"Jump beside exposed claw",JumpTitan);
            Rule(report,"Choir ascent from crater",ScarStair);
            Rule(report,"Catch sweep and overhead",CatchTitan);
            Rule(report,"Ward traversal and debris",DistrictTitan);
            Rule(report,"Climb keep and miss catch by one tick",KeepTitan);
            Rule(report,"Escalation and walk-on pincer",b=>{
                if(!b.Titan)return;
                var p=b.Me;
                for(int n=0;n<1700 && !b.BridgeDown && b.Winner<0;n++)
                    b.Step(1f/60,0,0,-28,n>615 && n%46<12,false,false,0);
                Require(b.BridgeDown && p.Hp>0,"no reachable overhead");
                float x=b.Claw.X,z=b.Claw.Z;
                for(int i=0;i<35;i++)b.Step(1f/60,b.Side,0,0,false,true,false,0);
                Require(p.RidingTine && p.Deck-b.AimY>3,"failed to walk up the tine");
                Require(x==b.Claw.X && z==b.Claw.Z,"one climber moved the shared claw");
                p.Venom=3;
                for(int i=0;i<90 && p.Venom>0;i++)
                    b.Step(1f/60,0,0,90*b.Side,i<12,false,false,0);
                Require(p.Venom==0,"loaded strike failed");
            });
            Rule(report,"Primary strike along the extended pincer",b=>{
                if(!b.Titan)return;
                for(int n=0;n<1800 && !(b.Exposed && b.SweepAttack && b.Age>=10);n++)Step(b,1);
                var p=b.Me;
                float hp=b.Claw.Hp;
                double angle=(b.Heading-b.Side*8)*Math.PI/180;
                p.X=b.AimX+21*b.Side*(float)Math.Cos(angle)+2*(float)Math.Sin(angle);
                p.Z=b.AimZ+21*b.Side*(float)Math.Sin(angle)-2*(float)Math.Cos(angle);
                p.Deck=b.WalkingFloor(p.X,p.Z);
                for(int i=0;i<90 && b.Exposed && b.Claw.Hp==hp;i++)
                    b.Step(1f/60,0,0,(float)(-angle*180/Math.PI),i<12,false,false,0);
                Require(b.Claw.Hp<hp,"blade refused flank damage");
                foreach(var limb in b.Limbs)Require(limb.Flash<=0,"flank check overlapped joint");
            });
            Rule(report,"Hillside, drainage and impact",game=>{
                if(!game.Titan)return;
                foreach(int side in new[]{-1,1})
                {
                    Require(game.WalkingFloor(side*9,-3)<-1,"dry ditch filled");
                    Require(game.WalkingFloor(side*24,5)>3,"bank missing");
                    float crest=game.WalkingFloor(side*6,20);
                    Require(crest>5.8f && crest<=6,"choir inaccessible");
                    game.Scars.Add(new SharedBattle.Scar{X=side*6,Z=20,Radius=6,Tick=1});
                    Require(game.WalkingFloor(side*6,20)<crest-1,"hill immune to impact");
                }
            });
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
