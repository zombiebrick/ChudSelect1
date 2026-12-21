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
        // Both anchors are 8 m inside the Likeness mesh in its rest pose.
        public static Vector3 Shoulder(Transform shell,int side)=>shell.TransformPoint(new Vector3(side*22,-10,14));

        readonly bool articulated;
        public TitanReach(Transform root,bool articulated=false)
        {
            this.articulated=articulated;
            var asset=Resources.Load<TextAsset>("Titan/Reach");
            if(!asset){Debug.LogWarning("Missing Titan/Reach");return;}
            using(var r=new BinaryReader(new MemoryStream(asset.bytes)))
            {
                if(r.ReadInt32()!=0x314d5241)throw new InvalidDataException("Reach format");
                int sourceRows=r.ReadInt32(),sides=r.ReadInt32();
                stride=sides+1;
                // Some Blender rings are nearly three damage rows apart.
                // Only the reachable forearm needs extra samples for local
                // swelling. Preserve every source ring and the UV seam.
                var divisions=new int[sourceRows];
                int rows=0;
                long start=r.BaseStream.Position;
                float previous=0;
                for(int j=0;j<sourceRows;j++)
                {
                    float station=r.ReadSingle();
                    divisions[j]=articulated && j>0 && previous<32
                        ? Mathf.Max(1,Mathf.CeilToInt((station-previous)/.45f)):1;
                    rows+=divisions[j];
                    previous=station;
                    r.BaseStream.Position+=stride*11*sizeof(float);
                }
                r.BaseStream.Position=start;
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
                int ring=-1;
                foreach(int steps in divisions)
                {
                    ring+=steps;
                    stations[ring]=r.ReadSingle()/240;
                    for(int k=0;k<stride;k++)
                    {
                        int i=ring*stride+k;
                        bind[i]=Read(r);normals[i]=Read(r);
                        uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                        color[i]=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    }
                    for(int d=1;d<steps;d++)
                    {
                        float t=(float)d/steps;
                        stations[ring-d]=Mathf.Lerp(stations[ring],stations[ring-steps],t);
                        for(int k=0;k<stride;k++)
                        {
                            int a=ring*stride+k,b=a-steps*stride,i=a-d*stride;
                            bind[i]=Vector3.Lerp(bind[a],bind[b],t);
                            normals[i]=Vector3.Lerp(normals[a],normals[b],t).normalized;
                            uv[i]=Vector2.Lerp(uv[a],uv[b],t);
                            color[i]=Color.Lerp(color[a],color[b],t);
                        }
                    }
                }
                for(int j=0;j<rows;j++)
                {
                    for(int k=0;k<=sides;k++)
                    {
                        int i=j*stride+k;
                        // Across points toward -Side in the planted pose.
                        float angle=Mathf.Atan2(bind[i].z,-bind[i].y)/(2*Mathf.PI);
                        if(k>0)angle+=Mathf.Round(detail[i-1].y-angle);
                        detail[i]=new Vector2(stations[j],angle);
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
            chitin.SetFloat("_Articulated",articulated?1:0);
            chitin.SetTexture("_Stone",Resources.Load<Texture2D>("Titan/Fossil"));
            chitin.SetTexture("_Paint",Resources.Load<Texture2D>("Titan/ClawPaint"));
            if(articulated)chitin.SetTexture("_Tissue",Resources.Load<Texture2D>("Titan/SystolePaint"));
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
            // Bury the final ring inside the shoulder instead of terminating
            // at the outer spurs, which rotate away as the brow tilts.
            Vector3 shoulder=space.InverseTransformPoint(articulated?Shoulder(shell,side):
                shell.TransformPoint(new Vector3(side*30,-14,10)));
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
            // Two arcs meet at the heavy carina in the Blender mesh. Keep
            // the tangent continuous through the elbow as it takes the load.
            Vector3 elbow=Vector3.Lerp(wrist,shoulder,.43f)
                +new Vector3(side*(.27f+.044f*load),-.09f+.145f*load,-.071f)*span;
            Vector3 bend=(shoulder-wrist).normalized*span*.084f;
            if(articulated)
            {
                a=wrist+axis*Mathf.Min(62,span*.18f);
                b=shoulder+space.InverseTransformDirection(shell.right)*side*span*.19f
                    +new Vector3(0,-.075f,-.09f)*span;
                // Raised merus and pendant claw form an arch over each side
                // of the ridge. The elbow rolls down as the wrist advances.
                float arch=Mathf.SmoothStep(0,1,Mathf.InverseLerp(156,215,wrist.z));
                var crown=shoulder+new Vector3(side*89,64,-46-side*14);
                elbow=Vector3.Lerp(elbow,crown,arch);
                bend=Vector3.Lerp(bend,new Vector3(-side*21,3,12),arch);
                a=Vector3.Lerp(a,wrist+axis*44,arch);
                b=Vector3.Lerp(b,shoulder+new Vector3(side*38,21,-9),arch);
            }
            Vector3 up=space.InverseTransformDirection(leg?claw.forward:claw.up);
            for(int j=0;j<stations.Length;j++)
            {
                float t=stations[j],v0=t;
                Vector3 start=wrist,end=shoulder,c1=a,c2=b;
                if(articulated)
                {
                    if(t<.46f){v0=t/.46f;c2=elbow-bend;end=elbow;}
                    else{v0=(t-.46f)/.54f;start=elbow;c1=elbow+bend*(.54f/.46f);}
                }
                float u=1-v0;
                Vector3 p=start*(u*u*u)+c1*(3*u*u*v0)+c2*(3*u*v0*v0)+end*(v0*v0*v0);
                Vector3 tangent=(c1-start)*(u*u)+(c2-c1)*(2*u*v0)+(end-c2)*(v0*v0);
                if(articulated)tangent/=t<.46f?.46f:.54f;
                if(tangent.sqrMagnitude>.01f)axis=tangent.normalized;
                // Only the distant section curves into the overhead cloud
                // bank. Preserve the shared wrist spline in the playable area.
                if(articulated && t>.105f)
                {
                    float uSky=Mathf.InverseLerp(.105f,.39f,t);
                    p+=Vector3.up*(95*uSky*uSky);
                    if(uSky<1)axis=(tangent+Vector3.up*(190*uSky/(.285f*3))).normalized;
                }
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

        public void Harden(float beat,float growth,float seal=0)
        {
            if(chitin)chitin.SetVector("_Throb",new Vector4(beat,growth,0,seal));
        }

        public void BindShell(Texture2D mask)
        {
            if(!chitin)return;
            chitin.SetTexture("_Chips",mask);
            chitin.SetFloat("_Articulated",2);
        }

        public void Dispose()
        {
            Object.Destroy(arm);Object.Destroy(mesh);Object.Destroy(chitin);
        }
    }
}

