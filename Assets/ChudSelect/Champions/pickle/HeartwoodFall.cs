using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    internal sealed partial class Heartwood
    {
        // The Blender clip owns momentum, elbow arcs and the staggered contacts.
        // Corrections are local presentation only and never move the player.
        sealed class FallClip
        {
            public readonly Quaternion[] Joint=new Quaternion[113*16];
            public readonly Vector3[] Hip=new Vector3[113];
            public FallClip()
            {
                using(var b=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("HeartwoodFall").bytes)))
                {
                    if(b.ReadInt32()!=16 || b.ReadInt32()!=113)throw new InvalidDataException("Heartwood fall rig");
                    for(int frame=0;frame<113;frame++)
                    {
                        Hip[frame]=Point(b);
                        for(int j=0;j<16;j++)Joint[frame*16+j]=new Quaternion(b.ReadSingle(),b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                    }
                }
            }
        }
        internal Vector3 RootKnot(int bone)=>tree.InverseTransformPoint(bones[bone].position);
        static FallClip fall;
        readonly RaycastHit[] ground=new RaycastHit[12];
        float floorHip,floorR,floorL,lastFall;
        Quaternion oldFacing;
        BriarSpring spring;

        float GroundHeight(Vector3 p)
        {
            var ray=tree.TransformPoint(new Vector3(p.x,1.5f,p.z));
            int n=Physics.RaycastNonAlloc(ray,Vector3.down,ground,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float y=-1.5f;
            for(int i=0;i<n;i++)
            {
                var hit=ground[i];
                if(hit.normal.y<.52f || hit.rigidbody || hit.collider.transform.IsChildOf(root))continue;
                y=Max(y,tree.InverseTransformPoint(hit.point).y);
            }
            // Court, bridge and lane art can be collider-free.
            return y<=-1.5f?0:Clamp(y,-.68f,.84f);
        }

        static float Rebound(float elapsed)
        {
            return elapsed<0?0:Sin(elapsed*.46f)*Exp(-elapsed*.156f);
        }
        void Collapse(float tick)
        {
            if(previousAction!=2)
            {
                oldFacing=tree.localRotation;
                Transition(2);
                lastFall=-1;
                spring=root.GetComponent<BriarSpring>();
                tree.localRotation=Quaternion.identity;
                floorHip=GroundHeight(new Vector3(.12f,0,-1.66f));
                floorR=GroundHeight(new Vector3(1.31f,0,-3.56f));
                floorL=GroundHeight(new Vector3(-1.07f,0,-3.56f));
            }
            fall??=new FallClip();
            float into=Ease(0,15,tick);
            tree.localRotation=Quaternion.Slerp(oldFacing,Quaternion.identity,into);
            facing=tree.rotation;
            int a=Min(111,FloorToInt(tick));
            float t=Clamp01(tick-a);
            bones[0].localPosition=Vector3.Lerp(oldHip,Vector3.Lerp(fall.Hip[a],fall.Hip[a+1],t),into);
            for(int j=0;j<16;j++)
            {
                int i=16*a+j;
                bones[j].localRotation=Quaternion.Slerp(outgoing[j],Quaternion.Slerp(fall.Joint[i],fall.Joint[i+16],t),into);
            }

            // Resolve the pelvis and two shoulder contacts against the local surface.
            // Springs ring at different phases under the off-centre impact.
            float brace=Ease(62,81,tick);
            float land=Ease(72,94,tick);
            float pitch=Atan2((floorR+floorL)*.5f-floorHip,1.9f)*Rad2Deg;
            float roll=Atan2(floorR-floorL,2.38f)*Rad2Deg;
            bones[0].localPosition+=Vector3.up*(brace*floorHip+.048f*Rebound(tick-81));
            bones[0].localRotation=Quaternion.Euler(land*pitch,0,land*roll+3*Rebound(tick-89))*bones[0].localRotation;
            bones[3].localRotation*=Quaternion.Euler(9*Rebound(tick-93),0,6*Rebound(tick-100));
            for(int j=0;j<2;j++)
            {
                float side=j==0?1:-1;
                float touch=90+9*j;
                for(int limb=0;limb<2;limb++)
                {
                    int i=4+j*3+limb*6;
                    float contact=limb==0?touch:98;
                    if(tick<contact-18)continue;
                    var joint=bones[i+2];
                    var point=tree.InverseTransformPoint(joint.position);
                    float h=GroundHeight(point);
                    float corrected=h+(limb==0?.46f:.31f)+.08f*Rebound(tick-contact);
                    var target=point;
                    target.y=Max(h+.25f,Lerp(point.y,corrected,Ease(contact-18,contact,tick)));
                    // Bend the existing elbow/knee plane, preserving authored wrist twist.
                    var pole=tree.InverseTransformPoint(bones[i+1].position)-tree.InverseTransformPoint(bones[i].position);
                    var oldA=bones[i].rotation;
                    var oldB=bones[i+1].rotation;
                    var oldC=joint.rotation;
                    var d=bones[i+1].position-bones[i].position;
                    var e=joint.position-bones[i+1].position;
                    Reach(i,target,pole,Quaternion.identity);
                    var u=bones[i+1].position-bones[i].position;
                    var v=joint.position-bones[i+1].position;
                    bones[i].rotation=Quaternion.FromToRotation(d,u)*oldA;
                    bones[i+1].rotation=Quaternion.FromToRotation(e,v)*oldB;
                    joint.rotation=oldC*Quaternion.Euler(0,0,side*11*Rebound(tick-contact));
                }
            }

            void Impact(int bone,int when)
            {
                if(!spring || lastFall>=when || tick<when || tick>when+15)return;
                var p=tree.InverseTransformPoint(bones[bone].position);
                p.y=GroundHeight(p);
                spring.Footfall(tree.TransformPoint(p),true);
            }
            Impact(0,81);Impact(4,89);Impact(7,95);Impact(6,90);Impact(9,99);

            // The windfall leaves a bed of shoots along its occupied footprint.
            if(spring && lastFall<118 && tick>=118)
            {
                for(int i=0;i<16;i++)
                {
                    var p=bones[i].position;
                    float radius=i==2?.98f:i<3?.61f:i==3?.54f:i<10?.46f:.31f;
                    for(int k=0;k<10;k++)
                    {
                        float a0=k*.62832f+i*2.4f;
                        var seed=p+new Vector3(Sin(a0),0,Cos(a0))*radius;
                        spring.Sow(seed,.1f+.59f*Abs(Sin(i*2.4f))+.019f*k);
                    }
                }
            }
            float rot=Ease(101,185,tick);
            bark.SetFloat("_Reclaim",rot);
            bark.SetFloat("_Heat",1-Ease(9,54,tick));
            // Sink the whole skeleton below the surface. Wrist tendrils and
            // trailing roots curl in first, then the spent trunk follows.
            for(int i=4;i<16;i++)
            {
                float fold=Ease(112+(i%4)*8,185+(i%3)*8,tick);
                float side=(i/3)%2==0?1:-1;
                bones[i].localRotation*=Quaternion.Euler(8*fold,side*16*fold,-side*9*fold);
            }
            bones[0].localPosition-=Vector3.up*(.48f*Ease(123,171,tick)+4.52f*Ease(154,226,tick));
            lastFall=tick;
        }
    }
}

