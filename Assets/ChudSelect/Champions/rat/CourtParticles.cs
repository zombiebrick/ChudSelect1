using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    // Local presentation only. Emit in world space so neither the camera nor a turn
    // drags the motes along, and keep the visual random stream out of combat.
    internal sealed class CourtParticles
    {
        const int Leaves=0, Sparks=1, Flies=2;
        readonly ParticleSystem[] systems=new ParticleSystem[3];
        readonly Material[] materials=new Material[3];
        readonly Vector3[] lamps=new Vector3[8];
        readonly System.Random rng=new System.Random(17917);
        readonly bool full;
        readonly float density;
        RatCombat previousKit;
        float leafCredit, sparkCredit, flyCredit;
        int lamp;

        public CourtParticles(Transform owner, Transform firstLamp)
        {
            var shader=Resources.Load<Shader>("DanielHarbour/Motes");
            if(!shader || !shader.isSupported)
            {
                Debug.LogWarning("Court particle shader unavailable. Skipping ambient effects.");
                return;
            }
            full=SystemInfo.graphicsShaderLevel>=45 && SystemInfo.graphicsMemorySize>=3072;
            density=full?1f:.55f;
            Vector3 anchor=firstLamp?firstLamp.position:new Vector3(21.30f,1.91f,5.21f);
            for(int i=0;i<8;i++) lamps[i]=Quaternion.Euler(0,45*i,0)*anchor;
            Create(owner,shader,Leaves,"Falling maple leaves",124,.47f);
            Create(owner,shader,Sparks,"Lantern updraft",88,.16f);
            Create(owner,shader,Flies,"Meadow fireflies",62,.41f);
        }

        void Create(Transform owner,Shader shader,int id,string label,int capacity,float gust)
        {
            var go=new GameObject(label);
            go.transform.SetParent(owner,false);
            var ps=systems[id]=go.AddComponent<ParticleSystem>();
            ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.useAutoRandomSeed=false;
            ps.randomSeed=(uint)(391+id);
            var main=ps.main;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=CeilToInt(capacity*density);
            main.playOnAwake=false;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            var emission=ps.emission; emission.enabled=false;
            var shape=ps.shape; shape.enabled=false;
            var noise=ps.noise;
            noise.enabled=true;
            noise.quality=ParticleSystemNoiseQuality.Medium;
            noise.frequency=id==Flies?.54f:1.12f;
            noise.strength=gust;
            noise.damping=false;
            noise.scrollSpeed=.27f;
            noise.octaveCount=1;
            var fade=ps.colorOverLifetime;
            fade.enabled=true;
            var curve=new Gradient();
            curve.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.11f),
                    new GradientAlphaKey(1,id==Flies?.68f:.78f),new GradientAlphaKey(0,1)});
            fade.color=new ParticleSystem.MinMaxGradient(curve);
            var render=go.GetComponent<ParticleSystemRenderer>();
            render.shadowCastingMode=ShadowCastingMode.Off;
            render.receiveShadows=false;
            render.renderMode=ParticleSystemRenderMode.Billboard;
            render.maxParticleSize=.065f;
            render.sortMode=id==Leaves?ParticleSystemSortMode.Distance:ParticleSystemSortMode.None;
            var material=materials[id]=new Material(shader){name=label};
            material.SetFloat("_Family",id);
            CombatArt.Bind(material);
            render.sharedMaterial=material;
            ps.Play(false);
        }

        float Range(float lo,float hi)=>Lerp(lo,hi,(float)rng.NextDouble());
        Vector3 Radial()=>Quaternion.Euler(0,Range(0,360),0)*Vector3.forward;

        void Emit(int id,Vector3 pos,Vector3 velocity,float size,float life)
        {
            // Green also gives each mote a stable phase without extra vertex streams.
            var color=id==Leaves?Color.Lerp(new Color(.35f,.046f,.009f),new Color(.98f,.49f,.066f),Range(0,1)):
                id==Sparks?new Color(1,Range(.22f,.63f),.06f):new Color(1,Range(.71f,.99f),.38f);
            var particle=new ParticleSystem.EmitParams {
                position=pos, velocity=velocity, startSize=size, startLifetime=life,
                rotation=Range(-180,180), angularVelocity=id==Leaves?Range(-138,138):0,
                startColor=color
            };
            systems[id].Emit(particle,1);
        }

        void Fall(bool seed)
        {
            var dir=Radial();
            var pos=dir*Range(12,22)+Vector3.up*(seed?Range(.7f,6):Range(4.6f,8));
            var air=new Vector3(1.08f+.44f*Sin(Time.time*2.51f),0,.29f);
            var speed=Range(.76f,1.28f);
            Emit(Leaves,pos,air-dir*Range(.82f,1.92f)-Vector3.up*speed,Range(.105f,.23f),pos.y/speed);
        }

        void Spark()
        {
            // Advance by an odd number to distribute successive embers across the court.
            lamp=(lamp+3)%8;
            var dir=Radial();
            Emit(Sparks,lamps[lamp]+dir*.27f+Vector3.up*.33f,dir*.18f+
                new Vector3(.24f,Range(.46f,1.36f),0),Range(.045f,.159f),Range(.78f,2));
        }

        void Fly()
        {
            var pos=Radial()*Range(6,20.5f)+Vector3.up*Range(.48f,2.3f);
            Emit(Flies,pos,Radial()*Range(.12f,.42f),Range(.116f,.28f),Range(3,6.1f));
        }

        public void Sample(TrainingPlayer player)
        {
            if(!systems[0] || player.Kit==null) return;
            var kit=player.Kit;
            if(kit!=previousKit)
            {
                previousKit=kit;
                leafCredit=sparkCredit=flyCredit=0;
                foreach(var ps in systems) ps.Clear(false);
                for(int i=0;i<(full?24:13);i++){ Fall(true); Fly(); Spark(); }
            }
            float dt=Min(Time.deltaTime,.08f)*density;
            leafCredit+=dt*9;
            sparkCredit+=dt*31;
            flyCredit+=dt*8;
            while(leafCredit>=1){ Fall(false); leafCredit--; }
            while(sparkCredit>=1){ Spark(); sparkCredit--; }
            while(flyCredit>=1){ Fly(); flyCredit--; }

        }

        public void Dispose()
        {
            foreach(var ps in systems) if(ps) Object.Destroy(ps.gameObject);
            foreach(var mat in materials) if(mat) Object.Destroy(mat);
        }
    }
}
