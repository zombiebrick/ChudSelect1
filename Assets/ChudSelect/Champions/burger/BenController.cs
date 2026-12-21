using System;
using System.Collections.Generic;
using V = System.Numerics.Vector2;

namespace ChudSelect.Champions.Ben
{
    public enum Skill { None, Q, E, C, R, Sauce, Heavy, Splash, Stomp, Bell, Shatter }
    public struct BenInput
    {
        public V Move, Aim; // world X,Z
        public float Slope;
        public bool Attack, Sprint, Jump, Duck, Rooted, Disabled, Dead;
        public Skill Cast;
    }

    // Host supplies enemies in stable unit order. Advance shared statuses once per world tick.
    public sealed class BenTarget
    {
        public int Id, SlowTicks, AirTicks;
        public double Hp = 1610;
        public V Position;
        public float Radius = .83f, Height = 2.72f, Y, Slow;
        public bool Structure, Boss, Immune, NonChampion;
        public bool Valid => Hp > 0 && !Immune;
        public readonly Dictionary<int,int> GemUntil = new Dictionary<int,int>();
        public void Advance()
        {
            if (SlowTicks > 0 && --SlowTicks == 0) Slow = 0;
            if (AirTicks > 0) Y = 1.6f * (float)Math.Sin(Math.PI * Math.Max(0,--AirTicks-.2) / 25.8);
            if (Hp <= 0) GemUntil.Clear();
        }
        public void Chill(float amount, int ticks)
        {
            if (Structure || Hp <= 0) return;
            Slow = Math.Max(Slow, amount);
            SlowTicks = Math.Max(SlowTicks, ticks);
        }
    }

    public sealed class BenController
    {
        public const string Hero = "burger";
        public const int MaxHp = 1610;
        public const float Radius = .83f;
        public sealed class Shot
        {
            public Skill Kind;
            public V Position, Direction;
            public float Y, Slope, Range, Speed, Radius;
            public bool Blue;
            internal HashSet<int> Hits;
            public bool Piercing => Hits != null;
        }
        public struct Wave
        {
            public Skill Kind;
            public int Due;
            public V Position;
            public float Radius;
        }
        public struct Cue
        {
            public Skill Kind;
            public V Position;
            public float Radius;
            public double Damage;
            public int Target;
        }
        public readonly List<Cue> Events = new List<Cue>();
        public readonly List<Shot> Shots = new List<Shot>();
        public readonly List<Wave> Waves = new List<Wave>();
        public readonly int[] Cooldowns = new int[4];
        // Battle decrements double seconds to zero. See oracle.mjs for boundary ticks.
        static readonly int[] Durations = {247,409,540,1381};
        public readonly int Owner;
        public bool Sandbox;
        public V Position, Aim = V.UnitY;
        public float Y {get; private set;}
        public bool Duck {get; private set;}
        public bool Sprint {get; private set;}
        public int Tick {get; private set;}
        public int Scroll {get; private set;}
        public int Fury {get; private set;}
        public int Glide {get; private set;}
        int attack, busy, delay, jumpReady, jump, buffer;
        Skill pending;
        public BenController(int owner, int worldTick = 0) { Owner = owner; Tick = worldTick; }
        public int GemTicks(BenTarget t) => t.GemUntil.TryGetValue(Owner,out int end) ? Math.Max(0,end-Tick) : 0;
        static void Dec(ref int timer) { if (timer > 0) timer--; }
        static float Axis(float x,float limit=1) => float.IsNaN(x) || float.IsInfinity(x)
            ? 0 : Math.Max(-limit,Math.Min(limit,x));
        static V Unit(V v)
        {
            v=new V(Axis(v.X),Axis(v.Y));
            return v.LengthSquared()>0 ? V.Normalize(v) : V.Zero;
        }

        public bool Interrupted {get;private set;}
        public bool Down {get;private set;}
        public int Maximum {get;private set;}
        public bool Arena {get;private set;}
        public bool Spewing,Missile,BlueBolt,InFlight;

