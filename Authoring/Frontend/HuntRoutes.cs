// Deterministic solo-controller experiments. No teleports, HP overrides,
// cooldown adjustments or direct calls into the combat resolution code.
using System;
using static System.Math;
using ChudSelect.Frontend;

class HuntRoutes
{
    static void Main(string[] args)
    {
        if(args.Length==1 && args[0]=="entrance")
        {
            foreach(string hero in PartySession.Heroes)
                foreach(int lane in new[]{-1,1})Entrance(hero,lane);
            return;
        }
        if(args.Length==1 && args[0]=="sever")
        {
            foreach(string hero in PartySession.Heroes)Run(hero,"sever");
            return;
        }
        if(args.Length==1 && args[0]=="studies")
        {
            Console.WriteLine("study hero result seconds hp bossHp marks scars slamDodges peakBrood kills maxKillsInTick maxCharge spent");
            foreach(string hero in PartySession.Heroes)ClawRun(hero);
            for(int trial=1;trial<=10;trial++)
                foreach(string id in PartySession.Heroes)Study(id,trial);
            return;
        }
        if(args.Length==1 && args[0]=="compare")
        {
            Console.WriteLine("hero route result seconds firstHitTick hp bossHp mutationTicks slamDodges peakBrood startSide rollLead");
            foreach(string id in PartySession.Heroes)
                foreach(int start in new[]{0,1})
                    foreach(int lead in new[]{4,8,11,16,20})
                        foreach(string route in new[]{"duel","switch"})Run(id,route,start,lead,true);
            return;
        }
        foreach(string id in PartySession.Heroes)Pressure(id);
        Console.WriteLine("hero route result seconds firstHitTick hp bossHp mutationTicks slamDodges peakBrood");
        foreach(string id in PartySession.Heroes)
            foreach(string route in new[]{"primary","duel","climb","switch"})Run(id,route);
    }

    static void Entrance(string id,int lane)
    {
        using(var party=new PartySession(true))
        {
            party.HostSolo("Entrance");party.SetMode("titan");party.Pick(id);party.Ready(true);
            for(int i=0;i<240;i++)party.Tick(1f/60);
            using(var b=new SharedBattle(party))
            {
                b.BeginProcession();
                float x=b.Me.X,health=b.Me.Hp;
                int solo=0,paired=0;
                for(int frame=1;frame<=1200;frame++)
                {
                    bool press=frame>300 && frame%15==0;
                    b.Step(1f/60,lane,0,lane*90,press,false,press,press?1:0,click:press,guard:frame>=1190);
                    int tick=b.HuntTick;
                    if(tick!=frame-1088 || b.EnteringCourt!=(frame<1200) || b.Me.Hp!=health ||
                       b.Me.RollTicks>0 || b.ClawInReach || b.Strike>0)
                        throw new Exception($"Unexpected entrance state {id} {lane} {frame}");
                    if(frame==45 && lane*(b.Me.X-x)<.5f)throw new Exception("No approach steering");
                    if(frame>=300 && (Abs(b.Me.X-x)>.001f || Abs(b.Me.Z+14)>.001f))
                        throw new Exception("Camera subject left the mark");
                    int side=SharedBattle.RisingSide(tick);
                    if(side<0)solo++;
                    if(tick>=-210 && tick< -12 && side==0)paired++;
                    if(side!=(tick>=-220 && tick< -210?-1:0) || SharedBattle.SecondRise!=-116)
                        throw new Exception("Wrong mirrored lift or outer crest");
                }
                b.Step(1f/60,0,1,0,false,false,false,0,guard:true);
                if(b.Me.Z<=-14 || b.Me.RollTicks>0 || solo!=10 || paired!=198)
                    throw new Exception("Unclean handoff");
                Console.WriteLine($"PASS {id} lane={lane} 1200 ticks, ridge, lead={solo}, mirrored={paired}, outer crest at -116, input restored");
            }
        }
    }

