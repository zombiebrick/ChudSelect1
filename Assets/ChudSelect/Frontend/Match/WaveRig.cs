using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // The bind basis is world-aligned, with Blender bone heads as pivots.
    // Mesh, indexed triangles and skin weights are shared by all waves.
    sealed class WaveSkin
    {
        public readonly Mesh Mesh;
        readonly string[] names;
        readonly int[] parents;
        readonly Vector3[] heads;

        public WaveSkin(string path)
        {
            using var r=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("AramProps/"+path).bytes));
            int count=r.ReadInt32(),triangles=r.ReadInt32(),joints=r.ReadInt32();
            Vector3 Point()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            names=new string[joints]; parents=new int[joints];heads=new Vector3[joints];
            var bind=new Matrix4x4[joints];
            for(int i=0;i<joints;i++)
            {
                names[i]=r.ReadString();
                parents[i]=r.ReadInt32();
                heads[i]=Point();
                bind[i]=Matrix4x4.Translate(-heads[i]);
            }
            var points=new Vector3[count];
            var colors=new Color32[count];
            var weights=new BoneWeight[count];
            for(int i=0;i<count;i++)
            {
                points[i]=Point();
                colors[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                colors[i].a=(byte)(32+colors[i].a*223/255);
                weights[i]=new BoneWeight{
                    boneIndex0=r.ReadByte(),boneIndex1=r.ReadByte(),boneIndex2=r.ReadByte(),boneIndex3=r.ReadByte(),
                    weight0=r.ReadSingle(),weight1=r.ReadSingle(),weight2=r.ReadSingle(),weight3=r.ReadSingle()};
            }
            var indices=new int[triangles*3];
            for(int i=0;i<indices.Length;i++)indices[i]=r.ReadUInt16();
            Mesh=new Mesh{name=path,vertices=points,colors32=colors,triangles=indices,bindposes=bind,boneWeights=weights};
            Mesh.RecalculateNormals();
            if(path=="Chuddle2") Polish(points,indices);
            // Paint lichen in bind space, so it stays on the masonry during a swing.
            if(path=="Knight2")
            {
                var normals=Mesh.normals;
                for(int i=0;i<count;i++)
                {
                    var c=colors[i];
                    if(c.a<240 || c.r<52 || c.g>c.r*.78f)continue;
                    var v=points[i];
                    float u=v.x*4+v.z*2, w=v.y*4-v.z*3;
                    float growth=.65f*PerlinNoise(u+20,w+12)+.35f*PerlinNoise(u*5,w*5)+.17f*normals[i].y;
                    float moss=SmoothStep(0,.94f,InverseLerp(.52f,.72f,growth));
                    var paint=Color.Lerp(c,new Color(.22f,.33f,.083f)*(.86f+PerlinNoise(u*12,w*12)),moss);
                    paint.a=c.a/255f;
                    colors[i]=paint;
                }
                Mesh.colors32=colors;
            }
            Mesh.UploadMeshData(true);
        }

        // Project the original Chuddle portrait in bind space. The painted head
        // is turned in its source photo, so each half needs its own eye spacing.
        // Store coverage alongside UVs to keep the decal off claws and feelers.
        static Vector3 Face(Vector3 p)
        {
            float x=p.x, w=Abs(x), h=p.y;
            float first=x<0?46:26, second=x<0?145:88;
            float dx=first*Clamp01(w/.045f)+second*Max(0,w-.045f)/.273f;
            float lips=InverseLerp(.84f,.63f,h);
            float u=314+Sign(x)*Lerp(dx,w*(x<0?606:457),lips);
            float v=h<.62f?Lerp(462,371,InverseLerp(.37f,.62f,h)):
                h<.74f?Lerp(371,291,InverseLerp(.62f,.74f,h)):
                h<.915f?Lerp(291,171,InverseLerp(.74f,.915f,h)):
                Lerp(171,12,InverseLerp(.915f,1.207f,h));
            v-=x*80;
            float mask=InverseLerp(.648f,.797f,p.z)*InverseLerp(.399f,.316f,w)*
                InverseLerp(.398f,.473f,h)*InverseLerp(1.212f,1.103f,h);
            if(x>0)mask*=InverseLerp(.36f,.282f,x);
            // Use the face region of the supplied 664 x 659 PNG directly.
            const float scale=253f/512;
            return new Vector3((353+scale*u)/664,1-(223+scale*v)/659,mask);
        }

        void Polish(Vector3[] points,int[] triangles)
        {
            int n=points.Length;
            var uv=new System.Collections.Generic.List<Vector3>(n);
            foreach(var point in points)uv.Add(Face(point));
            Mesh.SetUVs(0,uv);
            // Bilateral normal smoothing keeps hard plate rims and finger tips.
            // The renderer skins these normals together with the positions.
            var normals=Mesh.normals;
            var sum=new Vector3[n];
            void Edge(int i,int j)
            {
                float dot=Vector3.Dot(normals[i],normals[j]);
                float w=InverseLerp(.44f,.95f,dot);
                sum[i]+=normals[j]*w;
                sum[j]+=normals[i]*w;
            }
            for(int pass=0;pass<2;pass++)
            {
                for(int i=0;i<n;i++)sum[i]=normals[i]*7;
                for(int j=0;j<triangles.Length;j+=3)
                {
                    int a=triangles[j],b=triangles[j+1],c=triangles[j+2];
                    Edge(a,b);Edge(b,c);Edge(c,a);
                }
                for(int i=0;i<n;i++)normals[i]=sum[i].normalized;
            }
            Mesh.normals=normals;
        }
        public WaveRig Spawn(Transform root,Material mat)
        {
            var bones=new Transform[names.Length];
            for(int i=0;i<bones.Length;i++)
            {
                int j=parents[i];
                var bone=bones[i]=new GameObject(names[i]).transform;
                bone.SetParent(j<0?root:bones[j],false);
                bone.localPosition=heads[i]-(j<0?Vector3.zero:heads[j]);
            }
            var skin=root.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=Mesh;skin.sharedMaterial=mat;skin.bones=bones;
            skin.rootBone=root;skin.localBounds=new Bounds(Vector3.up,Vector3.one*3.8f);
            return new WaveRig(bones,names);
        }
    }
    sealed class WaveRig
    {
        readonly Transform[] bones;
        readonly string[] names;
        readonly Vector3 origin;
        readonly bool crab;
        float stride,phase,clock,attack=1,previous;
        bool reverse;

        public WaveRig(Transform[] bones,string[] names)
        {
            this.bones=bones;this.names=names;
            crab=names[0]=="Root";
            origin=bones[0].localPosition;
            phase=clock=Repeat(bones[0].GetInstanceID()*.331f,PI*2);
        }
        static float Ease(float t,float start,float end)=>SmoothStep(0,1,InverseLerp(start,end,t));
        public void Pose(float dt,float speed,float windup,float death=0)
        {
            if(windup>previous+.05f)
            {
                reverse=!reverse;
                attack=0;
            }
            previous=windup;
            attack=Min(1,attack+dt/(crab?.48f:.59f));
            stride=MoveTowards(stride,Clamp01(speed/6),dt*8);
            clock=Repeat(clock+dt*2.7f,2*PI);
            phase=Repeat(phase+dt*stride*(crab?21.5f:17.2f),PI*2);
            float draw=Ease(attack,0,.19f)*(1-Ease(attack,.19f,.36f));
            float snap=Ease(attack,.19f,.365f)*(1-Ease(attack,.42f,1));
            // Chuddle crabs rear up before the pinch and scuttle with a sideways sway.
            float rear=crab?draw*(1-death):0;
            float sway=crab?Sin(phase*.5f)*stride*(1-death):0;
            // Death: legs curl in, claws fall slack and the feelers droop.
            float curl=SmoothStep(0,1,death);
            if(death>0){stride*=1-curl;draw*=1-curl;snap*=1-curl;}
            float swing=Sin(phase)*stride,breath=Sin(clock);
            float rise=Sin(phase*2)*stride;
            float drop=crab?0:.032f+stride*(.044f+.025f*Cos(phase*2))+.046f*draw;
            bones[0].localPosition=origin+(crab
                ?new Vector3(.034f*swing+.05f*sway,.022f*breath+.023f*rise+.055f*draw+.07f*rear,.23f*snap-.073f*draw)
                :new Vector3(.04f*swing,-drop,.123f*snap-.063f*draw));
            for(int i=0;i<bones.Length;i++)
            {
                string id=names[i];
                int end=id.Length-1;
                bool leg=crab && char.IsDigit(id[end]);
                float side=id[leg?end-1:end]=='L'?1:-1;
                float s=swing*side;
                float jab=(reverse?1:-1)==side?1:.44f;
                Vector3 pose=Vector3.zero;
                switch(id)
                {
                    case "root":break;
                    case "spine":
                        pose=new Vector3(3+5*stride+1.5f*breath-9*draw+16*snap,
                            -11*swing+19*draw-26*snap,-3*swing+6*draw);break;
                    case "head":pose=new Vector3(-3-4*stride+2*breath+5*draw-10*snap,
                        9*swing+6*Cos(clock)-17*draw+18*snap,2*swing);break;
                    case "cloak":pose=new Vector3(9+17*stride+4*Sin(clock)+5*rise-12*snap,9*swing,2*breath);break;
                    case "plume":pose=new Vector3(5*breath+8*rise+16*draw-22*snap,14*swing,7*Sin(clock));break;
                    case "arm.L":pose=new Vector3(14*s-7-22*draw+13*snap,7,7+8*draw);break;
                    case "arm.R":pose=new Vector3(21*s-48*draw-39*snap,-18-27*draw+46*snap,-9-22*draw);break;
                    case "forearm.L":pose=new Vector3(-8-9*s-10*draw,-8,0);break;
                    case "forearm.R":pose=new Vector3(-6-8*s-27*draw+38*snap,-8+7*s+16*snap,0);break;
                    case "aegis":pose=new Vector3(12+9*draw,3*breath,-6+7*swing);break;
                    case "sword":
                        pose=new Vector3(8+3*breath-13*draw+(reverse?52:34)*snap,
                            -11*draw+27*snap,(reverse?-48:28)*snap);break;
                    case "thigh.L":case "thigh.R":case "shin.L":case "shin.R":case "foot.L":case "foot.R":
                        // Plan the soles first. The stance foot travels backwards as
                        // the body advances, then lifts and comes forward in swing.
                        float lift=Max(0,Cos(phase)*side)*stride;
                        float forward=.307f*s+.124f*(side>0?snap:0)-.102f*snap+.063f*draw;
                        float height=.616f-drop-.171f*lift;
                        float distance=Clamp(Sqrt(forward*forward+height*height),.127f,.631f);
                        const float a=.3458f,b=.2892f;
                        float hip=13.16f-Rad2Deg*(Atan2(forward,height)+Acos(Clamp((a*a+distance*distance-b*b)/(2*a*distance),-1,1)));
                        float knee=180-Rad2Deg*Acos(Clamp((a*a+b*b-distance*distance)/(2*a*b),-1,1))-28.41f;
                        pose.x=id[0]=='t'?hip:id[0]=='s'?knee:-hip-knee-13*lift;
                        break;
                    case "Root":pose=new Vector3(1.3f*breath+4*snap-6*draw-9*rear,3*swing+7*(reverse?1:-1)*snap,2*swing+5*sway);break;
                    case "ClawL":case "ClawR":
                        pose=new Vector3(-6-4*breath+5*s-29*draw*jab-14*snap*jab-18*rear*jab+34*curl,
                            side*(7+13*draw-32*snap*jab+10*rear-12*curl),side*(3+6*s+14*curl));break;
                    case "HandL":case "HandR":pose=new Vector3(5*s+7*breath-21*draw+18*snap,side*(7*draw-9*snap),side*17*draw);break;
                    case "NipL":case "NipR":pose.y=side*(-8-5*breath-20*draw+17*snap);break;
                    case "AntennaL":case "AntennaR":pose=new Vector3(5*breath-13*snap+40*curl,side*(6*Sin(clock)*(1-curl)+17*draw),side*(5*breath+5*s));break;
                    case "TipL":case "TipR":pose=new Vector3(7*Sin(clock+.4f)+6*rise,side*14*Sin(clock+.72f),side*(12*draw-14*snap));break;
                    case "Jaw":pose.x=1+1.7f*breath+16*draw+4*snap;break;
                    default:
                        if(!leg)break;
                        float step=phase+(id[end]-'0')*PI+(side>0?PI:0);
                        float travel=Sin(step)*stride;
                        float up=Max(0,Cos(step))*stride;
                        float push=side*(travel*21+8*snap);
                        float fold=side*(24*up+5*draw-3*rise+55*curl);
                        pose=id[0]=='L'?new Vector3(0,-push,fold):new Vector3(4*travel,-push*.48f,-fold*1.34f);
                        break;
                }
                bones[i].localRotation=Quaternion.Euler(pose);
            }
        }
    }
}