        // Arena presentation consumes accepted casts. No second attack cooldown,
        // jump integrator or damage prediction on a guest.
        internal void Mirror(V pos,V forward,float height,bool low,float speed,int glide,float buff,
            int combo,int maximum,bool dead,bool interrupt,Skill cast,bool fire)
        {
            Tick++;Events.Clear();
            Position=pos;Aim=forward;Y=height;Duck=low;Sprint=speed>10 && glide==0;
            Arena=true;Maximum=maximum;Interrupted=interrupt;Down=dead;
            Glide=dead?0:glide;Fury=dead?0:(int)Math.Round(buff*60);Scroll=combo%6;
            if(dead){Shots.Clear();Waves.Clear();return;}
            if(!interrupt)
            {
                // Arena Q is a continuous mouth attack. Keep the legacy toss
                // simulation exclusively in Step for the HTML reference traces.
                if(cast==Skill.Q || cast==Skill.E || cast==Skill.C)Emit(cast,pos);
                else if(cast==Skill.R)Cast(cast,0);
                if(fire)
                {
                    var kind=Missile || BlueBolt || Scroll==0?Skill.Heavy:Skill.Sauce;
                    Emit(kind,pos);
                    if(!Missile)Fire(kind,forward,0);
                }
            }
            AdvanceEffects(Array.Empty<BenTarget>(),false);
        }

        public void Step(BenInput i, IReadOnlyList<BenTarget> foes)
        {
            Tick++;
            Down=i.Dead;Interrupted=i.Disabled;
            i.Move=Unit(i.Move);
            i.Aim=Unit(i.Aim);
            i.Slope=Axis(i.Slope,6);
            Events.Clear();
            for (int j=0;j<4;j++) Dec(ref Cooldowns[j]);
            Dec(ref attack); Dec(ref busy); Dec(ref delay); Dec(ref jumpReady);
            Fury = Math.Max(0,Fury-1);
            Glide = Math.Max(0,Glide-1);
            Sprint = false;
            if (i.Dead)
            {
                Fury = Glide = jump = buffer = Scroll = 0;
                Y = 0; Duck = false;
            }
            else
            {
                if (!i.Disabled && i.Aim!=V.Zero) Aim = i.Aim;
                if (i.Jump && !i.Disabled && !i.Rooted && jumpReady==0)
                {
                    jump = 44; jumpReady = 53;
                }
                Dec(ref jump);
                float phase = Math.Max(0,jump-.8f)/43.2f;
                Y = 8.8f*phase*(1-phase);
                Duck = i.Duck && jump==0 && !i.Disabled;
                if (i.Cast>=Skill.Q && i.Cast<=Skill.R) { pending=i.Cast; buffer=14; }
                Dec(ref buffer);
                int slot=(int)pending-1;
                if (!i.Disabled && buffer>0 && delay==0 && Cooldowns[slot]==0)
                {
                    buffer=0; delay=Sandbox?0:26; busy=13; Cooldowns[slot]=Sandbox?0:Durations[slot];
                    Cast(pending,i.Slope);
                }
                else if (!i.Disabled && i.Attack && attack==0)
                {
                    Scroll=(Scroll+1)%6;
                    attack=Glide>0 ? (Fury>0?3:4) : (Fury>0?7:10);
                    busy=15;
                    Skill kind=Scroll==0?Skill.Heavy:Skill.Sauce;
                    Emit(kind,Position);
                    Fire(kind,Aim,i.Slope);
                }
                if (!i.Disabled && !i.Rooted && i.Move!=V.Zero)
                {
                    Sprint=i.Sprint && !Duck && Glide==0 && !i.Attack && busy==0;
                    float v=10.1f*(Sprint?1.37f:1)*(Duck?.54f:1)*(Fury>0?1.13f:1)
                        *(Glide>0?1.55f:busy>0||i.Attack?.82f:1);
                    Position+=i.Move*(v/60);
                }
            }
            AdvanceEffects(foes,i.Dead);
        }

        void AdvanceEffects(IReadOnlyList<BenTarget> foes,bool dead)
        {
            // Source step resolves shots before zones, including the first bell.
            for (int n=0;n<Shots.Count;n++)
                if (!Travel(Shots[n],foes)) Shots.RemoveAt(n--);
            for (int n=0;n<Waves.Count;n++)
            {
                Wave w=Waves[n];
                if (w.Kind==Skill.Bell && dead) { Waves.RemoveAt(n--); continue; }
                if (w.Due>Tick) continue;
                Area(w.Kind,w.Kind==Skill.Bell?Position:w.Position,w.Radius,foes);
                Waves.RemoveAt(n--);
            }
        }

