using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ChudSelect
{
    // One mesh for all tufts. Bent, tapered blade silhouettes avoid transparent
    // overdraw. Only upload the cut timestamps when a swing touches a clump.
    sealed class ReedBeds
    {
        const int Count=1760, Blades=7, Vertices=5;
        readonly Mesh mesh=new Mesh {name="Salt sedge"};
        readonly Material mat;
        readonly List<Vector2> cuts=new List<Vector2>();
        readonly Vector2[] roots=new Vector2[Count];
        RatCombat last;
        int swing;
        public ReedBeds(Transform owner,Shader shader,float flip)
        {
            var rng=new System.Random(911);
            float Rand(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            var lamp=owner.Find("Fallow(Clone)/FirstLight");
            var positions=new List<Vector3>();
            var offsets=new List<Vector2>();
            var triangles=new List<int>();
            var paint=new List<Color>();
            for(int i=0;i<Count;i++)
            {
                float angle=i*2.39996f+Rand(-.044f,.044f);
                float r=21.65f*Mathf.Sqrt((i+.5f)/Count);
                Vector2 root=roots[i]=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*r;
                float lane=Mathf.Abs(root.x*flip-1.45f*Mathf.Sin(.33f*root.y));
                float bend=Mathf.Abs(root.y+2.2f+.88f*Mathf.Sin(.5f*root.x*flip))+.7f;
                float ring=Mathf.Abs(r-11-.7f*Mathf.Sin(.6f*root.x))+.42f;
                float h=Rand(.14f,.56f)*Mathf.Clamp(Mathf.Min(lane,Mathf.Min(bend,ring))-.69f,.075f,1);
                for(int j=0;j<Blades;j++)
                {
                    float x=Rand(-.23f,.23f), w=Rand(.012f,.039f), y=h*Rand(.52f,1.17f);
                    float tip=x+Rand(-.72f,.72f)*y;
                    float z=Rand(-.14f,.14f);
                    var c=Color.Lerp(new Color(.205f,.29f,.086f),new Color(.64f,.545f,.174f),Rand(0,1)).linear;
                    int n=positions.Count;
                    void Point(float u,float v,float brightness)
                    {
                        positions.Add(new Vector3(roots[i].x,.005f,roots[i].y));
                        offsets.Add(new Vector2(u,v));
                        cuts.Add(new Vector2(-100,z));
                        paint.Add(c*brightness);
                    }
                    Point(x-w,0,.27f); Point(x+w,0,.27f);
                    Point(Mathf.Lerp(x,tip,.33f)-w*.6f,y*.63f,.93f);
                    Point(Mathf.Lerp(x,tip,.33f)+w*.6f,y*.63f,.93f);
                    Point(tip,y,1.7f);
                    triangles.AddRange(new[]{n,n+2,n+1,n+1,n+2,n+3,n+2,n+4,n+3});
                }
            }
            mesh.SetVertices(positions);
            mesh.SetUVs(0,offsets);
            mesh.SetUVs(1,cuts);
            mesh.SetColors(paint);
            mesh.SetTriangles(triangles,0);
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(48,3,48));
            var go=new GameObject("Salt sedge");
            go.transform.SetParent(owner,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=mat=new Material(shader);
            if(lamp) mat.SetVector("_Lamp",lamp.position);
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }

        public void Sample(RatCombat kit,Vector3 pos)
        {
            mat.SetVector("_Walker",pos);
            bool reset=last!=kit;
            if(!reset && swing==kit.SwingIndex) return;
            last=kit;
            swing=kit.SwingIndex;
            bool changed=false;
            for(int i=0;i<Count;i++)
            {
                var delta=roots[i]-kit.Position;
                float distance=delta.magnitude;
                bool cut=swing>0 && distance<=6.4f && Vector2.Dot(delta,kit.Facing)>=.22f*distance;
                if(!reset && !cut) continue;
                int first=i*Blades*Vertices;
                for(int j=first;j<first+Blades*Vertices;j++)
                    cuts[j]=new Vector2(cut?Time.time:-100,cuts[j].y);
                changed=true;
            }
            if(changed) mesh.SetUVs(1,cuts);
        }
        public void Dispose()
        {
            Object.Destroy(mat);
            Object.Destroy(mesh);
        }
    }
}
