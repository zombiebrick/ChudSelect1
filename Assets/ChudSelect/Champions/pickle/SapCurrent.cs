using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    internal sealed partial class BriarEffects
    {
        // One dynamic buffer for the blade, the loose streamers and the soil
        // strokes. stride is the number of vertices between adjacent cross-sections.
        void StrokePair(Vector3 center,Vector3 half,Color tint,float age,int kind,bool first,int stride=2)
        {
            int v=verts.Count;
            verts.Add(center-half);verts.Add(center+half);
            colors.Add(tint);colors.Add(tint);
            mapping.Add(new Vector3(age,0,kind));mapping.Add(new Vector3(age,1,kind));
            if(first)return;
            indices.Add(v-stride);indices.Add(v);indices.Add(v+1);
            indices.Add(v-stride);indices.Add(v+1);indices.Add(v-stride+1);
        }

        // Two asymmetrical coils wind into the raised blade. The phase keeps
        // advancing while the combat clock holds at the release pose.
        void BindWind(PickleCombat k)
        {
            var grip=owner.SwordGrip;
            var axis=owner.BladeTip-grip;
            var cross=Vector3.Cross(owner.transform.right,axis).normalized;
            var right=Vector3.Cross(axis,cross).normalized;
            float power=Clamp01(k.ChargeAge/22f);
            for(int strand=0;strand<2;strand++)
            for(int i=0;i<=36;i++)
            {
                float u=i/36f;
                float phase=u*8.46f+strand*PI-(k.Tick%180)*PI/30;
                var radial=right*Cos(phase)+cross*Sin(phase);
                var tint=strand==0?new Color(.33f,2.32f,.86f):new Color(3,1.56f,.32f);
                tint.a=(.18f+.69f*power)*Sin(PI*u);
                var at=grip+axis*(.28f+.75f*u)+radial*(.25f+.48f*Sin(PI*u)*(1-.27f*power));
                StrokePair(at,radial*(.018f+.068f*Sin(PI*u)),tint,u,10,i==0);
            }
        }

        // Bent, tapering impact blades follow the same six expanding fronts as
        // empowered Upheaval. No independent collision or delayed gameplay.
        void BreakWind(Bloom hit)
        {
            var forward=new Vector3(hit.cue.Forward.X,0,hit.cue.Forward.Y);
            var right=Vector3.Cross(Vector3.up,forward);
            var foot=owner.World(hit.cue.Point,.09);
            bool slam=hit.stroke==4, wave=hit.stroke==6, rising=hit.stroke==5;
            int count=wave?6:1;
            for(int front=0;front<count;front++)
            {
                float t=(hit.age-front*4)/16f;
                if(t<0 || t>=1)continue;
                var focus=foot+forward*(wave?2+2*front:rising?2.4f:2.71f);
                float open=1-Pow(1-t,3);
                int streams=wave?4:slam?10:rising?6:3;
                for(int j=0;j<streams;j++)
                {
                    float sign=(j%2)*2-1;
                    float a=j*2.4f+hit.stroke;
                    var away=wave || rising?right*sign+forward*.44f:forward*Cos(a)+right*Sin(a);
                    float height=(wave?2.8f:rising?2.44f:slam?1.63f:.65f)*(.78f+.24f*Sin(a*3));
                    for(int i=0;i<=15;i++)
                    {
                        float u=i/15f;
                        float x=Lerp(t*.81f,Min(1,.27f+open),u);
                        float bend=.54f*Sin(PI*x)*sign;
                        var spot=focus+away*(.12f+x*(slam?2.45f:1.4f))+Vector3.up*
                            (height*Sin(x*2.18f)*(1-t*.63f))+Vector3.Cross(Vector3.up,away)*bend;
                        var tint=j%3==0?new Color(3.4f,1.4f,.22f):new Color(.23f,2.16f,.89f);
                        tint.a=(1-t)*(.34f+.58f*Sin(PI*u));
                        var cut=Vector3.up*(.28f+x)-away*(1-x);
                        StrokePair(spot,cut*((slam||wave?.23f:.13f)*Sin(PI*u)),tint,u,10,i==0);
                    }
                }
            }
        }
    }
}
