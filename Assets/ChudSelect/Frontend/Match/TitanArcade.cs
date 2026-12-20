using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    sealed partial class TitanCourt
    {
        sealed partial class Ruin
        {
            // Abbey/abbey.py. Rear nave only. The walkable chapel caps,
            // stairs and central facade stay bound to simulation RuinTick.
            bool arcade,localBreak;
            int inspected,localTick,breakDelay,facadeTick;
            float left,right,row;
            Vector3 impulse;

            void BindArcade(string name)
            {
                if(stage!=3 || !name.StartsWith("Fracture_Nave"))return;
                // All upper pieces share the column's footprint. An arch
                // spans both supports and falls if either one is torn out.
                const float pitch=5.65f;
                bool arch=name.StartsWith("Fracture_NaveArch");
                float span=arch?pitch:0;
                float bay=Round((Abs(start.x)-8-span*.5f)/pitch);
                left=Sign(start.x)*(8+bay*pitch);
                right=left+Sign(start.x)*span;
                row=Round(start.z);
                breakDelay=arch?6:name.EndsWith("_top")?4:0;
                arcade=true;
            }

            int ArcadeImpact(SharedBattle game,int hit)
            {
                // Guest snapshots saturate the age of a fallen facade.
                // Retain its first tick so later hits cannot restart it.
                if(hit!=0 && facadeTick==0)facadeTick=hit;
                while(localTick==0 && inspected<game.Scars.Count)
                {
                    var scar=game.Scars[inspected++];
                    float dx=Clamp(scar.X,Min(left,right),Max(left,right))-scar.X;
                    float dz=row-scar.Z,r=scar.Radius+1;
                    if(dx*dx+dz*dz>r*r)continue;
                    localTick=scar.Tick;
                    impulse=new Vector3(start.x-scar.X,0,dz).normalized*Min(4,scar.Radius*.65f);
                }
                localBreak=localTick!=0 && (facadeTick==0 || localTick<=facadeTick);
                return localBreak?localTick:facadeTick;
            }
        }
    }
}
