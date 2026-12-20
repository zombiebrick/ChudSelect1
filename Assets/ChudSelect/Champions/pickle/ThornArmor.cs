using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    // Split the authored plates out once. Each piece pivots in its parent bone's space.
    sealed class ThornArmor
    {
        sealed class Piece
        {
            public Transform joint;
            public Vector3 pivot,direction;
            public float delay,side;
            public bool visor;
        }
        // Two pivot rotations in bind space. The outer lobe follows the stem with a delay.
        sealed class Frond
        {
            public Transform joint,stem,flutter;
            public int tip;
            public Vector3 anchor,mid,end;
            public float phase,frequency;
            public bool crest;
            Vector3 knee,point,oldKnee,oldPoint,last;
            bool tracking;
            public bool Contact {get;private set;}

            // Integrate two points in world space, then solve lengths and body contacts.
            public void Wind(float dt,float clock,Capsule[] volumes,Vector3 air)
            {
                Vector3 a=joint.TransformPoint(anchor),b=joint.TransformPoint(mid),c=joint.TransformPoint(end);
                float first=(b-a).magnitude,second=(c-b).magnitude;
                if(!tracking || (a-last).sqrMagnitude>1 || joint.localScale.x<.95f)
                {
                    oldKnee=knee=b;oldPoint=point=c;tracking=true;
                }
                last=a;
                float phaseNow=clock*(3+frequency*.21f)+phase;
                var wind=air+new Vector3(.11f*Sin(phaseNow),.085f*Cos(phaseNow*1.42f),.09f*Sin(clock*4+phase));
                var down=Vector3.down*(crest?.54f:1.18f);
                var dir=((b-a).normalized*(crest?1.16f:.72f)+down+wind).normalized;
                var tipDir=((c-b).normalized*.42f+down+wind*1.22f).normalized;
                if(first<.0001f || second<.0001f)return;
                var nextKnee=knee+(knee-oldKnee)*Exp(-dt*11)+(a+dir*first-knee)*Min(.6f,dt*dt*frequency*frequency*1.72f);
                var nextPoint=point+(point-oldPoint)*Exp(-dt*8)+(nextKnee+tipDir*second-point)*Min(.52f,dt*dt*frequency*frequency);
                oldKnee=knee;oldPoint=point;
                knee=nextKnee;point=nextPoint;
                Contact=false;
                for(int n=0;n<5;n++)
                {
                    knee=a+(knee-a).normalized*first;
                    point=knee+(point-knee).normalized*second;
                    foreach(var shape in volumes)
                    {
                        Contact|=shape.Push(ref knee,.089f);
                        Contact|=shape.Push(ref point,.056f);
                        var half=(knee+point)*.5f;
                        var safe=half;
                        if(shape.Push(ref safe,.087f))
                        {
                            knee+=safe-half;point+=safe-half;Contact=true;
                        }
                    }
                }
                var baseTurn=Quaternion.FromToRotation(mid-anchor,joint.InverseTransformDirection(knee-a));
                stem.localRotation=baseTurn;
                stem.localPosition=anchor-baseTurn*anchor;
                var bend=Quaternion.FromToRotation(end-mid,stem.InverseTransformDirection(point-knee))*
                    Quaternion.AngleAxis(11*Sin(phaseNow),end-mid);
                flutter.localRotation=bend;
                flutter.localPosition=mid-bend*mid;
            }
        }
        struct Capsule
        {
            Vector3 a,d;
            float inv,r;
            public Capsule(Vector3 start,Vector3 end,float radius)
            {
                a=start;d=end-start;r=radius;inv=1/Max(.00001f,d.sqrMagnitude);
            }
            public bool Push(ref Vector3 p,float pad)
            {
                var origin=a+d*Clamp01(Vector3.Dot(p-a,d)*inv);
                var v=p-origin;
                if(v.sqrMagnitude>=(r+pad)*(r+pad))return false;
                p=origin+v.normalized*(r+pad);
                return true;
            }
        }
        readonly Capsule[] volumes=new Capsule[8];
        readonly Transform[] skeleton;
        Vector3 previousRoot,airflow;
        bool sampled;
        public int Contacts {get;private set;}
        void Flow(float dt)
        {
            var b=skeleton;
            Vector3 chest=b[27].position,root=b[40].parent.position;
            volumes[0]=new Capsule(chest,chest-b[27].up*.45f,.238f);
            volumes[1]=new Capsule(chest+b[27].up*.18f,chest+b[27].up*.47f,.208f);
            volumes[2]=new Capsule(b[7].position,b[6].position,.146f);
            volumes[3]=new Capsule(b[6].position,b[4].position,.128f);
            volumes[4]=new Capsule(b[14].position,b[13].position,.146f);
            volumes[5]=new Capsule(b[13].position,b[11].position,.128f);
            volumes[6]=new Capsule(b[4].position,b[4].position,.151f);
            volumes[7]=new Capsule(b[11].position,b[11].position,.151f);
            var velocity=sampled?(root-previousRoot)/dt:Vector3.zero;
            previousRoot=root;sampled=true;
            var wind=-Vector3.ClampMagnitude(velocity,17)*.067f;
            wind.y=Clamp(-velocity.y*.32f,-1.2f,3.3f);
            airflow=Vector3.Lerp(airflow,wind,1-Exp(-dt*22));
            Contacts=0;
            foreach(var leaf in leaves)
            {
                leaf.Wind(dt,clock,volumes,airflow);
                if(leaf.Contact)Contacts++;
            }
        }
        readonly List<Frond> leaves=new List<Frond>();
        readonly List<Piece> pieces=new List<Piece>();
        readonly SkinnedMeshRenderer skin;

        public PickleCombat ExpressionState;
        public Material portrait;
        Vector4 expression;
        static readonly int FaceId=Shader.PropertyToID("_Expression");
        static readonly int LookId=Shader.PropertyToID("_Look");
        void AnimateFace(float dt,float fury)
        {
            var k=ExpressionState;
            if(k==null)return;
            float effort=k.EFrame>=0?.8f:k.QFrame>=94?1:k.QFrame>=0?.84f:k.Action==ActionId.Blade?.6f:k.Sprinting?.34f:.04f;
            float beat=Clamp01(1-(float)k.Wind*5);
            float strain=effort*(.48f+.52f*beat);
            float snarl=effort>.5f?strain*.88f:0;
            float smirk=(1-effort)*(.28f+.34f*Sin(clock*1.88f))-.43f*strain;
            expression=Vector4.Lerp(expression,new Vector4(strain+fury*.25f,snarl,smirk,
                Clamp01(.18f*Sin(clock*2.4f)+.55f*strain)),1-Exp(-dt*19));
            float blink=Clamp01(1-Abs(Repeat(clock+.63f,3.7f)-1.4f)*13);
            float gaze=(1-effort)*Sin(clock*1.9f+.6f*Sin(clock*3.2f));
            portrait.SetVector(FaceId,expression);
            portrait.SetVector(LookId,new Vector4(blink,gaze,k.Height>.1?.72f:0,clock));
        }
        float close,clock;
        public readonly Mesh Shell=new Mesh{name="Broccosloan • split bark"};
        public ThornArmor(Transform root,Material paint,Transform[] bones,Matrix4x4[] bind,
            Mesh mesh,ref Vector3[] rest,ref BoneWeight[] weights)
        {
            skeleton=bones;
            portrait=paint;
            var uv=mesh.uv;var normals=mesh.normals;var colors=mesh.colors;
            var lookup=new Dictionary<int,int>();
            var pivots=new List<Matrix4x4>();
            var joints=new List<Transform>();
            var positions=new List<Vector3>();
            var surface=new List<Vector2>();
            var shade=new List<Color>();
            var normal=new List<Vector3>();
            var skinning=new List<BoneWeight>();
            var map=new int[rest.Length];
            Frond leaf=null;
            int ring=0;
            int kept=0;
            for(int i=0;i<rest.Length;i++)
            {
                var p=rest[i];
                if(uv[i].x<1.9f)
                {
                    map[i]=kept;rest[kept]=p;weights[kept]=weights[i];
                    uv[kept]=uv[i];normals[kept]=normals[i];colors[kept++]=colors[i];
                    continue;
                }
                int parent=weights[i].boneIndex0;
                bool visor=uv[i].x>3.5f && uv[i].x<5.5f;
                int side=p.x<0?-1:1;
                // Keep joined strips intact. The entire visor uses one hinge.
                int key=visor?-1:parent*3+(parent==27?side:0);
                if(!lookup.TryGetValue(key,out int index))
                {
                    index=joints.Count;lookup.Add(key,index);
                    var joint=new GameObject(visor?"Visor hinge":"Bark plate "+key).transform;
                    joint.SetParent(bones[parent],false);
                    var pivot=visor?bind[parent].MultiplyPoint3x4(new Vector3(0,1.91f,.079f)):Vector3.zero;
                    var direction=bind[parent].MultiplyVector(new Vector3(side*.31f,.09f,p.z>.1f?.29f:-.19f));
                    float delay=visor?.86f:parent==26?.76f:parent==27?.42f:p.y<1?.66f:.26f;
                    pieces.Add(new Piece{joint=joint,visor=visor,pivot=pivot,side=side,direction=direction,
                        delay=delay+(visor?0:(key%7)*.014f)});
                    pivots.Add(Matrix4x4.Translate(-pivot)*bind[parent]);
                    joints.Add(joint);
                }
                map[i]=positions.Count;
                positions.Add(p);surface.Add(uv[i]);shade.Add(colors[i]);normal.Add(normals[i]);
                // hollow.py emits five rings of eight points per leaf, root first.
                if(uv[i].x>=6)
                {
                    if(ring==0)
                    {
                        leaf=new Frond{joint=joints[index],tip=joints.Count+1,phase=Repeat(leaves.Count*2.4f,2*PI),
                            crest=p.y>1.8f, frequency=14f+Repeat(leaves.Count*3.73f,8)};
                        leaf.stem=new GameObject("Branch spring").transform;
                        leaf.stem.SetParent(leaf.joint,false);
                        joints.Add(leaf.stem);pivots.Add(pivots[index]);
                        leaf.flutter=new GameObject("Leaf spring").transform;
                        leaf.flutter.SetParent(leaf.stem,false);
                        leaves.Add(leaf);joints.Add(leaf.flutter);pivots.Add(pivots[index]);
                    }
                    if(ring<8)leaf.anchor+=pivots[index].MultiplyPoint3x4(p)*.125f;
                    if(ring>=16 && ring<24)leaf.mid+=pivots[index].MultiplyPoint3x4(p)*.125f;
                    if(ring>=32)leaf.end+=pivots[index].MultiplyPoint3x4(p)*.125f;
                    ring=(ring+1)%40;
                }
                float bend=Clamp01(uv[i].x-6);
                if(bend<=0)skinning.Add(new BoneWeight{boneIndex0=index,weight0=1});
                else
                {
                    float outer=SmoothStep(0,1,InverseLerp(.38f,.9f,bend));
                    skinning.Add(outer<.5f?
                        new BoneWeight{boneIndex0=leaf.tip-1,weight0=1-outer,boneIndex1=leaf.tip,weight1=outer}:
                        new BoneWeight{boneIndex0=leaf.tip,weight0=outer,boneIndex1=leaf.tip-1,weight1=1-outer});
                }
            }
            var plates=new List<int>();var body=new List<int>[3];
            var tags=mesh.uv;
            for(int slot=0;slot<3;slot++)
            {
                body[slot]=new List<int>();
                var tri=mesh.GetTriangles(slot);
                for(int t=0;t<tri.Length;t+=3)
                {
                    var buffer=tags[tri[t]].x>=1.9f?plates:body[slot];
                    for(int k=0;k<3;k++)buffer.Add(map[tri[t+k]]);
                }
            }
            mesh.Clear();mesh.subMeshCount=3;
            System.Array.Resize(ref rest,kept);System.Array.Resize(ref weights,kept);
            mesh.vertices=rest;mesh.SetNormals(normals,0,kept);mesh.SetColors(colors,0,kept);mesh.SetUVs(0,uv,0,kept);
            for(int i=0;i<3;i++)mesh.SetTriangles(body[i],i,false);
            Shell.SetVertices(positions);Shell.SetNormals(normal);Shell.SetColors(shade);
            Shell.SetUVs(0,surface);Shell.SetUVs(1,positions);Shell.SetTriangles(plates,0);
            Shell.bindposes=pivots.ToArray();Shell.boneWeights=skinning.ToArray();
            var obj=new GameObject("Thorn armor");obj.transform.SetParent(root,false);
            skin=obj.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=Shell;skin.bones=joints.ToArray();skin.rootBone=root;
            skin.localBounds=new Bounds(Vector3.up,Vector3.one*7);skin.sharedMaterial=paint;
            Pose(0,false);
        }
        public bool TryTip(int seed,out Vector3 point)
        {
            for(int i=0;i<leaves.Count && skin.enabled;i++)
            {
                var f=leaves[(seed+i)%leaves.Count];
                if(f.crest || f.joint.localScale.x<.65f)continue;
                point=f.flutter.TransformPoint(f.end);
                return true;
            }
            point=default;
            return false;
        }
        public void Pose(float rage,bool play)
        {
            float dt=play?1f/60:Clamp(Time.unscaledDeltaTime,.001f,.033f);
            clock+=dt;
            AnimateFace(dt,rage);
            close=play?Min(1,close+1f/26):0;
            // All pieces have finished breaking at 99.5%, including the visor.
            skin.enabled=rage<.995f;
            foreach(var part in pieces)
            {
                float t=InverseLerp(part.delay,Min(.995f,part.delay+.138f),rage);
                float crack=SmoothStep(0,1,t);
                var joint=part.joint;
                joint.localPosition=part.pivot+part.direction*crack+Vector3.up*(.2f*Sin(PI*t)-.32f*t*t);
                joint.localRotation=Quaternion.Euler((part.visor?SmoothStep(-86,0,close):0)+crack*58,
                    part.side*crack*40,-part.side*crack*68);
                joint.localScale=Vector3.one*Max(.0001f,1-SmoothStep(0,1,InverseLerp(.32f,.99f,t)));
            }
            if(skin.enabled)Flow(dt);
        }
    }
}


