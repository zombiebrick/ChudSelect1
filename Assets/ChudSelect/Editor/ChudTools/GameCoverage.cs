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

        // Grant cards through the same snapshot path a guest uses, then run the real host simulation.
        static void Grant(BattlePlayer p,params AugmentKind[] kinds)
        {
            var stream=new System.IO.MemoryStream();
            var w=new System.IO.BinaryWriter(stream);
            w.Write(7u);
            int count=0;
            foreach(var kind in kinds){w.Write((ushort)Array.Find(AramAugmentCatalog.All,c=>c.Kind==kind).Id);count++;}
            for(;count<AramAugments.Slots;count++)w.Write((ushort)0);
            stream.Position=0;
            p.Augments.Read(new System.IO.BinaryReader(stream));
        }

        static float Walk(SharedBattle game,int ticks)
        {
            var p=game.Me;
            float x=p.X,z=p.Z;
            for(int i=0;i<ticks;i++)game.Step(1f/60,0,1,0,false,false,false,0);
            return (float)Math.Sqrt((p.X-x)*(p.X-x)+(p.Z-z)*(p.Z-z));
        }

        static void AugmentPace(SharedBattle game)
        {
            if(!game.Lane)return;
            var p=game.Me;
            // Replace the random opening card with an economy-only card for a clean baseline.
            Grant(p,AugmentKind.BountyHunter);
            Walk(game,90);
            float plain=Walk(game,30);
            Require(plain>1,"hero did not walk "+plain);
            Grant(p,AugmentKind.MobilityBoots,AugmentKind.TimeWarp);
            float hasted=Walk(game,30);
            Require(hasted>plain*1.15f,"movement haste ignored "+plain+" -> "+hasted);
            float before=p.MaxHp;
            Grant(p,AugmentKind.MobilityBoots,AugmentKind.TimeWarp,AugmentKind.GlassCannon);
            Step(game,2);
            Require(Math.Abs(p.MaxHp-before*.7f)<1 && p.Hp<=p.MaxHp,"glass cannon health "+before+" -> "+p.MaxHp);
        }

        static void AugmentBlast(SharedBattle game)
        {
            if(!game.Lane)return;
            var p=game.Me;
            Grant(p,AugmentKind.EclipseVortex);
            BattlePlayer foe=null,ally=null;
            for(int i=0;i<900 && (foe==null || ally==null);i++)
            {
                Step(game,1);
                foe=game.Units.Find(u=>!u.Structure && u.Team!=p.Team && u.Hp>0 && u.Respawn<=0);
                ally=game.Units.Find(u=>!u.Structure && u.Team==p.Team && u.Hp>0 && u.Respawn<=0);
            }
            Require(foe!=null && ally!=null,"no wave");
            // Enter combat, then stand both minions beside the hero for one pulse.
            p.Augments.Take(p,foe,1,true);
            p.Augments.Tick(p);
            Require(p.Augments.Pending==1,"vortex did not pulse");
            foe.X=ally.X=p.X+1;foe.Z=ally.Z=p.Z;
            float foeHp=foe.Hp,allyHp=ally.Hp;
            game.AugmentBlasts();
            Require(foe.Hp<foeHp && ally.Hp==allyHp && p.Augments.Pending==0,"blast "+foeHp+"->"+foe.Hp+" ally "+allyHp+"->"+ally.Hp);
        }

        static void HudPlacement(SharedBattle game)
        {
            Require(game.Me.Hp>0 && CombatHud.Centre==.5f,"live hero and centre aim");
            foreach(float width in new[]{1140f,1540f})
            {
                float centre=width*.5f;
                Require(CombatHud.PlateY(centre,330,width,660)<=264,"health covers centre");
                Require(CombatHud.PlateY(centre-150,330,width,660)==330,"unrelated health moved");
                Require(CombatHud.PlateY(centre,-20,width,660)>=54,"health off screen");
            }
        }

        static void RollFlow(SharedBattle game)
        {
            var p=game.Me;
            for(int i=0;i<35;i++)
            {
                float z=p.Z;
                game.Step(1f/60,0,1,0,false,i>=29,false,0,guard:i==0);
                if(i>=20)Require(p.Z>z+.01f,"roll stopped before run at tick "+i);
            }
            Require(p.RollTicks==0 && p.RollCooldown==26,"roll movement changed recharge");
        }

        static void Controls(SharedBattle game)
        {
            var p=game.Me;
            float z=p.Z;
            for(int i=0;i<6;i++)game.Step(1f/60,0,1,0,false,false,false,0);
            Require(p.Z>z,"forward movement");
            game.Step(1f/60,0,0,0,false,false,false,0,guard:true);
            Require(p.Evading && p.RollTicks==32 && p.RollCooldown==60,"roll onset");
            Step(game,18);
            Require(p.Evading,"early vulnerability");
            Step(game,1);
            Require(!p.Evading && p.RollTicks==13,"roll recovery");
            Step(game,13);
            Require(p.RollTicks==0 && p.RollCooldown==28,"recharge");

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
            var target=game.Players.Find(q=>q.Champion=="dummy");
            if(target!=null){target.X=p.X+3;target.Z=p.Z-1.04f;}
            game.Step(1f/60,0,0,90,false,false,false,1);
            Require(p.Skill==1 && !p.ChompWindup && p.Cd[1]>0,"Chomp must resolve on press");
            if(target!=null)Require(target.Hp<target.MaxHp && p.ChompContact==1,"Chomp ignored crosshair at cast");
            Step(game,10);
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
            Require(game.Brood.Length==SharedBattle.BroodLimit && game.Brood[0].Hp==0,"early hatch");
            Step(game,1);
            var p=game.Me;
            var q=game.Brood[0];
            Require(q.Born==400 && q.Hp>0 && game.Brood[1].Hp>0,"no hatch");
            for(int i=1;i<game.Brood.Length;i++)game.Brood[i].Hp=0;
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
            Require(q.Hp>0 && p.Evading && p.Hp==hp && game.Winner<0,"bite dodge should not counterattack");
            Require(q.Bite==-55 && shell==game.Claw.Hp,"rolling must avoid the bite without dealing damage");
        }

        static void ClawStages(SharedBattle game)
        {
            if(!game.Titan)return;
            var p=game.Me;
            Step(game,game.Impact+94-game.HuntTick);
            Step(game,-game.Age+20);
            Require(!game.SweepAttack && game.Side==1 && game.Exposed && game.BridgeDown,"no stuck vertical strike");
            Require(Array.FindAll(game.Brood,q=>q.Hp>0).Length>=8 && Array.Exists(game.Brood,q=>q.Hp>0 && q.Born==game.Impact+18),"no strike wave");
            Require(!Array.Exists(game.Limbs,q=>q.Hp>0) && game.HookAt==0,"phantom leg");
            // Damage two widely separated regions with ordinary attacks. The
            // first breach must never allow damage through a neighbouring plate.
            for(int phase=0;phase<2;phase++)
            {
                if(phase==1)game.Claw.Hp=1;
                float health=game.Claw.Hp;
                Require(game.RangedPlate(game.PlateX(0),game.AimZ-8,game.Side*45,18)==2 &&
                    game.RangedPlate(game.PlateX(0),game.AimZ-8,game.Side*45,9)<0,"diagonal shot missed or exceeded reach");
                foreach(int section in new[]{6,0})
                {
                    for(int i=0;i<175 && (section==6?game.PlateHealth(section)>0:game.PlateHealth(section)==1);i++)
                    {
                        p.X=game.PlateX(section);p.Z=game.AimZ-1.6f;p.Venom=3;
                        p.Deck=section==6?game.TineTop(26,1.6f):game.WalkingFloor(p.X,p.Z);
                        game.Step(1f/60,0,0,0,i%30<15,false,false,p.Champion=="pickle" && i==0?1:0,click:i%30==0);
                    }
                    Require(Array.Exists(game.Meat,m=>m.Born>0 && m.Plate==6),"no edible wrist fragment");
                    Require(game.PlateHealth(section)<1 && game.PlateHealth(3)==1 && game.PlateHealth(6)==0 && game.ShellOpen,
                        "phase "+phase+" age "+game.Age+" wrong section "+section+" struck "+game.HitPlate+" hp "+game.PlateHealth(section));
                    // A burger burn ticks once on newly exposed tissue during the same simulation tick.
                    float burn=p.Champion=="burger" && game.Claw.Burn>0?.75f:0;
                    Require(game.Claw.Hp+.0001f>=health-burn,"shell overflow "+health+" to "+game.Claw.Hp+" burn "+burn);
                    health=game.Claw.Hp;
                    game.Claw.Burn=0;
                }
                if(phase==1)break;
                game.Claw.Hp=game.Claw.MaxHp*.5f+1;
                for(int i=0;i<130 && !game.Mutating;i++)
                {
                    p.X=game.PlateX(6);p.Z=game.AimZ-1.6f;p.Deck=game.TineTop(26,1.6f);
                    game.Step(1f/60,0,0,0,i%30<15,false,false,0,click:i%30==0);
                }
                Require(game.Mutating && game.SecondClaw && game.Side==-1 && !game.Exposed,"mutation missing");
                Step(game,SharedBattle.MutationTicks-1);
                Require(game.Mutating && game.Claw.Hp==game.Claw.MaxHp*.5f,"transition damage");
                Step(game,1);
                Step(game,-game.Age+20);
                Require(game.Exposed && !game.Mutating && !game.ShellOpen,"mutant not armoured");
            }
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
            Step(game,game.Impact-game.HuntTick-16);
            var p=game.Me;
            p.X=game.AimX+game.SlamRadius+.2f;p.Z=game.AimZ;
            Require(!game.RollCue(p),"cue outside slammed area");
            p.X=game.AimX;
            Require(game.RollCue(p),"roll cue at tip");
            Step(game,24);
            p.X=game.AimX;p.Z=game.AimZ-11;p.Deck=game.WalkingFloor(p.X,p.Z);
            float hp=p.Hp;
            Step(game,6);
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
            Require(game.TargetId==p.Id && !game.SweepAttack,"first hammer lost its target");
            Step(game,-game.Age-21);
            Require(game.AimY==6 && game.RuinTick[1]==0,"raised target lock");
            float hp=p.Hp;
            Step(game,21);
            Require(!game.Catching && p.Hp<hp && game.Claw.Hp==game.Claw.MaxHp,"unanswered strike missed");
            Require(game.RuinTick[1]==game.HuntTick && game.RuinTick[0]==0 && game.RuinTick[2]==0,"wrong keep collapsed");
            Require(SharedBattle.Floor(18,-14,game.RuinTick)==0,"unreachable floor after collapse");
            Step(game,game.ExposureTicks+29-44);
            Require(p.Deck<-.9f && Math.Abs(p.Deck-game.ScarHeight(p.X,p.Z))<.01f,"failed to land inside ruined keep crater");
            for(int i=0;i<44;i++)game.Step(1f/60,-1,0,0,false,true,false,0);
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

        static void RollTitan(SharedBattle game)
        {
            if(!game.Titan){Require(game.Claw==null && !game.Catching,"hunt leaked");return;}
            var p=game.Me;
            Step(game,game.Impact+94-game.HuntTick);
            Require(game.Scars.Count==1 && game.ScarHeight(-23,13)<-1 &&
                    game.ScarHeight(-18.2f,13)>.39f,"bell tower crater and rim");
            Step(game,-game.Age-12);
            float hp=p.Hp, shell=game.Claw.Hp;
            for(int i=0;i<12;i++)game.Step(1f/60,game.Side,0,0,false,false,false,0,guard:true);
            Require(!game.Catching && p.Evading && game.Exposed && game.Scars.Count>1,"roll must let the slam land");
            Require(p.Hp>=hp && game.Claw.Hp==shell,"roll damage or counterattack");
            for(int i=0;i<61;i++)game.Step(1f/60,0,0,0,false,false,false,0,guard:true);
            Require(!p.Evading && p.RollTicks==0 && p.RollCooldown==0,"held roll repeated");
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
            Rule(report,"ARAM augments change pace and health on the host",AugmentPace);
            Rule(report,"ARAM augment blasts hit enemies only",AugmentBlast);
            Rule(report,"Q cast",Primary);
            Rule(report,"Jump beside exposed claw",JumpTitan);
            Rule(report,"Choir ascent from crater",ScarStair);
            Rule(report,"Roll through a slam",RollTitan);
            Rule(report,"Ward traversal and debris",DistrictTitan);
            Rule(report,"Climb keep and take a direct hit",KeepTitan);
            Rule(report,"Escalation and walk-on pincer",b=>{
                if(!b.Titan)return;
                var p=b.Me;
                for(int n=0;n<1700 && !b.BridgeDown && b.Winner<0;n++)
                    b.Step(1f/60,0,0,-28,false,false,false,0);
                Require(b.BridgeDown && p.Hp>0,"no reachable overhead");
                float x=b.Claw.X,z=b.Claw.Z;
                for(int i=0;i<50 && (!p.RidingTine || p.Deck-b.AimY<=3);i++)b.Step(1f/60,b.Side,0,0,false,true,false,0);
                Require(p.RidingTine && p.Deck-b.AimY>3,"failed to walk up the tine "+p.X+","+p.Z+" y="+p.Deck+" aim="+b.AimX+","+b.AimZ+" y="+b.AimY);
                Require(x==b.Claw.X && z==b.Claw.Z,"one climber moved the shared claw");
                // Isolate expenditure from a cleave reloading venom on the same tick.
                foreach(var larva in b.Brood)larva.Hp=0;
                float before=b.ShellHealth;
                p.Venom=3;
                for(int i=0;i<90 && p.Venom>0;i++)
                    b.Step(1f/60,0,0,90*b.Side,i<12,false,false,0);
                Require(p.Venom==0 && b.ShellHealth<before,"loaded strike failed "+p.Venom+" shell "+b.ShellHealth);
            });
            Rule(report,"Melee requires vertical contact with the pincer",b=>{
                if(!b.Titan || b.Me.Champion=="burger" || b.Me.Champion=="crab")return;
                Step(b,b.Impact+94-b.HuntTick);
                Step(b,-b.Age+25);
                var p=b.Me;
                foreach(float floor in new[]{b.AimY-10,b.TineTop(26)+5,b.TineTop(26,1.6f)})
                {
                    for(int i=0;i<85 && b.PlateHealth(6)==1;i++)
                    {
                        p.X=b.PlateX(6);p.Z=b.AimZ-1.6f;p.Deck=floor;
                        b.Step(1f/60,0,0,0,i<15,false,false,0,click:i==0);
                    }
                    Require((b.PlateHealth(6)<1)==(Math.Abs(floor-b.TineTop(26,1.6f))<.001f),"vertical hit mismatch at "+floor+" hp "+p.Hp+" age "+b.Age+" plate "+b.PlateHealth(6)+" riding "+p.RidingTine);
                }
            });
            Rule(report,"Primary strike along the extended pincer",b=>{
                if(!b.Titan)return;
                Step(b,b.Impact+94-b.HuntTick);
                Step(b,-b.Age+25);
                var p=b.Me;
                float hp=b.Claw.Hp;
                p.X=b.AimX+13*b.Side;
                p.Z=b.AimZ-2;
                p.Deck=b.WalkingFloor(p.X,p.Z);
                for(int i=0;i<90 && b.Exposed && b.Claw.Hp==hp;i++)
                    b.Step(1f/60,0,0,0,i<12,false,false,0);
                Require(b.PlateHealth(3)<1 && b.PlateHealth(0)==1,"blade refused flank damage");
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
            Rule(report,"Hatch, evade, roll past bite",BiteTitan);
            Rule(report,"Independent plates, flesh and mutation",ClawStages);
            Rule(report,"Stone pier blocks a roll but leaves the underpass open",game=>{
                if(!game.Titan)return;
                Step(game,140-game.HuntTick);
                var p=game.Me;
                p.X=12;p.Z=-10.53f;p.Deck=game.ScarHeight(p.X,p.Z);
                for(int i=0;i<40;i++)
                    game.Step(1f/60,1,0,90,false,true,false,0,guard:i==0);
                Require(p.X<=12.45f && p.X>=11.99f,"rolled through east pier "+p.X);
                p.X=12;p.Z=-14;p.Deck=game.ScarHeight(p.X,p.Z);
                for(int i=0;i<54;i++)game.Step(1f/60,1,0,90,false,true,false,0);
                Require(p.X>16 && p.Deck<1,"closed arch "+p.X+" deck "+p.Deck);
            });
            Rule(report,"Wall approach requires a deliberate jump",game=>{
                if(!game.Titan)return;
                Step(game,140-game.HuntTick);
                var p=game.Me;
                p.X=3.5f;p.Z=23;p.Deck=6;
                for(int i=0;i<55;i++) game.Step(1f/60,0,1,0,false,true,false,0);
                Require(p.Deck<=6.01f && p.Z<25.9f,"walked onto facade");
                p.X=2.8f;p.Z=19;p.Deck=game.ScarHeight(p.X,p.Z);
                float baseY=p.Deck;
                for(int i=0;i<45;i++)game.Step(1f/60,1,0,90,false,true,false,0);
                Require(p.X<4 && p.Deck<baseY+1,"walked up vertical bank "+p.X);
                p.X=2.8f;p.Z=16;p.Deck=game.ScarHeight(p.X,p.Z);
                for(int i=0;i<42;i++)game.Step(1f/60,.34f,.9404f,20,false,true,false,0);
                Require(p.Deck<3,"diagonal walk bypassed steep bank "+p.Deck);
            });
            Rule(report,"Walk both hollows without losing heading or life",game=>{
                if(!game.Titan)return;
                Step(game,140-game.HuntTick);
                var p=game.Me;
                foreach(int side in new[]{-1,1})
                {
                    p.X=side*4;p.Z=side<0?4:-6;p.Deck=game.WalkingFloor(p.X,p.Z);
                    float z=p.Z,hp=p.Hp;
                    for(int i=0;i<80 && side*p.X<11;i++)
                    {
                        float x=p.X,y=p.Deck;
                        game.Step(1f/60,side,0,side*90,false,true,false,0);
                        float dx=p.X-x,dy=p.Deck-y;
                        Require(Math.Abs(p.Z-z)<.01f && dx*dx+dy*dy<.095f,"lateral drift or surface speed spike");
                    }
                    Require(p.Hp==hp && game.Winner<0 && side*p.X>10,"unwalkable hollow "+p.X);
                }
            });
            Rule(report,"Ground attacks require contact",CourtPrimary);
            Rule(report,"Uncaught claw shockwave",BacklashTitan);
            Rule(report,"Health and crosshair clearance",HudPlacement);
            Rule(report,"Forward travel holds camera bearing",game=>{
                var p=game.Me;
                if(game.Titan)Step(game,140-game.HuntTick);
                float x=p.X,z=p.Z;
                for(int i=0;i<12;i++)game.Step(1f/60,0,1,0,false,false,false,0);
                Require(p.Z>z && Math.Abs(p.X-x)<.001f,"strafe on forward input");
            });
            Rule(report,"Move, roll, jump, land",Controls);
            Rule(report,"Roll into run and sprint",RollFlow);
            Rule(report,"Chomp, C, E, Rush",Daniel,"rat");
            return report.ToString();
        }
    }
}