    static void Pressure(string id)
    {
        using(var party=new PartySession(true))
        {
            party.HostSolo("Pressure");party.SetMode("titan");party.Pick(id);party.Ready(true);
            for(int i=0;i<240;i++)party.Tick(1f/60);
            using(var b=new SharedBattle(party))
            {
                int bites=0,peak=0,lastBite=-100;
                float pressure=0;
                for(int i=0;i<1200 && b.HuntTick<550;i++)
                {
                    float before=b.Me.Hp;
                    b.Step(1f/60,0,0,0,false,false,false,0);
                    int active=0;
                    if(b.Age<0 && b.HuntTick>400)pressure+=Max(0,before-b.Me.Hp);
                    foreach(var q in b.Brood)if(q.Hp>0)
                    {
                        if(q.Bite==-55)
                        {
                            if(b.HuntTick-lastBite<16)throw new Exception("Pack lunges overlapped");
                            lastBite=b.HuntTick;bites++;
                        }
                        if(q.Bite>0)active++;
                    }
                    peak=Max(peak,active);
                }
                Console.WriteLine($"{id} swarm bites {bites} simultaneous {peak} unattended damage {pressure:0}");
                if(bites<2 || peak!=2 || pressure<30)throw new Exception("Hatchlings failed to harry an idle hunter before first impact");
            }
        }
    }

    static void ClawRun(string id)
    {
        using(var party=new PartySession(true))
        {
            party.HostSolo("Ascent");party.SetMode("titan");party.Pick(id);party.Ready(true);
            for(int i=0;i<240;i++)party.Tick(1f/60);
            using(var b=new SharedBattle(party))
            {
                b.ChooseHunt(3);
                b.BeginProcession();
                float high=0;
                bool exit=false;
                for(int i=0;i<1200 && b.Winner<0;i++)
                {
                    bool go=b.BridgeDown && b.Age>=27;
                    // Walk on and steer across the edge. No jumps or attack assists.
                    b.Step(1f/60,go && high<3?b.Side:0,go && high>=3?1:0,0,false,true,false,0);
                    if(b.OnTine)high=Max(high,b.Me.Deck);
                    if(high>=3 && !b.OnTine && b.BridgeDown && b.Me.Deck<.6f){exit=true;break;}
                }
                if(!exit)throw new Exception($"Claw traversal {id} height {high}, hp {b.Me.Hp}, tick {b.HuntTick}");
                Console.WriteLine($"Ascent {id} walked off after {high:0.00} m");
            }
        }
    }

