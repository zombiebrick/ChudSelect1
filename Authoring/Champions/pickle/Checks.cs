using ChudSelect.Champions.Broccosloan;
using System;
using System.Collections.Generic;
using V=System.Numerics.Vector2;

class Checks
{
    static void Check(bool ok,string name) { if (!ok) throw new Exception(name); }
    static Enemy At(int id,float z,float x=0) => new Enemy(id,new V(x,z)){Hp=5000};
    static void Main()
    {
        string[] oracle={"13-113,43-122,86-232","25-181","13-115","14-133","95-133","9-100","20-74,56-74,92-74","12-252","40-481"};
        for(int i=-1;i<8;i++)
        {
            var k=new PickleCombat();
            var t=At(1,i==0?18:i==1?7:i==6?10:3);
            if(i==3) k.Rage=100;
            if(i>=4) { k.Giant=16; k.Florets=6; k.Shield=650; k.Radius=1.99; }
            var hits=new List<string>();
            for(int n=1;n<=115;n++)
            {
                int hp=t.Hp;
                k.Step(new Command{Attack=i<0,Cast=n==1 && i>=0?(Button)(i%4+1):0},new[]{t});
                if(t.Hp!=hp) hits.Add(n+"-"+(hp-t.Hp));
            }
            string s=string.Join(",",hits);
            Console.WriteLine(i+" "+s);
            Check(s==oracle[i+1],"oracle "+i);
            if(i==1) Check(Math.Abs(t.Position.Y-2.15)<.001,"pull");
            if(i==2) Check(Math.Abs(k.Position.Y-7)<.001,"spin");
            if(i==4) Check(Math.Abs(k.Position.Y-12.467)<.001,"rush");
            if(i==7) Check(k.Giant==0 && k.Cd[3]>23 && k.Florets==0,"exit");
        }
        var a=new PickleCombat();
        a.Receive(300); a.Receive(50); Check(a.Rage==22,"cap");
        var empty=new Enemy[0];
        for(int i=0;i<60;i++) a.Step(default,empty);
        a.Receive(100); Check(a.Rage==30,"window");
        a.Rage=100; a.Step(new Command{Cast=Button.R},empty);
        Check(a.Receive(420)==0 && a.Florets==5 && a.Shield==293,"absorb");
        Check(a.Receive(420)==64 && a.Florets==4,"spill");
        a=new PickleCombat{Giant=16,Florets=1};
        var group=new[]{At(1,10),At(2,10,3)};
        for(int i=0;i<20;i++) a.Step(new Command{Cast=i==0?Button.C:0},group);
        Check(a.Shrink>0 && group[0].Hp==4748 && group[1].Hp==4859 && group[1].SlowBy==.4,"last meteor");
        a=new PickleCombat();
        group=new[]{At(1,5),At(2,12),At(3,14)};
        for(int i=0;i<40;i++) a.Step(new Command{Attack=i==0},group);
        Check(group[0].Hp==4842 && group[1].Hp==4920 && group[2].Hp==5000,"sweet and wave exclusions");
        a=new PickleCombat{Giant=16,Florets=6};
        var victim=At(1,3);
        for(int i=0;i<145;i++) a.Step(new Command{Cast=i==0?Button.E:0,Rooted=true},new[]{victim});
        Check(victim.Hp==4704 && victim.Air>0,"four stomps");
        a=new PickleCombat();
        a.Receive(100);
        for(int i=0;i<479;i++) a.Step(default,empty);
        Check(a.Rage==8,"rage grace");
        a.Step(default,empty);
        Check(Math.Abs(a.Rage-8+4.0/60)<.00001,"rage decay");
        a=new PickleCombat();
        for(int i=0;i<13;i++) a.Step(new Command{Attack=i==0,Stunned=i==12},empty);
        Check(a.Shots.Count==0 && a.Wind==0,"interrupted blade");
        a=new PickleCombat();
        for(int i=0;i<70;i++) a.Step(new Command{Attack=true},empty);
        group=new[]{At(1,3),At(2,10),At(3,14),At(4,18),At(5,22)};
        for(int i=0;i<45;i++) a.Step(default,group);
        Check(group[0].Hp==4768 && group[1].Hp==4878 && group[2].Hp==4907 &&
              group[3].Hp==4929 && group[4].Hp==5000,"third wave attenuation and cap");
        a=new PickleCombat{Giant=16,Florets=6};
        victim=At(1,4);
        for(int i=0;i<100;i++) a.Step(new Command{Attack=true},new[]{victim});
        Check(victim.Hp==5000-159-159-237 && victim.Air>0,"three claws");
        a=new PickleCombat();
        victim=At(1,0,17);
        for(int i=0;i<25;i++) a.Step(new Command{Cast=i==0?Button.Q:0,Aim=i==24?V.UnitX:V.UnitY},new[]{victim});
        Check(victim.Hp==4819 && victim.Air==.48,"redirect fault on impact");
        Console.WriteLine("Passed");
    }
}
