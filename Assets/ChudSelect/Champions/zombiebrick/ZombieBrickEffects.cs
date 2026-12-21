using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    internal sealed partial class ZombieBrickView
    {
        // All art, emission, movement, colours and curves live on the editable prefab.
        // Drive Unity's particle clock from the shared presentation delta so paused
        // replays and guests see the same cast progression as the local arena.
        sealed class ParticleCue
        {
            public readonly Transform root;
            readonly ParticleSystem[] systems;
            bool draining;
            public bool Active { get; private set; }
            public ParticleCue(Transform parent,string group)
            {
                root=parent.Find(group);
                systems=root.GetComponentsInChildren<ParticleSystem>(true);
                Stop();
            }
            public void Play(Vector3 position,Quaternion facing)
            {
                root.SetPositionAndRotation(position,facing);
                Active=true;
                foreach(var ps in systems)
                {
                    if(draining){var emission=ps.emission;emission.enabled=true;}
                    ps.Simulate(.0001f,false,true,false);
                }
                draining=false;
            }
            public void Stop()
            {
                foreach(var ps in systems)ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                Active=false;
            }
            public void Tick(float dt)
            {
                if(!Active||dt<=0)return;
                bool live=false;
                foreach(var ps in systems)
                {
                    ps.Simulate(dt,false,false,false);
                    live|=draining?ps.particleCount>0:ps.time<ps.main.duration+ps.main.startDelay.constantMax||ps.IsAlive(false);
                }
                if(!live)Stop();
            }
            public void Follow(bool show,Vector3 position,bool fadeTail=false)
            {
                if(!show)
                {
                    if(!Active || draining)return;
                    if(!fadeTail){Stop();return;}
                    // World-space flecks finish their lifetimes at the hit
                    // instead of vanishing with the brick on the contact frame.
                    foreach(var ps in systems){var emission=ps.emission;emission.enabled=false;}
                    draining=true;
                    return;
                }
                if(!Active || draining)Play(position,Quaternion.identity);
                root.position=position;
            }
        }
        ParticleCue brine,buff,recall,warning,crash,release,hit,mortar,trail,heavy,claw,channel,collapseCue,reviveCue;
        ParticleCue[] particleCues;
        ParticleCue rupture;
        Transform show;
        AnimationClip drop;
        const string FxPath="ZombieBrick/FX/";
        const float ReleaseAt=.175f;
        // Blender props are shared by every caster, including the roster and HUD
        // portraits. No colliders or individual transforms for field masonry.
        static Mesh heldMesh,looseMesh,pawMesh,slabMesh;
        static Material ink;
        static int effectUsers;
        static Mesh ReadProp(System.IO.BinaryReader reader,string label,byte surface=0)
        {
            int count=reader.ReadInt32(),indices=reader.ReadInt32();
            var vertices=new Vector3[count];
            var normals=new Vector3[count];
            var colours=new Color32[count];
            var triangles=new int[indices];
            for(int i=0;i<count;i++)
            {
                vertices[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                normals[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                colours[i]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
                if(surface!=0)colours[i].a=surface;
            }
            for(int i=0;i<indices;i++)triangles[i]=reader.ReadUInt16();
            var mesh=new Mesh{name=label,vertices=vertices,normals=normals,colors32=colours,triangles=triangles};
            mesh.UploadMeshData(true);
            return mesh;
        }
        static void LoadProps()
        {
            if(heldMesh)return;
            ink=Resources.Load<Material>(FxPath+"BrickInk");
            var bank=Resources.Load<TextAsset>(FxPath+"Casting");
            using(var reader=new System.IO.BinaryReader(new System.IO.MemoryStream(bank.bytes)))
            {
                if(reader.ReadInt32()!=0x3143425a)throw new System.IO.InvalidDataException("Casting prop library");
                heldMesh=ReadProp(reader,"Kiln • hand");
                looseMesh=ReadProp(reader,"Kiln • field",127);
                pawMesh=ReadProp(reader,"Velvet paw");
                slabMesh=ReadProp(reader,"Fracture",51);
            }
        }
        Transform Prop(Mesh mesh,string label,Transform parent)
        {
            var obj=new GameObject(label){layer=gameObject.layer};
            obj.transform.SetParent(parent,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=ink;
            return obj.transform;
        }

        // The preview rig lives under its own private camera layer. The world rig
        // is a sibling of the model so that throw trails do not follow its yaw.
        Transform holderL,holderR,paw,flying,cannon,board;
        ParticleCue wake;
        ParticleCue jet,ignition;
        ParticleCue showerHit;
        int priorRain;
        int effectSerial=-1,previousPreview=-1,lastPaw,lastBlast,slot=-1;
        bool down,wasDream,hasProps,sceneEffects,contact;
        float previewAge,shotTime,shotDeck;
        Vector3 startShot,endShot;
        bool leftShot,powerShot;
        void InitEffects()
        {
            LoadProps();
            effectUsers++;
            hasProps=true;
            board=Prop(heldMesh,"Skate kiln",transform);
            board.localScale=new Vector3(2.75f,1.52f,11.5f);
            board.localPosition=Vector3.up*.154f;
            board.gameObject.SetActive(false);
            holderL=Prop(heldMesh,"Kiln L",transform);
            holderR=Prop(heldMesh,"Kiln R",transform);
        }
        void InitStage(bool live)
        {
            if(show)return;
            var bank=Resources.Load<GameObject>(FxPath+"StreetShow");
            show=Instantiate(bank,live?transform.parent:transform,false).transform;
            drop=Resources.Load<AnimationClip>(FxPath+"PawDrop");
            foreach(var item in show.GetComponentsInChildren<Transform>(true))
                item.gameObject.layer=gameObject.layer;
            // Repeat only the ground elements from the painted impact. The
            // airborne star and toe prints belong exclusively to R.
            var burst=new GameObject("Rupture"){layer=gameObject.layer}.transform;
            burst.SetParent(show,false);
            foreach(string track in new[]{"Crash/Scorch","Crash/Pressure ring","Crash/Clay chips","Hit/Fragments","Collapse/Mortar fracture"})
                Instantiate(show.Find(track),burst,false);
            var splash=new GameObject("Storm impact").transform;
            splash.SetParent(show,false);
            foreach(string track in new[]{"Hit/Crack","Hit/Fragments","Hit/Paint stars","Crash/Pressure ring"})
                Instantiate(show.Find(track),splash,false);
            var ignitionRoot=new GameObject("Ignition").transform;
            ignitionRoot.SetParent(show,false);
            foreach(string track in new[]{"Throw/Gleam","Throw/Rip","Throw/Chips"})
                Instantiate(show.Find(track),ignitionRoot,false);
            splash.name="Rain splash";
            splash.localScale=Vector3.one*1.65f;
            var flame=new GameObject("Jet").transform;
            flame.SetParent(show,false);
            Instantiate(show.Find("Trail/Stardust"),flame,false);
            Instantiate(show.Find("Mortar/Suspended magic"),flame,false);
            flame.name="Furnace";
            flame.localScale=Vector3.one*2.6f;
            foreach(var ps in flame.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main=ps.main;
                main.startColor=new ParticleSystem.MinMaxGradient(new Color(1,.52f,.08f),new Color(1,.97f,.6f));
                main.startSizeMultiplier*=.54f;
            }
            var mist=Instantiate(show.Find("Trail"),show,false);
            mist.name="Candy wake";
            particleCues=new[]{
                wake=new ParticleCue(show,"Candy wake"),
                jet=new ParticleCue(show,"Furnace"),ignition=new ParticleCue(show,"Ignition"),
                showerHit=new ParticleCue(show,"Rain splash"),
                rupture=new ParticleCue(show,"Rupture"),
                brine=new ParticleCue(show,"Brine"),buff=new ParticleCue(show,"Buff"),
                recall=new ParticleCue(show,"Recall"),warning=new ParticleCue(show,"Warning"),
                crash=new ParticleCue(show,"Crash"),release=new ParticleCue(show,"Throw"),
                hit=new ParticleCue(show,"Hit"),mortar=new ParticleCue(show,"Mortar"),trail=new ParticleCue(show,"Trail"),
                heavy=new ParticleCue(show,"Heavy"),claw=new ParticleCue(show,"Scratch"),
                channel=new ParticleCue(show,"Channel"),collapseCue=new ParticleCue(show,"Collapse"),
                reviveCue=new ParticleCue(show,"Revive")
            };
            if(!live)return;
            sceneEffects=true;
            BindMarks();
            cannon=Prop(heldMesh,"Storm core",show);
            var gold=new MaterialPropertyBlock();
            gold.SetColor("_Tint",new Color(2.4f,1.75f,.44f,2.4f));
            cannon.GetComponent<Renderer>().SetPropertyBlock(gold);
            cannon.gameObject.SetActive(false);
            flying=Prop(heldMesh,"Release",show);
            flying.gameObject.SetActive(false);
            var mount=new GameObject("Paw strike"){layer=gameObject.layer}.transform;
            mount.SetParent(warning.root,false);
            paw=mount;
            var pad=Prop(pawMesh,"Pad",paw);
            pad.localScale=Vector3.one*.46f;
            pad.localPosition=Vector3.down*.245f;
            // Original clip turns a paw from presentation to palm-down.
            pad.localRotation=Quaternion.identity;
            paw.gameObject.SetActive(false);
            InitSound();
            UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=RenderField;
        }
        void OnDisable()
        {
            Chant(false,0);
            if(sceneEffects && show)show.gameObject.SetActive(false);
        }
        void OnEnable()
        {
            if(sceneEffects && show)show.gameObject.SetActive(true);
        }
        void DisposeEffects()
        {
            if(sceneEffects)UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=RenderField;
            if(show)Destroy(show.gameObject);
            if(stickers)Destroy(stickers);
            if(clips!=null)foreach(var clip in clips)if(clip)Destroy(clip);
            if(hasProps && --effectUsers==0)
            {
                Destroy(heldMesh);Destroy(looseMesh);Destroy(pawMesh);Destroy(slabMesh);
                heldMesh=looseMesh=pawMesh=slabMesh=null;
            }
        }
        void ShowBrick(Transform root,Transform palm,int sign,float size)
        {
            if(size<=0)
            {
                if(root.gameObject.activeSelf)root.gameObject.SetActive(false);
                return;
            }
            if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
            float wave=time*3.4f+sign;
            root.SetPositionAndRotation(palm.position+transform.up*(.172f+.017f*Sin(wave))*transform.lossyScale.y,
                transform.rotation*Quaternion.Euler(4*Cos(wave),sign*10*Sin(wave*.5f),4*Sin(wave)));
            root.localScale=Vector3.one*(1.46f*size);
        }
        void Hands(float amount)
        {
            float grow=slot<0?1:time-shotTime<ReleaseAt?1:SmoothStep(0,1,InverseLerp(.29f,.44f,time-shotTime));
            // Let the wrists swing freely. Summon both bricks again as he settles.
            if(skill!=5 || time-cast>.46f)amount*=1-Ease(.18f,.82f,Max(stride,air));
            ShowBrick(holderL,leftPalm,1,amount*(leftShot?grow:1));
            ShowBrick(holderR,rightPalm,-1,amount*(leftShot?1:grow));
        }
        void PreviewEffects(int pose,float age)
        {
            board.gameObject.SetActive(pose==5);
            Hands(pose==3 || pose==5?0:1);
            if(pose<0 && !show)return;
            InitStage(false);
            bool start=pose!=previousPreview||age<previewAge;
            float dt=start?age:age-previewAge;
            previousPreview=pose;
            previewAge=age;
            if(start)
            {
                foreach(var effect in particleCues)if(effect.Active)effect.Stop();
                ParticleCue clip=pose==0?release:pose==1?brine:pose==2?recall:pose==3?crash:null;
                if(clip==null)return;
                clip.root.localScale=Vector3.one*(pose==3?.36f:pose==0?.43f:.8f);
                clip.Play(transform.position,transform.rotation);
            }
            if(pose>=0)foreach(var track in particleCues)track.Tick(dt);
        }

        // One bounded instance stream for 4,096 loose bricks plus a charged
        // boulder. Camera callbacks include paused workshop and orbit captures.
        sealed class Stream
        {
            const int BatchSize=1023;
            readonly Matrix4x4[][] chunks=new Matrix4x4[(2*BattlePlayer.FieldLimit+BatchSize-1)/BatchSize][];
            public int count;
            public void Add(Vector3 pos,Quaternion rot,float size,float depth=1)
            {
                int batch=count/BatchSize;
                var matrices=chunks[batch]??=new Matrix4x4[BatchSize];
                matrices[count%BatchSize]=Matrix4x4.TRS(pos,rot,new Vector3(size,size,size*depth));
                count++;
            }
            public void Draw(Camera cam,Mesh mesh,int layer)
            {
                for(int i=0;i<count;i+=BatchSize)
                    Graphics.DrawMeshInstanced(mesh,0,ink,chunks[i/BatchSize],Min(BatchSize,count-i),null,
                        UnityEngine.Rendering.ShadowCastingMode.Off,true,layer,cam,UnityEngine.Rendering.LightProbeUsage.Off);
            }
        }
        readonly Stream bricks=new Stream(),crater=new Stream(),shell=new Stream();
        void RenderField(UnityEngine.Rendering.ScriptableRenderContext context,Camera cam)
        {
            if(!this || !isActiveAndEnabled || !cam || !SystemInfo.supportsInstancing ||
                (cam.cullingMask & (1<<gameObject.layer))==0)return;
            bricks.Draw(cam,looseMesh,gameObject.layer);
            crater.Draw(cam,slabMesh,gameObject.layer);
            shell.Draw(cam,heldMesh,gameObject.layer);
        }
        // Equal-area spiral, with deeper layers underneath the visible shell.
        static Vector3 Spiral(int i,int count)
        {
            float y=1-2*(i+.5f)/count;
            float a=i*2.39996323f,r=Sqrt(Max(0,1-y*y));
            return new Vector3(r*Cos(a),y,r*Sin(a));
        }
        static Vector3 Point(System.Numerics.Vector2 v,float y)=>new Vector3(v.X,y,v.Y);
        Vector3 Store(Vector3 origin,float radius)=>origin+Vector3.up*(3.24f+radius+.065f*Sin(time*3));
        static Vector3 Piece(Vector3 d,float radius,int index)
        {
            float depth=index%5==0?.54f:index%3==0?.81f:1;
            return d*radius*depth;
        }
        int rainFirst=-1,rainEnd,scatterFirst=-1,scatterEnd;
        float rainTime;
        Vector3 impact,rainStart;
        Quaternion rainRotation;
        // Fill the rectangular shell from the inside out. Each new course
        // spirals inward before it locks to the same transform as the core.
        static Vector3Int[] Kiln()
        {
            var slots=new System.Collections.Generic.List<Vector3Int>();
            for(int x=-2;x<=2;x++)
            for(int y=-2;y<=2;y++)
            for(int z=-2;z<=2;z++)
                if(x!=0 || y!=0 || z!=0)slots.Add(new Vector3Int(x,y,z));
            slots.Sort((a,b)=>a.sqrMagnitude.CompareTo(b.sqrMagnitude));
            return slots.ToArray();
        }
        static readonly Vector3Int[] courses=Kiln();
        void Furnace(BattlePlayer p)
        {
            shell.count=0;
            bool hold=p.StormCharge>0 && p.Hp>0;
            float travel=Clamp01((84-p.StormTicks)/44f);
            bool fly=rainFirst>=0 && travel<1;
            cannon.gameObject.SetActive(hold || fly);
            if(!hold && !fly){jet.Follow(false,cannon.position,true);return;}
            float power=(hold?p.StormCharge:p.StormPower)/(float)BattlePlayer.FullStorm;
            var rot=hold?transform.rotation:rainRotation;
            var center=hold?transform.position+rot*new Vector3(.65f,1.64f+.38f*power+.05f*Sin(6*time),.87f):
                Vector3.Lerp(rainStart,impact,travel)+Vector3.up*Sin(PI*travel)*.85f;
            rot*=Quaternion.Euler(hold?7*Sin(time*4):360*travel,0,hold?-9:0);
            cannon.SetPositionAndRotation(center,rot);
            cannon.localScale=Vector3.one*(2.38f+power*1.4f+.08f*Sin(31*time));
            jet.Follow(true,center,true);
            float progress=power*(courses.Length+21);
            for(int i=0;i<courses.Length && i<progress;i++)
            {
                float free=hold?1-SmoothStep(0,1,Clamp01((progress-i)/21)):0;
                var c=courses[i];
                var pin=new Vector3(.248f*c.x,.112f*c.y,.148f*c.z);
                float a=i*2.4f+free*4;
                var offset=pin+free*new Vector3(1.55f*Cos(a),1.45f*Sin(a),.65f*Sin(3*a));
                shell.Add(center+rot*offset,rot*Quaternion.Euler(360*free,180*free,0),1.01f-.67f*free);
            }
        }
        BattlePlayer cachedPlayer;
        int cachedRevision,cachedCount;
        float cachedDeck;
        void Masonry(BattlePlayer p)
        {
            crater.count=0;
            float recallT=p.BrickRecall>0?1-p.BrickRecall/(float)BattlePlayer.RecallTicks:0;
            int n=p.FieldCount;
            if(p.BrickRecall>0 || n==0 && p.StormTicks==0)rainFirst=scatterFirst=-1;
            if(p.StormTicks>0 && rainFirst>=0 && rainEnd<p.StormCount)
            {
                rainFirst=Min(rainFirst,Max(0,n-p.StormCount));
                rainEnd=Max(rainEnd,n);
            }
            Furnace(p);
            float radius=.22f+.22f*Pow(n,1f/3);
            float rockScale=p.BrickRecall>0 && n>0?RockScale(n):1;
            var overhead=Store(transform.position,radius);
            var turn=Quaternion.Euler(0,100*time,0);
            // A resting field is already in world coordinates. Keep the GPU
            // instance matrices until points, floor or animation change.
            bool settled=p.BrickRecall==0 && p.BoulderCount==0 &&
                (rainFirst<0 || time-rainTime>=1.82f) &&
                (scatterFirst<0 || time-shotTime>=.48f) && slot<0;
            if(settled && cachedPlayer==p && cachedRevision==p.FieldRevision &&
                cachedCount==n && cachedDeck==p.Deck)return;
            cachedPlayer=settled?p:null;
            cachedRevision=p.FieldRevision;cachedCount=n;cachedDeck=p.Deck;
            bricks.count=0;
            for(int i=0;i<n;i++)
            {
                if(i==slot && time-shotTime<.45f && p.BrickRecall==0)continue;
                Vector3 pos=Point(p.BrickPoints[i],p.Deck+.068f);
                float angle=i*137.508f;
                var facing=Quaternion.Euler(0,angle,0);
                float scale=1.33f;
                float depth=1;
                // Align each course, including both end bricks. Quantised guest
                // endpoints can drift by up to a centimetre along each axis.
                if(n>=5)
                {
                    int mid=Clamp(i,1,n-2);
                    var span=p.BrickPoints[mid+1]-p.BrickPoints[mid-1];
                    if(Abs(span.LengthSquared()-.1936f)>.016f)
                    {
                        mid=i+2<n?i+1:mid;
                        span=p.BrickPoints[mid+1]-p.BrickPoints[mid-1];
                        if(Abs(span.LengthSquared()-.1936f)>.016f && i>=2)
                            span=p.BrickPoints[i]-p.BrickPoints[i-2];
                    }
                    if(Abs(span.LengthSquared()-.1936f)<.016f)
                    {
                        facing=Quaternion.Euler(0,Atan2(-span.Y,span.X)*Rad2Deg,0);
                        scale=.95f;
                        depth=Lerp(1.93f,1,Clamp01(recallT*2));
                    }
                }
                if(rainFirst>=0 && i>=rainFirst && i<rainEnd && time-rainTime<1.82f)
                {
                    float t=Clamp01((time-rainTime-(44+20*((i-rainFirst)%3))/60f)/.4f);
                    if(t<=0)continue;
                    pos=Vector3.Lerp(impact,pos,t)+Vector3.up*(Sin(PI*t)*(.4f+i%11*.14f));
                    facing*=Quaternion.Euler(360*t,0,0);
                    scale*=.5f+.5f*t;
                }
                if(scatterFirst>=0 && i>=scatterFirst && i<scatterEnd && time-shotTime<.48f)
                {
                    float age=time-shotTime;
                    if(age<ReleaseAt)continue;
                    float t=Clamp01((age-ReleaseAt)/.128f),spread=Clamp01((age-.303f)/.177f);
                    float a=i*2.4f;
                    var fan=(transform.right*Cos(a)+Vector3.up*Sin(a))*(.68f*Sin(PI*t));
                    pos=Vector3.Lerp(Vector3.Lerp(startShot,endShot,t)+fan,pos,spread)+
                        Vector3.up*(.56f*Sin(PI*spread));
                    facing*=Quaternion.Euler(360*(t+spread),0,0);
                    scale*=.56f+.44f*spread;
                }
                if(p.BrickRecall>0)
                {
                    float t=SmoothStep(0,1,Clamp01(recallT*1.15f-.013f*(i%11)));
                    Vector3 d=Spiral(i,n);
                    pos=Vector3.Lerp(pos,overhead+turn*Piece(d,radius,i),t)+
                        Sin(PI*t)*(Vector3.up*(.55f+(i%7)*.12f)+transform.right*d.x);
                    facing=Quaternion.Slerp(facing,turn*Quaternion.LookRotation(d),t);
                    scale=Lerp(scale,rockScale,t);
                }
                bricks.Add(pos,facing,scale,depth);
            }
            n=p.BoulderCount;
            if(n<=0)return;
            var target=Point(p.BoulderPoint,p.Deck+.12f);
            if(p.BlastTicks>0)
            {
                Fracture(target,p.BlastRadius,p.BlastTicks);
                return;
            }
            radius=p.BoulderRadius;
            rockScale=RockScale(n);
            overhead=Store(transform.position,radius);
            if(p.BoulderTicks>0)
            {
                float t=1-p.BoulderTicks/(float)BattlePlayer.FlightTicks;
                var start=Store(Point(p.BoulderOrigin,p.Deck),radius);
                overhead=Vector3.Lerp(start,target,t)+Vector3.up*Sin(PI*t)*(2.25f+radius);
                turn=Quaternion.Euler(540*t,100*time,0);
            }
            for(int i=0;i<n;i++)
            {
                Vector3 d=Spiral(i,n);
                bricks.Add(overhead+turn*Piece(d,radius,i),turn*Quaternion.LookRotation(d),rockScale);
            }
        }
        static float RockScale(int n)=>Clamp(7.5f/Pow(n,.2f),1.4f,4.1f);
        void Fracture(Vector3 center,float radius,int ticks)
        {
            float t=1-ticks/(float)BattlePlayer.ImpactTicks;
            float rise=SmoothStep(0,1,Clamp01(t*5))*(1-SmoothStep(0,1,InverseLerp(.52f,1,t)));
            for(int i=0;i<32;i++)
            {
                float a=i*PI/16;
                Vector3 outwards=new Vector3(Cos(a),0,Sin(a));
                var orientation=Quaternion.LookRotation(outwards);
                float noise=Sin(i*4.1f);
                var lip=center+outwards*(radius*(.72f+.056f*noise))-Vector3.up*(.12f+.033f*radius*noise);
                crater.Add(lip,orientation*Quaternion.Euler(-28-21*Sin(a*7),15*noise,29*noise),
                    (.214f+.049f*Cos(a*9))*radius*rise);
                var fragment=center+outwards*radius*t*(.81f+.3f*Sin(i*3))+
                    Vector3.up*Sin(PI*t)*(1.4f+.13f*radius+.7f*Cos(i*2.7f));
                bricks.Add(fragment,orientation*Quaternion.Euler(718*t,i*15,0),rise*(1.3f+.17f*radius));
            }
        }

        void Throw(BattlePlayer p)
        {
            if(slot<0)return;
            float age=time-shotTime;
            if(age<ReleaseAt)return;
            if(!flying.gameObject.activeSelf)
            {
                startShot=(leftShot?leftPalm:rightPalm).position+transform.up*.17f;
                flying.gameObject.SetActive(true);
                release.Play(startShot,Quaternion.LookRotation(forward));
                Slide();
            }
            float t=Clamp01((age-ReleaseAt)/.128f);
            var point=Vector3.Lerp(startShot,endShot,t)+Vector3.up*(.9f*t*(1-t));
            if(t>=1)
            {
                if(!contact)
                {
                    hit.Play(endShot,transform.rotation);
                    if(powerShot)heavy.Play(endShot,transform.rotation);
                    contact=true;
                }
                point.y=Lerp(endShot.y,shotDeck+.07f,InverseLerp(.303f,.45f,age));
            }
            flying.SetPositionAndRotation(point,transform.rotation*Quaternion.Euler(360*t,0,0));
            flying.localScale=Vector3.one*1.46f;
            if(age>=.45f || p.BrickRecall>0 || p.Hp<=0)
            {
                slot=-1;
                flying.gameObject.SetActive(false);
            }
        }
        void Barrage(BattlePlayer p)
        {
            int ticks=p.PawTicks;
            if(ticks==0 && lastPaw==0)return;
            var target=Point(p.PawPoint,p.Deck+.065f);
            if(ticks>lastPaw)
            {
                warning.Play(target,forward.sqrMagnitude>0?Quaternion.LookRotation(forward):transform.rotation);
                channel.Play(transform.position,transform.rotation);
                if(song.clip && song.isActiveAndEnabled)
                {
                    song.time=(BattlePlayer.PawDuration-ticks)/60f;
                    song.Play();
                }
            }
            if(ticks<lastPaw)
            {
                for(int i=0;i<BattlePlayer.PawCount;i++)
                {
                    int threshold=i*BattlePlayer.PawInterval;
                    if(lastPaw>threshold && ticks<=threshold)
                    {
                        crash.root.localScale=Vector3.one;
                        crash.Play(target,warning.root.rotation);
                        Cue(6);
                        break;
                    }
                }
            }
            if(ticks>0)
            {
                int strike=Min(BattlePlayer.PawCount-1,(ticks-1)/BattlePlayer.PawInterval);
                float phase=1-(ticks-strike*BattlePlayer.PawInterval)/(strike==BattlePlayer.PawCount-1?42f:BattlePlayer.PawInterval);
                paw.gameObject.SetActive(true);
                drop.SampleAnimation(paw.gameObject,.7f*phase);
                paw.localPosition+=Vector3.right*((strike%2==0?1:-1)*.48f);
            }
            else
            {
                paw.gameObject.SetActive(false);
                warning.Stop();
                channel.Stop();
            }
            lastPaw=ticks;
        }
        void ShowEffects(BattlePlayer p,float dt)
        {
            if(p==null){PreviewEffects(-1,0);return;}
            InitStage(true);
            Chant(p.StormCharge>=2 && p.Hp>0,p.StormCharge);
            if(effectSerial>serial || down && p.Hp>0 && p.TabDream==0)
            {
                foreach(var effect in particleCues)if(effect.Active)effect.Stop();
                slot=-1;lastPaw=lastBlast=0;
                paw.gameObject.SetActive(false);flying.gameObject.SetActive(false);
                song.Stop();
            }
            if(p.Hp<=0 && !down)
            {
                collapseCue.Play(transform.position,transform.rotation);
                slot=-1;
                flying.gameObject.SetActive(false);
            }
            if(owner && electro)
            {
                if(!p.Overdrive || p.Hp<=0){if(electro.isPlaying)electro.Stop();musicLive=false;}
                else
                {
                    // Give the original chime space before bringing the backing track up.
                    electro.volume=Lerp(.14f,.49f,SmoothStep(0,1,InverseLerp(.48f,1.85f,p.MusicAge)));
                    if(!musicLive || p.TabDream>0 && !wasDream)
                    {
                        musicLive=true;
                        electro.time=Clamp(p.MusicAge,0,9.98f);
                        electro.Play();
                        if(p.MusicAge<.8f && totem.clip && totem.isActiveAndEnabled)
                        {
                            totem.time=0;
                            totem.Play();
                        }
                    }
                }
            }
            if(p.TabDream>0 && !wasDream)
            {
                reviveCue.Play(transform.position,transform.rotation);
                if(owner && p.TabDream>570)Say(5);
            }
            down=p.Hp<=0;
            wasDream=p.TabDream>0;
            if(effectSerial!=serial)
            {
                effectSerial=serial;
                var facing=Quaternion.LookRotation(forward.sqrMagnitude>0?forward:transform.forward);
                if(skill==1)
                {
                    ignition.Play(origin+Vector3.up*1.6f,facing);
                    rainFirst=Max(0,p.FieldCount-p.StormCount);
                    rainEnd=p.FieldCount;rainTime=time;
                    rainRotation=facing;
                    rainStart=cannon.gameObject.activeSelf?cannon.position:origin+Vector3.up*1.65f+forward*.75f;
                    impact=Point(p.StormCenter,p.Deck+.44f);
                }
                if(skill==2)
                {
                    brine.Play(origin,facing);
                }
                if(skill==3)
                {
                    if(launch)
                    {
                        release.Play(Store(transform.position,p.BoulderRadius),facing);
                        Cue(4);
                    }
                    else recall.Play(transform.position,facing);
                    slot=-1;flying.gameObject.SetActive(false);
                }
                if(skill==6){Slide();if(!chanting)Say(6);}
                else if(skill==5 && !down)
                {
                    slot=Max(0,p.FieldCount-BattlePlayer.AutoPieces);
                    scatterFirst=slot+1;scatterEnd=p.FieldCount;
                    contact=false;
                    shotTime=cast;leftShot=throwingSide>0;
                    endShot=Point(p.ShotPoint,p.ShotHeight);
                    shotDeck=p.Deck;
                    powerShot=p.Combo%3==0;
                    flying.gameObject.SetActive(false);
                }
                else if(skill>0)
                {
                    if(skill!=2)Cue(skill);
                    if(skill==1 && p.StormPower>=BattlePlayer.HoldThreshold && call){call.clip=shout;call.Play();}
                    else if(skill<=4 && !launch)Say(skill);
                }
            }
            Throw(p);
            bool ride=p.SurfTicks>0 && !down;
            board.gameObject.SetActive(ride);
            if(ride)board.localRotation=Quaternion.Euler(3*Sin(time*7),0,4*Sin(time*5));
            wake.Follow(ride,board.position-transform.forward*.27f,true);
            bool dancing=p.Overdrive && (skill!=5 || time-cast>.46f) && !p.BoulderReady;
            Hands(down || dancing || ride && skill!=5 || p.StormCharge>0 || p.StormTicks>54 || p.PawTicks>0 || p.BrickRecall>0?0:1);
            trail.Follow(flying.gameObject.activeSelf && !contact,flying.position,true);
            mortar.Follow(!down && !p.Overdrive,transform.position);
            buff.root.localScale=Vector3.one*(1+IdolBeat.Pulse(p.MusicAge)*.72f);
            buff.Follow(!down && p.Overdrive,transform.position);
            if(recall.Active)recall.root.position=transform.position;
            if(channel.Active)channel.root.position=transform.position;
            if(p.Hp>0 && p.BrickRecall==0 && priorRain>p.StormTicks &&
                (priorRain>40 && p.StormTicks<=40 || priorRain>20 && p.StormTicks<=20 || p.StormTicks==0))
            {
                showerHit.Play(Point(p.StormCenter,p.Deck+.25f),Quaternion.identity);
                Slide();
            }
            priorRain=p.StormTicks;
            Barrage(p);
            if(p.BlastTicks>lastBlast)
            {
                var target=Point(p.BoulderPoint,p.Deck+.13f);
                rupture.root.localScale=Vector3.one*Clamp(p.BlastRadius/3,.9f,4.5f);
                rupture.Play(target,transform.rotation);
                Cue(6);
            }
            lastBlast=p.BlastTicks;
            Masonry(p);
            CastMarks(p);
            foreach(var track in particleCues)track.Tick(dt);
        }
        AudioSource song,totem,electro,call,sustain;
        AudioClip onset,shout;
        bool chanting;
        void Chant(bool held,int ticks)
        {
            if(!sustain)return;
            if(held && !chanting)
            {
                call.Stop();
                call.clip=onset;
                double start=AudioSettings.dspTime+.03;
                call.PlayScheduled(start);
                sustain.PlayScheduled(start+onset.samples/(double)onset.frequency);
            }
            if(held)sustain.pitch=1+.075f*InverseLerp(52,BattlePlayer.FullStorm,ticks)+.012f*Sin(time*33);
            else if(chanting){call.Stop();sustain.Stop();}
            chanting=held;
        }
        bool musicLive;
        void Say(int index)
        {
            if(!owner || !call || !call.isActiveAndEnabled)return;
            call.clip=Resources.Load<AudioClip>(FxPath+(index==6?"ChanSurf":"Chan"+index));
            call.Play();
        }
        AudioSource voice;
        AudioClip[] clips;
        readonly AudioClip[] slides=new AudioClip[3];
        int slideTake;
        void Slide()
        {
            var sample=slides[slideTake];
            slideTake=(slideTake+1)%slides.Length;
            if(!sample || sample.loadState!=AudioDataLoadState.Loaded){Cue(5);return;}
            if(voice.isActiveAndEnabled)voice.PlayOneShot(sample,.78f);
        }
        void InitSound()
        {
            if(owner)
            {
                electro=gameObject.AddComponent<AudioSource>();
                electro.playOnAwake=false;electro.volume=.49f;
                electro.clip=Resources.Load<AudioClip>(FxPath+"Electro");
                call=gameObject.AddComponent<AudioSource>();call.playOnAwake=false;call.volume=.88f;
                onset=Resources.Load<AudioClip>(FxPath+"ChanRise");
                shout=Resources.Load<AudioClip>(FxPath+"ChanStorm");
                sustain=gameObject.AddComponent<AudioSource>();
                sustain.playOnAwake=false;sustain.loop=true;sustain.volume=.8f;
                sustain.clip=Resources.Load<AudioClip>(FxPath+"ChanHold");
            }
            voice=gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            voice.spatialBlend=1;voice.minDistance=6;voice.maxDistance=27;
            totem=gameObject.AddComponent<AudioSource>();
            totem.playOnAwake=false;totem.spatialBlend=0;totem.priority=8;
            totem.clip=Resources.Load<AudioClip>("ZombieBrick/Totem");
            song=gameObject.AddComponent<AudioSource>();
            song.playOnAwake=false;song.spatialBlend=owner?0:1;
            song.minDistance=4;song.maxDistance=20;song.volume=owner?.82f:.44f;
            song.clip=Resources.Load<AudioClip>(FxPath+"Nya");
            clips=new AudioClip[7];
            for(int i=0;i<slides.Length;i++)
            {
                var slide=slides[i]=Resources.Load<AudioClip>("ZombieBrick/Slide"+i);
                if(slide && slide.loadState==AudioDataLoadState.Unloaded)slide.LoadAudioData();
            }
            for(int i=1;i<7;i++)clips[i]=Sound(i);
        }
        void Cue(int id)
        {
            if(id>0 && id<clips.Length && voice.isActiveAndEnabled)
                voice.PlayOneShot(clips[id],id==5?.42f:.61f);
        }
        // Original short one-shots: paw chirrup, tab chimes, returning clinks,
        // rising spell, ripping mortar and falling masonry. No Unity random state.
        static AudioClip Sound(int id)
        {
            const int rate=24000;
            float length=id==2?1.1f:id==5?.29f:id==3?.49f:.72f;
            int n=(int)(length*rate);
            var data=new float[n];
            float last=0,phase=0;
            var random=new System.Random(2030+id);
            for(int k=0;k<n;k++)
            {
                float t=k/(float)rate;
                float noise=(float)random.NextDouble()*2-1;
                last=Lerp(last,noise,.28f);
                float s;
                if(id==1)
                {
                    phase+=2*PI*(390+420*Sin(PI*Clamp01(t*2.5f)))/rate;
                    s=(.38f*Sin(phase)+.18f*Sin(phase*2.02f)+.11f*Sin(phase*3))*Sin(PI*Clamp01(t*2.5f));
                    s+=.56f*last*Exp(-6*t);
                }
                else if(id==3 || id==4)
                {
                    phase+=2*PI*(id==3?370+1620*t*t:64+305*t*t)/rate;
                    s=(.25f*Sin(phase)+.29f*Sin(phase*1.49f)+last*.56f)*Sin(PI*t/length);
                }
                else
                {
                    float drop=id==5?147:49;
                    s=(.56f*Sin(2*PI*(drop*t+3*(1-Exp(-47*t))))+last*.92f)*Exp(-(id==5?22:6)*t);
                    s+=noise*.35f*Exp(-72*Repeat(t,.052f))*Exp(-6*t);
                    if(id==2)
                    {
                        for(int j=0;j<4;j++)
                        {
                            float u=t-.052f*j;
                            if(u>0)s+=.27f*Sin(2*PI*u*587*Pow(2,j*.33f))*Exp(-6*u);
                        }
                    }
                }
                data[k]=Clamp(s,-1,1)*Clamp01(t*550)*Clamp01((length-t)*32);
            }
            var sample=AudioClip.Create("Zombie Brick "+id,n,1,rate,false);
            sample.SetData(data,0);
            return sample;
        }
    }
}
