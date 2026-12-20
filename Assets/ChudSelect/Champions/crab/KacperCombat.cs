using System;
using System.Collections.Generic;
using V = System.Numerics.Vector2;
using static System.Math;

namespace ChudSelect.Champions.Kacper
{
    public enum Cast { None, Q, E, C, R }
    public enum Phase { Out, Orbit, Back, Riding }

    public struct Command
    {
        public V Aim, Move; // XZ world coordinates
        public float Distance, Slope;
        public bool Attack, Sprint, Duck, Jump, Stunned, Rooted;
        public Cast Cast;
    }

    // One proxy per target per caster. Host supplies hostile units in stable order.
    public sealed class Enemy
    {
        public int Id;
        public V Position, PushVelocity;
        public float HP=2000, Radius=.78f, Height=2.72f, Y, SlowBy;
        public bool Boss, Structure, Protected, Minion;
        public bool Champion => !Boss && !Structure && !Minion;
        public int Root, Slow, Push, Air, Flight, Gnawed;
        public bool Eligible => HP>0 && !Protected;
        public void Advance()
        {
            if(Root>0) Root--;
            if(Gnawed>0) Gnawed--;
            if(Slow>0 && --Slow==0) SlowBy=0;
            if(Push>0 && --Push>0) Position+=PushVelocity/60;
            if(Air>0) Y=1.6f*(float)Sin(PI*--Air/Flight);
        }
        internal void Launch(int ticks)
        {
            if(!Boss && !Structure) Air=Flight=ticks;
        }
        internal void Chill(float fraction,int ticks)
        {
            if(Structure) return;
            Slow=Max(Slow,ticks);
            SlowBy=Max(SlowBy,fraction);
        }
    }

    public sealed class Spell
    {
        public int Id, Age, Life, Beat;
        public string Kind;
        public V Position, Direction, Center;
        public float Y, Radius, Damage, Left, Slope;
        public Phase Phase;
        public bool Big;
        internal int Orbit;
        internal double Angle;
        internal readonly HashSet<int> Hit=new HashSet<int>();
    }

    public struct Cue
    {
        public string Kind;
        public V Position;
        public int Damage, Target;
        public float Radius;
    }

    public sealed class KacperCombat
    {
        public const string Hero="crab";
        public const float Radius=.78f;
        static readonly double[] Mounted={5,8,10,24}, Foot={3.5,6,12,0};
        static readonly string[] CatNames={"chill","napfield","drift","bigsleep"}, FootNames={"flick","stamp","coffee","returnCat"};
        public readonly List<Enemy> Targets=new List<Enemy>();
        public readonly List<Spell> Shots=new List<Spell>(), Zones=new List<Spell>();
        public readonly List<Cue> Events=new List<Cue>();
        // Seconds, matching the repeated double subtraction in Battle.stepHero.
        public readonly double[] Cooldown=new double[4];
        public V Position, Facing=V.UnitY, Bounds=new V(34,36);
        public bool Sandbox;
        public bool Human { get; private set; }
        public bool Dead => HP<=0;
        public int MaxHP => Human?550:1150;
        public double HP { get; private set; }=1150;
        public double HumanHP => Human?HP:reserve;
        public int Tick, Power, Pages, Immunity, Transition, AttackDelay, CastDelay, Paws, Snack, Leaves, Busy;
        public float Y, Speed;
        public bool Duck, Sprint;
        double reserve=550, ready, clock;
        int serial, jump, jumpCd, hurt, buffer, expiry;
        float slope;

        static V Unit(V v) => v.LengthSquared()>1e-10f?V.Normalize(v):V.Zero;
        V Clamp(V p) => V.Max(-Bounds,V.Min(Bounds,p));
        static void Dec(ref int t) { if(t>0)t--; }
        void Emit(string kind,V p,float radius=0,int damage=0,int target=-1)
        {
            Events.Add(new Cue{Kind=kind,Position=p,Radius=radius,Damage=damage,Target=target});
        }

