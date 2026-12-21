using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    sealed partial class TitanCourt
    {
        // The simulation clock keeps the flutter still during pause, including bridge captures.
        // A single pooled draw covers every party member. Each landing samples the current cut.
        const int LeafCount=96;
        struct Footprint
        {
            public BattlePlayer owner;
            public Vector3 last;
            public float travel;
        }
        struct LooseLeaf
        {
            public int born;
            public Vector3 origin,drift;
            public float span,phase,flight,lift;
        }
        readonly Footprint[] prints=new Footprint[16];
        readonly LooseLeaf[] litter=new LooseLeaf[LeafCount];
        readonly Vector3[] leafPoints=new Vector3[LeafCount*4],leafNormals=new Vector3[LeafCount*4];
        int leafTick=int.MinValue,nextLeaf;
        Mesh leafMesh;
        Material leafPaint;
        MeshRenderer leafDraw;

        void BuildWake()
        {
            var go=new GameObject("Maple • step scatter");
            go.transform.SetParent(root,false);
            leafMesh=new Mesh{name="Turning leaves"};
            leafMesh.MarkDynamic();
            var uv=new Vector2[LeafCount*4];
            var colors=new Color[LeafCount*4];
            var indices=new int[LeafCount*6];
            for(int i=0;i<LeafCount;i++)
            {
                int n=4*i,j=6*i;
                uv[n]=Vector2.zero;uv[n+1]=Vector2.up;uv[n+2]=Vector2.one;uv[n+3]=Vector2.right;
                indices[j]=n;indices[j+1]=n+1;indices[j+2]=n+2;
                indices[j+3]=n;indices[j+4]=n+2;indices[j+5]=n+3;
                Color dye=Color.Lerp(new Color(.55f,.11f,.035f),new Color(1,.94f,.7f),Repeat(i*.618f,1));
                for(int k=0;k<4;k++)colors[n+k]=dye;
            }
            leafMesh.vertices=leafPoints;leafMesh.uv=uv;leafMesh.colors=colors;leafMesh.triangles=indices;
            go.AddComponent<MeshFilter>().sharedMesh=leafMesh;
            leafPaint=new Material(Resources.Load<Shader>("Titan/Maple"));
            leafPaint.SetTexture("_Leaf",Resources.Load<Texture2D>("Titan/October"));
            leafPaint.SetFloat("_Wake",1);
            leafPaint.SetColor("_Tint",Color.white);
            leafDraw=go.AddComponent<MeshRenderer>();
            leafDraw.sharedMaterial=leafPaint;
            leafDraw.shadowCastingMode=ShadowCastingMode.Off;
            leafDraw.enabled=false;
        }

        void Stir(BattlePlayer player,ref Footprint foot,int dt)
        {
            var here=new Vector3(player.X,0,player.Z);
            var step=here-foot.last;
            bool reset=foot.owner!=player || dt<=0 || dt>18;
            foot.owner=player;foot.last=here;
            float d=step.magnitude;
            if(reset || player.Hp<=0 || player.Y>.22f || d>dt*.57f ||
                Abs(player.Deck-b.ScarHeight(here.x,here.z))>.4f)
            {
                foot.travel=0;
                return;
            }
            if(d<.001f)return;
            bool avenue=here.z> -19 && here.z< -4 && Abs(here.x)<7.5f;
            bool grove=Abs(here.x)<22 && here.z> -17 && here.z<21;
            if(!avenue && !grove)return;
            foot.travel+=d;
            float stride=avenue?.93f:1.26f;
            if(foot.travel<stride)return;
            foot.travel%=stride;
            var forward=step/d;
            var cross=Vector3.Cross(Vector3.up,forward);
            float force=Clamp01(d*6/dt);
            int count=avenue?2:1;
            for(int i=0;i<count;i++)
            {
                float seed=Repeat((leafTick%1024)*.071f+nextLeaf*.618f,1);
                float side=(i%2==0?1:-1)*(.24f+.74f*seed);
                var start=here+cross*side*.51f+forward*(seed-.4f);
                litter[nextLeaf]=new LooseLeaf{
                    born=leafTick,origin=start,phase=seed*PI*2,
                    drift=(cross*side-forward*(.17f+seed*.49f))*(.53f+force*1.32f),
                    span=.094f+.082f*seed,flight=34+seed*27,
                    lift=.25f+force*(.22f+.75f*seed)
                };
                nextLeaf=(nextLeaf+1)%LeafCount;
            }
        }

        void AnimateLeaves()
        {
            if(leafTick==b.HuntTick)return;
            int dt=leafTick==int.MinValue?0:b.HuntTick-leafTick;
            leafTick=b.HuntTick;
            if(dt<0)System.Array.Clear(litter,0,litter.Length);
            for(int i=0;i<Min(prints.Length,b.Players.Count);i++)
                if(b.Players[i].Build!=null)Stir(b.Players[i],ref prints[i],dt);
            bool any=false;
            for(int i=0;i<LeafCount;i++)
            {
                ref var leaf=ref litter[i];
                if(leaf.span<=0)continue;
                int age=leafTick-leaf.born,n=4*i;
                if(age>=leaf.flight+40 || age<0)
                {
                    leaf.span=0;
                    for(int k=0;k<4;k++)leafPoints[n+k]=Vector3.zero;
                    continue;
                }
                any=true;
                float u=Clamp01(age/leaf.flight),arc=4*u*(1-u);
                float size=leaf.span*(1-SmoothStep(0,1,(age-leaf.flight-13)/27));
                var center=leaf.origin+leaf.drift*(u*(2-u));
                center.x+=.16f*arc*Sin(leaf.phase+u*9);
                center.y=b.ScarHeight(center.x,center.z)+.046f+leaf.lift*arc*(1-.38f*u);
                var rotation=Quaternion.Euler(53*Sin(leaf.phase+14*u)*arc,leaf.phase*Rad2Deg+u*241,360*u);
                var right=rotation*Vector3.right*size;
                var tip=rotation*Vector3.forward*size;
                var normal=rotation*Vector3.up;
                for(int k=0;k<4;k++)
                {
                    var p=center+(k<2?-right:right)+(k==1 || k==2?tip:-tip);
                    if(arc<.42f)p.y=Max(p.y,b.ScarHeight(p.x,p.z)+.032f);
                    leafPoints[n+k]=root.InverseTransformPoint(p);
                    leafNormals[n+k]=root.InverseTransformDirection(normal);
                }
            }
            if(any && !leafMesh)BuildWake();
            if(!leafDraw)return;
            leafDraw.enabled=any;
            if(!any)return;
            leafMesh.SetVertices(leafPoints);
            leafMesh.SetNormals(leafNormals);
            leafMesh.RecalculateBounds();
        }

        void DisposeLeaves()
        {
            if(leafMesh)Object.Destroy(leafMesh);
            if(leafPaint)Object.Destroy(leafPaint);
        }
    }
}
