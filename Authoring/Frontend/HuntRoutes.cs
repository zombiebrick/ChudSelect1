// Deterministic solo-controller experiments. No teleports, HP overrides,
// cooldown adjustments or direct calls into the combat resolution code.
using System;
using static System.Math;
using ChudSelect.Frontend;

class HuntRoutes
{
    static void Main(string[] args)
    {
        if(args.Length==1 && args[0]=="compare")
        {
            // Pair the same champion, route origin and defensive timing. Only
            // the decision to switch away from an unavailable leg differs.
            Console.WriteLine("hero route result seconds firstHitTick preTowerDamage hp bossHp rakes grabs crushers counters maxDeck startLeg guardLead");
            foreach(string id in PartySession.Heroes)
                foreach(int start in new[]{0,1})
                    foreach(int lead in new[]{4,8,11,16,20})
                        foreach(string route in new[]{"duel","switch"})Run(id,route,start,lead,true);
            return;
        }
        Console.WriteLine("hero route result seconds firstHitTick preTowerDamage hp bossHp rakes grabs crushers counters maxDeck");
        foreach(string id in PartySession.Heroes)
            foreach(string route in new[]{"primary","duel","roofs","switch"})Run(id,route);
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
                int first=-1,tick=0,grab=0,guarded=0,prev=0,held=0,leg=route=="roofs"?2:start;
                float pre=0,height=0;int rake=0,crush=0;
                bool approach=route=="roofs",last=false;
                while(b.Winner<0 && tick<7200)
                {
                    tick++;
                    if(tick==1){b.Step(1f/60,0,0,0,false,false,false,0);continue;}
                    if(route=="switch" && b.Limbs[leg].Hp<=0 && b.HuntTick>=132)leg=1-leg;
                    var q=b.Limbs[leg];
                    if(approach && p.X< -39 && p.Z< -33)approach=false;
                    float dx=approach?-40-p.X:q.X-p.X,dz=approach?-34-p.Z:q.Z-p.Z;
                    float r=(float)Sqrt(dx*dx+dz*dz);
                    float yaw=(float)(Atan2(dx,dz)*180/PI);
                    bool primary=route=="primary";
                    bool threat=b.Strike>0 && b.Age<0 && b.Age>=-lead && b.Danger(p.X,p.Z);
                    bool danger=b.HookAt>0 && b.HookAge<0 && b.HookAge>=-9;
                    bool guard=!primary && (threat || danger || b.Backlash && Abs(b.WaveRadius-Sqrt(Pow(p.X-b.AimX,2)+Pow(p.Z-b.AimZ,2)))<.9);
                    bool moving=r>(approach?.22f:1.4f);
                    bool inRange=!approach && r<3 && q.Hp>0;
                    int skill=0;
                    if(!primary && !guard && inRange && tick%15==0 && p.Cd[1]<=0)skill=1;
                    bool attack=!guard && inRange && skill==0 && (primary || tick%32<27);
                    bool leap=!primary && held>=9;
                    b.Step(1f/60,moving?dx/r:0,moving?dz/r:0,yaw,attack,moving,leap,skill,click:attack&&!last,guard:guard);
                    last=attack;height=Max(height,p.Deck);
                    if(b.HuntTick<360)pre=b.Claw.MaxHp-b.Claw.Hp;
                    if(first==-1 && p.Damage>0)first=b.HuntTick;
                    if(b.HookAt>0 && b.HookAt!=prev){prev=b.HookAt;if(b.HookMode==1)rake++;if(b.HookMode==3)crush++;}
                    held=b.HookVictim==p.Id?held+1:0;
                    if(held==1)grab++;
                    if(b.Age==0 && b.Catching)guarded++;
                }
                Console.WriteLine($"{id} {route} {(b.Winner==0?"won":b.Winner==1?"lost":"timeout")} {tick/60f:0.0} {first} {pre:0} {p.Hp:0} {b.Claw.Hp:0} {rake} {grab} {crush} {guarded} {height:0.0}"+(compare?$" {start} {lead}":""));
            }
        }
    }
}