        // Incoming damage has already gone through host mitigation.
        public void Receive(double amount)
        {
            if(Dead || Immunity>0 || !(amount>0)) return;
            hurt=241;
            HP=Max(0,HP-amount);
            if(HP>0) return;
            Leaves=0;
            if(Human) { Emit("death",Position); return; }
            Human=true;
            HP=reserve;
            ready=clock+Cooldown[3];
            Array.Clear(Cooldown,0,4);
            Power=Pages=jump=AttackDelay=CastDelay=buffer=0;
            Y=0;
            Immunity=51;
            Transition=63;
            Emit("stand",Position,3);
        }

        void Charge(int amount)
        {
            if(!Human || Dead || Power==100) return;
            Power=Min(100,Power+amount);
            if(Power==100) Emit("recharged",Position,2);
        }

        void Hit(Enemy e,string kind,double damage,int gain=0)
        {
            if(e.Champion && !Sandbox) damage*=.74;
            if(e.Structure && kind!="calm") damage*=.66;
            if(!e.Structure) Charge(gain);
            if((kind=="calm" || kind=="leaves") && e.Gnawed>0) damage*=1.2;
            int n=(int)Floor(damage+.5);
            e.HP=Max(0,e.HP-n);
            Emit(kind,e.Position,0,n,e.Id);
            if(e.HP==0 && e.Champion) Charge(30);
        }

        Spell Spawn(List<Spell> list,string kind,V p,float radius,int life)
        {
            var s=new Spell{Id=++serial,Kind=kind,Position=p,Radius=radius,Direction=Facing,Life=life};
            list.Add(s);
            return s;
        }

        void Fire(string kind,float radius,float range,float damage,bool big=false)
        {
            var p=Spawn(Shots,kind,Position,radius,0);
            p.Y=kind=="bober"?0:Y+(Duck?.9f:1.35f);
            p.Damage=damage;
            p.Left=range;
            p.Slope=slope;
            p.Big=big;
        }

        void Attack()
        {
            Immunity=0;
            Busy=15;
            AttackDelay=Human?28:23;
            bool big=!Human && ++Pages==3;
            if(big) Pages=0;
            Fire(Human?"ink":"calm",big?.88f:.45f,Human?14:19,Human?48:big?175:88,big);
            Emit(big?"third":"attack",Position);
        }

        void Use(int slot,float distance)
        {
            Cooldown[slot]=Sandbox?0:(Human?Foot:Mounted)[slot];
            CastDelay=Sandbox?0:26;
            Busy=13;
            Immunity=0;
            string kind=(Human?FootNames:CatNames)[slot];
            Emit(kind,Position);
            distance=Max(1,distance==0?9:distance);
            V center=Clamp(Position+Facing*Min(distance,slot==1?17:23));
            switch(kind)
            {
                case "chill": Fire("bober",.76f,22,210); break;
                case "napfield":
                    var fields=Zones.FindAll(z=>z.Kind=="napfield");
                    if(fields.Count>=3) Zones.Remove(fields[0]);
                    Spawn(Zones,kind,center,4.5f,180);
                    break;
                case "drift":
                    Leaves=180;
                    Paws=150;
                    Spawn(Zones,"leaves",Position,5,180);
                    bool refund=false;
                    foreach(var e in Targets)
                    {
                        if(!e.Eligible || e.Structure || V.Distance(Position,e.Position)>5+e.Radius) continue;
                        Hit(e,kind,140);
                        if(!e.Boss){e.Push=16;e.PushVelocity=12*Unit(e.Position-Position);}
                        refund|=e.Champion;
                    }
                    if(refund) Cooldown[0]=Max(0,Cooldown[0]-2);
                    Emit("wave",Position,5);
                    break;
                case "bigsleep":
                    var pet=Shots.Find(p=>p.Kind=="bober" && p.Phase!=Phase.Riding);
                    for(int j=0;j<3;j++)
                    {
                        var z=Spawn(Zones,"eagle",center,3.7f+1.12f*j,28+j*25);
                        z.Beat=j;
                        if(j!=2 || pet==null) continue;
                        z.Big=true;
                        pet.Phase=Phase.Riding;
                        pet.Life=z.Life;
                        pet.Center=center;
                        pet.Direction=Facing;
                    }
                    break;
                case "flick": Fire(kind,.72f,18,105); break;
                case "stamp":
                    int left=24;
                    foreach(var e in Targets)
                    {
                        if(!e.Eligible || e.Structure || V.Distance(Position,e.Position)>=5.4f+e.Radius) continue;
                        Hit(e,kind,90,Min(12,left));
                        left=Max(0,left-12);
                        e.Launch(30);
                    }
                    Emit("wave",Position,5.4f);
                    break;
                case "coffee": HP=Min(550,HP+90); Snack=120; break;
                case "returnCat":
                    reserve=HP;
                    Human=false;
                    Power=0;
                    HP=575;
                    Immunity=51;
                    Transition=55;
                    jump=44;
                    jumpCd=54;
                    Array.Clear(Cooldown,0,4);
                    Cooldown[3]=Sandbox?0:Max(0,ready-clock);
                    Emit("mount",Position,4);
                    break;
            }
        }

