using UnityEngine;
using static UnityEngine.Mathf;
namespace ChudSelect.Champions.Broccosloan
{
    internal sealed class Stillgrove
    {
        readonly Transform ward;
        readonly Material foliage,glint;
        readonly ParticleSystem pollen,leaves;
        readonly AudioSource tone;
        int previous;
        public Stillgrove(Transform root,BriarSpring spring)
        {
            ward=new GameObject("Stillgrove • rising pollen").transform;
            ward.SetParent(root,false);
            leaves=spring.WardLeaves();
            foliage=CombatArt.Paint(Motif.Leaf);
            if(leaves)leaves.GetComponent<ParticleSystemRenderer>().sharedMaterial=foliage;

            // Use the purchased sparkle texture on individual motes. No dome or shield billboard.
            var source=Resources.Load<GroveWardSource>("GroveShield");
            glint=new Material(Resources.Load<Shader>("GroveShieldLight"));
            if(source && source.glint)glint.SetTexture("_Map",source.glint);
            glint.SetColor("_Tint",new Color(3.6f,2.3f,.64f,.91f));
            pollen=ward.gameObject.AddComponent<ParticleSystem>();
            pollen.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=pollen.main;
            main.maxParticles=96;main.startSpeed=0;main.startLifetime=1.12f;main.playOnAwake=false;
            var emission=pollen.emission;emission.enabled=false;
            var shape=pollen.shape;shape.enabled=false;
            var size=pollen.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,0),new Keyframe(.24f,1),new Keyframe(1,0)));
            var r=pollen.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial=glint;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            tone=ward.gameObject.AddComponent<AudioSource>();
            tone.playOnAwake=false;tone.spatialBlend=.66f;tone.minDistance=6;
            tone.dopplerLevel=0;
            tone.clip=SloanMix.Clip("Grove");
        }
        public void Tick(PickleCombat k,Vector3 grip,Vector3 tip)
        {
            if(!k.Meditating)
            {
                if(previous>0)
                {
                    pollen.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                    if(leaves)leaves.Clear();

                }
                // Fade when damage or input interrupts a channel mid-breath.
                if(tone.isPlaying)
                {
                    tone.volume=Max(0,tone.volume-.12f);
                    if(tone.volume<=0)tone.Stop();
                }
                previous=0;
                return;
            }
            int age=PickleCombat.ChannelTicks-k.Grove;
            var clip=SloanMix.Clip("Grove");
            if(tone.clip!=clip){tone.Stop();tone.clip=clip;previous=0;}
            if(previous==0)
            {
                pollen.Play();
                if(tone.clip)
                {
                    tone.volume=.70f*SloanMix.Gain("Grove");
                    tone.time=Min(age/60f,tone.clip.length-.01f);
                    tone.Play();
                }
            }
            tone.volume=.70f*SloanMix.Gain("Grove");
            tone.pitch=SloanMix.Pitch("Grove");
            if(previous==k.Grove)return;
            // Match the local stream when a network snapshot spans multiple simulation ticks.
            int from=previous>k.Grove?Max(age-5,PickleCombat.ChannelTicks-previous+1):age;
            previous=k.Grove;
            for(int tick=from;tick<=age;tick++)Emit(tick,grip,tip);
        }
        void Emit(int age,Vector3 grip,Vector3 tip)
        {
            float fade=SmoothStep(0,1,(PickleCombat.ChannelTicks-age)/24f);
            float a=age*2.39996f;
            var blade=ward.InverseTransformPoint(Vector3.Lerp(grip,tip,Repeat(age*.618f,1)));
            pollen.Emit(new ParticleSystem.EmitParams {
                position=blade+new Vector3(.29f*Sin(a),0,.19f*Cos(a)),
                velocity=new Vector3(.4f*Sin(a),.4f+.58f*Abs(Cos(a)),.43f*Cos(a)),startSize=(.08f+.14f*Abs(Sin(a)))*fade},1);
            if(!leaves)return;
            int count=age%PickleCombat.PulseTicks==0?8:age%3==0?0:1;
            for(int j=0;j<count;j++)
            {
                float angle=a+j*PI*.2f;
                float r=1.53f+.38f*Sin(angle*2.7f);
                var start=new Vector3(r*Cos(angle),.12f+.37f*Abs(Sin(angle)),r*Sin(angle));
                leaves.Emit(new ParticleSystem.EmitParams {
                    position=start,velocity=Vector3.up*(2.47f+.62f*Sin(angle)),
                    rotation3D=new Vector3(21*Cos(angle),19*Sin(angle),angle*57),
                    startColor=j>0 || age%4==0?new Color32(255,185,60,255):
                        age%5==0?new Color32(188,222,98,255):new Color32(102,162,57,255),
                    startSize=fade*(.2f+.17f*Abs(Cos(angle)))},1);
                if(j>0)pollen.Emit(new ParticleSystem.EmitParams{position=start,velocity=Vector3.up*1.34f,startSize=.24f*fade},1);
            }
        }
        public void Dispose(){Object.Destroy(foliage);Object.Destroy(glint);}
    }
}
