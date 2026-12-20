using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Crickykaiser
{
    // One reusable mesh per actor. A hard contact ejects a short crown of stones.
    internal sealed class FaultStone
    {
        const int Count=21;
        readonly Mesh mesh;
        readonly GameObject body;
        readonly List<Vector3> vertices=new List<Vector3>(Count*60);
        readonly List<Vector4> uv=new List<Vector4>(Count*60);
        readonly List<Color> colors=new List<Color>(Count*60);
        readonly List<int> indices=new List<int>(Count*60);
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
            vertices.Clear();uv.Clear();colors.Clear();indices.Clear();
            for(int j=0;j<Count;j++)
            {
                float t=age*(1.22f+.085f*(j%6)),a=j*2.4f;
                Vector3 dir=new Vector3(Cos(a),0,Sin(a));
                float h=t*(1-t)*(2.1f+.97f*(j%4));
                var p=origin+size*(dir*(.12f+Min(t,1)*(.96f+.26f*(j%7)))+Vector3.up*h);
                var q=Quaternion.AngleAxis(t*410+j*123,dir+Vector3.up);
                float r=size*(.066f+.029f*(j%5));
                CombatArt.Place(Relic.Shale,body.transform,p,q*Vector3.right*r,q*Vector3.forward*r,
                    q*Vector3.up*(r*1.25f),new Color(1,1,1,0),vertices,uv,colors,indices);
            }
            mesh.Clear();mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
        }
        public void Dispose(){Object.Destroy(mesh);Object.Destroy(body);}
    }
}
