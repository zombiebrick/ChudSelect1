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
                using(var reader=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Kaiser/IronMotion").bytes)))
                {
                    int count=reader.ReadInt32(), clipsCount=reader.ReadInt32();
                    names=new string[count];
                    for(int i=0;i<count;i++)names[i]=reader.ReadString();
                    for(int i=0;i<clipsCount;i++)
                    {
                        var name=reader.ReadString();
                        var frames=new Joint[reader.ReadInt32()*count];
                        for(int k=0;k<frames.Length;k++)
                        {
                            float x=reader.ReadSingle(),y=reader.ReadSingle(),z=reader.ReadSingle();
                            frames[k].position=new Vector3(x,z,-y);
                            x=reader.ReadSingle();y=reader.ReadSingle();z=reader.ReadSingle();
                            frames[k].rotation=new Quaternion(x,z,-y,reader.ReadSingle());
                        }
                        clips.Add(name,frames);
                    }
                }
            }
        }

        static Bank data;
        readonly Transform[] joints;
        readonly Quaternion[] bind;
        readonly Joint[] current,previous;
        readonly float sign;
        readonly Transform hand,weapon,bell,helmet,head;
        readonly Quaternion bindHead;
        readonly Transform[] ornaments;
        public readonly Transform Root;
        string last;
        float blend,phase,death,landing;
        Vector3 velocity;
        bool airborne;
        public IronMotion(Transform parent,string path,Material material)
        {
            if(data==null)data=new Bank();
            Root=new GameObject("Iron Warden").transform;
            Root.SetParent(parent,false);
            var pivot=new GameObject("Facing").transform;
            pivot.SetParent(Root,false);
            var mesh=Object.Instantiate(Resources.Load<GameObject>(path),pivot,false);
            // IronWarden imports on the first Vigil key. Recover the skin's actual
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
            hand=nodes["Hand-1"];weapon=nodes["Mace"];bell=nodes["Bell"];
            helmet=nodes["Visor"];head=nodes["Helm"];bindHead=Quaternion.Inverse(head.rotation)*Root.rotation;
            var crown=new List<Transform>();
            foreach(string key in new[]{"Mantle-1","Mantle1","Eclipse","Infernal-1","Infernal1"})
                if(nodes.TryGetValue(key,out var part))crown.Add(part);
            ornaments=crown.ToArray();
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
            hand.rotation=correction*hand.rotation;
            weapon.rotation=correction*weapon.rotation;
        }
        public void Regalia(float power)
        {
            foreach(var joint in ornaments)joint.localScale=Vector3.one*Max(.0001f,power);
        }
        void Sample(string clip,float fraction,bool exact)
        {
            Joint[] frames=data.clips[clip];int count=joints.Length;
            float cursor=Clamp01(fraction)*(frames.Length/count-1);
            int a=FloorToInt(cursor),b=Min(a+1,frames.Length/count-1);
            float u=cursor-a;
            if(clip!=last)
            {
                blend=last==null?1:0;
                System.Array.Copy(current,previous,count);last=clip;
            }
            blend=exact?1:Min(1,blend+Time.deltaTime*11);
            var root=Root.rotation;
            for(int i=0;i<count;i++)
            {
                if(!joints[i])continue;
                var l=frames[a*count+i];var r=frames[b*count+i];
                var p=Vector3.Lerp(l.position,r.position,u);
                var q=Quaternion.Slerp(l.rotation,r.rotation,u);
                if(blend<1)
                {
                    p=Vector3.Lerp(previous[i].position,p,blend);
                    q=Quaternion.Slerp(previous[i].rotation,q,blend);
                }
                current[i].position=p;current[i].rotation=q;
                p.x*=sign;q.y*=sign;q.z*=sign;
                joints[i].SetPositionAndRotation(Root.TransformPoint(p),root*q*bind[i]);
            }
        }
        public void Pose(Vector3 at,Vector3 forward,float size,float clock,Vector3 delta,KaiserController kit,
            int drill,Cue cue,float cast,bool shade=false)
        {
            Root.position=at;
            if(forward.sqrMagnitude>.001f)Root.rotation=Quaternion.LookRotation(forward);
            Root.localScale=Vector3.one*size;
            float dt=Time.deltaTime;
            // Retain direction between fixed ticks when the render rate exceeds 60 Hz.
            if(dt>0)velocity=Vector3.Lerp(velocity,Vector3.ClampMagnitude(delta/dt,35),1-Exp(-31*dt));
            Vector3 move=Root.InverseTransformDirection(velocity);
            float speed=move.magnitude;
            phase=Repeat(phase+dt*Clamp(speed*.135f,.59f,1.95f),1);
            if(shade){Sample("Vigil",Repeat(clock*.25f+.25f,1),false);return;}
            death=kit.Health>0?0:death+dt;
            if(airborne&&kit.Height<.01)landing=.22f;
            airborne=kit.Height>=.01;
            landing=Max(0,landing-dt);
            bool masked=kit.Ascend>0||kit.Mog>10;
            bool equip=kit.Ascend>10.25,remove=kit.Mog>10;
            if(drill>=0&&drill<=78)Sample("Stomp",drill/78f,true);
            else if(death>0)Sample("Fall",death,false);
            else if(equip)Sample("Crown",11.25f-(float)kit.Ascend,false);
            else if(remove)Sample("Unhelm",(11.1f-(float)kit.Mog)/1.1f,true);
            else if(kit.Slam>0)Sample(kit.Leap?"Leap":"Fault",1-(float)kit.Slam/.92f,true);
            else if(cast<1 && (cue==Cue.Gate||cue==Cue.Vortex))Sample(cue==Cue.Gate?"Gate":"Drain",cast,false);
            else if(kit.AttackCd>0&&kit.SwingTime>0)Sample(kit.Combo==3?"Crush":kit.Combo==2?"SweepR":"SweepL",1-(float)(kit.AttackCd/kit.SwingTime),false);
            else if(airborne)Sample("Jump",.5f*Clamp01((float)kit.Height/2.2f),false);
            else if(landing>0)Sample("Land",1-landing/.22f,false);
            else if(speed>.38f)
            {
                string walk=kit.Duck?"Creep":Abs(move.x)>Abs(move.z)?(move.x*sign>0?"Left":"Right"):
                    move.z<0?"Retreat":kit.Sprinting||speed>11?"Sprint":"Walk";
                Sample(walk,phase,false);
            }
            else Sample(kit.Duck?"Crouch":"Vigil",Repeat(clock*.25f,1),false);
            if(masked&&!equip&&!remove)
            {
                var facing=head.rotation*bindHead;
                helmet.SetPositionAndRotation(head.position+facing*new Vector3(0,.087f,.035f)*size,
                    facing*bind[System.Array.IndexOf(joints,helmet)]);
            }
        }
    }
}


