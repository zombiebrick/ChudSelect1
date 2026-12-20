using UnityEngine;
using System.IO;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    internal sealed partial class Heartwood
    {
        readonly Transform root,tree;
        readonly Renderer[] garments;
        readonly Transform[] bones=new Transform[16];
        readonly Vector3[] bind=new Vector3[16];
        readonly Mesh mesh;
        readonly Material bark;
        readonly Vector3[] riseHip;
        readonly Quaternion[] risePose;
        readonly int riseStart;
        internal Matrix4x4 Portrait;
        public Matrix4x4 Chest=>bones[2].localToWorldMatrix*Matrix4x4.Translate(-bind[2]);

        // Blender motion layers carry angular offsets, compression and hand lag.
        // Sample before IK so fingertip and ankle targets always take priority.
        const int Channels=11;
        readonly int sampleCount;
        readonly float[] library;
        readonly float[] layer=new float[Channels];
        readonly int[] sequence=new int[7];
        int take;
        void Sample(int clip,float phase,float weight)
        {
            float u=Clamp01(phase)*(sampleCount-1);
            int key=Min(sampleCount-2,FloorToInt(u));
            int address=(clip*sampleCount+key)*Channels;
            for(int i=0;i<Channels;i++)
                layer[i]+=weight*Lerp(library[address+i],library[address+i+Channels],u-key);
        }
        bool covered;
        int priorSmash;
        float strikingSide=-1;
        Vector3 previous,heading;
        internal Vector3 HurlHand=>bones[6].TransformPoint(new Vector3(0,-.46f,.28f));
        internal Vector3 RightFist=>bones[6].TransformPoint(new Vector3(0,-.76f,0));
        internal Vector3 LeftFist=>bones[9].TransformPoint(new Vector3(0,-.76f,0));
        int landedLimb;
        internal bool Touchdown(out Vector3 point,out bool knuckle)
        {
            knuckle=landedLimb<=2;
            point=landedLimb==0?Vector3.zero:supports[landedLimb-1];
            return landedLimb!=0;
        }

        // A supporting knuckle holds a world point through weight transfer.
        // Release when a pivot would force the arm across the opposite shoulder.
        readonly Vector3[] supports=new Vector3[4];
        readonly bool[] supporting=new bool[4];
        Vector3 Brace(int j,Vector3 contact,bool plant,float phase,float stance)
        {
            if(plant && !supporting[j])
            {
                supports[j]=tree.TransformPoint(contact);
                if(phase<.095f)landedLimb=j+1;
            }
            supporting[j]=plant;
            if(!plant)return contact;
            float lockWeight=1-Ease(stance-.045f,stance,phase);
            var slip=Vector3.ClampMagnitude(tree.InverseTransformPoint(supports[j])-contact,.46f);
            return contact+slip*lockWeight;
        }

        float gait,speed,locomotion,run,turn,inertia;
        Quaternion facing;
        readonly Quaternion[] outgoing=new Quaternion[16];
        Vector3 oldHip;
        int previousAction=-1;
        float blend;

        // Save the post-IK pose on a state edge. Interruptions, landing into
        // another attack and returning to locomotion all start where we left off.
        void Transition(int next)
        {
            if(previousAction==next)return;
            blend=previousAction<0?1:0;
            previousAction=next;
            if(next>=3 && next<=6)
            {
                int first=next==6?12:next==4?18:next==5?22:26;
                take=first+sequence[next]++%(next==6?6:4);
            }
            oldHip=bones[0].localPosition;
            for(int i=0;i<bones.Length;i++)outgoing[i]=bones[i].localRotation;
        }

        // The Blender march and charge share four touchdown phases. Sample
        // both from distance, then project travel along the actor's heading.
        const int StrideSamples=65;
        readonly float[] strides=new float[2*StrideSamples*Channels];
        readonly float[] cycle=new float[2*Channels];
        void ReadStride(int side)
        {
            float u=Repeat(gait+.5f*side,1)*(StrideSamples-1);
            int key=Min(StrideSamples-2,FloorToInt(u));
            for(int i=0;i<Channels;i++)
            {
                int a=key*Channels+i,b=a+StrideSamples*Channels;
                cycle[side*Channels+i]=Lerp(Lerp(strides[a],strides[a+Channels],u-key),
                    Lerp(strides[b],strides[b+Channels],u-key),run);
            }
        }
        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
        static Vector3 Point(BinaryReader b)=>new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());

        public Heartwood(Transform owner,Material paint,SkinnedMeshRenderer baseSkin)
        {
            root=owner;
            previous=root.position;
            heading=root.forward;
            facing=root.rotation;
            var cloth=new System.Collections.Generic.List<Renderer>();
            foreach(var r in root.GetComponentsInChildren<Renderer>(true))
                if(r!=baseSkin && !(r is LineRenderer) && !(r is ParticleSystemRenderer) &&
                   (r is SkinnedMeshRenderer || r.name.Contains("mantle") || r.name=="Briar sling"))cloth.Add(r);
            garments=cloth.ToArray();
            tree=new GameObject("Heartwood Warden").transform;
            tree.SetParent(root,false);
            bark=new Material(Resources.Load<Shader>("HeartwoodBark"));
            bark.SetTexture("_Grain",paint.GetTexture("_Grain"));
            using(var b=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("HeartwoodV2").bytes)))
            {
                // Blender writes Unity axes, triangle winding and absolute bind pivots in metres.
                string[] names={"Hips","Spine","Chest","Crown","Right bough","Right forearm","Right maul",
                    "Left bough","Left forearm","Left maul","Right thigh","Right shin","Right root",
                    "Left thigh","Left shin","Left root"};
                if(b.ReadInt32()!=bones.Length)throw new InvalidDataException("Unexpected Warden skeleton");
                var inverse=new Matrix4x4[bones.Length];
                for(int i=0;i<bones.Length;i++)
                {
                    int parent=b.ReadInt32();
                    bind[i]=Point(b);
                    var node=bones[i]=new GameObject(names[i]).transform;
                    node.SetParent(parent<0?tree:bones[parent],false);
                    node.localPosition=bind[i]-(parent<0?Vector3.zero:bind[parent]);
                    inverse[i]=Matrix4x4.Translate(-bind[i]);
                }
                int n=b.ReadInt32();
                var indices=new int[3*b.ReadInt32()];
                var pos=new Vector3[n];
                var normals=new Vector3[n];
                var colors=new Color[n];
                var weights=new BoneWeight[n];
                for(int i=0;i<n;i++)
                {
                    pos[i]=Point(b);
                    normals[i]=Point(b);
                    colors[i]=new Color(b.ReadSingle(),b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                    weights[i]=new BoneWeight{
                        boneIndex0=b.ReadInt32(),boneIndex1=b.ReadInt32(),boneIndex2=b.ReadInt32(),boneIndex3=b.ReadInt32(),
                        weight0=b.ReadSingle(),weight1=b.ReadSingle(),weight2=b.ReadSingle(),weight3=b.ReadSingle()};
                }
                for(int i=0;i<indices.Length;i++)indices[i]=b.ReadInt32();
                mesh=new Mesh{name="Warden",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,
                    vertices=pos,normals=normals,colors=colors,bindposes=inverse,boneWeights=weights,triangles=indices};
                mesh.SetUVs(1,pos);
                riseStart=b.ReadInt32();
                int count=b.ReadInt32();
                riseHip=new Vector3[count];
                risePose=new Quaternion[count*bones.Length];
                for(int frame=0;frame<count;frame++)
                {
                    riseHip[frame]=Point(b);
                    for(int i=0;i<bones.Length;i++)
                        risePose[frame*bones.Length+i]=new Quaternion(b.ReadSingle(),b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                }
                int clips=b.ReadInt32();
                sampleCount=b.ReadInt32();
                if(clips!=30 || sampleCount!=33)throw new InvalidDataException("Warden motion library");
                library=new float[clips*sampleCount*Channels];
                for(int i=0;i<library.Length;i++)library[i]=b.ReadSingle();
                if(b.ReadInt32()!=2 || b.ReadInt32()!=StrideSamples)throw new InvalidDataException("Warden stride count");
                for(int i=0;i<strides.Length;i++)strides[i]=b.ReadSingle();
                if(b.BaseStream.Position!=b.BaseStream.Length)throw new InvalidDataException("Warden rise length");
            }
            var skin=tree.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=mesh;
            skin.sharedMaterial=bark;
            skin.bones=bones;
            skin.rootBone=tree;
            skin.quality=SkinQuality.Bone4;
            skin.localBounds=new Bounds(new Vector3(0,3,0),new Vector3(11,14,14));
        }

        public void Dispose()
        {
            Object.Destroy(mesh);
            Object.Destroy(bark);
        }

        // Solve in the Warden's local space so the rising trunk can change height without
        // stretching knees or elbows. The pole specifies which way the joint should fold.
        void Reach(int i,Vector3 goal,Vector3 pole,Quaternion endRotation)
        {
            var upper=bones[i];
            var lower=bones[i+1];
            Vector3 start=tree.InverseTransformPoint(upper.position);
            Vector3 delta=goal-start;
            Vector3 axis=delta.normalized;
            Vector3 a=bind[i+1]-bind[i],b=bind[i+2]-bind[i+1];
            float d=Clamp(delta.magnitude,Abs(a.magnitude-b.magnitude)+.001f,a.magnitude+b.magnitude-.001f);
            float x=(d*d+a.sqrMagnitude-b.sqrMagnitude)/(2*d);
            Vector3 elbow=axis*x+Vector3.ProjectOnPlane(pole,axis).normalized*Sqrt(Max(0,a.sqrMagnitude-x*x));
            // Keep each joint's transverse axis stable as a hand goes overhead.
            // FromToRotation alone flips the bark seam at the antipode.
            Quaternion Align(Vector3 from,Vector3 to)=>tree.rotation*
                Quaternion.LookRotation(to,Vector3.right)*Quaternion.Inverse(Quaternion.LookRotation(from,Vector3.right));
            upper.rotation=Align(a,elbow);
            lower.rotation=Align(b,axis*d-elbow);
            bones[i+2].rotation=tree.rotation*endRotation;
        }

        public float HumanScale=>1;
        public void Pose(PickleCombat k,float stride,float motion,Transform growth,Transform sword,SkinnedMeshRenderer skin,Transform torso)
        {
            float age=k.RitualPose;
            float back=k.ReturnPose;
            float size=k.Ritual>0?(age>=riseStart?1:0):k.Return>0?(back<228?1:0):k.Life>0?1:0;
            bool hidden=k.Life>0 || (k.Ritual>0 && age>=163) || (k.Return>0 && back<44);
            landedLimb=0;
            if(covered!=hidden)
            {
                foreach(var r in garments)if(r)r.forceRenderingOff=hidden;
                covered=hidden;
            }
            skin.forceRenderingOff=hidden;
            tree.gameObject.SetActive(size>.001f);
            if(k.Transformed)RitualGrowth.Place(k,root,growth,sword,skin,torso);
            Vector3 travel=Vector3.ProjectOnPlane(root.position-previous,Vector3.up);
            previous=root.position;
            if(size<=.001f)
            {
                previousAction=-1;
                speed=gait=locomotion=run=turn=inertia=0;
                System.Array.Clear(supporting,0,supporting.Length);
                heading=root.forward;
                facing=root.rotation;
                return;
            }
            // Buried titan uses full-size bones throughout. Stay in actor
            // space during the rise to prevent yaw drift at the planted hands.
            if(k.Return>0)
            {
                Collapse(back);
                return;
            }
            if(k.Ritual>0 && age<212)
            {
                Transition(7);
                tree.localScale=Vector3.one;
                tree.localRotation=Quaternion.identity;
                facing=root.rotation;
                float source=age;
                float sample=Clamp(source-riseStart,0,riseHip.Length-1);
                int a=FloorToInt(sample),b=Min(a+1,riseHip.Length-1);
                bones[0].localPosition=Vector3.Lerp(riseHip[a],riseHip[b],sample-a);
                for(int i=0;i<bones.Length;i++)
                    bones[i].localRotation=Quaternion.Slerp(risePose[a*bones.Length+i],risePose[b*bones.Length+i],sample-a);
                bark.SetFloat("_Reclaim",0);
                bark.SetFloat("_Heat",1+.62f*Ease(148,178,age));
                return;
            }
            Transition(k.Ritual>0?1:k.Return>0?2:k.Leap>0?3:k.Heavy>0?4:k.Hurl>0?5:k.Smash>0?6:0);
            // A short yaw follow-through takes the snap out of a strafing pivot.
            float steer=Vector3.SignedAngle(facing*Vector3.forward,root.forward,Vector3.up);
            turn=Lerp(turn,Clamp(steer/55,-1,1),.27f);
            facing=Quaternion.RotateTowards(facing,root.rotation,Min(21,3+Abs(steer)*.32f));
            tree.rotation=facing;
            float distance=travel.magnitude;
            if(distance>1 || k.Leap>0 || k.Life==0)distance=0;
            if(distance>.0001f)
                heading=Quaternion.AngleAxis(Clamp(Vector3.SignedAngle(heading,travel,Vector3.up),-19,19),Vector3.up)*heading;
            Vector3 direction=tree.InverseTransformDirection(heading);
            float sideStep=Abs(direction.x),retreat=Max(0,-direction.z);
            inertia=Lerp(inertia,Clamp((distance*60-speed)*.18f,-1,1),.18f);
            speed=Lerp(speed,distance*60,.24f);
            run=Lerp(run,Ease(5.15f,7.35f,speed),.18f);
            locomotion=Lerp(locomotion,Ease(.1f,3.5f,speed),.29f);
            // Keep the supporting hand inside its reach envelope on reversals.
            float period=Lerp(5.65f,6.50f,run)*(1-.26f*sideStep-.08f*retreat);
            gait=Repeat(gait+distance/period,12);
            ReadStride(0);
            ReadStride(1);

            float time=k.Tick/60f;
            float breath=Sin(time*2.46f);
            if(k.Smash>priorSmash)strikingSide=-strikingSide;
            priorSmash=k.Smash;
            float smash=k.Smash>0?52-k.Smash:0;
            // Load one shoulder, rotate through contact and let the free arm counterbalance.
            float follow=Ease(19,31,smash)*(1-Ease(34,52,smash));
            float twist=strikingSide*(25*Ease(0,19,smash)*(1-Ease(19,30,smash))-31*follow);
            // Earthfall braces low, extends overhead, then drives both fists into the turf.
            float heavy=k.Heavy>0?PickleCombat.HeavyTicks-k.Heavy:0;
            float brace=Ease(0,11,heavy)*(1-Ease(12,27,heavy));
            float lift=Ease(10,34,heavy)*(1-Ease(36,48,heavy));
            float crush=Ease(35,48,heavy)*(1-Ease(54,75,heavy));
            float recoil=Ease(48,51,heavy)*(1-Ease(51,59,heavy));
            float spring=Ease(48,56,heavy)*(1-Ease(56,66,heavy));
            float coil=Ease(4,22,heavy)*(1-Ease(26,46,heavy));
            float drive=Ease(39,48,heavy)*(1-Ease(56,76,heavy));
            float flight=k.Leap>0?45-k.Leap:0;
            float landed=k.LeapCd>260 && k.Leap==0?285-k.LeapCd:25;
            float land=1-Ease(4,24,landed);
            float charge=Ease(1,20,smash)*(1-Ease(20,29,smash));
            float tuck=Ease(0,14,flight)*(1-Ease(27,44,flight));
            float soar=Ease(1,12,flight)*(1-Ease(12,31,flight));
            float fold=k.Ritual>0?1-Ease(144,193,age):k.Return>0?Ease(0,19,back):0;
            float flare=k.Ritual>0?Ease(152,184,age)*(1-Ease(185,216,age)):0;
            float hit=Max(Ease(20,30,smash)*(1-Ease(34,52,smash)),Max(Ease(33,45,flight),land));
            float shock=Max(Ease(29,32,smash)*(1-Ease(32,40,smash)),Ease(0,3,landed)*(1-Ease(3,10,landed)));
            float toss=k.Hurl>0?PickleCombat.HurlTicks-k.Hurl:0;
            float dig=Ease(1,18,toss)*(1-Ease(22,36,toss));
            float rear=Ease(19,34,toss)*(1-Ease(37,46,toss));
            float cast=Ease(37,46,toss)*(1-Ease(48,79,toss));
            float throwWeight=Ease(0,12,toss)*(1-Ease(59,80,toss));
            twist+=32*rear-29*cast-13*dig+21*coil-11*drive+15*soar-8*tuck;
            float walk=locomotion*(1-Ease(0,6,flight))*(1-land)*(1-fold)*(1-throwWeight);
            walk*=1-Ease(0,8,heavy)*(1-Ease(68,76,heavy));
            float crawl=walk*(1-Ease(0,9,smash)*(1-Ease(42,52,smash)));
            // Keep the spine travelling forward between alternating strikes.
            // The shoulder line turns against the hips without a lateral lurch.
            float roll=cycle[4]*crawl;
            float swing=cycle[3]*crawl*direction.z;
            float bank=turn*crawl;
            float squat=.31f*brace+.54f*crush+.14f*recoil+.43f*hit+.11f*shock+.35f*fold+.13f*tuck;
            squat+=.51f*dig+.29f*cast-.11f*spring+.11f*drive;
            float lean=19*brace-23*lift+46*crush+38*hit+31*fold-14*charge-9*flare+9*tuck;
            lean+=crawl*(cycle[1]+3*inertia)+42*dig-17*rear+29*cast;
            lean+=9*drive+6*recoil-8*spring+18*soar;
            System.Array.Clear(layer,0,Channels);
            if(previousAction==0)
            {
                float rest=Repeat(time/2.35f,6);
                Sample(FloorToInt(rest),Repeat(rest,1),(1-locomotion)*(1-land));
                Sample(6+FloorToInt(gait)%6,Repeat(gait,1),.26f*locomotion*(1-land));
            }
            else if(previousAction>=3 && previousAction<=6)
            {
                float u=previousAction==3?flight/45:previousAction==4?heavy/76:previousAction==5?toss/80:smash/52;
                Sample(take,u,1);
            }
            float mirror=previousAction==6?strikingSide:1;
            lean+=layer[0];
            twist+=layer[1]*mirror;
            squat+=layer[3];
            bark.SetFloat("_Reclaim",0);
            tree.localScale=Vector3.one;
            bones[0].localPosition=bind[0]+new Vector3(.04f*roll+.14f*rear-.17f*cast-.14f*coil+.09f*drive,
                (-.047f+.032f*breath)*(1-walk)-squat-walk*(cycle[0]+.04f*sideStep+.04f*retreat),
                .18f*hit-.09f*fold-.13f*crawl+.09f*dig-.12f*rear+.12f*cast+.23f*drive-.12f*brace)
                +direction*(crawl*(.08f*inertia));
            bones[0].localRotation=Quaternion.Euler(.25f*lean+5*crawl,4*swing-5*coil,2*roll);
            bones[1].localRotation=Quaternion.Euler(.36f*lean+1.5f*breath*(1-crawl),-7*swing+.43f*twist,-2*roll+twist*.14f-2*bank);
            bones[2].localRotation=Quaternion.Euler(.39f*lean-5*crawl+4*shock,
                -6*swing+2*Sin(time*1.5f)*(1-crawl)+.57f*twist,-2*roll-twist*.28f-4*turn-2*bank+layer[2]*mirror);
            bones[3].localRotation=Quaternion.Euler(layer[4]-.53f*lean-11*crawl+27*fold-15*flare+12*lift-9*crush+3*Sin(time*2.46f-.87f)+cycle[2]*crawl,
                7*swing+6*Sin(time*1.14f)-.68f*twist+13*turn,2*roll+2*Sin(time*1.7f));
            bark.SetFloat("_Heat",1+.38f*Pow(Max(0,Sin(time*6.8f)),6)+1.3f*lift+1.7f*recoil+.74f*charge+shock+flare+1.2f*rear+.57f*cast+1.35f*drive);

            for(int j=0;j<2;j++)
            {
                float side=j==0?1:-1;
                int leg=10+j*3,arm=4+j*3;
                float offset=gait+.5f*j;
                int key=j*Channels;
                float step=cycle[key+8],pass=cycle[key+9],heel=cycle[key+10];
                Vector3 foot=bind[leg+2]+direction*(step*period*walk);
                foot.z-=.13f*crawl+.19f*side*throwWeight;
                float stomp=j==0?Ease(29,39,heavy)*(1-Ease(39,47,heavy)):0;
                foot.z+=side*.31f*drive+.39f*stomp;
                foot.x+=side*(-.04f*sideStep*crawl+.12f*throwWeight+.18f*brace+.13f*drive);
                foot.x=side*Max(.37f,foot.x*side);
                foot.y+=(.48f+.12f*run)*pass*walk+.4f*stomp;
                foot+=new Vector3(.12f*side,.58f+.22f*side,-.24f+.51f*side)*tuck;
                foot+=new Vector3(.07f*side,-.26f,-.65f)*soar;
                float footPhase=Repeat(offset+.75f,1);
                float footStance=(18-3*run)/64;
                foot=Brace(j+2,foot,crawl>.84f && footPhase<footStance && distance>.004f,footPhase,footStance);
                Reach(leg,foot,new Vector3(.32f*side,0,1),
                    Quaternion.Euler((13*pass+32*heel)*walk+31*tuck+34*soar-17*stomp,side*(5+7*hit+6*throwWeight+8*brace),0));

                // Swing the wrists in an arc around the moving shoulders. Late on the
                // downswing blend to a fixed ground target through the damage frame.
                bool leading=side==strikingSide;
                float pull=Max((leading?1:.21f)*Ease(j*2,21,smash)*(1-Ease(21,31,smash)),
                    Ease(2,25,flight)*(1-Ease(31,45,flight)));
                float strike=Max((leading?1:0)*Ease(21,30,smash)*(1-Ease(33,52,smash)),Max(Ease(31,45,flight),land));
                float lag=Sin(time*2.46f-.7f+side*.38f);
                // Uncoil the trunk before the elbows. Circle the fists outside
                // the shoulders, punch through contact, then rebound separately.
                float overhead=Ease(10+3*j,35+j,heavy)*(1-Ease(39+j,49,heavy));
                float release=Ease(54+4*j,74+j,heavy);
                float slam=Ease(43,48,heavy)*(1-release);
                float arc=164*overhead+15*brace+139*pull+47*flare-22*step*walk+3*lag+35*strike;
                arc+=side*(17*soar+9*tuck);
                Vector3 shoulder=tree.InverseTransformPoint(bones[arm].position);
                Vector3 wrist=shoulder+Quaternion.Euler(-arc,0,0)*
                    new Vector3(side*(.86f-.63f*pull+.66f*flare+.34f*tuck),-1.94f+.09f*lag+.13f*pull-.19f*overhead,.45f);
                wrist.x+=side*(.44f*Sin(PI*overhead)-.83f*overhead);
                wrist=Vector3.Lerp(wrist,new Vector3(side*1.63f,.87f,1.41f),brace);
                if(!leading)wrist+=new Vector3(.44f*side,.46f,-1.2f)*follow;
                wrist=Vector3.Lerp(wrist,new Vector3(1.58f*side,.79f,1.25f),fold);
                wrist=Vector3.Lerp(wrist,new Vector3((1.40f+.23f*land-.98f*follow)*side,.79f,1.97f+.26f*follow),strike);
                wrist=Vector3.Lerp(wrist,new Vector3((.82f+.24f*spring)*side,.795f+.18f*spring,2.62f-.10f*spring),slam);
                Quaternion hand=Quaternion.Euler((-arc*.74f+7*lag)*(1-strike)*(1-slam),-side*(12*pull+24*overhead),side*7*flare);

                float stance=(25-3*run)/64;
                float phaseHand=Repeat(offset,1);
                float reach=cycle[key+5],clear=cycle[key+6],rake=cycle[key+7];
                Vector3 contact=new Vector3(side*(1.45f+.24f*clear-.10f*sideStep),
                    .816f+clear*(.86f+.21f*run),1.04f-.15f*rake-.12f*sideStep)
                    +direction*(reach*period);
                contact.x=side*Max(.88f,contact.x*side);
                contact=Brace(j,contact,crawl>.84f && phaseHand<stance && distance>.004f,phaseHand,stance);
                wrist=Vector3.Lerp(wrist,contact,crawl);
                hand=Quaternion.Slerp(hand,Quaternion.Euler(32*rake-9*clear,-12*side,side*clear*8),crawl);

                if(throwWeight>0)
                {
                    // The right hand tears up stone, takes it back outside the crown,
                    // then whips it forward. Left knuckles brace and drive the turn.
                    if(j==0)
                    {
                        float tear=Ease(21,34,toss);
                        float send=Ease(35,52,toss);
                        // Cock the elbow, then extend into release so the stone
                        // keeps travelling up and forward on its first free frame.
                        float cock=.72f*Ease(28,34,toss)*(1-Ease(35,42,toss));
                        float angle=28+167*tear-164*send;
                        var loaded=shoulder+Quaternion.AngleAxis(-angle,Vector3.right)*
                            new Vector3(.51f-.87f*send,-2.02f+cock,.10f);
                        var socket=Vector3.Lerp(new Vector3(1.05f,.88f,1.86f),loaded,Ease(21,30,toss));
                        wrist=Vector3.Lerp(wrist,socket,throwWeight);
                        hand=Quaternion.Slerp(hand,Quaternion.Euler(-angle*.83f,-17,8),throwWeight);
                    }
                    else
                    {
                        var bracePoint=Vector3.Lerp(new Vector3(-1.53f,.85f,1.29f),
                            shoulder+new Vector3(-.55f,-.53f,1.8f),Ease(21,38,toss));
                        bracePoint=Vector3.Lerp(bracePoint,shoulder+new Vector3(-.62f,-1.36f,-1.32f),cast);
                        wrist=Vector3.Lerp(wrist,bracePoint,throwWeight);
                        hand=Quaternion.Slerp(hand,Quaternion.Euler(-48*rear+27*cast,12,0),throwWeight);
                    }
                }
                int channel=side==mirror?5:8;
                float free=(1-strike)*(1-slam)*(1-brace)*(1-fold)*(1-dig);
                if(j==0)free*=1-Ease(35,43,toss)*(1-Ease(47,56,toss));
                float draw=layer[channel],fan=layer[channel+1],cuff=layer[channel+2];
                // A free wrist swings past the shoulder line. Preserve the
                // weight-bearing part of a stride and roll out on toe-off.
                Vector3 lifted=shoulder+Quaternion.Euler(draw,0,fan*side)*(wrist-shoulder);
                wrist=Vector3.Lerp(wrist,lifted,free*(1-crawl));
                wrist+=new Vector3(.016f*fan*side,-.008f*draw,-.015f*draw)*(clear*crawl);
                wrist.y=Max(.805f,wrist.y);
                hand=Quaternion.Euler(cuff*free*(1-crawl+crawl*clear),0,0)*hand;
                Reach(arm,wrist,new Vector3(.91f*side,0,-1),hand);
            }
            if(blend<1)
            {
                blend=Min(1,blend+1/7f);
                float t=SmoothStep(0,1,blend);
                bones[0].localPosition=Vector3.Lerp(oldHip,bones[0].localPosition,t);
                for(int i=0;i<bones.Length;i++)
                    bones[i].localRotation=Quaternion.Slerp(outgoing[i],bones[i].localRotation,t);
            }
        }
    }
}

