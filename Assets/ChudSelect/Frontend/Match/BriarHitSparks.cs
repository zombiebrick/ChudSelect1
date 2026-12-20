using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // A single transient mesh for the whole match. Capture the visible victim
    // position at confirmation so movement and death cannot drag the sparks.
    sealed class BriarHitSparks
    {
        struct Burst
        {
            public Vector3 point;
            public float time,size,offset,angle;
            public bool canopy;
        }

        readonly Burst[] bursts=new Burst[32];
        readonly Dictionary<int,int> seen=new Dictionary<int,int>();
        readonly List<Vector3> points=new List<Vector3>(1024);
        readonly List<Color> colors=new List<Color>(1024);
        readonly List<int> indices=new List<int>(1536);
        readonly List<Vector3> uv=new List<Vector3>(128);
        Material paint;
        int next;
        Mesh mesh;
        MeshRenderer renderer;

        public void Sample(BattlePlayer p,Vector3 feet,float height,MatchParticles particles)
        {
            if(seen.TryGetValue(p.Id,out int serial) && serial==p.DamageSerial)return;
            seen[p.Id]=p.DamageSerial;
            if(p.DamageSerial==0 || p.LastBriar==BriarImpact.None)return;
            particles.Hit(p.LastBriar,feet+Vector3.up*(height*.51f),p.LastHeavy);
            if(p.LastBriar!=BriarImpact.Cut && p.LastBriar!=BriarImpact.Canopy)return;
            bursts[next]=new Burst{
                point=feet+Vector3.up*(.51f*height),
                offset=height*.29f,
                size=Clamp(height*.31f,.62f,1.26f)*(p.LastHeavy?1.28f:1),
                angle=(p.DamageSerial%2==0?.65f:-.62f)+.17f*Sin(p.Id*4.37f+p.DamageSerial),
                time=Time.unscaledTime,canopy=p.LastBriar==BriarImpact.Canopy
            };
            next=(next+1)%bursts.Length;
        }

        void Paint(Burst b,float t,Transform camera)
        {
            var center=b.point+(camera.position-b.point).normalized*b.offset;
            float scale=b.size*(.61f+1.16f*SmoothStep(0,1,t*3));
            int n=points.Count;
            for(int i=0;i<4;i++)
            {
                int x=i%2,y=i/2;
                points.Add(center+(camera.right*(2*x-1)+camera.up*(2*y-1))*scale);
                colors.Add(new Color(b.canopy?.75f:1.7f,1.7f,.56f,1-SmoothStep(0,1,t)));
                uv.Add(new Vector3(b.angle<0?1-x:x,y,(int)(b.canopy?Motif.Splinters:Motif.Cut)));
            }
            indices.Add(n);indices.Add(n+1);indices.Add(n+2);
            indices.Add(n+2);indices.Add(n+1);indices.Add(n+3);
        }

        public void Draw(Transform root,Transform camera,Material stroke)
        {
            uv.Clear();points.Clear();colors.Clear();indices.Clear();
            foreach(var b in bursts)
            {
                if(b.size==0)continue;
                float t=(Time.unscaledTime-b.time)/(b.canopy?.43f:.29f);
                if(t<1)Paint(b,t,camera);
            }
            if(points.Count==0){if(renderer)renderer.enabled=false;return;}
            if(!renderer)
            {
                var go=new GameObject("Sloan impact sparks"){layer=root.gameObject.layer};
                go.transform.SetParent(root,false);
                mesh=new Mesh{name="Briar impact"};
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                renderer=go.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                renderer.sharedMaterial=paint=CombatArt.Paint(Motif.Batch);
                renderer.sortingOrder=3;
            }
            var local=renderer.transform.worldToLocalMatrix;
            for(int i=0;i<points.Count;i++)points[i]=local.MultiplyPoint3x4(points[i]);
            mesh.Clear();mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
            renderer.enabled=true;
        }

        public void Dispose()
        {
            if(renderer)Object.Destroy(renderer.gameObject);
            if(mesh)Object.Destroy(mesh);
            if(paint)Object.Destroy(paint);
            seen.Clear();
            System.Array.Clear(bursts,0,bursts.Length);
        }
    }
}
