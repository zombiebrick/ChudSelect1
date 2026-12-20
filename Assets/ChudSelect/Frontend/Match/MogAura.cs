using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    internal sealed class MogAura : System.IDisposable
    {
        readonly struct Anchors
        {
            public readonly Transform rig,helm,chest,left,right,crown;
            public Anchors(Transform root)
            {
                rig=root;helm=chest=left=right=crown=null;
                foreach(var part in root.GetComponentsInChildren<Transform>(true))
                    switch(part.name)
                    {
                        case "Helm":helm=part;break;
                        case "Chest":chest=part;break;
                        case "Guard-1":left=part;break;
                        case "Guard1":right=part;break;
                        case "Eclipse":crown=part;break;
                    }
            }
        }
        readonly List<Anchors> rigs=new List<Anchors>(3);
        readonly List<Vector3> points=new List<Vector3>(1024);
        readonly List<Vector4> ink=new List<Vector4>(1024);
        readonly List<Vector2> offsets=new List<Vector2>(1024);
        readonly List<Color> colors=new List<Color>(1024);
        readonly List<int> indices=new List<int>(2048);
        readonly Mesh mesh;
        readonly Material material;
        readonly MeshRenderer surface;
        readonly Transform space;
        static readonly Vector3 Up=Vector3.up;
        static readonly Color Cyan=new Color(.045f,.56f,.98f);
        static readonly Color Snow=new Color(.46f,.92f,1);
        Matrix4x4 local;
        float age,size;
        readonly MeshRenderer crown;
        readonly Camera lens;
        readonly CanBurst wings;
        readonly Material enamel;
        readonly Mesh coronet;

        // Blender export. All lancets, filigree, rails and gradients are baked.
        static Mesh LoadCrown()
        {
            var bank=Resources.Load<TextAsset>("Kaiser/CrownMarch");
            using(var input=new System.IO.BinaryReader(new System.IO.MemoryStream(bank.bytes)))
            {
                int count=input.ReadInt32();
                int[] faces=new int[input.ReadInt32()];
                var positions=new Vector3[count];
                var tint=new Color[count];
                var wear=new List<Vector4>(count);
                for(int i=0;i<count;i++)
                {
                    var v=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                    positions[i]=v;
                    tint[i]=new Color(input.ReadSingle(),input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                    wear.Add(new Vector4(v.x/4.5f,v.z/4.5f,-2,1));
                }
                for(int i=0;i<faces.Length;i++)faces[i]=input.ReadUInt16();
                var result=new Mesh{name="Crown of Twelve",vertices=positions,colors=tint,triangles=faces};
                result.SetUVs(0,wear);
                result.uv2=new Vector2[count];
                result.UploadMeshData(true);
                return result;
            }
        }

        public MogAura(Transform root,Camera camera=null)
        {
            lens=camera?camera:Camera.main;
            wings=new CanBurst(root,true);
            foreach(Transform child in root)
                if(child.name=="Iron Warden")rigs.Add(new Anchors(child));
            var go=new GameObject("Mog • winter corona"){layer=root.gameObject.layer};
            space=go.transform;
            space.SetParent(root,false);
            mesh=new Mesh{name="Hoarfrost filaments"};
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            surface=go.AddComponent<MeshRenderer>();
            surface.enabled=false;
            surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.receiveShadows=false;
            material=new Material(Resources.Load<Shader>("MogAurora"));
            CombatArt.Bind(material);
            surface.sharedMaterial=material;
            var seal=new GameObject("Mog • Crown of Twelve"){layer=root.gameObject.layer};
            seal.transform.SetParent(root,false);
            seal.transform.localScale=Vector3.one*(SharedBattle.AuraRadius/4.5f);
            coronet=LoadCrown();
            seal.AddComponent<MeshFilter>().sharedMesh=coronet;
            crown=seal.AddComponent<MeshRenderer>();
            crown.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            crown.receiveShadows=false;
            enamel=CombatArt.Paint(Motif.Batch);
            crown.sharedMaterial=enamel;
            crown.enabled=false;
        }

        public void Dispose()
        {
            wings.Dispose();
            if(space)Object.Destroy(space.gameObject);
            if(crown)Object.Destroy(crown.gameObject);
            Object.Destroy(coronet);
            Object.Destroy(enamel);
            Object.Destroy(material);
            Object.Destroy(mesh);
        }

        public void Sample(BattlePlayer p,Vector3 bell,Vector3 shaft,float dt)
        {
            // Follow the moving ferrule throughout the final second of the eighth beat.
            float rise=1-p.FlexTicks/60f;
            wings.Sample(bell-shaft*(.86f*(1-Mathf.SmoothStep(0,1,rise/.44f))),p.Divine && p.Hp>0?1:0,rise,lens);
            this.crown.enabled=p.AuraTicks>0 && p.Hp>0;
            if(this.crown.enabled)
            {
                Vector3 center=space.parent.position;
                center.y=.11f;
                this.crown.transform.SetPositionAndRotation(center,Quaternion.Euler(0,-p.AuraTicks*.5f,0));
                enamel.SetColor("_Color",new Color(1,1,1,Clamp01(p.AuraTicks/14f)));
            }
            if((!p.Divine && !p.CanFlex)||p.Hp<=0||p.ClashTicks>0)
            {
                surface.enabled=false;
                age=0;
                return;
            }
            age+=Max(0,dt);
            local=space.worldToLocalMatrix;
            points.Clear();ink.Clear();offsets.Clear();colors.Clear();indices.Clear();
            Anchors a=default;
            foreach(var candidate in rigs)
                if(candidate.rig&&candidate.rig.gameObject.activeInHierarchy){a=candidate;break;}
            var body=space.parent;
            size=a.rig?Abs(a.rig.lossyScale.x):1;
            Vector3 f=Quaternion.Euler(0,p.Yaw,0)*Vector3.forward;
            Vector3 side=Vector3.Cross(Up,f);
            Vector3 chest=a.chest?a.chest.position:body.position+Up*2.4f*size;
            Vector3 head=a.helm?a.helm.position:chest+Up*.7f*size;
            Vector3 spine=(head-chest).normalized;
            Vector3 crown=a.crown?a.crown.position:head-f*.64f*size;
            float surge=Sin(PI*Clamp01(p.FlexTicks/(float)SharedBattle.FlexDuration));
            float power=(p.Divine?.95f:.34f)+surge*.51f;
            float pulse=.88f+.12f*Sin(age*4.2f);
            int cutAge=p.MaceFrame-p.MaceContact;
            float hit=p.MaceFrame<0?0:Clamp01(1-Abs(cutAge)/10f);
            float heat=power*(pulse+.55f*hit)*(p.Divine && p.FlexTicks<60 && p.CanHits<3?.17f:.56f);
            var axis=shaft.sqrMagnitude>.5f?shaft.normalized:f;
            var cross=Vector3.Cross(axis,Abs(axis.y)>.94f?side:Up).normalized;
            var normal=Vector3.Cross(cross,axis);

            // The mace is a rigid volume. Flames start along the metal flanges
            // and spiral around the shaft even when the player stands still.
            Card(bell,1.63f,1.63f,0,2,Cyan,.44f*heat,0);
            for(int j=0;j<9;j++)
            {
                float phase=age*2.34f+j*2.39996f;
                var ray=cross*Cos(phase)+normal*Sin(phase);
                var at=bell+size*(ray*.52f+axis*((j%3-1)*.45f));
                float breath=Repeat(age*.89f+j*.38197f,1);
                float lift=.46f+.67f*breath;
                Card(at+Up*(size*.63f*breath),.34f,lift,.35f*Sin(phase),3,Cyan,
                    heat*.87f*Sin(PI*breath),phase*2);
                if(j%3==0)Card(at,.38f,.57f,phase,1,Snow,.73f*heat,0);
            }
            Card(bell+axis*(size*.55f),.94f,1.12f,age*.38f,1,Snow,heat,0);
            if(p.Divine)
            {
                // A triplet of offset claw marks wraps the head and trails onto the haft.
                for(int n=0;n<3;n++)
                    Arc(bell,axis,cross,normal,.73f+n*.043f,.115f,age*5.3f+n*.26f,
                        -1.48f+n*.195f,.8f+n*.195f,heat*.86f);
                Card(chest-f*(.43f*size),2.51f,2.75f,0,2,Cyan,.17f*power,0);
                for(int j=0;j<2;j++)
                {
                    float rot=age*1.68f+PI*j;
                    Arc(chest,Up,side,f,1.34f,.134f,rot,-1.66f,.87f,power*.67f);
                }
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                var joint=sign<0?a.left:a.right;
                var shoulder=joint?joint.position:chest+side*(sign*.88f*size);
                var outward=(shoulder-chest).normalized;
                Card(shoulder+outward*(size*.32f),.87f,.92f,0,2,Cyan,.12f*power,0);
                for(int j=0;j<5;j++)
                {
                    float phase=age*(.64f+.031f*j)+j*.217f+sign*.31f;
                    float u=Repeat(phase,1);
                    var mid=shoulder+size*(outward*(.35f+.61f*u)+Up*(.34f+.94f*u)-f*(.18f+.42f*u));
                    Card(mid,.25f+.13f*(1-u),.45f+u*.81f,-sign*(.22f+.29f*u),3,
                        j%2==0?Cyan:Snow,.26f*power*Sin(u*PI),phase*7);
                    Card(mid+Up*(.46f*size),.045f,.19f,-sign*.44f,1,Snow,power*Sin(PI*u),0);
                }
            }
            // Gold halo stays readable under the cold tips. Track its actual
            // transform through the overhead windup, impact and kneel.
            var lateral=a.right&&a.left?(a.right.position-a.left.position).normalized:side;
            int count=p.Divine?7:3;
            for(int i=0;i<count;i++)
            {
                float theta=(i/(float)(count-1)-.5f)*2.62f;
                float flash=Pow(.5f+.5f*Cos(age*4.5f-theta*3),4);
                Vector3 dir=lateral*Sin(theta)+spine*Cos(theta);
                var at=p.Divine?crown+dir*(1.39f*size):head+dir*(.57f*size);
                Card(at,.27f+.26f*flash,.45f+.65f*flash,-theta,1,Snow,power*(.16f+.43f*flash),0);
                if(p.Divine)Card(at,.51f,.62f,0,2,Cyan,power*.42f,0);
            }
            mesh.Clear();
            mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetUVs(0,ink);mesh.SetUVs(1,offsets);
            mesh.SetTriangles(indices,0);
            var bounds=mesh.bounds;
            bounds.Expand(6*size);
            mesh.bounds=bounds;
            surface.enabled=true;
        }

        void Arc(Vector3 center,Vector3 axis,Vector3 x,Vector3 y,float radius,float width,
            float angle,float low,float high,float strength)
        {
            const int segments=18;
            for(int j=0;j<=segments;j++)
            {
                float t=j/(float)segments,theta=angle+t*3.89f;
                var radial=x*Cos(theta)+y*Sin(theta);
                var mid=center+size*(axis*Lerp(low,high,t)+radial*(radius+.16f*Sin(t*PI)));
                var edge=(axis+.46f*radial)*(size*width);
                if(j>0)Face(points.Count-2);
                Point(mid-edge,Vector2.zero,-1,t*2-1,0,Cyan,strength,angle);
                Point(mid+edge,Vector2.zero,1,t*2-1,0,Cyan,strength,angle);
            }
        }

        void Card(Vector3 at,float w,float h,float rotation,int shape,Color color,float strength,float phase)
        {
            if(strength<.005f)return;
            var dx=new Vector2(Cos(rotation),Sin(rotation));
            var dy=new Vector2(-dx.y,dx.x);
            Face(points.Count);
            for(int v=-1;v<=1;v+=2)
                for(int u=-1;u<=1;u+=2)
                    Point(at,size*(dx*(w*u)+dy*(h*v)),u,v,shape,color,strength,phase);
        }

        void Point(Vector3 at,Vector2 offset,float x,float y,int mode,Color color,float strength,float phase)
        {
            points.Add(local.MultiplyPoint3x4(at));
            offsets.Add(offset);
            ink.Add(new Vector4(x,y,mode,phase));
            color.a=strength;
            colors.Add(color);
        }

        void Face(int n)
        {
            indices.Add(n);indices.Add(n+1);indices.Add(n+2);
            indices.Add(n+2);indices.Add(n+1);indices.Add(n+3);
        }
    }
}