namespace ChudSelect.Champions.Broccosloan
{
    internal sealed partial class RitualGrowth
    {
        // Reuse the existing woven cradle mesh. Each pair of roots rises on
        // opposite sides of a body part, crosses over it, then winds taut.
        readonly Vector3[] anchors=new Vector3[16];
        float lastBind=-1;
        void Reclaim(Heartwood actor,float age)
        {
            if(actor==null)return;
            if(lastBind<0 || age<lastBind)
                for(int bone=0;bone<16;bone++)anchors[bone]=actor.RootKnot(bone);
            lastBind=age;
            for(int i=0;i<48;i++)
            {
                int bone=i%16;
                float a=bone*2.39996f+i/16*2*PI/3;
                var axis=new Vector3(Cos(a),0,Sin(a));
                var wind=Vector3.Cross(axis,Vector3.up);
                float radius=bone<3?.91f:bone<10?.64f:.41f;
                float delay=11*(1+Cos(1.81f*bone))+(i/16)*6;
                float wrap=Ease(103+delay,130+delay,age);
                float pull=Ease(133+delay*.63f,172+delay*.63f,age);
                float draw=1-Ease(161+.77f*delay,198+.77f*delay,age);
                var knot=actor.RootKnot(bone);
                var socket=anchors[bone]+axis*(radius+.31f);
                socket.y=-.14f;
                var end=knot-axis*radius*.63f+Vector3.up*radius*.29f;
                var bend=wind*radius*(.82f-.56f*pull);
                var up=Vector3.up*(radius*(1.8f-.53f*pull));
                Branch(i+9,socket,socket+up+bend,knot+up-bend,end,
                    radius*(.144f+.036f*Sin(i)),wrap*draw);
            }
        }
    }
}
