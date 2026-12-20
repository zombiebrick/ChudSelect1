using System;
using System.Numerics;
using ChudSelect.Champions.Crickykaiser;

class Checks
{
    static KaiserController k;
    static Enemy v;
    static Enemy[] targets;
    static int checks;
    static void Eq(double actual,double expected)
    {
        if(Math.Abs(actual-expected)>.0001||double.IsNaN(actual))throw new Exception("Check "+(checks+1)+" expected "+expected+" got "+actual);
        checks++;
    }
    static void Reset()
    {
        k=new KaiserController(BattleMode.Sandbox);
        v=new Enemy{Position=new Vector2(0,3)};
        targets=new[]{v};
    }
    static void Run(int n,Spell spell=Spell.None,bool attack=false)
    {
        for(int i=0;i<n;i++)k.Step(new Command{Cast=i==0?spell:Spell.None,Attack=attack,Distance=6},targets);
    }
    static void Main()
    {
        Reset();
        k=new KaiserController();v.Health=3640;Eq(k.Health,3640);
        int hits=0;
        for(int i=1;i<=140;i++)
        {
            double hp=v.Health;
            Run(1,i==70?Spell.Q:Spell.None,i<70);
            if(hp==v.Health)continue;
            Eq(i,new[]{13,40,80,113}[hits]);
            Eq(hp-v.Health,new[]{74,74,137,444}[hits++]);
        }
        Eq(hits,4);Eq(k.Souls,64);Eq(k.Position.Y,4);
        Reset();
        Run(1,Spell.E);Eq(v.Health,1735);Eq(v.PullVelocity.Y,-6.72);
        k.Receive(500);Eq(k.Health,1770);Eq(k.Shield,0);Eq(k.Souls,54);Eq(k.Counter,292.5);
        Run(80,Spell.None,true);Eq(v.Health,1057);Eq(k.Counter,0);Eq(k.Prime,2.4);Eq(k.Surge,2);
        k.Rooted=true;
        Run(34,Spell.Q);Eq(k.Position.Y,0);Eq(v.Health,637);
        Reset();
        Run(1,Spell.C);Eq(k.NeedSoul,1);
        Run(1,Spell.E);k.Receive(250);k.Health=1500;
        Run(21,Spell.C);Eq(k.Health,1540);Eq(k.Shield,218);Eq(k.Souls,26);Eq(v.Slow,1);Eq(v.SlowBy,.42);
        Run(130);Eq(k.Souls,0);Eq(k.Cooldown(Spell.C),6);
        Reset();
        targets=new[]{v,new Enemy{Position=new Vector2(0,6)}};
        Run(34,Spell.Q);Eq(v.Health,1540);Eq(k.Souls,44);Eq(v.Air,.55);
        Reset();
        Run(1,Spell.R);k.Receive(99);Eq(k.Health,1820);
        Run(50);Eq(v.Health,1746);
        for(int i=0;i<650&&k.Freeze==0;i++)Run(1);
        Eq(k.Freeze,1.1);Eq(k.Souls,100);
        double ghost=k.GhostTime;
        Run(66);Eq(k.Mog,10);Eq(k.GhostTime,ghost);
        k.Receive(100);Eq(k.Health,1750);
        Run(1,Spell.E);Eq(k.Shield,750);
        Reset();
        v.Position=-Vector2.UnitY*3;
        Run(80,Spell.None,true);Eq(k.Prime,0);Eq(v.Health,1820);
        Reset();
        k.Step(new Command{Sprint=true,Move=Vector2.One},targets);
        Eq(k.Position.Length(),9.55*1.37/60);
        Reset();
        k=new KaiserController();v.Health=3640;
        Run(1,Spell.E);k.Receive(250);k.Health=1500;
        Run(28);Run(21,Spell.C);
        Eq(k.Shield,218);Eq(k.Health,1538.518);Eq(v.Health,3547);
        Reset();
        k=new KaiserController();v.Health=3640;
        Run(1,Spell.R);Run(50);Eq(v.Health,3585);
        Run(625);Eq(k.Freeze,1.1);Eq(k.GhostTime,10);
        Reset();
        k=new KaiserController();k.Receive(300);Run(239);Eq(k.Health,3340);
        Reset();
        v.Shield=100;Run(13,Spell.None,true);Eq(k.Souls,0);Eq(v.Health,1820);
        Reset();
        k.Souls=30;Run(21,Spell.C);Eq(v.Slow,.55);
        Run(1,Spell.C);Eq(k.Cooldown(Spell.C),0);
        Console.WriteLine(checks+" checks passed");
    }
}

