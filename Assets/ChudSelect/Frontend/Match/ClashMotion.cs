using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ChudSelect.Frontend
{
    // Contact poses authored at 60 Hz. Convert each Blender armature-space
    // delta to the imported actor basis, independent of FBX units and bone rolls.
    internal static class ClashMotion
    {
        sealed class Take
        {
            public readonly string[] names;
            public readonly Quaternion[] turns;
            public readonly float[] heights;
            public readonly Vector3[] centers;

            public Take(string label)
            {
                var data=Resources.Load<TextAsset>("Clash"+label);
                using(var reader=new BinaryReader(new MemoryStream(data.bytes)))
                {
                    int frames=reader.ReadInt32(),count=reader.ReadInt32();
                    names=new string[count];
                    turns=new Quaternion[frames*count];
                    heights=new float[frames];
                    if(label!="Gnash")centers=new Vector3[frames*count];
                    for(int j=0;j<count;j++)names[j]=reader.ReadString();
                    for(int i=0;i<frames;i++)
                    {
                        if(centers==null)heights[i]=reader.ReadSingle();
                        for(int j=0;j<count;j++)
                        {
                            if(centers!=null)
                            {
                                float x=reader.ReadSingle(),y=reader.ReadSingle(),z=reader.ReadSingle();
                                centers[i*count+j]=new Vector3(x,z,-y);
                            }
                            turns[i*count+j]=new Quaternion(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                        }
                    }
                }
            }
        }

        sealed class Rig
        {
            readonly Transform body;
            public readonly Transform bell;
            readonly Transform spine,weapon;
            readonly Transform[] joints;
            readonly Quaternion[] bind,previous;
            readonly Vector3[] origin,positions;
            readonly float sign;
            readonly Take light,heavy;
            readonly SkinnedMeshRenderer skin;
            readonly int snarl=-1,jawIndex,headIndex;
            float oldSnarl;
            bool applied;

            public Rig(Transform root,bool bite)
            {
                body=root;
                light=bite?(gnash??=new Take("Gnash")):(swing??=new Take("Swing"));
                heavy=bite?light:(breaker??=new Take("Breaker"));
                if(bite)
                {
                    skin=body.GetComponentInChildren<SkinnedMeshRenderer>(true);
                    if(skin && skin.sharedMesh)snarl=skin.sharedMesh.GetBlendShapeIndex("Snarl");
                    jawIndex=System.Array.IndexOf(light.names,"Jaw");
                    headIndex=System.Array.IndexOf(light.names,"Head");
                }
                var all=body.GetComponentsInChildren<Transform>(true);
                spine=System.Array.Find(all,x=>x.name=="Spine");
                weapon=System.Array.Find(all,x=>x.name=="Mace");
                int count=light.names.Length;
                joints=new Transform[count];
                bind=new Quaternion[count];
                previous=new Quaternion[count];
                origin=new Vector3[count];
                positions=new Vector3[count];
                // The Warden's first rig precedes the transformed and ghost duplicates.
                var inverse=Quaternion.Inverse(root.rotation);
                for(int j=0;j<count;j++)
                {
                    var joint=System.Array.Find(all,x=>x.name==light.names[j]);
                    if(!joint)continue;
                    joints[j]=joint;
                    if(joint.name=="Bell")bell=joint;
                    bind[j]=inverse*joint.rotation;
                    origin[j]=joint.localPosition;
                }
                var right=System.Array.Find(all,x=>x.name==(bite?"ForeR":"Arm1"));
                var left=System.Array.Find(all,x=>x.name==(bite?"ForeL":"Arm-1"));
                sign=right && left?Mathf.Sign(Vector3.Dot(right.position-left.position,root.right)):-1;
            }

            public void Restore()
            {
                if(!applied)return;
                for(int j=0;j<joints.Length;j++)
                {
                    var bone=joints[j];
                    if(!bone)continue;
                    bone.localRotation=previous[j];
                    bone.localPosition=positions[j];
                }
                if(skin && snarl>=0)skin.SetBlendShapeWeight(snarl,oldSnarl);
                applied=false;
            }

            // Pitch the bound torso and its independent weapon about the same
            // pivot. Both grips stay registered while the feet stay on the floor.
            public void PitchTo(Vector3 target,float weight)
            {
                if(!spine || !bell || !weapon)return;
                var pivot=spine.position;
                var arm=bell.position-pivot;
                var flat=Vector3.ProjectOnPlane(arm,Vector3.up);
                if(flat.sqrMagnitude<.01f)return;
                float pitch=Mathf.Asin(Mathf.Clamp((target.y-pivot.y)/arm.magnitude,-1,1))
                           -Mathf.Atan2(arm.y,flat.magnitude);
                var turn=Quaternion.AngleAxis(Mathf.Clamp(pitch*Mathf.Rad2Deg,-38,32)*weight,
                    Vector3.Cross(flat,Vector3.up).normalized);
                spine.rotation=turn*spine.rotation;
                if(!weapon.IsChildOf(spine))
                    weapon.SetPositionAndRotation(pivot+turn*(weapon.position-pivot),turn*weapon.rotation);
            }

            public void Pose(bool slam,float t,float blend)
            {
                Restore();
                var take=slam?heavy:light;
                float sample=Mathf.Clamp01(t)*(take.heights.Length-1);
                int a=Mathf.FloorToInt(sample),b=Mathf.Min(a+1,take.heights.Length-1);
                float f=sample-a;
                float height=Mathf.Lerp(take.heights[a],take.heights[b],f);
                int count=joints.Length;
                for(int j=0;j<count;j++)
                {
                    var joint=joints[j];
                    if(!joint)continue;
                    previous[j]=joint.localRotation;
                    positions[j]=joint.localPosition;
                    var q=Quaternion.Slerp(take.turns[a*count+j],take.turns[b*count+j],f);
                    if(take.centers!=null)
                    {
                        var center=Vector3.Lerp(take.centers[a*count+j],take.centers[b*count+j],f);
                        center.x*=sign;
                        joint.SetPositionAndRotation(body.TransformPoint(center),body.rotation*new Quaternion(q.x,sign*q.z,-sign*q.y,q.w)*bind[j]);
                        continue;
                    }
                    joint.localPosition=origin[j];
                    joint.rotation=body.rotation*new Quaternion(q.x,sign*q.z,-sign*q.y,q.w)*bind[j];
                    if(joint.name=="Body" || joint.name=="Hip1" || joint.name=="Hip-1")
                        joint.position+=Vector3.up*height;
                }
                // Daniel's Jaw joint is a marker. His actual muzzle uses the Snarl shape.
                if(skin && snarl>=0)
                {
                    oldSnarl=skin.GetBlendShapeWeight(snarl);
                    float angle=Quaternion.Angle(take.turns[a*count+headIndex],take.turns[a*count+jawIndex]);
                    skin.SetBlendShapeWeight(snarl,100*Mathf.InverseLerp(6,38,angle));
                }
                // Fade the contact sample over the live swing, keeping the original
                // animated locals for the next frame and the handoff to locomotion.
                if(blend<1)
                {
                    for(int j=0;j<count;j++)
                    {
                        var joint=joints[j];
                        if(!joint)continue;
                        joint.localPosition=Vector3.Lerp(positions[j],joint.localPosition,blend);
                        joint.localRotation=Quaternion.Slerp(previous[j],joint.localRotation,blend);
                    }
                    if(skin && snarl>=0)
                        skin.SetBlendShapeWeight(snarl,Mathf.Lerp(oldSnarl,skin.GetBlendShapeWeight(snarl),blend));
                }
                applied=true;
            }
        }

        static readonly Dictionary<Transform,Rig> rigs=new Dictionary<Transform,Rig>();
        static Take gnash,swing,breaker;
        internal static void Bind(Transform body,string hero)
        {
            if(hero=="rat" || hero=="kaiser")rigs[body]=new Rig(body,hero=="rat");
        }
        internal static void Apply(Transform attackerBody,bool bite,bool heavy,float t,float blend)
        {
            if(rigs.TryGetValue(attackerBody,out var rig))rig.Pose(!bite && heavy,t,blend);
        }
        internal static void PitchTo(Transform body,Vector3 target,float weight)
        {
            if(rigs.TryGetValue(body,out var rig))rig.PitchTo(target,weight);
        }
        public static Vector3 Bell(Transform attackerBody)
        {
            if(rigs.TryGetValue(attackerBody,out var rig) && rig.bell)return rig.bell.position;
            return attackerBody.TransformPoint(0,1.55f,2.75f);
        }
        internal static void Restore(Transform body)
        {
            if(rigs.TryGetValue(body,out var rig))rig.Restore();
        }
        internal static void Release(Transform body)
        {
            Restore(body);
            rigs.Remove(body);
        }
    }
}


