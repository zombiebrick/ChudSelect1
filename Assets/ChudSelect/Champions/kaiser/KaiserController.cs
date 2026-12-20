using System;
using System.Collections.Generic;
using System.Numerics;
using static System.Math;

namespace ChudSelect.Champions.Crickykaiser
{
    // X,Y represent world X,Z. The host supplies stable enemy instances in battle order.
    public enum BattleMode { Duel, Sandbox, Siege, Ffa, Coop }
    public enum Spell { None, Q, E, C, R }
    public enum Cue { Swing, Crush, Fault, Impact, Gate, Counter, Vortex, Pulse, Shade, Bolt, Throne, Block, Break, NeedSoul, Hit }
    public struct Command
    {
        public Vector2 Aim, Move;
        public bool Attack, Sprint, Duck, Jump;
        public Spell Cast;
        public double Distance;
    }

    public class Enemy
    {
        public Vector2 Position, PullVelocity;
        public double Radius=.98, Health=1820, Shield, Pull, Air, AirDuration, Slow, SlowDuration, SlowBy;
        public bool Immune, Structure, Boss, Egg, Champion=true;
        public bool Valid => !Immune && Health>0;

        // Return effective unrounded damage for siphon and on-hit effects.
        public virtual double Receive(double damage, Cue source)
        {
            double blocked=Min(Shield,damage);
            Shield-=blocked;
            damage-=blocked;
            double dealt=Min(Health,damage);
            Health=Max(0,Health-Floor(damage+.5));
            return dealt;
        }

        public void Debuff(double amount,double duration)
        {
            if(Structure)return;
            if(duration>=Slow)Slow=SlowDuration=duration;
            SlowBy=Max(SlowBy,amount);
        }

        // Standalone dummy only. Shared battles should apply these fields once per world step.
        public void Step()
        {
            const double dt=KaiserController.Dt;
            Position+=PullVelocity*(float)Min(dt,Pull);
            Pull=Max(0,Pull-dt);
            Air=Max(0,Air-dt);
            Slow=Max(0,Slow-dt);
            if(Slow==0)SlowBy=0;
        }
    }

    public sealed class KaiserController
    {
        public const string Id="kaiser";
        public const double Dt=1d/60, Radius=.98, BaseHealth=1820;
        public readonly double MaxHealth;
        public readonly BattleMode Mode;
        public bool Sandbox => Mode==BattleMode.Sandbox;
        public KaiserController(BattleMode mode=BattleMode.Duel)
        {
            Mode=mode;
            MaxHealth=Health=BaseHealth*(mode==BattleMode.Duel?2:mode==BattleMode.Ffa||mode==BattleMode.Coop?1.55:1);
        }
        public Vector2 Position, Facing=Vector2.UnitY, Ghost, GhostFacing;
        public bool Rooted, Disabled, Vault, Sprinting, Duck, Leap, Draining;
        public double SlowBy, Health, Hurt, Souls, Shield, Counter, Prime, Surge, Ward,
            GhostTime, Ascend, Mog, Freeze, Invincible, Height, Slam, SwingTime, AttackCd, NeedSoul;
        public int Combo;
        public double Range => Mog>0?8.5:4.2;
        public double DrainRange => Mog>0?11:7;
        public double FaultRadius {get;private set;}
        public Vector2 Forecast {get;private set;}
        public double FaultDelay => zone;
        public event Action<Cue,Vector2,double> Effect;
        public Action<KaiserController> ResolveCollision;
        public struct Shot { public Vector2 Point; public Enemy Target; public double Left; }
        readonly List<Shot> shots=new List<Shot>(2);
        public IReadOnlyList<Shot> Shots => shots;
        readonly double[] cooldown=new double[5];
        public double Cooldown(Spell slot)=>cooldown[(int)slot];
        double chain,blow,delay,busy,buffer,drainTick,ghostCd,travel,reach,zone,jump,jumpCd;
        Spell queued;
        Vector2 axis;
        IReadOnlyList<Enemy> enemies;
        static double Dec(ref double t)=>t=Max(0,t-Dt);
        static double Clamp(double n,double a,double b)=>Max(a,Min(b,n));
        static float Clean(float x)=>float.IsNaN(x)||float.IsInfinity(x)?0:(float)Clamp(x,-1,1);
        static Vector2 Unit(Vector2 v)
        {
            v=new Vector2(Clean(v.X),Clean(v.Y));
            return v.LengthSquared()>1e-15f?Vector2.Normalize(v):Vector2.Zero;
        }
        static Vector2 Right(Vector2 v)=>new Vector2(v.Y,-v.X);
        void Emit(Cue cue,double radius)=>Effect?.Invoke(cue,Position,radius);
        void Gain(double n)=>Souls=Min(100,Souls+n);

