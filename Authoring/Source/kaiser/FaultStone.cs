using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Crickykaiser
{
    // One reusable mesh per actor. A hard contact ejects a short crown of stones.
    internal sealed class FaultStone
    {
        const int Count=21;
        readonly Mesh mesh;
        readonly GameObject body;
        readonly Vector3[] vertices=new Vector3[Count*6];
        readonly Vector3[] shape={Vector3.up,Vector3.right,Vector3.forward,Vector3.left,Vector3.back,Vector3.down};
        Vector3 origin;
        float age=1,size;
        public FaultStone(Transform parent,Material material)
        {
            body=new GameObject("Fault Line • stone");
            body.transform.SetParent(parent,false);
            mesh=new Mesh{name="Fracture"};
            mesh.MarkDynamic();
            body.AddComponent<MeshFilter>().sharedMesh=mesh;
            body.AddComponent<MeshRenderer>().sharedMaterial=material;
            var colors=new Color[vertices.Length];
            var indices=new int[24*Count];
            for(int j=0;j<Count;j++)
            {
                int start=j*6;
                for(int i=0;i<6;i++)colors[start+i]=i==0?new Color(.32f,.29f,.21f):new Color(.088f,.08f,.062f);
                for(int i=0;i<4;i++)
                {
                    int t=j*24+i*6;
                    indices[t]=start;indices[t+1]=start+1+(i+1)%4;indices[t+2]=start+1+i;
                    indices[t+3]=start+5;indices[t+4]=indices[t+2];indices[t+5]=indices[t+1];
                }
            }
            mesh.vertices=vertices;mesh.colors=colors;mesh.triangles=indices;
            body.SetActive(false);
        }
        public void Strike(Vector3 point,float radius)
        {
            origin=point;age=0;size=Clamp(radius*.26f,.78f,1.8f);
            body.SetActive(true);
        }
        public void Tick(float dt)
        {
            if(age>=1)return;
            age+=dt;
            if(age>=1){body.SetActive(false);return;}
            for(int j=0;j<Count;j++)
            {
                float t=age*(1.22f+.085f*(j%6)),a=j*2.4f;
                Vector3 dir=new Vector3(Cos(a),0,Sin(a));
                float h=t*(1-t)*(2.1f+.97f*(j%4));
                var p=origin+size*(dir*(.12f+Min(t,1)*(.96f+.26f*(j%7)))+Vector3.up*h);
                var q=Quaternion.AngleAxis(t*410+j*123,dir+Vector3.up);
                float r=size*(.066f+.029f*(j%5));
                for(int i=0;i<6;i++)
                    vertices[j*6+i]=body.transform.InverseTransformPoint(p+q*shape[i]*(i==0?r*1.75f:r));
            }
            mesh.vertices=vertices;mesh.RecalculateBounds();mesh.RecalculateNormals();
        }
        public void Dispose()=>Object.Destroy(mesh);
    }
}
