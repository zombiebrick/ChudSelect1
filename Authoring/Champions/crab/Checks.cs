using System;
using ChudSelect.Champions.Kacper;
using V=System.Numerics.Vector2;
class Checks
{
    static int checks;
    static void Eq(double actual,double expected,string name)
    {
        if(!(Math.Abs(actual-expected)<.001))throw new Exception(name+" got "+actual+" expected "+expected);
        checks++;
    }
    static KacperCombat k;
    static Enemy Reset(float distance=9)
    {
        k=new KacperCombat{Sandbox=true};
        return Add(distance);
    }
    static Enemy Add(float distance)
    {
        var e=new Enemy{Id=k.Targets.Count,Position=V.UnitY*distance,Radius=.77f};
        k.Targets.Add(e);
        return e;
    }
    static void Wait(int ticks){while(ticks-->0)k.Step(default);}
    static void Use(Cast c)=>k.Step(new Command{Cast=c,Distance=9});
    static void Fire()=>k.Step(new Command{Attack=true});
    static void Main()
    {
        var t=Reset();
        Use(Cast.Q);Wait(16);Eq(t.HP,2000,"pre q");Wait(1);Eq(t.HP,1790,"out");
        Wait(56);Eq(t.HP,1700,"back");Eq(t.Gnawed,240,"mark");
        Fire();Wait(8);Eq(t.HP,1594,"gnawed page");Wait(231);Eq(t.Gnawed,0,"expiry");
        t=Reset(12);Use(Cast.E);Eq(t.Position.Y,11.13,"pull");
        for(int n=1;n<=6;n++){Eq(t.HP,2000-55*n,"tick");Wait(30);}
        Eq(t.HP,1670,"no seventh");
        Reset();Use(Cast.E);Use(Cast.Q);Wait(10);Eq((int)k.Shots[0].Phase,1,"orbit");
        Wait(50);Eq((int)k.Shots[0].Phase,2,"back after orbit");
        t=Reset(2);Use(Cast.C);Wait(180);Eq(t.HP,1632,"leaves");Eq(t.Position.Y,5,"push");
        Reset(2);Add(3);k.Sandbox=false;Use(Cast.Q);Wait(25);Use(Cast.C);Eq(k.Cooldown[0],154.0/60,"single refund");
        foreach(bool bonus in new[]{true,false})
        {
            t=Reset();if(bonus)Use(Cast.Q);Use(Cast.R);Wait(26);Eq(t.HP,2000,"telegraph");
            Wait(1);Eq(t.HP,1880,"first");Wait(25);Eq(t.HP,1760,"second");
            Wait(25);Eq(t.HP,bonus?1400:1520,"last");Eq(t.Air,33,"launch");
        }
        t=Reset();var next=Add(13);
        Fire();Wait(22);Fire();Wait(22);Fire();Wait(22);
        Eq(t.HP,1649,"third");Eq(next.HP,1825,"pierce");Eq(k.Pages,0,"reset");
        k.Receive(1500);Eq(k.HP,550,"no spill");k.Receive(1);Eq(k.HP,550,"immune");
        Use(Cast.R);Eq(k.Human?1:0,1,"blocked mount");
        Use(Cast.Q);Wait(15);Eq(t.HP,1544,"book");Eq(next.HP,1745,"falloff");Eq(k.Power,36,"charge");Eq(next.Root>0?1:0,1,"root");
        k.Receive(200);Use(Cast.C);Eq(k.HP,440,"heal");
        Add(2);Add(3);Add(4);Use(Cast.E);Eq(k.Power,60,"slam cap");
        Wait(32);for(int i=0;i<4;i++){Fire();Wait(27);}
        Eq(k.Power,100,"cap");Use(Cast.R);Eq(k.HP,575,"mount");Wait(52);k.Receive(600);Eq(k.HP,440,"carry");
        Wait(51);k.Receive(440);Eq(k.Dead?1:0,1,"death");
        Reset();k.Sandbox=false;Fire();Wait(9);Eq(k.Targets[0].HP,1935,"duel scale");
        Reset();k.Step(new Command{Move=V.One,Sprint=true});Eq(k.Position.Length(),10.5*1.37/60,"sprint");
        Reset();k.Sandbox=false;Use(Cast.Q);Wait(289);Use(Cast.Q);Wait(10);
        Eq(k.Cooldown[0]>0 && k.Cooldown[0]<.001?1:0,1,"source rounding");
        Wait(1);Eq(k.Cooldown[0],5,"buffered recast at 301");
        Reset();k.Sandbox=false;Use(Cast.R);k.Receive(1200);
        for(int i=0;i<8;i++){Fire();Wait(27);}
        Use(Cast.R);Eq(k.Cooldown[3],24-225.0/60,"remaining eagle cooldown");
        Reset();k.Step(new Command{Aim=new V(float.NaN,0),Move=new V(float.PositiveInfinity,0),Cast=Cast.E,Distance=float.NaN});
        Eq(k.Zones[0].Position.Y,9,"invalid input");
        t=Reset();t.Structure=true;k.Receive(1200);Use(Cast.Q);Wait(10);
        Eq(k.Power,0,"no building charge");Eq(t.HP,1931,"building reduction");
        Reset(3);k.Receive(1200);k.Targets[0].HP=1;Fire();Wait(5);Eq(k.Power,43,"champion kill");
        Console.WriteLine(checks+" assertions passed");
    }
}

