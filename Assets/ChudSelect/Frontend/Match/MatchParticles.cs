using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // All heroes share three bounded, world-space emitters. Only accepted casts
    // and host damage events emit. No continuous spawners or per-hit objects.
    sealed class MatchParticles
    {
        readonly Transform root;
        readonly Material paint;
        readonly ParticleSystem streaks,shards,motes;
        static readonly Vector3 Up=Vector3.up;
        static readonly Color Sap=new Color(.59f,1,.33f), Honey=new Color(1,.63f,.14f);
        static readonly Color Cream=new Color(1,.96f,.72f), Ice=new Color(.42f,.94f,1);
        static readonly Color Rose=new Color(1,.38f,.68f), Ember=new Color(1,.26f,.045f);
        static readonly Color Amethyst=new Color(.7f,.43f,1), Ash=new Color(.34f,.18f,.085f);

        public MatchParticles(Transform parent,Material stroke)
        {
            root=new GameObject("Match particles").transform;
            root.SetParent(parent,false);
            root.gameObject.layer=parent.gameObject.layer;
            paint=CombatArt.Paint(Motif.Diamond);
            streaks=Create("Strike lines",240,0,true);
            shards=Create("Ballistic chips",320,1.85f,false);
            motes=Create("Floating flecks",192,.21f,false);
        }

        ParticleSystem Create(string label,int limit,float gravity,bool stretch)
        {
            var go=new GameObject(label){layer=root.gameObject.layer};
            go.transform.SetParent(root,false);
            var system=go.AddComponent<ParticleSystem>();
            system.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=system.main;
            main.playOnAwake=false;main.maxParticles=limit;main.startSpeed=0;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.gravityModifier=gravity;main.useUnscaledTime=true;
            var shape=system.shape;shape.enabled=false;
            var emission=system.emission;emission.enabled=false;
            var size=system.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(
                new Keyframe(0,.86f),new Keyframe(.14f,1),new Keyframe(.58f,.64f),new Keyframe(1,0)));
            var view=go.GetComponent<ParticleSystemRenderer>();
            view.sharedMaterial=paint;view.receiveShadows=false;
            view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            if(stretch)
            {
                view.renderMode=ParticleSystemRenderMode.Stretch;
                view.velocityScale=.057f;view.lengthScale=1.8f;
            }
            else
            {
                var spin=system.rotationOverLifetime;spin.enabled=true;
                spin.z=gravity>1?10:3;
            }
            system.Play(false);
            return system;
        }

        static Vector3 Ray(float a)=>new Vector3(Cos(a),0,Sin(a));
        static void Emit(ParticleSystem ps,Vector3 p,Vector3 v,float size,float life,Color tint)
        {
            ps.Emit(new ParticleSystem.EmitParams{
                position=p,velocity=v,startColor=tint,startSize=size,startLifetime=life
            },1);
        }

        // The front tears straight up through the blade path. Heavier chips
        // fall back through the rising leaf fragments after the bright snap.
        public void Upheaval(Vector3 feet,Vector3 axis)
        {
            var side=Vector3.Cross(Up,axis);
            for(int i=0;i<38;i++)
            {
                float u=Repeat(i*.618034f,1),v=Sin(i*15.73f);
                var at=feet+axis*(.65f+3.25f*u)+side*(v*(.48f+.64f*u));
                var away=side*v*2.7f+axis*(1+u*1.8f);
                if(i%2==0)Emit(streaks,at,Up*(10+8*u)+away*.66f,.12f+.08f*u,.16f+.085f*u,i%4==0?Cream:Honey);
                Emit(shards,at,Up*(4.3f+4.7f*u)+away,.16f+.29f*u,.47f+.31f*u,i%3==0?Honey:Ash);
                if(i%3==0)Emit(motes,at+Up*.44f,Up*(2+u*3)+away*.64f,.18f,.78f,Sap);
            }
        }

        void Ring(Vector3 at,float radius,Color a,Color b,bool inward,bool ultimate)
        {
            int count=ultimate?32:18;
            for(int i=0;i<count;i++)
            {
                var ray=Ray(i*PI*2/count);
                float k=Repeat(.618034f*i,1);
                var p=at+ray*radius;
                var v=ray*(inward?-radius*2.35f:2+3*k)+Up*(.47f+2*k);
                Emit(streaks,p,v,.09f+.05f*k,.19f+.18f*k,i%2==0?a:b);
                if(i%2==0)Emit(motes,p,v*.55f+Up*1.6f,.19f,.59f+.2f*k,b);
            }
        }

        public void Cast(string hero,int slot,Vector3 feet,Vector3 forward)
        {
            Color a,b;
            switch(hero)
            {
                case "rat":a=Honey;b=Sap;break;
                case "burger":a=Ember;b=Honey;break;
                case "crab":a=Ice;b=Rose;break;
                case "kaiser":a=Amethyst;b=Ember;break;
                case "pickle":
                    // Sloan's attacks already have an authored blade wake.
                    if(slot!=4)return;
                    a=Sap;b=Honey;break;
                default:return;
            }
            if(slot==4){Ring(feet+.3f*Up,.85f,a,b,false,true);return;}
            if(slot==3 || slot==2 && hero=="kaiser")
            {
                bool pull=hero=="kaiser" && slot==3;
                Ring(feet+Up*.94f,pull?3.2f:.86f,a,b,pull,false);
                return;
            }
            if(slot==2 && hero=="crab"){Ring(feet+Up,2.9f,Ice,Rose,true,false);return;}
            if(slot==2 || slot==1 && hero=="kaiser")
            {
                Ring(feet+Up*.15f,.46f,a,b,false,false);
                return;
            }
            // Fan from the muzzle for ranged attacks, rake sideways for melee.
            var side=Vector3.Cross(Up,forward);
            bool ranged=hero=="burger" || hero=="crab";
            int count=slot==5?5:13;
            for(int i=0;i<count;i++)
            {
                float k=2f*i/(count-1)-1;
                var p=feet+forward*1.05f+Up*1.28f+side*(ranged?.14f:.77f)*k;
                var v=ranged?forward*8+side*k*(slot==5?1.6f:5):side*4.2f+forward*(3-Abs(k));
                Emit(streaks,p,v+Up*Sin(7*i),.072f,.13f+.05f*Cos(i*7),i%2==0?a:b);
            }
        }

        public void Hit(BriarImpact style,Vector3 at,bool heavy)
        {
            Color core,edge;
            switch(style)
            {
                case BriarImpact.Rat:core=Cream;edge=Honey;break;
                case BriarImpact.Burger:core=Honey;edge=Ember;break;
                case BriarImpact.Crab:core=Ice;edge=Rose;break;
                case BriarImpact.Kaiser:core=Ember;edge=Amethyst;break;
                case BriarImpact.Cut:core=Honey;edge=Ash;break;
                case BriarImpact.Canopy:core=Sap;edge=Cream;break;
                default:core=Honey;edge=Sap;break;
            }
            bool launch=style==BriarImpact.Upheaval;
            bool floating=style==BriarImpact.Crab || style==BriarImpact.Canopy;
            int count=launch?19:heavy?14:8;
            for(int i=0;i<count;i++)
            {
                float k=Repeat(i*.618034f,1);
                var ray=Ray(i*2.4f);
                var v=ray*(2+3*k)+Up*(launch?7+4*k:1+4*Sin(i*8));
                if(style!=BriarImpact.Cut && style!=BriarImpact.Canopy)
                    Emit(streaks,at+ray*.31f,v,heavy?.145f:.095f,.13f+.09f*k,i%3==0?Cream:core);
                Emit(floating?motes:shards,at+ray*.36f,v*.6f+Up*2,.09f+.16f*k,
                    floating?.54f:launch?.53f:.28f+.14f*k,i%2==0?edge:core);
            }
        }

        FaultGround ground;
        ParticleSystem dust,ejecta,hotLines;
        readonly ParticleSystem.Particle[] fog=new ParticleSystem.Particle[120],
            slag=new ParticleSystem.Particle[240],sparks=new ParticleSystem.Particle[152];
        struct Burst
        {
            public Vector3 pos,axis;
            public float age;
            public int kind;
        }
        readonly Burst[] bursts=new Burst[12];
        int cursor;
        bool active;
        Material hotPaint;
        Material dustPaint;
        Transform listener;

        public void MaceHit(Vector3 bell,Vector3 axis,int swing)
        {
            Push(bell,axis,swing);
        }

        void Push(Vector3 point,Vector3 axis,int kind)
        {
            cursor=(cursor+1)%bursts.Length;
            bursts[cursor]=new Burst{pos=point,axis=axis,kind=kind,age=.001f};
            active=true;
            SampleDebris(0);
        }

        public void PrepareFault(Transform camera)
        {
            if(ground!=null)return;
            listener=camera;
            ground=new FaultGround(root);
            dustPaint=CombatArt.Paint(Motif.Dust);
            dust=Create("Fault • limestone dust",128,.065f,false);
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial=dustPaint;
            hotLines=Create("Fault • incandescent fragments",sparks.Length,0,true);
            ejecta=Create("Fault • cooled chips",slag.Length,0,false);
            hotPaint=new Material(paint){color=new Color(1.95f,1.73f,1.35f,1)};
            hotLines.GetComponent<ParticleSystemRenderer>().sharedMaterial=hotPaint;
            foreach(var ps in new[]{dust,ejecta,hotLines})
            {
                var main=ps.main;
                main.simulationSpeed=0;
                var size=ps.sizeOverLifetime;size.enabled=false;
                var spin=ps.rotationOverLifetime;spin.enabled=false;
            }
        }
        public void Tick(float dt)
        {
            ground?.Tick(dt);
            if(active)SampleDebris(dt);
        }

        static ParticleSystem.Particle Fleck(Vector3 point,Vector3 velocity,float size,Color color,float alpha,float angle=0)
        {
            color.a=Clamp01(alpha);
            return new ParticleSystem.Particle{position=point,velocity=velocity,startSize=size,
                startColor=color,rotation=angle,startLifetime=1,remainingLifetime=1};
        }

        // Particle lifetime is sampled from presentation time. Pausing the game,
        // scrubbing the worker and rendering multiple cameras cannot advance it.
        void SampleDebris(float dt)
        {
            int a=0,b=0,c=0;
            active=false;
            for(int k=0;k<bursts.Length;k++)
            {
                int slot=(cursor+bursts.Length-k)%bursts.Length;
                var hit=bursts[slot];
                if(hit.age<=0)continue;
                float t=bursts[slot].age+=dt;
                bool ward=hit.kind==4;
                bool slam=hit.kind==0 || ward;
                if(t>(slam?2f:.56f)){bursts[slot].age=0;continue;}
                active=true;
                var side=Vector3.Cross(Up,hit.axis)*(hit.kind==2?-1:1);
                var core=ward?Ice:Cream;
                var edge=ward?new Color(.21f,.55f,1):Ember;
                var accent=ward?Ice:Honey;
                if(t<(slam?.145f:.094f))
                {
                    float fade=Pow(1-t/(slam?.145f:.094f),2);
                    var contact=hit.pos+(slam?.44f:0)*Up;
                    if(slam && a+7<fog.Length)
                    {
                        // A low broad contact flash and a column that narrows
                        // as it runs up the embedded striking head.
                        for(int h=0;h<7;h++)
                        {
                            float y=h/6f;
                            var plume=contact+Up*(y*((ward?.53f:2.6f)+5*t)+t*2);
                            fog[a++]=Fleck(plume,Vector3.zero,Lerp(5.6f,.87f,Sqrt(y))*(1+t*2),
                                Color.Lerp(ward?Ice:new Color(1,.84f,.32f),edge,y),fade*(1-.42f*y)*(ward?.47f:1),h*59);
                        }
                    }
                    for(int j=0;j<10 && c<sparks.Length;j++)
                    {
                        var ray=Quaternion.AngleAxis(36*j,listener?listener.forward:Vector3.forward)*
                            (listener?listener.up:Up);
                        float energy=(j%5==0?1.65f:j%2==0?1:.64f)*(slam?1.48f:.72f);
                        sparks[c++]=Fleck(contact+ray*(.09f+t*energy*4),ray*energy*14,
                            energy*.22f,j%2==0?core:accent,fade);
                    }
                    if(b<slag.Length)slag[b++]=Fleck(contact,Vector3.zero,(slam?1.6f:.93f)*fade,core,fade,45);
                }
                for(int j=0;j<(slam?68:21);j++)
                {
                    float f=Repeat(j*.618034f,1);
                    var dir=Ray(j*2.4f+slot);
                    float u=t-.006f*(j%13);
                    var at=hit.pos+dir*(slam?.26f+f*1.42f:.21f);
                    if(ward)
                    {
                        float radius=.72f+4.9f*f;
                        at=hit.pos+dir*radius;
                        u-=radius*.058f;
                    }
                    else if(slam && j%3!=0)
                    {
                        // The Q axis stores the vector from the bell back to the feet.
                        var outward=side.normalized*(j%2==0?1:-1);
                        at=hit.pos+hit.axis-hit.axis.normalized*(SharedBattle.FaultLength*f)+outward*.27f;
                        dir=outward;
                        u-=f*.18f;
                    }
                    if(u<0)continue;
                    if(slam && j<30 && a<fog.Length)
                    {
                        float progress=Clamp01(u/(.88f+.68f*f));
                        var center=at+dir*((1-Exp(-3*u))*(1.42f+f*1.32f))+Up*(.14f+u*(.35f+.6f*f));
                        float opacity=(ward?.38f:.51f)*SmoothStep(0,1,u*10)*Pow(1-progress,1.52f);
                        fog[a++]=Fleck(center,Vector3.zero,.58f+3.42f*Sqrt(progress),
                            Color.Lerp(ward?Ice:new Color(1,.68f,.38f),new Color(.47f,.43f,.4f),Clamp01(u*3)),opacity,97*j+26*u);
                    }
                    float life=slam?.61f+.42f*f:.3f+.22f*f;
                    if(u>=life)continue;
                    var v=slam?dir*(2.1f+f*4.4f)+Up*(3+6*Abs(Sin(j*11))):
                        dir*3+side*(hit.kind==3?1:7.5f)+Up*(2+4*Sin(j*11));
                    var pos=at+v*u-Up*(10*u*u);
                    if(b<slag.Length && pos.y>.03f)
                        slag[b++]=Fleck(pos,v,.04f+(slam?.16f:.07f)*f,
                            Color.Lerp(j%3==0?core:accent,Ash,Clamp01(4*u)),1-u/life,90*j+210*u);
                    if(c<sparks.Length && u<.255f && (j%2==0 || !slam))
                    {
                        var force=slam?dir*(7+9*f)+Up*(1+6*f):v*1.31f;
                        sparks[c++]=Fleck(at+force*((1-Exp(-6*u))/6),force*Exp(-6*u),
                            .05f+.074f*f,j%3==0?core:edge,1-u/.255f);
                    }
                }
            }
            dust.SetParticles(fog,a);
            ejecta.SetParticles(slag,b);
            hotLines.SetParticles(sparks,c);
        }

        public void Fault(Vector3 point,float yaw,Vector3 origin)=>BreakGround(point,yaw,origin,false);

        public void Ward(Vector3 origin)=>BreakGround(origin,0,origin,true);

        void BreakGround(Vector3 point,float yaw,Vector3 origin,bool ward)
        {
            PrepareFault(null);
            origin.y=point.y=0;
            float distance=listener?Vector3.Distance(listener.position,point):0;
            ground.Strike(point,yaw,origin,ward);
            if(distance>55)return;
            Push(point,origin-point,ward?4:0);
        }

        public void Dispose()
        {
            ground?.Dispose();
            if(dustPaint)Object.Destroy(dustPaint);
            if(hotPaint)Object.Destroy(hotPaint);
            Object.Destroy(root.gameObject);
            Object.Destroy(paint);
        }
    }
}