        public double Receive(double damage)
        {
            if(Invincible>0||Health<=0||damage<=0||double.IsNaN(damage))return 0;
            if(Mog>0)damage*=.7;
            if(Ward>0&&Shield>0)
            {
                double block=Min(Shield,damage);
                Shield-=block;
                damage-=block;
                Counter=Min(350,Counter+block*.65);
                Gain(block*.12);
                if(Shield==0)Ward=0;
                Emit(Shield>0?Cue.Block:Cue.Break,1.8);
            }
            if(damage>0)Hurt=4;
            double dealt=Min(damage,Health);
            Health=Max(0,Health-Floor(damage+.5));
            if(Health==0)
            {
                GhostTime=Mog=Ascend=Slam=Souls=zone=Ward=Shield=Height=0;
                Draining=false;
                shots.Clear();
            }
            return dealt;
        }

        void Hit(Enemy v,double damage,Cue source)
        {
            if(v.Structure && source!=Cue.Swing)damage*=.66;
            else if(!v.Structure && v.Champion && !Sandbox)damage*=.74;
            damage*=Mog>0?1.55:Ascend>0?1.12:1;
            double dealt=v.Receive(damage,source);
            if(dealt<=0)return;
            if(!v.Structure)
            {
                if(source==Cue.Swing)Gain(14);
                if(source==Cue.Impact)Gain(22);
                if(source==Cue.Pulse)Health=Min(MaxHealth,Health+dealt*(Mode==BattleMode.Coop?.55:1));
            }
            Effect?.Invoke(Cue.Hit,v.Position,.65);
        }

        void Strike(Vector2 aim)
        {
            bool end=Combo==3, landed=false;
            for(int i=0;i<enemies.Count;i++)
            {
                Enemy v=enemies[i];
                Vector2 delta=v.Position-Position;
                double d=delta.Length();
                if(!v.Valid||d>Range+v.Radius||Vector2.Dot(delta,aim)<d*(end?.42:.14)-v.Radius)continue;
                Hit(v,end?185:100,Cue.Swing);
                landed=true;
                if(end&&!v.Structure&&!v.Boss&&v.Health>0)v.Air=v.AirDuration=.4;
            }
            if(!end)return;
            Effect?.Invoke(Cue.Crush,Position+aim*(Mog>0?6.25f:2.5f),Mog>0?6:3);
            if(!landed)return;
            Prime=2.4;
            Surge=2;
            if(Counter<=0)return;
            Emit(Cue.Counter,7);
            for(int i=0;i<enemies.Count;i++)
            {
                Enemy v=enemies[i];
                if(v.Valid&&!v.Structure&&Vector2.Distance(v.Position,Position)<7+v.Radius)Hit(v,Counter,Cue.Counter);
            }
            Counter=0;
        }

