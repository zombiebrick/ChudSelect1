using UnityEngine;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    // Only the connected base skin is instantiated during the Q-only revision.
    internal sealed class BriarRig
    {
        sealed class Link
        {
            public Transform bone;
            public Vector3[] pos, scale;
            public Quaternion[] rot;
            public int pod=-1;
            public string name;
        }
        readonly List<Object> owned=new List<Object>();
        T Own<T>(T item) where T:Object { owned.Add(item); return item; }
        readonly Link[] links;
        Matrix4x4 portraitBind;
        readonly Material paint,face,leaf;
        BinaryReader stream;
        int Int() => stream.ReadInt32();
        float F() => stream.ReadSingle();
        Vector3 Vec() => new Vector3(F(),F(),F());
        Quaternion Rotation() => new Quaternion(F(),F(),F(),F());
        Vector3[] Vectors(int count)
        {
            var a=new Vector3[count];
            for(int i=0;i<count;i++) a[i]=Vec();
            return a;
        }

        Link ReadLink(Transform root,int[] parents,int index)
        {
            var l=new Link{name=stream.ReadString()};
            l.bone=new GameObject(l.name).transform;
            l.bone.SetParent(root,false);
            parents[index]=Int();
            l.pos=Vectors(Int());
            for(int i=0;i<l.pos.Length;i++) l.pos[i].x*=-1;
            l.rot=new Quaternion[Int()];
            for(int i=0;i<l.rot.Length;i++) l.rot[i]=new Quaternion(F(),-F(),-F(),F());
            l.scale=Vectors(Int());
            if(l.name.StartsWith("Pod")) l.pod=int.Parse(l.name.Substring(3));
            return l;
        }

        ThornArmor armor;
        SkinnedMeshRenderer body;
        readonly BackTendrils tendrils;
        readonly BriarCloak cloak;
        int idleTicks;
        float carryPhase;
        public float Holster => SmoothStep(0,1,InverseLerp(.24f,1,carryPhase));
        public int LeafContacts=>armor.Contacts;
        public bool TryTip(int seed,out Vector3 point)=>armor.TryTip(seed,out point);
        void ReadForm(string name,Transform[] bones,bool sword)
        {
            int n=Int();
            var mesh=Own(new Mesh{name=name,indexFormat=n<=65535?UnityEngine.Rendering.IndexFormat.UInt16:UnityEngine.Rendering.IndexFormat.UInt32});
            var rest=Vectors(n);
            mesh.vertices=rest;
            mesh.normals=Vectors(n);
            var colors=new Color[n];
            for(int i=0;i<n;i++) colors[i]=new Color(F(),F(),F());
            mesh.colors=colors;
            var uv=new Vector2[n];
            for(int i=0;i<n;i++) uv[i]=new Vector2(F(),F());
            mesh.uv=uv;
            var weights=new BoneWeight[n];
            for(int i=0;i<n;i++) weights[i]=new BoneWeight{
                boneIndex0=stream.ReadByte(),boneIndex1=stream.ReadByte(),boneIndex2=stream.ReadByte(),boneIndex3=stream.ReadByte()};
            for(int i=0;i<n;i++)
            {
                weights[i].weight0=F(); weights[i].weight1=F(); weights[i].weight2=F(); weights[i].weight3=F();
            }
            mesh.subMeshCount=sword ? 3 : 2;
            for(int slot=0;slot<3;slot++)
            {
                int count=Int();
                if(count==0) continue;
                int[] indices=new int[count];
                System.Buffer.BlockCopy(stream.ReadBytes(count*4),0,indices,0,count*4);
                mesh.SetTriangles(indices,slot,false);
            }
            int size=bones.Length;
            var bind=new Matrix4x4[size];
            for(int i=0;i<size;i++)
                for(int row=0;row<4;row++)
                    for(int col=0;col<4;col++) bind[i][row,col]=F();
            portraitBind=bind[26];
            armor=new ThornArmor(bones[size-1],paint,bones,bind,mesh,ref rest,ref weights);
            armor.portrait=face;
            Own(armor.Shell);
            n=rest.Length;
            // Rest-space texture coordinates stay attached through skinning and blade turns.
            for(int i=0;i<n;i++)
                if(weights[i].boneIndex0==2)rest[i]=bind[2].MultiplyPoint3x4(rest[i]);
            mesh.SetUVs(1,rest);
            var swordMask=new Vector2[n];
            for(int i=0;i<n;i++)if(weights[i].boneIndex0==2)swordMask[i]=Vector2.right;
            mesh.uv3=swordMask;
            mesh.bindposes=bind; mesh.boneWeights=weights;
            mesh.RecalculateBounds();
            var go=new GameObject(name);
            var growth=bones[size-1];
            go.transform.SetParent(growth,false);
            body=go.AddComponent<SkinnedMeshRenderer>();
            body.sharedMesh=mesh; body.bones=bones; body.rootBone=growth;
            body.quality=SkinQuality.Bone4;
            body.localBounds=new Bounds(Vector3.up,Vector3.one*10);
            body.sharedMaterials=sword ? new[]{paint,face,leaf} : new[]{paint,face};
            // Archived gait channels and giant form follow. RootMotion supplies all active clips.
        }

        // One 64-cubed, mip-filtered grain volume shared by all instances.
        static Texture3D grain;
        static Texture3D Grain()
        {
            if(grain)return grain;
            var data=new byte[64*64*64];
            new System.Random(2867).NextBytes(data);
            grain=new Texture3D(64,64,64,TextureFormat.R8,true) {
                name="Broccosloan • rind",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Repeat
            };
            grain.SetPixelData(data,0);
            grain.Apply(true,true);
            return grain;
        }

        public BriarRig(Transform root)
        {
            paint=Own(new Material(Resources.Load<Shader>("BriarSurface")));
            paint.SetTexture("_Grain",Grain());
            face=Own(new Material(paint));
            face.SetFloat("_Portrait",1);
            leaf=Own(new Material(Resources.Load<Shader>("RootstockLeaf")));
            leaf.SetTexture("_Grain",Grain());
            using(stream=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("BriarForms").bytes)))
            {
                links=new Link[Int()];
                var parents=new int[links.Length];
                var bones=new Transform[links.Length];
                for(int i=0;i<links.Length;i++) bones[i]=(links[i]=ReadLink(root,parents,i)).bone;
                for(int i=0;i<links.Length;i++) if(parents[i]>=0) bones[i].SetParent(bones[parents[i]],false);
                var tex=Own(new Texture2D(2,2));
                tex.LoadImage(stream.ReadBytes(Int()));
                face.mainTexture=tex;
                // Retain the binary layout while skipping the obsolete embedded voice.
                stream.BaseStream.Seek(Int(),SeekOrigin.Current);
                ReadForm("Broccosloan",bones,true);
            }
            stream=null;
            tendrils=new BackTendrils(root,paint);
            Own(tendrils.Mesh);
            var fabric=Own(new Material(Resources.Load<Shader>("BriarCloak")));
            fabric.SetTexture("_Grain",Grain());
            cloak=new BriarCloak(root,fabric);
            Own(cloak.Mesh);
        }
        Heartwood tree;
        internal Heartwood Warden=>tree;
        internal Vector3 HurlHand=>tree.HurlHand;
        internal Texture GrainMap=>paint.GetTexture("_Grain");
        RitualGrowth roots;
        public void Dispose() { tree?.Dispose();roots?.Dispose();foreach(var o in owned) Object.Destroy(o); }

        // Blender 60 Hz local channels. Shared immutable data across lobby and gameplay.
        struct Key
        {
            public Vector3 p,scale;
            public Quaternion q;
            public static Key Mix(Key a,Key b,float t)=>new Key{scale=Vector3.Lerp(a.scale,b.scale,t),p=Vector3.Lerp(a.p,b.p,t),q=Quaternion.Slerp(a.q,b.q,t)};
        }
        static Key[][] clips;
        static Key[] groveKeys;
        static Key GrovePose(int frame,int bone)
        {
            if(groveKeys==null)
            {
                using(var stream=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Stillgrove").bytes)))
                {
                int samples=stream.ReadInt32();
                if(samples!=181 || stream.BaseStream.Length!=4+samples*41*40)throw new InvalidDataException("Stillgrove pose stream");
                var data=new Key[samples*41];
                for(int j=0;j<data.Length;j++)
                {
                    data[j].p=new Vector3(stream.ReadSingle(),stream.ReadSingle(),stream.ReadSingle());
                    data[j].q=new Quaternion(stream.ReadSingle(),stream.ReadSingle(),stream.ReadSingle(),stream.ReadSingle());
                    data[j].scale=new Vector3(stream.ReadSingle(),stream.ReadSingle(),stream.ReadSingle());
                }
                groveKeys=data;
                }
            }
            return groveKeys[frame*41+bone];
        }
        void ReadMotion()
        {
            if(clips!=null)return;
            var data=new Key[24][];
            ReadClips("RootMotion",data,0,11);
            ReadClips("BriarCuts",data,11,13);
            clips=data;
        }
        void ReadClips(string resource,Key[][] data,int first,int count)
        {
            using(var r=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(resource).bytes)))
            {
                for(int c=first;c<first+count;c++)
                {
                    var keys=data[c]=new Key[r.ReadInt32()*links.Length];
                    for(int i=0;i<keys.Length;i++)
                    {
                        keys[i].p=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        keys[i].q=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        keys[i].scale=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    }
                }
                if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException(resource+" length");
            }
            
        }
        Key Sample(int c,float phase,int i)
        {
            var keys=clips[c];
            float frame=Clamp01(phase)*(keys.Length/links.Length-1);
            int j=FloorToInt(frame);
            int start=j*links.Length+i;
            return Key.Mix(keys[start],keys[Min(keys.Length-links.Length+i,start+links.Length)],frame-j);
        }
        // Fixed-step sole locks live in world space and never feed the simulation.
        sealed class Sole
        {
            public bool planted;
            public Vector3 hold,release;
            public Quaternion yaw,releaseTurn=Quaternion.identity;
        }
        readonly Sole right=new Sole(),left=new Sole();
        float previousYaw,bladeLag,lead,bank,feet;
        int strideIndex;
        float previousCycle;
        Vector3 heading;
        Vector3 velocity,load,loadVelocity;
        float paceVelocity,bankVelocity,leanVelocity,look,lookVelocity,plantWidth;
        const float Step=1f/60;
        bool initialized;
        public void ResetTravel()
        {
            right.planted=left.planted=initialized=false;
            jump=-1;bladeLag=lead=bank=pace=feet=guard=crouch=0;
            lastSpecial=0;transition=1;detached=catching=linkedVault=false;
            anchored=false;support=0;
            strideIndex=0;previousCycle=0;
            idleTicks=0;carryPhase=0;plantPause=0;edgeShift=0;pullAge=-1;
            flowingLink=leftScoop=autoHeld=false;lastAge=0;
            velocity=load=loadVelocity=Vector3.zero;
            paceVelocity=bankVelocity=leanVelocity=look=lookVelocity=plantWidth=0;
            right.release=left.release=Vector3.zero;
            right.releaseTurn=left.releaseTurn=Quaternion.identity;
        }

        void Plant(Sole sole,int hipIndex,int kneeIndex,int footIndex,float side,
            float phase,float length,float blend)
        {
            Transform hip=links[hipIndex].bone,knee=links[kneeIndex].bone,foot=links[footIndex].bone;
            Transform root=links[40].bone;
            Vector3 up=Vector3.up;
            var dir=heading;
            float walk=(1-SmoothStep(0,1,pace))*(1-plantWidth);
            float stance=Min(.44f,Lerp(1.22f,1.06f,walk)/length);
            float swing=Clamp01((phase-stance)/(1-stance));
            float height=Sin(PI*swing);
            float roll=Sin(2*PI*swing);
            float reach=length*stance*.5f;
            // The ankle must still be travelling backwards at touchdown.
            // Match the derivative of the planted path at both ends of swing.
            float advance=phase<stance ? reach-phase*length :
                Lerp(-reach,reach,SmoothStep(0,1,swing))-length*(1-stance)*roll/(2*PI*(1+3*height));
            var forward=root.forward;
            var across=root.right;
            // Keep hips over their respective legs even as the torso winds around them.
            float width=Lerp(Lerp(.109f,.137f,pace),.23f,plantWidth);
            var neutral=root.position+across*(side*width);
            neutral.y+=.11f;
            var desired=neutral+dir*advance;
            // Backpedal with the toes forward. A signed angle clamps to opposite
            // extremes on either side of 180 degrees, flipping both feet.
            float turn=33*Vector3.Dot(across,dir);
            var rotation=Quaternion.AngleAxis(turn+side*4,up)*root.rotation;
            if(phase<stance)
            {
                if(!sole.planted)
                {
                    sole.hold=desired;
                    sole.yaw=rotation;
                    sole.planted=true;
                }
                // Let an overloaded foot pivot and slip as the player reverses.
                // Clearing the lock outright used to teleport it across the hips.
                sole.hold=desired+Vector3.ClampMagnitude(sole.hold-desired,.29f);
                sole.yaw=Quaternion.RotateTowards(rotation,sole.yaw,39);
                desired=sole.hold;
                rotation=sole.yaw;
            }
            else
            {
                // Unload the toe, gather the knee, then uncurl before landing.
                if(sole.planted)
                {
                    sole.planted=false;
                    sole.release=Vector3.ClampMagnitude(sole.hold-desired,.29f);
                    sole.releaseTurn=sole.yaw*Quaternion.Inverse(rotation);
                }
                float release=1-SmoothStep(0,1,swing/.46f);
                desired+=sole.release*release;
                rotation=Quaternion.Slerp(Quaternion.identity,sole.releaseTurn,release)*rotation;
                float toe=(43*height*Max(0,roll)-11*height*Max(0,-roll))*(1-.27f*walk);
                float clearance=Lerp(Lerp(.14f,.405f,InverseLerp(2.1f,4.65f,length)),.19f,walk);
                // Heel first folds behind the hip, then the knee reaches
                // ahead of it. Preserve the planted toe at both ends.
                desired-=dir*(.18f*height*height*roll*pace);
                desired+=up*(height*height*clearance+.16f*Sin(Max(0,toe)*Deg2Rad));
                rotation*=Quaternion.Euler(toe,0,0);
            }
            SolveLeg(hip,knee,foot,desired,rotation,rotation*Vector3.forward+across*(side*.14f),blend);
        }

        static void SolveLeg(Transform hip,Transform knee,Transform foot,Vector3 desired,
            Quaternion rotation,Vector3 bend,float blend)
        {
            var up=Vector3.up;
            float a=Vector3.Distance(hip.position,knee.position);
            float b=Vector3.Distance(knee.position,foot.position);
            if(a<.001f || b<.001f)return;

            var goal=Vector3.Lerp(foot.position,desired,blend);
            var ankle=Quaternion.Slerp(foot.rotation,rotation,blend);
            var h=hip.position;
            var to=goal-h;
            float span=to.magnitude;
            // Lower the loaded hip instead of stretching the shin at full extension.
            if(span>a+b-.005f)
            {
                float drop=Min(.115f,(span-a-b+.005f)*1.25f)*blend;
                h-=up*drop;
                hip.position=h;
                to=goal-h;
                span=to.magnitude;
            }
            if(span<.001f)return;
            var line=to/span;
            float d=Clamp(span,Abs(a-b)+.0001f,a+b-.0001f);
            float along=(a*a+d*d-b*b)/(2*d);
            var pole=Vector3.ProjectOnPlane(bend,line).normalized;
            var joint=h+line*along+pole*Sqrt(Max(0,a*a-along*along));
            hip.rotation=Quaternion.FromToRotation(knee.position-h,joint-h)*hip.rotation;
            knee.rotation=Quaternion.FromToRotation(foot.position-knee.position,h+line*d-knee.position)*knee.rotation;
            foot.rotation=ankle;
        }
        // The feet stay put as the hips sink. Reuse the walking two-link solve,
        // then let the travelling sole locks take over when in motion.
        void Sink(int index,float side,float drop)
        {
            var hip=links[index].bone;
            var knee=links[index-2].bone;
            var foot=links[index-4].bone;
            Vector3 anchor=foot.position;
            var pole=Vector3.ProjectOnPlane(knee.position-hip.position,anchor-hip.position);
            var open=hip.parent.forward+hip.parent.right*(side*.35f);
            if(pole.sqrMagnitude<.0001f)pole=open;
            hip.position-=Vector3.up*drop;
            SolveLeg(hip,knee,foot,anchor,foot.rotation,Vector3.Slerp(pole.normalized,open,drop*4),1);
        }

        void Hunch(float amount,float motion,float clock,bool air)
        {
            // Shift weight forward about the waist. The entire sword + grip chain
            // shares the same rigid transform, preserving contact at both wrists.
            var trunk=links[27].bone;
            var faceBone=links[26].bone;
            float breath=Sin(clock*5.3f)+.24f*Sin(clock*10.6f-.57f);
            float drop=amount*(.139f+.016f*breath);
            float lean=amount*(29+2.8f*breath-motion*(6+pace*11));
            Vector3 pivot=trunk.TransformPoint(0,-.46f,0);
            trunk.RotateAround(pivot,trunk.right,lean);
            if(!air)
            {
                trunk.position-=Vector3.up*drop;
                Sink(33,1,drop);
                Sink(39,-1,drop);
            }

            // Portrait's authored origin is at the sternum. Counter-pitch around
            // the neck so the visor keeps a target instead of diving into the chest.
            var neck=trunk.TransformPoint(0,.244f,.012f);
            faceBone.RotateAround(neck,trunk.right,-.84f*lean-amount*(motion*(10+pace*11)));
        }

        float jump=-1;
        float takeoffSide;
        const int FirstCut=11;
        const int LowPull=FirstCut+10,Bound=FirstCut+11,LeftPlough=FirstCut+12;
        bool flowingLink,leftScoop;
        int lastAge,outgoingClip;
        float outgoingPhase;
        int pullAge=-1;
        public bool Pulling=>pullAge>=0;
        int guardClip=FirstCut;
        float guard,guardPhase;
        int plantPause;
        bool liftFromPlant;
        float edgeShift;
