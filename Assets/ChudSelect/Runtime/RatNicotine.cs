using System;

namespace ChudSelect
{
    // combat.js stepHero, independent of the camera, animation and input device.
    public sealed class RatNicotine
    {
        public const float MaxHp = 1670f, LightDuration = 1.8f, IgniteAt = 1.32f, Window = .19f;
        public float Hp = MaxHp, Composure = 14, Breath = 1;
        public float C, R, Drag, Exhale, Nicotine, Rush, Channel, Cough, Misfire, Crash;
        public int Pack = 20, Lungs;
        public int Meter => (20 - Pack) % 5 * 20;
        public bool Withdrawal, Perfect, ShortRush, Sandbox;
        float drainClock;

        public void Respawn()
        {
            Hp = MaxHp;
            Breath = 1;
            Composure = 14;
            C = R = Drag = Exhale = Nicotine = Rush = Channel = Cough = Misfire = Crash = drainClock = 0;
            Withdrawal = Perfect = ShortRush = false;
        }

        public void Hurt(float damage)
        {
            Hp = Math.Max(0, Hp - Math.Max(0, damage) * (Channel > 0 ? .65f : 1f));
        }

        bool Locked => Hp <= 0 || Drag > 0 || Channel > 0 || Rush > 0;

        public void StartC()
        {
            if (Locked || C > 0) return;
            C = Sandbox ? 0 : 12;
            Drag = LightDuration;
            Misfire = Exhale = Nicotine = 0;
            Perfect = false;
        }

        public void StartR()
        {
            if (Locked || R > 0) return;
            R = Sandbox ? 0 : 80;
            Channel = 2;
            Misfire = Exhale = Nicotine = 0;
            Perfect = ShortRush = false;
        }

        // Absorb cumulative single-precision rounding at the end of long fixed-step timers.
        static float Tick(float timer, float dt) => timer <= dt + .0001f ? 0 : timer - dt;

        public bool Step(float dt, bool confirm, bool interrupted, bool sprinting, bool resting)
        {
            if (dt <= 0 || Hp <= 0) return false;
            C = Tick(C, dt);
            R = Tick(R, dt);
            if (Lungs > 0)
            {
                if (Cough > 0)
                {
                    Cough = Tick(Cough, dt);
                    if (Cough == 0) Breath = 1;
                }
                else if (!sprinting || Drag > 0 || Channel > 0)
                    Breath = Math.Min(1, Breath + dt * .29f);
                else
                {
                    Breath = Tick(Breath, dt * (1 + .12f * (Lungs - 1)) / 10);
                    if (Breath == 0) Cough = 1;
                }
            }

            if (!resting && Rush == 0 && Channel == 0)
            {
                Composure = Tick(Composure, dt);
                if (Composure == 0)
                {
                    Withdrawal = true;
                    drainClock += dt;
                    if (drainClock >= .999999f)
                    {
                        drainClock = 0;
                        Hp -= Math.Min(Math.Max(0, Hp - MaxHp * .15f), MaxHp * .015f);
                    }
                }
            }
            Crash = Tick(Crash, dt);
            Misfire = Tick(Misfire, dt);
            Nicotine = Tick(Nicotine, dt);
            Exhale = Tick(Exhale, dt);
            if (Rush > 0 && (Rush = Tick(Rush, dt)) == 0)
            {
                Composure = Math.Max(8, Composure);
                Crash = .74f;
                Nicotine = 0;
                ShortRush = false;
            }

            if (Drag > 0)
            {
                Drag = Tick(Drag, dt);
                if (!interrupted && !confirm && Drag > 0) return false;
                float error = Math.Abs(LightDuration - Drag - IgniteAt);
                Drag = 0;
                if (interrupted || !confirm || error > Window + .00001f)
                {
                    Misfire = .65f;
                    C = Sandbox ? 0 : 7;
                    return false;
                }
                Perfect = error <= Window * .395f + .00001f;
                Nicotine = Perfect ? 7 : 6;
                Exhale = 1;
                Withdrawal = false;
                drainClock = 0;
                Composure = 14;
                Hp = Math.Min(MaxHp, Hp + MaxHp * (Perfect ? .08f : .06f));
                if (--Pack == 0)
                {
                    Lungs++;
                    Pack = 20;
                    Breath = 1;
                }
                if (Meter != 0) return false;
                ShortRush = true;
                Rush = 5;
                return true;
            }

            if (Channel == 0) return false;
            if (interrupted)
            {
                Channel = 0;
                R = Sandbox ? 0 : 12;
                return false;
            }
            Channel = Tick(Channel, dt);
            if (Channel > 0) return false;
            Rush = 10;
            Withdrawal = false;
            drainClock = 0;
            Composure = 8;
            Hp = Math.Min(MaxHp, Hp + MaxHp * .28f);
            return true;
        }
    }
}
