using System;
using UnityEngine;
using Skill = ChudSelect.RatCombat.Skill;

namespace ChudSelect
{
    // Same tick order as the training driver. Duel damage includes the .74 PvP multiplier.
    public static class RatCombatChecks
    {
        static void Require(bool ok, string rule)
        {
            if (!ok) throw new InvalidOperationException("Rat combat failed — " + rule);
        }

        static bool Near(float a, float b) => Math.Abs(a - b) < .001f;
        static RatTarget At(float z, float x = 0) => new RatTarget { Position = new Vector2(x, z) };

        static void Tick(RatCombat rat, int ticks = 1, Skill cast = Skill.None, bool attack = false,
            bool jump = false, bool walk = false, bool sprint = false, bool confirm = false)
        {
            var input = new RatCombat.InputFrame {
                Forward = Vector2.up, Move = walk ? Vector2.up : Vector2.zero,
                Cast = cast, Attack = attack, Jump = jump, Sprint = sprint, Confirm = confirm
            };
            while (ticks-- > 0)
            {
                foreach (var target in rat.Targets) target.Step();
                rat.Step(input);
            }
        }

        public static void Check()
        {
            Combo();
            Lighting();
            Dive();
            Rush();
            var rat = new RatCombat();
            Tick(rat, 60, walk:true);
            Require(Near(rat.Position.y, 10.7f), "walk speed");
            Tick(rat, 30, walk:true, sprint:true);
            Require(Near(rat.Position.y, 10.7f * 1.685f) && rat.Sprinting, "sprint");
            Tick(rat, jump:true);
            Tick(rat, 20);
            Require(rat.Height > 2.1f, "jump apex");
            Tick(rat, 23);
            Require(rat.Jump == 0 && rat.Height == 0, "jump landing");
        }

        static void Combo()
        {
            var rat = new RatCombat(At(2), At(2,.5f), At(-3), At(8));
            for(int i=1;i<=3;i++)
            {
                Tick(rat,attack:true);
                Require(rat.Cheese[0].Count==i && rat.Cheese[0].Left==4,"auto stack");
                Tick(rat,attack:true);
                Require(rat.Hits==2*i,"auto lockout");
                if(i<3) Tick(rat,16);
            }
            Tick(rat,cast:Skill.Chomp);
            Tick(rat,RatCombat.BiteTicks);
            Require(rat.LastDamage==278 && rat.Detonated==3 && rat.Hits==8,"three auto chomp");
            Require(rat.Cheese[0].Count==0 && rat.Cheese[1].Count==0 && Near(rat.Q,3.5f-RatCombat.BiteTicks*RatCombat.Dt),"cleave");
            Require(rat.Targets[2].Hp==1670 && rat.Targets[3].Hp==1670,"cone and range");
            Tick(rat,209-RatCombat.BiteTicks);
            Require(rat.Q>0,"early reset");
            Tick(rat);
            Require(rat.Q==0,"reset");
            foreach(bool lit in new[]{false,true})
            {
                int[] damage=lit?new[]{68,112,183,353}:new[]{56,90,149,278};
                var mixed=new RatCombat(At(2),At(2),At(2),At(2),At(-3));
                if(lit) mixed.N.Nicotine=5;
                for(int j=0;j<5;j++) { mixed.Cheese[j].Count=j%4; mixed.Cheese[j].Left=4; }
                Tick(mixed,cast:Skill.Chomp);
                Tick(mixed,RatCombat.BiteTicks);
                for(int j=0;j<4;j++)
                    Require(mixed.Targets[j].Hp==1670-damage[j] && mixed.Cheese[j].Count==0,"Q tier "+j);
                Require(mixed.Targets[4].Hp==1670 && mixed.Hits==4,"Q facing");
            }
            var empty=new RatCombat(At(8));
            Tick(empty,cast:Skill.Chomp);
            Tick(empty,RatCombat.BiteTicks);
            Require(empty.Attack>0 && empty.ChompTarget<0 && empty.Q>0 && empty.Hits==0,"empty Q");
            float edge=RatCombat.AutoRange+At(0).Radius;
            var boundary=new RatCombat(At(edge),At(edge+.01f));
            Tick(boundary,attack:true);
            Require(boundary.Hits==1 && boundary.CanChomp(0) && !boundary.CanChomp(1),"auto and Q reach");
            Tick(boundary,cast:Skill.Chomp);
            Tick(boundary,RatCombat.BiteTicks);
            Require(boundary.Hits==2 && boundary.ChompTarget==0 && boundary.Targets[1].Hp==1670,"Q edge");
            var dodge=new RatCombat(At(edge-.4f),At(edge+1),At(2));
            dodge.Cheese[0].Count=3;
            dodge.Cheese[0].Left=4;
            Tick(dodge,cast:Skill.Chomp);
            Tick(dodge,RatCombat.BiteTicks-1);
            Require(dodge.Hits==0,"Q anticipation");
            dodge.Targets[0].Position=Vector2.up*(edge+.01f);
            dodge.Targets[1].Position=Vector2.up*3;
            dodge.Targets[2].Position=Vector2.left*3;
            Tick(dodge);
            Require(dodge.Hits==1 && dodge.Targets[1].Hp==1614 && dodge.Cheese[0].Count==3 &&
                dodge.Targets[0].Poison==0 && dodge.Targets[2].Hp==1670,"Q dodge and entry");
            var steer = new RatCombat(At(2),At(0,2));
            Tick(steer,cast:Skill.Chomp);
            Tick(steer,RatCombat.BiteTicks-1);
            steer.Step(new RatCombat.InputFrame {Forward=Vector2.right});
            Require(steer.Hits==1 && steer.ChompTarget==1 && steer.Targets[0].Hp==1670,
                "Q uses the latest crosshair heading on contact");
            var evader = new RatCombat(At(2));
            Tick(evader,cast:Skill.Chomp);
            Require(evader.BeginRoll() && evader.Q>0,"roll cancels early Q without refund");
            evader.RollStep(Vector2.right,.5f);
            Tick(evader,RatCombat.BiteTicks);
            Require(Near(evader.Position.x,.5f) && evader.Hits==0,"roll movement and cancelled Q");
            var shared = At(2);
            var owner = new RatCombat(shared);
            var other = new RatCombat(shared);
            Tick(owner, attack:true);
            other.Step(new RatCombat.InputFrame { Forward = Vector2.up, Attack = true });
            Require(other.Detonated == 0 && owner.Cheese[0].Count == 1, "per-owner marks");
            Tick(owner, 240);
            Require(owner.Cheese[0].Count == 0, "expiry");
            var tip = At(5);
            var whip = new RatCombat(tip);
            Tick(whip, attack:true);
            Require(whip.LastDamage == 52 && tip.PoisonStacks == 2 && tip.SlowBy == .45f, "tip");
        }

