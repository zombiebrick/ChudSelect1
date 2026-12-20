using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    // Braided runners with curling shoots and paired leaves, one dynamic draw using the body's bark shader.
    // Extend the tips first, wind around the stone, then carry its full weight.
    sealed class BackTendrils
    {
        const int Rings=52, Sides=6, Roots=2, Strands=3, Fans=9;
        const int Wood=Roots*Strands*Rings*Sides, Count=Wood+Roots*Fans*6;
        readonly Transform root;
        readonly MeshRenderer renderer;
        readonly Vector3[] vertices=new Vector3[Count], normals=new Vector3[Count];
        readonly Vector3[] path=new Vector3[Rings];
        public readonly Mesh Mesh;

        public BackTendrils(Transform root, Material bark)
        {
            this.root=root;
            var go=new GameObject("Briar sling");
            go.transform.SetParent(root,false);
            renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=bark;
            renderer.enabled=false;
            Mesh=new Mesh { name="Back tendrils" };
            Mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=Mesh;
            var colors=new Color[Count];
            var indices=new int[Roots*Strands*(Rings-1)*Sides*6+Roots*Fans*18];
            var rest=new Vector3[Count];
            int p=0;
            for(int i=0;i<Wood;i++)
            {
                int ring=(i/Sides)%Rings,side=i%Sides;
                rest[i]=new Vector3(.37f,.026f*ring,side*.045f);
                colors[i]=Color.Lerp(new Color(.107f,.044f,.013f),new Color(.116f,.15f,.025f),
                    SmoothStep(0,1,(ring-9)/29f))*(side%2==0?1.2f:.72f);
                if(i/(Rings*Sides)%Strands!=0)colors[i]*=1.78f;
                if(ring==Rings-1)continue;
                int j=side==Sides-1?i+1-Sides:i+1;
                indices[p++]=i;indices[p++]=j;indices[p++]=j+Sides;
                indices[p++]=i;indices[p++]=j+Sides;indices[p++]=i+Sides;
            }
            Mesh.vertices=vertices;
            int[] faces={0,1,2,0,2,3,1,4,2,2,4,3,1,5,4,3,4,5};
            for(int i=Wood;i<Count;i+=6)
            {
                foreach(int index in faces)indices[p++]=i+index;
                for(int j=0;j<6;j++)
                {
                    rest[i+j]=new Vector3(.45f,.19f*j,.024f*i/6);
                    colors[i+j]=j==2 || j==4?new Color(.36f,.49f,.059f):
                        j==5?new Color(.54f,.69f,.12f):new Color(.045f,.23f,.054f);
                }
            }
            Mesh.colors=colors;
            Mesh.SetUVs(1,rest);
            Mesh.triangles=indices;
        }

        public void Draw(Transform chest,Transform blade,float phase,long tick)
        {
            if(phase<=0)
            {
                if(renderer.enabled)renderer.enabled=false;
                return;
            }
            renderer.enabled=true;
            for(int k=0;k<Roots;k++)
            {
                float growth=SmoothStep(0,1,(phase-k*.043f)/.31f);
                float side=1-2*k;
                var anchor=chest.TransformPoint(side*.198f,-.067f,-.122f);
                float reach=k==0?.26f:1.25f;
                var point=blade.TransformPoint(0,-.19f,reach);
                var guide=anchor+root.right*(side*.38f)+root.up*(.19f+.04f*Sin(tick*.096f))-.6f*root.forward;
                for(int j=0;j<Rings;j++)
                {
                    float u=j/(Rings-1f)*growth;
                    float t=Clamp01(u/.43f);
                    if(u<=.43f)
                        path[j]=Vector3.Lerp(Vector3.Lerp(anchor,guide,t),Vector3.Lerp(guide,point,t),t);
                    else
                    {
                        float coil=(u-.43f)/.57f;
                        float a=side*coil*2.52f*PI;
                        float radius=k==0?.41f:.48f;
                        path[j]=blade.TransformPoint(radius*Sin(a),-.19f*Cos(a),reach+coil*.51f);
                    }
                    path[j]=root.InverseTransformPoint(path[j]);
                    float wave=Sin(PI*Clamp01(u/.43f));
                    path[j]+=wave*(Vector3.right*(side*.125f*Sin(u*17+tick*.055f))+Vector3.up*(.14f*Cos(u*14+side)));
                }
                Vector3 normal=Vector3.up;
                for(int j=0;j<Rings;j++)
                {
                    Vector3 tangent=(path[Min(Rings-1,j+1)]-path[Max(j-1,0)]).normalized;
                    Vector3 binormal=Vector3.Cross(tangent,normal);
                    if(binormal.sqrMagnitude<.001f)binormal=Vector3.Cross(tangent,Vector3.right);
                    binormal.Normalize();
                    normal=Vector3.Cross(binormal,tangent);
                    float u=j/(Rings-1f);
                    float width=(.074f+.012f*Sin(j*.86f))*(1-SmoothStep(0,1,(u-.63f)/.37f))*growth;
                    for(int strand=0;strand<Strands;strand++)
                    {
                        float turn=side*(u*19+tick*.017f)+strand*PI;
                        var ray=normal*Cos(turn)+binormal*Sin(turn);
                        var offset=strand==0?Vector3.zero:ray*width*(.9f+.26f*Sin(13*u+strand));
                        float radius=width*(strand==0?1:.42f);
                        for(int m=0;m<Sides;m++)
                        {
                            int i=((k*Strands+strand)*Rings+j)*Sides+m;
                            float a=m*(PI*2/Sides)+.26f*turn;
                            normals[i]=normal*Cos(a)+binormal*Sin(a);
                            vertices[i]=path[j]+offset+radius*normals[i];
                        }
                    }
                    if(j<4 || (j-4)%5!=0)continue;
                    int leaf=(j-4)/5;
                    if(leaf>=Fans)continue;
                    int v=Wood+(k*Fans+leaf)*6;
                    float angle=leaf*2.4f+side+.27f*Sin(.07f*tick+leaf);
                    var shoot=normal*Cos(angle)+binormal*Sin(angle);
                    float unfold=SmoothStep(0,1,(growth-u)*3);
                    float length=(.22f+.11f*Cos(leaf*4))*unfold;
                    var stem=path[j]+shoot*width*.74f;
                    var axis=(shoot*.86f+tangent*.5f)*length;
                    var wing=Vector3.Cross(shoot,tangent)*(.27f*length);
                    var ridge=Vector3.Cross(shoot*.86f+tangent*.5f,Vector3.Cross(shoot,tangent)).normalized;
                    vertices[v]=stem;
                    vertices[v+1]=stem+axis*.46f+wing;
                    vertices[v+2]=stem+axis*.41f+ridge*length*.13f;
                    vertices[v+3]=stem+axis*.46f-wing;
                    vertices[v+4]=stem+axis*.77f+ridge*length*.09f;
                    vertices[v+5]=stem+axis+Vector3.up*(length*.17f);
                    for(int l=0;l<6;l++)normals[v+l]=ridge;
                }
            }
            Mesh.vertices=vertices;
            Mesh.normals=normals;
            Mesh.RecalculateBounds();
        }
    }
}

