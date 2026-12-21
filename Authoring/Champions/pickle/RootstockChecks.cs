using System;
using System.Linq;
using ChudSelect.Champions.Broccosloan;
using V=System.Numerics.Vector2;

static class RootstockChecks
{
    static PickleCombat hero;
    static readonly Enemy target=new Enemy(1,new V(0,3));
    static readonly Enemy[] targets={target};
    static void Expect(bool b,string label)
    {
        if(!b)throw new Exception(label);
        Console.WriteLine("PASS "+label);
    }
    static void Tick(int n=1,Command cmd=default)
    {
        for(int i=0;i<n;i++)hero.Step(cmd,targets);
    }
    static void Reset()
    {
        hero=new PickleCombat();
        target.Position=new V(0,3);
        target.Hp=1670;
        target.Height=target.Air=target.Slow=0;
        target.Bind=default;
    }

    static void Main()
    {
        int[] contacts={0,27,27,27,41,24,22}, lengths={0,51,51,61,93,40,36}, damage={0,150,170,235,330,175,375};
        var press=new Command{Cast=Button.Q};
        var click=new Command{Click=true,Attack=true};
        var tether=new Command{Cast=Button.E,ThrowRange=Rootstock.Reach};
        Reset();
        Tick(1,click);Tick(40);
        Tick(1,new Command{Spin=true});
        Expect(hero.Combo==9 && hero.FromLeft,"chain from planted side into spin");
        target.Position=-V.UnitY*3;
        Tick(21);Expect(hero.Flowing && target.Hp==1520,"spin carries through without early damage");Tick();
        Expect(target.Hp==1385 && target.Air==0 && hero.Cd[0]==0,"spin hits behind once without knockup");
        Tick(7);Tick(1,click);Tick(9);
        Expect(hero.Combo==2 && hero.FromLeft && target.Hp==1385,"spin returns to starting side and retains tap step");
        Reset();
        var spin=new Command{Spin=true};
        Tick(1,spin);Tick(119,spin);
        Expect(hero.Action==ActionId.Idle && hero.SpinTicks==1 && target.Hp==1535,"RMB spam cannot chain a second spin");
        Tick(1,spin);Expect(hero.Combo==9 && hero.BladeAge==0,"spin returns after two seconds");
        Reset();
        var movingTap=new Command{Click=true,Attack=true,Aim=V.UnitY,Move=new V(1,1),Sprint=true};
        var moving=new Command{Aim=V.UnitY,Move=new V(1,1),Sprint=true};
        Tick(1,movingTap);Tick(43,moving);Tick(1,movingTap);Tick(18,moving);
        Expect(Math.Abs(hero.Position.Length()-(58*Rootstock.SwingSpeed+5*Rootstock.SprintSpeed)/60)<.002 && hero.Combo==2 && !hero.Sprinting,"full auto chain moves diagonally");
        hero=new PickleCombat();
        for(int blade=1;blade<=3;blade++)
            Expect(PickleCombat.Covers(0,blade,1,3.6,0,0) && !PickleCombat.Covers(0,blade,1,3.8,0,0),"same sweep "+blade);
        for(int i=0;i<6;i++)
        {
            Tick(1,click);
            Expect(hero.FromLeft==(i%2==1),"alternate across combo reset "+i);
            Tick(lengths[hero.Combo]-1);
        }
        Tick(90);Tick(1,click);Tick(54,new Command{Sprint=true,Move=V.UnitY});
        Expect(hero.Sprinting && !hero.FromLeft,"can pull free after planting");
        Tick(130);Tick(1,click);
        Expect(hero.FromLeft && hero.Combo==1,"remember planted side past timeout");
        hero=new PickleCombat();
        var stride=new Command{Move=V.UnitX};
        Tick(1,stride);
        Expect(hero.Position.X>.02f && hero.Position.X<6.2f/60,"responsive start below cruise speed");
        Tick(8,stride);var start=hero.Position;
        Tick(60,stride);
        Expect(Math.Abs(hero.Position.X-start.X-6.2)<.001,"walking pace");
        stride.Sprint=true;start=hero.Position;Tick(1,stride);
        var boost=(hero.Position.X-start.X)*60;
        Expect(boost>6.2 && boost<14.52,"sprint blends up from walk");
        Tick(12,stride);start=hero.Position;Tick(60,stride);
        Expect(Math.Abs(hero.Position.X-start.X-14.52)<.001,"sprinting pace");
        stride.Move=V.UnitY;start=hero.Position;Tick(1,stride);
        var turn=(hero.Position-start)*60;
        Expect(turn.X>0 && turn.Y>0 && turn.Length()<=14.521,"direction change bends through both axes");
        Tick(12,stride);stride.Move=-V.UnitY;start=hero.Position;Tick(1,stride);
        Expect(hero.Position.Y>start.Y,"reversal has a braking stride");
        Tick(4,stride);start=hero.Position;Tick(1,stride);
        Expect(hero.Position.Y<start.Y,"reversal responds within 100 ms");
        Tick(12,stride);start=hero.Position;Tick(4);
        Expect(V.Distance(start,hero.Position)>.05f && V.Distance(start,hero.Position)<.35f,"short sprint stop");
        start=hero.Position;Tick(40);
        Expect(hero.Position==start,"braking ends with zero drift");
        Tick(15,stride);start=hero.Position;Tick(1,new Command{Stunned=true});Tick(3);
        Expect(hero.Position==start,"stun clears momentum");
        Tick(15,stride);start=hero.Position;Tick(1,new Command{Rooted=true,Move=V.UnitX});Tick(3);
        Expect(hero.Position==start,"root clears momentum");
        Tick(15,stride);start=hero.Position;stride.Slow=.5f;Tick(1,stride);
        Expect(V.Distance(hero.Position,start)*60<=7.261f,"slow instantly caps sprint momentum");
        stride.Slow=0;stride.Move=new V(1,1);Tick(15,stride);start=hero.Position;Tick(1,stride);
        Expect(Math.Abs(V.Distance(hero.Position,start)*60-14.52f)<.001,"diagonal sprint limited to cruise speed");
        Reset();
        Tick(1,new Command{Cast=Button.E,Aim=-V.UnitY,ThrowRange=20});Tick(22);
        Tick(1,new Command{Aim=V.UnitX,ThrowRange=2});Tick(13);
        Expect(hero.EFrame==36 && !hero.Waiting && target.Hp==1670,"no premature E contact");
        Tick(1,new Command{Aim=-V.UnitY});
        Expect(hero.Waiting && hero.Landing==-V.UnitY*20 && target.Hp==1670,"aim locked at quick cast");
        Tick(60,new Command{Move=V.UnitX});Expect(hero.Waiting && hero.Position.X>8,"swordless walk exceeds ordinary walk");
        start=hero.Position;
        Tick(60,new Command{Move=V.UnitY,Sprint=true});
        Expect(hero.Sprinting && hero.Position.Y-start.Y>Rootstock.SprintSpeed,"swordless sprint exceeds ordinary sprint");
        Expect(hero.Waiting && hero.WaitTicks==120,"two full seconds at plant before automatic pull");
        Tick(15,new Command{Aim=V.UnitX,Move=V.UnitX});
        Expect(hero.Position==-V.UnitY*20,"pull to fixed sword after turning");
        Tick(6);
        Expect(hero.EFrame<0 && hero.Action==ActionId.Idle && hero.Cd[1]>0,"E ends after forced pull");
        hero=new PickleCombat{Position=new V(-21,-21)};
        Tick(1,new Command{Cast=Button.E,ThrowPoint=new V(21,21),Move=V.UnitX,Aim=-V.UnitY});
        var far=new V(-21,-21)+V.Normalize(V.One)*PickleCombat.LaneReach;
        Expect(V.Distance(hero.AimPoint,far)<.001 && Math.Abs(hero.ThrowRange-40)<.001,"diagonal E respects the shared forty metre cap");
        Tick(23,new Command{Move=V.UnitX,Aim=V.UnitY});
        Expect(V.Distance(hero.Landing,far)<.001,"walking during windup does not move target");
        hero=new PickleCombat();Tick(1,new Command{Cast=Button.E,ThrowRange=0});
        Expect(hero.Landing==V.Zero,"zero range has no minimum");
        hero=new PickleCombat();Tick(1,new Command{Cast=Button.E,ThrowRange=.22f});
        Expect(hero.Landing==V.UnitY*.22f,"point blank targeting");
        var carry=new BriarBind();
        carry.Mark(4);
        Expect(carry.Mark(2) && carry.Ticks==60 && carry.Stacks==1,"two stacks cross the threshold with one carried");
        Reset();
        Tick(1,tether);Tick(37);
        Expect(hero.Waiting && target.Hp==1670,"no impact at plant");
        Tick(14);Tick(1,tether);Tick(14);
        Expect(hero.Events[0].Kind==ActionId.Roots && target.Hp==1555 && hero.VaultWindow==27,"E hits on manual pull arrival");
        Tick(6);Expect(hero.VaultWindow==21 && hero.Cd[0]==0,"vault timer counts through recovery independently of Q");
        Reset();
        Tick(1,tether);Tick(36);Tick(1,tether);Tick(14);
        Expect(hero.VaultWindow==0,"no click window until arrival");
        Tick();Expect(hero.VaultWindow==27,"pull starts 450 ms click window");
        Tick(1,click);Tick(5);
        Expect(hero.Vaulting && hero.QFrame==94 && hero.Stage==0,"fresh click from E recovery starts vault");
        target.Position=hero.Position;
        Tick(12,new Command{Attack=true});
        Expect(hero.Events[0].Damage==340 && target.Hp==1215 && hero.Cd[0]==0,"single vault hit does not consume Q");
        Expect(target.RootStacks==2 && PickleCombat.Recovery==48,"vault grants two marks and 800ms recovery");
        Tick(8);Tick(1,click);Tick(38);
        Expect(hero.Vaulting,"no premature attack during extraction");
        Tick();
        Expect(hero.Action==ActionId.Blade && hero.Combo==1 && hero.BladeAge==0,"early tap chains out of extraction");
        Expect(!hero.Vaulting && hero.QFrame<0,"vault recovery clears the animation state");
        hero=new PickleCombat();Tick(1,tether);Tick(172);Tick(27,new Command{Attack=true});
        Expect(!hero.Vaulting && hero.Action==ActionId.Blade,"held attack never triggers vault");
        hero=new PickleCombat();Tick(1,tether);Tick(172);Tick(26);Tick(1,click);
        Expect(hero.Vaulting,"fresh click on last valid tick");
        hero=new PickleCombat();Tick(1,tether);Tick(172);Tick(27);Tick(1,click);
        Expect(!hero.Vaulting && hero.Action==ActionId.Blade,"late click is a normal attack");
        hero=new PickleCombat();Tick(1,tether);Tick(172);Tick(1,click);Tick(1,new Command{Stunned=true});Tick(6);
        Expect(hero.VaultWindow==0 && !hero.Vaulting && hero.QFrame==-1,"stun clears buffered vault");
        Reset();hero.Position=new V(0,20);Tick(1,tether);Tick(37);Tick(1,tether);Tick(14);
        Expect(hero.Position==new V(0,21),"pull stops at arena edge");
        Reset();Tick(1,tether);Tick(37);Tick(1,tether);Tick(2);var held=hero.Position;Tick(1,new Command{Rooted=true});Tick(12);
        Expect(hero.Position==held && hero.VaultWindow==0,"root cancels pull and vault without delayed teleport");
        Reset();Tick(1,click);
        Tick(contacts[1],new Command{Aim=-V.UnitY,Move=V.UnitX});
        Expect(target.Hp==1670 && hero.Events[0].Forward==-V.UnitY,"released auto follows aim while strafing");
        Reset();target.Hp=5;Tick(1,click);Tick(contacts[1]);
        Expect(target.Hp==0 && hero.Events.Last().Damage==5,"overkill limited to remaining HP");
        Expect(hero.Receive(100)==100 && hero.Hp==1450,"damage received reduces health");
        Tick(360);
        Expect(hero.Giant==0 && hero.Cd[3]==0 && hero.Hp==1450,"damage alone does not activate R");
        Expect(hero.Receive(2000)==1450 && hero.Hp==0 && hero.Action==ActionId.Idle,"lethal damage stops combat");
        Reset();Tick(1,click);Tick(20);Tick(1,new Command{Stunned=true});Tick(120);
        Expect(target.Hp==1670 && hero.Action==ActionId.Idle,"stun in direct simulation interrupts before contact");
        Reset();
        hero=new PickleCombat();Tick(1,new Command{Jump=true});Tick(13);Tick(1,tether);
        Expect(hero.Height>1 && hero.EFrame==0,"airborne throw");
        Tick(37);Tick(1,tether);Tick(4);Tick(1,click);Tick(16);
        Expect(hero.AirCatch && hero.Height>3 && Math.Abs(hero.Position.Y-hero.Landing.Y*.5)<.01,"catch halfway");
        target.Position=hero.Landing;target.Hp=2000;Tick(15);
        Expect(target.Hp==2000 && hero.Height>0,"no premature slam");Tick();
        Expect(target.Hp==1545 && target.Air==1.32,"slam knockup covers extraction");
        Expect(hero.Vaulting && hero.Events[0].Kind==ActionId.Roots && hero.Events.Any(e=>e.Kind==ActionId.Slam && e.Damage==340) && hero.AimPoint==hero.Position,"in-flight click strikes on arrival");
        hero.Receive(100);Tick(19);Expect(hero.Hp==1450 && hero.Vaulting,"kneeling does not heal");
        for(int swing=1;swing<=6;swing++)
        {
            Reset();
            hero.BeginStroke(swing);
            bool ordered=true;
            for(int frame=1;frame<contacts[swing];frame++)
            {
                float previous=hero.SwingPhase;
                Tick(1,new Command{Jump=frame==5 && swing<=3});
                if(frame==6 && swing<=3)Expect(hero.Height>0 && hero.Combo==swing,"jump during tap "+swing);
                ordered&=hero.Events.Count==0 && hero.SwingPhase>previous;
            }
            target.Position=hero.Position+V.UnitY*2;
            Tick();
            Expect(ordered && hero.Events.Count==2 && hero.Events[0].Damage==damage[swing] &&
                target.Hp==1670-damage[swing] && Math.Abs(hero.SwingPhase-PickleCombat.Contact(swing)/(float)PickleCombat.Length(swing))<.001,
                "one authored contact for stroke "+swing);
            if(swing>=5)Expect(target.Air>0 && hero.Cd[0]>7,"Upheaval launch "+swing);
            Tick(lengths[swing]-contacts[swing]-1);
            Expect(hero.Action==ActionId.Blade,"no premature recovery "+swing);
            Tick();
            Expect(hero.Action==ActionId.Idle && target.Hp==1670-damage[swing],"clean recovery "+swing);
        }
        Reset();
        Tick(1,click);Tick(27);Tick(1,click);Tick(7);
        Expect(hero.Flowing && hero.Combo==2 && hero.BladeAge==0,"link after contact plus eight");
        Tick(26);Expect(target.Hp==1520,"linked second windup");Tick();
        Expect(target.Hp==1350,"linked second hits on tick 27");
        Tick(1,press);Tick(7);
        Expect(hero.Combo==5 && hero.Flowing && hero.Cd[0]==8,"carry into Q");
        Tick(17);Expect(target.Hp==1350,"linked Q windup");Tick();
        Expect(target.Hp==1175,"linked Q hits on tick 18");
        Reset();
        Tick(1,click);Tick(6);Tick(1,click);Tick(19);Tick(1,click);Tick(24);
        Expect(hero.Action==ActionId.Idle && target.Hp==1520,"early and contact taps do not queue");
        Reset();
        Tick(1,click);Tick(40);Tick(1,click);Tick(2);Tick(1,click);Tick(73);
        Expect(hero.Action==ActionId.Idle && hero.Combo==2 && target.Hp==1350,"late spam buys only one follow-up");
        Reset();
        Tick(1,click);Tick(40);Tick(1,click);Tick(65);Tick(1,click);Tick(10);
        Expect(hero.Combo==3 && hero.BladeAge==10 && target.Hp==1350,"late taps chain on recovery");
        Tick(66);Tick(1,click);
        Expect(hero.Combo==1 && hero.VisualStroke==7,"alternate cleave retains first contact timing");
        Tick(65);Tick(1,click);
        Expect(hero.Combo==2 && hero.VisualStroke==8,"alternate second slash");
        Reset();
        var holdInput=new Command{Attack=true};
        foreach(int delay in new[]{16,43,55,65,69})
        {
            Reset();Tick(1,click);Tick(delay);Tick(1,click);Tick(Math.Max(0,50-delay)+16,holdInput);
            Expect(hero.Combo==4 && hero.Charging && target.Hp==1520,"second press holds for charge at "+delay);
            Tick(27);Expect(hero.Embedded && target.Hp==1190,"second charge hits once at "+delay);
        }
        Reset();
        Tick(1,click);Tick(180,holdInput);
        Expect(hero.Charging && target.Hp==1670,"three-second hold does not swing");
        var at=hero.Position;
        Tick(60,new Command{Attack=true,Move=V.UnitX,Sprint=true});
        Expect(hero.Charging && !hero.Sprinting && V.Distance(hero.Position,at)<1.5f,"carrying the raised sword limits movement");
        Tick(130);Expect(hero.Action==ActionId.Idle && target.Hp==1340,"release hits once then recovers");
        Reset();
        Tick(1,click);Tick(65);Tick(1,click);Tick(60);Tick(21,holdInput);
        Expect(hero.Charging && hero.Combo==4 && hero.ChargeAge>0,"fresh hold in second recovery charges third swing");
        Reset();
        Tick(140,new Command{Attack=true,RepeatAttack=true});
        Expect(hero.Action==ActionId.Blade && hero.Combo==4 && hero.BladeAge>0,"bot may repeat held attacks");
        Reset();
        Tick(1,click);Tick(65);Tick(1,click);Tick(65);Tick(1,click);Tick(14,holdInput);
        Expect(hero.Charging && hero.Combo==4 && target.Hp==1350,"holding the third attack starts a charge");
        Tick(9,holdInput);Tick(26);
        Expect(!hero.Charging && !hero.Embedded && target.Hp==1350,"release resumes the downswing");
        Tick();
        Expect(hero.Embedded && target.Hp==1020,"released charge embeds on impact");
        Tick(38);
        Expect(hero.Embedded,"blade remains planted through tick 39");
        Tick();
        Expect(!hero.Embedded,"blade releases after 39 ticks");
        Reset();
        Tick(1,click);Tick(14,holdInput);
        Expect(hero.Charging && target.Hp==1670,"hold from idle skips previous hits");
        Tick(600,holdInput);
        Expect(hero.Charging && hero.ChargeAge==PickleCombat.ChargeTicks && target.Hp==1670,"hold indefinitely at full power");
        Tick(27);
        Expect(hero.Embedded && hero.Combo==4 && target.Hp==1340,"charged slam lands on release");
        Tick(1,press);
        Expect(!hero.Embedded && hero.Combo==6 && hero.Cd[0]==8,"embedded Q cancels into empowered Upheaval");
        Tick(22);
        Expect(target.Hp==965 && target.Air>0,"empowered eruption hits once");
        Reset();
        foreach(int ticks in new[]{0,45,60,90,600})
        {
            double reach=PickleCombat.Reach(4,ticks);
            Expect(Math.Abs(reach-(ticks==0?4.9:ticks==45?8.2:ticks==60?9.3:11.5))<.001,"charge reach "+ticks);
            foreach(int side in new[]{-1,1})
            {
                Reset();
                target.Position=new V(0,(float)(reach+target.Radius+side*.05));
                hero.BeginStroke(4,14);Tick(ticks,holdInput);Tick(27);
                Expect(target.Hp==1670,"no early slam damage at boundary");
                Tick(PickleCombat.SlamWaveTicks);
                Expect(target.Hp==(side<0?1340:1670),"slam hit boundary "+ticks+" side "+side);
            }
        }
        Reset();
        target.Bind.Mark(4);
        hero.BeginStroke(4,14);Tick(90,holdInput);Tick(27);
        Expect(target.RootTicks==60 && target.RootStacks==1 && target.Hp==1670-330-125,"charged slam adds two marks and carries excess after root burst");
        Reset();
        target.Position=new V(0,10);
        hero.BeginStroke(4,14);Tick(90,holdInput);Tick(27);
        Expect(target.Hp==1670 && hero.Embedded,"distant target waits for the shockwave");
        Tick(1,press);Tick(14);
        Expect(hero.Combo==6 && target.Hp==1340 && target.Air>0,"embedded Q does not erase a travelling slam");
        Reset();
        hero.BeginStroke(4,80);Tick(1,press);
        Expect(!hero.Embedded && hero.Combo!=6,"late Q cannot empower after the blade releases");
        hero.GalleryPose(0,0);Expect(hero.Combo==1,"gallery starts with the first tap");
        hero.GalleryPose(42,0);Expect(hero.Combo==2,"gallery follows with the second tap");
        hero.GalleryPose(130,0);Expect(hero.Embedded,"gallery previews planted blade");
        hero.GalleryPose(155,0);Expect(hero.Combo==6,"gallery previews empowered eruption");
        hero.GalleryPose(200,0);Expect(hero.Action==ActionId.Idle,"gallery settles back to idle");
        hero=new PickleCombat();Tick(1,new Command{Jump=true,Move=V.UnitX,Sprint=true,Cast=Button.E,Aim=V.UnitY,ThrowRange=4.5f});Tick(15);
        Expect(hero.EFrame==15 && hero.Height>1 && hero.Position.X>3.8 && hero.Landing.Y>4,"jump and aimed E together");
        hero=new PickleCombat();Tick(1,new Command{Jump=true});Tick(9);Tick(1,new Command{Cast=Button.R});Tick(32);
        Expect(hero.Height>0 && !hero.Protected,"no aerial ritual");
        Tick();Expect(hero.Height==0 && hero.Protected,"buffer ritual through landing");
        hero=new PickleCombat();Tick(1,new Command{Jump=true,Cast=Button.R});Tick(42);
        Expect(hero.Height>0 && hero.Action==ActionId.Idle,"jump has priority over ritual");
        Tick();Expect(hero.Protected,"simultaneous landing buffer");
        hero=new PickleCombat();Tick(1,new Command{Cast=Button.R});
        Expect(hero.Protected && hero.Receive(9999)==0,"ritual immunity");
        Tick(PickleCombat.RitualTicks);
        Expect(hero.Life==1080 && hero.Receive(100)==72,"warden bark");
        target.Hp=2000;target.Position=V.UnitY*3;
        Tick(1,click);Tick(30);Expect(target.Hp==1775 && target.Slow>0,"smash");
        Tick(22);target.Position=V.UnitY*8;Tick(1,press);
        Tick(47,new Command{Move=V.UnitX,Aim=-V.UnitY,Attack=true});
        Expect(hero.Heavy==29 && hero.Position==V.Zero && hero.Forward==V.UnitY && target.Hp==1775,"heavy plants before impact");
        Tick();Expect(target.Hp==1385 && target.Air==.6 && hero.Events[0].Kind==ActionId.Quake,"Q Earthfall");
        Tick(28);Tick(1,press);
        Expect(hero.Heavy==0 && hero.HeavyCd>0 && target.Hp==1385,"heavy cooldown");
        var leap=new Command{Cast=Button.C};
        target.Position=V.UnitY*12;Tick(1,leap);Tick(22);
        Expect(hero.Height>4.9 && target.Hp==1385,"leap apex");
        Tick(23);Expect(target.Hp==1075 && target.Air==.85 && hero.Height==0,"leap");
        var stone=new Command{Cast=Button.E,ThrowPoint=new V(12,18)};
        Tick(1,stone);target.Position=hero.HurlTarget;
        Expect(hero.Hurl==80 && hero.HurlCd==360 && hero.HurlTarget==new V(12,18),"E Stonecast mark");
        Tick(46,new Command{Aim=-V.UnitX,Move=V.UnitX});Tick(27,new Command{Stunned=true});
        Expect(hero.Hurl==7 && hero.HurlTarget==target.Position && target.Hp==1075,"released stone persists through stun");
        Tick();Expect(target.Hp==795 && target.RootTicks==60 && hero.Events[0].Kind==ActionId.Meteor,"stone impacts once and roots");
        Tick(6);Tick(1,stone);Expect(hero.Hurl==0 && target.Hp==795,"stone cooldown");
        Tick(hero.Life);Expect(hero.Return==PickleCombat.ReturnTicks && hero.Protected,"regrowth");
        Tick(PickleCombat.ReturnTicks);Expect(!hero.Transformed && hero.Cd[3]==80 && hero.Radius==.67,"release");
        Tick(1,new Command{Cast=Button.R});Expect(!hero.Protected,"R cooldown enforced");
        hero=new PickleCombat();
        Tick(1,new Command{ThrowPoint=new V(12,9),Cast=Button.E});Tick(37);Tick(1,tether);Tick(13);
        Tick(1,click);Tick(16);
        Expect(hero.AirCatch && V.Distance(hero.Position,new V(6,4.5f))<.001f &&
               V.Distance(hero.Forward,new V(.8f,.6f))<.001f,"last dash click catches on diagonal");
        Tick(1,new Command{Rooted=true});Tick(20);
        Expect(hero.Height==0 && !hero.AirCatch && !hero.Vaulting &&
               V.Distance(hero.Position,new V(6,4.5f))<.001f,"interrupted midair catch cannot teleport or slam");
        hero=new PickleCombat();Tick(1,new Command{Cast=Button.R});Tick(PickleCombat.RitualTicks);
        Tick(1,click);Tick(29);Tick(1,new Command{Stunned=true});
        Expect(hero.Smash==0 && hero.Events.Count==0,"stun cancels smash before contact");
        Tick(1,press);Tick(47);Tick(1,new Command{Stunned=true});
        Expect(hero.Heavy==0 && hero.Events.Count==0,"stun cancels Earthfall");
        Tick(1,stone);Tick(45);Tick(1,new Command{Stunned=true});
        Expect(hero.Hurl==0 && hero.Events.Count==0,"stun cancels Stonecast before release");
        Tick(360);Tick(1,new Command{Cast=Button.E,ThrowPoint=new V(21,21)});
        Expect(Math.Abs(hero.HurlTarget.Length()-22)<.002f,"max cast distance");
        target.Position=hero.HurlTarget;Tick(73);target.Position=V.Zero;
        int safe=target.Hp;Tick();Expect(target.Hp==safe,"step out of Stonecast");
        Tick(1,leap);Tick(6);Expect(hero.Leap==45 && hero.Hurl==0,"queued leap out of E");
        Tick(45);Tick(330);
        Tick(hero.Life-45);Tick(1,leap);
        Expect(hero.Leap==0 && hero.Life==44,"insufficient life for leap");
        Tick(44);Expect(hero.Protected && hero.Receive(99999)==0,"return protected until regrown");
        int elapsedReturn=0;
        foreach(int pose in new[]{44,56,72,96,111,142,209})
        {
            int tick=pose;
            Tick(tick-elapsedReturn); elapsedReturn=tick;
            Expect(hero.ReturnPose==pose && hero.Return==PickleCombat.ReturnAt(pose),"return sound and sword pose "+pose);
        }
        Tick(PickleCombat.ReturnTicks-elapsedReturn);
        Expect(hero.Receive(100)==100 && !hero.Protected,"protection ends on final return tick");
        target.Bind=default;target.Hp=3000;target.Air=target.Height=0;
        hero=new PickleCombat();
        target.Position=V.UnitY*2;
        for(int i=0;i<5;i++)
        {
            int swing=i%3+1;
            Tick(1,click);Tick(contacts[swing]);
            Expect(hero.Combo==swing && target.RootStacks==(i+1)%5,"tap chain and root mark "+(i+1));
            if(i<4)Tick(lengths[swing]-contacts[swing]);
        }
        Expect(target.RootStacks==0 && target.RootTicks==60,"fifth consumes marks and roots");
        Tick(59);Expect(target.RootTicks==1,"root lasts full second");
        Tick();Expect(target.RootTicks==0,"root releases");
        Tick(1,click);Tick(contacts[3]);Expect(hero.Combo==3 && target.RootStacks==1,"fresh marks after root");
        Tick(360);Expect(target.RootStacks==0,"marks expire after 6 s");
        target.Position=V.Zero;target.Hp=3000;
        var recast=new Command{Cast=Button.R};
        hero=new PickleCombat();Tick(1,recast);Tick(PickleCombat.RitualTicks);
        Tick(1,new Command{Cast=Button.E,ThrowPoint=V.Zero});
        Tick(46);Tick(1,recast);
        Expect(hero.Life>0 && hero.HurlTarget==V.Zero,"recast preserves point blank stone in flight");
        Tick(27);Expect(target.RootTicks==60 && target.Hp==2720,"point blank stone roots");
        Tick();Expect(hero.Return==PickleCombat.ReturnTicks && hero.Life==0,"early return after projectile");
        Tick(PickleCombat.ReturnTicks);Expect(hero.Cd[3]==80 && !hero.Transformed,"early return cooldown");
        hero=new PickleCombat();Tick(1,recast);Tick(PickleCombat.RitualTicks);
        Tick(1,new Command{Cast=Button.C,ThrowPoint=V.Zero});Tick(22);Tick(1,recast);
        Expect(hero.Height>4.9 && hero.Position==V.Zero,"point blank leap rises without translation");
        Tick(22);Expect(hero.Height==0 && target.Hp==2410,"recast preserves leap impact");
        Tick();Expect(hero.Return==PickleCombat.ReturnTicks,"recast after leap landing");
        hero=new PickleCombat();Tick(1,recast);Tick(PickleCombat.RitualTicks);
        Tick(1,press);Tick(8);Tick(1,recast);
        Expect(hero.Return==PickleCombat.ReturnTicks && hero.Heavy==0,"early R cancels grounded windup");
        var wardenInputs=new[]{new Command{Click=true},press,stone,leap};
        var wardenActions=new[]{ActionId.Claw,ActionId.Quake,ActionId.Meteor,ActionId.Rush};
        for(int from=0;from<4;from++)
        for(int to=0;to<4;to++)
        {
            hero=new PickleCombat();Tick(1,new Command{Cast=Button.R});Tick(PickleCombat.RitualTicks);
            Tick(1,wardenInputs[from]);
            int total=hero.Smash+hero.Heavy+hero.Hurl+hero.Leap;
            Tick(total-6);Tick(1,wardenInputs[to]);Tick(5);
            bool recovered=hero.Action==ActionId.Idle;
            Tick(from==3 && to==0?12:1);
            var expected=from==to && to>0?ActionId.Idle:wardenActions[to];
            Expect(recovered && hero.Action==expected,"Warden late input "+wardenActions[from]+" to "+wardenActions[to]);
        }
    }
}
