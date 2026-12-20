using UnityEngine;
using System.Collections.Generic;
using System.IO;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Crickykaiser
{
    // The two meshes share a bind rig. Sample the Blender IK solution directly in
    // character space so neither FBX axis conversion nor key reduction moves the grips.
    internal sealed class IronMotion
    {
        struct Joint
        {
            public Vector3 position;
            public Quaternion rotation;
        }
        sealed class Bank
        {
            public readonly string[] names;
            public readonly Dictionary<string,Joint[]> clips=new Dictionary<string,Joint[]>();
            public Bank()
            {
                names=ReadBank("RoyalMotion");
                ReadBank("RoyalStride");
                ReadBank("RoyalSpells");
                ReadBank("RoyalFall");
                ReadBank("RoyalSip");
                ReadBank("RoyalDivine");
                ReadBank("RoyalVariation");
            }
            string[] ReadBank(string bank)
            {
                using(var reader=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Kaiser/"+bank).bytes)))
                {
                    int count=reader.ReadInt32(), clipsCount=reader.ReadInt32();
                    var names=new string[count];
                    for(int i=0;i<count;i++)names[i]=reader.ReadString();
                    if(this.names!=null && !System.Linq.Enumerable.SequenceEqual(names,this.names))
                        throw new InvalidDataException("Mismatched Royal skeleton");
                    for(int i=0;i<clipsCount;i++)
                    {
                        var name=reader.ReadString();
                        int frameCount=reader.ReadInt32();
                        if(bank!="RoyalSpells" && (name=="Gate" || name=="Drain"))
                        {
                            reader.BaseStream.Seek(frameCount*count*28,SeekOrigin.Current);
                            continue;
                        }
                        var frames=new Joint[frameCount*count];
                        for(int k=0;k<frames.Length;k++)
                        {
                            float x=reader.ReadSingle(),y=reader.ReadSingle(),z=reader.ReadSingle();
                            frames[k].position=new Vector3(x,z,-y);
                            x=reader.ReadSingle();y=reader.ReadSingle();z=reader.ReadSingle();
                            frames[k].rotation=new Quaternion(x,z,-y,reader.ReadSingle());
                        }
                        clips[name]=frames;
                    }
                    return names;
                }
            }
        }

        static Bank data;
        readonly int palmIndex;
        readonly Transform[] joints;
        readonly Quaternion[] bind;
        readonly Joint[] current,previous;
        readonly float sign;
        readonly Transform offArm,offElbow,offHand,hand,weapon,bell,helmet,head;
        readonly Transform body,spine;
        readonly Transform[] ornaments;
        public readonly Transform Root;
        public float StepPhase=>phase;
        public float GuardAmount;
        public float Sip=-1,Flex=-1;
        public bool Divine,SecondPair;
        // Remove the imported glove rest basis, then rotate from the knuckle
        // axis to the label. The lid opening faces the drinker along local -Z.
        readonly Quaternion canSocket;
        // Matches lowGrip in royal_sip.py. Slide the palm to the base to
        // present the label, then back to the lid for the tab and squeeze.
        static float GripSlide(float t,float start,float stop)
            =>SmoothStep(0,1,InverseLerp(start,stop,t));
        public Vector3 CanCenter
        {
            get
            {
                float t=Sip;
                if(t<0)return offHand.position;
                float low=1-GripSlide(t,.154f,.193f)
                    +GripSlide(t,.23f,.266f)*(1-GripSlide(t,.323f,.391f))
                    +GripSlide(t,.687f,.747f)*(1-GripSlide(t,.786f,.82f));
                return offHand.position+CanRotation*Vector3.up*(.160f*low*Root.lossyScale.y);
            }
        }
        public Quaternion CanRotation=>offHand.rotation*canSocket;
        public bool Striding=>walking && !airborne;
        public Vector3 BellPosition=>bell.position;
        readonly Vector3 bellScale;
        public void CrownWeight(float amount)=>bell.localScale=bellScale*Lerp(1,.005f,amount);
        public Vector3 Shaft=>(bell.position-weapon.position).normalized;
        // FBX bones use centimetre-scale parents. Keep mineral detail in metres.
        public Matrix4x4 HeadSpace=>Matrix4x4.TRS(head.position,head.rotation,Root.lossyScale).inverse;
        string last;
        float gripOffset,priorGrip,carry,blend,phase,death,landing;
        Vector3 velocity;
        bool airborne,walking,strafe,retreat;
        const float LandingDuration=.32f;
        float strideWeight,runWeight,airPhase,priorHeight;
        readonly int bodyIndex;
        bool liftCarry;
        Vector3 heading;
        readonly Boot lead,trail;
        
        // The authored velvet panel is separate from the riding coat. Rebuild
        // its pleats over spring-driven cross sections, with a stitched yoke.
        sealed class Mantle
        {
            const int W=41,H=23;
            readonly Mesh fabric;
            readonly Vector3[] verts=new Vector3[W*H],world=new Vector3[W*H];
            readonly float[] bend=new float[H],sway=new float[H],rate=new float[H],turn=new float[H];
            float clock,oldYaw,oldHeight,speed,spin,lift;
            bool valid;
            public Mantle(Transform root,Material mat)
            {
                var o=new GameObject("Royal velvet");
                o.transform.SetParent(root,false);
                fabric=new Mesh{name="Royal velvet"};
                fabric.MarkDynamic();
                var colors=new Color[W*H];
                var uv=new Vector2[W*H];
                var indices=new int[(W-1)*(H-1)*6];
                int p=0;
                for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                {
                    int k=y*W+x;
                    bool edge=x==0||x==W-1||y==H-1;
                    bool braid=x==1||x==W-2||y==H-2;
                    colors[k]=edge?new Color(.112f,.004f,.009f,.16f):
                        braid?new Color(.43f,.194f,.041f,.78f):new Color(.34f,.012f,.023f,.16f);
                    uv[k]=new Vector2(x/(W-1f),y/(H-1f));
                    if(x==0||y==0)continue;
                    indices[p++]=k-W-1;indices[p++]=k-W;indices[p++]=k;
                    indices[p++]=k-W-1;indices[p++]=k;indices[p++]=k-1;
                }
                fabric.vertices=verts;fabric.triangles=indices;fabric.colors=colors;fabric.uv=uv;
                o.AddComponent<MeshFilter>().sharedMesh=fabric;
                o.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
            public void Release()=>Object.Destroy(fabric);
            public void Tick(Transform root,Transform neck,Transform hips,Quaternion chest,
                float pace,float dt,bool reset)
            {
                dt=Min(.05f,dt);
                var anchor=root.InverseTransformPoint(neck.position);
                var waist=root.InverseTransformPoint(hips.position);
                float yaw=root.eulerAngles.y+Atan2((chest*Vector3.forward).x,(chest*Vector3.forward).z)*Rad2Deg;
                bool snap=reset||!valid;
                float step=Max(.001f,dt);
                speed=Lerp(speed,Clamp01(pace/12),1-Exp(-9*dt));
                spin=Lerp(spin,snap?0:Clamp(DeltaAngle(oldYaw,yaw)/(300*step),-1,1),1-Exp(-14*dt));
                lift=Lerp(lift,snap?0:Clamp((oldHeight-root.position.y)/(step*8),-1,1),1-Exp(-12*dt));
                oldYaw=yaw;oldHeight=root.position.y;valid=true;
                clock+=dt*(3.3f+speed*4);
                var mid=anchor;
                var back=chest*Vector3.back;
                var across=chest*Vector3.right;
                for(int y=0;y<H;y++)
                {
                    float t=y/(H-1f);
                    float ripple=Sin(clock-6.5f*t);
                    float target=.12f+speed*(.41f+.42f*t)+Max(0,lift)*.57f+Abs(spin)*.23f+
                        (.065f+.26f*speed)*ripple+.055f*Sin(clock*1.81f-9*t);
                    float side=.8f*spin+t*(.083f+.11f*speed)*Sin(clock*.81f-5*t);
                    if(snap){bend[y]=target;sway[y]=side;rate[y]=turn[y]=0;}
                    float omega=Lerp(32,9,t);
                    for(float left=dt;left>0;left-=.008f)
                    {
                        float h=Min(.008f,left);
                        rate[y]+=h*(omega*omega*(target-bend[y])-1.38f*omega*rate[y]);
                        turn[y]+=h*(omega*omega*(side-sway[y])-1.34f*omega*turn[y]);
                        bend[y]+=rate[y]*h;sway[y]+=turn[y]*h;
                    }
                    float roll=SmoothStep(0,1,t/.85f);
                    if(y>0)
                    {
                        float a=bend[y];
                        var fall=new Vector3(sway[y],-Cos(a),-Sin(a)).normalized;
                        var tangent=Vector3.Lerp(chest*Vector3.down,fall,SmoothStep(0,1,t/.32f)).normalized;
                        mid+=tangent*(2.54f/(H-1));
                    }
                    var right=Vector3.Slerp(across,Vector3.right,Min(1,roll+.28f*SmoothStep(0,1,t/.23f)));
                    float width=.55f+.34f*Pow(t,.72f)+.14f*speed*t;
                    for(int x=0;x<W;x++)
                    {
                        float u=x*2f/(W-1)-1;
                        float wave=Sin(15*u+.79f*Sin(clock*.78f-4*t)+t*2);
                        float folds=(.068f*wave+.018f*Sin(30*u+2*t))*SmoothStep(0,1,t/.21f);
                        float flutter=t*t*(.083f+.15f*speed)*Sin(5*u+clock*1.24f-6*t);
                        var v=mid+right*(width*u);
                        var normal=Vector3.Slerp(back,Vector3.back,roll);
                        v+=normal*(.025f+.12f*(1-u*u)*(1-SmoothStep(0,1,t/.08f))+.17f*SmoothStep(0,1,t/.08f)+folds+flutter);
                        v.y+=t*t*(.09f*u*u+flutter+.025f*wave)-.058f*u*u*(1-t);
                        // Push the descending cloth away from the cuirass and
                        // belt after folds are added. Keep the hem above ground.
                        if(t>.08f && t<.38f)
                        {
                            var local=Quaternion.Inverse(chest)*(v-anchor);
                            float gap=.16f-.12f*local.x*local.x;
                            v+=back*Max(0,local.z+gap)*(1-SmoothStep(0,1,(t-.24f)/.14f));
                        }
                        int index=y*W+x;
                        if(!snap && t>.14f)
                        {
                            // Carry the cloth through a turn in world space.
                            // Cap extension, then project it outside the belt.
                            Vector3 prior=root.InverseTransformPoint(world[index]);
                            float lag=SmoothStep(0,1,(t-.14f)/.86f);
                            var offset=prior-v;
                            offset.y*=.64f;
                            float decay=Exp(-dt*Lerp(52,10,lag));
                            v+=Vector3.ClampMagnitude(offset,.9f*lag)*decay;
                        }
                        if(t>.18f)
                        {
                            float lower=SmoothStep(0,1,(t-.18f)/.26f);
                            float clearance=.55f+.21f*speed+.1f*t;
                            v.z=Lerp(v.z,Min(v.z,waist.z-clearance+.06f*wave),lower);
                        }
                        v.y=Max(.075f,v.y);
                        verts[index]=v;
                        world[index]=root.TransformPoint(v);
                    }
                }
                fabric.vertices=verts;fabric.RecalculateNormals();fabric.RecalculateBounds();
            }
        }
        readonly Mantle mantle;
        readonly Transform capeAnchor,chestBone;
        readonly Quaternion chestRest;
        public void Release()=>mantle?.Release();
        void Drape(float dt,bool snap)
        {
            var delta=Quaternion.Inverse(Root.rotation)*chestBone.rotation*Quaternion.Inverse(chestRest);
            mantle?.Tick(Root,capeAnchor,body,delta,velocity.magnitude,dt,snap);
        }


        // The Royal clips provide the pelvis, armour and ankle orientation.
        // Resolve the soles against world travel so a speed or heading change
        // cannot slide a loaded boot backward with the animation cycle.
        sealed class Boot
        {
            readonly Transform hip,knee,foot;
            readonly float side,offset;
            readonly Quaternion soleRest;
            bool planted;
            Vector3 held,release;
            Quaternion plantedRotation;
            public Boot(Dictionary<string,Transform> joints,string suffix,float direction,float phaseOffset,Transform root)
            {
                hip=joints["Hip"+suffix];knee=joints["Knee"+suffix];foot=joints["Foot"+suffix];
                soleRest=Quaternion.Inverse(root.rotation)*foot.rotation;
                side=direction;offset=phaseOffset;
            }
            public void Clear(){planted=false;release=Vector3.zero;}
            public void Place(Transform root,Vector3 heading,float phase,float length,float sprint,float weight,float scale,Vector3 sink)
            {
                // The body moved after the baked pose. Return the sole to its
                // contact point, even for a jump landed without movement input.
                var sole=foot.position-sink;
                if(weight<=0 || heading.sqrMagnitude<.01f)
                {
                    Clear();
                    if(sink.sqrMagnitude>1e-8f)Solve(root,sole,foot.rotation,1,scale);
                    return;
                }
                float cycle=Repeat(phase+offset,1);
                float stance=Lerp(.515f,.36f,sprint);
                float support=Clamp01(cycle/stance);
                float swing=Clamp01((cycle-stance)/(1-stance));
                float wave=Sin(PI*swing),roll=Sin(2*PI*swing);
                float reach=.5f*stance*length;
                float along=cycle<stance?reach-length*cycle:
                    Lerp(-reach,reach,SmoothStep(0,1,swing))-length*(1-stance)*roll/(2*PI*(1+6*wave));
                float lateral=Vector3.Dot(root.right,heading);
                float forward=Vector3.Dot(root.forward,heading);
                float width=Lerp(.293f,.31f,sprint);
                var goal=root.position+scale*(root.right*(side*width)+heading*along+Vector3.up*.18f
                    -root.forward*(.054f*Max(0,forward)));
                // Side steps stagger the passing feet rather than crossing ankles.
                var outside=side*root.right;
                float clearance=Vector3.Dot(goal-root.position,outside)/scale;
                goal+=scale*(outside*Max(0,.204f-clearance)+root.forward*(side*lateral*.19f));
                var ankle=Quaternion.AngleAxis(15*lateral+side*5,Vector3.up)*root.rotation;
                if(cycle<stance)
                {
                    if(!planted){held=goal;plantedRotation=ankle;planted=true;}
                    // When the player reverses, allow the supporting leg to pivot.
                    held=goal+Vector3.ClampMagnitude(held-goal,.28f*scale);
                    plantedRotation=Quaternion.RotateTowards(ankle,plantedRotation,33);
                    goal=held;
                    ankle=plantedRotation;
                }
                else
                {
                    if(planted)
                    {
                        release=Vector3.ClampMagnitude(held-goal,.28f*scale);
                        planted=false;
                    }
                    float unwind=1-SmoothStep(0,1,swing/.45f);
                    goal+=unwind*release;
                    goal+=Vector3.up*scale*(wave*wave*Lerp(.139f,.49f,sprint));
                }
                // Rotate around the heel on contact and the front of the sole
                // at push-off. Lock the contact point, not the ankle joint.
                float heel=Lerp(-10,-11,sprint),push=Lerp(16,31,sprint);
                float toe=heel*(1-SmoothStep(0,1,support/.22f))+push*SmoothStep(0,1,(support-.64f)/.36f);
                if(cycle>=stance)
                {
                    float flick=Sin(PI*Clamp01(swing/.45f));
                    toe=SmoothStep(push,heel,(swing-.15f)/.69f)+5*flick*flick;
                }
                toe*=forward<0?.6f*forward:forward;
                var pivot=new Vector3(0,-.18f,toe>=0?.51f:-.18f);
                var pitch=Quaternion.AngleAxis(toe,Vector3.right);
                goal+=scale*(ankle*(pivot-pitch*pivot));
                ankle=ankle*pitch*soleRest;
                Solve(root,Vector3.Lerp(sole,goal,weight),Quaternion.Slerp(foot.rotation,ankle,weight),weight,scale);
            }
            void Solve(Transform root,Vector3 end,Quaternion ankle,float weight,float scale)
            {
                var h=hip.position;
                float a=Vector3.Distance(h,knee.position),b=Vector3.Distance(knee.position,foot.position);
                if(Min(a,b)<.001f)return;
                // A small loaded hip drop absorbs the last centimetres of reach.
                float reach=Max(.001f,a+b-.01f*scale);
                var delta=end-h;
                float available=Sqrt(Max(0,reach*reach-delta.x*delta.x-delta.z*delta.z));
                float drop=Clamp(-delta.y-available,0,.12f*scale)*weight;
                h-=Vector3.up*drop;
                hip.position=h;
                var axis=(end-h).normalized;
                if(axis.sqrMagnitude<.5f)return;
                float span=Clamp((end-h).magnitude,Abs(a-b)+.001f,a+b-.001f);
                float bend=(a*a-b*b+span*span)/(2*span);
                var pole=Vector3.ProjectOnPlane(root.forward+root.right*(side*.12f),axis).normalized;
                var joint=axis*bend+pole*Sqrt(Max(0,a*a-bend*bend));
                hip.rotation=Quaternion.FromToRotation(knee.position-h,joint)*hip.rotation;
                knee.rotation=Quaternion.FromToRotation(foot.position-knee.position,axis*span-joint)*knee.rotation;
                foot.rotation=ankle;
            }
        }
        public IronMotion(Transform parent,string path,Material material)
        {
            if(data==null)data=new Bank();
            Root=new GameObject("Iron Warden").transform;
            Root.SetParent(parent,false);
            var pivot=new GameObject("Facing").transform;
            pivot.SetParent(Root,false);
            var mesh=Object.Instantiate(Resources.Load<GameObject>(path),pivot,false);
            // RoyalWarden imports on the first Vigil key. Recover the skin's actual
            // rest matrices before both the runtime and the replay cache their bases.
            // Otherwise the shaft inherits Vigil's tilt a second time while Bell
            // receives its independent position, splitting the weapon at contact.
            var rest=new Dictionary<Transform,Matrix4x4>();
            foreach(var skin in mesh.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var bones=skin.bones;
                var poses=skin.sharedMesh.bindposes;
                var world=skin.transform.localToWorldMatrix;
                for(int i=0;i<bones.Length && i<poses.Length;i++)
                    if(bones[i])rest[bones[i]]=world*poses[i].inverse;
            }
            foreach(var joint in mesh.GetComponentsInChildren<Transform>(true))
                if(rest.TryGetValue(joint,out var matrix))
                    joint.SetPositionAndRotation(matrix.GetColumn(3),matrix.rotation);
            var nodes=new Dictionary<string,Transform>();
            foreach(var node in mesh.GetComponentsInChildren<Transform>(true))nodes[node.name]=node;
            foreach(var skin in mesh.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.sharedMaterial=material;
                skin.updateWhenOffscreen=true;
            }
            Vector3 forward=Root.InverseTransformPoint(nodes["Knee-1"].position)-Root.InverseTransformPoint(nodes["Hip-1"].position);
            forward.y=0;
            pivot.localRotation=Quaternion.FromToRotation(forward,Vector3.forward);
            sign=Sign(Vector3.Dot(nodes["Arm1"].position-nodes["Arm-1"].position,Root.right));
            lead=new Boot(nodes,"1",sign,0,Root);
            trail=new Boot(nodes,"-1",-sign,.5f,Root);
            capeAnchor=nodes["Cape"];chestBone=nodes["Chest"];
            chestRest=Quaternion.Inverse(Root.rotation)*chestBone.rotation;
            if(nodes.TryGetValue("Brocade",out var velvet) && velvet.TryGetComponent<SkinnedMeshRenderer>(out var panel))
            {
                panel.enabled=false;
                mantle=new Mantle(Root,material);
            }
            offArm=nodes["Arm1"];offElbow=nodes["Elbow1"];offHand=nodes["Hand1"];
            canSocket=Quaternion.Inverse(offHand.rotation)*Root.rotation*Quaternion.AngleAxis(77*sign,Vector3.up);
            hand=nodes["Hand-1"];weapon=nodes["Mace"];bell=nodes["Bell"];
            bellScale=bell.localScale;
            helmet=nodes["Visor"];head=nodes["Helm"];
            body=nodes["Body"];spine=nodes["Spine"];
            var crown=new List<Transform>();
            foreach(string key in new[]{"Mantle-1","Mantle1","Eclipse","Infernal-1","Infernal1"})
                if(nodes.TryGetValue(key,out var part))crown.Add(part);
            ornaments=crown.ToArray();
            bodyIndex=System.Array.IndexOf(data.names,"Body");
            palmIndex=System.Array.IndexOf(data.names,"Hand-1");
            int count=data.names.Length;
            joints=new Transform[count];bind=new Quaternion[count];current=new Joint[count];previous=new Joint[count];
            for(int j=0;j<count;j++)
            {
                if(!nodes.TryGetValue(data.names[j],out joints[j]))continue;
                bind[j]=Quaternion.Inverse(Root.rotation)*joints[j].rotation;
            }
        }

        public void Brace(Vector3 point,float weight,bool heavy)
        {
            var dir=point-hand.position;
            if(dir.sqrMagnitude<.001f)return;
            var correction=Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(bell.position-hand.position,dir),weight);
            // Only carry the supporting palm along when it was on the shaft.
            var axis=(bell.position-hand.position).normalized;
            var support=offHand.position-hand.position;
            if(Vector3.Dot(axis,support)<0 && Vector3.Cross(axis,support).magnitude<.02f*Root.lossyScale.x)
            {
                Vector3 a=offArm.position,e=offElbow.position,p=offHand.position;
                Vector3 goal=hand.position+correction*support;
                float upper=(e-a).magnitude,lower=(p-e).magnitude,distance=(goal-a).magnitude;
                if(distance>=upper+lower||distance<=Abs(upper-lower))return;
                var ray=(goal-a)/distance;
                float along=(upper*upper+distance*distance-lower*lower)/(2*distance);
                var bend=Vector3.ProjectOnPlane(e-a,ray).normalized;
                if(bend.sqrMagnitude<.5f)return;
                var pivot=a+ray*along+bend*Sqrt(Max(0,upper*upper-along*along));
                var orientation=correction*offHand.rotation;
                offArm.rotation=Quaternion.FromToRotation(e-a,pivot-a)*offArm.rotation;
                offElbow.rotation=Quaternion.FromToRotation(offHand.position-offElbow.position,goal-pivot)*offElbow.rotation;
                offHand.rotation=orientation;
            }
            hand.rotation=correction*hand.rotation;
            weapon.position=hand.position+correction*(weapon.position-hand.position);
            weapon.rotation=correction*weapon.rotation;
        }
        public void Regalia(float power)
        {
            foreach(var joint in ornaments)joint.localScale=Vector3.one*Max(.0001f,power);
        }
        void Sample(string clip,float fraction,bool exact,string gait=null)
        {
            Joint[] frames=data.clips[clip];int count=joints.Length;
            float cursor=Clamp01(fraction)*(frames.Length/count-1);
            int a=FloorToInt(cursor),b=Min(a+1,frames.Length/count-1);
            float u=cursor-a;
            if(clip!=last)
            {
                // Both pairs share authored handoff poses. Only a short correction
                // is needed here, while a late input still gets a full crossfade.
                bool linked=fraction>.16f && fraction<.245f && last!=null &&
                    ((last.StartsWith("Sweep") && clip.StartsWith("Sweep")) ||
                     ((last.StartsWith("DivineL") || last.StartsWith("DivineR")) &&
                      (clip.StartsWith("DivineL") || clip.StartsWith("DivineR"))));
                priorGrip=gripOffset;blend=last==null?1:linked?.35f:0;
                System.Array.Copy(current,previous,count);last=clip;
            }
            blend=exact?1:Min(1,blend+Time.deltaTime*(clip=="Land"||clip=="LandCarry"?15:clip=="Jump"||clip=="JumpCarry"?12:8));
            float transition=SmoothStep(0,1,blend);
            // During the lift the torso must travel with the gait pelvis, or
            // the upper armour floats while the legs are already stepping.
            var transfer=Vector3.zero;
            if(gait!=null)
            {
                var stride=data.clips[gait];
                float f=(airborne?airPhase:phase)*(stride.Length/count-1);
                int k=FloorToInt(f)*count+bodyIndex;
                transfer=Vector3.Lerp(stride[k].position,stride[k+count].position,f-Floor(f))
                    -Vector3.Lerp(frames[a*count+bodyIndex].position,frames[b*count+bodyIndex].position,u);
            }
            var root=Root.rotation;
            Vector3 origin=Vector3.zero,axis=Vector3.forward;
            for(int i=0;i<count;i++)
            {
                if(!joints[i])continue;
                var l=frames[a*count+i];var r=frames[b*count+i];
                float mix=u;
                // Let the legs keep walking during the shoulder transfer.
                string bone=data.names[i];
                bool leg=gait!=null&&(bone.StartsWith("Hip")||bone.StartsWith("Knee")||bone.StartsWith("Foot")||bone.StartsWith("Toe"));
                if(leg)
                {
                    var stride=data.clips[gait];
                    float f=(airborne?airPhase:phase)*(stride.Length/count-1);
                    int left=FloorToInt(f);
                    mix=f-left;
                    l=stride[left*count+i];r=stride[(left+1)*count+i];
                }
                var p=Vector3.Lerp(l.position,r.position,mix);

                if(gait!=null&&!leg&&bone!="Root")p+=transfer;
                var q=Quaternion.Slerp(l.rotation,r.rotation,mix);
                if(blend<1)
                {
                    p=Vector3.Lerp(previous[i].position,p,transition);
                    q=Quaternion.Slerp(previous[i].rotation,q,transition);
                }
                if(bone=="Mace")
                {
                    axis=q*Vector3.up;
                    // Rebuild the weapon around the sliding lead palm even during blends.
                    float left=Vector3.Dot(frames[a*count+palmIndex].position-l.position,l.rotation*Vector3.up);
                    float right=Vector3.Dot(frames[b*count+palmIndex].position-r.position,r.rotation*Vector3.up);
                    float slide=Lerp(left,right,u);
                    gripOffset=Lerp(priorGrip,slide,transition);
                    origin=p=current[palmIndex].position-axis*gripOffset;
                }
                if(bone=="Bell")p=origin+axis*1.8f;
                if(bone=="Impact")p=origin+axis*2.15f;
                current[i].position=p;current[i].rotation=q;
                p.x*=sign;q.y*=sign;q.z*=sign;
                joints[i].SetPositionAndRotation(Root.TransformPoint(p),root*q*bind[i]);
            }
        }
        Vector3 LoadBody(float size,float load,float seat)
        {
            float cycle=phase*2*PI;
            float beat=Repeat(2*phase,1);
            // Reserve the deep compression for landing. The authored gait
            // already moves the weight across each planted boot.
            float plant=SmoothStep(0,1,beat/.25f)*(1-SmoothStep(0,1,(beat-.25f)/.62f));
            float sprint=runWeight*Max(0,Vector3.Dot(heading,Root.forward));
            float sink=load*plant*Lerp(.008f,.024f,runWeight);
            var shift=-size*Root.up*sink;
            body.position+=shift;
            // The belt visor and weapon are siblings of Body in the Blender rig.
            helmet.position+=shift;
            weapon.position+=shift;
            float pitch=load*(sprint*.62f+plant*.48f);
            float turn=load*sign*Sin(cycle+.85f)*(.65f+sprint);
            var swing=Quaternion.AngleAxis(pitch,Root.right)*Quaternion.AngleAxis(turn,Root.up);
            var pivot=spine.position;
            spine.rotation=swing*spine.rotation;
            weapon.SetPositionAndRotation(pivot+swing*(weapon.position-pivot),swing*weapon.rotation);
            head.rotation=Quaternion.AngleAxis(-pitch*.72f,Root.right)*head.rotation;

            return shift;
        }
        public void Pose(Vector3 at,Vector3 forward,float size,float clock,Vector3 delta,KaiserController kit,
            int drill,Cue cue,float cast,bool shade=false,bool controlled=false,int strike=-1,float strikePhase=0)
        {
            Root.position=at;
            if(forward.sqrMagnitude>.001f)Root.rotation=Quaternion.LookRotation(forward);
            Root.localScale=Vector3.one*size;
            float dt=Time.deltaTime;
            if(shade){Sample("Vigil",Repeat(clock*.25f+.25f,1),false);Drape(dt,false);return;}
            bool teleport=delta.sqrMagnitude>9*size*size || last==null;
            if(teleport)
            {
                lead.Clear();trail.Clear();heading=velocity=Vector3.zero;
                phase=runWeight=strideWeight=0;
            }
            else if(dt>0)
                velocity=Vector3.Lerp(velocity,Vector3.ClampMagnitude(delta/dt,28),1-Exp(-24*dt));
            var move=Root.InverseTransformDirection(velocity);
            float speed=move.magnitude;
            walking=speed>(walking?.31f:.68f);
            if(walking)
            {
                strafe=Abs(move.x)>Abs(move.z)*(strafe?.84f:1.18f);
                if(Abs(move.z)>.17f*speed)retreat=move.z<0;
                heading=velocity.normalized;
            }
            runWeight=MoveTowards(runWeight,kit.Sprinting?1:0,dt*5);
            float length=Lerp(3.46f,5.68f,runWeight);
            if(kit.Duck)length=2.72f;
            // Distance drives cadence even on a slow frame. Never advance the
            // supporting foot on a paused frame, or turn in place at idle.
            if(!teleport && walking)phase=Repeat(phase+delta.magnitude/(size*length),1);
            death=kit.Health>0?0:death+dt;
            bool lifted=kit.Height>=.01;
            // A guest may skip the single grounded sample between consecutive jumps.
            bool relaunch=lifted && airborne && airPhase>.71f && priorHeight<.55f && kit.Height>priorHeight+.015f;
            priorHeight=(float)kit.Height;
            if((!airborne && lifted) || relaunch)
            {
                // Choose the takeoff matching the current grip. Both airborne
                // pairs have their own torso, hand and recovery keys.
                airPhase=0;
                strideWeight=0;
                lead.Clear();trail.Clear();
                liftCarry=carry>=.5f;
                carry=liftCarry?1:0;
            }
            if(airborne && !lifted)landing=LandingDuration;
            airborne=lifted;
            if(airborne)
            {
                landing=0;
                airPhase=Min(.995f,airPhase+dt/.79f);
            }
            else landing=Max(0,landing-dt);
            bool equip=kit.Ascend>10.25,remove=kit.Mog>10;
            bool slam=controlled?strike==0:kit.Slam>0;
            bool charge=slam && controlled && (strikePhase<.43f || strikePhase>.74f);
            bool flourish=Sip>=0 || Flex>=0;
            bool cutting=controlled?strike>0:kit.AttackCd>0&&kit.SwingTime>0;
            bool casting=cast<1 && (cue==Cue.Gate||cue==Cue.Vortex);
            bool drilling=drill>=0&&drill<=78;
            bool busy=death>0||equip||remove||slam||airborne||landing>0||drilling||cutting||casting||flourish;
            bool stepping=walking && !airborne && landing<.105f && !drilling && (!slam||charge) && death<=0 && (flourish||(!equip && !remove));
            strideWeight=MoveTowards(strideWeight,stepping?1:0,dt*(stepping?6:busy?10:6));
            if(!airborne && landing<=0 || slam || cutting || death>0)
                carry=busy?0:MoveTowards(carry,walking?1:0,dt*2.45f);
            string gait=kit.Duck?"Creep":strafe?(move.x*sign>0?"Left":"Right"):
                retreat?"Retreat":runWeight>.5f?"Sprint":"Walk";
            if(airborne)gait=liftCarry?"JumpCarry":"Jump";
            if(drilling)Sample("Stomp",drill/78f,drill>=10);
            else if(death>0)Sample("Fall",death,false);
            else if(Flex>=0 && !cutting && !slam && !airborne && GuardAmount<=0)Sample("Flex",Flex,false,walking||airborne?gait:null);
            else if(Sip>=0 && !cutting)Sample("Sip",Sip,false,walking||airborne?gait:null);
            else if(equip)Sample("Ascend",11.25f-(float)kit.Ascend,false);
            else if(remove)Sample("Ascend",(11.1f-(float)kit.Mog)/1.1f,false);
            else if(slam)
            {
                float swing=controlled?strikePhase:1-(float)kit.Slam/.92f;
                Sample(Divine?"DivineQ":!controlled && kit.Leap?"Leap":"Fault",swing,swing>=.43f,
                    (charge && walking)||airborne?gait:null);
            }
            else if(cutting)
            {
                int combo=controlled?strike:kit.Combo;
                float swing=controlled?strikePhase:1-(float)(kit.AttackCd/kit.SwingTime);
                string clip=Divine
                    ?(combo==2?(SecondPair?"DivineR2":"DivineR"):(SecondPair?"DivineL2":"DivineL"))
                    :combo==3?"Crush":combo==2?(SecondPair?"SweepR2":"SweepR"):(SecondPair?"SweepL2":"SweepL");
                Sample(clip,swing,false,walking||airborne?gait:null);

            }
            else if(casting)Sample(cue==Cue.Gate?"Gate":"Drain",cast,false);
            else if(airborne)Sample(liftCarry?"JumpCarry":"Jump",airPhase,false);
            else if(landing>0)Sample(liftCarry?"LandCarry":"Land",1-landing/LandingDuration,false);
            else if(GuardAmount>0 && data.clips.ContainsKey("Guard"))
            {
                carry=0;
                Sample("Guard",GuardAmount,false,walking||airborne?gait:null);
            }
            else if(walking)
            {
                if(carry<1)Sample("ShoulderUp",carry,false,gait);
                else Sample(gait,phase,false);
            }
            else if(carry>0)Sample("ShoulderDown",1-carry,false);
            else Sample(kit.Duck?"Crouch":"Vigil",Repeat(clock*.25f,1),false);

            float load=airborne?0:SmoothStep(0,1,strideWeight);
            float seat=SmoothStep(0,1,InverseLerp(.64f,.97f,carry));
            var sink=Vector3.zero;
            if(!busy && load>0)sink=LoadBody(size,load,seat);
            lead.Place(Root,heading,phase,length,runWeight,load,size,sink);
            trail.Place(Root,heading,phase,length,runWeight,load,size,sink);
            Drape(dt,teleport);
        }
    }
}
