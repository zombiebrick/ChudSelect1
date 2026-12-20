using static UnityEngine.Mathf;

namespace ChudSelect
{
    // Presentation clock in seconds. A confirmed bite holds for three host ticks.
    // Simulation, input, camera orbit and the physics tail always use real time.
    static class DanielBeat
    {
        public const float Duration=.295f, Contact=.15f, Hold=.05f;

        public static float Age(RatCombat k)
        {
            // Stretch the jaw opening only. Preserve the authored four-tick snap
            // and the existing compression and recovery after contact.
            const float snap=4*RatCombat.Dt, drill=RatCombat.DrillBiteTicks*RatCombat.Dt;
            float sinceContact=RatCombat.BiteDuration-k.Attack;
            float t=sinceContact < -snap
                ?(Contact-snap)*Clamp01((sinceContact+drill)/(drill-snap))
                :Contact+sinceContact;
            if(k.BitePending>0 || k.ChompTarget<0 || k.Attack<=0) return t;
            return Lerp(Contact,Duration,InverseLerp(Contact+Hold,Duration,t));
        }

        public static float Compression(RatCombat k)
        {
            if(k.Attack<=0 || k.BitePending>0 || k.ChompTarget<0) return 0;
            return 1-SmoothStep(0,1,InverseLerp(Contact,.222f,Age(k)));
        }

        public static float Stretch(float t) =>
            SmoothStep(0,1,InverseLerp(.078f,.12f,t))*(1-SmoothStep(0,1,InverseLerp(.12f,Contact,t)));
    }
}
