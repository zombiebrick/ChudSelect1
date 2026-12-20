using System;

namespace ChudSelect
{
    public static class NicotineChecks
    {
        const float Dt = 1f / 60;

        static void Require(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException("Daniel mechanics failed — " + name);
        }

        static void Wait(RatNicotine rat, int ticks, bool sprint = false)
        {
            while (ticks-- > 0)
                Require(!rat.Step(Dt, false, false, sprint, false), "unexpected Rush activation");
        }

        static bool Light(RatNicotine rat, int tick)
        {
            rat.StartC();
            Require(rat.Drag > 0, "light started");
            Wait(rat, tick - 1);
            return rat.Step(Dt, true, false, false, false);
        }

        public static void Check()
        {
            foreach (int tick in new[] { 21, 71, 79, 86, 102 })
            {
                var test = new RatNicotine { Hp = 600 };
                Require(!Light(test, tick), "first light cannot trigger Rush");
                bool success = tick >= 71 && tick <= 86;
                Require(test.Nicotine == (tick == 79 ? 7 : success ? 6 : 0), "timing " + tick);
                Require(test.Pack == (success ? 19 : 20) && test.Perfect == (tick == 79), "pack");
                Require(success ? test.Hp > 700 : test.Hp == 600 && test.C == 7, "light heal");
            }

            var rat = new RatNicotine();
            rat.StartC();
            Wait(rat, 108);
            Require(rat.Misfire > 0 && rat.C == 7 && rat.Pack == 20, "timeout");
            rat.StartR();
            rat.Hurt(100);
            Require(rat.Hp == 1605, "channel reduction");
            Require(!rat.Step(Dt, false, true, false, false) && rat.R == 12, "interrupted R");
            rat.Respawn();
            rat.StartC();
            Wait(rat, 78);
            Require(!rat.Step(Dt, true, true, false, false) && rat.C == 7, "interrupted C");

            rat.Respawn();
            Wait(rat, 839);
            Require(!rat.Withdrawal, "early withdrawal");
            Wait(rat, 61);
            Require(rat.Withdrawal && Math.Abs(rat.Hp - 1670 * .985f) < .01f, "withdrawal");
            Wait(rat, 3600);
            Require(Math.Abs(rat.Hp - 250.5f) < .01f, "floor");
            rat.Hp = 80;
            Wait(rat, 120);
            Require(rat.Hp == 80, "below floor");
            Light(rat, 79);
            Require(!rat.Withdrawal && rat.Hp > 210, "reset");
            Wait(rat, 841);
            Require(rat.Withdrawal, "withdrawal returns");
            rat.StartR();
            Wait(rat, 119);
            float before = rat.Hp;
            Require(rat.Step(Dt, false, false, false, false) && rat.Rush == 10, "full Rush");
            Require(!rat.Withdrawal && rat.Pack == 19 && Math.Abs(rat.Hp - before - 467.6f) < .01f, "R heal");
            Wait(rat, 600);
            Require(rat.Rush == 0 && rat.Composure >= 8 && rat.Crash > 0, "crash");
            Wait(rat, 4080);
            Require(rat.R == 0, "R cooldown");

            rat = new RatNicotine { Sandbox = true };
            for (int i = 1; i <= 40; i++)
            {
                Require(Light(rat, 79) == (i % 5 == 0), "fifth light");
                Require(rat.Pack == 20 - i % 20 && rat.Meter == i % 5 * 20 && rat.Lungs == i / 20, "pack rollover");
                if (i % 5 != 0) continue;
                Require(rat.ShortRush && rat.Rush == 5, "short Rush");
                rat.StartC();
                rat.StartR();
                Require(rat.Drag == 0 && rat.Channel == 0, "Rush lock");
                Wait(rat, 301);
            }
            rat.Respawn();
            Require(rat.Lungs == 2, "persistent lungs");
            Wait(rat, 544, true);
            Require(rat.Cough > 0, "cough");
            Wait(rat, 61);
            Require(rat.Cough == 0 && rat.Breath == 1, "breath recovery");
        }
    }
}
