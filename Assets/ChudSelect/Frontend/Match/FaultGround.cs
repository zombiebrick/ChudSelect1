using System.IO;
using UnityEngine;

namespace ChudSelect.Frontend
{
    // Arena-owned. Disconnecting or cycling the attacker must not remove a scar.
    sealed class FaultGround : System.IDisposable
    {
        const int Capacity=16;
        readonly Transform[] marks=new Transform[Capacity];
        readonly MeshRenderer[] surfaces=new MeshRenderer[Capacity];
        readonly float[] age=new float[Capacity];
        readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
        readonly Mesh mesh,tear;
        readonly MeshRenderer[] strips=new MeshRenderer[Capacity];
        readonly bool[] wards=new bool[Capacity];
        static readonly int Mode=Shader.PropertyToID("_Mode");
        readonly Material material;
        readonly Transform arena;
        static readonly int Age=Shader.PropertyToID("_Age");
        public FaultGround(Transform root)
        {
            arena=root;
            mesh=Load("FaultGround");
            tear=Load("FaultTear");
            material=new Material(Resources.Load<Shader>("FaultGroundFX"));
            material.SetTexture("_Forge",Resources.Load<Texture2D>("Kaiser/RoyalPatina"));
        }

        static Mesh Load(string key)
        {
            var data=Resources.Load<TextAsset>(key).bytes;
            using(var stream=new BinaryReader(new MemoryStream(data)))
            {
                int count=data.Length/16;
                var points=new Vector3[count];
                var uv=new Vector2[count];
                var indices=new int[count];
                for(int i=0;i<count;i++)
                {
                    points[i]=new Vector3(stream.ReadSingle(),stream.ReadSingle(),stream.ReadSingle());
                    uv[i]=new Vector2(stream.ReadSingle(),0);
                    indices[i]=i;
                }
                var mesh=new Mesh{name=key,vertices=points,uv=uv,triangles=indices};
                mesh.RecalculateNormals();
                
                mesh.RecalculateBounds();
                var bounds=mesh.bounds;
                bounds.Expand(new Vector3(0,2,0));
                mesh.bounds=bounds;
                return mesh;
            }
        }

        MeshRenderer Surface(Mesh model)
        {
            var obj=new GameObject(model.name){layer=arena.gameObject.layer};
            obj.transform.SetParent(arena,false);
            obj.AddComponent<MeshFilter>().sharedMesh=model;
            var surface=obj.AddComponent<MeshRenderer>();
            surface.sharedMaterial=material;
            surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            return surface;
        }

        public void Strike(Vector3 point,float yaw,Vector3 origin,bool ward)
        {
            point.y=origin.y=0;
            // Reopen an existing break under a repeated slam instead of layering
            // nearly coincident shadow casters. Prefer empty slots, then the oldest.
            int nearby=-1,free=-1,oldest=0;
            float nearest=1.5f*1.5f;
            for(int j=0;j<Capacity;j++)
            {
                if(!marks[j] || !marks[j].gameObject.activeSelf)
                {
                    if(free<0)free=j;
                    continue;
                }
                float d=(marks[j].position-point).sqrMagnitude;
                if(wards[j]==ward && d<nearest){nearby=j;nearest=d;}
                if(age[j]>age[oldest])oldest=j;
            }
            int i=nearby>=0?nearby:free>=0?free:oldest;
            
            if(!marks[i])
            {
                surfaces[i]=Surface(mesh);
                marks[i]=surfaces[i].transform;
            }
            wards[i]=ward;
            var offset=Vector3.up*(.015f+.0008f*i);
            marks[i].SetPositionAndRotation(point+offset,Quaternion.Euler(0,yaw+i*137.5f,0));
            marks[i].localScale=ward?new Vector3(1.43f,1.25f,1.43f):new Vector3(.47f,.94f,.47f);
            marks[i].gameObject.SetActive(true);
            var delta=point-origin;
            if(!ward && delta.sqrMagnitude>.0625f)
            {
                if(!strips[i])strips[i]=Surface(tear);
                var line=strips[i].transform;
                line.SetPositionAndRotation(origin+offset+Vector3.up*.004f,Quaternion.Euler(0,yaw,0));
                line.localScale=new Vector3(1.7f,1,SharedBattle.FaultLength*.25f);
                line.gameObject.SetActive(true);
            }
            else if(strips[i])strips[i].gameObject.SetActive(false);
            age[i]=0;
            UpdateSurface(i);
        }

        void UpdateSurface(int i)
        {
            props.SetFloat(Age,age[i]);
            props.SetFloat(Mode,wards[i]?1:0);
            surfaces[i].SetPropertyBlock(props);
            if(!strips[i] || !strips[i].gameObject.activeSelf)return;
            props.SetFloat(Mode,2);
            strips[i].SetPropertyBlock(props);
        }

        public void Tick(float dt)
        {
            for(int i=0;i<Capacity;i++)
            {
                if(!marks[i] || !marks[i].gameObject.activeSelf)continue;
                float before=age[i];
                age[i]+=dt;
                if(age[i]>=30){marks[i].gameObject.SetActive(false);
                    if(strips[i])strips[i].gameObject.SetActive(false);
                    continue;}
                // The surface is cold and motionless until healing starts.
                if(before>=3 && age[i]<20)continue;
                UpdateSurface(i);
            }
        }

        public void Dispose()
        {
            Object.Destroy(mesh);
            Object.Destroy(tear);
            Object.Destroy(material);
        }
    }
}