        static void Lighting()
        {
            var target = At(2);
            var rat = new RatCombat(target);
            Tick(rat, cast:Skill.Light);
            Tick(rat, 78, walk:true);
            Require(rat.Position.y > 8, "walk during C");
            Tick(rat, confirm:true);
            Require(rat.N.Nicotine == 7 && rat.N.Pack == 19, "perfect C");
            target.Position = rat.Position + Vector2.up * 2;
            Tick(rat, attack:true);
            Require(target.Burn == 3 && rat.LastDamage == 52, "lit sweep");
            Require(Near(rat.Period,.295f/1.35f),"lit auto");
            rat.Cheese[0].Count=3;
            Tick(rat,cast:Skill.Chomp);
            Tick(rat,RatCombat.BiteTicks);
            Require(rat.LastDamage==353 && target.PoisonStacks==3,"lit chomp");
            int before = target.Hp;
            Tick(rat, 28-RatCombat.BiteTicks);
            Require(target.Hp == before, "no early DoT");
            Tick(rat);
            Require(target.Hp == before - 9 - 13, "first burn and poison");
            Tick(rat, 211+RatCombat.BiteTicks); // Bite refreshes poison on jaw closure.
            Require(target.Hp == before - 3*(9+10) - 8*13 && target.PoisonStacks == 0 && target.Burn == 0, "DoT duration");
        }

        static void Dive()
        {
            foreach (string exit in new[] { "land", "quiet", "jump", "wait" })
            {
                var t = At(exit == "land" ? 4 : 7.5f);
                var rat = new RatCombat(t);
                Tick(rat, cast:Skill.Dive);
                Tick(rat, 13);
                Require(rat.Height > 2 && rat.Invincible, "plunge");
                Tick(rat, 14);
                Require(Near(rat.Position.y, 4), "landing distance");
                if (exit == "land")
                {
                    Require(t.Bury == 1 && rat.Dig == 0 && rat.LastDamage == 101, "direct bury");
                    Tick(rat, attack:true);
                    Require(rat.LastDamage == 67, "bait bonus");
                    Tick(rat, 60);
                    Require(t.Bury == 0, "bury release");
                    continue;
                }
                Require(rat.Dig == 2, "tunnel");
                if (exit == "wait") Tick(rat, 120);
                else Tick(rat, cast:exit == "quiet" ? Skill.Dive : Skill.None, jump:exit == "jump");
                Require(!rat.Invincible && rat.Dig == 0 && rat.E > 0 && rat.E < 10, "exit " + exit);
                if (exit == "quiet") Require(t.Bait == 0 && t.Hp == 1670, "quiet exit");
                else Require(t.Air > 0 && t.Bait > 0 && rat.LastDamage == (exit == "jump" ? 163 : 122), "eruption");
            }
        }

        static void Rush()
        {
            foreach (float x in new[] { 0f, 1.88f, 2.75f })
            {
                var near = At(7, x);
                var far = At(10, x);
                var rat = new RatCombat(far, near) { Q = 5, E = 6, Boundary = 50 };
                Tick(rat, cast:Skill.Rush);
                Tick(rat, 119, walk:true);
                Require(rat.Position.y == 0 && !rat.Lit, "channel immobilization");
                Tick(rat);
                Require(rat.N.Rush == 10 && rat.Q == 0 && rat.E == 0, "Rush refresh");
                Tick(rat, cast:Skill.Dive);
                Tick(rat, 27);
                Require(rat.Hyper && rat.Dig > 0, "hyperburrow");
                Tick(rat, 3);
                float radius = 1.25f + near.Radius;
                if (x > radius)
                {
                    Require(rat.Dig > 0 && Near(rat.Position.y, 12) && rat.Hits == 0, "near miss");
                    continue;
                }
                Require(Near(rat.Position.y, 7 - Mathf.Sqrt(radius*radius - x*x)), "first contact");
                Require(near.Air > 0 && far.Air > 0 && rat.Jump > 0 && near.PoisonStacks == 2 && rat.LastDamage == 222, "area launch");
            }
        }
    }
}
