using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    internal sealed partial class StoneCut
    {
        ParticleSystem sap;
        Material sapInk;
        void Shower(Cut c,int step=0)
        {
            if(!sap)
            {
                var go=new GameObject("Sloan • splinters of light"){layer=owner.gameObject.layer};
                go.transform.SetParent(owner.transform,false);
                sap=go.AddComponent<ParticleSystem>();
                sap.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=sap.main;
                main.playOnAwake=false;main.loop=false;main.maxParticles=144;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.gravityModifier=1.65f;
                var shape=sap.shape;shape.enabled=false;
                var emission=sap.emission;emission.enabled=false;
                var size=sap.sizeOverLifetime;size.enabled=true;
                size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(
                    new Keyframe(0,.36f),new Keyframe(.085f,1),new Keyframe(.48f,.63f),new Keyframe(1,0)));
                var r=sap.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial=sapInk=CombatArt.Paint(Motif.Sap);
                r.receiveShadows=false;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.maxParticleSize=.07f;
            }
            if(!sap.isPlaying)sap.Play();
            uint roll=c.seed+17u*(uint)step;
            float Next(){roll=unchecked(roll*1664525u+1013904223u);return (roll>>8)/16777216f;}
            bool slam=c.style==4,wave=c.style>=5;
            int count=step>0?9:slam?42:wave?16:14;
            var center=c.at+c.along*Min(c.furrow,step*1.5f);
            for(int i=0;i<count;i++)
            {
                float side=(i%2==0?1:-1)*(.22f+Next()*.78f);
                float lift=Next();
                float speed=wave?7.4f:slam?6.8f:4.2f;
                var p=new ParticleSystem.EmitParams{
                    position=center+c.across*(side*.39f)+Up*(.08f+Next()*.13f),
                    velocity=(c.across*(side*(1.07f-lift*.44f))+Up*(.42f+lift*.94f)+c.along*(Next()-.38f))*speed,
                    startLifetime=.29f+Next()*.48f,
                    startSize=(.08f+Next()*.24f)*(slam||wave?1.36f:.84f),
                    rotation=-side*(25+Next()*56),angularVelocity=side*(130+Next()*320),
                    startColor=i%3==0?new Color32(255,182,61,255):new Color32(94,255,171,240)
                };
                sap.Emit(p,1);
            }
        }
    }
}
