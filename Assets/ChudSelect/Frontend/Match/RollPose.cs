using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // Apply after the rig samples its walk pose. Undo this layer before
    // sampling the next frame, even if a stun or a respawn cuts the roll.
    sealed partial class RollPose
    {
        readonly Transform root;
        readonly Vector4[] clip;
        readonly Transform[] joints;
        readonly Quaternion[] rest;
        readonly bool rat,brick;
        readonly float height;
        Vector3 origin;
        Quaternion facing;
        bool applied;

        public RollPose(Transform actor,string id)
        {
            root=actor;
            rat=id=="rat";
            bool king=id=="kaiser";
            brick=id=="zombiebrick";
            height=brick?2.28f:rat?2.34f:king?3.15f:2.65f;
            clip=rat?Rat:king?Kaiser:Pickle;
            var all=actor.GetComponentsInChildren<Transform>(true);
            Transform Bone(string name)=>System.Array.Find(all,t=>t.name==name);
            joints=brick?new[]{Bone("Spine"),Bone("Head"),Bone("Thigh.L"),Bone("Shin.L"),Bone("Foot.L"),
                Bone("Thigh.R"),Bone("Shin.R"),Bone("Foot.R"),Bone("UpperArm.L"),Bone("Hand.L"),Bone("UpperArm.R"),Bone("Hand.R")}:new[]{
                Bone(rat?"Spine2":king?"Chest":"Body"), Bone(rat || id=="burger"?"Head":king?"Helm":"Portrait"),
                Bone(rat?"RearL":"Hip-1"),Bone(rat?"RearLShin":"Knee-1"),Bone(rat?"RearLPaw":"Foot-1"),
                Bone(rat?"RearR":"Hip1"),Bone(rat?"RearRShin":"Knee1"),Bone(rat?"RearRPaw":"Foot1"),
                Bone(rat?"ForeL":"Arm-1"),Bone(rat?"ForeLPaw":king?"Hand-1":"Fist-1"),
                Bone(rat?"ForeR":"Arm1"),Bone(rat?"ForeRPaw":king?"Hand1":"Fist1")
            };
            rest=new Quaternion[joints.Length];
        }

        public void Restore()
        {
            if(!applied)return;
            applied=false;
            root.SetPositionAndRotation(origin,facing);
            for(int i=0;i<rest.Length;i++)if(joints[i])joints[i].localRotation=rest[i];
        }

        void Aim(int a,int b,Vector3 direction,float blend)
        {
            var joint=joints[a];
            if(!joint || !joints[b])return;
            Vector3 segment=joints[b].position-joint.position;
            if(segment.sqrMagnitude<.0001f)return;
            joint.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(segment,
                root.TransformDirection(direction)),blend)*joint.rotation;
        }

        public void Apply(BattlePlayer p)
        {
            Restore();
            if(p.RollTicks<=0 || p.Hp<=0 || !root.gameObject.activeInHierarchy)return;
            Vector4 k=clip[Clamp(32-p.RollTicks,0,31)];
            float tuck=k.z;
            if(tuck<.001f)return;
            applied=true;
            origin=root.position;facing=root.rotation;
            for(int i=0;i<rest.Length;i++)if(joints[i])rest[i]=joints[i].localRotation;
            var axis=root.right;
            // ZombieBrickView already poses the skinned rig. Use them only for floor contact.
            if(!brick && joints[0])joints[0].rotation=Quaternion.AngleAxis((rat?24:36)*tuck,axis)*joints[0].rotation;
            if(!brick && joints[1])joints[1].rotation=Quaternion.AngleAxis(22*tuck,axis)*joints[1].rotation;
            for(int side=0;!brick && side<2;side++)
            {
                int thigh=2+3*side,arm=8+2*side;
                Aim(thigh,thigh+1,new Vector3(side==0?-.17f:.17f,.26f,1),tuck);
                Aim(thigh+1,thigh+2,new Vector3(0,-.63f,-1),tuck);
                Aim(arm,arm+1,new Vector3(side==0?.26f:-.26f,-.57f,1),tuck*.76f);
            }
            var direction=new Vector3(p.RollX,0,p.RollZ);
            if(direction.sqrMagnitude<.01f)direction=root.forward;
            var turn=Quaternion.LookRotation(direction);
            var basis=Quaternion.Slerp(facing,turn,Clamp01(tuck*1.42f));
            var roll=Quaternion.AngleAxis(k.x,turn*Vector3.right)*basis*Quaternion.Euler(0,0,k.y);
            float pivot=height*.47f;
            root.SetPositionAndRotation(origin+Vector3.up*(pivot+k.w)-roll*Vector3.up*pivot,roll);
            // Rest the curling back, shin or shoulder on the ground. Never
            // use the trailing weapon or the dynamic tail as the support.
            float bottom=height;
            for(int i=0;i<joints.Length;i++)
            {
                if(!joints[i] || !joints[i].gameObject.activeInHierarchy)continue;
                float radius=brick && i==1?.13f:i<2?.15f:i==4 || i==7?.05f:.085f;
                bottom=Min(bottom,joints[i].position.y-origin.y-height*radius);
            }
            root.position+=Vector3.up*Clamp(-bottom,-height*.18f,height*.28f)*tuck;
        }
    }
}
