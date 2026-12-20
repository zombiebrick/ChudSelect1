using ChudSelect.Champions.Broccosloan;
using System;
using System.Linq;
using V=System.Numerics.Vector2;
static class Trace {
 static void Main(){
 var hero=new PickleCombat();var empty=new Enemy[0];int errors=0,walkingTicks=0,autoSteps=0;
 V recallOrigin=V.Zero;
 for(int frame=0;frame<1420;frame++){
 int before=errors;int tick=frame-120;
                if(tick>=421)tick-=Math.Min(66,tick-421);
                bool run=tick>=9 && tick<64;
                var forward=System.Numerics.Vector2.UnitY;
                bool heave=tick>=246 && tick<441;
                var step=run && tick<29?new System.Numerics.Vector2(.707107f,.707107f):run?forward:
                    heave?(tick<295?forward:tick<332?new System.Numerics.Vector2(.707107f,-.707107f):
                    new System.Numerics.Vector2(-.707107f,.707107f)):System.Numerics.Vector2.Zero;
                bool basic=tick>=112 && tick<219;
                if(tick>=64 && tick<112)step=System.Numerics.Vector2.UnitY;
                if(basic)
                    step=tick<141?new System.Numerics.Vector2(.707107f,.707107f):
                        tick<173?-System.Numerics.Vector2.UnitX:
                        tick<198?new System.Numerics.Vector2(.707107f,-.707107f):forward;
                var facing=forward;var start=hero.Position;
                var key=tick==246 || tick==301 || tick==442?Button.Q:tick==330||tick==367?Button.E:Button.None;
                bool sprint=tick>=24;
                int capture=frame;
                int review=frame-MathClamp(frame-541,0,66);
                review-=MathClamp(review-1111,0,44);
                if(review>=622)
                {
                    if(review==622)hero.Position=new System.Numerics.Vector2(2,-20);
                    step=review<772?forward:review>=931 && review<989?System.Numerics.Vector2.UnitX:System.Numerics.Vector2.Zero;
                    facing=forward;
                    sprint=review>=712 && review<772;
                    if(review==890)key=Button.E;
                    if(review==1150 || review==1200 || review==1264)key=Button.Q;
                }
                V? castPoint=null;hero.Step(new Command{ThrowPoint=castPoint,Aim=facing,Move=step,Sprint=sprint,Jump=tick==64 || tick==173 || review==877 || review==1140 || review==1195 || review==1251,Attack=tick>=112 && tick<211 || review==1142,Click=tick==372 || review==1074 || review==1167,Cast=key,ThrowRange=review>=622?8.3f:4.5f},empty);
                if(review==890 && (hero.EFrame!=0 || hero.Height<1))errors++;
                if(review==1166 && (hero.Height!=0 || hero.DiveZoom<.9f || !hero.Events.Any(e=>e.Kind==ActionId.Fault)))errors++;
                if(review==1172 && (hero.Action!=ActionId.Blade || hero.Combo!=2))errors++;
                if(review==1224 && (hero.Height<1 || !hero.Events.Any(e=>e.Kind==ActionId.Spin)))errors++;
                if(review==1276 && (hero.Height!=0 || !hero.Events.Any(e=>e.Kind==ActionId.Slam)))errors++;
                if(tick==188 && (!hero.FastThird || hero.Height!=0 || !hero.Events.Any(e=>e.Damage==156)))errors++;
                if(tick==474 && (hero.Vaulting || !hero.Events.Any(e=>e.Kind==ActionId.Slam && e.Damage==275)))errors++;
                if(review==1073 && hero.VaultWindow<=0)errors++;
                if(review==1086 && (!hero.Vaulting || !hero.Events.Any(e=>e.Kind==ActionId.Slam && e.Damage==340)))errors++;
                if(review==1047 && (!hero.Waiting || hero.WaitTicks!=120))errors++;
                if(tick==368)recallOrigin=start;
                if(tick==388 && (!hero.AirCatch || hero.Height<3.3 ||
                    System.Numerics.Vector2.Distance(hero.Position,(recallOrigin+hero.Landing)*.5f)>.01f ||
                    false))errors++;
                if(tick==403 && (hero.Height<=0 || hero.Events.Any(e=>e.Kind==ActionId.Slam)))errors++;
                if(basic && hero.Action==ActionId.Blade && Math.Abs(V.Distance(start,hero.Position)*60-Rootstock.SwingSpeed)<.01f)autoSteps++;if(heave && Math.Abs(System.Numerics.Vector2.Distance(start,hero.Position)*60-Rootstock.WalkSpeed)<.002f)walkingTicks++;
                if(hero.EFrame==52 && System.Numerics.Vector2.Distance(hero.Position,hero.Landing)>.002f)errors++;
                if(tick==404 && (!hero.Vaulting || hero.Height!=0 ||
                    !hero.Events.Any(e=>e.Kind==ActionId.Roots && e.Damage==115) ||
                    !hero.Events.Any(e=>e.Kind==ActionId.Slam && e.Damage==340)))errors++;
                if(capture==608 && hero.Vaulting)errors++;
                 if(before!=errors || hero.AirCatch && hero.CatchAge==16 || hero.Events.Count>0)Console.WriteLine(frame+" "+hero.Action+" "+hero.QFrame+" "+hero.Height+" errors="+errors);
 }
 Console.WriteLine("Walk "+walkingTicks+" autos "+autoSteps+" errors "+errors);
 }
 static int MathClamp(int n,int a,int b)=>Math.Max(a,Math.Min(b,n));}
