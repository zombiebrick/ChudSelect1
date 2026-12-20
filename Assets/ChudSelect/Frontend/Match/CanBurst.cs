using UnityEngine;
using System.IO;

namespace ChudSelect.Frontend
{
    // Baked point caches from CanBurst.blend and MogAscension.blend.
    internal sealed class CanBurst
    {
        sealed class Cache
        {
            public readonly int[] indices;
            public readonly Vector3[][] samples;
            public readonly Color[] enamel;
            public readonly Vector4[] wear;
            public Cache(string resource)
            {
                using(var r=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Kaiser/"+resource).bytes)))
                {
                    int n=r.ReadInt32();
                    indices=new int[r.ReadInt32()];
                    samples=new Vector3[r.ReadInt32()][];
                    enamel=new Color[n];
                    wear=new Vector4[n];
                    for(int i=0;i<indices.Length;i++)indices[i]=r.ReadUInt16();
                    for(int i=0;i<n;i++)
                    {
                        enamel[i]=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        wear[i]=new Vector4(i*.017f%1,i*.043f%1,-1,1);
                    }
                    for(int j=0;j<samples.Length;j++)
                    {
                        var frame=samples[j]=new Vector3[n];
                        for(int i=0;i<n;i++)
                            frame[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    }
                }
            }
        }

        static Cache impact,ascension;
        readonly Cache bank;
        readonly bool wings;
        readonly Mesh mesh;
        readonly Material paint;
        readonly MeshRenderer surface;
        readonly Vector3[] points;
        Vector3 anchor;
        Quaternion facing;
        int serial;
        float last=-1;

        internal CanBurst(Transform parent,bool wings=false)
        {
            this.wings=wings;
            bank=wings?(ascension??(ascension=new Cache("MogAscension"))):(impact??(impact=new Cache("CanBurst")));
            points=new Vector3[bank.enamel.Length];
            var go=new GameObject(wings?"Crick • eighth seal":"Crick • shattered enamel"){layer=parent.gameObject.layer};
            go.transform.SetParent(parent,false);
            mesh=new Mesh{name=wings?"Eighth seal":"Shattered halo"};
            mesh.MarkDynamic();
            mesh.vertices=bank.samples[0];
            mesh.colors=bank.enamel;
            mesh.SetUVs(0,bank.wear);
            mesh.uv2=new Vector2[bank.enamel.Length];
            mesh.triangles=bank.indices;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            surface=go.AddComponent<MeshRenderer>();
            surface.sharedMaterial=paint=CombatArt.Paint(Motif.Batch);
            paint.SetColor("_Color",new Color(.54f,.62f,.72f,.9f));
            surface.receiveShadows=false;
            surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.enabled=false;
        }

        internal void Sample(Vector3 point,int hits,float age,Camera lens)
        {
            if(hits<=0 || age>=1 || age<0)
            {
                surface.enabled=false;
                last=-1;
                return;
            }
            if(hits!=serial || last<0 || age<last)
            {
                serial=hits;
                last=-1;
                anchor=point;
                surface.enabled=true;
                var view=lens?lens:Camera.main;
                facing=view?Quaternion.Euler(0,view.transform.eulerAngles.y,0):Quaternion.identity;
            }
            if(wings)
            {
                anchor=point;
                if(lens)facing=lens.transform.rotation;
                float opacity=Mathf.SmoothStep(0,1,age/.07f)*(1-Mathf.SmoothStep(0,1,(age-.78f)/.19f));
                paint.SetColor("_Color",new Color(.74f,.86f,.92f,.88f*opacity));
            }
            surface.transform.SetPositionAndRotation(anchor,facing);
            if(age==last)return;
            last=age;
            float f=age*(bank.samples.Length-1);
            int k=Mathf.Min((int)f,bank.samples.Length-2);
            var a=bank.samples[k];
            var b=bank.samples[k+1];
            for(int i=0;i<points.Length;i++)points[i]=Vector3.LerpUnclamped(a[i],b[i],f-k);
            mesh.vertices=points;
        }

        internal void Dispose()
        {
            if(surface)Object.Destroy(surface.gameObject);
            Object.Destroy(paint);
            Object.Destroy(mesh);
        }
    }
}
