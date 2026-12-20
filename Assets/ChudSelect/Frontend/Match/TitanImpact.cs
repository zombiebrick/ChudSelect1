using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    internal sealed class TitanImpact
    {
        readonly GameObject root;
        readonly ParticleSystem dust,cinders;
        readonly Material paint,coal;
        readonly AudioSource bronze,stone,wind,pressure;
        readonly AudioClip bell,slam,collapse,air,carapace,pincer,hatchling;
        readonly AudioSource choir,contact;
        readonly AudioSource rupture;
        readonly AudioClip wound,sever;
        readonly int[] lastCut=new int[4];
        readonly int[] broodSerial=new int[SharedBattle.BroodLimit];
        int clawSerial,nextContact;
        readonly AudioSource valley,undertow,shell;
        readonly AudioClip rooks,breath,scissor,bedrock,strain;
        readonly float[] lastLift=new float[4];
        int nextFootstep,lastFracture=int.MinValue;
        int previous=int.MinValue;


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

            readonly Transform lens;
            public Ejecta(Transform parent,Camera camera)
            {
                lens=camera.transform;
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
                    if(!bell && Vector3.Dot(plume-origin,lens.forward)<0)fade*=.29f;
                    Brush(plume,Motif.Dust,size,size*.91f,a+u,new Color(.24f+.31f*seed,.135f+.16f*seed,.08f+.07f*seed,fade*(bell?.68f:.48f)));
                }

                float hot=1-SmoothStep(0,1,age/18);
                if(hot>0){
                    Brush(origin,Motif.Glow,scale*6,scale*3,1.57f,new Color(2.1f,.85f,.24f,.58f*hot));
                }
                for(int i=0;i<183;i++)
                {
                    float a=i*2.39996f,k=Repeat(i*.317f,1),f=Repeat(i*.5791f,1);
                    float t=u-k*.098f;
                    if(t<=0)continue;
                    var ray=new Vector3(Cos(a),0,Sin(a));
                    var velocity=ray*(6+f*13)+Vector3.up*(bell?9*k-2:6+15*k);
                    velocity.x-=direction*(bell?10:3);
                    Vector3 position=origin+scale*(ray*(.38f+f)+velocity*t-Vector3.up*(t*t*15));
                    if(position.y<0)continue;
                    float fade=1-SmoothStep(0,1,InverseLerp(.44f,1.24f,t));
                    float radius=(.046f+.265f*f*f)*scale*fade;
                    if(i%3==0){
                        radius*=SmoothStep(0,1,InverseLerp(1.7f,4.2f,Vector3.Distance(position,lens.position)));
                        if(radius<.002f)continue;
                        var orientation=Quaternion.Euler(360*k+(180+340*f)*t,a*83,360*f+(270+460*k)*t);
                        var tint=bell?new Color(.32f,.18f,.11f,fade):new Color(.53f,.36f,.19f,fade);
                        CombatArt.Place(Relic.Shale,space,position,orientation*Vector3.right*radius,
                            orientation*Vector3.up*radius*(.38f+.95f*k),orientation*Vector3.forward*radius*(.38f+1.1f*Repeat(i*.477f,1)),tint,vertices,uv,colors,triangles);
                        while(offset.Count<vertices.Count)offset.Add(Vector2.zero);
                    }
                    if(i%3==1 && t<.38f){
                        float glow=1-SmoothStep(0,1,t/.38f);
                        var hue=new Color(2.4f,1.04f,.27f,.65f*glow);
                        Brush(position,Motif.Silk,.038f*scale,.42f*scale*glow,Atan2(velocity.y-30*t,velocity.x),hue);
                        if(i%4==0)Brush(position,Motif.Glow,.31f*scale,.31f*scale,a,hue);
                    }
                }
            }

            public void Draw(SharedBattle b)
            {
                if(b.Winner>=0){surface.enabled=false;return;}
                vertices.Clear();uv.Clear();triangles.Clear();colors.Clear();offset.Clear();
                var origin=new Vector3(b.AimX,Max(0,b.AimY)+.75f,b.AimZ);
                if(b.Strike==0)origin.y=12;
                if(!b.Mutating && b.Catcher==0)Scatter(origin,b.Age,b.Strike==0,b.Side,b.Strike==0?1.55f:1.16f);
                if(b.HookAt>0)Scatter(new Vector3(b.HookX,b.HookY+.6f,b.HookZ),b.HookAge,false,b.HookSide,.72f);
                if(b.Age>=-96 && b.Age<40){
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
        public TitanImpact(Transform parent,Camera camera)
        {
            root=new GameObject("Holy Crick • Belfry") { layer=parent.gameObject.layer };
            root.transform.SetParent(parent,false);
            fragments=new Ejecta(root.transform,camera);
            bronze=Voice(1);
            stone=Voice(1);
            wind=Voice(1);
            pressure=Voice(1.16f);
            valley=Voice(1);
            undertow=Voice(1);
            shell=Voice(1);
            rupture=Voice(1);
            rupture.clip=sever=Resources.Load<AudioClip>("Titan/Sever");
            wound=Resources.Load<AudioClip>("Titan/Wound");
            rooks=Resources.Load<AudioClip>("Titan/Rooks");
            breath=Resources.Load<AudioClip>("Titan/Undertow");
            scissor=Resources.Load<AudioClip>("Titan/Scissor");
            bedrock=Resources.Load<AudioClip>("Titan/Bedrock");
            strain=Resources.Load<AudioClip>("Titan/Strain");
            slam=Resources.Load<AudioClip>("Titan/Sundering");
            collapse=Resources.Load<AudioClip>("Titan/Avalanche");
            air=Resources.Load<AudioClip>("Titan/Downdraft");
            bell=Resources.Load<AudioClip>("Titan/Toll");
            carapace=Resources.Load<AudioClip>("Titan/Carapace");
            pincer=Resources.Load<AudioClip>("Titan/Pincer");
            hatchling=Resources.Load<AudioClip>("Titan/Brood");
            contact=Voice(1);
            contact.priority=84;
            choir=Voice(1);
            choir.clip=Resources.Load<AudioClip>("Titan/Vespers");
            choir.loop=true;
            choir.volume=0;
            choir.Play();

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
            coal=CombatArt.Paint(Motif.Spark);
            coal.SetColor("_Color",new Color(2.4f,1.35f,.51f,1));
            cinders=Fragments("Hot filings",coal,.55f);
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

        // Baseline on spawn. A single sweep can hit several targets in a snapshot.
        int shellSplit;
        bool firstTorn,lastTorn;
        void Contacts(SharedBattle b,int now)
        {
            bool cut=false;
            if(b.Trial==0)
            {
                bool torn=(b.SecondClaw && !firstTorn) || (b.Winner==0 && !lastTorn);
                int mask=0;
                for(int i=0;i<SharedBattle.ShellSections;i++)if(b.PlateHealth(i)<=.001f)mask|=1<<i;
                cut=torn || (mask&~shellSplit)!=0;
                firstTorn=b.SecondClaw;lastTorn=b.Winner==0;shellSplit=mask;
                if(cut && previous!=int.MinValue)
                {
                    stone.PlayOneShot(carapace,torn?.38f:.57f);
                    if(wound)pressure.PlayOneShot(wound,torn?.74f:b.SecondClaw?.69f:.46f);
                }
            }
            for(int i=0;i<lastCut.Length;i++)
            {
                int tick=b.CutTick(i);
                if(tick<=lastCut[i] || tick>now)continue;
                lastCut[i]=tick;
                cut|=previous!=int.MinValue && now-tick<15;
            }
            // Coalesce simultaneous breaks, including cuts inside the normal hit cooldown.
            if(cut && sever)
            {
                rupture.pitch=1+.04f*Sin(now);
                rupture.volume=.55f;
                rupture.Play();
            }
            int serial=b.Claw.DamageSerial;
            bool hit=serial>clawSerial,small=false;
            clawSerial=serial;
            for(int i=0;i<b.Brood.Length && i<broodSerial.Length;i++)
            {
                int current=b.Brood[i].DamageSerial;
                small|=current>broodSerial[i];
                broodSerial[i]=current;
            }
            if(previous==int.MinValue || now<nextContact || !(hit || small))return;
            nextContact=now+5;
            bool claw=b.Exposed || b.Limbs[4]?.Flash>0;
            contact.pitch=1+.061f*Sin(now*1.37f);
            contact.PlayOneShot(hit?(claw?pincer:carapace):hatchling,hit?(b.Claw.LastHeavy?.55f:.41f):.28f);
            if(!cut && wound)contact.PlayOneShot(wound,hit?(b.Claw.LastHeavy?.34f:.24f):.15f);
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
            stone.PlayOneShot(collapse,.34f);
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
                    point+=Quaternion.Euler(0,-b.Heading,0)*Vector3.right*(b.Side*(f*12-1));
                    ray.x-=b.Side*.65f;
                }
                var p=new ParticleSystem.EmitParams {
                    position=point+ray*(opening?2.6f:1.05f),
                    velocity=ray*(12+3*f)+Vector3.up*(.48f+f),
                    startSize=opening?4.4f:2.8f,startLifetime=.51f+.18f*f,
                    startColor=new Color(.98f,.73f,.5f,.31f),rotation=i*137.5f
                };
                if(i%2==0)dust.Emit(p,1);
                p.velocity=ray*(3+9*f)+Vector3.up*(3+6*Repeat(i*.792f,1));
                p.velocity*=.73f;
                p.startSize=.06f+.11f*f;
                p.startColor=new Color(1,.61f,.18f,1);
                p.startLifetime=.23f+.39f*f;
                if(i%3==0)cinders.Emit(p,1);
            }
        }

        public void Tick(SharedBattle b)
        {
            int now=b.HuntTick;

            choir.volume=MoveTowards(choir.volume,b.Winner>=0?0:b.FrenzyTick>0?.22f:.15f,Time.unscaledDeltaTime*.19f);
            Contacts(b,now);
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
                undertow.volume=imminent?.38f:1;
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
            // A low rolling resonance precedes the ridge moving, followed by
            // the sharper crack of stone as the head lifts out of the bank.
            if(b.Mutating && Crossed(b.FrenzyTick+52))stone.PlayOneShot(collapse,.68f);
            if(b.Mutating)
            {
                if(Crossed(b.FrenzyTick+160) || Crossed(b.FrenzyTick+190))
                {
                    if(carapace)stone.PlayOneShot(carapace,.42f);
                    if(wound)pressure.PlayOneShot(wound,.35f);
                }
                if(Crossed(b.FrenzyTick+248))
                {
                    if(bedrock)wind.PlayOneShot(bedrock,.58f);
                    if(sever)rupture.PlayOneShot(sever,.52f);
                }
            }
            if(b.ShellOpen && b.Exposed && bedrock){
                int interval=b.SecondClaw?38:54;
                int beat=now/interval*interval;
                if(Crossed(beat+6) || Crossed(beat+17))wind.PlayOneShot(bedrock,.17f);
            }
            if(Crossed(-154) && breath)undertow.PlayOneShot(breath,.28f);
            if(Crossed(-94) && bedrock)pressure.PlayOneShot(bedrock,.33f);
            if(Crossed(30-SharedBattle.Prelude))wind.PlayOneShot(bell,.23f);
            if(Crossed(18) || Crossed(166))bronze.PlayOneShot(bell,.32f);
            if(Crossed(b.Impact-44) && now<b.Impact)wind.PlayOneShot(air,.35f);
            if(b.Strike>0 && b.Age<0 && b.Winner<0)
                for(int age=-44;age<=-3;age+=4)
                    if(Crossed(b.Impact+age) && b.Age-age<5)Intake(b,age);
            if(Crossed(b.Impact-16) && now<b.Impact)pressure.PlayOneShot(air,.28f);
            if(Crossed(b.Impact) && b.Catching)stone.PlayOneShot(bedrock,.34f);
            if(Crossed(b.Impact) && !b.Catching && !b.Mutating)
            {
                stone.PlayOneShot(slam,.78f);
                BreakGround(b);
                Plume(b.AimX,b.AimZ,b.SweepAttack?2:4,false);
            }
            if(!b.Mutating && Crossed(b.Impact+11) && b.Catcher==0)wind.PlayOneShot(bedrock,.19f);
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

            Object.Destroy(paint);
            Object.Destroy(coal);
        }
    }
}
