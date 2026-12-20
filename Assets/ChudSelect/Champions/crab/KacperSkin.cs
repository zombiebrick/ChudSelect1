using System.IO;
using UnityEngine;

namespace ChudSelect.Champions.Kacper
{
    // The two Kacper forms share a sampled Blender action format. Bober and
    // the stage titan continue to use the older rigid hierarchy reader.
    internal sealed partial class KacperRig
    {
        Transform[] joints;
        Vector3[] rest, offsets;
        Quaternion[] rotations;
        int frames;

        void LoadSkin(BinaryReader reader,string id)
        {
            if(reader.ReadInt32()!=20261217) throw new InvalidDataException(id);
            int n=reader.ReadInt32();
            frames=reader.ReadInt32();
            joints=new Transform[n];
            rest=new Vector3[n];
            var poses=new Matrix4x4[n];
            for(int i=0;i<n;i++)
            {
                string key=reader.ReadString();
                int parent=reader.ReadInt32();
                var origin=Read(reader);
                var joint=joints[i]=nodes[key]=new GameObject(key).transform;
                joint.SetParent(parent<0?Root:joints[parent],false);
                // All rest axes are parallel. Avoid worldToLocalMatrix on a
                // hidden or zero-scale stage parent when constructing bind poses.
                poses[i]=Matrix4x4.Translate(-origin);
                joint.localPosition=rest[i]=parent<0?origin:poses[parent].MultiplyPoint3x4(origin);
            }
            offsets=new Vector3[n*frames];
            rotations=new Quaternion[n*frames];
            for(int i=0;i<n*frames;i++)
            {
                offsets[i]=Read(reader);
                rotations[i]=new Quaternion(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            }

            int count=reader.ReadInt32();
            var vertices=new Vector3[count];
            var normals=new Vector3[count];
            var uv=new Vector2[count];
            var colors=new Color[count];
            var weights=new BoneWeight[count];
            for(int i=0;i<count;i++)
            {
                vertices[i]=Read(reader);
                normals[i]=Read(reader);
                uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                colors[i]=new Color(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                var a=reader.ReadByte();
                var b=reader.ReadByte();
                float weight=reader.ReadSingle();
                if(weight<.5f){var tmp=a;a=b;b=tmp;weight=1-weight;}
                weights[i]=new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=weight,weight1=1-weight};
            }
            var mesh=new Mesh{name=id+" Skin",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,
                vertices=vertices,normals=normals,colors=colors,uv=uv,bindposes=poses,boneWeights=weights,
                subMeshCount=reader.ReadInt32()};
            meshes.Add(mesh);
            var materials=new Material[mesh.subMeshCount];
            for(int i=0;i<materials.Length;i++)
            {
                materials[i]=reader.ReadBoolean()?face:enamel;
                var indices=new int[reader.ReadInt32()];
                for(int j=0;j<indices.Length;j++)indices[j]=reader.ReadInt32();
                mesh.SetTriangles(indices,i);
            }
            var skin=Root.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=mesh;
            skin.bones=joints;
            skin.rootBone=Root;
            skin.sharedMaterials=materials;
            skin.quality=SkinQuality.Bone2;
            // The book follows the thrown projectile. Follow its pivot for culling.
            if(id=="crabPhoto") bookSkin=skin;
            skin.localBounds=new Bounds(Vector3.up*1.4f,new Vector3(4,4.5f,4));
            // HeroStage bakes the initial pose for portrait framing. Keep skin data readable.
        }

        SkinnedMeshRenderer bookSkin;
        public void TrackBook()
        {
            bookSkin.localBounds=new Bounds(nodes["Tome"].localPosition,new Vector3(7,7,7));
        }

        public void Idle(float seconds,float amount)
        {
            float time=Mathf.Repeat(seconds*24,frames);
            int a=(int)time,b=(a+1)%frames;
            float t=time-a;
            for(int i=0;i<joints.Length;i++)
            {
                int x=a*joints.Length+i,y=b*joints.Length+i;
                joints[i].localPosition=Vector3.Lerp(rest[i],Vector3.Lerp(offsets[x],offsets[y],t),amount);
                joints[i].localRotation=Quaternion.Slerp(Quaternion.identity,Quaternion.Slerp(rotations[x],rotations[y],t),amount);
            }
        }
    }
}