        void Cast(Spell spell,Vector2 aim,double distance)
        {
            if(spell==Spell.R&&(Ascend>0||Mog>0))return;
            if(spell==Spell.C&&!Draining&&Souls<30){NeedSoul=1;Emit(Cue.NeedSoul,1);return;}
            cooldown[(int)spell]=Sandbox?0:spell==Spell.Q?4.3:spell==Spell.E?10:spell==Spell.R?38:0;
            Invincible=0;
            delay=Sandbox?0:.43;
            busy=.21;
            switch(spell)
            {
                case Spell.Q:
                    Slam=delay=.92;
                    axis=aim;
                    Leap=Prime>0&&!Rooted&&!Vault;
                    Prime=jump=chain=0;
                    travel=Leap?Clamp((distance==0||double.IsNaN(distance)||double.IsInfinity(distance)?9:distance)-2,2.7,7):2;
                    reach=Mog>0?6.25:2.5;
                    zone=.552;
                    FaultRadius=Mog>0?7.6:Leap?5.1:3.55;
                    Forecast=Position+axis*(float)(travel+reach);
                    Effect?.Invoke(Cue.Fault,Forecast,FaultRadius);
                    break;
                case Spell.E:
                    Shield=Mog>0?750:450;
                    Ward=5;
                    Counter=0;
                    double radius=Mog>0?13:8;
                    for(int i=0;i<enemies.Count;i++)
                    {
                        Enemy v=enemies[i];
                        if(!v.Valid||v.Structure||Vector2.Distance(Position,v.Position)>=radius+v.Radius)continue;
                        Hit(v,85,Cue.Gate);
                        if(v.Health<=0||v.Boss||v.Egg)continue;
                        v.Pull=.25;
                        v.PullVelocity=(Position-v.Position)*2.24f;
                        v.Debuff(.42,1);
                    }
                    Emit(Cue.Gate,radius);
                    break;
                case Spell.C:
                    Draining=!Draining;
                    drainTick=.333;
                    Emit(Cue.Vortex,DrainRange);
                    break;
                case Spell.R:
                    GhostTime=21.25;
                    Ghost=Position+Right(aim)*2;
                    GhostFacing=aim;
                    ghostCd=.3;
                    Invincible=delay=1;
                    Ascend=11.25;
                    Emit(Cue.Shade,2);
                    break;
            }
        }

        void Impact()
        {
            zone=0;
            Vector2 center=Position+axis*(float)reach;
            Effect?.Invoke(Cue.Impact,center,FaultRadius);
            int count=0;
            for(int i=0;i<enemies.Count;i++)
                if(enemies[i].Valid&&Vector2.Distance(center,enemies[i].Position)<=FaultRadius+enemies[i].Radius)count++;
            for(int i=0;i<enemies.Count;i++)
            {
                Enemy v=enemies[i];
                if(!v.Valid||Vector2.Distance(center,v.Position)>FaultRadius+v.Radius)continue;
                Hit(v,(count==1?420:280)+(Leap?180:0),Cue.Impact);
                if(!v.Structure&&!v.Boss&&v.Health>0)v.Air=v.AirDuration=.55;
                v.Debuff(.32,.82);
            }
        }

        void Drain()
        {
            Souls=Max(0,Souls-12*Dt);
            if((drainTick-=Dt)<=1e-6)
            {
                drainTick+=1d/3;
                Emit(Cue.Pulse,DrainRange);
                for(int i=0;i<enemies.Count;i++)
                {
                    Enemy v=enemies[i];
                    if(!v.Valid||v.Structure||Vector2.Distance(v.Position,Position)>DrainRange+v.Radius)continue;
                    Hit(v,Surge>0?80:40,Cue.Pulse);
                    v.Debuff(.32,.55);
                    if(Ward>0)Shield=Min(Mog>0?750:450,Shield+18);
                }
            }
            if(Souls<1e-6){Draining=false;Souls=0;cooldown[3]=6;}
        }

        void Shade()
        {
            Enemy target=null;
            double best=18;
            for(int i=0;i<enemies.Count;i++)
            {
                Enemy v=enemies[i];
                if(!v.Valid||Vector2.Distance(v.Position,Position)>22)continue;
                double score=Vector2.Distance(Ghost,v.Position)+(v.Structure?3:0);
                if(score<best){target=v;best=score;}
            }
            Vector2 delta=(target==null?Position+Right(Facing)*2.7f:target.Position)-Ghost;
            float d=delta.Length();
            Vector2 dir=d>0?delta/d:Vector2.Zero;
            Ghost+=dir*(float)Clamp(d-(target==null?0:5),0,Dt*13);
            GhostFacing=target==null?Facing:dir;
            if(Dec(ref ghostCd)==0&&target!=null&&d<14)
            {
                ghostCd=.78;
                shots.Add(new Shot{Point=Ghost,Target=target,Left=30});
                Effect?.Invoke(Cue.Bolt,Ghost,.45);
            }
        }

        void Projectiles()
        {
            for(int i=0;i<shots.Count;i++)
            {
                var p=shots[i];
                if(!p.Target.Valid){shots.RemoveAt(i--);continue;}
                Vector2 delta=p.Target.Position-p.Point;
                float d=delta.Length(), step=Min(d,(float)(29*Dt));
                if(d>0)p.Point+=delta*(step/d);
                p.Left-=step;
                if(d-step<p.Target.Radius+.26)Hit(p.Target,66,Cue.Bolt);
                else if(p.Left>.001){shots[i]=p;continue;}
                shots.RemoveAt(i--);
            }
        }

