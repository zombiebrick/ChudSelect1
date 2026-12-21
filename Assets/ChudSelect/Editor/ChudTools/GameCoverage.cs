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

        // Parody League shop: ten finished items per class, boots upgrade in place
        // and ability power items raise every champion's ability damage.
        static void AramShop(SharedBattle game)
        {
            if(!game.Lane)return;
            var p=game.Me;
            for(int role=1;role<5;role++)
            {
                int count=0;
                for(int id=1;id<AramItems.All.Length;id++)if(AramItems.Class(id)==role)count++;
                Require(count==10,"class "+role+" has "+count+" items");
            }
            Require(SharedBattle.Market(p),"spawn is not a shop");
            p.Build.Gold=9000;
            Require(game.Request(0,57) && p.Build.Owns(57) && p.Build.Haste==8,"boots");
            Require(game.Request(0,61) && p.Build.Owns(61) && !p.Build.Owns(57) && p.Build.Haste==12,"boots upgrade");
            float before=p.Build.Deal(100,2,1);
            Require(game.Request(0,27) && p.Build.Owns(27),"Rabadon's Deathcap");
            float after=p.Build.Deal(100,2,1);
            // Daniel's and Ben's E are pure physical; every other kit's E scales with ability power.
            bool physicalE=p.Champion=="rat" || p.Champion=="burger";
            Require(physicalE?after>=before:after>before*1.1f,"ability power ignored "+before+" -> "+after);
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
            if(p.Champion=="zombiebrick")game.Step(1f/60,0,0,0,true,false,false,0,click:true);
            int before=p.Cast;
            Step(game,8,1);
            // Upheaval is encoded as blade stroke 5. The embedded follow-up uses Skill 1.
            Require(p.Cast>before && p.Skill==(p.Champion=="pickle"?5:p.Champion=="zombiebrick"?3:1),"Q onset");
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
            Step(game,SharedBattle.ScoutTick-1-game.HuntTick);
            Require(game.Brood.Length==SharedBattle.BroodLimit && game.Brood[0].Hp==0,"early hatch");
            Step(game,1);
            var p=game.Me;
            var q=game.Brood[0];
            Require(q.Born==SharedBattle.ScoutTick && q.Hp>0 && game.Brood[1].Hp>0,"no hatch");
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
            Step(game,400-game.HuntTick);
            Require(Array.Exists(game.Brood,larva=>larva.Hp>0 && larva.Born==400),"west tower wave missing");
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
            for(int phase=0;phase<3;phase++)
            {
                Require(!game.BareEnough && !game.BlueCellsVisible,"early bare claw");
                // Stage the same ready Q on each hand. The four-second
                // reaction pauses ability cooldowns between green rounds.
                game.WorkshopReadyQ();
                float health=game.Claw.Hp;
                Require(game.RangedPlate(game.PlateX(0),game.AimZ-8,game.Side*45,18)==2 &&
                    game.RangedPlate(game.PlateX(0),game.AimZ-8,game.Side*45,9)<0,"diagonal shot missed or exceeded reach");
                foreach(int section in new[]{6,0})
                {
                    for(int i=0;i<175 && (section==6?game.PlateHealth(section)>0:game.PlateHealth(section)==1);i++)
                    {
                        p.X=game.PlateX(section);p.Z=game.AimZ-1.6f;p.Venom=3;
                        p.Deck=section==6?game.TineTop(26,1.6f):game.WalkingFloor(p.X,p.Z);
                        game.Step(1f/60,0,0,0,i%30<15,false,false,p.Champion=="pickle" && i==0?1:0,click:i%30==0,sight:new SightLine(60,0,.8f));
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
                if(phase==2)break;
                // Six stripped supports are insufficient even with a local breach.
                Require(!game.Mutating && !game.BareEnough,"one puncture skipped the shell");
                for(int j=0;j<8;j++)game.WorkshopPlate(j,j<6?0:j==6?.001f:1);
                Require(!game.BareEnough,"mutation before seventh support");
                for(int i=0;i<130 && !game.Mutating && !game.Reacting;i++)
                {
                    // Continue attacking from the tip. With six broken
                    // supports, the next hit must spread to the seventh.
                    p.X=game.PlateX(0);p.Z=game.AimZ-1.6f;p.Deck=game.WalkingFloor(p.X,p.Z);
                    p.Venom=3;
                    game.Step(1f/60,0,0,0,i%30<15,false,false,0,click:i%30==0);
                }
                if(phase==0)
                {
                    Require(game.Reacting && game.SecondGreen && game.Side==-1 && !game.SecondClaw,"first hand skipped anger");
                    Step(game,SharedBattle.ReactionTicks);
                    Require(!game.Reacting && game.Side==-1 && !game.ShellOpen,"second green not fresh");
                    Step(game,20-game.Age);
                    Require(game.Exposed && game.GreenMask(1,6)!=0,"first wrist lost damage");
                    continue;
                }
                Require(game.Mutating && game.SecondClaw && game.Side==-1 && !game.Exposed,
                    "mutation missing at age "+game.Age+" hp "+p.Hp+" plate "+game.PlateHealth(6));
                Require(game.MutationCinematic,"missing mutation cut");
                int scars=game.Scars.Count;
                int prior=game.Me.Champion=="pickle"?game.HuntTick:0;
                if(prior!=0)game.RuinTick[11]=prior;
                Step(game,SharedBattle.HardenStart);
                Require(game.MoltFrame==44 && game.MutationCinematic,"dual regrowth missed the scarred claw close-up");
                Step(game,SharedBattle.BellCrash-1-SharedBattle.HardenStart);
                Require(game.MoltFrame<84 && game.MutationCinematic,"early jaw closure");
                Step(game,1);
                Require(game.MoltFrame==84 && game.RuinTick[11]==(prior==0?game.HuntTick:prior),"bell out of sync with jaw");
                Require(game.Scars.Count==scars+1 && game.Scars[scars].Tick==game.HuntTick &&
                    game.Scars[scars].Radius==SharedBattle.NaveRadius && game.RuinTick[12]>0 && game.ScarHeight(13,13)<SharedBattle.Relief(13,13)-1,"missing belfry crater");
                Step(game,SharedBattle.MutationHandoff-2-game.MutationAge);
                for(int i=0;i<3;i++)game.Step(1f/60,0,0,0,false,false,false,0,guard:true);
                Require(p.RollTicks==0,"holding guard through the cut spent a roll");
                Require(!game.MutationCinematic && game.Mutating && game.MoltFrame==133,"bell or camera handoff missing");
                float origin=p.X;
                for(int i=0;i<18;i++)game.Step(1f/60,-1,0,-90,false,false,false,0);
                Require(p.X<origin-.25f,"unable to reposition during mutation");
                Step(game,SharedBattle.MutationTicks-1-game.MutationAge);
                Require(game.Mutating && game.Claw.Hp==game.Claw.MaxHp*.5f,"transition damage");
                Step(game,1);
                Require(!game.SweepAttack && game.Pattern==3 && game.Age==-SharedBattle.HammerWindup && game.MoltFrame==210,"missing charged hammer");
                Step(game,-game.Age-SharedBattle.LockLead);
                float previous=game.HammerTip.Y,speed=0;
                Require(previous>game.AimY+60,"hammer not above arena");
                while(game.Age< -10)
                {
                    Step(game,1);
                    float delta=previous-game.HammerTip.Y;
                    Require(delta>speed && Math.Abs(game.HammerTip.X-game.AimX)<.01f && Math.Abs(game.HammerTip.Z-game.AimZ)<.01f,"hammer drifted or stalled");
                    speed=delta;previous=game.HammerTip.Y;
                }
                game.Step(1f/60,0,-1,180,false,false,false,0,guard:true);
                Step(game,29);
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
            Rule(report,"Appearance panel yields to other overlays and death",game=>{
                Require(CombatHud.CanStyle(game,false) && !CombatHud.CanStyle(game,true),"appearance ownership");
                game.Me.Hp=0;
                Require(!CombatHud.CanStyle(game,false),"appearance blocked respawn UI");
            });
#if UNITY_EDITOR
            Rule(report,"Orbit follows input immediately while falls and obstructions ease",game=>{
                foreach(int hz in new[]{30,60,120})
                {
                    var rig=new ChampionOrbit.FreeLook();
                    float yaw=350,pitch=0,zoom=game.Titan?11.5f:7.6f;
                    rig.Reset(yaw,pitch,zoom);
                    float dt=1f/hz;
                    rig.Target(10,90);
                    rig.ApplyLook(ref yaw,ref pitch);
                    Require(yaw==10 && pitch==84,"first input or upper pitch clamp");
                    rig.Target(150,70);
                    rig.ApplyLook(ref yaw,ref pitch);
                    Require(yaw==150 && pitch==70,"flick lag");
                    rig.Target(-45,-80);
                    rig.ApplyLook(ref yaw,ref pitch);
                    Require(yaw==-45 && pitch==-35,"reversal or lower pitch clamp");
                    rig.AdvanceZoom(ref zoom,dt);
                    rig.ApplyLook(ref yaw,ref pitch);
                    Require(yaw==-45 && pitch==-35,"drift after release");
                    var settings=new ChampionOrbit.Settings();
                    rig.Arm(10,settings,dt);
                    float inside=0;
                    for(int i=0;i<hz/10;i++)inside=rig.Arm(3,settings,dt);
                    Require(inside>3 && inside<4,"arm did not contract");
                    float outside=0;
                    for(int i=0;i<hz/10;i++)outside=rig.Arm(10,settings,dt);
                    Require(outside>inside && outside<5,"arm released abruptly");
                    rig.Follow(UnityEngine.Vector3.zero,settings.followSmoothTime,dt);
                    var moved=rig.Follow(UnityEngine.Vector3.one,settings.followSmoothTime,dt);
                    Require(moved.x==1 && moved.z==1 && moved.y>0 && moved.y<.25f,"vertical-only follow");
                    float drop=rig.Follow(UnityEngine.Vector3.down*6,settings.followSmoothTime,dt).y;
                    Require(drop>-6 && drop<1,"fall snapped");
                    for(int i=0;i<hz;i++)drop=rig.Follow(UnityEngine.Vector3.down*6,settings.followSmoothTime,dt).y;
                    Require(Math.Abs(drop+6)<.01f,"landing did not settle");
                }
            });
#endif
            Rule(report,"Solo hunt pause, flight protection and damage recovery",game=>{
                game.InspectHunt(true,true,true);
                if(!game.Titan){
                    Require(!game.HuntPaused && !game.Flying && !game.GodMode,"tools outside Titan Hunt");
                    return;
                }
                Require(game.SoloHunt && game.HuntPaused && game.GodMode && game.Flying,"solo tools unavailable");
                game.BeginProcession(true);
                int tick=game.HuntTick;
                float z=game.Me.Z;
                game.Step(.2f,0,1,0,true,true,true,1);
                Require(game.Me.Z==z && game.HuntTick==tick,"pause leaked input");
                game.Me.Hp=1;
                game.InspectHunt(false,false,true);
                Step(game,500);
                Require(game.Winner<0 && game.Me.Hp>0 && game.HuntTick>tick,"flight not protected");
                game.InspectHunt(false,true,false);
                Step(game,400);
                Require(game.Winner<0 && game.Me.Hp>0,"god mode failed");
                game.InspectHunt(false,false,false);
                game.Me.Hp=1;
                // Isolate protection removal from the ten-second resurrection buff.
                if(game.Me.Champion=="zombiebrick")game.Me.Cd[2]=18;
                Step(game,720);
                Require(game.Winner==1,"damage did not resume");
            });
            Rule(report,"Steer through the twenty second Titan entrance",game=>{
                game.BeginProcession();
                if(!game.Titan){Require(!game.EnteringCourt && !game.MutationCinematic,"unexpected cinematic");return;}
                Require(game.EnteringCourt && game.HuntTick==-1088 && game.Me.Z==-42,"wrong gate");
                var p=game.Me;
                float start=p.X;
                for(int i=0;i<20;i++)game.Step(1f/60,1,0,0,false,false,false,0);
                Require(p.X>start+.5f && p.Z>-42,"procession ignores steering");
                Step(game,130);
                Require(Math.Abs(p.Z+28)<.01f,"wrong passage pace");
                Step(game,150);
                Require(game.HuntTick==-788 && p.Z==-14,"late arrival at courtyard");
                foreach(int beat in new[]{SharedBattle.RidgeShot,SharedBattle.FirstRise,SharedBattle.FirstRise+SharedBattle.RiseStagger,SharedBattle.SecondRise,SharedBattle.CrownShot})
                {
                    Step(game,beat-game.HuntTick);
                    int side=beat==SharedBattle.FirstRise?-1:0;
                    Require(game.HuntTick==beat && SharedBattle.RisingSide(game.HuntTick)==side &&
                        game.EnteringCourt && !game.ClawInReach && game.Strike==0,"early attack during mountain reveal");
                }
                Step(game,111-game.HuntTick);
                Require(game.EnteringCourt && p.Z==-14,"missed courtyard");
                game.Step(1f/60,0,1,0,false,false,false,0,guard:true);
                Require(!game.EnteringCourt && game.HuntTick==112,"late handoff");
                game.Step(1f/60,0,1,0,false,false,false,0,guard:true);
                Require(p.Z>-14 && p.RollTicks==0,"first stride blocked or entrance spent a roll");
            });
            Rule(report,"Hunt retry requires a result",game=>{
                Require(!game.RetryHunt(),"active match restarted");
                if(!game.Titan)return;
                game.BeginProcession(true);
                Require(!game.EnteringCourt && game.HuntTick==112,"rematch repeated procession");
                game.Me.Hp=1;
                if(game.Me.Champion=="zombiebrick")game.Me.Cd[2]=18;
                Step(game,500);
                Require(game.Winner==1 && game.RetryHunt() && !game.RetryHunt(),"wipe must allow exactly one restart");
            });
            Rule(report,"Brickmancer shared dream clock ends with the buff",game=>{
                var p=game.Me;
                if(game.Titan)Step(game,1-game.HuntTick);
                Step(game,1,2);
                Require(p.Overdrive && p.MusicAge<.02f,"missing activation");
                Step(game,60);
                Require(p.Overdrive && Math.Abs(p.MusicAge-1)<.03f,"dream drift");
                p.Buff=.01f;Step(game,2);
                Require(!p.Overdrive,"lingering public aura");
            },"zombiebrick");
            Rule(report,"Brickmancer gait and landing preserve combat timing",game=>{
                var p=game.Me;
                if(game.Titan)Step(game,1-game.HuntTick);
                game.Step(1f/60,0,1,0,false,false,false,0);
                Require(p.Speed==8,"walk pace");
                game.Step(1f/60,0,1,0,false,true,true,0);
                Require(p.Speed==12,"sprint pace");
                Step(game,22);
                Require(p.Y>1 && p.SurfTicks==0,"jump apex");
                Step(game,34);
                Require(p.Y==0 && p.Bricks==20 && p.Cd[0]==0,"landing");
            },"zombiebrick");
            Rule(report,"Brick Surf keeps its board and does not fire on jump",game=>{
                if(game.Titan)Step(game,1-game.HuntTick);
                var p=game.Me;
                Step(game,1,3);
                for(int i=0;i<4;i++)game.Step(1f/60,0,0,0,true,false,false,0,holdQ:true);
                Step(game,1);
                Require(p.FieldCount==18 && p.SurfTicks>0 && p.Bricks==17,"short click");
                Step(game,30); // Let the previous short click finish its attack cooldown.
                game.Step(1f/60,0,0,0,false,false,true,0);
                Step(game,5);
                Require(p.Y>0 && p.SurfTicks>0 && p.FieldCount==18 && p.Bricks==17,"lost board or fired on jump");
                for(int i=0;i<14;i++)game.Step(1f/60,0,.45f,0,true,false,false,0,holdQ:true);
                Require(p.Y>0 && p.SurfTicks>0 && p.FieldCount==18 && p.StormCharge==14,"airborne road or interrupted charge");
                Step(game,40);
                Require(p.Y==0 && p.SurfTicks>0 && p.FieldCount>18,"landing or release");
            },"zombiebrick");
            Rule(report,"Brick Surf carries a held attack and Q gathers the road",game=>{
                var p=game.Me;
                if(game.Titan)Step(game,1-game.HuntTick);
                Step(game,1,3);
                Require(p.SurfTicks>0 && p.Bricks==18,"C failed to mount");
                for(int i=0;i<30;i++)game.Step(1f/60,.5f,0,0,true,false,false,0,holdQ:true);
                int road=p.FieldCount;
                Require(road>12 && p.StormCharge==30 && p.SurfTicks>0,"missing paving or held shot");
                Step(game,1);
                Require(p.FieldCount==road+630 && p.SurfTicks>0,"lost road or early dismount");
                Step(game,1,1);Step(game,24);
                Require(p.BoulderCount==road+631 && p.SurfTicks==0 && p.Bricks==20,"Q missed road");
            },"zombiebrick");
            Rule(report,"Zombie Brick holds past full charge and pays once on release",game=>{
                if(!game.Practice || game.Titan)return;
                var p=game.Me;
                for(int i=0;i<120;i++)game.Step(1f/60,0,0,0,true,false,false,0,holdQ:true);
                Require(p.StormCharge==90 && p.Bricks==20 && p.FieldCount==0 && p.Cd[1]==0,"early storm");
                game.Step(1f/60,0,0,90,false,false,false,0);
                Require(p.StormCharge==0 && p.StormPower==90 && p.StormCenter.X>p.X+4 && p.Bricks==17 && p.FieldCount==930,"release or retarget");
                Step(game,8);
                Require(p.FieldCount==930 && p.Bricks==17,"double debit");
            },"zombiebrick");
            Rule(report,"Zombie Brick aims the storm and recalls every wave",game=>{
                if(!game.Practice || game.Titan)return;
                var p=game.Me;
                var dummy=game.Players.Find(a=>a.Champion=="dummy");
                dummy.X=p.X+1;dummy.Z=p.Z+17;
                int hits=p.Hits;
                for(int i=0;i<10;i++)game.Step(1f/60,0,0,0,true,false,false,0,holdQ:true);
                game.Step(1f/60,0,0,0,false,false,false,0,sight:new SightLine(5,1,1.48f));
                Require(Math.Abs(p.StormCenter.Y-dummy.Z)<.1f && Math.Abs(p.StormCenter.X-dummy.X)<.01f &&
                    p.FieldCount==530 && p.Bricks==17,"LMB ignored crosshair");
                Step(game,43);
                Require(p.Hits==hits,"storm landed before flight");
                Step(game,41);
                Require(p.Hits==hits+3,"three targeted rain waves");
                Step(game,1,1);Step(game,24);
                Require(p.BoulderCount==531 && p.BoulderReady,"storm recall mass");
            },"zombiebrick");
            Rule(report,"Zombie Brick unlimited throws after armour runs out",game=>{
                var p=game.Me;
                foreach(int level in new[]{20,15,10,5,1})
                {
                    p.Bricks=level;
                    p.Cd[0]=0;
                    float before=p.BrickFactor,hp=p.Hp;
                    game.Step(1f/60,0,0,0,true,false,false,0,click:true);
                    Require(p.Bricks==level-1 && p.BrickFactor>before,"release from "+level);
                    Require(Math.Abs(p.Cd[0]-.48f)<.001f,"auto tempo");
                    Require(p.Hp==hp,"spend damaged owner");
                }
                Require(p.Bricks==0 && p.BrickFactor==1 && p.TabReady && p.TabDown==0 && p.Deaths==0,"empty armour preserves Tab");
                int casts=p.Cast;
                for(int i=0;i<24;i++)
                {
                    p.Cd[0]=0;
                    game.Step(1f/60,0,0,180,true,false,false,0,click:true);
                }
                Require(p.Cast==casts+24 && p.Bricks==0 && p.FieldCount==29*BattlePlayer.AutoPieces && p.Hp>0,"empty armour blocked throws");
                Step(game,1,1);
                Require(p.BrickRecall==24,"free recall at zero");
                Step(game,24);
                Require(p.Bricks==20 && p.Hp>0 && p.TabReady && p.BoulderReady && p.BoulderCount==29*BattlePlayer.AutoPieces,"rebuilt");
            },"zombiebrick");
            Rule(report,"Zombie Brick mass recall and second Q",game=>{
                var p=game.Me;
                if(game.Titan)Step(game,1-game.HuntTick); // Opening cinematics protect the courtyard.
                p.Bricks=0;
                p.FieldCount=2048;
                for(int i=0;i<p.FieldCount;i++)p.BrickPoints[i]=new System.Numerics.Vector2(p.X,p.Z);
                Step(game,1,1);
                Step(game,30);
                Require(p.BoulderReady && p.BoulderCount==2048 && p.FieldCount==0 && p.Bricks==20 &&
                        p.Cd[1]<=0 && p.BlastRadius>11 && p.BoulderRadius>2.9f,"charged meteor");
                Step(game,1,1);
                Require(p.BoulderTicks==36 && !p.BoulderReady && p.Cd[1]>7 && p.Bricks==20,"recast");
                var q=game.Players.Find(u=>u.Champion=="dummy");
                if(q!=null){q.X=p.BoulderPoint.X;q.Z=p.BoulderPoint.Y;}
                int hits=p.Hits;
                Step(game,35);
                Require(p.BoulderTicks==1 && p.BlastTicks==0 && p.Hits==hits,"early meteor");
                Step(game,1);
                Require(p.BoulderTicks==0 && p.BlastTicks==45 && (q==null || p.Hits>hits),"meteor missed");
                if(game.Titan)Require(game.Scars.Exists(s=>s.X==p.BoulderPoint.X &&
                    s.Z==p.BoulderPoint.Y && s.Radius==8),"meteor missed the Titan court");
                hits=p.Hits;
                Step(game,45);
                Require(p.BoulderCount==0 && p.BlastTicks==0 && p.Hits==hits,"meteor applied twice");
            },"zombiebrick");
            Rule(report,"Last recall with spent Pickle Tab",game=>{
                var p=game.Me;
                p.Bricks=1;p.Cd[2]=15;
                Step(game,1,1);
                Require(p.Bricks==0 && p.Hp>0 && p.TabDown==0 && p.Deaths==0 && game.Winner<0,"safe last recall");
                Step(game,24);
                Require(p.Bricks==20 && p.Hp>0 && !p.TabReady,"recall without revival");
            },"zombiebrick");
            Rule(report,"Zombie Brick spends armour and recalls into a boulder",game=>{
                var p=game.Me;
                Require(p.Bricks==20 && Math.Abs(p.BrickFactor-.625f)<.001f,"fresh armour");
                game.Step(1f/60,0,0,0,true,false,false,0,click:true);
                Require(p.Skill==5 && p.Bricks==19 && p.BrickFactor>.625f && p.ShotPoint==p.BrickPoints[0],"one sliding auto removes one piece and reduces defence");
                Step(game,1,2);
                Require(p.Bricks==17 && p.Overdrive && p.Buff>9.98f,"ten second pickle tab");
                Step(game,30);
                for(int i=0;i<10;i++)game.Step(1f/60,0,0,0,true,false,false,0,holdQ:true);
                Step(game,1);
                Require(p.Bricks==14 && p.Overdrive && p.FieldCount==548,"Brick Storm yields 530 plus 16 auto and two tab bricks");
                Step(game,1,4);
                Require(p.Bricks==6 && p.PawTicks==172,"paw windup");
                int locked=p.Cast;
                game.Step(1f/60,0,0,0,true,false,false,0,click:true);
                Require(p.Cast==locked,"auto interrupted paw sequence");
                Step(game,171);
                Require(p.PawTicks==0,"resolve");
                Step(game,1,1);
                Require(p.Bricks==5 && p.BrickRecall==24,"recall costs a brick");
                int recallCast=p.Cast;
                Step(game,23);
                Require(p.Bricks==5 && p.BrickRecall==1 && p.Cast==recallCast,"return flight keeps exposed defence until latch");
                Step(game,1);
                Require(p.Bricks==20 && p.BrickRecall==0,"restored");
                p.Bricks=8;p.Cd[4]=0;
                Step(game,1,4);
                Require(p.Bricks==0 && p.TabDown==0 && p.Buff>0 && p.PawTicks==172,"final ult preserves active tab");
                Step(game,172);
                Require(p.PawTicks==0 && p.Hp>0 && p.TabReady,"final ult resolves without collapse");
                Step(game,6);
                if(game.Titan)return; // Hunt uses rescue, not a respawn timer.
                p.Hp=0;p.Respawn=0;Step(game,1);
                Require(p.Bricks==20 && p.BrickPoints[0]==System.Numerics.Vector2.Zero && p.Buff==0,"spawn cleared loose bricks");
            },"zombiebrick");
            Rule(report,"Zombie Brick return path, paw and stun",game=>{
                if(!game.Practice || game.Titan)return;
                var p=game.Me;
                var q=game.Players.Find(u=>u.Champion=="dummy");
                q.Z=p.Z+8;q.X=p.X+4;
                game.Step(1f/60,0,0,0,true,false,false,0,click:true);
                q.X=p.X;
                Step(game,1,1);
                int hits=p.Hits;
                Step(game,24);
                Require(p.Hits==hits+1 && q.LastKind==DamageKind.Magic,"return crosses enemy once");
                Step(game,1,4);
                Step(game,41);
                Require(p.Hits==hits+1,"paw landed early");
                Step(game,1);
                Require(p.Hits==hits+2 && q.Airborne,"paw failed to launch");
                for(int i=1;i<6;i++)
                {
                    Step(game,25);
                    Require(p.Hits==hits+1+i,"extra paw");
                    Step(game,1);
                    Require(p.Hits==hits+2+i && q.Airborne,"missing paw "+(i+1));
                }
                Step(game,60);
                q.Z=p.Z+10;
                Step(game,1,1);
                Require(q.Z==p.Z+10 && q.Stun<=0,"Q hit before the bricks arrived");
                Step(game,35);
                game.Step(1f/60,0,0,0,true,false,false,0,click:true);
                Step(game,36);
                game.Step(1f/60,0,0,0,true,false,false,0,click:true);
                Require(q.Stun>0,"third brick stun");
            },"zombiebrick");
            Rule(report,"ARAM shop sells League-style items, boots and ability power",AramShop);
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
                    b.Step(1f/60,0,0,90*b.Side,i<12,false,false,0,sight:new SightLine(60,0,.8f));
                Require(p.Venom==0 && b.ShellHealth<before,"loaded strike failed "+p.Venom+" shell "+b.ShellHealth);
            });
            Rule(report,"Melee requires vertical contact with the pincer",b=>{
                if(!b.Titan || b.Me.Gunner)return;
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
            foreach(string moment in new[]{"plunge","withdrawal","rake"})
            Rule(report,"Timed contact during "+moment,b=>{
                if(!b.Titan)return;
                var p=b.Me;
                int strike=moment=="rake"?2:1;
                for(int i=0;i<1800 && b.Strike<strike;i++){p.Hp=p.MaxHp;Step(b,1);}
                int contact=moment=="plunge"?-1:moment=="rake"?4:b.ExposureTicks+1;
                int lead=p.Champion=="kaiser"?SharedBattle.MaceAutoTicks:p.Champion=="pickle"?
                    ChudSelect.Champions.Broccosloan.PickleCombat.TapContactTicks:0;
                for(int i=0;i<500 && b.Age<contact-lead-1;i++){p.Hp=p.MaxHp;Step(b,1);}
                Require(b.Strike==strike && b.SweepAttack==(moment=="rake"),"unexpected attack");
                p.X=b.AimX+(moment=="plunge"?0:2);
                p.Z=b.AimZ+(moment=="plunge"?-1.5f:-1);
                p.Deck=b.WalkingFloor(p.X,p.Z);
                p.Hp=p.MaxHp;
                for(int i=0;i<=lead;i++)b.Step(1f/60,0,0,0,i==0,false,false,0,click:i==0,
                    sight:moment=="plunge"?new SightLine(-30,0,1.46f):new SightLine(0,0,Math.Max(-5,Math.Min(5,b.HammerTip.Y-p.Deck))));
                Require(!b.Exposed && b.Age==contact && b.ShellHealth<1,"moving claw missed at "+b.Age);
            });
            foreach(int flank in new[]{-1,1})
            foreach(int station in new[]{26,37})
            Rule(report,"Claw flank "+flank+" at station "+station,b=>{
                if(!b.Titan)return;
                Step(b,b.Impact+94-b.HuntTick);
                Step(b,25-b.Age);
                var p=b.Me;
                int region=station==26?6:9;
                for(int i=0;i<85 && b.ShellMask(region)==0;i++)
                {
                    var center=b.JawPoint(station);
                    p.X=center.X;p.Z=center.Z+flank*(station==26?5.6f:7.25f);
                    p.Deck=b.WalkingFloor(p.X,p.Z);
                    b.Step(1f/60,0,0,flank>0?180:0,i<15,false,false,0,click:i==0);
                }
                Require(b.HitSection==region && b.ShellGone(region,b.HitCell>>4,b.HitCell&15),"missing contact wound");
                Require(b.ShellMask(region)!=0,"missed reachable side at "+p.X+","+p.Z+" deck "+p.Deck+" age "+b.Age);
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
                p.X=3.05f;p.Z=18;p.Deck=game.ScarHeight(p.X,p.Z);
                for(int i=0;i<28;i++)game.Step(1f/60,.707f,-.707f,135,false,true,false,0);
                Require(p.Z<16,"pinned between bank and choir stair");
            });
            Rule(report,"Walk out between overlapping claw craters with live brood",game=>{
                if(!game.Titan)return;
                var p=game.Me;
                p.X=-56;p.Z=0;p.Deck=game.WalkingFloor(p.X,p.Z);
                Step(game,game.Impact+94-game.HuntTick);
                Step(game,65-game.Age);
                Require(game.BridgeDown && Array.Exists(game.Brood,q=>q.Hp>0),"missing planted claw or brood");
                float x=game.AimX,z=game.AimZ;
                for(int i=0;i<104;i++)game.Step(1f/60,.8660254f,.5f,60,false,false,false,0);
                Require(p.Hp>0 && p.X>x+5 && p.Z>z+2.8f,"caught on crater seam "+p.X+","+p.Z);
            });
            Rule(report,"Slide around intact bell towers and escape overlap",game=>{
                if(!game.Titan)return;
                Step(game,140-game.HuntTick);
                var p=game.Me;
                foreach(float center in new[]{13f,-23f})
                {
                    p.X=center;p.Z=9.5f;p.Deck=game.ScarHeight(p.X,p.Z);
                    for(int i=0;i<32;i++)
                    {
                        game.Step(1f/60,.707f,.707f,45,false,false,false,0);
                        float dx=p.X-center,dz=p.Z-13;
                        Require(dx*dx+dz*dz>=3.449f*3.449f,"entered intact tower");
                    }
                    Require(p.X>center+1,"diagonal input pinned against tower "+center);
                    p.X=center;p.Z=9.8f;p.Deck=game.ScarHeight(p.X,p.Z);
                    for(int i=0;i<8;i++)game.Step(1f/60,0,-1,180,false,false,false,0);
                    Require(p.Z<9.55f,"could not leave displaced tower position");
                }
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
            Rule(report,"Sprint into attack into roll",game=>{
                var p=game.Me;
                for(int i=0;i<8;i++)game.Step(1f/60,0,1,0,false,true,false,0);
                int before=p.Cast;
                game.Step(1f/60,0,1,0,true,true,false,0,click:true);
                Require(p.Cast>before,"sprint swallowed attack");
                game.Step(1f/60,0,1,0,false,true,false,0,guard:true);
                Require(p.Evading,"attack swallowed roll");
            });
            Rule(report,"Fresh attack leaves roll and spends dodge",game=>{
                var p=game.Me;
                game.Step(1f/60,0,1,0,false,false,false,0,guard:true);
                Require(p.Evading,"missing roll");
                int before=p.Cast;
                game.Step(1f/60,0,1,0,true,false,false,0,click:true);
                Require(p.Cast>before && !p.Evading && p.RollCooldown>0,"roll cancel");
            });
            Rule(report,"Crick mace contact on tick 22 at pose 32",game=>{
                var p=game.Me;
                game.Step(1f/60,0,0,0,true,false,false,0,click:true);
                Step(game,21);
                Require(p.MaceFrame==31 && p.MaceWindup && p.Hits==0,"early contact");
                Step(game,1);
                Require(p.MaceFrame==32 && !p.MaceWindup,"mace pose desynced");
            },"kaiser");
            Rule(report,"Burger Bulk pickups and cap",game=>{
                var p=game.Me;
                Step(game,1);
                Require(p.Fat==0 && p.Burgers[0].HasValue && p.Burgers[1].HasValue,"personal spawns");
                for(int i=0;i<2;i++)
                {
                    var meal=p.Burgers[i].Value;
                    p.X=meal.X;p.Z=meal.Y;
                    if(game.Titan)p.Deck=game.WalkingFloor(p.X,p.Z);
                    Step(game,1);
                    Require(p.Fat==(i+1)*65 && !p.Burgers[i].HasValue,"pickup "+i);
                }
                Step(game,4);
                Require(p.Fat==130 && p.Meals==2,"duplicate meal");
                if(!game.Practice || game.Titan)return;
                Step(game,300);
                Require(p.Burgers[0].HasValue && p.Burgers[1].HasValue,"food failed to return");
                p.Fat=p.MaxHp-10;p.X=p.Burgers[0].Value.X;p.Z=p.Burgers[0].Value.Y;
                Step(game,1);
                Require(p.Fat==p.MaxHp && p.Meals==3,"fat cap");
                p.X=p.Burgers[1].Value.X;p.Z=p.Burgers[1].Value.Y;
                Step(game,1);
                Require(p.Burgers[1].HasValue && p.Meals==3,"full player wasted food");
            },"burger");
#if UNITY_EDITOR
            Rule(report,"Shared camera follow and reticle clearance",game=>{
                foreach(float yaw in new[]{0f,75f,180f,-90f})
                {
                    var rig=new ChampionOrbit.FreeLook();
                    var right=UnityEngine.Quaternion.Euler(0,yaw,0)*UnityEngine.Vector3.right;
                    rig.Follow(UnityEngine.Vector3.zero,.105f,1f/60);
                    var step=rig.Follow(right*3,.105f,1f/60);
                    Require((step-right*3).sqrMagnitude<.00001f,"horizontal camera lag");
                    var reverse=rig.Follow(-right*3,.105f,1f/60);
                    Require((reverse+right*3).sqrMagnitude<.00001f,"reversal lag");
                }
                float boom=game.Titan?11.5f:7.6f;
                Require(OnlineArena.AimZoom(boom,0)==boom && OnlineArena.AimZoom(boom,1)<boom &&
                    OnlineArena.AimZoom(3,1)==3,"aim travel");
            });
#endif
            Rule(report,"Ben motion and heavy cadence",game=>{
#if UNITY_EDITOR
                var bank=UnityEngine.Resources.LoadAll<UnityEngine.AnimationClip>("Ben/Tailored");
                foreach(string prefix in new[]{"Walk","Sprint","Low","Skate","Brake"})
                    foreach(string suffix in new[]{"","Back","Left","Right"})
                    {
                        string key=prefix=="Brake" && suffix==""?"BrakeForward":prefix+suffix;
                        Require(Array.Exists(bank,c=>c.name.EndsWith("BEN_"+key)),key);
                    }
                Require(Array.Exists(bank,c=>c.name.EndsWith("BEN_Eat")),"meal animation");
#endif
                var p=game.Me;
                Require(p.ShotsToHeavy==6,"base interval");
                p.ChudTicks=1;
                Require(p.ShotsToHeavy==3,"Chud interval");
                p.ChudTicks=0;
                Require(p.ShotsToHeavy==6,"restore interval");
            },"burger");
            Rule(report,"Boss distance risk",game=>{
                var id=game.Me.Champion;
                bool ranged=game.Me.Gunner;
                Require(SharedBattle.RangedBossScale(id,5)==1 &&
                    Math.Abs(SharedBattle.RangedBossScale(id,10)-(ranged?.675f:1))<.001 &&
                    Math.Abs(SharedBattle.RangedBossScale(id,25)-(ranged?.35f:1))<.001,"boss distance curve");
            });
            Rule(report,"Ranged hits reward approaching the claw",game=>{
                var p=game.Me;
                if(!game.Titan || !p.Gunner)return;
                Step(game,game.Impact+94-game.HuntTick);
                Step(game,-game.Age+20);
                Func<float,float> Strike=gap=>
                {
                    p.X=game.PlateX(2);p.Z=game.AimZ-gap;
                    p.Deck=game.WalkingFloor(p.X,p.Z);p.Venom=0;p.Cd[0]=0;
                    float hp=game.PlateHealth(2);
                    game.Step(1f/60,0,0,0,true,false,false,0,click:true);
                    return hp-game.PlateHealth(2);
                };
                float far=Strike(13),near=Strike(3);
                Require(far>0 && near>far*1.2f,"far "+far+" close "+near);
            });
            Rule(report,"Ranged crosshair rejects horizontal and vertical misses",game=>{
                var p=game.Me;
                if(!p.Gunner || !game.Practice || game.Titan)return;
                var q=game.Players.Find(u=>u.Champion=="dummy");
                q.X=p.X+1;q.Z=p.Z+8;
                float hp=q.Hp;
                Action<float,float> fire=(pitch,side)=>{
                    p.Cd[0]=0;
                    game.Step(1f/60,0,0,0,true,false,false,0,sight:new SightLine(pitch,side,1.35f));
                };
                fire(36,1);fire(-18,1);fire(0,-.5f);fire(84,1);
                Require(q.Hp==hp,"off-axis hit");
                fire(0,1);
                Require(q.Hp<hp && Math.Abs(p.ShotPoint.X-q.X)<.01f,"centred shot");
            });
            Rule(report,"Burger Boke spends bulk first and stops at half health",game=>{
                if(!game.Practice || game.Titan)return;
                var p=game.Me;
                p.Fat=65;
                float hp=p.Hp;
                game.Step(1f/60,0,0,0,false,false,false,1,holdQ:true);
                Require(p.Spewing && p.Fat==52 && p.Hp==hp,"first mouthful");
                Step(game,12);
                Require(!p.Spewing && p.Fat==52 && p.Hp==hp && p.Cd[1]==0,"release without cooldown");
                for(int i=0;i<210;i++)game.Step(1f/60,0,0,0,false,false,false,i==0?1:0,holdQ:true);
                Require(!p.Spewing && p.Fat==0 && Math.Abs(p.Hp-p.MaxHp*.5f)<.01f,"health floor");
            },"burger");
            Rule(report,"Ben heals before bulk and can immediately restart Q",game=>{
                if(!game.Practice || game.Titan)return;
                var p=game.Me;
                p.Hp=p.MaxHp-20;
                p.Burgers[0]=new System.Numerics.Vector2(p.X,p.Z);
                Step(game,1);
                Require(p.Hp==p.MaxHp && p.Fat==0 && p.Meals==1,"last healing meal");
                p.Burgers[1]=new System.Numerics.Vector2(p.X,p.Z);
                Step(game,1);
                Require(p.Fat==65 && p.Meals==2,"first bulk meal");
                for(int i=0;i<2;i++){
                    game.Step(1f/60,0,0,0,false,false,false,1,holdQ:true);
                    Require(p.Spewing && p.Cd[1]==0,"Q press");
                    Step(game,1);
                }
                Require(!p.Spewing && p.Fat==39,"repeat Q");
            },"burger");
            Rule(report,"Ben blue bolt cadence and rifle recovery",game=>{
                if(!game.Practice || game.Titan)return;
                var p=game.Me;
                var dummy=game.Players.Find(q=>q.Champion=="dummy");
                dummy.X=p.X;dummy.Z=p.Z+8;
                Step(game,1,2);Step(game,20);
                int before=p.Cast;
                float hp=dummy.Hp;
                for(int i=0;i<25;i++)game.Step(1f/60,0,0,0,true,false,false,0);
                Require(p.Cast==before+3 && p.BlueBolt && hp-dummy.Hp>=380,"three rounds in 25 ticks");
                Step(game,15);
                hp=dummy.Hp;
                game.Step(1f/60,0,0,0,true,false,false,0,sight:new SightLine(0,0,1.35f,true));
                Require(p.Missile && p.InFlight && hp==dummy.Hp && p.Cd[0]>2.39f,"rifle damaged on launch");
                Step(game,1,4);Step(game,1,3);
                float cd=p.Cd[0];
                game.Step(1f/60,0,0,0,true,false,false,0);
                Require(cd>2.3f && p.Cd[0]>2.3f,"R, bell or unscoping skipped recovery");
                Require(p.InFlight && dummy.Hp==hp,"early contact");
                Step(game,1);
                Require(!p.InFlight && hp-dummy.Hp>=550,"rifle contact on tick five");
            },"burger");
            Rule(report,"Ben channels and fires, straight missile can be dodged",game=>{
                if(!game.Practice || game.Titan)return;
                var p=game.Me;
                var target=game.Players.Find(q=>q.Champion=="dummy");
                target.X=p.X;target.Z=p.Z+12;
                float hp=target.Hp;
                p.Fat=260;
                game.Step(1f/60,0,0,0,true,false,false,1,holdQ:true,sight:new SightLine(0,0,1.35f,true));
                Require(p.Spewing && p.InFlight && p.Fat==247 && p.Skill==5 && hp==target.Hp,"combined launch");
                target.X+=3;
                for(int i=0;i<10;i++)
                    game.Step(1f/60,0,0,90,true,false,false,0,holdQ:true);
                Require(p.InFlight && p.Spewing && p.Fat==234 && hp==target.Hp &&
                    Math.Abs(p.ShotPoint.X-p.X)<.01f && Math.Abs(p.ShotHeight-1.35f)<.01f,"drop, tracking or blocked Q");
                target.X=p.X;target.Z=p.Z+21;
                Step(game,3);
                Require(!p.InFlight && hp-target.Hp>=550,"target entering flight path missed");
                Step(game,140);
                target.Z=p.Z+6;
                hp=target.Hp;
                int casts=p.Cast;
                for(int i=0;i<20;i++)game.Step(1f/60,0,0,0,true,false,false,i==0?1:0,holdQ:true);
                Require(p.Spewing && p.Cast==casts+3 && hp-target.Hp>=265,"Tommy plus four Q pulses");
            },"burger");
            Rule(report,"Chud Mode and timed Gem Alarm",game=>{
                var p=game.Me;
                float x=p.X,z=p.Z;
                Step(game,1,2);
                Require(p.ChudTicks==1125 && p.X==x && p.Z==z,"E pose without dash");
                Step(game,1,3);
                Require(p.BellTicks==180 && p.Shield>0,"C starts");
                if(!game.Practice || game.Titan)return;
                var dummy=game.Players.Find(q=>q.Champion=="dummy");
                float before=dummy.Hp;
                Step(game,41);
                Require(dummy.Hp==before && p.BellTicks==139,"early bell");
                Step(game,1);
                Require(dummy.Hp<before && dummy.Stun>0,"bell impact");
                float after=dummy.Hp;
                Step(game,15);
                Require(dummy.Hp==after,"duplicate bell");
                for(int i=0;i<3;i++){game.Step(1f/60,0,0,0,true,false,false,0);Step(game,20);}
                Require(p.HeavyRound && p.ChudTicks>0,"third round");
                Step(game,1010);
                Require(p.BellTicks==0 && p.ChudTicks==0 && !p.HeavyRound,"E and C expire");
            },"burger");
            Rule(report,"Spaceglider pierces four in distance order",game=>{
                if(!game.Practice || game.Titan)return;
                var p=game.Me;
                var dummy=game.Players.Find(q=>q.Champion=="dummy");
                dummy.X=p.X+6;
                var line=new BattlePlayer[5];
                for(int i=4;i>=0;i--)
                {
                    var q=new BattlePlayer{Id=-110-i,Name="Pierce",Champion="dummy",Team=dummy.Team,
                        X=p.X,Z=p.Z+3+i*3,Hp=1000,MaxHp=1000};
                    line[i]=q;game.Players.Add(q);
                }
                Step(game,1,4);
                game.Step(1f/60,0,0,0,true,false,false,0);
                Require(line[0].Hp<line[1].Hp && line[1].Hp<line[2].Hp && line[2].Hp<line[3].Hp &&
                    line[3].Hp<1000 && line[4].Hp==1000 && dummy.Hp==dummy.MaxHp,"piercing order, cap or aim");
                Step(game,3);
                line[1].Id=-1;line[1].Structure=true;
                float behind=line[2].Hp,wall=line[1].Hp;
                game.Step(1f/60,0,0,0,true,false,false,0);
                Require(line[2].Hp==behind && line[1].Hp<wall,"structure must stop fire");
            },"burger");
            Rule(report,"Tommy gun and Spaceglider",game=>{
                var p=game.Me;
                int casts=p.Cast;
                Step(game,1,4);
                Require(p.GlideTicks==420 && p.Cd[4]==23 && p.Cast==casts+1 && p.Cd[0]==0,"R onset");
                for(int i=0;i<60;i++)game.Step(1f/60,0,1,0,true,false,false,0);
                Require(p.GlideTicks==360 && p.Cast==casts+16 && Math.Abs(p.Speed-12.4f)<.02f,"full stride or 15 Hz fire "+p.Cast+" speed "+p.Speed);
                Step(game,1,3);
                for(int i=0;i<60;i++)game.Step(1f/60,0,0,0,true,false,false,0);
                Require(p.Cast==casts+37 && p.Shield>0,"Gem Alarm or 20 Hz fire "+p.Cast);
                Step(game,299);
                Require(p.GlideTicks==0 && p.Cd[4]>15 && p.Buff==0,"glide expiry");
            },"burger");
            Rule(report,"Chomp, C, E, Rush",Daniel,"rat");
            return report.ToString();
        }
    }
}
