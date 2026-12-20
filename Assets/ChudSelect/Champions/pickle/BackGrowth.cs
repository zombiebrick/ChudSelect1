using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    // The supplemental Blender groups share the body's skin, material and draw call.
    sealed class BackGrowth
    {
        readonly Transform[] joints;
        readonly Vector3[] roots;
        public BackGrowth(Mesh mesh,ref Transform[] bones,ref Matrix4x4[] bind,ref BoneWeight[] weights,ref Vector3[] rest)
        {
            using var r=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("ThornMantle").bytes));
            Vector3 Read()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            int count=r.ReadInt32(),n=rest.Length,first=bones.Length;
            joints=new Transform[count];roots=new Vector3[count];
            var normals=mesh.normals;
            var uv=mesh.uv;
            var colors=mesh.colors;
            var indices=new System.Collections.Generic.List<int>(mesh.GetTriangles(0));
            var torso=bind[27].inverse;
            System.Array.Resize(ref bones,first+count);
            System.Array.Resize(ref bind,first+count);
            int length=n+r.ReadInt32();
            System.Array.Resize(ref weights,length);System.Array.Resize(ref rest,length);
            System.Array.Resize(ref colors,length);System.Array.Resize(ref normals,length);
            System.Array.Resize(ref uv,length);
            for(int i=0;i<count;i++)
            {
                var joint=joints[i]=bones[first+i]=new GameObject("Mantle "+i).transform;
                joint.SetParent(bones[27],false);
                joint.localPosition=roots[i]=Read();
                bind[first+i]=Matrix4x4.Translate(-roots[i])*bind[27];
                int size=r.ReadInt32(),start=n;
                for(int j=0;j<size;j++,n++)
                {
                    rest[n]=torso.MultiplyPoint3x4(Read());
                    normals[n]=torso.MultiplyVector(Read()).normalized;
                    colors[n]=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    float metal=r.ReadSingle();
                    uv[n]=metal>0?new Vector2(2,metal):Vector2.zero;
                    weights[n]=new BoneWeight{boneIndex0=first+i,weight0=1};
                }
                int faces=r.ReadInt32();
                for(int j=0;j<faces;j++)indices.Add(start+r.ReadInt32());
            }
            mesh.vertices=rest;mesh.normals=normals;mesh.colors=colors;mesh.uv=uv;
            mesh.SetTriangles(indices,0,false);
            Pose(0);
        }
        public void Pose(float rage)
        {
            for(int i=0;i<joints.Length;i++)
            {
                int row=i/3;
                float stage=InverseLerp(.035f+.10f*row,.60f+.10f*row,rage);
                var bone=joints[i];
                if(i%3==2)
                {
                    float sprout=SmoothStep(.16f-.022f*row,1,stage);
                    bone.localScale=new Vector3(sprout,sprout,sprout);
                    bone.localRotation=Quaternion.Euler(-8*stage+(1+stage*1.9f)*Sin(Time.time*3.1f+row),2*Cos(Time.time*2.3f-row),0);
                }
                else
                {
                    float side=i%3==0?-1:1;
                    float split=SmoothStep(0,1,Clamp01(stage*1.9f));
                    float breakaway=SmoothStep(0,1,InverseLerp(.57f,1,stage));
                    bone.localPosition=roots[i]+new Vector3(side*.069f*split,-.08f*breakaway,-.038f*split);
                    bone.localRotation=Quaternion.Euler(0,-side*49*split,side*13*breakaway);
                    bone.localScale=Vector3.one*(1-.98f*breakaway);
                }
            }
        }
    }
}