        public void Step(Command input,IReadOnlyList<Enemy> opponents)
        {
            if(Health<=0)return;
            if(Freeze>0)
            {
                double tick=Min(Dt,Freeze);
                Mog=Max(10,Mog-tick);
                Invincible=Max(0,Invincible-tick);
                if((Freeze-=tick)<1e-6){Freeze=0;Mog=10;Invincible=0;}
                return;
            }
            enemies=opponents;
            Vector2 aim=Unit(input.Aim);
            if(aim==Vector2.Zero)aim=Facing;
            Dec(ref Hurt);Dec(ref Invincible);Dec(ref Ward);Dec(ref jumpCd);Dec(ref busy);
            Dec(ref AttackCd);Dec(ref delay);Dec(ref chain);
            if(Dec(ref GhostTime)>0)Shade();
            for(int i=1;i<=4;i++)Dec(ref cooldown[i]);
            Dec(ref NeedSoul);Dec(ref Mog);Dec(ref Surge);Dec(ref Prime);
            if(blow>0&&Dec(ref blow)==0)Strike(aim);
            if(Ascend>0&&Dec(ref Ascend)==0)
            {
                Mog=11.1;
                Freeze=Invincible=1.1;
                delay=0;
                Souls=100;
                Emit(Cue.Throne,5);
            }
            if(Draining)Drain();
            if(Ward==0)Shield=0;
            Act(input,aim);
            ResolveCollision?.Invoke(this);
            Projectiles();
            if(zone>0&&Dec(ref zone)<=1e-6)Impact();
        }

        void Act(Command input,Vector2 aim)
        {
            Sprinting=false;
            
            if(input.Jump&&!Disabled&&!Rooted&&jumpCd==0&&jump==0){jump=.72;jumpCd=.88;}
            double phase=Dec(ref jump)/.72;
            Height=8.8*phase*(1-phase);
            Duck=input.Duck&&jump==0&&!Disabled;
            if(!Sandbox&&Hurt==0)Health=Min(MaxHealth,Health+MaxHealth*.003*Dt*(Mode==BattleMode.Coop?.25:1));
            Spell cast=(uint)input.Cast<=4?input.Cast:Spell.None;
            if(Slam>0)
            {
                if(cast>Spell.Q){queued=cast;buffer=.23;}
                double before=Slam,after=Dec(ref Slam);
                double stride=travel*(Clamp(before-.368,0,.30)-Clamp(after-.368,0,.30))/.30;
                if(!Rooted)Position+=axis*(float)stride;
                if(Leap)Height=3.7*Sin(PI*Clamp((.92-after)/.552,0,1));
                Facing=axis;
                return;
            }
            if(Ascend>10.25||Mog>10)return;
            if(!Disabled)Facing=aim;
            if(cast!=Spell.None){queued=cast;buffer=Combo==3&&cast==Spell.Q?.47:.23;}
            if(Dec(ref buffer)==0)queued=Spell.None;
            if(Disabled)return;
            if(queued!=Spell.None&&delay==0&&Cooldown(queued)==0)
            {
                Cast(queued,aim,input.Distance);
                queued=Spell.None;
            }
            else if(input.Attack&&delay==0&&AttackCd==0)
            {
                Combo=chain>0?Combo%3+1:1;
                chain=1.46;
                AttackCd=SwingTime=(Combo==1?.44:Combo==2?.42:.70)/(Mog>0?1.65:1);
                blow=delay=SwingTime*(Combo==3?.60:.45);
                Emit(Cue.Swing,Range);
            }
            Vector2 move=Unit(input.Move);
            if(Rooted||move==Vector2.Zero)return;
            Sprinting=!Duck&&input.Sprint&&!input.Attack&&busy==0;
            double speed=9.55*(Sprinting?1.37:1)*(Mog>0?1.28:1)*(Duck?.54:1)*(1-Clamp(SlowBy,0,1));
            if((busy>0||input.Attack)&&Range>8)speed*=.82;
            Position+=move*(float)(speed*Dt);
        }
    }
}


