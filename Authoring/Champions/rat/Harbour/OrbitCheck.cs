using UnityEngine;
using ChudSelect;

class OrbitCheck
{
    static void Need(bool ok,string rule)
    {
        if(!ok) throw new System.Exception(rule);
    }
    static void AirDiveChecks()
    {
        for(int cast=0;cast<44;cast++)
        {
            var jumping=new RatCombat();
            var diving=new RatCombat();
            for(int tick=0;tick<44;tick++)
            {
                var frame=new RatCombat.InputFrame { Jump=tick==0, Forward=Vector2.up,
                    Move=Vector2.left, Sprint=true };
                jumping.Step(frame);
                if(tick==cast)frame.Cast=RatCombat.Skill.Dive;
                if(tick>=cast && cast>0)frame.Move=Vector2.zero;
                float previous=diving.Position.x;
                diving.Step(frame);
                Need(diving.Height==jumping.Height && diving.Jump==jumping.Jump && diving.Plunge==0,
                    "jump arc changed on cast "+cast+" tick "+tick);
                if(tick>=cast && diving.Jump>0)
                {
                    Need(diving.AirDive && diving.Dig==0 && diving.AirEntries==0,"premature entry");
                    Need(diving.Position.x<previous && diving.Position.y==0,"carry lost");
                    if(diving.Jump>.36f)Need(diving.DivePitch==0,"early pitch");
                    if(cast>0)Need(Mathf.Abs(diving.Position.x-jumping.Position.x)<.001f,"sprint velocity");
                }
            }
            Need(!diving.AirDive && diving.Dig==2 && diving.Height==0 && diving.AirEntries==1,"landing "+cast);
            diving.Step(new RatCombat.InputFrame {Jump=true,Forward=Vector2.up});
            Need(diving.CanSlam && diving.AirEntries==1,"jump exit retained");
        }
        var target=new RatTarget {Position=Vector2.up*7.7f};
        var direct=new RatCombat(target);
        for(int tick=0;tick<44;tick++)
            direct.Step(new RatCombat.InputFrame {Forward=Vector2.up, Move=Vector2.up, Jump=tick==0,
                Cast=tick==20?RatCombat.Skill.Dive:RatCombat.Skill.None});
        Need(target.Bury==1 && direct.Hits==1 && direct.Dig==0 && direct.AirEntries==1,"direct bury");
        var still=new RatCombat();
        for(int tick=0;tick<44;tick++)
            still.Step(new RatCombat.InputFrame {Forward=Vector2.up,Jump=tick==0,
                Cast=tick==18?RatCombat.Skill.Dive:RatCombat.Skill.None});
        Need(still.Position.y>1 && still.Dig==2,"standing jump E");
        System.Console.WriteLine("Air E passed all 44 jump ticks, arc, momentum, grounded contact and jump exit");
    }
    static void CrouchChecks()
    {
        var duck=new RatCombat.InputFrame { Forward=Vector2.up, Move=Vector2.up, Sprint=true, Crouch=true };
        var rat=new RatCombat();
        rat.Step(new RatCombat.InputFrame {Crouch=true});
        Need(rat.Crouching && !rat.Crawling,"upright crouch");
        for(int i=0;i<60;i++)rat.Step(duck);
        Need(rat.Crouching && !rat.Sprinting && Mathf.Abs(rat.Position.y-10.7f*.54f)<.001f,"crouch pace");
        Need(!rat.Crawling,"walking squat");
        var runner=new RatCombat();
        var run=new RatCombat.InputFrame {Forward=Vector2.up, Move=Vector2.left, Sprint=true};
        runner.Step(run);
        run.Crouch=true;
        runner.Step(run);
        Need(runner.Crawling && runner.Crouching && !runner.Sprinting,"sprint into crawl");
        run.Crouch=false;
        runner.Step(run);
        Need(!runner.Crouching && !runner.Crawling && runner.Sprinting,"release");
        Vector2 launch=runner.Position;
        run.Cast=RatCombat.Skill.Dive;
        runner.Step(run);
        Need(runner.Plunge>0 && runner.Height>0 && runner.Position.x<launch.x && runner.Facing.x<-.999f,"first tick leap");
        run.Cast=RatCombat.Skill.None;
        run.Move=Vector2.up;
        for(int i=0;i<26;i++)runner.Step(run);
        Need(runner.Dig>0 && Mathf.Abs(runner.Position.x-launch.x+4)<.001f && Mathf.Abs(runner.Position.y-launch.y)<.001f,"locked dive travel");
        duck.Jump=true;
        rat.Step(duck);
        duck.Jump=false;
        duck.CrouchPressed=true;
        rat.Step(duck);
        Need(!rat.CanSlam && !rat.Slamming && !rat.Crouching,"ordinary jump");
        duck.CrouchPressed=false;
        for(int i=0;i<44;i++)rat.Step(duck);
        Need(rat.Crouching && rat.SlamImpact==0,"landing held");
        foreach(var mode in new[]{"early","late","quiet","surface","interrupt"})
        {
            var near=new RatTarget { Position=Vector2.up*7 };
            var rim=new RatTarget { Position=Vector2.up*8 };
            var far=new RatTarget { Position=Vector2.up*8.02f };
            var k=new RatCombat(near,rim,far);
            void Step(bool jump=false,bool press=false,RatCombat.Skill cast=RatCombat.Skill.None,bool interrupt=false){
                foreach(var t in k.Targets)t.Step();
                k.Step(new RatCombat.InputFrame {Forward=Vector2.up,Cast=cast,Jump=jump,Crouch=press,CrouchPressed=press,Interrupted=interrupt});
            }
            Step(cast:RatCombat.Skill.Dive);
            for(int i=0;i<27;i++)Step();
            Need(k.Dig>0,"underground");
            if(mode=="quiet"){
                Step(cast:RatCombat.Skill.Dive);
                Step(press:true);
                Need(!k.CanSlam && k.SlamImpact==0 && near.Hp==1670,"quiet exit");
                continue;
            }
            Step(jump:true);
            Need(k.CanSlam,"jump exit");
            int initial=near.Hp;
            if(mode=="surface"){
                for(int i=0;i<45;i++)Step();
                Need(!k.CanSlam && !k.Slamming && near.Stun==0,"expired");
                continue;
            }
            if(mode=="late")for(int i=0;i<25;i++)Step();
            Step(press:true);
            for(int i=0;i<12 && !k.Slamming;i++)Step();
            Need(k.Slamming && k.Height>0 && !k.Invincible,"drop");
            if(mode=="interrupt"){
                Step(interrupt:true);
                Need(!k.Slamming && !k.CanSlam && k.SlamImpact==0,"interrupted");
                continue;
            }
            for(int i=0;i<14 && k.Slamming;i++)Step();
            Need(k.Height==0 && k.Jump==0 && k.SlamImpact>0 && k.Stunned==2,"impact "+mode+" "+k.Position.y.ToString("R")+" "+k.Height+" "+k.Jump+" "+k.SlamImpact+" "+k.Stunned);
            Need(near.Stun==.8f && !near.CanAct && rim.Stun==.8f && far.Stun==0 && near.Air==0 && near.Hp==initial,"radius and control");
            for(int i=0;i<47;i++)Step();
            Need(!near.CanAct,"early release");
            Step();
            Need(near.CanAct && k.SlamImpact==0 && !k.CanSlam,"recovery");
        }
        System.Console.WriteLine("Crouch, jump, slam, stun boundary, expiry, interruption and quiet exit passed");
    }
    static void Main()
    {
        AirDiveChecks();
        CrouchChecks();
        RatCombatChecks.Check();
        System.Console.WriteLine("RatCombatChecks passed");
        foreach(int fps in new[]{30,60,120,144})
        {
            var orbit=new DanielOrbit();
            var kit=new RatCombat(new RatTarget { Position=Vector2.up*6.3f });
            float dt=1f/fps;
            var facing=0f;
            for(int n=0;n<fps;n++)
            {
                kit.Facing=new Vector2(Mathf.Sin(n*dt*6.28f),Mathf.Cos(n*dt*6.28f));
                facing=orbit.FaceYaw(facing,kit,Vector2.zero,dt);
                Need(facing==0f,"idle orbit");
            }
            for(int i=0;i<fps/2;i++) facing=orbit.FaceYaw(facing,kit,Vector2.left,dt);
            Need(Mathf.Abs(Mathf.DeltaAngle(facing,-90))<.01f,"travel");
            kit.Step(new RatCombat.InputFrame { Forward=Vector2.up,Cast=RatCombat.Skill.Chomp });
            Need(orbit.FaceYaw(facing,kit,Vector2.left,dt)==0,"aim while strafing");
            for(int i=0;i<RatCombat.BiteTicks;i++)
                kit.Step(new RatCombat.InputFrame {Forward=Vector2.left});
            Need(kit.Hits==1 && orbit.FaceYaw(facing,kit,Vector2.left,dt)==0,"locked bite");
            orbit.Contact(3);
            float released=0;
            for(int i=0;i<fps;i++) released+=orbit.Advance(dt);
            Need(Mathf.Abs(released-.885f)<.0001f,"hitstop duration");
            orbit.Contact(1);
            orbit.Reset();
            Need(orbit.Advance(dt)==dt && !orbit.Holding,"reset");
            System.Console.WriteLine(fps+" fps orbit, travel, hold and reset passed");
        }
    }
}

// Only the Unity renderer supplies these inputs to TitanCamera.Frame.
// OrbitCheck exercises DanielOrbit without spawning a match or a camera.
namespace ChudSelect.Frontend
{
    internal sealed class BattleActor
    {
        public Vector3 Position { get; set; }
        public Transform Body { get; set; }
        public BattlePlayer State { get; set; }
        public float Height { get; set; }
    }
}