    // Each study starts through the actual procession. The controller approaches
    // the first objective, then hunts nearby anatomy with the champion's kit.
    // Results measure one repeatable tactic, not human difficulty or win rates.
    static void Study(string id,int trial)
    {
        using(var party=new PartySession(true))
        {
            party.HostSolo("Study");party.SetMode("titan");party.Pick(id);party.Ready(true);
            for(int i=0;i<240;i++)party.Tick(1f/60);
            using(var b=new SharedBattle(party))
            {
                var p=b.Me;
                Action<string> fail=message=>{throw new Exception($"Study {trial} {id} {message}");};
                if(!b.Ready || p.Champion!=id)fail("invalid setup");
                b.ChooseHunt(trial);
                b.BeginProcession();
                if(b.Trial!=trial || p.X!=b.GateX || p.Z!=b.GateZ ||
                    Abs(p.Deck-b.WalkingFloor(p.X,p.Z))>.0001f)fail("invalid entry");
                for(int n=0;b.EnteringCourt && n<600;n++)b.Step(1f/60,0,0,0,false,false,false,0);
                if(b.EnteringCourt || b.HuntTick!=112)fail("failed handoff");
                int ticks=0,kills=0,peak=0,burst=0,charge=0,spent=0,dodges=0;
                bool last=false;
                var alive=new bool[b.Brood.Length];
                while(b.Winner<0 && ticks++<7200)
                {
                    BattlePlayer target=null;
                    float best=float.MaxValue;
                    foreach(var q in b.Limbs)
                    {
                        if(q==null || q.Hp<=0)continue;
                        float score=Abs(q.X-p.X)+Abs(q.Z-p.Z)+Abs(q.Deck-p.Deck);
                        if(trial==9 && Abs(q.X-b.MarkX)<3)score-=30;
                        if(score<best){best=score;target=q;}
                    }
                    if(b.Exposed && Abs(b.AimX-p.X)+Abs(b.AimZ-p.Z)<7)target=b.Claw;
                    if((trial==3 && b.BroodCharge<3) || trial==10)
                    {
                        best=trial==3?float.MaxValue:5;
                        foreach(var q in b.Brood)
                        {
                            if(q.Hp<=0)continue;
                            float score=Abs(q.X-p.X)+Abs(q.Z-p.Z);
                            if(score<best){best=score;target=q;}
                        }
                    }
                    float dx=target==null?0:target.X-p.X,dz=target==null?0:target.Z-p.Z;
                    bool objective=b.MarkCount>0 &&
                        (trial==2 && b.Resonance>=0 || trial==6 && b.TrialAge<93 || trial==7 && b.TrialAge<55);
                    if(objective){dx=b.MarkX-p.X;dz=b.MarkZ-p.Z;}
                    if(trial==4 && b.HuntTick<201){dx=-1;dz=0;objective=true;}
                    if(trial==5 && b.HuntTick<209){dx=dz=0;objective=true;}
                    if(trial==8 && b.MarkCount>0 && b.TrialAge>=32 && b.TrialAge<54)
                    {dx=1;dz=0;objective=true;}
                    float r=(float)Sqrt(dx*dx+dz*dz);
                    bool moving=r>(objective?.25f:1.35f);
                    // Estimate the crossing from current distance and speed.
                    // Pulse F for one tick. A held input cannot start another roll.
                    bool wave=trial==2 && b.MarkCount>0 && b.Resonance==0 && b.TrialAge>=15;
                    bool roll=p.RollCooldown==0 && (b.Strike>0 && b.Age==-11 && b.Danger(p.X,p.Z)
                        || trial!=4 && b.HookAt>0 && b.HookAge==-9
                        || wave && Abs(r-b.Tide)<1.8f && b.TrialAge%5==0);
                    bool jump=b.HookVictim==p.Id || trial==1 && b.TrialAge==39
                        || wave && r>b.Tide+2 && r<b.Tide+6;
                    bool attack=!objective && target!=null && r<3 && !roll;
                    int skill=attack && p.Cd[1]<=0 && ticks%15==0?1:0;
                    attack=attack && skill==0 && ticks%32<27;
                    int before=b.BroodCharge;
                    b.Step(1f/60,moving?dx/r:0,moving?dz/r:0,(float)(Atan2(dx,dz)*180/PI),
                        attack,moving,jump,skill,click:attack&&!last,guard:roll);
                    last=attack;
                    if(b.Age==0 && b.EvadedSlam(p))dodges++;
                    if(b.BroodCharge<before)spent++;
                    charge=Max(charge,b.BroodCharge);
                    int count=0,priorKills=kills;
                    for(int i=0;i<alive.Length;i++)
                    {
                        bool active=b.Brood[i].Hp>0;
                        if(active)count++;
                        // Exclude minions removed by end-of-match cleanup.
                        else if(alive[i] && b.Winner<0)kills++;
                        alive[i]=active;
                    }
                    peak=Max(peak,count);
                    burst=Max(burst,kills-priorKills);
                    if(float.IsNaN(p.X+p.Z+p.Deck+p.Hp+b.Claw.Hp))fail("invalid simulation");
                    if(b.HuntTick==138)
                    {
                        if(b.MarkCount!=1)fail("missing opener");
                        int hook=trial==4?3:trial==5?1:trial==7?2:trial==10?2:0;
                        if(hook>0 && (b.HookMode!=hook || b.HookAge>=0))fail("missing second claw");
                        if((trial==3 && count<5) || (trial==10 && count<2))fail("missing hatchlings");
                    }
                    // Mark the actual moving joint. TestPattern precedes this
                    // tick's attacks, so a same-tick cut still owns that mark.
                    if(trial==9 && b.HuntTick>=138)
                    {
                        for(int n=0;n<4;n++)
                        {
                            int k=(b.MarkCount&1)^n;
                            if(b.Severed(k) && b.CutTick(k)<b.HuntTick)continue;
                            var marked=b.Limbs[k];
                            if(Abs(b.MarkX-marked.X)>.05f || Abs(b.MarkZ-marked.Z)>.05f)
                                fail("lost moving joint after retarget");
                            break;
                        }
                    }
                    if(b.HuntTick==192 && (trial==1 || trial==8 || trial==10) && b.Scars.Count==0)
                        fail("strike left no crater");
                    if(b.HuntTick==200 && trial==4 && b.RuinTick[0]==0)fail("tower failed to fall");
                    if(b.HuntTick==201 && trial==5 && b.RuinTick[1]!=0)fail("rake cut before crossing");
                    if(b.HuntTick==230 && trial==6 && b.FrostLine<4.5f)fail("frost never rose");
                    if(b.HuntTick==192 && trial==2 && b.Tide<7)fail("wave never advanced");
                    if(b.HuntTick==192 && trial==7 && b.LastBreak!=192)fail("rescue missed");
                }
                if(b.MarkCount<1 || b.Winner<0)fail("no result");
                if(trial==3 && (burst<2 || charge!=3 || spent==0))fail("missing multi-kill, full charge or discharge");
                Console.WriteLine($"{trial} {id} {(b.Winner==0?"won":"lost")} {ticks/60f:0.0} {p.Hp:0} {b.Claw.Hp:0} {b.MarkCount} {b.Scars.Count} {dodges} {peak} {kills} {burst} {charge} {spent}");
            }
        }
    }