#if UNITY_EDITOR
        public Vector3 TestAnkle=>links[29].bone.position;
#endif
        float pace,crouch,support;
        bool anchored;
        Vector3 castAxis;
        public Vector3 Tip=>links[2].bone.TransformPoint(new Vector3(Lerp(-.439f,.439f,edgeShift),0,2.83f));
        public void Illuminate(PickleCombat k,float ready=0)
        {
            float t=k.RitualPose;
            float power=k.Meditating?SmoothStep(0,1,(PickleCombat.ChannelTicks-k.Grove)/19f)*SmoothStep(0,1,k.Grove/14f)*(.81f+.19f*Cos(k.Grove*PI/15)):
                k.Ritual>0?SmoothStep(0,1,t/30f)*(.63f+1.55f*Exp(-Abs(t-55)*.16f)):
                k.Life>0?.53f+.12f*Sin(k.Tick*.093f):k.Return>0?(1-EaseR(111,141,k.ReturnPose))*(.6f+Exp(-Abs(k.ReturnPose-72)*.19f)):
                k.Waiting?.43f+.29f*Cos(k.WaitTicks*.24f):k.AirCatch?.86f:0;
            var sap=new Vector4(Max(power,ready),k.Meditating || ready>0 || k.Transformed?1:0,k.Ritual>0?EaseR(54,61,t)*(1-EaseR(103,114,t)):k.Return>0?1-EaseR(55,101,k.ReturnPose):0,0);
            paint.SetVector("_Sap",sap);
            face.SetVector("_Sap",sap);
            var source=Vector3.Lerp(Hilt,Tip,k.Meditating?.36f:.20f);
            paint.SetVector("_SapOrigin",source);
            face.SetVector("_SapOrigin",source);
            leaf.SetVector("_Sap",sap);
        }
        public float EdgeDown=>links[2].bone.right.y;
        public Vector3 Hand {get;private set;}
        internal float BlockBeat=-1,BlockWeight;
        public Vector3 Hilt=>links[2].bone.position;
        internal Vector3 WardAnchor=>links[27].bone.TransformPoint(0,-.11f,0);
        readonly Key[] previous=new Key[41], from=new Key[41];
        int lastSpecial,lastStage,lastAuto;
        bool autoHeld;
        float transition=1;

        bool detached,catching,linkedVault,wasVaulting;
        Vector3 lastHilt;
        Vector3 recallHilt;
        Quaternion recallBlade;
        Quaternion lastBlade;
        void ThrowBlade(PickleCombat k,Transform basis)
        {
            int frame=k.EFrame+89;
            if(frame<Rootstock.Throw || (frame>=Rootstock.Arrive && !k.AirCatch))return;
            var sword=links[2].bone;
            if(k.AirCatch)
            {
                if(k.CatchAge==0){recallHilt=HiltBefore;recallBlade=BladeBefore;}
                Hand=sword.position;
                float arc=Clamp01(k.CatchAge/(float)PickleCombat.Lift);
                float blend=SmoothStep(0,1,arc);
                sword.SetPositionAndRotation(Vector3.Lerp(recallHilt,Hand,blend)+Vector3.up*(1.4f*Sin(PI*arc)),
                    Quaternion.Slerp(recallBlade,sword.rotation,blend));
                return;
            }
            float pull=Rootstock.Pull(frame);
            links[40].bone.position+=Vector3.up*(.46f*Sin(PI*pull));
            Hand=sword.position;
            float u=InverseLerp(Rootstock.Throw,Rootstock.Final,frame);
            float catchUp=SmoothStep(0,1,InverseLerp(45,52,k.EFrame));
            var anchor=k.AimPoint;
            var point=basis.position+new Vector3(anchor.X-k.Position.X,-(float)k.Height,anchor.Y-k.Position.Y);
            // The stone point leads. Pull the handle toward the caster while the tip stays buried.
            if(!anchored)
            {
                castAxis=Vector3.ProjectOnPlane(point-basis.position,Vector3.up).normalized;
                if(castAxis.sqrMagnitude<.1f)castAxis=basis.forward;
                anchored=true;
            }
            var dir=Vector3.Lerp(castAxis+Vector3.down*.53f,castAxis*.42f+Vector3.down,u);
            var lodged=Quaternion.LookRotation(dir)*Quaternion.AngleAxis(83,Vector3.forward);
            var start=sword.rotation;
            // The embedded sword breaks free before the carrier arrives.
            float rise=SmoothStep(0,1,InverseLerp(41,48,k.EFrame));
            var raised=Quaternion.Slerp(lodged,basis.rotation*Quaternion.Euler(-26,9,71),rise);
            sword.rotation=Quaternion.Slerp(start,raised,SmoothStep(0,1,u)*(1-catchUp));
            var grip=point-(Tip-sword.position)+Vector3.down*.24f;
            grip=Vector3.Lerp(grip,point+Vector3.up*3.3f+basis.right*.52f,rise);
            sword.position=Vector3.Lerp(Hand,Vector3.Lerp(Hand,grip,u)+Vector3.up*(1.1f*Sin(PI*u)),1-catchUp);
        }
        // Blending shoulder and elbow rotations independently describes an
        // arc through space. Close the last few centimetres at the palm socket.
        void SupportGrip(float amount,float slide=0)
        {
            if(amount<.001f)return;
            var sword=links[2].bone;
            var shoulder=links[14].bone;
            var elbow=links[13].bone;
            var palm=links[11].bone;
            var wrist=Quaternion.Slerp(palm.rotation,sword.rotation*Quaternion.Euler(0,0,180),amount);
            var target=sword.TransformPoint(.053f,.035f,-.319f+.125f*slide)-wrist*new Vector3(-.013f,.035f,.052f);
            Reach(shoulder,elbow,palm,target,wrist,amount);
        }
        static void Reach(Transform shoulder,Transform elbow,Transform palm,Vector3 target,Quaternion wrist,float amount)
        {
            var offset=Vector3.Lerp(palm.position,target,amount)-shoulder.position;
            float a=(elbow.position-shoulder.position).magnitude,b=(palm.position-elbow.position).magnitude;
            if(offset.sqrMagnitude<.001f || a<.001f || b<.001f)return;
            Vector3 axis=offset.normalized;
            float span=Clamp(offset.magnitude,Abs(a-b)+.0001f,a+b-.0001f);
            var bend=Vector3.ProjectOnPlane(elbow.position-shoulder.position,axis);
            if(bend.sqrMagnitude<.00001f)return;
            float along=(a*a+span*span-b*b)/(2*span);
            var joint=axis*along+bend.normalized*Sqrt(Max(0,a*a-along*along));
            shoulder.rotation=Quaternion.FromToRotation(elbow.position-shoulder.position,joint)*shoulder.rotation;
            elbow.rotation=Quaternion.FromToRotation(palm.position-elbow.position,axis*span-joint)*elbow.rotation;
            palm.rotation=wrist;
        }
        static float EaseR(float a,float b,float age)=>SmoothStep(0,1,InverseLerp(a,b,age));

        void Kneel(Transform basis,int hipIndex,float side,float amount)
        {
            if(amount<=0)return;
            Transform hip=links[hipIndex].bone,knee=links[hipIndex-2].bone,foot=links[hipIndex-4].bone;
            // Fold the shin back onto the ground, keeping both bone lengths exact.
            var joint=basis.TransformPoint(.29f*side,.105f,.29f-.065f*side);
            var ankle=basis.TransformPoint(.315f*side,.142f,-.095f-.065f*side);
            hip.rotation=Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(knee.position-hip.position,joint-hip.position),amount)*hip.rotation;
            knee.rotation=Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(foot.position-knee.position,ankle-knee.position),amount)*knee.rotation;
            foot.rotation=Quaternion.Slerp(foot.rotation,basis.rotation*Quaternion.Euler(66,0,-side*12),amount);
        }

        void RitualGrip(float age)
        {
            var sword=links[2].bone;
            var hand=links[4].bone;
            var turn=sword.rotation;
            var wrist=sword.TransformVector(new Vector3(.011f,-.041f,-.054f));
            var target=sword.position+wrist;
            float grasp=1-EaseR(0,8,age);
            Reach(links[7].bone,links[6].bone,hand,target,
                Quaternion.Slerp(hand.rotation,turn,grasp),grasp);
            sword.SetPositionAndRotation(Vector3.Lerp(target,hand.position,grasp)-wrist,turn);
            SupportGrip(grasp*(1-EaseR(60,80,age)));
        }

        Vector3 HiltBefore;
        Quaternion BladeBefore;
        // Constrain the whole blade through the wrist. Independent local joint
        // blends can otherwise combine into an unintended overhead flip.
        void KeepPullLow(Transform basis)
        {
            var hand=links[4].bone;
            var sword=links[2].bone;
            var axis=sword.forward;
            float ceiling=basis.position.y+1.23f-.439f*Abs(sword.right.y);
            float limit=Clamp((ceiling-sword.position.y)/2.83f,-.65f,0);
            if(axis.y<=limit)return;
            var flat=Vector3.ProjectOnPlane(axis,Vector3.up);
            if(flat.sqrMagnitude<.0001f)flat=-basis.forward;
            var target=flat.normalized*Sqrt(1-limit*limit)+Vector3.up*limit;
            hand.rotation=Quaternion.FromToRotation(axis,target)*hand.rotation;
        }

        static Quaternion StowRotation(Quaternion start,Quaternion rest,float t)
        {
            // Interpolate pitch separately from yaw and roll so the tip never
            // climbs above either end of the arc while crossing the back.
            var a=start*Vector3.forward;
            var b=rest*Vector3.forward;
            float h=Lerp(a.y,b.y,t);
            var flat=Vector3.ProjectOnPlane(a,Vector3.up).normalized;
            if(flat.sqrMagnitude<.001f)return Quaternion.Slerp(start,rest,t);
            float angle=Vector3.SignedAngle(flat,Vector3.ProjectOnPlane(b,Vector3.up),Vector3.up);
            var aim=Quaternion.AngleAxis(angle*t,Vector3.up)*flat*Sqrt(Max(0,1-h*h))+Vector3.up*h;
            var q=Quaternion.Slerp(start,rest,t);
            return Quaternion.FromToRotation(q*Vector3.forward,aim)*q;
        }
        static float Extract(int age)
        {
            if(age<=0)return 12+age;
            // Play Kneel's compression, pull and return to guard once.
            return Lerp(12,53,age/(float)PickleCombat.Recovery);
        }

        // Keep the trailing edge outside the boots in flight. Rotate the whole
        // grip about the main wrist, then let SupportGrip solve the second arm.
        void TravelGrip(Transform basis,float flight,float run,float blend,float gait)
        {
            var hand=links[4].bone;
            var sword=links[2].bone;
            float lift=Max(run,flight);
            float tuck=EaseR(1,15,jump)*(1-EaseR(25,42,jump));
            float floor=basis.position.y+Lerp(.065f,.38f+.085f*gait,run);
            floor=Lerp(floor,basis.position.y+.84f+.26f*tuck,flight);
            var flat=Vector3.ProjectOnPlane(sword.forward,Vector3.up);
            if(flat.sqrMagnitude<.0001f)flat=-basis.forward;
            var outwards=basis.TransformDirection(.82f,0,-.57f);
            var dir=Quaternion.AngleAxis(Vector3.SignedAngle(flat,outwards,Vector3.up)*lift*.84f,Vector3.up)*flat.normalized;
            var aim=dir*Sqrt(Max(0,1-sword.forward.y*sword.forward.y))+Vector3.up*sword.forward.y;
            hand.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(sword.forward,aim),blend)*hand.rotation;
            var low=sword.TransformPoint(sword.right.y<0?.439f:-.439f,0,2.83f);
            var arm=low-hand.position;
            float dy=Clamp(floor-hand.position.y,-arm.magnitude+.01f,arm.magnitude-.01f);
            var target=Vector3.ProjectOnPlane(arm,Vector3.up).normalized*Sqrt(Max(0,arm.sqrMagnitude-dy*dy))+Vector3.up*dy;
            hand.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(arm,target),blend)*hand.rotation;
        }

        void AirStride(int index,float side,float amount)
        {
            var hip=links[index].bone;
            var foot=links[index-4].bone;
            var root=links[40].bone;
            float leadLeg=takeoffSide*side;
            var desired=foot.position+root.forward*(leadLeg*.31f)+Vector3.up*(leadLeg*.11f);
            SolveLeg(hip,links[index-2].bone,foot,desired,foot.rotation*Quaternion.Euler(-leadLeg*19,0,0),
                root.forward+root.right*(side*.21f),amount);
        }
        public void Pose(PickleCombat k,float stride,float motion,bool duck,bool sprint=false,Vector2 travel=default,float length=0,float fury=0)
        {
            ReadMotion();
            pace=SmoothDamp(pace,sprint?1:0,ref paceVelocity,sprint?.115f:.15f,Infinity,Step);
            if(k.EFrame<23)anchored=false;
            float cycle=Repeat(stride/(2*PI),1);
            // Haul repeats every four strides so the recovery tug does not
            // pump on every step. Keep both gaits aligned to the foot phase.
            if(cycle<previousCycle-.5f)strideIndex=(strideIndex+1)%4;
            previousCycle=cycle;
            float haulCycle=(strideIndex+cycle)*.25f;
            bool air=k.Height>.002;
            if(air && (jump<0 || jump>=43))takeoffSide=Sin(cycle*2*PI)>=0?1:-1;
            // One 43-tick flight, then ten ticks of compression and recovery.
            // A new launch can interrupt the landing without skipping takeoff.
            if(air)jump=jump<0 || jump>=43?1:Min(jump+1,42);
            else if(jump>=0)jump=jump>=53?-1:Max(43,jump+1);
            float flight=EaseR(0,5,jump)*(1-EaseR(46,53,jump));
            int special=k.Meditating?11:k.EFrame>=0?8:k.QFrame>=0?7:0;
            bool active=special!=0||k.Action==ActionId.Blade;
            int clip=k.Vaulting?10:k.QFrame>=94?9:special!=0?special:4+Clamp(k.Combo-1,0,2);
            float phase=clip>=9?(k.QFrame-94)/53f:clip==8?k.EFrame/57f:clip==7?k.QFrame/147f:Clamp01(k.SwingPhase);
            if(k.Vaulting)phase=Extract(k.QFrame-PickleCombat.CatchHit)/53;
            if(k.AirCatch || k.Vaulting || k.Protected)flight=0;
            // A buffered Q can follow the hilt landing on the very next
            // simulation tick. Both use slot seven but require a new blend.
            bool swingingNow=k.Action==ActionId.Blade;
            // Movement can begin on the last twelve ticks of a planted cut.
            // Carry the pickup across the motor's return to idle.
            bool leftPlant=guardClip==FirstCut || guardClip==FirstCut+2 ||
                           guardClip==FirstCut+6 || guardClip==FirstCut+9;
            if(special!=0 || k.Transformed || swingingNow && (k.Combo>3 || k.BladeAge<54))
                pullAge=-1;
            else if(pullAge>=0)
            {
                if(++pullAge>30)pullAge=-1;
            }
            else if((sprint || motion>.25f) && leftPlant && guard>.4f && guardPhase>.68f)
                pullAge=0;
            // Re-enter the current pose when a buffered stage skips recovery keys.
            bool redirect=special==7 && lastSpecial==7 && k.Stage!=lastStage;
            // Both opening variants and the finisher meet the charge on frame 12.
            bool branch=guardClip!=FirstCut+1 && guardClip!=FirstCut+7 && k.Combo==4 && (lastAuto==1 || lastAuto==3) && k.BladeAge>=12 && k.BladeAge<=14;
            bool newStroke=swingingNow && (!autoHeld || k.Combo!=lastAuto || k.BladeAge<lastAge);
            bool resetGuard=newStroke && !branch && (autoHeld || guard>.01f);
            if(newStroke)leftScoop=k.Combo==5 && k.Flowing &&
                (leftPlant || guardClip==LowPull && guardPhase<.5f);
            if(initialized && (special!=lastSpecial || wasVaulting!=k.Vaulting || redirect || resetGuard || pullAge==0))
            {
                // Keep the previous cut travelling through the handoff instead of
                // interpolating from a frozen contact pose.
                flowingLink=resetGuard && k.Flowing && autoHeld && guard>.9f;
                outgoingClip=guardClip;
                outgoingPhase=guardPhase;
                // Tether ends on the key immediately before the vault. A second
                // crossfade here would freeze that planted stance during takeoff.
                linkedVault=lastSpecial==8 && special==7 && k.Vaulting && k.QFrame==PickleCombat.CatchHit && !detached;
                // Retain the previously evaluated pose across recasts and cancels.
                System.Array.Copy(previous,from,previous.Length);
                catching=detached;
                lastHilt=Hilt;
                lastBlade=links[2].bone.rotation;
                transition=linkedVault?1:0;
            }
            lastStage=k.Stage;
            lastAuto=k.Combo;
            lastAge=swingingNow?k.BladeAge:0;
            autoHeld=swingingNow;
            lastSpecial=special;
            wasVaulting=k.Vaulting;
            // A spin can branch while the torso is still facing away. Give it
            // time to turn through Q's low scoop before the uppercut begins.
            bool spinScoop=flowingLink && k.Combo==5 &&
                (outgoingClip==FirstCut+8 || outgoingClip==FirstCut+9);
            transition=Min(1,transition+1f/(k.Vaulting?5:spinScoop?14:flowingLink?9:special==0&&k.Action!=ActionId.Blade?12:7));
            if(flowingLink)
            {
                outgoingPhase+=1f/(clips[outgoingClip].Length/links.Length-1);
                if(transition>=1)flowingLink=false;
            }
            // Late airborne casts must finish blending before the impact key.
            // The Blender cuts share handoffs. Build grip once,
            // recover from the last guard only when the player releases the chain.
            bool swing=k.Action==ActionId.Blade;
            if(Pulling)
            {
                plantPause=0;
                guardClip=LowPull;
                guardPhase=pullAge/30f;
                guard=Min(guard+1f/6,1-EaseR(21,31,pullAge));
            }
            else if(swing)
            {
                if(newStroke)
                    liftFromPlant=guard>.8f && (guardClip==FirstCut+1 || guardClip==FirstCut+7 || guardClip==FirstCut+8);
                plantPause=0;
                guardClip=leftScoop?LeftPlough:FirstCut+(k.Combo==PickleCombat.Whirl?(k.FromLeft?9:8):Clamp(k.CutClip-1,0,7));
                int lastKey=clips[guardClip].Length/links.Length-1;
                // Direction is independent of the damage step. Retain contact at 42
                // when the third attack uses a shorter return stroke.
                guardPhase=Clamp01(k.BladeAge/(float)lastKey);
                // The motor pauses at 14. Keep lifting through eight held ticks,
                // then rejoin the impact key even when released early.
                if(k.Combo==4 && k.BladeAge>=14 && k.BladeAge<PickleCombat.Contact(4))
                {
                    float extra=Min(8,k.ChargeAge)*InverseLerp(PickleCombat.Contact(4),14,k.BladeAge);
                    guardPhase=(k.BladeAge+extra)/lastKey;
                }
                bool release=k.Combo<=3 && k.BladeAge>=54 && motion>.25f && !leftPlant;
                guard=release?Max(0,guard-(sprint?1f/16:1f/23)):Min(1,guard+1f/(air?13:k.Flowing?7:12));
            }
            else
            {
                // Preserve the planted end key through the gap between separate clicks.
                // A later pickup can now start with both hands still on the hilt.
                bool breakPlant=special!=0 || k.Transformed || air || motion>.25f;
                if(breakPlant)plantPause=0;
                else if(guardPhase>.94f && guard>=.999f && plantPause==0 &&
                        (guardClip==FirstCut || guardClip==FirstCut+1 || guardClip==FirstCut+2 ||
                         guardClip==FirstCut+6 || guardClip==FirstCut+7 ||
                         guardClip==FirstCut+8 || guardClip==FirstCut+9))
                    plantPause=guardClip==FirstCut+2?24:PickleCombat.ChainGrace;
                if(plantPause>0)plantPause--;
                // Continue the authored extraction past the gameplay recovery if idle.
                bool extract=guardClip==FirstCut+3 && guardPhase>.78f && guardPhase<1 && !breakPlant;
                if(plantPause==0 && !extract)guard=Max(0,guard-1f/(breakPlant?(sprint?10:17):31));
                if(guardPhase>.91f || extract)guardPhase=Min(1,guardPhase+1f/(clips[guardClip].Length/links.Length-1));
            }
            float hold=SmoothStep(0,1,guard);
            // Track the other corner as the unrolled blade passes vertical.
            edgeShift=guardClip==FirstCut+3?hold*EaseR(32,38,guardPhase*(clips[guardClip].Length/links.Length-1)):
                guardClip==FirstCut+5?hold:0;
            float fade=SmoothStep(0,1,transition);
            float weight=special==0?Lerp(1,hold,fade):1;
            if(k.Transformed){weight=1;active=true;feet=0;}
            active|=guard>0;
            Transform basis=links[40].bone.parent;
            bool play=length>0;
            float yaw=basis.eulerAngles.y;
            if(!initialized)
            {
                heading=basis.forward;
                previousYaw=yaw;
                initialized=true;
            }
            float turn=DeltaAngle(previousYaw,yaw);
            previousYaw=yaw;
            // The blade trails changes of heading. Delay is removed before either hand
            // locks onto an attack grip, without turning hit boxes or player input.
            bladeLag=Clamp((bladeLag-turn)*.85f,-36,36);
            bank=SmoothDamp(bank,Clamp(-turn*1.12f,-11,11),ref bankVelocity,.094f,Infinity,Step);
            look=SmoothDamp(look,Clamp(turn*1.65f,-19,19),ref lookVelocity,.067f,Infinity,Step);
            // Measure inertia from real movement. A quick stop or change of
            // direction carries the shoulders beyond the hips before settling.
            var next=Vector3.ClampMagnitude(new Vector3(travel.x,0,travel.y)/Step,15);
            if(k.EFrame>=38 && k.EFrame<=52)next=Vector3.zero;
            velocity=Vector3.Lerp(velocity,next,.16f);
            load=Vector3.SmoothDamp(load,Vector3.ClampMagnitude(next-velocity,10),
                ref loadVelocity,.082f,Infinity,Step);
            if(travel.sqrMagnitude>.000001f)
            {
                var target=new Vector3(travel.x,0,travel.y).normalized;
                float delta=Vector3.SignedAngle(heading,target,Vector3.up);
                float arc=Min(Abs(delta),Min(19,Abs(delta)*.33f+.3f));
                heading=(Quaternion.AngleAxis(Sign(delta)*arc,Vector3.up)*heading).normalized;
            }
            float goalLead=play&&!active?17*Vector3.Dot(basis.right,heading)*motion:0;
            lead=SmoothDamp(lead,goalLead,ref leanVelocity,.085f,Infinity,Step);
            float grounded=1-flight;
            feet=play?grounded*motion:0;
            plantWidth=Lerp(plantWidth,weight,.22f);
            if(k.Vaulting || k.Meditating || k.Transformed || k.AirCatch || swing && k.Combo==PickleCombat.Whirl)feet=0;
            // Follow grounded movement while the caster is separated from
            // the weapon. Release the foot holds when the vine takes weight.
            if(k.EFrame>=38)feet*=1-SmoothStep(0,1,InverseLerp(37,42,k.EFrame));
            crouch=Lerp(crouch,duck&&!active?1:0,.3f);
            float gait=Sin((cycle-.25f)*2*PI);
            float free=motion*SmoothStep(0,1,InverseLerp(23,33,k.EFrame))*
                       (1-SmoothStep(0,1,InverseLerp(37,43,k.EFrame)));
            if(k.AirCatch)free=0;
            float swingAir=flight*hold*Sin(PI*guardPhase);
            float regrip=k.Embedded?.4f*Sin(PI*(k.BladeAge-PickleCombat.Contact(4))/PickleCombat.EmbeddedTicks):0;
            if(swing && k.FromLeft && k.Combo<=3)regrip=EaseR(0,9,k.BladeAge)*(1-EaseR(10,22,k.BladeAge));
            if(Pulling)regrip=EaseR(0,6,pullAge)*(1-EaseR(8,21,pullAge));
            for(int i=0;i<links.Length;i++)
            {
                var l=links[i];
                var a=Sample(0,(k.Tick%300)/300f,i);
                if(motion>0) a=Key.Mix(a,Key.Mix(Sample(1,cycle,i),Sample(2,haulCycle,i),SmoothStep(0,1,pace)),motion);
                bool leg=i>=28 && i<=39;
                if(flight>0 && (i==26 || i==27))a=Key.Mix(a,Sample(Bound,jump/53f,i),flight);
                if(hold>0)
                {
                    // The opener normally starts at idle. After a return stroke
                    // use the finisher's planted pickup until both meet at key 12.
                    var cut=liftFromPlant && swing && k.BladeAge<12 &&
                        (guardClip==FirstCut || guardClip==FirstCut+6)
                        ?Sample(FirstCut+2,k.BladeAge/(float)PickleCombat.Length(3),i)
                        :Sample(guardClip,guardPhase,i);
                    if(!Pulling || !leg)a=Key.Mix(a,cut,hold);
                }
                if(k.Meditating)a=GrovePose(PickleCombat.ChannelTicks-k.Grove,i);
                else if(special!=0)a=Sample(clip,phase,i);
                if(k.Protected)
                {
                    float age=k.RitualPose;
                    float back=k.ReturnPose;
                    float bow=k.Ritual>0?EaseR(3,29,age)*(1-.53f*EaseR(54,68,age)+.53f*EaseR(101,115,age)):1-EaseR(115,149,back);
                    float strength=k.Ritual>0?EaseR(0,30,age):1-EaseR(110,151,back);
                    float shock=k.Ritual>0?EaseR(53,56,age)*(1-EaseR(60,75,age)):0;
                    float recoil=k.Ritual>0?EaseR(100,109,age)*(1-EaseR(109,116,age)):0;
                    var kneeling=Sample(10,(4+15*bow)/53,i);
                    if(i==27)
                    {
                        kneeling.p=new Vector3(-.045f*bow,1.42f-.51f*bow+.07f*shock-.065f*recoil,
                            -.13f+.435f*bow-.105f*shock);
                        kneeling.q=Quaternion.Euler(-9+42*bow-15*shock+9*recoil,-12+17*bow,6*shock-5*bow);
                    }
                    if(i==26)kneeling.q=Quaternion.Euler(-21*shock+19*bow+5*recoil-(k.Ritual>0?24*EaseR(55,69,age)*(1-EaseR(96,113,age)):0),0,8*bow);
                    if(i==33 || i==39)
                    {
                        float side=i==33?1:-1;
                        kneeling.p=new Vector3(.218f*side,.822f-.39f*bow,-.02f-.065f*side*bow);
                    }
                    a=Key.Mix(a,kneeling,strength);
                    if(k.Return>0)
                    {
                        float floatPose=EaseR(56,85,back)*(1-EaseR(85,98,back));
                        if(leg || i==26 || i==27 || (i>=11 && i<=14))
                            a=Key.Mix(a,Sample(3,.41f+.09f*Sin(back*.08f),i),floatPose*.78f);
                        if(i==27)
                        {
                            float brace=EaseR(139,163,back)*(1-EaseR(202,216,back));
                            // The first pull fails. Sink through the hips before driving up.
                            float heave=EaseR(161,174,back)*(1-EaseR(174,185,back));
                            float yank=EaseR(199,209,back)*(1-EaseR(209,236,back));
                            float prone=EaseR(71,96,back)*(1-EaseR(109,148,back));
                            a.p+=new Vector3(-.08f,-.47f,.19f)*prone;
                            a.q*=Quaternion.Euler(40*prone,0,9*prone);
                            a.q*=Quaternion.Euler(24*brace-6*floatPose-11*heave-16*yank,
                                11*brace+7*heave-12*yank,-6*floatPose+4*brace);
                            a.p.y+=-.138f*brace+.085f*heave+.07f*yank;
                        }
                    }
                }
                if(k.AirCatch)
                {
                    float dive=Clamp01((k.CatchAge-PickleCombat.Lift)/(float)PickleCombat.Descent);
                    a=Key.Mix(a,Sample(10,12*dive/53f,i),SmoothStep(0,1,k.CatchAge/12f));
                }
                else if(k.EFrame>=38)
                {
                    float reach=SmoothStep(0,1,InverseLerp(38,46,k.EFrame));
                    float strike=k.CatchQueued?Clamp01((k.EFrame-46)/6f):0;
                    a=Key.Mix(a,Sample(10,12*strike/53f,i),reach);
                }
                // Run through the release rather than freezing on the last
                // throw pose. The blade is world-anchored separately below.
                if(free>0 && (leg || i==27 || i==26 || (i>=4 && i<=14)))
                {
                    var unloaded=Sample(1,cycle,i);
                    if(leg || i==27)unloaded=Key.Mix(unloaded,Sample(2,haulCycle,i),pace*.7f);
                    if(i==7)unloaded.q*=Quaternion.AngleAxis(42*Sin(2*PI*cycle),Vector3.right);
                    a=Key.Mix(a,unloaded,free);
                }


                if(fade<1)a=Key.Mix(flowingLink?Sample(outgoingClip,outgoingPhase,i):from[i],a,fade);
                if(flight>0 && leg)a=Key.Mix(a,Sample(Bound,jump/53f,i),flight);
                previous[i]=a;
                if(play && i==40)a.q=Quaternion.AngleAxis(lead*(1-weight)+bank*.42f*(1-weight),Vector3.up)*a.q;
                if(play && i==27)
                {
                    // Keep breathing under tension even on a long E hold.
                    float tension=SmoothStep(0,1,InverseLerp(25,37,k.EFrame))*
                        (1-SmoothStep(0,1,InverseLerp(37,43,k.EFrame)));
                    float pulse=Sin((float)k.Tick*.154f)*tension;
                    if(k.Charging)pulse+=.53f*Sin((float)k.Tick*.82f)+.42f*Sin((float)k.Tick*.29f);
                    a.q*=Quaternion.Euler(3.1f*pulse,0,-1.8f*pulse);
                    a.p.y+=.023f*pulse;
                    // Whole upper chain moves together, including both grip sockets.
                    float carry=(1-weight)*grounded*(1-crouch);
                    float tilt=(bank*motion-1.35f*Vector3.Dot(load,basis.right))*carry;
                    float pitch=1.95f*Vector3.Dot(load,basis.forward)*carry;
                    // Carry a single continuous arc through the wrists, chest
                    // and shoulders. Keep both hands on the same rigid grip.
                    if(swingAir>0 && special==0)
                    {
                        int stroke=(guardClip-FirstCut)%6;
                        float sweep=stroke==0?-1:stroke==1?1:0;
                        tilt+=sweep*4*swingAir;
                        pitch+=swingAir*(stroke>=2?-4:3)*Cos(PI*guardPhase);
                    }
                    var lean=Quaternion.Euler(pitch,0,tilt);
                    // Rotate the whole grip chain around the belt, never around
                    // the camera. Both hands and the stone inherit the same lag.
                    var belt=new Vector3(0,.91f,0);
                    a.p=belt+lean*(a.p-belt);
                    a.q=lean*a.q;
                    a.p.y-=.034f*feet*weight*gait*gait;
                    a.p.x+=.021f*feet*weight*gait;
                }
                if((i==33 || i==39) && feet>0 && weight>0)
                {
                    float side=i==33?1:-1;
                    a.p.x=Lerp(a.p.x,side*.20f+.021f*gait,feet*weight);
                    a.p.z=Lerp(a.p.z,0,feet*weight*.85f);
                    a.p.y-=.032f*feet*weight*gait*gait;
                }
                if(i==27){a.p.y-=.17f*crouch;a.q*=Quaternion.Euler(14*crouch,0,0);}
                l.bone.SetLocalPositionAndRotation(a.p,a.q);
                l.bone.localScale=a.scale;
            }
            // The attack poses already contain deep compression, twists and planted
            // impacts. Hand off to those keys before the overhead lift begins.
            float beast=fury*(1-weight)*(1-.73f*flight)*(1-.46f*crouch);
            if(beast>.0001f)Hunch(beast,motion,(float)k.Tick/60,air);

            if(play && weight<1)
            {
                var neck=links[27].bone.TransformPoint(0,.244f,.012f);
                var head=links[26].bone;
                head.RotateAround(neck,Vector3.up,look*(1-weight));
                head.RotateAround(neck,basis.right,-1.45f*Vector3.Dot(load,basis.forward)*(1-weight)*grounded);
            }
            if(feet>.001f)
            {
                Plant(right,33,31,29,1,Repeat(cycle+.75f,1),length,feet);
                Plant(left,39,37,35,-1,Repeat(cycle+.25f,1),length,feet);
            }
            else
            {
                right.planted=left.planted=false;
                right.release=left.release=Vector3.zero;
                right.releaseTurn=left.releaseTurn=Quaternion.identity;
            }
            if(play && flight>0 && !k.Transformed && !k.Vaulting && !k.AirCatch)
            {
                float gather=motion*EaseR(2,14,jump)*(1-EaseR(25,40,jump));
                AirStride(33,1,gather);
                AirStride(39,-1,gather);
            }
            if(play && weight<1)
                links[4].bone.rotation=Quaternion.AngleAxis(bladeLag*motion*(1-weight)*(1-flight)*(1-pace),Vector3.up)*links[4].bone.rotation;
            if(Pulling || special==0 && !swing && leftPlant && guard>0)
                KeepPullLow(basis);
            if(special==0 && weight<1)
                TravelGrip(basis,flight,motion*pace,1-weight,gait);
            if(play)
            {

                if(special==8)ThrowBlade(k,basis);
                if(catching && fade<1)
                    links[2].bone.SetPositionAndRotation(Vector3.Lerp(lastHilt,Hilt,fade),
                        Quaternion.Slerp(lastBlade,links[2].bone.rotation,fade));
                detached=(k.AirCatch?k.CatchAge<PickleCombat.Lift:k.EFrame>23 && k.EFrame<52)||(catching && fade<1);
                if(k.Vaulting || (k.AirCatch && k.CatchAge>PickleCombat.Lift))
                {
                    float age=k.Vaulting?k.QFrame-PickleCombat.CatchHit:k.CatchAge-PickleCombat.Lift-PickleCombat.Descent;
                    float brace=EaseR(-9,0,age)*(1-EaseR(31,42,Extract((int)age)));
                    links[2].bone.rotation=Quaternion.AngleAxis(-19*brace,basis.right)*links[2].bone.rotation;
                }
                bool grip=swing || (special==7 && !k.Vaulting && k.QFrame<138) || (special==8 && k.EFrame<23);
                float strength=grip?1:Max(special==0?hold:0,motion*pace);
                if(detached || k.Vaulting || k.EFrame>=23) strength=0;
                support=MoveTowards(support,strength,1f/7);
                if(!detached && special==0 && !swing && guard<=0) support=Min(support,pace*motion);
                if(!detached && (special==0 || grip))SupportGrip(SmoothStep(0,1,support),regrip);
            }
            // E can now land on the far side of the arena. Include the detached
            // blade in its shared skin bounds, even with the caster off-screen.
            var bounds=new Bounds(Vector3.up,Vector3.one*10);
            if(detached)
            {
                bounds.Encapsulate(new Bounds(links[40].bone.InverseTransformPoint(Hilt),Vector3.one*7));
            }
            body.localBounds=bounds;
            bool resting=play && !active && !air && !duck && k.Action==ActionId.Idle &&
                !detached && motion<.08f && travel.sqrMagnitude<.000001f && jump<0;
            bool stowed=idleTicks>=30 && play && !active && !sprint && !detached;
            idleTicks=stowed?30:resting?Min(30,idleTicks+1):0;
            carryPhase=MoveTowards(carryPhase,idleTicks>=30?1:0,1f/(idleTicks>=30?58:active?10:22));
            if(carryPhase>0)
            {
                var sword=links[2].bone;
                float amount=Holster;
                var pos=sword.position;
                var rotation=sword.rotation;
                var trunk=links[27].bone;
                var shoulder=links[7].bone;
                shoulder.RotateAround(shoulder.position,basis.right,-38*amount);
                float lift=Sin(PI*amount);
                var sway=basis.InverseTransformPoint(trunk.position);
                var seat=basis.TransformPoint(1.04f+.35f*sway.x,1.55f+.46f*(sway.y-1.4f),-.65f);
                var rest=basis.rotation*Quaternion.LookRotation(new Vector3(-.919f,-.394f,0),Vector3.back);
                sword.SetPositionAndRotation(Vector3.Lerp(pos,seat,amount)+
                    (.27f*basis.right+.21f*basis.up-.45f*basis.forward)*lift,
                    StowRotation(rotation,rest,amount));
            }
            // During the draw the idle/holster blend can dip below both keyed poses.
            // Rotate about the wrist so the grip and length stay fixed.
            if((swing || Pulling || play && special==0 && !k.Transformed) && Tip.y<basis.position.y+.025f)
            {
                var hand=links[4].bone;
                var arm=Tip-hand.position;
                var planar=Vector3.ProjectOnPlane(arm,Vector3.up);
                float dy=basis.position.y+.035f-hand.position.y;
                if(planar.sqrMagnitude>.0001f)
                {
                    var corrected=planar.normalized*Sqrt(Max(0,arm.sqrMagnitude-dy*dy))+Vector3.up*dy;
                    hand.rotation=Quaternion.FromToRotation(arm,corrected)*hand.rotation;
                    if(play && support>0)SupportGrip(SmoothStep(0,1,support),regrip);
                }
            }
            // Brace across the chest using the same two-arm reach solver as the ritual.
            if(BlockWeight>0 && !k.Transformed && !detached)
            {
                var hand=links[4].bone;
                var sword=links[2].bone;
                // Begin at the same held F pose. Settle back on the catch,
                // fight the pressure in two pulses, drive clear and ease out.
                float beat=BlockBeat;
                float age=Max(0,beat-.14f);
                float jolt=Sin(age*53)*Exp(-16*age);
                float pressure=EaseR(.14f,.235f,beat)*(1-EaseR(.42f,.68f,beat));
                float bind=EaseR(.18f,.24f,beat)*(1-EaseR(.685f,.77f,beat));
                float resist=bind*(Sin(age*26)+.29f*Sin(age*83));
                float shove=EaseR(.63f,.77f,beat)*(1-EaseR(.78f,.98f,beat));
                float absorb=.76f*pressure+.79f*jolt+.16f*resist;
                float settle=EaseR(.78f,.97f,beat);
                var blockEdge=new Vector3(-.91f,.33f-.16f*absorb+.15f*shove-.21f*settle,
                    .24f+.17f*shove+.06f*resist);
                var braceRotation=basis.rotation*Quaternion.LookRotation(blockEdge,Vector3.forward);
                var grip=basis.TransformPoint(.48f+.037f*resist,1.21f-.095f*absorb+.057f*shove-.17f*settle,
                    .63f-.16f*absorb+.19f*shove);
                Reach(links[7].bone,links[6].bone,hand,grip,
                    Quaternion.Slerp(hand.rotation,braceRotation,BlockWeight),BlockWeight);
                sword.SetPositionAndRotation(Vector3.Lerp(sword.position,hand.position,BlockWeight),
                    Quaternion.Slerp(sword.rotation,braceRotation,BlockWeight));
                SupportGrip(BlockWeight);
            }
            if(k.Transformed && tree==null)
            {
                tree=new Heartwood(basis,paint,body);
                roots=new RitualGrowth(basis,paint);
            }
            float ritualAge=k.RitualPose;
            if(k.Protected)
            {
                float rise=k.Return>0?EaseR(93,106,k.ReturnPose)*(1-EaseR(122,154,k.ReturnPose)):0;
                Kneel(basis,33,1,k.Ritual>0?EaseR(6,29,ritualAge):rise);
                Kneel(basis,39,-1,k.Ritual>0?EaseR(8,32,ritualAge):rise);
            }
            tree?.Pose(k,stride,motion,links[40].bone,links[2].bone,body,links[27].bone);
            // Release the hilt before the sword turns back towards Sloan.
            if(k.Ritual>0 && ritualAge<8)RitualGrip(ritualAge);
            if(k.Return>0 && k.ReturnPose>=92)
            {
                var blade=links[2].bone;
                var pos=blade.position;
                var rot=blade.rotation;
                float age=k.ReturnPose;
                float palmBrace=EaseR(92,100,age)*(1-EaseR(125,149,age));
                if(palmBrace>0)
                {
                    var down=basis.rotation*Quaternion.Euler(79,0,0);
                    Reach(links[14].bone,links[13].bone,links[11].bone,basis.TransformPoint(-.49f,.09f,.96f),down,palmBrace);
                    Reach(links[7].bone,links[6].bone,links[4].bone,basis.TransformPoint(.37f,.09f,.84f),down,palmBrace);
                }
                float returnGrip=EaseR(132,154,age)*(1-EaseR(210,240,age));
                var target=pos+blade.TransformVector(.011f,-.041f,-.054f);
                Reach(links[7].bone,links[6].bone,links[4].bone,target,
                    Quaternion.Slerp(links[4].bone.rotation,rot,returnGrip),returnGrip);
                blade.SetPositionAndRotation(pos,rot);
                SupportGrip(returnGrip*EaseR(145,167,age),1);
                blade.SetPositionAndRotation(pos,rot);
            }
            if(tree!=null)roots.Socket(k,tree.Chest,body,links[27].bone);
            if(tree!=null)tree.Portrait=links[26].bone.localToWorldMatrix*portraitBind;
            roots?.Pose(k,tree!=null?tree.Portrait:Matrix4x4.identity,links[2].bone,links[27].bone,links[7].bone,links[14].bone,
                links[6].bone,links[13].bone,links[31].bone,links[37].bone);
            tendrils.Draw(links[27].bone,links[2].bone,carryPhase,k.Tick);
            cloak.Pose(links[27].bone,links[2].bone,Holster,turn,travel,play,tree?.HumanScale??1);

            armor.ExpressionState=k;
            armor.Pose(fury,play);
            HiltBefore=Hilt;BladeBefore=links[2].bone.rotation;
        }
    }
}

