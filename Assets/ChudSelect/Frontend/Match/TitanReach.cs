using UnityEngine;
using System.IO;

namespace ChudSelect.Frontend
{
    // The Blender tube has a continuous carapace. Keep every sculpted cross-section
    // rigid while transporting its frame from the claw socket up to the shell.
    sealed class TitanReach
    {
        readonly GameObject arm;
        readonly Mesh mesh;
        readonly Material chitin;
        readonly int stride;
        readonly float[] stations;
        readonly Vector3[] bind,normals,world,light;
        static Vector3 Read(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());

        public TitanReach(Transform root)
        {
            var asset=Resources.Load<TextAsset>("Titan/Reach");
            if(!asset){Debug.LogWarning("Missing Titan/Reach");return;}
            using(var r=new BinaryReader(new MemoryStream(asset.bytes)))
            {
                if(r.ReadInt32()!=0x314d5241)throw new InvalidDataException("Reach format");
                int rows=r.ReadInt32(),sides=r.ReadInt32();
                stride=sides+1;
                int count=rows*stride;
                stations=new float[rows];
                bind=new Vector3[count];normals=new Vector3[count];
                world=new Vector3[count];light=new Vector3[count];
                var uv=new Vector2[count];var detail=new Vector2[count];var color=new Color[count];
                var triangles=new int[((rows-1)*sides+sides-2)*6];
                int offset=0;
                void Face(int x,int y,int z)
                {
                    triangles[offset++]=x;triangles[offset++]=y;triangles[offset++]=z;
                }
                for(int j=0;j<rows;j++)
                {
                    stations[j]=r.ReadSingle()/240;
                    for(int k=0;k<=sides;k++)
                    {
                        int i=j*stride+k;
                        bind[i]=Read(r);normals[i]=Read(r);
                        uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                        detail[i]=new Vector2(stations[j],0);
                        color[i]=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        if(k==sides || j==rows-1)continue;
                        Face(i,i+1,i+stride);Face(i+1,i+1+stride,i+stride);
                    }
                }
                int end=count-stride;
                for(int i=1;i<sides-1;i++){
                    Face(0,i+1,i);Face(end,end+i,end+i+1);
                }
                mesh=new Mesh{name="Chela • reach"};
                mesh.MarkDynamic();mesh.vertices=world;mesh.triangles=triangles;
                mesh.colors=color;mesh.uv=uv;mesh.uv2=detail;
            }
            arm=new GameObject("Chuddle • shoulder to wrist");
            arm.transform.SetParent(root,false);
            arm.AddComponent<MeshFilter>().sharedMesh=mesh;
            chitin=new Material(Resources.Load<Shader>("Titan/Vespers"));
            chitin.SetFloat("_Kind",5);
            chitin.SetTexture("_Stone",Resources.Load<Texture2D>("Titan/Fossil"));
            chitin.SetTexture("_Paint",Resources.Load<Texture2D>("Titan/ClawPaint"));
            chitin.SetTexture("_Patina",Resources.Load<Texture2D>("DanielHarbour/Patina"));
            var renderer=arm.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=chitin;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            arm.SetActive(false);
        }

        public void Pose(Transform claw,Transform shell,int side,bool leg=false,float load=0,float severAge=-1)
        {
            if(!arm)return;
            bool visible=claw.gameObject.activeInHierarchy && severAge<125;
            if(visible!=arm.activeSelf)arm.SetActive(visible);
            if(!visible)return;
            var space=arm.transform;
            Vector3 axis=space.InverseTransformDirection(leg?claw.up:-claw.right);
            Vector3 wrist=space.InverseTransformPoint(claw.TransformPoint(leg?Vector3.up*8.4f:Vector3.right*1.8f));
            Vector3 shoulder=space.InverseTransformPoint(shell.TransformPoint(new Vector3(side*30,-14,10)));
            if(severAge>=0)
            {
                // The first pull snaps the socket away. The elbow then rolls
                // inwards and takes the open end behind the cloud cover.
                float snap=1-Mathf.Pow(1-Mathf.Clamp01(severAge/24),3);
                float curl=Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,77,severAge));
                float retreat=Mathf.SmoothStep(0,1,Mathf.InverseLerp(14,125,severAge));
                wrist+=new Vector3(side*4.5f,19,4)*snap;
                wrist=Vector3.Lerp(wrist,shoulder+new Vector3(side*47,22,-19),retreat);
                axis=Vector3.Slerp(axis,new Vector3(side*.81f,-.54f,.23f).normalized,curl);
                load=.68f*(snap-curl);
            }
            float span=Vector3.Distance(wrist,shoulder);
            // Fan the elbow out to the attacking side so it rises behind the
            // cathedral instead of intersecting a hunter during a mirrored swing.
            Vector3 a=wrist+axis*Mathf.Clamp(span*.33f,16,105);
            Vector3 b=shoulder+new Vector3(side*1.25f,-.4f,-.25f)*Mathf.Clamp(span*.39f,20,145);
            b+=new Vector3(side*21,63,-19)*load;
            Vector3 up=space.InverseTransformDirection(leg?claw.forward:claw.up);
            for(int j=0;j<stations.Length;j++)
            {
                float t=stations[j],u=1-t;
                Vector3 p=wrist*(u*u*u)+a*(3*u*u*t)+b*(3*u*t*t)+shoulder*(t*t*t);
                Vector3 tangent=(a-wrist)*(u*u)+(b-a)*(2*u*t)+(shoulder-b)*(t*t);
                if(tangent.sqrMagnitude>.01f)axis=tangent.normalized;
                Vector3 across=Vector3.Cross(up,axis).normalized;
                if(across.sqrMagnitude<.01f)across=Vector3.Cross(Vector3.forward,axis).normalized;
                up=Vector3.Cross(axis,across);
                float width=Mathf.Lerp(claw.localScale.z,1,Mathf.Clamp01(t*4));
                float height=Mathf.Lerp(claw.localScale.y,1,Mathf.Clamp01(t*4));
                if(leg){
                    float armour=Mathf.SmoothStep(.56f,1.52f,Mathf.Clamp01(t*2.8f));
                    width*=armour; height*=armour;
                }
                float length=Mathf.Clamp(tangent.magnitude/80,.13f,2.3f);
                for(int i=j*stride;i<(j+1)*stride;i++)
                {
                    var v=bind[i];var n=normals[i];
                    world[i]=p+axis*(v.x*length)+across*(v.y*width)+up*(v.z*height);
                    light[i]=(axis*(n.x/length)+across*(n.y/width)+up*(n.z/height)).normalized;
                }
            }
            mesh.vertices=world;mesh.normals=light;
            mesh.RecalculateBounds();
        }

        public void Dispose()
        {
            Object.Destroy(arm);Object.Destroy(mesh);Object.Destroy(chitin);
        }
    }
}

