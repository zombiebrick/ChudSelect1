using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Object;

namespace ChudSelect.Champions.Kacper
{
    // Blender exports local transforms parent first, with seams split at UV and normal boundaries.
    internal sealed partial class KacperRig
    {
        public readonly Transform Root;
        readonly Dictionary<string,Transform> nodes=new Dictionary<string,Transform>();
        readonly Dictionary<string,Quaternion> bind=new Dictionary<string,Quaternion>();
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly Material enamel,face;
        public Transform this[string key] => nodes[key];

        static Vector3 Read(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        public KacperRig(string name,Transform parent)
        {
            Root=new GameObject(name).transform;
            Root.SetParent(parent,false);
            enamel=new Material(Resources.Load<Shader>("Kacper/Enamel"));
            face=new Material(enamel){mainTexture=Resources.Load<Texture2D>("Kacper/face_"+name)};
            bool skinned=name=="kacper" || name=="crabPhoto";
            var data=Resources.Load<TextAsset>("Kacper/"+(skinned?"Skin_":"")+name);
            using(var r=new BinaryReader(new BufferedStream(new GZipStream(new MemoryStream(data.bytes),CompressionMode.Decompress),65536)))
            {
                if(skinned){LoadSkin(r,name);return;}
                for(int n=r.ReadInt32();n>0;n--)
                {
                    string key=r.ReadString(), owner=r.ReadString();
                    var t=nodes[key]=new GameObject(key).transform;
                    t.SetParent(owner.Length==0?Root:nodes[owner],false);
                    t.localPosition=Read(r);
                    t.localRotation=bind[key]=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    t.localScale=Read(r);
                    int size=r.ReadInt32();
                    if(size==0) continue;
                    var p=new Vector3[size];
                    var normals=new Vector3[size];
                    var uv=new Vector2[size];
                    var colors=new Color[size];
                    for(int j=0;j<size;j++)
                    {
                        p[j]=Read(r);
                        normals[j]=Read(r);
                        uv[j]=new Vector2(r.ReadSingle(),r.ReadSingle());
                        colors[j]=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    }
                    var mesh=new Mesh{name=key,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,
                        vertices=p,normals=normals,uv=uv,colors=colors,subMeshCount=r.ReadInt32()};
                    meshes.Add(mesh);
                    var materials=new Material[mesh.subMeshCount];
                    for(int k=0;k<materials.Length;k++)
                    {
                        materials[k]=r.ReadBoolean()?face:enamel;
                        var indices=new int[r.ReadInt32()];
                        for(int j=0;j<indices.Length;j++) indices[j]=r.ReadInt32();
                        mesh.SetTriangles(indices,k);
                    }
                    mesh.UploadMeshData(true);
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                    t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=materials;
                }
            }
        }

        public void Pose(string key,float x,float y=0,float z=0)
        {
            var basis=joints==null?bind[key]:nodes[key].localRotation;
            nodes[key].localRotation=basis*Quaternion.Euler(x,y,z);
        }

        public void Dispose()
        {
            Destroy(Root.gameObject);
            foreach(var m in meshes) Destroy(m);
            Destroy(face);
            Destroy(enamel);
        }
    }

