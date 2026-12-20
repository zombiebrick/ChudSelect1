using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Crickykaiser
{
    // Capture the Warden bind axes before the first motion sample. The Blender
    // add-ons follow those rigid bones without inheriting the FBX centimetre scale.
    internal sealed class MogStyle : System.IDisposable
    {
        sealed class Piece
        {
            public readonly Transform model;
            public readonly Mesh mesh;
            readonly Transform bone;
            readonly Vector3 anchor;
            readonly Quaternion basis;

            static Vector3 Point(BinaryReader input)=>new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());

            public Piece(BinaryReader input,Transform root,string label,Material material,string socket=null)
            {
                var obj=new GameObject(label){layer=root.gameObject.layer};
                model=obj.transform;
                model.SetParent(root,false);
                obj.SetActive(false);
                if(socket!=null)
                {
                    foreach(var t in root.GetComponentsInChildren<Transform>(true))
                        if(t.name==socket){bone=t;break;}
                    anchor=root.InverseTransformPoint(bone.position);
                    basis=Quaternion.Inverse(bone.rotation)*root.rotation;
                }
                int count=input.ReadInt32();
                var indices=new int[input.ReadInt32()];
                if(socket==null){opened=new Vector3[count];crushed=new Vector3[count];}
                var p=new Vector3[count];
                var n=new Vector3[count];
                var colors=new Color32[count];
                var uv=new Vector2[count];
                for(int i=0;i<count;i++)
                {
                    p[i]=Point(input);n[i]=Point(input);
                    colors[i]=new Color32(input.ReadByte(),input.ReadByte(),input.ReadByte(),input.ReadByte());
                    if(socket==null)
                    {
                        uv[i]=new Vector2(input.ReadSingle(),input.ReadSingle());
                        opened[i]=Point(input);crushed[i]=Point(input);
                    }
                    else uv[i]=new Vector2(p[i].x,p[i].y)*2.3f;
                }
                // Export reflects Blender X to make the label readable from +Z.
                // Reverse each triangle so recalculated fold normals stay outward.
                for(int i=0;i<indices.Length;i+=3)
                {
                    indices[i]=input.ReadUInt16();
                    indices[i+2]=input.ReadUInt16();
                    indices[i+1]=input.ReadUInt16();
                }
                mesh=new Mesh{name=label,vertices=p,normals=n,colors32=colors,uv=uv,triangles=indices};
                if(socket==null){basisPoints=p;moving=new Vector3[count];mesh.MarkDynamic();}
                else mesh.UploadMeshData(true);
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterial=material;
            }

            readonly Vector3[] basisPoints,opened,crushed,moving;
            float openAt,crushAt;

            public void Shape(float open,float crush)
            {
                if(openAt==open && crushAt==crush)return;
                openAt=open;crushAt=crush;
                for(int i=0;i<moving.Length;i++)
                    moving[i]=Vector3.Lerp(Vector3.Lerp(basisPoints[i],opened[i],open),crushed[i],crush);
                mesh.vertices=moving;
                mesh.RecalculateNormals();
            }

            public void Follow(bool show,float fit)
            {
                if(model.gameObject.activeSelf!=show)model.gameObject.SetActive(show);
                if(!show)return;
                model.localScale=Vector3.one*fit;
                model.rotation=bone.rotation*basis;
                model.position=bone.position-model.TransformVector(anchor);
            }

            public void Release()
            {
                Object.Destroy(mesh);
                if(model)Object.Destroy(model.gameObject);
            }
        }

        readonly Piece can,chain,cinch,jaw;
        Piece crown,collar;
        Material crownMetal;
        Vector3 release;
        Quaternion spin;
        bool falling;
        float lastSip=-1,discardAge=1;
        Vector3 releaseCenter,releaseVelocity;
        Quaternion releaseTurn;
        readonly Material print;
        readonly Transform root;

        public MogStyle(Transform root)
        {
            this.root=root;
            var armor=root.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterial;
            print=new Material(Resources.Load<Shader>("Kaiser/UltraMetal"));
            print.SetTexture("_Label",Resources.Load<Texture2D>("Kaiser/UltraWhite"));
            print.SetFloat("_Portrait",armor.GetFloat("_Portrait"));
            using(var input=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Kaiser/MogStyle").bytes)))
            {
                can=new Piece(input,root,"White Ultra",print);
                chain=new Piece(input,root,"Gold pendant",armor,"Chest");
                cinch=new Piece(input,root,"Monogram belt",armor,"Body");
                jaw=new Piece(input,root,"Carved jaw",armor,"Helm");
            }
        }

        public void Sample(float sip,float flex,bool divine,Vector3 canCenter,Quaternion canRotation)
        {
            float reveal=flex>=0?SmoothStep(0,1,InverseLerp(.13f,.45f,flex)):divine?1:0;
            bool dressed=reveal>0;
            chain.Follow(dressed,Lerp(.61f,1,reveal));
            cinch.Follow(dressed,Lerp(.72f,1,reveal));
            jaw.Follow(false,0); // Preserve Crick's original face through the transformation.
            bool holding=sip>.055f && sip<1;
            var model=can.model;
            // Use the last visible grip as the launch point. Never snap the shell
            // to the off hand once that hand has returned to the weapon.
            if(!holding && sip<0 && lastSip>.055f && lastSip<.94f && print.GetFloat("_Portrait")<.5f)
            {
                discardAge=0;
                releaseCenter=model.position;
                releaseTurn=model.rotation;
                float side=Sign(root.InverseTransformPoint(releaseCenter).x);
                releaseVelocity=root.right*(side*3.6f)+Vector3.up*2.4f-root.forward*1.9f;
            }
            lastSip=sip;
            if(holding)discardAge=1;
            if(discardAge<.66f)
            {
                discardAge+=Time.deltaTime;
                float t=discardAge;
                model.SetPositionAndRotation(releaseCenter+t*releaseVelocity+Vector3.down*(8*t*t),
                    releaseTurn*Quaternion.Euler(570*t,230*t,330*t));
                model.localScale=Vector3.one*(1-SmoothStep(0,1,InverseLerp(.46f,.65f,t)));
                return;
            }
            if(model.gameObject.activeSelf!=holding)model.gameObject.SetActive(holding);
            if(!holding)return;
            float grab=SmoothStep(0,1,InverseLerp(.055f,.13f,sip));
            float toss=InverseLerp(.94f,1,sip);
            float outward=Sign(root.InverseTransformPoint(canCenter).x);
            model.SetPositionAndRotation(canCenter+root.TransformVector(new Vector3(outward*toss*1.63f,
                toss*(.91f-1.46f*toss)-.32f*(1-grab),.46f*toss)),
                canRotation*Quaternion.Euler(310*toss,0,131*toss));
            model.localScale=Vector3.one*(grab*(1-SmoothStep(0,1,InverseLerp(.976f,1,sip))));
            // First the aluminium yields under the fingers. Then the walls snap
            // into the folded shape and stay compact through the release.
            float crush=.17f*SmoothStep(0,1,InverseLerp(.82f,.843f,sip))
                       +.83f*SmoothStep(0,1,InverseLerp(.843f,.89f,sip));
            can.Shape(SmoothStep(0,1,InverseLerp(.202f,.225f,sip)),crush);
        }

        public float Crown(float rise,int hits,float age,Vector3 bell,Vector3 shaft,float ground)
        {
            if(rise<0 || (hits>=3 && age>=1))
            {
                if(crown!=null && crown.model.gameObject.activeSelf)
                {
                    crown.model.gameObject.SetActive(false);
                    collar.model.gameObject.SetActive(false);
                }
                falling=false;
                return 0;
            }
            if(crown==null)
            {
                crownMetal=new Material(print);
                using(var input=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Kaiser/UltraCrown").bytes)))
                {
                    crown=new Piece(input,root,"Ultra Crown",crownMetal);
                    collar=new Piece(input,root,"Crown ferrule",crownMetal,"Mace");
                }
            }
            var shell=crown.model;
            var baseRing=collar.model;
            if(!shell.gameObject.activeSelf)
            {
                shell.gameObject.SetActive(true);
                baseRing.gameObject.SetActive(true);
            }
            float size=root.lossyScale.x;
            float fit=SmoothStep(.001f,1,InverseLerp(0,.32f,rise));
            float lift=SmoothStep(.001f,1,rise);
            float radius=1+.07f*Sin(PI*lift);
            shell.localScale=fit*new Vector3(radius,lift,radius);
            baseRing.localScale=fit*Vector3.one;
            // The Blender shape key folds around the fixed ferrule. The first
            // two blows plastically deform the wall with a short elastic rebound.
            float a=hits<=1?0:hits==2?.25f:.58f;
            float b=hits<=0?0:hits==1?.25f:hits==2?.58f:1;
            float snap=SmoothStep(0,1,age/.067f);
            float spring=hits==1?.12f:hits==2?.14f:0;
            crown.Shape(0,Lerp(a,b,snap)+spring*snap*(1-SmoothStep(0,1,(age-.067f)/.166f)));
            crownMetal.SetFloat("_Pulse",hits>0?1-SmoothStep(0,1,age/.19f):0);
            var seat=bell-shaft*(.44f*size);
            var normal=Vector3.ProjectOnPlane(root.up-root.forward*.45f,shaft);
            if(normal.sqrMagnitude<.001f)normal=root.right;
            Quaternion turn=Quaternion.LookRotation(normal,shaft);
            bool detach=hits>=3 && age>=.11f;
            if(detach && !falling){release=seat;spin=turn;}
            falling=detach;
            float flight=Max(0,age-.11f);
            if(detach)
            {
                // Keep the spent can in world space as the player walks away.
                var outward=spin*Vector3.up;
                outward.y=0;
                float shrink=1-SmoothStep(0,1,InverseLerp(.69f,.89f,flight));
                var p=release+size*flight*(outward*2.75f+Vector3.up*(2.6f-11.5f*flight));
                p.y=Max(p.y,ground+.32f*size*shrink);
                shell.SetPositionAndRotation(p,spin*Quaternion.Euler(470*flight,135*flight,0));
                shell.localScale*=shrink;
                baseRing.localScale*=1-SmoothStep(0,1,flight/.18f);
            }
            else shell.SetPositionAndRotation(seat,turn);
            baseRing.SetPositionAndRotation(seat,turn);
            return SmoothStep(0,1,InverseLerp(.15f,.62f,rise))*(detach?1-SmoothStep(0,1,flight/.18f):1);
        }

        public void Dispose()
        {
            crown?.Release();collar?.Release();
            if(crownMetal)Object.Destroy(crownMetal);
            can.Release();chain.Release();cinch.Release();jaw.Release();
            Object.Destroy(print);
        }
    }
}