    static void Run(string id,string route,int start=0,int lead=11,bool compare=false)
    {
        using(var party=new PartySession(true))
        {
            party.HostSolo("Hunt");
            party.SetMode("titan");
            party.Pick(id);
            party.Ready(true);
            for(int i=0;i<240;i++)party.Tick(1f/60);
            using(var b=new SharedBattle(party))
            {
                var p=b.Me;
                if(!b.Ready || p.Champion!=id)throw new Exception("Invalid solo setup");
                int first=-1,tick=0,dodges=0,mutation=0,peak=0;
                int impact=-1;
                bool dived=false,rebounded=false,sentry=false;
                bool last=false,opened=false,second=false,rode=false;
                while(b.Winner<0 && tick++<7200)
                {
                    bool primary=route=="primary";
                    bool climb=route=="climb" && b.Exposed;
                    // Approach the walkable tip before steering toward the outer plate.
                    bool retreat=climb && b.Age>b.ExposureTicks-65;
                    bool mount=climb && (!p.RidingTine || retreat);
                    float tx=retreat?b.AimX-b.Side:mount?b.AimX+b.Side*.42f:climb?b.PlateX(2):b.PlateHealth(1)==0?b.PlateX(1):b.PlateX(0);
                    float tz=b.AimZ;
                    bool attackable=b.Exposed;
                    int living=0;
                    float nearest=b.Exposed?(route=="switch"?5:2.7f):12;
                    foreach(var q in b.Brood)
                    {
                        if(q.Hp<=0)continue;
                        living++;
                        float distance=(float)Sqrt(Pow(q.X-p.X,2)+Pow(q.Z-p.Z,2));
                        if(distance>=nearest || primary || climb)continue;
                        nearest=distance;
                        tx=q.X;tz=q.Z;attackable=true;
                    }
                    if(b.Exposed)peak=Max(peak,living);
                    if(route=="climb" && !climb && Math.Abs(p.X)>3.5f){tx=0;tz=p.Z;attackable=true;}
                    float dx=tx-p.X,dz=tz-p.Z;
                    float r=(float)Sqrt(dx*dx+dz*dz);
                    float yaw=(float)(Atan2(dx,dz)*180/PI);
                    bool threat=b.Strike>0 && b.Age==-lead && b.Danger(p.X,p.Z);
                    bool roll=!primary && p.RollCooldown==0 && threat;
                    bool moving=attackable && r>(mount?.08f:1.35f);
                    bool ready=attackable && !mount && r<(climb?1.6f:3) && (b.Age>=0 || b.Age< -90);
                    int skill=!primary && ready && tick%15==0 && p.Cd[1]<=0?1:0;
                    bool attack=ready && skill==0 && (primary || tick%32<27);
                    b.Step(1f/60,roll?0:moving?dx/r:0,roll?(start==0?-1:1):moving?dz/r:0,yaw,attack,moving,false,skill,click:attack&&!last,guard:roll);
                    if(p.RidingTine && Math.Abs(p.X-b.AimX)>8)rode=true;
                    if(route=="climb" && b.Mutating && (p.RidingTine || p.Deck<b.WalkingFloor(p.X,p.Z)-.25f))throw new Exception("unsafe dismount");
                    if(b.Strike>0 && !b.Mutating && b.Age>=-24 && b.Age<=(b.SweepAttack?28:60) &&
                        Array.Exists(b.Brood,q=>q.Hp>0 && q.Bite==-55))
                        throw new Exception("Bite interrupted the landing window");
                    if(b.HookAt>0 || Array.Exists(b.Limbs,x=>x.Hp>0))throw new Exception("phantom limb");
                    if(b.Mutating)
                    {
                        if(b.Exposed || b.Claw.Hp!=b.Claw.MaxHp*.5f || !opened)throw new Exception("mutation bypass");
                        mutation++;
                    }
                    if(!b.SecondClaw && b.ShellOpen)opened=true;
                    if(b.SecondClaw && b.ShellOpen)second=true;
                    if(b.Strike>0 && !b.Mutating && b.Age==0)
                    {
                        if(impact>=0 && b.HuntTick-impact<=SharedBattle.RollRecharge)
                            throw new Exception("strike chain starves roll recovery");
                        impact=b.HuntTick;
                        if(b.SecondClaw)
                        {
                            if(!dived && b.Pattern!=3)throw new Exception("missing mutation hammer");
                            if(b.Pattern==3)dived=true;
                        }
                    }
                    if(b.SweepAttack && (b.Exposed || b.BridgeDown))throw new Exception("rake creates phantom target");
                    if(!sentry && b.BridgeDown && b.ShellOpen)
                        foreach(var q in b.Brood)if(q.Hp>0 && b.IsSentry(q))sentry=true;
                    if(b.Rebound)
                    {
                        if(!b.Backlash || b.EvadedSlam(p) || !b.SecondClaw || !b.BridgeDown ||
                            Abs(b.WaveRadius-(.4f+12.6f*(b.Age-100)/49))>.001f)
                            throw new Exception("incorrect outward crest");
                        rebounded=true;
                    }
                    if(b.Exposed && Abs(b.Claw.X-b.AimX)>.01f)throw new Exception("contact shifted shared claw");
                    if(first<0 && b.Claw.Hp<b.Claw.MaxHp)first=b.HuntTick;
                    if(b.Age==0 && b.EvadedSlam(p) && !b.Mutating)dodges++;
                    last=attack;
                }
                if(b.Winner==0 && (mutation!=SharedBattle.MutationTicks || !second || peak<1))throw new Exception("missing phase");
                if(b.Winner==0 && !dived)throw new Exception("missing second-claw hammer");
                if(route=="sever" && (!sentry || !rebounded))throw new Exception($"Missing sentry or outward crest {id}");
                if(route=="climb" && (!rode || b.Winner!=0))throw new Exception($"Failed climb {id} mounted={rode}");
                if(route=="sever" && b.Winner!=0)throw new Exception($"Failed claw sever {id}: {b.Claw.Hp} HP, {mutation} mutation ticks");
                Console.WriteLine($"{id} {route} {(b.Winner==0?"won":b.Winner==1?"lost":"timeout")} {tick/60f:0.0} {first} {p.Hp:0} {b.Claw.Hp:0} {mutation} {dodges} {peak}"+(compare?$" {start} {lead}":""));
            }
        }
    }
}
