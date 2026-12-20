// Deterministic solo-controller experiments. No teleports, HP overrides,
// cooldown adjustments or direct calls into the combat resolution code.
using System;
using static System.Math;
using ChudSelect.Frontend;

class HuntRoutes
{
    static void Main(string[] args)
    {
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
            // Pair the same champion, route origin and defensive timing. Only
            // the decision to switch away from an unavailable leg differs.
            Console.WriteLine("hero route result seconds firstHitTick preTowerDamage hp bossHp rakes grabs crushers slamDodges maxDeck startLeg rollLead");
            foreach(string id in PartySession.Heroes)
                foreach(int start in new[]{0,1})
                    foreach(int lead in new[]{4,8,11,16,20})
                        foreach(string route in new[]{"duel","switch"})Run(id,route,start,lead,true);
            return;
        }
        Console.WriteLine("hero route result seconds firstHitTick preTowerDamage hp bossHp rakes grabs crushers slamDodges maxDeck");
        foreach(string id in PartySession.Heroes)
            foreach(string route in new[]{"primary","duel","roofs","switch"})Run(id,route);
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
                    p.Deck!=b.WalkingFloor(p.X,p.Z))fail("invalid entry");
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
                int first=-1,tick=0,grab=0,dodges=0,prev=0,held=0,leg=route=="roofs"?2:start;
                int cut=0,wounds=0;
                float pre=0,height=0;int rake=0,crush=0;
                bool approach=route=="roofs",last=false;
                while(b.Winner<0 && tick<7200)
                {
                    tick++;
                    if(tick==1){b.Step(1f/60,0,0,0,false,false,false,0);continue;}
                    if(route=="switch" && b.Limbs[leg].Hp<=0 && b.HuntTick>=132 &&
                        !b.Severed(leg^1) && b.Limbs[leg^1].Hp>0)leg^=1;
                    // Keep the fixed-leg strategy during ordinary lifts. Only
                    // retire a target permanently once the limb is gone.
                    if(route!="sever" && b.Severed(leg))
                    {
                        int next=-1;
                        for(int i=1;i<=3;i++)
                        {
                            int candidate=leg^i;
                            if(b.Severed(candidate))continue;
                            if(next<0 || b.Limbs[candidate].Hp>0)next=candidate;
                            if(b.Limbs[candidate].Hp>0)break;
                        }
                        if(next>=0)leg=next;
                    }
                    var q=!b.Severed(leg) || route=="sever"?b.Limbs[leg]:
                        b.Exposed?b.Claw:b.Limbs[4].Hp>0?b.Limbs[4]:p;
                    if(approach && p.X< -39 && p.Z< -33)approach=false;
                    float dx=approach?-40-p.X:q.X-p.X,dz=approach?-34-p.Z:q.Z-p.Z;
                    float r=(float)Sqrt(dx*dx+dz*dz);
                    float yaw=(float)(Atan2(dx,dz)*180/PI);
                    bool primary=route=="primary";
                    bool threat=b.Strike>0 && b.Age==-lead && b.Danger(p.X,p.Z);
                    bool danger=b.HookAt>0 && b.HookAge==-9;
                    bool roll=!primary && p.RollCooldown==0 && (threat || danger || b.Backlash && !b.EvadedSlam(p) && tick%3==0 && Abs(b.WaveRadius-Sqrt(Pow(p.X-b.AimX,2)+Pow(p.Z-b.AimZ,2)))<.9);
                    bool moving=r>(approach?.22f:1.4f);
                    bool inRange=q!=p && !approach && r<3 && q.Hp>0;
                    int skill=0;
                    if(!primary && !roll && inRange && tick%15==0 && p.Cd[1]<=0)skill=1;
                    bool attack=!roll && inRange && skill==0 && (primary || tick%32<27);
                    bool leap=!primary && held>=9;
                    b.Step(1f/60,moving?dx/r:0,moving?dz/r:0,yaw,attack,moving,leap,skill,click:attack&&!last,guard:roll);
                    if(route=="sever")
                    {
                        int stage=b.Wound(leg);
                        if(stage<wounds || stage>3)throw new Exception($"{id} invalid wound transition {wounds} to {stage}");
                        if(cut==0 && b.Severed(leg))
                        {
                            cut=b.CutTick(leg);
                            if(cut!=b.HuntTick || stage!=3 || wounds==0 || first<0)
                                throw new Exception($"{id} premature cut at {cut}, stage {wounds} to {stage}");
                        }
                        wounds=stage;
                        if(cut>0)
                        {
                            if(!b.Severed(leg) || b.CutTick(leg)!=cut || q.Hp>0 || b.StompIn(leg)>0 || b.JointLift(leg)>0)
                                throw new Exception($"{id} severed leg active at {b.HuntTick}");
                            // Stay beside the stump longer than a full lift and return.
                            if(b.HuntTick-cut>=300)
                            {
                                Console.WriteLine($"PASS {id} leg={leg} first={first} cut={cut} untargetable through {b.HuntTick}");
                                return;
                            }
                        }
                    }
                    last=attack;height=Max(height,p.Deck);
                    if(b.HuntTick<360)pre=b.Claw.MaxHp-b.Claw.Hp;
                    if(first==-1 && p.Damage>0)first=b.HuntTick;
                    if(b.HookAt>0 && b.HookAt!=prev){prev=b.HookAt;if(b.HookMode==1)rake++;if(b.HookMode==3)crush++;}
                    held=b.HookVictim==p.Id?held+1:0;
                    if(held==1)grab++;
                    if(b.Age==0 && b.EvadedSlam(p))dodges++;
                }
                if(route=="sever")throw new Exception($"{id} ended at {b.HuntTick}, wounds={wounds}, cut={cut}, winner={b.Winner}");
                Console.WriteLine($"{id} {route} {(b.Winner==0?"won":b.Winner==1?"lost":"timeout")} {tick/60f:0.0} {first} {pre:0} {p.Hp:0} {b.Claw.Hp:0} {rake} {grab} {crush} {dodges} {height:0.0}"+(compare?$" {start} {lead}":""));
            }
        }
    }
}

