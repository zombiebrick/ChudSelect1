using System;
using System.Collections.Generic;
using System.Numerics;
using ChudSelect.Champions.Ben;

class Check
{
    static void Trace(Skill cast,int distance,int ticks,bool attack)
    {
        var b=new BenController(8);
        var t=new BenTarget{Hp=10000,Position=Vector2.UnitY*distance};
        var changes=new List<string>();
        for(int i=1;i<=ticks;i++)
        {
            var hp=t.Hp;
            t.Advance();
            b.Step(new BenInput{Attack=attack,Cast=i==1?cast:i==27&&ticks==86?Skill.R:Skill.None},new[]{t});
            if(hp!=t.Hp) changes.Add(i+"="+(hp-t.Hp));
        }
        Console.WriteLine(string.Join(",",changes));
    }
    static void Assert(bool ok,string message) { if(!ok) throw new Exception(message); }
    static void Main()
    {
        Trace(Skill.None,5,60,true);
        Trace(Skill.Q,5,45,false);
        Trace(Skill.E,6,45,false);
        Trace(Skill.C,5,60,false);
        Trace(Skill.C,5,14,true);
        Trace(Skill.R,5,61,true);
        Trace(Skill.C,5,86,true);
        for(int s=0;s<4;s++)
        {
            var sim=new BenController(2);
            var empty=Array.Empty<BenTarget>();
            sim.Step(new BenInput{Cast=(Skill)(s+1)},empty);
            int ticks=0,buff=0;
            while(sim.Cooldowns[s]>0 && ticks<1500)
            {
                if(sim.Fury+sim.Glide>0) buff++;
                sim.Step(default,empty);
                ticks++;
            }
            Console.WriteLine(ticks+" "+buff);
        }
        var b=new BenController(8){Sandbox=true};
        var t=new BenTarget[5];
        for(int i=0;i<5;i++) t[i]=new BenTarget{Id=i,Position=Vector2.UnitY*(3+i*3)};
        b.Step(new BenInput{Cast=Skill.R},t);
        for(int i=0;i<24;i++) b.Step(new BenInput{Attack=i==0},t);
        int[] damage={28,21,16,12,0};
        for(int i=0;i<5;i++) Assert(t[i].Hp==1610-damage[i],"piercing "+i);
        t[0].GemUntil[9]=100;
        b.Step(new BenInput{Cast=Skill.C},t);
        t[0].Hp=1;
        var hp=t[1].Hp;
        b.Step(new BenInput{Attack=true},t);
        b.Step(default,t);
        Assert(t[0].Hp==0 && t[1].Hp==hp-34,"lethal shatter");
        Assert(t[1].SlowTicks==41 && b.GemTicks(t[1])>0,"splash preserves gem");
        b.Step(new BenInput{Jump=true,Move=Vector2.UnitX},t);
        Assert(b.Y>0 && Math.Abs(b.Position.X-10.1*1.13*1.55/60)<.0001,"buff movement");
        b=new BenController(7);
        b.Step(new BenInput{Cast=Skill.C},t);
        b.Step(new BenInput{Cast=Skill.R},t);
        for(int i=0;i<25;i++) b.Step(default,t);
        Assert(b.Glide==0,"old tap discarded");
        for(int i=0;i<178;i++) b.Step(default,t);
        Assert(b.GemTicks(t[1])==0,"expiry");
        b=new BenController(8);
        var foe=new BenTarget{Position=Vector2.UnitY*3};
        var enemies=new[]{foe};
        foe.GemUntil[9]=120;
        b.Step(new BenInput{Attack=true},enemies);
        b.Step(default,enemies);
        Assert(foe.Hp==1589 && foe.GemUntil.ContainsKey(9),"foreign mark");
        b.Step(new BenInput{Cast=Skill.C},enemies);
        b.Position=new Vector2(30,0);
        for(int i=0;i<20;i++) b.Step(default,enemies);
        Assert(foe.Hp==1572,"bells follow caster");
        b.Step(new BenInput{Cast=Skill.E},enemies);
        for(int i=0;i<5;i++) b.Step(default,enemies);
        Assert(b.Cooldowns[1]>0,"buffer at lock boundary");
        b.Step(new BenInput{Aim=new Vector2(float.NaN,float.PositiveInfinity),Move=new Vector2(float.NaN,1)},enemies);
        Assert(b.Position.X==30 && b.Aim==Vector2.UnitY,"finite input");
    }
}


