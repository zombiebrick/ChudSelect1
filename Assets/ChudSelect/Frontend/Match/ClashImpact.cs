using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace ChudSelect.Frontend
{
    // Scrubbable particles. Their trajectories run on the shared shot clock, even
    // when the host skips several rendered frames or a guest joins mid-contact.
    internal sealed class ClashImpact : System.IDisposable
    {
        const float Contact=.14f, Release=.77f, Duration=SharedBattle.ClashDuration/60f;
        // Alternating pressure then breakaway, aligned with clash_mix.py.
        static readonly float[] Scrapes={.31f,.49f,.66f,Release};
        readonly Vector3[] sources=new Vector3[Scrapes.Length];
        readonly GameObject root;
        readonly AudioSource voice;
        readonly AudioClip[] mix;
        readonly Light flash;
        readonly Material paint;
        readonly ParticleSystem sparks,embers;
        readonly ParticleSystem.Particle[] buffer=new ParticleSystem.Particle[96];
        readonly Color gold=new Color(1,.55f,.12f), white=new Color(1,.94f,.74f),
            blue=new Color(.31f,.78f,1);
        float previous=-1;
        Vector3 origin;
        int count;

        public ClashImpact(Transform parent,int layer)
        {
            root=new GameObject("Guard • impact"){layer=layer};
            root.transform.SetParent(parent,false);
            voice=root.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            voice.spatialBlend=0;
            voice.dopplerLevel=0;
            voice.priority=48;
            voice.volume=.83f;
            mix=new[]{Resources.Load<AudioClip>("Clash/Teeth"),Resources.Load<AudioClip>("Clash/Swing"),
                Resources.Load<AudioClip>("Clash/Anvil"),Resources.Load<AudioClip>("Clash/WardTeeth"),
                Resources.Load<AudioClip>("Clash/WardSwing"),Resources.Load<AudioClip>("Clash/WardAnvil")};
            flash=root.AddComponent<Light>();
            flash.type=LightType.Point;
            flash.range=3.2f;
            flash.shadows=LightShadows.None;
            flash.cullingMask=1<<layer;
            flash.enabled=false;
            paint=CombatArt.Paint(Motif.Diamond);
            paint.color=new Color(2.15f,2.15f,2.15f,1);
            sparks=Create("Guard • steel sparks",true);
            embers=Create("Guard • cooling chips",false);
        }

        ParticleSystem Create(string name,bool streak)
        {
            var go=new GameObject(name){layer=root.layer};
            go.transform.SetParent(root.transform,false);
            var system=go.AddComponent<ParticleSystem>();
            system.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=system.main;
            main.playOnAwake=false;
            main.maxParticles=buffer.Length;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.simulationSpeed=0;
            var emission=system.emission;emission.enabled=false;
            var shape=system.shape;shape.enabled=false;
            var renderer=go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=paint;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            if(streak)
            {
                renderer.renderMode=ParticleSystemRenderMode.Stretch;
                renderer.velocityScale=.044f;
                renderer.lengthScale=1.7f;
            }
            system.Play(false);
            return system;
        }

        void Chip(Vector3 pos,Vector3 velocity,float width,Color color,float alpha,float turn=0)
        {
            color.a=Clamp01(alpha);
            buffer[count++]=new ParticleSystem.Particle{position=pos,velocity=velocity,
                startSize=width,startColor=color,rotation=turn,startLifetime=1,remainingLifetime=1};
        }

        public void Sample(float t,Vector3 point,Vector3 axis,bool bite,bool heavy,bool sword,Vector3 eye)
        {
            if(t<previous-.1f)Reset();
            if(previous<0)
            {
                voice.clip=mix[(sword?0:3)+(bite?0:heavy?2:1)];
                if(voice.clip && t<.94f)
                {
                    voice.time=Min(t*Duration,voice.clip.length-.01f);
                    voice.Play();
                }
            }
            var up=Vector3.up;
            var side=Vector3.Cross(up,axis).normalized;
            var hot=sword?(bite?gold:blue):new Color(.18f,1,.78f);
            var cooling=sword?gold:new Color(.57f,.34f,1);
            float age=(t-Contact)*Duration;
            if(previous<Contact && t>=Contact)origin=point;

            float draw=SmoothStep(0,1,t/Contact);
            float power=heavy?1.2f:1;
            // Keep the scrape rooted on the contact. Draw the bloom at the
            // near edge of the shaft so its centre isn't buried inside metal.
            var glint=point+(eye-point).normalized*.24f;
            root.transform.position=glint+up*.15f;
            flash.color=Color.Lerp(hot,white,age<0?.1f:Exp(-9*age));
            flash.intensity=power*(age<0?draw*.36f:3.2f*Exp(-13*age)+.42f*Exp(-3*age));
            count=0;
            // Freeze each source at its own contact so flying sparks stay in world
            // space as the two weapons part. The last scrape kicks back at the attacker.
            for(int j=0;j<Scrapes.Length;j++)
            {
                float start=Scrapes[j];
                if(t<start)break;
                bool breaking=start==Release;
                float sign=j%2==0?-1:1;
                if(previous<start)sources[j]=point;
                float elapsed=(t-start)*Duration;
                if(elapsed>.39f)continue;
                float charge=breaking?1.7f:.79f;
                flash.intensity+=power*charge*Exp(-14*elapsed);
                for(int i=0;i<(breaking?26:16);i++)
                {
                    float dt=elapsed-.007f*(i%11);
                    float life=.15f+.14f*Repeat(.72f*i,1);
                    if(dt<0 || dt>=life)continue;
                    float a=i*2.4f+j;
                    var v=axis*(sign*(.55f+1.17f*Repeat(i*.39f,1)))+
                        up*((breaking?3.1f:2.2f)*Sin(a)+.65f)+side*(.61f*Cos(a));
                    v*=1.65f;
                    var pos=sources[j]+v*dt*power-up*(5*dt*dt);
                    Chip(pos,v*power-up*(10*dt),.046f+.011f*(i%3),i%4==0?white:hot,1-dt/life);
                }
            }
            previous=t;
            flash.enabled=flash.intensity>.02f;
            // Glints converge, then ricochet predominantly above and below the
            // contact line, leaving the eyes and weapon silhouettes readable.
            if(age<0 && draw>0)
            {
                for(int i=0;i<12;i++)
                {
                    float a=i*2.4f;
                    var ray=axis*Cos(a)+up*Sin(a);
                    Chip(point+ray*(1-draw)*(.55f+.08f*i),-ray*2,.022f,hot,draw*.8f);
                }
            }
            if(age>=0 && age<.74f)
            {
                for(int i=0;i<(heavy?74:56);i++)
                {
                    float a=i*2.39996f;
                    float speed=2.7f+4.7f*Repeat(.41421f*i,1);
                    float life=.21f+.32f*Repeat(.73205f*i,1);
                    float dt=age-(i%4==0?.16f:0);
                    if(dt<0 || dt>=life)continue;
                    var ray=axis*(.75f*Cos(a))+up*Sin(a)+side*(.23f*Sin(9*a));
                    var v=ray*(speed*power);
                    float drag=Exp(-4*dt);
                    var pos=origin+v*((1-drag)*.25f)-up*(2*dt*dt);
                    Chip(pos,v*drag-4*up*dt,.024f+.009f*(i%4),i%3==0?white:hot,1-dt/life);
                }
            }
            sparks.SetParticles(buffer,count);
            count=0;
            if(age>=0)
            {
                float pulse=Exp(-14*age);
                if(t<Release)
                {
                    float pressure=.5f+.24f*Sin(age*38)+.22f*Sin(age*109);
                    Chip(glint,Vector3.zero,.15f+.12f*pressure,white,.95f);
                    Chip(glint,Vector3.zero,.39f+.19f*pressure,hot,.58f);
                }
                if(age<.22f)Chip(origin,Vector3.zero,.42f*pulse+.08f,white,pulse);
                for(int i=0;i<62;i++)
                {
                    float dt=age-.011f*(i%34);
                    float life=.26f+.40f*Repeat(i*.347f,1);
                    if(dt<0 || dt>=life)continue;
                    float a=i*2.4f;
                    var v=axis*Cos(a)*1.6f+up*(1.3f+Sin(a)*2.4f)+side*(.5f*Cos(3*a));
                    var pos=origin+v*dt-up*(4.4f*dt*dt);
                    Chip(pos,Vector3.zero,.021f+.009f*(i%4),Color.Lerp(hot,cooling,dt/life),
                        1-dt/life,dt*570+i*31);
                }
            }
            if(!sword && age>=0)
            {
                // A ripple runs out across the ward, then inward when
                // pressure breaks. Keep their centers open over the contact.
                float wave=t>=Release?(t-Release)*Duration:age;
                if(wave<.30f)
                {
                    float u=wave/.30f;
                    float radius=.12f+.67f*(t>=Release?1-u:1-(1-u)*(1-u));
                    for(int i=0;i<28;i++)
                    {
                        float angle=2*PI*i/28+u*.38f;
                        var center=t>=Release?sources[3]:point;
                        var at=center+(up*Sin(angle)+(side*.87f-axis*.49f)*Cos(angle))*radius;
                        Chip(at,Vector3.zero,.047f,i%2==0?cooling:hot,1-u,i*13);
                    }
                }
            }
            embers.SetParticles(buffer,count);
        }

        public void Reset()
        {
            if(previous<0)return;
            previous=-1;
            voice.Stop();
            flash.enabled=false;
            sparks.Clear();
            embers.Clear();
        }

        public void Dispose()
        {
            if(root)Object.Destroy(root);
            Object.Destroy(paint);
        }
    }
}
