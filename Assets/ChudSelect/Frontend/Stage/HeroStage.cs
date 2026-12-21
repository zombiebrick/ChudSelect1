using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ChudSelect.Champions.Broccosloan;
using ChudSelect.Champions.Kacper;
using Crick=ChudSelect.Champions.Crickykaiser;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace ChudSelect.Frontend
{
    // The camera looks towards -Z so all five gameplay models face the viewer.
    // No scene lighting, post stack or gameplay controller enters the portrait.
    public sealed class HeroStage : IDisposable
    {
        readonly int layer;
        readonly bool faceOnly;
        readonly GameObject root;
        readonly Camera view;
        readonly Transform deck;
        readonly RenderTexture image;
        readonly List<Object> owned=new List<Object>();
        readonly Dictionary<string,Portrait> cast=new Dictionary<string,Portrait>();
        Portrait current;
        float elapsed,angle;

        public Texture Image=>image;

        public HeroStage(int slot=0,bool faceOnly=false)
        {
            this.faceOnly=faceOnly;
            layer=faceOnly?30:28;
            root=new GameObject(faceOnly?"ARAM • Portrait":"Lobby • Reliquary");
            root.transform.position=faceOnly?new Vector3(1024+40*slot,0,1024):new Vector3(180+40*slot,0,180);
            view=Node("Lobby portrait",root.transform).gameObject.AddComponent<Camera>();
            int side=faceOnly?256:slot==0?Clamp(Screen.height,800,2048) / 4 * 4:800;
            image=new RenderTexture(side,side,24,RenderTextureFormat.ARGB32) { name="Champion podium",antiAliasing=2 };
            image.Create();
            view.targetTexture=image;
            view.orthographic=true;
            view.clearFlags=CameraClearFlags.SolidColor;
            view.backgroundColor=Color.clear;
            view.cullingMask=1<<layer;
            view.nearClipPlane=.1f;
            view.farClipPlane=31;
            view.allowHDR=false;
            view.depth=-12;
            view.useOcclusionCulling=false;
            view.transform.localRotation=Quaternion.Euler(faceOnly?5:10,180,0);
            if(faceOnly)return;
            deck=Node("Gilt and garnet",root.transform);
            Surface(deck,Platform(),"StageDais");
            var mist=Node("Lantern dust",deck);
            mist.localRotation=view.transform.localRotation;
            mist.localPosition=Vector3.up*1.05f+view.transform.forward*5;
            var quad=new Mesh();
            quad.vertices=new[]{new Vector3(-2,-2),new Vector3(2,-2),new Vector3(2,2),new Vector3(-2,2)};
            quad.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
            quad.triangles=new[]{0,1,2,0,2,3};
            Surface(mist,quad,"StageMist");
        }

        Transform Node(string name,Transform parent)
        {
            var go=new GameObject(name) { layer=layer };
            go.transform.SetParent(parent,false);
            return go.transform;
        }

        void Surface(Transform tr,Mesh mesh,string shader)
        {
            var mat=new Material(Resources.Load<Shader>(shader));
            if(shader=="StageMist")CombatArt.Bind(mat);
            owned.Add(mesh);
            owned.Add(mat);
            tr.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=tr.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;
        }

        static Mesh Platform()
        {
            var p=new List<Vector3>();
            var uv=new List<Vector2>();
            var ix=new List<int>();
            float radius=0,y=0;
            void Band(float next,float drop,int finish)
            {
                const int segments=160;
                for(int j=0;j<=segments;j++)
                {
                    float a=j*PI*2/segments;
                    Vector3 unit=new Vector3(Sin(a),0,Cos(a));
                    int k=p.Count;
                    p.Add(unit*radius+Vector3.up*y);
                    p.Add(unit*next+Vector3.up*drop);
                    uv.Add(Vector2.right*finish);
                    uv.Add(Vector2.right*finish);
                    if(j==segments) break;
                    ix.Add(k); ix.Add(k+1); ix.Add(k+2);
                    ix.Add(k+2); ix.Add(k+1); ix.Add(k+3);
                }
                radius=next; y=drop;
            }
            Band(1.115f,0,0);
            Band(1.15f,0,2);
            Band(1.175f,0,4);
            Band(1.205f,.012f,1);
            Band(1.24f,.012f,4);
            Band(1.27f,0,1);
            Band(1.27f,-.022f,1);
            Band(1.24f,-.026f,2);
            Band(1.24f,-.16f,3);
            Band(1.285f,-.169f,1);
            Band(1.35f,-.18f,4);
            Band(1.36f,-.21f,1);
            Band(1.32f,-.234f,4);
            Band(1.17f,-.246f,2);
            Band(1.13f,-.292f,4);
            Band(.96f,-.303f,1);
            var mesh=new Mesh {name="Tide dial"};
            mesh.SetVertices(p); mesh.SetUVs(0,uv); mesh.SetTriangles(ix,0);
            return mesh;
        }

        public void Show(string id)
        {
            if(string.IsNullOrEmpty(id)) id="rat";
            if(!cast.TryGetValue(id,out var next))
            {
                next=new Portrait(id,Node(id,root.transform),owned,faceOnly);
                cast.Add(id,next);
            }
            if(current==next) return;
            current?.actor.gameObject.SetActive(false);
            current=next;
            current.actor.gameObject.SetActive(true);
            current.reset?.Invoke();
            current.selected=5;
            current.skill=0;
            angle=id=="rat"?-20:id=="crab"?-12:id=="pickle"?-12:14;
            if(faceOnly)angle*=.62f;
            Tick(0,0);
        }

        // Preview only. The gallery skips the player-controlled underground wait.
        public static void DanielPreview(RatCombat kit,int slot,float age)
        {
            kit.Combo=1;
            kit.Attack=slot==0?Math.Max(0,RatCombat.BiteDuration-age):0;
            kit.Plunge=slot==1?Math.Max(0,.45f-age):0;
            kit.Erupt=slot==1 && age>=.45f?Math.Max(0,.45f+.34f-age):0;
            kit.N.Drag=slot==2?Math.Max(0,1.8f-age):0;
            kit.N.Channel=slot==3?Math.Max(0,2-age):0;
        }

        // Menu preview only. No combat state, sound events or cooldowns are shared with a match.
        public void ActionPose(int skill)
        {
            if(current==null)return;
            current.skill=Clamp(skill,0,3);
            current.selected=.42f;
        }

        public void BenFace(Texture mask)
        {
            if(current==null || current.benFace==null)return;
            var texture=mask?mask:current.benNeutral;
            if(current.benFace.GetTexture("_BaseMap")!=texture)current.benFace.SetTexture("_BaseMap",texture);
        }
        public void Tick(float deltaTime,float rotationDelta)
        {
            if(current==null) return;
            float dt=Clamp(deltaTime,0,.08f);
            elapsed+=dt;
            angle+=rotationDelta;
            current.actor.localRotation=Quaternion.Euler(0,angle,0);
            current.selected+=dt;
            current.animate(elapsed,dt);
            if(faceOnly)
            {
                view.orthographicSize=current.radius;
                view.transform.position=current.actor.TransformPoint(current.centre)-view.transform.forward*12;
                return;
            }
            float units=current.units;
            deck.localScale=Vector3.one*units;
            view.orthographicSize=2*units*current.margin;
            view.transform.localPosition=Vector3.up*(1.105f*units)-view.transform.forward*12;
        }

        bool disposed;
        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            foreach(var portrait in cast.Values) portrait.release?.Invoke();
            if(!root)return;
            root.SetActive(false);
            foreach(var o in owned) if(o) Object.Destroy(o);
            view.targetTexture=null;
            image.Release();
            Object.Destroy(image);
            Object.Destroy(root);
        }

        sealed class Portrait
        {
            internal readonly Transform actor;
            internal readonly float units;
            internal readonly Vector3 centre;
            internal readonly float radius;
            internal Action<float,float> animate;
            internal Action reset,release;
            internal Material benFace;
            internal Texture benNeutral;
            // Only an explicit ability preview starts the action clock.
            internal float selected=5;
            internal int skill;
            float Age=>selected<.42f?5:selected-.42f;
            float Salute=>SmoothStep(0,1,Age/.31f)*(1-SmoothStep(0,1,(Age-.58f)/.47f));
            readonly Dictionary<string,Transform> parts=new Dictionary<string,Transform>();
            readonly Dictionary<string,Quaternion> rest=new Dictionary<string,Quaternion>();

            internal readonly float margin;
            public Portrait(string id,Transform tr,List<Object> owned,bool faceOnly)
            {
                margin=id=="pickle"?1.48f:id=="kaiser"?1.35f:1;
                actor=tr;
                switch(id)
                {
                    case "pickle":
                        var briar=new BriarRig(actor);
                        var pickle=new PickleCombat();
                        var demo=new BattlePlayer{Hp=1};
                        var ward=new CanopyWard(actor,null,0,false);
                        animate=(t,dt)=>{
                            pickle.Tick=(long)(60*t);
                            pickle.Duration=skill==0?200.0/60:2.45;
                            pickle.Elapsed=Age;
                            pickle.GalleryPose((int)(Age*60),skill);
                            float recover=skill==0?200f/60-.31f:2.14f;
                            actor.localScale=Vector3.one*(.79f-.19f*SmoothStep(0,1,Age/.26f)*(1-SmoothStep(0,1,(Age-recover)/.38f)));
                            briar.Pose(pickle,0,0,false);
                            if(!faceOnly)
                            {
                                demo.X=actor.position.x;demo.Z=actor.position.z;
                                float before=demo.Canopy;
                                demo.Canopy=skill==2?Max(0,3-Age):0;
                                demo.Bark=demo.Canopy;
                                if(skill==2 && before>0 && demo.Canopy==0)demo.Burst++;
                                ward.Sample(demo,actor.position,dt);
                            }
                        };
                        release=()=>{ward.Dispose();briar.Dispose();};
                        break;
                    case "crab":
                        var pose=new KacperPose(actor);
                        var crab=new KacperCombat();
                        animate=(t,dt)=>{crab.Tick=(int)(60*t); pose.Draw(crab,skill==1?"stamp":"ink",Age);
                            tr.localRotation*=Quaternion.Euler(0,(skill-1)*13*Salute,0);};
                        release=pose.Dispose;
                        break;
                    case "burger": Ben(); break;
                    case "zombiebrick":
                        var brick=actor.gameObject.AddComponent<ZombieBrickView>();
                        animate=(t,dt)=>brick.Preview(t,faceOnly || Age>=3?-1:skill,Age,faceOnly);
                        break;
                    case "kaiser": Lord(owned,faceOnly); break;
                    default: Daniel(owned); break;
                }
                animate(0,1/60f);
                var shader=Resources.Load<Shader>("StagePortrait");
                var remap=new Dictionary<Material,Material>();
                bool measured=false;
                var box=new Bounds();
                Bounds face=new Bounds();
                foreach(var node in actor.GetComponentsInChildren<Transform>(true)) node.gameObject.layer=tr.gameObject.layer;
                foreach(var r in actor.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode=ShadowCastingMode.Off;
                    if(id=="kaiser" || id=="zombiebrick")continue; // Regalia lights the portrait. The head pivot gives a stable crop.
                    var mats=r.sharedMaterials;
                    int faceSlot=-1;
                    for(int i=0;i<mats.Length;i++)
                    {
                        var original=mats[i];
                        if(faceOnly && ((id=="burger" && i==2) ||
                            (id=="rat" && original && original.name.Contains("Facial")) ||
                            (id=="pickle" && i==1) ||
                            (id=="crab" && r.name=="crabPhoto" && original && original.mainTexture)))
                            faceSlot=i;
                        if(id=="pickle" && original && (original.shader.name=="ChudSelect/BriarCloak" || original.shader.name=="ChudSelect/RootstockLeaf" || original.shader.name=="ChudSelect/Briar"))continue;
                        if(original && remap.TryGetValue(original,out var cached) && id!="burger")
                        {
                            mats[i]=cached;
                            continue;
                        }
                        var m=mats[i]=new Material(shader);
                        owned.Add(m);
                        if(original) remap[original]=m;
                        if(id=="rat" && original)
                        {
                            m.SetTexture("_BaseMap",original.GetTexture("_BaseMap"));
                            m.SetColor("_BaseColor",original.GetColor("_BaseColor"));
                            m.SetFloat("_Paint",original.GetFloat("_Paint"));
                        }
                        else if(id=="burger" && i==2)
                        {
                            benNeutral=Resources.Load<Texture2D>("Ben/Face");
                            if(r.name=="BenEveryday")benFace=m;
                            m.SetTexture("_BaseMap",benNeutral);
                            m.SetFloat("_Paint",0);
                        }
                        else if(id=="burger" && i==0 && r is SkinnedMeshRenderer)
                            m.SetTexture("_BaseMap",Resources.Load<Texture2D>("Ben/Twill"));
                        else if((id=="pickle" || id=="crab") && original && original.mainTexture)
                            m.SetTexture("_BaseMap",original.mainTexture);
                    }
                    r.sharedMaterials=mats;
                    if(!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    var bounds=r.bounds;
                    if(r is SkinnedMeshRenderer skin)
                    {
                        skin.updateWhenOffscreen=true;
                        var baked=new Mesh();
                        skin.BakeMesh(baked);
                        baked.RecalculateBounds();
                        var b=baked.bounds;
                        bounds=new Bounds(skin.transform.TransformPoint(b.center),Vector3.zero);
                        for(int j=0;j<8;j++)
                        {
                            var corner=Vector3.Scale(b.extents,new Vector3((j&1)==0?1:-1,(j&2)==0?1:-1,(j&4)==0?1:-1));
                            bounds.Encapsulate(skin.transform.TransformPoint(b.center+corner));
                        }
                        // Measure the facial material in the initial pose once, before
                        // adding yaw. Keep subsequent breathing and head motion visible.
                        if(faceSlot>=0 && faceSlot<baked.subMeshCount)
                        {
                            var indices=baked.GetTriangles(faceSlot);
                            var vertices=baked.vertices;
                            if(indices.Length>0)
                            {
                                face=new Bounds(skin.transform.TransformPoint(vertices[indices[0]]),Vector3.zero);
                                foreach(int index in indices)face.Encapsulate(skin.transform.TransformPoint(vertices[index]));
                            }
                        }
                        Object.Destroy(baked);
                    }
                    if(!measured) box=bounds;
                    else box.Encapsulate(bounds);
                    measured=true;
                }
                units=Clamp(Max(box.size.y/2.75f,box.size.x/3.35f),.48f,2.1f);
                // Keep the 3.5 m Royal Warden at stable scale through the mace flourish.
                if(id=="kaiser") units=1.41f;
                else if(id=="zombiebrick")units=.88f;
                else if(id=="pickle"){units=1.12f;actor.localPosition=Vector3.up*.01f;}
                else if(id=="burger"){units=1;actor.localPosition=Vector3.up*.01f;}
                else if(id!="rat" && measured) actor.localPosition=Vector3.up*(-box.min.y+.01f);
                if(faceOnly)
                {
                    radius=units*.73f;
                    Vector3 aim=box.center+Vector3.up*box.size.y*.23f;
                    if(id=="burger" && parts.TryGetValue("Head",out var head))
                    {
                        // Ben's render mesh has imported scale. The head pivot is
                        // already in world space and follows the idle clip.
                        aim=head.position+Vector3.up*.135f;
                        radius=.40f;
                    }
                    else if(id=="zombiebrick")
                    {
                        aim=actor.position+Vector3.up*1.988f;
                        radius=.333f;
                    }
                    else if(id=="kaiser" && parts.TryGetValue("Helm",out var helm))
                    {
                        aim=helm.position+Vector3.up*.12f;
                        radius=.55f;
                    }
                    else if(face.size.sqrMagnitude>.001f)
                    {
                        aim=face.center;
                        radius=Clamp(Max(face.size.x,face.size.y)*.97f,units*.44f,units*1.08f);
                    }
                    if(id=="pickle")
                    {
                        aim+=Vector3.up*radius*.37f;
                        radius*=.62f;
                    }
                    centre=actor.InverseTransformPoint(aim)-Vector3.up*.05f*radius;
                }
            }

            void Daniel(List<Object> owned)
            {
                var data=Resources.Load<StageDaniel>("StageDaniel");
#if UNITY_EDITOR
                if(!data) { data=StageDaniel.Collect(); owned.Add(data); }
#endif
                var model=Object.Instantiate(data.model,actor,false);
                var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
                skin.sharedMaterials=data.coat;
                if(skin.bounds.center.z>actor.position.z) model.transform.Rotate(0,180,0,Space.World);
                var animator=model.GetComponentInChildren<Animator>();
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                var actions=new RatActions(animator,data.actions);
                var tail=new RatTail(animator);
                var kit=new RatCombat(new RatTarget());
                animate=(t,dt)=>{
                    DanielPreview(kit,skill,Age);
                    actions.Sample(dt,0,kit);
                    tail.Simulate(dt,actor.eulerAngles.y*Deg2Rad);
                };
                reset=tail.Reset;
                release=actions.Dispose;
            }

            Transform Load(string path)
            {
                var model=Object.Instantiate(Resources.Load<GameObject>(path),actor,false);
                foreach(var bone in model.GetComponentsInChildren<Transform>(true))
                {
                    parts[bone.name]=bone;
                    rest[bone.name]=bone.localRotation;
                }
                return model.transform;
            }

            void Turn(string bone,float x,float y=0,float z=0)
            {
                if(!parts.TryGetValue(bone,out var b))return;
                b.localRotation=rest[bone];
                b.rotation=actor.rotation*Quaternion.Euler(x,y,z)*Quaternion.Inverse(actor.rotation)*b.rotation;
            }

            void Ben()
            {
                const string path="Ben/Tailored";
                var model=Load(path);
                var clips=Resources.LoadAll<AnimationClip>(path);
                AnimationClip FindBen(string suffix)=>Array.Find(clips,c=>c.name.EndsWith("BEN_"+suffix));
                var idle=FindBen("Idle");
                var poses=new[]{idle,FindBen("Chud"),FindBen("Alarm"),FindBen("Launch")};
                var firing=FindBen("Fire");
                var everyday=parts["BenEveryday"].GetComponent<SkinnedMeshRenderer>();
                var glide=parts["BenGlider"].GetComponent<SkinnedMeshRenderer>();
                everyday.sharedMaterials=glide.sharedMaterials=new Material[3];
                var axis=parts["Arm1"].position-parts["Arm-1"].position;
                var dir=Vector3.ProjectOnPlane(parts["Vintage"].position-parts["Arm-1"].position,axis);
                dir.y=0;
                model.rotation=Quaternion.FromToRotation(dir,Vector3.forward)*model.rotation;
                var facing=model.localRotation;
                var home=model.localPosition;
                parts["Treat"].gameObject.SetActive(false);
                animate=(t,dt)=>{
                    glide.enabled=skill==3 && Age<1.5f;
                    everyday.enabled=!glide.enabled;
                    var clip=skill>=0 && skill<poses.Length && Age<.8f?poses[skill]:glide.enabled?firing:idle;
                    if(!clip)return;
                    float at=clip==idle?t%clip.length:clip==firing?Age%clip.length:Age*clip.length/.8f;
                    clip.SampleAnimation(model.gameObject,at);
                    if(skill==0 && Age<.8f)
                    {
                        float weight=SmoothStep(0,1,Min(Age,.8f-Age)*9);
                        float pulse=Sin(Age*10*PI);
                        parts["Spine"].rotation=Quaternion.AngleAxis((16+2*pulse)*weight,actor.right)*parts["Spine"].rotation;
                        parts["Head"].rotation=Quaternion.AngleAxis((-15-5*pulse)*weight,actor.right)*parts["Head"].rotation;
                    }
                    // FBX pose takes can carry the last preview morph. Gallery and
                    // portrait always start with the unmodified photographic face.
                    var skin=glide.enabled?glide:everyday;
                    for(int k=0;k<skin.sharedMesh.blendShapeCount;k++)skin.SetBlendShapeWeight(k,0);
                    model.localRotation=facing;model.localPosition=home;
                };
            }

            void Lord(List<Object> owned,bool faceOnly)
            {
                var metal=new Material(Resources.Load<Shader>("Kaiser/Regalia"));
                owned.Add(metal);
                metal.SetColor("_Tint",new Color(1,1,1,0));
                metal.SetTexture("_Forge",Resources.Load<Texture2D>("Kaiser/RoyalPatina"));
                metal.SetFloat("_Portrait",1);
                var rig=new Crick.IronMotion(actor,"Kaiser/RoyalWarden",metal);
                var style=new Crick.MogStyle(rig.Root);
                release=()=>{style.Dispose();rig.Release();};
                foreach(var bone in rig.Root.GetComponentsInChildren<Transform>(true))
                    if(bone.name=="Helm")parts["Helm"]=bone;
                var kit=new Crick.KaiserController();
                animate=(t,dt)=>{
                    float age=faceOnly?5:Age;
                    float cast=Clamp01(age/1.15f);
                    kit.Slam=skill==0?.92*(1-cast):0;
                    rig.Sip=skill==1 && age<3.2f?age/3.2f:-1;
                    rig.Flex=skill==2 && age<1.5f?age/1.5f:-1;
                    rig.Divine=rig.Flex>=0;
                    var cue=Crick.Cue.Swing;
                    float size=1-.19f*SmoothStep(0,1,age/.32f)*(1-SmoothStep(0,1,(age-1.01f)/.39f));
                    rig.Pose(actor.position,actor.forward,size,t,Vector3.zero,kit,-1,cue,cast);
                    style.Sample(rig.Sip,rig.Flex,rig.Divine,rig.CanCenter,rig.CanRotation);
                    metal.SetMatrix("_HeadSpace",rig.HeadSpace);
                };
            }
        }
    }
}