        bool Projectile(Spell p)
        {
            p.Age++;
            if(p.Kind=="bober") return Bober(p);
            float step=Min(.9f,p.Left);
            p.Position+=p.Direction*step;
            p.Left-=step;
            p.Y+=p.Slope*step;
            if(p.Y<.04f){p.Y=.04f;p.Left=0;}
            float margin=Min(.6f,p.Radius);
            foreach(var e in Targets)
            {
                if(!e.Eligible || p.Hit.Contains(e.Id) || V.Distance(p.Position,e.Position)>p.Radius+e.Radius
                    || e.Y>p.Y+margin || p.Y>e.Y+e.Height+margin) continue;
                bool flick=p.Kind=="flick";
                Hit(e,p.Kind,p.Damage,flick?18:p.Kind=="ink"?(e.Champion||e.Boss?13:7):0);
                if(p.Big) e.Chill(.25f,42);
                if(flick && !e.Boss && !e.Structure) e.Root=51;
                if(e.Structure || (!p.Big && !flick) || p.Hit.Count>=3 && flick) return false;
                p.Hit.Add(e.Id);
                if(flick) p.Damage*=.76f;
            }
            return p.Left>.001f;
        }

        bool Bober(Spell p)
        {
            if(Dead || p.Age>360) return false;
            if(p.Phase==Phase.Riding)
            {
                float f=Min(1,--p.Life/27.6f);
                p.Position=p.Center-p.Direction*f*5;
                p.Y=1.03f+8*f;
                return p.Life>0;
            }
            bool finish;
            if(p.Phase==Phase.Orbit)
            {
                double angle=p.Angle+2*PI*Min(1,++p.Orbit/49.8);
                var v=new V((float)Sin(angle),(float)Cos(angle));
                p.Direction=new V(v.Y,-v.X);
                p.Position=p.Center+2*v;
                finish=p.Orbit>=50;
            }
            else
            {
                bool back=p.Phase==Phase.Back;
                if(back)
                {
                    p.Left=V.Distance(Position,p.Position);
                    if(p.Left<.68f) return false;
                    p.Direction=Unit(Position-p.Position);
                }
                float step=Min(p.Left,(back?31:26)/60f);
                p.Position+=p.Direction*step;
                p.Left-=step;
                finish=p.Left<.001f;
                if(!p.Big) foreach(var z in Zones)
                {
                    if(z.Kind!="napfield" || V.Distance(z.Position,p.Position)>z.Radius) continue;
                    p.Phase=Phase.Orbit;
                    p.Center=z.Position;
                    var offset=p.Position-z.Position;
                    p.Angle=Atan2(offset.X,offset.Y);
                    p.Big=true;
                    p.Radius=1.36f;
                    finish=false;
                    break;
                }
            }
            p.Y=.11f*Abs((float)Sin(.35*p.Age));
            foreach(var e in Targets)
            {
                if(!e.Eligible || e.Y>1.1f || V.Distance(e.Position,p.Position)>p.Radius+e.Radius || !p.Hit.Add(e.Id)) continue;
                Hit(e,"gnaw",p.Phase==Phase.Back?90:210);
                if(!e.Structure) e.Gnawed=240;
            }
            if(finish)
            {
                if(p.Phase==Phase.Back) return false;
                p.Phase=Phase.Back;
                p.Hit.Clear();
            }
            return true;
        }

