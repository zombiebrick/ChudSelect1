using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    // Soil stays in world space as Daniel moves. The existing soft dust pass
    // supplies the fine particles above this solid, faceted layer.
    public sealed class BurrowVfx
    {
        struct Scar
        {
            public Vector3 center;
            public float born, radius, seed;
            public bool impact;
        }

        struct Stone
        {
            public Vector3 start, speed, axis;
            public float born, size, spin;
            public Color color;
        }

        readonly Transform root;
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly Material material;
        readonly List<Vector3> points = new List<Vector3>(24576);
        readonly List<Color> paint = new List<Color>(24576);
        readonly List<int> indices = new List<int>(24576);
        readonly Scar[] scars = new Scar[48];
        readonly Stone[] stones = new Stone[192];
        readonly System.Random random = new System.Random(5341);
        static readonly Color Loam = new Color(.36f,.195f,.09f,0);
        static readonly Color Ochre = new Color(.70f,.455f,.235f,0);
        static readonly Vector3 Up = Vector3.up;
        object last;
        int nextScar, nextStone;
        float now, nextToss, previousErupt, previousPlunge, awakeUntil;
        Vector3 lastMark;
        bool underground;
        Color accent;

        public BurrowVfx(Transform root)
        {
            this.root=root;
            var go=new GameObject("Sewer Dive • moving earth");
            mesh=new Mesh { name="Burrow wake" };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            material=new Material(Resources.Load<Shader>("BurrowSoil"));
            renderer.sharedMaterial=material;
            renderer.enabled=false;
        }

        float Range(float lo,float hi) => Lerp(lo,hi,(float)random.NextDouble());
        static Vector3 Ray(float angle) => new Vector3(Sin(angle),0,Cos(angle));

        void Mark(Vector3 center,float radius,bool impact)
        {
            scars[nextScar]=new Scar { center=center,born=now,radius=radius,impact=impact,seed=Range(0,6.28f) };
            nextScar=(nextScar+1)%scars.Length;
            awakeUntil=now+1.45f;
        }

        void Scatter(Vector3 center,int count,float power)
        {
            for(int i=0;i<count;i++)
            {
                Vector3 radial=Ray(i*2.40f+Range(-.2f,.2f));
                stones[nextStone]=new Stone {
                    start=center+radial*Range(.18f,.63f)+Up*.08f,
                    speed=(radial*Range(2.8f,6.8f)+Up*Range(3.8f,10.8f))*power,
                    axis=(Ray(Range(0,6.28f))+Up*Range(-1,1)).normalized,
                    spin=Range(300,780), size=Range(.06f,.24f)*Sqrt(power),
                    born=now,color=Color.Lerp(Loam,Ochre,Range(.05f,.91f))
                };
                nextStone=(nextStone+1)%stones.Length;
            }
            awakeUntil=now+1.45f;
        }

        void DrawScar(Scar scar)
        {
            float t=(now-scar.born)/(scar.impact?1.16f:.61f);
            if(scar.radius<=0 || t>=1)return;
            float height=1-SmoothStep(0,1,InverseLerp(.34f,1,t));
            float r=scar.radius*Lerp(.37f,1,Clamp01(t*7));
            var axis=Ray(scar.seed);
            CombatArt.Place(Relic.Breach,renderer.transform,scar.center-Up*(.012f+.09f*(1-height)),
                axis*r,Vector3.Cross(axis,Up)*r,Up*(height*(scar.impact?.61f:.24f)),
                new Color(1,1,1,0),points,null,paint,indices);
        }

        void Churn(Vector3 center,bool hyper)
        {
            var axis=Ray(now*.64f)*(hyper?1.21f:1);
            var tint=Color.Lerp(Color.white,accent,.32f);
            tint.a=.16f;
            CombatArt.Place(Relic.Breach,renderer.transform,center,axis,Vector3.Cross(axis,Up),
                Up*(.7f+.09f*Sin(now*14)),tint,points,null,paint,indices);
        }

        void DrawStone(Stone stone)
        {
            float t=now-stone.born;
            if(stone.size<=0 || t>1.25f) return;
            Vector3 p=stone.start+stone.speed*t-Up*(10*t*t);
            if(p.y<0) return;
            float s=stone.size*Min(1,.27f+p.y*4);
            Quaternion spin=Quaternion.AngleAxis(stone.spin*t,stone.axis);
            Vector3 x=spin*Vector3.right*s, y=spin*Up*(s*.71f), z=spin*Vector3.forward*(s*.82f);
            var tint=Color.Lerp(Color.white,stone.color,.32f);
            tint.a=0;
            CombatArt.Place(Relic.Shale,renderer.transform,p,x,z,y,tint,points,null,paint,indices);
        }

        public void Sample(object owner,float plunge,float tunnel,bool hyper,float erupt,bool friendly)
        {
            if(last!=owner)
            {
                last=owner;
                underground=false;
                previousPlunge=previousErupt=awakeUntil=0;
                System.Array.Clear(scars,0,scars.Length);
                System.Array.Clear(stones,0,stones.Length);
            }
            now+=Time.deltaTime;
            Vector3 floor=root.position;
            floor.y=0;
            bool dig=tunnel>0;
            bool impact=erupt>previousErupt && erupt>.15f;
            accent=friendly ? new Color(.45f,.94f,.57f,.85f) : new Color(1,.27f,.14f,.85f);
            if(plunge>previousPlunge)
            {
                Mark(floor,1.48f,true);
                Scatter(floor,20,.74f);
            }
            if(dig && !underground)
            {
                Mark(floor,2.36f,true);
                Scatter(floor,44,.93f);
                lastMark=floor;
                nextToss=now+.03f;
            }
            if(underground)
            {
                // Distance sampling keeps a continuous path even during the
                // 160 m/s Rush dive and on low frame rate clients.
                Vector3 travel=floor-lastMark;
                float distance=travel.magnitude;
                float spacing=hyper || distance>4 ? .88f : .56f;
                if(distance>35) lastMark=floor;
                else if(distance>=spacing)
                {
                    Vector3 step=travel.normalized*spacing;
                    for(int i=0;i<FloorToInt(distance/spacing);i++)
                    {
                        lastMark+=step;
                        Mark(lastMark,Range(1.09f,1.47f),false);
                    }
                }
            }
            if(impact)
            {
                Mark(floor,erupt>.34f?4.05f:2.85f,true);
                Scatter(floor,74,1.08f);
            }
            else if(underground && !dig) Scatter(floor,8,.34f);
            if(dig && now>=nextToss)
            {
                Scatter(floor,hyper?10:7,hyper?.95f:.78f);
                nextToss=now+.053f;
            }
            previousPlunge=plunge;
            previousErupt=erupt;
            underground=dig;
            if(!dig && now>=awakeUntil) { renderer.enabled=false; return; }

            points.Clear(); paint.Clear(); indices.Clear();
            foreach(var scar in scars) DrawScar(scar);
            foreach(var stone in stones) DrawStone(stone);
            if(dig) Churn(floor,hyper);
            renderer.enabled=points.Count>0;
            if(!renderer.enabled) return;
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(paint);
            mesh.SetTriangles(indices,0,true);
        }

        public void Dispose()
        {
            if(renderer) Object.Destroy(renderer.gameObject);
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}
