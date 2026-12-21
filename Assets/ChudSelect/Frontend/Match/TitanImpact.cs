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
                if(!b.Mutating && b.Catcher==0)Scatter(origin,b.Age,b.Strike==0,b.Side,b.Strike==0?1.55f:b.SweepAttack?1.16f:b.SecondClaw?1.85f:1.52f);
                if(b.Mutating)
                {
                    float age=b.MutationAge-SharedBattle.BellCrash;
                    var bell=new Vector3(13,b.MutationBreaksTower?8:3,13);
                    Scatter(bell,age,true,-1,2.45f);
                    if(age>=0 && age<75)
                    {
                        // A low pressure front outruns the stone fragments.
                        float t=age/75;
                        for(int j=0;j<36;j++)
                        {
                            float angle=j*2.4f,seed=Repeat(j*.38197f,1);
                            float radius=1+(SharedBattle.NaveRadius+seed*6)*(1-Pow(1-t,3));
                            var at=bell+new Vector3(Cos(angle)*radius,0,Sin(angle)*radius);
                            at.y=b.ScarHeight(at.x,at.z)+1+3*t*seed;
                            Brush(at,Motif.Dust,3+5*t,2+6*t,angle,new Color(.56f,.41f,.26f,.65f*(1-t)));
                        }
                        Brush(bell,Motif.Glow,21,13,0,new Color(2.1f,1.12f,.37f,.93f*Exp(-age*.16f)));
                    }
                }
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
        // One terrain-following patch per warning. Its material clock is
        // driven by the same replicated age as hit resolution. Only rebuild
        // for a new footprint or a change to the ground underneath it.
        sealed class Warning
        {
            readonly Mesh mesh;
            readonly MeshRenderer surface;
            readonly Material ink;
            readonly System.Collections.Generic.List<Vector3> points=new System.Collections.Generic.List<Vector3>(4096);
            readonly System.Collections.Generic.List<Vector2> uv=new System.Collections.Generic.List<Vector2>(4096);
            readonly System.Collections.Generic.List<int> faces=new System.Collections.Generic.List<int>(24576);
            int impact=-1,kind=-1,scars=-1;
            Vector2 centre;
            public Warning(Transform root)
            {
                var obj=new GameObject("Titan • strike footprint"){layer=root.gameObject.layer};
                obj.transform.SetParent(root,false);
                obj.AddComponent<MeshFilter>().sharedMesh=mesh=new Mesh{name="Strike footprint"};
                mesh.MarkDynamic();
                surface=obj.AddComponent<MeshRenderer>();
                surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                surface.receiveShadows=false;
                surface.sharedMaterial=ink=new Material(Resources.Load<Shader>("Titan/Strike"));
                surface.enabled=false;
            }
            public void Draw(SharedBattle b)
            {
                bool tell=b.Age>=-SharedBattle.LockLead && b.Age<0;
                bool load=b.SecondClaw && b.Exposed && b.Age>=60 && b.Age<100;
                bool wave=b.Backlash && !b.EvadedSlam(b.Me);
                surface.enabled=b.Trial==0 && b.Strike>0 && !b.Mutating && b.Winner<0 && (tell || wave || load);
                if(!surface.enabled)return;
                bool rake=tell && b.SweepAttack;
                int mode=wave?(b.Rebound?3:2):rake?1:0;
                float progress=load?(b.Age-60)/40f:Clamp01(1+b.Age/(float)SharedBattle.LockLead);
                float size=wave?b.WaveRadius:load?Lerp(2.8f,.4f,progress):rake?b.SweepWidth:b.SlamRadius;
                ink.SetVector("_Strike",new Vector4(mode,size,progress,load || tell && b.RollCue(b.Me)?1:0));
                var target=new Vector2(b.AimX,b.AimZ);
                int shape=load?4:mode;
                if(impact==b.Impact && kind==shape && scars==b.Scars.Count && centre==target)return;
                impact=b.Impact;kind=shape;scars=b.Scars.Count;centre=target;
                points.Clear();uv.Clear();faces.Clear();
                float angle=b.Heading*Deg2Rad;
                var axis=rake?new Vector2(Cos(angle),Sin(angle))*b.Side:Vector2.right;
                var across=new Vector2(-axis.y,axis.x);
                float extent=(wave?b.OuterRadius:load?2.8f:size)+.65f;
                float start=rake?-2.5f:-extent,end=extent;
                if(rake)
                {
                    float along=Vector2.Dot(centre,axis);
                    end=Sqrt(Max(0,SharedBattle.CourtRadius*SharedBattle.CourtRadius-centre.sqrMagnitude+along*along))-along+.5f;
                }
                bool floor=!tell || b.AimY<=b.ScarHeight(centre.x,centre.y)+.41f;
                int columns=CeilToInt((end-start)/.65f),rows=CeilToInt(extent*2/.65f);
                for(int j=0;j<=rows;j++)
                for(int i=0;i<=columns;i++)
                {
                    float x=Lerp(start,end,i/(float)columns),z=Lerp(-extent,extent,j/(float)rows);
                    var at=centre+axis*x+across*z;
                    float y=floor?b.ScarHeight(at.x,at.y):b.AimY;
                    points.Add(surface.transform.InverseTransformPoint(new Vector3(at.x,y+.115f,at.y)));
                    uv.Add(new Vector2(x,z));
                    if(i==0 || j==0)continue;
                    int a=points.Count-1,c=a-columns-1;
                    faces.Add(a);faces.Add(c);faces.Add(c-1);
                    faces.Add(a);faces.Add(c-1);faces.Add(a-1);
                }
                mesh.Clear();mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);
            }
            public void Dispose(){Object.Destroy(mesh);Object.Destroy(ink);}
        }
        readonly Warning warning;
        readonly Ejecta fragments;
        public TitanImpact(Transform parent,Camera camera)
        {
            root=new GameObject("Holy Crick • Belfry") { layer=parent.gameObject.layer };
            root.transform.SetParent(parent,false);
            fragments=new Ejecta(root.transform,camera);
            warning=new Warning(root.transform);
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
        readonly int[] shellSplit=new int[4];
        bool reacted;
        bool firstTorn,lastTorn;
        void Contacts(SharedBattle b,int now)
        {
            bool cut=false;
            if(b.Trial==0)
            {
                int hand=(b.SecondClaw?2:0)+b.ActiveCell;
                bool torn=(b.Reacting && !reacted) || (b.SecondClaw && !firstTorn) || (b.Winner==0 && !lastTorn);
                int mask=0;
                for(int i=0;i<SharedBattle.ShellSections;i++)if(b.PlateHealth(i)<=.001f)mask|=1<<i;
                cut=torn || (mask&~shellSplit[hand])!=0;
                firstTorn=b.SecondClaw;lastTorn=b.Winner==0;shellSplit[hand]=mask;reacted=b.Reacting;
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

            choir.volume=MoveTowards(choir.volume,b.Winner>=0?0:b.FinaleAge>=0?.055f:b.FrenzyTick>0?.22f:.15f,Time.unscaledDeltaTime*.19f);
            Contacts(b,now);
            if(now<=previous && b.Winner<0)return;
            fragments.Draw(b);
            warning.Draw(b);
            if(now<=previous)return;
            if(previous==int.MinValue)previous=now-1;
            bool Crossed(int tick)=>tick>previous && tick<=now;
            if(b.FinaleAge>=0)
            {
                int start=now-b.FinaleAge;
                if(Crossed(start))rupture.PlayOneShot(sever,.58f);
                if(Crossed(start+13))pressure.PlayOneShot(wound,.67f);
                if(Crossed(start+111))wind.PlayOneShot(air,.51f);
                if(Crossed(start+174))stone.PlayOneShot(strain,.6f);
                if(Crossed(start+328))stone.PlayOneShot(bedrock,.64f);
                if(Crossed(start+SharedBattle.DrainTicks+SharedBattle.RetreatTicks-92))bronze.PlayOneShot(bell,.36f);
                previous=now;
                return;
            }
            // One-shot cues follow the replicated clock, including skipped snapshots.
            // All voices inherit FrontDoor's global listener mute and master volume.
            if(b.Winner<0)
            {
                if(b.Trial==0)
                {
                    if(Crossed(-751) && bell)bronze.PlayOneShot(bell,.33f);
                    if(Crossed(-665) && hatchling)contact.PlayOneShot(hatchling,.36f);
                    if(Crossed(-604) && pincer)contact.PlayOneShot(pincer,.29f);
                    if(Crossed(-546) && bedrock)pressure.PlayOneShot(bedrock,.68f);
                    if(Crossed(-505) && collapse)stone.PlayOneShot(collapse,.32f);
                    if((Crossed(SharedBattle.FirstRise+4) || Crossed(SharedBattle.SecondRise+4)) && air)wind.PlayOneShot(air,.46f);
                    if((Crossed(SharedBattle.FirstRise+49) || Crossed(SharedBattle.SecondRise+49)) && strain)shell.PlayOneShot(strain,.33f);
                }
                if(b.Trial==0 && Crossed(-370) && bedrock)pressure.PlayOneShot(bedrock,.66f);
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
            if(b.Mutating && Crossed(b.FrenzyTick+105) && breath)undertow.PlayOneShot(breath,.62f);
            if(b.Mutating)
            {
                if(Crossed(b.FrenzyTick+338) || Crossed(b.FrenzyTick+430))
                {
                    if(carapace)stone.PlayOneShot(carapace,.42f);
                    if(wound)pressure.PlayOneShot(wound,.35f);
                }
                if(Crossed(b.FrenzyTick+SharedBattle.BellDrop))wind.PlayOneShot(air,.59f);
                if(Crossed(b.FrenzyTick+SharedBattle.BellCrash))
                {
                    stone.PlayOneShot(slam,.86f);
                    if(b.MutationBreaksTower && bell)bronze.PlayOneShot(bell,.48f);
                    if(!b.MutationBreaksTower)Fall(13,13,3);
                    if(bedrock)wind.PlayOneShot(bedrock,.58f);
                    if(sever)rupture.PlayOneShot(sever,.52f);
                }
            }
            if(b.ShellOpen && b.Exposed && bedrock){
                int interval=b.SecondClaw?38:54;
                int beat=now/interval*interval;
                if(Crossed(beat+6) || Crossed(beat+17))wind.PlayOneShot(bedrock,.17f);
            }
            if(b.SecondClaw && b.Exposed)
            {
                if(Crossed(b.Impact+61) && strain)shell.PlayOneShot(strain,.4f);
                if(Crossed(b.Impact+100) && bedrock)wind.PlayOneShot(bedrock,.47f);
            }
            if(Crossed(b.Trial==0?-304:-154) && breath)undertow.PlayOneShot(breath,.28f);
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
            warning.Dispose();
            Object.Destroy(root);

            Object.Destroy(paint);
            Object.Destroy(coal);
        }
    }
}
