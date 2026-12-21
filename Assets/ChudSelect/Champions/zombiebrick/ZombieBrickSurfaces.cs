using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // Parent-relative pivots use the hero's axes at rest. The shared immutable
    // mesh and pose table are decoded once, including in galleries and portraits.
    internal sealed class CasterSkin : IDisposable
    {
        const string Path="ZombieBrick/Caster/";
        sealed class Library
        {
            public readonly Mesh mesh;
            public readonly Material material;
            public readonly string[] names;
            public readonly int[] parents;
            public readonly Vector3[] bind,shift;
            public readonly Quaternion[] pose;
            public readonly Vector2[] fold;
            public readonly int spine;
            static Vector3 V3(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            static Vector4 V4(BinaryReader r)=>new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            public Library()
            {
                var file=Resources.Load<TextAsset>(Path+"Skin");
                using(var r=new BinaryReader(new MemoryStream(file.bytes,false)))
                {
                    if(r.ReadUInt32()!=0x3143425a)throw new InvalidDataException("Expected ZBC1");
                    int n=r.ReadInt32(),v=r.ReadInt32(),ix=r.ReadInt32(),frames=r.ReadInt32();
                    if(n!=65 || v<3 || v>65535 || ix<3 || ix%3!=0 || frames!=600)
                        throw new InvalidDataException("Brick Caster dimensions");
                    names=new string[n];
                    parents=new int[n];
                    bind=new Vector3[n];
                    var inverse=new Matrix4x4[n];
                    for(int i=0;i<n;i++)
                    {
                        names[i]=r.ReadString();
                        int p=parents[i]=r.ReadInt32();
                        bind[i]=V3(r);
                        inverse[i]=Matrix4x4.Translate(-bind[i])*(p<0?Matrix4x4.identity:inverse[p]);
                    }
                    spine=Array.IndexOf(names,"Spine");
                    var vertices=new Vector3[v];
                    var normals=new Vector3[v];
                    var tex=new List<Vector4>(v);
                    var surface=new List<Vector4>(v);
                    var weights=new BoneWeight[v];
                    for(int i=0;i<v;i++)
                    {
                        vertices[i]=V3(r);
                        normals[i]=V3(r);
                        tex.Add(V4(r));
                        surface.Add(V4(r));
                        int first=r.ReadByte(),second=r.ReadByte();
                        float w=r.ReadUInt16()/65535f;
                        weights[i]=new BoneWeight {boneIndex0=first,boneIndex1=second,weight0=w,weight1=1-w};
                    }
                    var triangles=new int[ix];
                    for(int i=0;i<ix;i++)triangles[i]=r.ReadUInt16();
                    mesh=new Mesh{name="Brick Caster • Skin",hideFlags=HideFlags.DontSave};
                    mesh.vertices=vertices;
                    mesh.normals=normals;
                    mesh.SetUVs(0,tex);
                    mesh.SetUVs(1,surface);
                    mesh.triangles=triangles;
                    mesh.bindposes=inverse;
                    mesh.boneWeights=weights;
                    foreach(string name in new[]{"Ripple.R","Ripple.L"})
                    {
                        int count=r.ReadInt32();
                        var deltas=new Vector3[v];
                        for(int i=0;i<count;i++)deltas[r.ReadUInt16()]=V3(r);
                        mesh.AddBlendShapeFrame(name,100,deltas,null,null);
                    }
                    using(var peace=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(Path+"Peace").bytes)))
                    {
                        var hand=new Vector3[v];
                        int changes=peace.ReadInt32();
                        var normalDelta=peace.BaseStream.Length==4+26*changes?new Vector3[v]:null;
                        for(int j=0;j<changes;j++)
                        {
                            int i=peace.ReadUInt16();
                            hand[i]=V3(peace);
                            if(normalDelta!=null)normalDelta[i]=V3(peace);
                        }
                        mesh.AddBlendShapeFrame("Peace.L",100,hand,normalDelta,null);
                    }
                    // The screen print and rear cotton share the same hem motion.
                    // Work in bind space so the deformation also reaches shadows.
                    var flutter=new Vector3[v];
                    var leftHem=new Vector3[v];
                    var rightHem=new Vector3[v];
                    for(int i=0;i<v;i++)
                    {
                        var p=vertices[i];
                        if(surface[i].x<.6f || p.y<.85f || p.y>1.43f ||
                           (tex[i].z!=0 && tex[i].z!=4))continue;
                        float hem=SmoothStep(0,1,InverseLerp(1.18f,.86f,p.y));
                        float folds=Sin(p.x*52+p.y*12)+.45f*Cos(p.x*87-p.y*9);
                        float seam=Abs(p.x)>.25f?.22f:1;
                        float weight=hem*seam;
                        float ripple=weight*(.7f+.28f*folds);
                        float side=InverseLerp(-.18f,.18f,p.x);
                        flutter[i]=new Vector3(.012f*folds,.048f*ripple,-.046f*weight+.013f*ripple)*weight;
                        var rise=new Vector3(.025f*Sign(p.x),.069f+.02f*folds,.028f*Sign(p.z))*weight;
                        leftHem[i]=rise*side;
                        rightHem[i]=rise*(1-side);
                        var fabric=surface[i];
                        float shade=.85f+.092f*folds*hem-.12f*hem;
                        surface[i]=new Vector4(fabric.x*shade,fabric.y*shade,fabric.z*shade,fabric.w);
                    }
                    mesh.SetUVs(1,surface);
                    mesh.AddBlendShapeFrame("Cotton slipstream",100,flutter,null,null);
                    mesh.AddBlendShapeFrame("Hem.L",100,leftHem,null,null);
                    mesh.AddBlendShapeFrame("Hem.R",100,rightHem,null,null);
                    pose=new Quaternion[frames*n];
                    shift=new Vector3[frames];
                    fold=new Vector2[frames];
                    for(int f=0;f<frames;f++)
                    {
                        for(int i=0;i<n;i++)
                        {
                            if(i==spine)shift[f]=V3(r);
                            const float q=1f/32767f;
                            pose[f*n+i]=new Quaternion(r.ReadInt16()*q,r.ReadInt16()*q,
                                r.ReadInt16()*q,r.ReadInt16()*q).normalized;
                        }
                        fold[f]=new Vector2(r.ReadByte(),r.ReadByte())*(100f/255);
                    }
                    if(r.BaseStream.Position!=r.BaseStream.Length)
                        throw new InvalidDataException("Unexpected trailing skin data");
                }
                material=new Material(Resources.Load<Shader>(Path+"Fabric"))
                    {name="Caster • Cotton and walnut",hideFlags=HideFlags.DontSave};
                foreach(string id in new[]{"Face","Knit","Tee","Chains","Lace"})
                    material.SetTexture("_"+id,Resources.Load<Texture2D>(Path+id));
            }
        }

        static Library shared;
        static int instances;
        readonly Library lib;
        readonly Transform[] joints;
        bool disposed;
        public readonly Transform Root;
        public readonly Dictionary<string,Transform> Bones=new Dictionary<string,Transform>(65);
        public readonly SkinnedMeshRenderer Renderer;

        public CasterSkin(Transform parent)
        {
            if(shared==null || !shared.mesh || !shared.material)shared=new Library();
            lib=shared;
            instances++;
            Root=new GameObject("Brick Caster"){layer=parent.gameObject.layer}.transform;
            Root.SetParent(parent,false);
            joints=new Transform[lib.names.Length];
            for(int i=0;i<joints.Length;i++)
            {
                var t=new GameObject(lib.names[i]){layer=Root.gameObject.layer}.transform;
                t.SetParent(lib.parents[i]<0?Root:joints[lib.parents[i]],false);
                t.localPosition=lib.bind[i];
                joints[i]=t;
                Bones.Add(lib.names[i],t);
            }
            Renderer=Root.gameObject.AddComponent<SkinnedMeshRenderer>();
            Renderer.bones=joints;
            Renderer.rootBone=joints[0];
            Renderer.sharedMesh=lib.mesh;
            Renderer.sharedMaterial=lib.material;
            Renderer.quality=SkinQuality.Bone2;
            Renderer.localBounds=new Bounds(new Vector3(0,1,.06f),new Vector3(2.45f,2.66f,2.5f));
        }

        public void Rest()
        {
            for(int i=0;i<joints.Length;i++)
            {
                joints[i].localPosition=lib.bind[i];
                joints[i].localRotation=Quaternion.identity;
            }
            Renderer.SetBlendShapeWeight(0,0);
            Renderer.SetBlendShapeWeight(1,0);
        }

        readonly MaterialPropertyBlock expression=new MaterialPropertyBlock();
        static readonly int Lids=Shader.PropertyToID("_Lids");
        // Use the same expression on a paused animation and its replay.
        public void Expression(float time,bool greeting)
        {
            float t=Repeat(time,7.42f);
            float blink=Clamp01(1-Abs(t-2.07f)/.108f)+Clamp01(1-Abs(t-5.26f)/.107f);
            float wink=greeting?SmoothStep(0,1,Clamp01((.39f-Abs(t-1.01f))/.15f)):0;
            expression.SetVector(Lids,new Vector4(Max(wink,blink),blink,wink,0));
            Renderer.SetPropertyBlock(expression);
        }

        // Blender frame numbers start at one. Repeated samples are deterministic.
        public void Sample(float frame,float weight=1)
        {
            float t=Clamp(frame-1,0,lib.shift.Length-1);
            int a=(int)t,b=Min(a+1,lib.shift.Length-1);
            t-=a;
            int n=joints.Length;
            for(int i=0;i<n;i++)
            {
                var target=Quaternion.SlerpUnclamped(lib.pose[a*n+i],lib.pose[b*n+i],t);
                if(weight>=1)joints[i].localPosition=lib.bind[i];
                joints[i].localRotation=weight>=1?target:Quaternion.Slerp(joints[i].localRotation,target,weight);
            }
            var torso=lib.bind[lib.spine]+Vector3.LerpUnclamped(lib.shift[a],lib.shift[b],t);
            joints[lib.spine].localPosition=Vector3.Lerp(joints[lib.spine].localPosition,torso,weight);
            Vector2 cloth=Vector2.LerpUnclamped(lib.fold[a],lib.fold[b],t);
            if(weight<1)
                cloth=Vector2.Lerp(new Vector2(Renderer.GetBlendShapeWeight(0),Renderer.GetBlendShapeWeight(1)),cloth,weight);
            Renderer.SetBlendShapeWeight(0,cloth.x);
            Renderer.SetBlendShapeWeight(1,cloth.y);
        }
        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            if(--instances!=0)return;
            if(Application.isPlaying)
            {
                UnityEngine.Object.Destroy(lib.mesh);
                UnityEngine.Object.Destroy(lib.material);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(lib.mesh);
                UnityEngine.Object.DestroyImmediate(lib.material);
            }
            shared=null;
        }
    }
}