        bool Zone(Spell z)
        {
            z.Age++;
            bool eagle=z.Kind=="eagle";
            if(z.Kind=="leaves")
            {
                if(Leaves==0 || Dead) return false;
                z.Position=Position;
            }
            bool end=z.Age>=z.Life;
            if(end) Emit("wave",z.Position,z.Radius);
            if(eagle?!end:end || (z.Age-1)%30!=0) return !end;
            foreach(var e in Targets)
            {
                if(!e.Eligible || V.Distance(e.Position,z.Position)>z.Radius+e.Radius) continue;
                if(eagle)
                {
                    Hit(e,z.Kind,z.Beat==2?(z.Big?360:240):120);
                    if(z.Beat==1 && !e.Structure && !e.Boss) e.Position=V.Lerp(e.Position,z.Position,.58f);
                    if(z.Beat==2) e.Launch(33); else e.Chill(.54f,39);
                }
                else if(z.Kind=="napfield")
                {
                    if(!e.Structure && !e.Boss) e.Position=V.Lerp(e.Position,z.Position,.29f);
                    e.Chill(.35f,39);
                    Hit(e,z.Kind,55);
                }
                else Hit(e,z.Kind,38);
            }
            return !end;
        }

        // Fixed 60 Hz host step. Consume events before the following step.
        static float Sanitize(float n,float limit) => float.IsNaN(n)||float.IsInfinity(n)?0:Max(-limit,Min(limit,n));
        static V Clean(V v)=>new V(Sanitize(v.X,1),Sanitize(v.Y,1));
        // Fixed 60 Hz host step. Consume events before the following step.
        public void Step(Command input)
        {
            input.Aim=Clean(input.Aim);
            input.Move=Clean(input.Move);
            input.Slope=Sanitize(input.Slope,6);
            input.Distance=Sanitize(input.Distance,23);
            Events.Clear();
            Tick++;
            foreach(var t in Targets) t.Advance();
            clock+=1.0/60;
            for(int j=0;j<4;j++) Cooldown[j]=Max(0,Cooldown[j]-1.0/60);
            Dec(ref Busy);
            Dec(ref AttackDelay); Dec(ref CastDelay); Dec(ref Immunity); Dec(ref Transition);
            Dec(ref Paws); Dec(ref Snack); Dec(ref Leaves); Dec(ref jumpCd); Dec(ref hurt);
            Speed=0;
            if(!Dead)
            {
                if(hurt==0 && !Sandbox) HP=Min(MaxHP,HP+MaxHP*(Human?.003:.018)/60);
                if(input.Aim.LengthSquared()>1e-8f) Facing=Unit(input.Aim);
                slope=input.Slope;
                if(input.Jump && !input.Stunned && !input.Rooted && jumpCd==0){jump=44;jumpCd=53;}
                Dec(ref jump);
                float phase=Max(0,jump-.8f)/43.2f;
                Y=8.8f*phase*(1-phase);
                Duck=input.Duck && jump==0 && !input.Stunned;
                if(input.Cast>=Cast.Q && input.Cast<=Cast.R){buffer=(int)input.Cast;expiry=Tick+13;}
                if(Tick>=expiry || Human && buffer==4 && Power<100) buffer=0;
                if(!input.Stunned)
                {
                    if(buffer!=0 && CastDelay==0 && Cooldown[buffer-1]==0)
                    {
                        Use(buffer-1,input.Distance);
                        buffer=0;
                    }
                    else if(input.Attack && AttackDelay==0) Attack();
                }
                Sprint=input.Sprint && !Duck && !input.Attack && Busy==0 && input.Move!=V.Zero && !input.Rooted && !input.Stunned;
                if(!input.Rooted && !input.Stunned && input.Move!=V.Zero)
                {
                    Speed=(Human?9:10.5f)*(Sprint?1.37f:1)*(Paws>0?1.35f:Snack>0?1.2f:1)
                        *(Duck?.54f:1)*(Busy>0 || input.Attack?.82f:1);
                    Position=Clamp(Position+Unit(input.Move)*Speed/60);
                }
            }
            for(int i=0;i<Shots.Count;i++) if(!Projectile(Shots[i])) Shots.RemoveAt(i--);
            for(int i=0;i<Zones.Count;i++) if(!Zone(Zones[i])) Zones.RemoveAt(i--);
        }
    }
}