        void Emit(Skill kind,V pos,float radius=0) =>
            Events.Add(new Cue{Kind=kind,Position=pos,Radius=radius});
        void Schedule(Skill kind,V pos,float radius,int ticks) =>
            Waves.Add(new Wave{Kind=kind,Position=pos,Radius=radius,Due=Tick+ticks-1});
        void Cast(Skill kind,float slope)
        {
            Emit(kind,Position);
            switch(kind)
            {
                case Skill.Q:
                    double angle=Math.Atan2(Aim.X,Aim.Y);
                    for(int n=-1;n<=1;n++)
                    {
                        double a=angle+n*.184;
                        Fire(kind,new V((float)Math.Sin(a),(float)Math.Cos(a)),slope);
                    }
                    break;
                case Skill.E:
                    for(int n=0;n<4;n++)
                        Schedule(Skill.Stomp,Position+Aim*(4*(n+1)),3,(int)Math.Ceiling(14.4+7.8*n));
                    break;
                case Skill.C:
                    Fury=241; attack=0;
                    Schedule(Skill.Bell,Position,6,1);
                    Schedule(Skill.Bell,Position,7.5f,21);
                    Schedule(Skill.Bell,Position,9,48);
                    break;
                case Skill.R: Glide=421; attack=0; break;
            }
        }
        void Fire(Skill kind,V dir,float slope)
        {
            bool toss=kind==Skill.Q, pierce=!toss && Glide>0;
            Shots.Add(new Shot{Kind=kind,Position=Position,Direction=dir,Y=Y+(Duck?.9f:1.35f),
                Blue=Arena && BlueBolt,
                Slope=slope,Speed=toss?39:pierce?74:60,Range=toss?23:pierce?24:Arena?18:17,
                Radius=toss?.9f:kind==Skill.Heavy?.61f:.33f,Hits=pierce?new HashSet<int>():null});
        }
        bool Travel(Shot p,IReadOnlyList<BenTarget> foes)
        {
            float d=Math.Min(p.Range,p.Speed/60);
            p.Position+=p.Direction*d; p.Range-=d; p.Y+=p.Slope*d;
            if(p.Y<.04f) { p.Y=.04f; p.Range=0; }
            for(int n=0;n<foes.Count;n++)
            {
                var t=foes[n];
                float pad=Math.Min(.6f,p.Radius);
                if(!t.Valid || V.Distance(t.Position,p.Position)>p.Radius+t.Radius ||
                    t.Y>p.Y+pad || p.Y>t.Y+t.Height+pad) continue;
                if(p.Kind==Skill.Q) { p.Range=0; break; }
                if(p.Piercing && !p.Hits.Add(t.Id)) continue;
                bool gem=GemTicks(t)>0;
                if(gem) t.GemUntil.Remove(Owner);
                int previous=p.Piercing?p.Hits.Count-1:0;
                Hit(t,p.Kind,(p.Kind==Skill.Heavy?83:28)*Math.Pow(.76,previous));
                if(gem) Area(Skill.Shatter,t.Position,3.3f,foes,t);
                if(p.Kind==Skill.Heavy) t.Chill(.24f,38);
                if(!p.Piercing || t.Structure || previous==3) return false;
            }
            if(p.Range>.001f) return true;
            if(p.Kind==Skill.Q) Area(Skill.Splash,p.Position,3.05f,foes);
            return false;
        }
        void Hit(BenTarget t,Skill kind,double damage)
        {
            if(t.Structure)
            {
                if(kind!=Skill.Heavy && kind!=Skill.Sauce) damage*=.66;
            }
            else if(!Sandbox && !t.NonChampion && !t.Boss) damage*=.74;
            damage=Math.Floor(damage+.5);
            t.Hp=Math.Max(0,t.Hp-damage);
            if(t.Hp==0) t.GemUntil.Clear();
            Events.Add(new Cue{Kind=kind,Position=t.Position,Damage=damage,Target=t.Id});
        }
        void Area(Skill kind,V pos,float radius,IReadOnlyList<BenTarget> foes,BenTarget primary=null)
        {
            Emit(kind,pos,radius);
            for(int n=0;n<foes.Count;n++)
            {
                var t=foes[n];
                if(!t.Valid || V.Distance(pos,t.Position)>radius+t.Radius) continue;
                switch(kind)
                {
                    case Skill.Splash: Hit(t,kind,93); t.Chill(.36f,81); break;
                    case Skill.Stomp:
                        Hit(t,kind,137);
                        if(!t.Structure && !t.Boss && t.Valid) t.AirTicks=26;
                        break;
                    case Skill.Bell:
                        if(t.Structure) break;
                        Hit(t,kind,23);
                        if(t.Valid) t.GemUntil[Owner]=Tick+156;
                        break;
                    case Skill.Shatter:
                        if(t.Structure) break;
                        Hit(t,kind,t==primary?62:34); t.Chill(.29f,41);
                        break;
                }
            }
        }
    }
}



