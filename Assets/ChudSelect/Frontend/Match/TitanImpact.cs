using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    internal sealed class TitanImpact
    {
        readonly GameObject root;
        readonly ParticleSystem dust,grit,cinders,lances,flash;
        readonly Material paint,shale,coal,fire,flare;
        readonly AudioSource bronze,stone,wind,pressure;
        readonly AudioClip bell,deep,crack,shards,air;
        readonly AudioSource valley,undertow,shell;
        readonly AudioClip rooks,breath,scissor,bedrock,strain;
        readonly float[] lastLift=new float[4];
        int nextFootstep,lastFracture=int.MinValue;
        int previous=int.MinValue,lastRide=-1;
        bool struck;

        // Dynamic draw from the Blender relics and painted combat atlas.
        // Reconstruct each trajectory at the authoritative tick, including
        // during offline frame stepping or after a dropped guest snapshot.
        sealed class Ejecta
        {
            readonly Transform space;
            readonly Mesh mesh;
            readonly Material ink;
            readonly MeshRenderer surface;
            readonly System.Collections.Generic.List<Vector3> vertices=new System.Collections.Generic.List<Vector3>(14000);
            readonly System.Collections.Generic.List<Color> colors=new System.Collections.Generic.List<Color>(14000);
            readonly System.Collections.Generic.List<Vector4> uv=new System.Collections.Generic.List<Vector4>(14000);
            readonly System.Collections.Generic.List<Vector2> offset=new System.Collections.Generic.List<Vector2>(14000);
            readonly System.Collections.Generic.List<int> triangles=new System.Collections.Generic.List<int>(16000);

            public Ejecta(Transform parent)
            {
                space=new GameObject("Vault • masonry and cinders").transform;
                space.SetParent(parent,false);
                mesh=new Mesh {name="Cathedral impact"};
                mesh.MarkDynamic();
                space.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                surface=space.gameObject.AddComponent<MeshRenderer>();
                surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                surface.receiveShadows=false;
                surface.sharedMaterial=ink=CombatArt.Paint(Motif.Batch);
                surface.enabled=false;
            }

            void Brush(Vector3 at,Motif image,float width,float length,float angle,Color color)
            {
                int start=vertices.Count;
                Vector3 local=space.InverseTransformPoint(at);
                Vector2 along=new Vector2(Cos(angle),Sin(angle));
                Vector2 across=new Vector2(along.y,-along.x);
                for(int j=0;j<4;j++)
                {
                    int x=j==1 || j==2?1:0,y=j>1?1:0;
                    vertices.Add(local);
                    offset.Add(across*((x-.5f)*width)+along*((y-.5f)*length));
                    uv.Add(new Vector4(x,y,(float)image,1));
                    colors.Add(color);
                }
                triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);
                triangles.Add(start+2);triangles.Add(start+3);triangles.Add(start);
            }

            void Scatter(Vector3 origin,float age,bool bell,float direction,float scale)
            {
                if(age<0 || age>78)return;
                float u=age/60f;
                for(int i=0;i<18;i++)
                {
                    float a=i*2.4f,seed=Repeat(i*.637f,1);
                    float size=(1.55f+seed*2.6f+u*3)*scale;
                    Vector3 plume=origin+scale*new Vector3((1.4f+u*5)*Cos(a)-direction*u*3,
                        (bell?seed*4-3:0)+u*(1+seed*4),Sin(a)*(1+u*4));
                    float fade=Clamp01(1-u*.81f);
                    Brush(plume,Motif.Dust,size,size*.91f,a+u,new Color(.24f+.31f*seed,.135f+.16f*seed,.08f+.07f*seed,fade*(bell?.56f:.27f)));
                }

                float hot=1-SmoothStep(0,1,age/29);
                if(hot>0){
                    Brush(origin,Motif.Glow,scale*10,scale*5,1.57f,new Color(6,3,.41f,.83f*hot));
                    Brush(origin,Motif.Silk,scale*4,scale*.68f,1.57f,new Color(7,5,1.3f,hot));
                }
                for(int i=0;i<130;i++)
                {
                    float a=i*2.39996f,k=Repeat(i*.317f,1),f=Repeat(i*.5791f,1);
                    float t=u-k*.098f;
                    if(t<=0)continue;
                    var ray=new Vector3(Cos(a),0,Sin(a));
                    var velocity=ray*(6+f*13)+Vector3.up*(bell?7*k-2:4+11*k);
                    velocity.x-=direction*(bell?10:3);
                    Vector3 position=origin+scale*(ray*(.38f+f)+velocity*t-Vector3.up*(t*t*15));
                    if(position.y<0)continue;
                    float fade=1-SmoothStep(0,1,InverseLerp(.44f,1.24f,t));
                    float radius=(.06f+.29f*f)*scale*fade;
                    if(i%3==0){
                        var orientation=Quaternion.Euler(325*t,a*83,548*t);
                        var tint=bell?new Color(.32f,.18f,.11f,fade):new Color(.53f,.36f,.19f,fade);
                        CombatArt.Place(Relic.Shale,space,position,orientation*Vector3.right*radius,
                            orientation*Vector3.up*radius*1.8f,orientation*Vector3.forward*radius,tint,vertices,uv,colors,triangles);
                        while(offset.Count<vertices.Count)offset.Add(Vector2.zero);
                    }
                    if(t<.54f){
                        float glow=1-SmoothStep(0,1,t/.54f);
                        var hue=new Color(4.6f,2.75f,.49f,.8f*glow);
                        Brush(position,Motif.Silk,.038f*scale,.42f*scale*glow,Atan2(velocity.y-30*t,velocity.x),hue);
                        if(i%4==0)Brush(position,Motif.Glow,.55f*scale,.55f*scale,a,hue);
                    }
                    if(!bell && i%17==0 && t<.45f){
                        var axis=(velocity-Vector3.up*14*t).normalized;
                        float length=scale*(.38f+1.48f*k)*(1-t/.45f);
                        var side=Vector3.Cross(Vector3.up,axis).normalized;
                        CombatArt.Place(Relic.Crystal,space,position,side*length*.18f,axis*length,
                            Vector3.Cross(side,axis)*length*.17f,new Color(3.4f,2.11f,.64f,1),vertices,uv,colors,triangles);
                        while(offset.Count<vertices.Count)offset.Add(Vector2.zero);
                    }
                }
            }

            public void Draw(SharedBattle b)
            {
                if(b.Winner>=0){surface.enabled=false;return;}
                vertices.Clear();uv.Clear();triangles.Clear();colors.Clear();offset.Clear();
                var origin=new Vector3(b.AimX,b.AimY+.75f,b.AimZ);
                if(b.Strike==0)origin.y=12;
                if(b.Catcher==0)Scatter(origin,b.Age,b.Strike==0,b.Side,b.Strike==0?1.55f:1);
                if(b.HookAt>0)Scatter(new Vector3(b.HookX,b.HookY+.6f,b.HookZ),b.HookAge,false,b.HookSide,.72f);
                if(!b.Riding && b.Age>=-96 && b.Age<40){
                    for(int i=0;i<52;i++){
                        float t=Repeat((b.Age+96)/109f+i*.613f,1),a=i*2.39996f+t*2;
                        float radius=3+Repeat(i*.419f,1)*10;
                        Vector3 p=origin+new Vector3(Cos(a)*radius,Sin(t*PI)*5,Sin(a)*radius);
                        if(b.Strike==0)p.y-=6;
                        Brush(p,Motif.Leaf,.12f,.34f,a*2,new Color(.95f,.16f,.014f,Sin(t*PI)));
                    }
                }
                surface.enabled=vertices.Count>0;
                if(!surface.enabled)return;
                mesh.Clear();
                mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetUVs(1,offset);
                mesh.SetTriangles(triangles,0);
                mesh.bounds=new Bounds(mesh.bounds.center,mesh.bounds.size+Vector3.one*12);
            }
            public void Dispose(){Object.Destroy(mesh);Object.Destroy(ink);}
        }
        readonly Ejecta fragments;
        public TitanImpact(Transform parent)
        {
            root=new GameObject("Holy Crick • Belfry") { layer=parent.gameObject.layer };
            root.transform.SetParent(parent,false);
            fragments=new Ejecta(root.transform);
            bronze=Voice(.93f);
            stone=Voice(.66f);
            wind=Voice(.48f);
            pressure=Voice(1.16f);
            valley=Voice(1);
            undertow=Voice(1);
            shell=Voice(1);
            rooks=Resources.Load<AudioClip>("Titan/Rooks");
            breath=Resources.Load<AudioClip>("Titan/Undertow");
            scissor=Resources.Load<AudioClip>("Titan/Scissor");
            bedrock=Resources.Load<AudioClip>("Titan/Bedrock");
            strain=Resources.Load<AudioClip>("Titan/Strain");
            deep=Resources.Load<AudioClip>("RatAudio/imp_deep");
            crack=Resources.Load<AudioClip>("DanielFoley/crack");
            shards=Resources.Load<AudioClip>("RatAudio/glass");
            air=Resources.Load<AudioClip>("RatAudio/rwhoosh");
            bell=CastBell();

            dust=root.AddComponent<ParticleSystem>();
            dust.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=dust.main;
            main.playOnAwake=false;
            main.maxParticles=240;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.useUnscaledTime=true;
            var emission=dust.emission;emission.enabled=false;
            var shape=dust.shape;shape.enabled=false;
            var size=dust.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.32f,1,1));
            var fade=dust.colorOverLifetime;fade.enabled=true;
            var veil=new Gradient();
            veil.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.61f,.49f,.44f),1)},
                new[]{new GradientAlphaKey(.5f,0),new GradientAlphaKey(.83f,.12f),new GradientAlphaKey(0,1)});
            fade.color=veil;
            var spin=dust.rotationOverLifetime;spin.enabled=true;spin.z=.42f;
            var view=root.GetComponent<ParticleSystemRenderer>();
            paint=CombatArt.Paint(Motif.Dust);
            view.sharedMaterial=paint;
            view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows=false;
            view.maxParticleSize=.38f;
            dust.Play(false);
            shale=CombatArt.Paint(Motif.Splinters);
            coal=CombatArt.Paint(Motif.Spark);
            coal.SetColor("_Color",new Color(4,2,.75f,1));
            grit=Fragments("Scoured slate",shale,2.2f);
            cinders=Fragments("Hot filings",coal,.55f);
            fire=CombatArt.Paint(Motif.Glow);
            fire.SetColor("_Color",new Color(9,7,2.5f,1));
            lances=Fragments("Broken sunlight",fire,1.8f);
            var streak=lances.GetComponent<ParticleSystemRenderer>();
            streak.renderMode=ParticleSystemRenderMode.Stretch;
            streak.velocityScale=.13f;
            streak.lengthScale=2;
            streak.maxParticleSize=.32f;
            var rotation=lances.rotationOverLifetime;rotation.enabled=false;
            flare=CombatArt.Paint(Motif.Glow);
            flare.SetColor("_Color",new Color(14,10,3,1));
            flash=Fragments("Puncture",flare,0);
            flash.GetComponent<ParticleSystemRenderer>().maxParticleSize=.23f;
        }

        ParticleSystem Fragments(string name,Material material,float gravity)
        {
            var debris=new GameObject(name) {layer=root.layer};
            debris.transform.SetParent(root.transform,false);
            var system=debris.AddComponent<ParticleSystem>();
            system.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=system.main;
            main.playOnAwake=false;
            main.maxParticles=144;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.useUnscaledTime=true;
            main.gravityModifier=gravity;
            var emission=system.emission;emission.enabled=false;
            var shape=system.shape;shape.enabled=false;
            var spin=system.rotationOverLifetime;spin.enabled=true;spin.z=7.8f;
            var size=system.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(.48f,1,1,0));
            var view=debris.GetComponent<ParticleSystemRenderer>();
            view.sharedMaterial=material;
            view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            view.receiveShadows=false;
            view.maxParticleSize=.055f;
            system.Play(false);
            return system;
        }

        AudioSource Voice(float pitch)
        {
            var source=root.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.pitch=pitch;
            source.spatialBlend=0;
            return source;
        }

        // Inharmonic bronze partials with a slowly beating hum.
        static AudioClip CastBell()
        {
            const int rate=22050;
            var samples=new float[rate*4];
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate,a=2*PI*t;
                samples[i]=Min(1,t*200)*Min(1,(4-t)*3)*(
                    (.19f*Sin(132*a)+.28f*Sin(263*a)+.12f*Sin(264.3f*a))*Exp(-.86f*t)+
                    (.17f*Sin(317*a)+.11f*Sin(397*a))*Exp(-1.7f*t)+
                    (.12f*Sin(531*a)+.09f*Sin(749*a))*Exp(-4.7f*t));
            }
            var clip=AudioClip.Create("West bell",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        void Plume(float x,float z,float width,bool collapse)
        {
            int count=collapse?46:19;
            for(int i=0;i<count;i++)
            {
                float a=i*2.39996f;
                var ray=new Vector3(Cos(a),0,Sin(a));
                float f=(i+.5f)/count;
                dust.Emit(new ParticleSystem.EmitParams {
                    position=new Vector3(x,collapse?f*9:.18f,z)+ray*width*f,
                    velocity=ray*(1+3*f)+Vector3.up*(collapse?2.7f-4*f:1.25f),
                    startSize=(collapse?7:3.4f)*(.47f+f),
                    startColor=new Color(.88f,.66f,.46f,collapse?.52f:.32f),
                    startLifetime=(collapse?2.8f:1.15f)*(.74f+.49f*f),
                    rotation=i*137.5f
                },1);
            }
        }

        void Fall(float x,float z,float width)
        {
            Plume(x,z,width,true);
            if(lastFracture==previous)return;
            lastFracture=previous;
            stone.PlayOneShot(crack,.39f);
            bronze.PlayOneShot(shards,.2f);
            wind.PlayOneShot(deep,.43f);
        }

        // Pull motes in around the locked target. Emit by hunt tick so duplicate
        // presentation frames and delayed snapshots cannot repeat a pulse.
        void Intake(SharedBattle b,int age)
        {
            float t=1+age/44f;
            float radius=(b.SweepAttack?3.6f:6)*(1-.81f*t*t);
            for(int i=0;i<4;i++)
            {
                float a=i*PI*.5f+b.Side*(t*3.1f+t*t*2);
                var ray=new Vector3(Cos(a),0,Sin(a));
                var tangent=new Vector3(-ray.z,0,ray.x)*b.Side;
                var point=new Vector3(b.AimX,b.AimY+.14f,b.AimZ)+ray*radius;
                var flow=4*tangent-7*ray+Vector3.up*(1+4*t);
                var p=new ParticleSystem.EmitParams {
                    position=point,velocity=flow,startLifetime=.32f,
                    startColor=new Color(.9f,.62f,.4f,.33f),startSize=1.32f,rotation=a*57
                };
                dust.Emit(p,1);
                p.startColor=new Color(1,.69f,.21f,.92f);
                p.startSize=.13f+.15f*t;
                p.velocity=flow*1.25f;
                cinders.Emit(p,1);
            }
        }

        void BreakGround(SharedBattle b)
        {
            bool opening=b.Strike==0;
            var center=new Vector3(b.AimX,b.AimY+.2f,b.AimZ);
            if(!opening && !b.SweepAttack)Pierce(center);
            int count=opening?108:b.SweepAttack?72:96;
            for(int i=0;i<count;i++)
            {
                float a=i*2.39996f;
                float f=Repeat(i*.41371f,1);
                var ray=new Vector3(Cos(a),0,Sin(a));
                // Sweeping claws scrape a line. Slams push a circular dust front.
                var point=center;
                if(!opening && b.SweepAttack)
                {
                    point.x+=b.Side*(f*12-1);
                    ray.x-=b.Side*.65f;
                }
                var p=new ParticleSystem.EmitParams {
                    position=point+ray*(opening?2.6f:1.05f),
                    velocity=ray*(12+3*f)+Vector3.up*(.48f+f),
                    startSize=opening?4.4f:2.8f,startLifetime=.51f+.18f*f,
                    startColor=new Color(.98f,.73f,.5f,.45f),rotation=i*137.5f
                };
                if(i%2==0)dust.Emit(p,1);
                p.velocity=ray*(3+9*f)+Vector3.up*(3+6*Repeat(i*.792f,1));
                p.startSize=(opening?.94f:.54f)*(.3f+.7f*f);
                p.startColor=new Color(.28f,.19f,.14f,1);
                p.startLifetime=.83f;
                grit.Emit(p,1);
                p.velocity*=.73f;
                p.startSize=.11f+.17f*f;
                p.startColor=new Color(1,.61f,.18f,1);
                p.startLifetime=.32f+.64f*f;
                cinders.Emit(p,1);
            }
        }

        // The needle peels up a thin fan of sunlit stone. The high-speed
        // fragments clear before the delayed backlash reaches the party.
        void Pierce(Vector3 center)
        {
            var p=new ParticleSystem.EmitParams {
                position=center+Vector3.up*.31f,velocity=Vector3.zero,
                startColor=Color.white,startLifetime=.21f,startSize=6.5f
            };
            flash.Emit(p,1);
            for(int i=0;i<78;i++)
            {
                float angle=i*2.39996f;
                float lift=Repeat(.618f*i,1);
                float speed=Repeat(i*.314f,1);
                var ray=new Vector3(Cos(angle),0,Sin(angle));
                p.position=center+ray*(1.28f+.72f*speed)+Vector3.up*.21f;
                p.velocity=ray*(12+speed*18)+Vector3.up*(9+21*lift);
                p.startSize=.16f+.28f*speed;
                p.startLifetime=.18f+.19f*lift;
                p.startColor=new Color(1,.9f,.53f,.92f);
                lances.Emit(p,1);
                if(i%2==0)continue;
                p.velocity*=.58f;
                p.startSize=.44f+.78f*lift;
                p.startLifetime=.64f;
                p.startColor=new Color(.97f,.86f,.58f,.96f);
                p.rotation=137.5f*i;
                grit.Emit(p,1);
                p.rotation=0;
            }
        }

        void RideCues(SharedBattle b)
        {
            if(!b.Riding)
            {
                if(lastRide>=90 && b.Winner<0)
                {
                    stone.PlayOneShot(deep,.37f);
                    pressure.PlayOneShot(crack,.14f);
                }
                lastRide=-1;
                struck=false;
                return;
            }
            int age=b.RideAge;
            if(lastRide<0)lastRide=age>12?age-1:-1;
            bool Pass(int tick)=>lastRide<tick && age>=tick;
            if(Pass(14))wind.PlayOneShot(air,.49f);
            if(b.DropAt>49 && Pass(49))bronze.PlayOneShot(air,.38f);
            if(b.DropAt>SharedBattle.EyeStart && Pass(SharedBattle.EyeStart))pressure.PlayOneShot(bell,.16f);
            if(b.EyeHit && !struck)
            {
                struck=true;
                pressure.PlayOneShot(shards,.44f);
                bronze.PlayOneShot(crack,.45f);
                stone.PlayOneShot(deep,.36f);
            }
            if(Pass(b.DropAt))pressure.PlayOneShot(air,.53f);
            if(Pass(b.DropAt+36))wind.PlayOneShot(air,.29f);
            lastRide=age;
        }

        public void Tick(SharedBattle b)
        {
            int now=b.HuntTick;

            if(now<=previous && b.Winner<0)return;
            fragments.Draw(b);
            if(now<=previous)return;
            if(previous==int.MinValue)previous=now-1;
            bool Crossed(int tick)=>tick>previous && tick<=now;
            // One-shot cues follow the replicated clock, including skipped snapshots.
            // All voices inherit FrontDoor's global listener mute and master volume.
            if(b.Winner<0)
            {
                if(Crossed(-66) && rooks)valley.PlayOneShot(rooks,.2f);
                if(now>=59 && Crossed(59+((now-59)/488)*488) && breath)
                    undertow.PlayOneShot(breath,b.FrenzyTick>0?.24f:.18f);
                bool imminent=b.Age>=-32 && b.Age<=37 || b.HookAt>0 && b.HookAge>=-28 && b.HookAge<22;
                undertow.volume=imminent || b.Riding?.38f:1;
                if(Crossed(132) && bedrock)shell.PlayOneShot(bedrock,.33f);
                for(int i=0;i<4;i++)
                {
                    float height=b.JointLift(i);
                    if(height<1 && lastLift[i]>=1 && now>=nextFootstep && bedrock)
                    {
                        var foot=b.Limbs[i];
                        float d=foot==null?80:Abs(foot.X-b.Me.X)+Abs(foot.Z-b.Me.Z);
                        shell.PlayOneShot(bedrock,Lerp(.29f,.04f,InverseLerp(3,48,d)));
                        nextFootstep=now+24;
                    }
                    lastLift[i]=height;
                }
                if(b.HookAt>0)
                {
                    if(Crossed(b.HookAt-28) && b.HookAge<0 && scissor)valley.PlayOneShot(scissor,.31f);
                    if(Crossed(b.HookAt) && bedrock)shell.PlayOneShot(bedrock,b.HookMode==3?.35f:.18f);
                }
                if(Crossed(b.Impact) && b.Catching && strain)shell.PlayOneShot(strain,.3f);
            }
            RideCues(b);
            if(Crossed(30-SharedBattle.Prelude))wind.PlayOneShot(bell,.23f);
            if(Crossed(18) || Crossed(166))bronze.PlayOneShot(bell,.32f);
            if(Crossed(b.Impact-44) && now<b.Impact)wind.PlayOneShot(air,.35f);
            if(b.Strike>0 && b.Age<0 && b.Winner<0)
                for(int age=-44;age<=-3;age+=4)
                    if(Crossed(b.Impact+age) && b.Age-age<5)Intake(b,age);
            if(Crossed(b.Impact-16) && now<b.Impact)pressure.PlayOneShot(air,.28f);
            if(Crossed(b.Impact) && b.Catching)stone.PlayOneShot(deep,.27f);
            if(Crossed(b.Impact) && !b.Catching)
            {
                stone.PlayOneShot(deep,.64f);
                if(b.Strike>0)pressure.PlayOneShot(crack,.34f);
                BreakGround(b);
                Plume(b.AimX,b.AimZ,b.SweepAttack?2:4,false);
            }
            if(Crossed(b.Impact+11) && b.Catcher==0)wind.PlayOneShot(deep,.24f);
            if(Crossed(360))Fall(-23,13,3);
            for(int i=0;i<12;i++)if(b.RuinTick[i]>0 && Crossed(b.RuinTick[i]))
                Fall(SharedBattle.SiteX(i),SharedBattle.SiteZ(i),3);
            if(b.RuinTick[12]>0 && Crossed(b.RuinTick[12]))
            {
                Fall(0,24,11);
                bronze.PlayOneShot(bell,.42f);
            }
            previous=now;
        }

        public void Dispose()
        {
            fragments.Dispose();
            Object.Destroy(root);
            Object.Destroy(bell);
            Object.Destroy(paint);
            Object.Destroy(shale);
            Object.Destroy(coal);
            Object.Destroy(fire);
            Object.Destroy(flare);
        }
    }
}