    internal sealed class KacperPose
    {
        readonly KacperRig cat,man,pet;
        readonly Transform parent;
        Vector3 lastBook;
        float returning;
        static readonly string[] tails={"CatTail0","CatTail1","CatTail2","CatTail3","CatTail4","CatTail5","CatTail6"};
        public KacperPose(Transform parent)
        {
            this.parent=parent;
            cat=new KacperRig("crabPhoto",parent);
            man=new KacperRig("kacper",parent);
            pet=new KacperRig("bober",parent);
        }
        static float Ease(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
        public void Draw(KacperCombat k,string action,float age)
        {
            float t=k.Tick/60f, move=k.Speed/14.4f, stride=Sin(t*13)*move;
            float change=k.Human?1-k.Transition/63f:k.Transition/55f;
            float held=Ease(.435f,.713f,change), fold=Ease(.27f,.546f,change), show=Ease(.315f,.594f,change);
            float pulse=Sin(PI*Clamp01(age/.42f)), slam=action=="stamp"?pulse:0;
            float crouch=k.Duck?.69f:1;
            float idleWeight=Clamp01(1-move*1.6f-pulse);
            man.Idle(t,idleWeight);
            cat.Idle(t,idleWeight*(1-held));
            man.Root.gameObject.SetActive(show>0 && !k.Dead);
            man.Root.localScale=new Vector3(show,show*crouch,show);
            man.Root.localPosition=Vector3.up*(1.07f*(1-show)+.51f*Sin(PI*show)+.055f*Abs(stride));
            man.Pose("Hip1",37*stride);
            man.Pose("Hip-1",-37*stride);
            man.Pose("Knee1",-38*Max(0,stride));
            man.Pose("Knee-1",-38*Max(0,-stride));
            man.Pose("Body",8*move+25*slam,4*stride);
            man.Pose("Arm1",-31*stride);
            man.Pose("Arm-1",-100*slam-35*pulse-50*Sin(PI*show),0,22*slam);

            cat.Root.gameObject.SetActive(!k.Dead);
            cat["Body"].localScale=Vector3.one*Max(.0001f,1-Ease(.139f,.426f,change));
            cat["Body"].localPosition+=Vector3.up*(.16f*pulse);
            cat.Pose("Head",-7*pulse);
            cat.Pose("CatArmL",-32*pulse,0,-34*pulse);
            cat.Pose("CatArmR",-32*pulse,0,34*pulse);
            for(int j=0;j<tails.Length;j++) cat.Pose(tails[j],4*move*Cos(t*3-j*.5f),6*move*Sin(t*3-j*.52f));
            float flap=(2+2*move*Sin(t*5)+19*pulse)*(1-fold);
            cat.Pose("HingeL",0,0,-88*fold);
            cat.Pose("HingeR",0,0,88*fold);
            cat["HingeL"].localPosition-=Vector3.left*(.022f*fold);
            cat["HingeR"].localPosition+=Vector3.left*(.022f*fold);
            cat.Pose("FolioL",0,0,-flap*.5f);
            cat.Pose("FolioR",0,0,flap*.5f);
            cat.Pose("LeafL",0,0,-flap);
            cat.Pose("LeafR",0,0,flap);
            cat["Spine"].localScale=new Vector3(1-.83f*fold,1,1);
            var book=cat["Tome"];
            var hand=parent.InverseTransformPoint(man["Fist-1"].position)+new Vector3(-.069f,-.152f,.204f);
            var idle=book.localPosition+Vector3.up*(.058f*move);
            var flight=k.Shots.Find(p=>p.Kind=="ink" || p.Kind=="flick");
            if(flight!=null && k.Human)
            {
                lastBook=KacperController.World(flight.Position,flight.Y);
                returning=1;
            }
            else returning=Max(0,returning-1/10.56f);
            hand=Vector3.Lerp(hand,parent.InverseTransformPoint(lastBook),returning)+Vector3.up*(.64f*Sin(PI*returning));
            book.localPosition=Vector3.Lerp(idle,hand,held)+Vector3.up*(.38f*Sin(PI*held));
            book.localRotation=Quaternion.Slerp(book.localRotation*Quaternion.Euler(7*move+14*pulse,0,0),
                Quaternion.AngleAxis(-67+1660*t*returning,Vector3.up) *
                Quaternion.AngleAxis(-12+29*returning,Vector3.forward) *
                Quaternion.AngleAxis(-13+20*slam-47*returning,Vector3.right),held);
            float scale=1-.70f*held+.17f*returning;
            book.localScale=new Vector3(scale,scale*Lerp(crouch,1,held),scale);
            cat.TrackBook();
            var p0=k.Shots.Find(p=>p.Kind=="bober");
            pet.Root.gameObject.SetActive(p0!=null);
            if(p0==null)return;
            pet.Root.position=KacperController.World(p0.Position,p0.Y);
            pet.Root.rotation=Quaternion.LookRotation(KacperController.World(p0.Direction,0))*Quaternion.Euler(p0.Phase==Phase.Riding?28:0,0,0);
            pet.Root.localScale=Vector3.one*((p0.Big?1.35f:1)*Ease(0,5,p0.Age));
            float run=Sin(p0.Age*(p0.Big?.68f:.52f));
            pet.Pose("PawL",42*run); pet.Pose("PawR",-42*run);
            pet.Pose("HaunchL",-33*run); pet.Pose("HaunchR",33*run);
            pet.Pose("Paddle",9*run,13*run);
            pet.Pose("Bite",(p0.Big?22:6)+9*run);
        }
        public void Dispose(){cat.Dispose();man.Dispose();pet.Dispose();}
    }
}




