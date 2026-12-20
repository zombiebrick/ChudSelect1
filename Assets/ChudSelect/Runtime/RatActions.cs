using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using System.Linq;

namespace ChudSelect
{
    sealed class RatActions
    {
        readonly PlayableGraph graph;
        readonly AnimationMixerPlayable mixer;
        readonly AnimationClipPlayable[] clips;
        readonly float[] weights;
        readonly SkinnedMeshRenderer skin;
        readonly RatGait gait;
#if UNITY_EDITOR
        public float LightWeight=>mixer.GetInputWeight((int)Pose.Light);
        public float InhaleWeight=>mixer.GetInputWeight((int)Pose.Inhale);
#endif
        public float Stride => gait.Cycle;
        readonly Transform[] bones;
        readonly Vector3[] bindPositions;
        readonly Quaternion[] bindRotations;
        readonly int blink, snarl, frazzle;
        float phase, idle, jumpRecovery;
        bool airborne;
        enum Pose { Idle, Scurry, BiteR, Lunge, BiteL, Light, Inhale, Emerge, Jump, Sweep }

        public RatActions(Animator model,AnimationClip[] source)
        {
            model.applyRootMotion=false;
            gait=new RatGait(model);
            skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
            bones=skin.bones;
            bindPositions=bones.Select(b=>b.localPosition).ToArray();
            bindRotations=bones.Select(b=>b.localRotation).ToArray();
            blink=skin.sharedMesh.GetBlendShapeIndex("Blink");
            snarl=skin.sharedMesh.GetBlendShapeIndex("Snarl");
            frazzle=skin.sharedMesh.GetBlendShapeIndex("Frazzled");
            var all=source.Concat(Resources.LoadAll<AnimationClip>("Motion")).ToArray();
            var names=System.Enum.GetNames(typeof(Pose));
            graph=PlayableGraph.Create("Daniel • layered motion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer=AnimationMixerPlayable.Create(graph,names.Length);
            AnimationPlayableOutput.Create(graph,"Body",model).SetSourcePlayable(mixer);
            clips=new AnimationClipPlayable[names.Length];
            weights=new float[names.Length];
            weights[0]=1;
            for(int i=0;i<names.Length;i++)
            {
                var clip=System.Array.Find(all,c=>c && c.name.EndsWith("RAT_"+names[i]));
                if(!clip) { Debug.LogError("Missing Daniel pose "+names[i]); continue; }
                clips[i]=AnimationClipPlayable.Create(graph,clip);
                clips[i].SetSpeed(0);
                graph.Connect(clips[i],0,mixer,i);
            }
            graph.Play();
        }

        void Set(Pose pose,float normalized)
        {
            var clip=clips[(int)pose];
            // The editor may invalidate the FBX sub-assets before OnDisable
            // while replacing Daniel during a live Blender export.
            if(!clip.IsValid()) return;
            var animation=clip.GetAnimationClip();
            if(animation) clip.SetTime(Mathf.Clamp01(normalized)*animation.length);
        }

        public void Sample(float dt,float run,RatCombat k)
        {
            var n=k.N;
            idle=Mathf.Repeat(idle+dt*.25f,1);
            phase=Mathf.Repeat(phase+dt*(13.22f+(k.Sprinting?3.33f:0))*(n.Rush>0?1.4f:1)/(2*Mathf.PI),1);
            Set(Pose.Idle,idle);
            Set(Pose.Scurry,phase);
            float bite=DanielBeat.Age(k)/DanielBeat.Duration;
            if(airborne && k.Jump==0) jumpRecovery=.105f;
            airborne=k.Jump>0;
            jumpRecovery=Mathf.Max(0,jumpRecovery-dt);
            Pose active=Pose.Idle;
            float time=0;
            if(n.Drag>0) { active=Pose.Light; time=1-n.Drag/1.8f; }
            else if(n.Channel>0) { active=Pose.Inhale; time=1-n.Channel/2; }
            else if(k.Plunge>0) { active=Pose.Jump; time=1-k.Plunge/.45f; }
            else if(k.Erupt>0) { active=Pose.Emerge; time=1-k.Erupt/.45f; }
            else if(k.Attack>0) { active=(Pose)((int)Pose.BiteR+k.Combo-1); time=bite; }
            else if(airborne || jumpRecovery>0)
            {
                active=Pose.Jump;
                time=airborne?.87f*(1-k.Jump/.72f):1-.13f*jumpRecovery/.105f;
            }
            if(active!=Pose.Idle) Set(active,time);
            // Keep the stride visible when moving while lighting or biting.
            bool biting=active==Pose.BiteL || active==Pose.BiteR || active==Pose.Lunge;
            float stride=active==Pose.Light?.45f*run:biting?run*Mathf.Lerp(.42f,.08f,Mathf.Sin(Mathf.PI*time)):0;
            float blend=1-Mathf.Exp(-dt*(active==Pose.Idle?18:42));
            for(int i=0;i<clips.Length;i++)
            {
                float target=active==Pose.Idle ? (i==0?1-run:i==1?run:0) : i==(int)active?1-stride:i==1?stride:0;
                weights[i]=Mathf.Lerp(weights[i],target,blend);
                mixer.SetInputWeight(i,weights[i]);
            }
            // Constant channels can be stripped at import. Never carry last frame's
            // procedural offsets into the incoming animation pose.
            for(int i=0;i<bones.Length;i++)
            {
                bones[i].localPosition=bindPositions[i];
                bones[i].localRotation=bindRotations[i];
            }
            graph.Evaluate(0);
            gait.Apply(dt,k,run);
            if(blink>=0) skin.SetBlendShapeWeight(blink,95*Mathf.Clamp01(1-Mathf.Abs(idle-.72f)*48));
            if(snarl>=0)
            {
                float age=DanielBeat.Age(k);
                float curl=Mathf.SmoothStep(0,1,age/.085f)*
                    (1-Mathf.SmoothStep(0,1,(age-.119f)/.049f));
                skin.SetBlendShapeWeight(snarl,biting?100*curl:0);
            }
            if(frazzle>=0) skin.SetBlendShapeWeight(frazzle,96*Mathf.Clamp01(n.Rush*3));
        }
        public void Dispose() { if(graph.IsValid()) graph.Destroy(); }
    }
}
