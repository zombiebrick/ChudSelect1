using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    // Simulation coordinates are X,Z. A single host advances all targets once, then each rat.
    public sealed class RatTarget
    {
        public Vector2 Position;
        public float Radius=.8f, Stun, Air, AirMax, Bury, Bait, Slow, SlowBy, Burn, Poison, Respawn;
        public int Hp=1670, PoisonStacks;
        public RatCombat BaitOwner, Burner, Poisoner;
        float scorch, poisonTick;
        public float Height => Air>0 ? Sin(PI*Air/AirMax)*1.6f : 0;
        public bool Alive => Hp>0;
        public bool CanAct => Alive && Stun<=0 && Air<=0 && Bury<=0;
        public void Step()
        {
            if (!Alive)
            {
                if (RatCombat.Down(ref Respawn)) Hp=1670;
                return;
            }
            RatCombat.Down(ref Stun);
            RatCombat.Down(ref Bait);
            RatCombat.Down(ref Air);
            RatCombat.Down(ref Bury);
            RatCombat.Down(ref Slow);
            if (Burn>0)
            {
                if (RatCombat.Down(ref scorch))
                {
                    scorch=.5f;
                    Burner.Hit(this,RoundToInt(Burn*2)%2==1?12:13,"Burn");
                }
                RatCombat.Down(ref Burn);
            }
            if (Poison>0)
            {
                if (RatCombat.Down(ref poisonTick))
                {
                    poisonTick=.5f;
                    Poisoner.Hit(this,6*PoisonStacks,"Plague");
                }
                if (RatCombat.Down(ref Poison)) PoisonStacks=0;
            }
        }
        public void Infect(RatCombat src,int count)
        {
            if (!Alive) return;
            if (Poison==0 || Poisoner!=src) { poisonTick=.5f; PoisonStacks=0; }
            Poisoner=src;
            PoisonStacks=Min(5,PoisonStacks+count);
            Poison=4;
        }
        public void Brand(RatCombat src)
        {
            Burner=src;
            Burn=3;
            scorch=.5f;
        }
        public void Die()
        {
            Hp=0;
            Respawn=1.3f;
            Stun=Slow=Poison=Burn=Bait=Bury=Air=0;
            PoisonStacks=0;
        }
    }

    public sealed class RatCombat
    {
        public const float Dt=1f/60;
        public enum Skill { None, Chomp, Dive, Light, Rush }
        public struct InputFrame
        {
            public Vector2 Move, Forward;
            public Skill Cast;
            public bool Jump, Attack, Sprint, Confirm, Interrupted, Crouch, CrouchPressed;
        }
        // Store marks per attacker and per victim so cleaves cannot consume another rat's stacks.
        public sealed class Mark { public int Count; public float Left; }
        public RatTarget[] Targets { get; private set; }
        public Mark[] Cheese { get; private set; }

        // Arena dive queries use temporary contacts. Persistent marks stay on BattlePlayer.
        internal void PrepareDiveContacts(int count)
        {
            if(Targets.Length==count)return;
            Targets=new RatTarget[count];
            Cheese=new Mark[count];
            for(int i=0;i<count;i++){Targets[i]=new RatTarget();Cheese[i]=new Mark();}
        }

        internal int PoseFlags => (Hyper?1:0)|(RunningDive?2:0)|(AirDive?4:0)|
            (Crouching?8:0)|(Crawling?16:0)|(Sprinting?32:0);
        internal void SetDivePose(int flags,float dropTime,float impact)
        {
            Hyper=(flags&1)!=0;RunningDive=(flags&2)!=0;AirDive=(flags&4)!=0;
            Crouching=(flags&8)!=0;Crawling=(flags&16)!=0;Sprinting=(flags&32)!=0;
            airTime=.12f;drop=dropTime;shock=impact;
        }

        // Display accepted melee events without advancing the host's ability clocks.
        internal void SampleMelee(bool slash,bool bite,bool interrupted,bool drillWindup)
        {
            Down(ref Whip);Down(ref Attack);Down(ref Feedback);Down(ref Miss);
            if(BitePending>0){TrackBite(Facing);BitePending=Mathf.Max(1,BitePending-1);}
            if(interrupted){Attack=Whip=0;BitePending=0;return;}
            if(bite)
            {
                Chomp();
                // Hold the drill partner's jaw open until its scheduled contact.
                // Player casts consume their single confirmation token this frame.
                BitePending=drillWindup?DrillBiteTicks:1;
                if(drillWindup)Attack+=DrillBiteTicks*Dt;
            }
            else if(slash)
            {
                Period=AutoPeriod/(N.Rush>0?2:N.Withdrawal?.75f:N.Nicotine>0?1.35f:1);
                Whip=Period;
                SwingIndex++;
            }
        }

        internal void CopyPose(RatCombat source)
        {
            Plunge=source.Plunge;Dig=source.Dig;Erupt=source.Erupt;Jump=source.Jump;
            SetDivePose(source.PoseFlags,source.drop,source.shock);
            airTime=source.airTime;
            var n=source.N;
            N.Drag=n.Drag;N.Channel=n.Channel;N.Rush=n.Rush;N.Nicotine=n.Nicotine;
            N.Exhale=n.Exhale;N.Pack=n.Pack;N.Perfect=n.Perfect;N.Misfire=n.Misfire;
            N.Withdrawal=n.Withdrawal;N.Crash=n.Crash;N.Cough=n.Cough;N.ShortRush=n.ShortRush;
        }
        public readonly RatNicotine N=new RatNicotine();
        public Vector2 Position, Facing=Vector2.up;
        public float Miss,Q,E,AutoDelay,Attack,Period=AutoPeriod,Whip,Plunge,Dig,Erupt,Height,Jump,JumpCd,Feedback;
        public int Combo,Hits,Damage,LastDamage,Detonated;
        public string LastSkill;
        public bool Sprinting,Hyper;
        public bool Crouching { get; private set; }
        public bool Crawling { get; private set; }
        public bool RunningDive { get; private set; }
        public bool AirDive { get; private set; }
        public int AirEntries { get; private set; }
        public float DivePitch => AirDive?SmoothStep(0,1,Clamp01((.36f-Jump)/.28f))*
            SmoothStep(0,1,Clamp01(airTime/.12f)):0;
        Vector2 travelVelocity;
        float airSpeed, airTime;
        public const float SlamRadius=3.2f, StunDuration=.8f, SlamDuration=.18f;
        public bool CanSlam => jumpExit && Jump>0 && !Slamming;
        public bool Slamming => drop>0;
        public float DropProgress => Slamming?1-drop/SlamDuration:0;
        public float SlamImpact => shock;
        public int Stunned { get; private set; }
        bool jumpExit, slamQueued;
        float drop, dropHeight, shock;
        public int SwingIndex { get; private set; }
        public int ChompTarget { get; private set; }
        public int ChompStacks { get; private set; }
        static readonly int[] normalBite={76,121,201,376}, litBite={92,152,247,477};
        public bool Lit => N.Rush>0 || N.Nicotine>0;
        public bool Invincible => Dig>0 || Plunge>0 || (AirDive && Jump<=.45f);
        public float Boundary=21;
        float busy,castDelay,bufferTime;
        Skill buffered;
        Vector2 bufferedBiteAim;
        public const float AutoPeriod=.25f;
        public const float AutoRange=6.4f, BiteRange=AutoRange, BiteCos=.42f;
        public const int BiteTicks=0, DrillBiteTicks=24;
        public const float BiteWindup=BiteTicks*Dt, BiteDuration=BiteWindup+.145f;
        public int BitePending { get; private set; }
        public Vector2 BiteOrigin { get; private set; }
        public Vector2 BiteFacing { get; private set; }
        public bool CanChomp(int i) => InCone(Targets[i],BiteRange,BiteCos);

        public RatCombat(params RatTarget[] targets)
        {
            Targets=targets;
            Cheese=new Mark[targets.Length];
            for(int i=0;i<targets.Length;i++) Cheese[i]=new Mark();
        }
        internal static bool Down(ref float t)
        {
            t-=Dt;
            if(t>.00002f) return false;
            t=0;
            return true;
        }
        public void Hit(RatTarget target,int raw,string skill,int marks=0)
        {
            if (!target.Alive) return;
            int n=(int)System.Math.Round(raw*(N.Withdrawal?.65:1)*.74,System.MidpointRounding.AwayFromZero);
            target.Hp-=n;
            Damage+=n;
            if (skill!="Burn" && skill!="Plague")
            {
                Hits++;
                LastSkill=skill;
                LastDamage=n;
                Detonated=marks;
                Feedback=.46f;
            }
            if(target.Hp<=0)
            {
                target.Die();
                for(int i=0;i<Targets.Length;i++) if(Targets[i]==target) Cheese[i].Count=0;
            }
        }
        public bool InCone(RatTarget t,float range,float cosine)
            => InCone(t,Position,Facing,range,cosine);

        static bool InCone(RatTarget t,Vector2 origin,Vector2 forward,float range,float cosine)
        {
            var d=t.Position-origin;
            float r=d.magnitude;
            // Allow round-off at the inclusive contact boundary on different backends.
            return t.Alive && r<=range+t.Radius+.00001f && Vector2.Dot(d,forward)>=cosine*r-t.Radius;
        }
        void Slash()
        {
            busy=.24f;
            AutoDelay=Period=AutoPeriod/(N.Rush>0?2:N.Withdrawal?.75f:N.Nicotine>0?1.35f:1);
            Whip=Period;
            SwingIndex++;
            for(int i=0;i<Targets.Length;i++)
            {
                var t=Targets[i];
                if(!InCone(t,AutoRange,.22f)) continue;
                bool bait=t.Bait>0 && t.BaitOwner==this;
                bool tip=bait || Vector2.Distance(t.Position,Position)>3.65f;
                Hit(t,(bait?90:tip?70:55)+(Lit?15:0),"Slash");
                if(!t.Alive) continue;
                Cheese[i].Count=Min(3,Cheese[i].Count+1);
                Cheese[i].Left=4;
                if(Lit) { t.Brand(this); t.SlowBy=.3f; t.Slow=1.2f; }
                else if(tip) { t.SlowBy=.45f; t.Slow=1.23f; }
                t.Infect(this,tip?2:1);
            }
        }
        void TrackBite(Vector2 direction)
        {
            BiteOrigin=Position;
            if(direction.sqrMagnitude>.0001f)BiteFacing=direction.normalized;
        }

        // The display copy has one presentation target. Only the host may
        // confirm a hit and its stack count. No damage simulation here.
        internal void ShowBite(bool pending,int contact,float range)
        {
            if(Attack<=0 || Targets.Length==0)return;
            if(pending)
            {
                TrackBite(Facing);
                Attack=Mathf.Max(Attack,BiteDuration+Dt);
                return;
            }
            if(BitePending<=0)return;
            TrackBite(Facing);
            BitePending=0;
            Attack=BiteDuration;
            if(contact<=0){Miss=.48f;return;}
            Hits++;
            LastSkill="Chomp";
            Feedback=.46f;
            ChompTarget=0;
            ChompStacks=Mathf.Clamp(contact-1,0,3);
            Targets[0].Position=BiteOrigin+BiteFacing*(range*.79f);
        }

        void ResolveBite()
        {
            for(int i=0;i<Targets.Length;i++)
            {
                var target=Targets[i];
                if(!InCone(target,BiteOrigin,BiteFacing,BiteRange,BiteCos)) continue;
                int count=Cheese[i].Count;
                if(ChompTarget<0 || count>ChompStacks) { ChompTarget=i; ChompStacks=count; }
                Cheese[i].Count=0;
                Cheese[i].Left=0;
                Hit(Targets[i],(Lit?litBite:normalBite)[count],"Chomp",count);
                Targets[i].Infect(this,Lit?2:1);
            }
            if(ChompTarget<0) Miss=.48f;
        }
        void Chomp()
        {
            BiteOrigin=Position;
            BiteFacing=Facing.normalized;
            BitePending=BiteTicks;
            ChompTarget=-1;
            ChompStacks=0;
            Miss=Feedback=0;
            Combo=Combo%3+1;
            Whip=0;
            Attack=BiteDuration;
            AutoDelay=Max(AutoDelay,Attack);
            Q=N.Rush>0?.5f:3.5f;
        }
        public bool BeginRoll()
        {
            if(Jump>0 || Invincible || AirDive || Slamming || Erupt>0 || N.Channel+N.Drag>0)return false;
            buffered=Skill.None;
            BitePending=0;
            Whip=Attack=0;
            return true;
        }

        public void RollStep(Vector2 facing,float distance)
        {
            Step(new InputFrame{Forward=facing});
            Move(facing*distance);
        }

        void Move(Vector2 delta) => Position=Vector2.ClampMagnitude(Position+delta,Boundary);
        void BeginAirDive(InputFrame input)
        {
            RunningDive=false;
            AirDive=true;
            airTime=0;
            Vector2 aim=input.Move.sqrMagnitude>.001f?input.Move:
                travelVelocity.sqrMagnitude>.001f?travelVelocity:input.Forward;
            Facing=aim.sqrMagnitude>.001f?aim.normalized:Vector2.up;
            // Preserve existing speed, including sprint, and accelerate from a standing jump.
            airSpeed=Max(10.7f,travelVelocity.magnitude);
        }

        void AdvanceAirDive(float timeLeft)
        {
            float dt=Min(Dt,timeLeft);
            airTime+=dt;
            travelVelocity=Vector2.MoveTowards(travelVelocity,Facing*airSpeed,42*dt);
            Move(travelVelocity*dt);
            if(Jump>0) return;
            AirDive=false;
            AirEntries++;
            travelVelocity=Vector2.zero;
            Land();
        }

        void AdvanceDive()
        {
            Move(Facing*(Min(Dt,Plunge)*4/.45f));
            if(Down(ref Plunge)) Land();
            Height=2.65f*Sin(PI*Plunge/.45f);
        }

        void Land()
        {
            RatTarget victim=null;
            float best=float.MaxValue;
            foreach(var t in Targets)
            {
                float d=Vector2.Distance(t.Position,Position);
                if(t.Alive && d<1.5f+t.Radius && d<best) { victim=t; best=d; }
            }
            Hyper=N.Rush>0;
            if(victim==null || Hyper) { Dig=Hyper?.2f:2; return; }
            Erupt=.34f;
            Hit(victim,136,"Bury");
            if(!victim.Alive) return;
            victim.Bury=1;
            victim.Air=0;
            victim.Bait=2;
            victim.BaitOwner=this;
        }
        void Tunnel(InputFrame input)
        {
            var old=Position;
            if(Hyper && input.Move.sqrMagnitude>0)
            {
                float angle=Vector2.SignedAngle(Facing,input.Move)*Deg2Rad;
                float a=Atan2(Facing.y,Facing.x)+Clamp(angle,-3*Dt,3*Dt);
                Facing=new Vector2(Cos(a),Sin(a));
            }
            Move((Hyper?Facing*160:input.Move*16.05f)*Min(Dt,Dig));
            float first=float.PositiveInfinity;
            var v=Position-old;
            if(Hyper)
            {
                foreach(var t in Targets)
                {
                    if(!t.Alive) continue;
                    var diff=t.Position-old;
                    float d=diff.sqrMagnitude-Pow(1.25f+t.Radius,2);
                    if(d<=0) { first=0; break; }
                    float dot=Vector2.Dot(diff,v),disc=dot*dot-v.sqrMagnitude*d;
                    if(dot>0 && disc>=0) first=Min(first,(dot-Sqrt(disc))/v.sqrMagnitude);
                }
            }
            bool contact=first<=1;
            if(contact) Position=old+v*first;
            if(!contact && input.Cast==Skill.Dive && !input.Jump)
            {
                Hyper=false; Dig=0; Erupt=.15f; return;
            }
            if(!contact && !input.Jump && !Down(ref Dig)) return;
            if(contact || input.Jump)
            {
                Jump=.72f; JumpCd=.88f;
                jumpExit=input.Jump;
                slamQueued=jumpExit && input.CrouchPressed;
            }
            Erupt=.45f; Dig=0;
            foreach(var t in Targets)
            {
                if(!t.Alive || Vector2.Distance(t.Position,Position)>4.6f+t.Radius) continue;
                Hit(t,Hyper?300:input.Jump?220:165,"Erupt");
                if(!t.Alive) continue;
                if(Hyper || N.Nicotine>0) t.Infect(this,Hyper?2:1);
                t.Air=t.AirMax=Hyper?1:input.Jump?.88f:.65f;
                t.Bait=2;
                t.BaitOwner=this;
            }
            Hyper=false;
        }
        // Only an intentional Space exit arms the follow-up. Commit to the
        // landing point when the descent begins. A normal jump never arms it.
        bool StepSlam(InputFrame input)
        {
            if(!jumpExit) return false;
            if(input.Interrupted)
            {
                // Continue on the falling branch at the current height.
                if(Slamming) Jump=.36f*(1-Sqrt(Max(0,1-Height/2.2f)));
                jumpExit=slamQueued=false;
                drop=0;
                return false;
            }
            slamQueued|=input.CrouchPressed;
            if(!Slamming && slamQueued && Jump<=.58f)
            {
                drop=SlamDuration;
                dropHeight=Height;
                Erupt=Whip=Attack=0;
                BitePending=0;
                buffered=Skill.None;
            }
            if(!Slamming) return false;
            float f=DropProgress;
            Height=dropHeight*(1-f*f);
            if(!Down(ref drop)) return true;
            Jump=Height=0;
            jumpExit=slamQueued=false;
            shock=.32f;
            Stunned=0;
            Crouching=input.Crouch;
            foreach(var target in Targets)
            {
                if(!target.Alive || Vector2.Distance(target.Position,Position)>SlamRadius+target.Radius+.00001f) continue;
                target.Air=target.Bury=0;
                target.Stun=Max(target.Stun,StunDuration);
                Stunned++;
            }
            return true;
        }

        public float Cooldown(Skill skill) => skill==Skill.Chomp?Q:skill==Skill.Dive?E:skill==Skill.Light?N.C:N.R;
        public void Step(InputFrame input)
        {
            Down(ref shock);
            bool crawl=Crouching?Crawling:Sprinting && input.Move.sqrMagnitude>.001f;
            Crouching=Crawling=false;
            Down(ref Miss); Down(ref Q); Down(ref E); Down(ref AutoDelay); Down(ref Attack); Down(ref busy); Down(ref castDelay);
            Down(ref JumpCd); Down(ref Whip); Down(ref Feedback);
            for(int i=0;i<Cheese.Length;i++)
                if(!Targets[i].Alive || Down(ref Cheese[i].Left)) Cheese[i].Count=0;
            bool lighting=N.Drag>0, channel=N.Channel>0;
            if(N.Step(Dt,input.Confirm || input.Cast==Skill.Light,input.Interrupted,
                Sprinting && input.Sprint && !input.Crouch && input.Move.sqrMagnitude>0 && Dig==0,false))
            { Q=E=0; }
            Sprinting=false;
            if(lighting || channel)
            {
                if(lighting && !input.Interrupted)
                {
                    Facing=input.Forward;
                    Move(input.Move*(Dt*10.7f*.67f*(N.Cough>0?.55f:1)));
                }
                return;
            }
            Down(ref Erupt);
            if(Plunge>0) { AdvanceDive(); return; }
            if(Dig>0) { Tunnel(input); return; }
            if(StepSlam(input)) return;
            if(input.Jump && JumpCd==0 && Jump==0) { Jump=.72f; JumpCd=.88f; }
            float timeLeft=Jump;
            if(Down(ref Jump)) jumpExit=slamQueued=false;
            Crouching=input.Crouch && Jump==0 && !input.Interrupted;
            Crawling=Crouching && crawl;
            float phase=Jump/.72f;
            Height=8.8f*phase*(1-phase);
            if(!N.Withdrawal) N.Hp=Min(1670,N.Hp+1670*.003f*Dt);
            if(AirDive)
            {
                Crouching=Crawling=false;
                AdvanceAirDive(timeLeft);
                return;
            }
            Facing=input.Forward;
            if(input.Cast==Skill.Chomp)bufferedBiteAim=Facing;
            if(input.Cast!=Skill.None) { buffered=input.Cast; bufferTime=.23f; }
            if(Down(ref bufferTime)) buffered=Skill.None;
            if(buffered!=Skill.None && castDelay==0 && Cooldown(buffered)==0)
            {
                var skill=buffered;
                buffered=Skill.None;
                if((skill==Skill.Light || skill==Skill.Rush) && (Jump>0 || N.Rush>0)) return;
                if(skill!=Skill.Chomp) busy=.21f;
                switch(skill)
                {
                    case Skill.Chomp:
                        Facing=bufferedBiteAim;
                        Chomp();
                        ResolveBite();
                        busy=BiteWindup+.09f;
                        castDelay=BiteWindup+.04f;
                        break;
                    case Skill.Dive:
                        Crouching=Crawling=jumpExit=slamQueued=false;
                        Whip=Attack=0;
                        E=N.Rush>0?3:10;
                        if(timeLeft>0)
                        {
                            BeginAirDive(input);
                            AdvanceAirDive(timeLeft);
                            return;
                        }
                        travelVelocity=Vector2.zero;
                        Plunge=.45f;
                        Jump=Height=0;
                        RunningDive=input.Move.sqrMagnitude>.001f;
                        if(RunningDive)
                        {
                            Facing=input.Move.normalized;
                            AdvanceDive();
                        }
                        return;
                    case Skill.Light: Crouching=Crawling=false; N.StartC(); return;
                    case Skill.Rush: Crouching=Crawling=false; N.StartR(); return;
                }
            }
            else if(input.Attack && AutoDelay==0) Slash();
            Sprinting=input.Sprint && !Crouching && !input.Attack && busy==0 && N.Cough==0 && input.Move.sqrMagnitude>0;
            float speed=10.7f*(Sprinting?1.37f:1)*(N.Rush>0?1.4f:1)*(N.Nicotine>0?1.08f:1);
            if(Crouching) speed*=.54f;
            if(N.Cough>0) speed*=N.Cough>.86f?0:.55f;
            travelVelocity=input.Move*speed;
            Move(travelVelocity*Dt);
        }
    }
}
