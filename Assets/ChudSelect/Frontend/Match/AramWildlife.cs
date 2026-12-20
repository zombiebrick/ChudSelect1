using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // Cosmetic only. Shy groups return to their own stretch of verge after a player passes.
    public sealed class AramWildlife : MonoBehaviour
    {
        sealed class Insect
        {
            public Vector3 Home,Offset,Velocity;
            public float Phase,Rate,Span;
            public int First;
            public bool Fly,Dragon,Hidden;
            public float Yaw;
            public Vector3[] Shape;
        }

        SharedBattle battle;
        Mesh mesh;
        Material material;
        Vector3[] vertices;
        readonly List<Insect> swarm=new List<Insect>();
        float age;

        static Vector3[] Load(string name,out List<int> marks)
        {
            var model=Resources.Load<TextAsset>("Aram/"+name);
            Vector3[] wings;
            marks=new List<int>();
            using(var r=new BinaryReader(new MemoryStream(model.bytes)))
            {
                wings=new Vector3[r.ReadInt32()*3];
                for(int i=0;i<wings.Length;)
                {
                    int palette=r.ReadByte();
                    for(int j=0;j<3;j++)
                    {
                        wings[i++]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                        marks.Add(palette);
                    }
                }
            }
            return wings;
        }

        public void Begin(SharedBattle simulation)
        {
            battle=simulation;
            var butterfly=Load("Marshwing",out var scales);
            var jewel=Load("Jewelwing",out var facets);
            var lantern=Load("Lanternfly",out var lights);
            var shader=Resources.Load<Shader>("Aram/MarshwingLight");
            var go=new GameObject("Marshwings and lantern flies");
            go.transform.SetParent(transform,false);
            mesh=new Mesh{name="Meadow swarm"};
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            material=new Material(shader);
            var renderer=go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            var rng=new System.Random(49165);
            System.Func<float,float,float> Range=(a,b)=>Lerp(a,b,(float)rng.NextDouble());
            Color32[][] patterns={
                new Color32[]{new Color32(23,13,36,255),new Color32(26,174,241,255),new Color32(84,252,218,255),new Color32(252,232,190,255)},
                new Color32[]{new Color32(39,15,31,255),new Color32(255,99,45,255),new Color32(255,188,50,255),new Color32(255,243,218,255)},
                new Color32[]{new Color32(52,26,52,255),new Color32(202,118,247,255),new Color32(255,204,213,255),new Color32(255,250,193,255)}
            };
            Vector2[] corners={new Vector2(3,-1),new Vector2(5,-1),new Vector2(5,1),new Vector2(3,1)};
            Color32[] azure={new Color32(11,39,70,255),new Color32(37,146,254,255),new Color32(130,234,245,255),new Color32(255,248,174,255)};
            var colors=new List<Color32>();
            var uv=new List<Vector2>();
            var indices=new List<int>();
            // Slightly irregular groups, dense on the reclaimed side. Some cross the paving.
            for(int k=0;k<36;k++)
            {
                float z=-96+k*5.5f+Range(-1,1);
                bool wild=z<4;
                float side=k%2==0?1:-1;
                float x=side*(k%3==1?Range(2,5):SharedBattle.Width(z)-Range(.8f,4));
                int butterflies=wild?5:3;
                for(int j=0;j<(wild?17:11);j++)
                {
                    bool fly=j>=butterflies;
                    bool dragon=!fly && k>=2 && k<=4 && j<4;
                    var wings=fly?lantern:dragon?jewel:butterfly;
                    var marks=fly?lights:dragon?facets:scales;
                    int first=colors.Count;
                    swarm.Add(new Insect {
                        First=first,Fly=fly,Dragon=dragon,Shape=wings,Rate=Range(.77f,1.39f),Phase=Range(0,6.28f),
                        Home=new Vector3(x+Range(-1.7f,1.7f),Range(.75f,fly?2.85f:1.98f),z+Range(-2,2)),
                        Span=fly?.32f:dragon?.58f:Range(.41f,.61f)
                    });
                    var colorset=dragon || fly?azure:patterns[rng.Next(3)];
                    for(int i=0;i<wings.Length;i++)
                    {
                        colors.Add(colorset[marks[i]]);
                        uv.Add(new Vector2(wings[i].x,dragon && marks[i]==2?1:0));
                        indices.Add(first+i);
                    }
                    if(fly)
                    {
                        first+=wings.Length;
                        var tint=wild?new Color32(218,255,96,255):new Color32(255,181,57,255);
                        for(int i=0;i<4;i++){colors.Add(tint);uv.Add(corners[i]);}
                        indices.Add(first);indices.Add(first+1);indices.Add(first+2);
                        indices.Add(first);indices.Add(first+2);indices.Add(first+3);
                    }

                }
            }
            vertices=new Vector3[colors.Count];
            mesh.vertices=vertices;
            mesh.SetUVs(0,uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0,false);
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(55,28,225));
            LateUpdate();
        }

        void LateUpdate()
        {
            if(battle?.Me==null || !mesh)return;
            float dt=Min(.05f,Time.deltaTime);
            age+=dt;
            foreach(var a in swarm)
            {
                var wings=a.Shape;
                if(Abs(a.Home.z-battle.Me.Z)>56)
                {
                    if(!a.Hidden)System.Array.Clear(vertices,a.First,wings.Length+(a.Fly?4:0));
                    a.Hidden=true;
                    continue;
                }
                a.Hidden=false;
                float t=age*a.Rate+a.Phase;
                // Alternating hovering and darting over the ford.
                if(a.Dragon)t+=.475f*Sin(2*t);
                Vector3 drift=new Vector3(1.55f*Sin(t),.34f*Sin(1.87f*t)+.19f*Cos(3*t),1.21f*Cos(1.34f*t));
                if(a.Fly)drift*=.64f;
                Vector3 p=a.Home+drift+a.Offset;
                if(a.Dragon){p.z=-79+1.55f*Cos(t)+a.Offset.z;p.y=.43f+.18f*Cos(t*2)+a.Offset.y;}
                var force=-3.1f*a.Offset-3.7f*a.Velocity;
                foreach(var actor in battle.Players)
                {
                    if(actor.Hp<=0 || Abs(actor.Z-p.z)>4)continue;
                    Vector3 delta=new Vector3(p.x-actor.X,.89f,p.z-actor.Z);
                    float d2=delta.sqrMagnitude;
                    if(d2<16)force+=delta*(1-d2/16)*15;
                }
                a.Velocity+=dt*force;
                a.Offset+=a.Velocity*dt;
                if(a.Fly)
                {
                    for(int i=0;i<4;i++)vertices[a.First+wings.Length+i]=p;
                }
                float glide=SmoothStep(.14f,1f,.5f+.5f*Sin(t*2.6f));
                float beat=a.Dragon?.19f*Sin(95*age+a.Phase):a.Fly?.32f*Sin(83*t):Sin(42*t+Sin(5*t))*.84f*glide+.24f;
                float yaw=Atan2(1.55f*Cos(t)+a.Velocity.x,(a.Dragon?-1.55f*Sin(t):-1.62f*Sin(1.34f*t))+a.Velocity.z);
                float turn=DeltaAngle(a.Yaw,yaw*Rad2Deg);
                a.Yaw+=Clamp(turn,-270*dt,270*dt);
                yaw=a.Yaw*Deg2Rad;
                Vector3 forward=new Vector3(Sin(yaw),.19f*Sin(3*t)+.16f*a.Velocity.y,Cos(yaw)).normalized;
                Vector3 right=new Vector3(forward.z,Clamp(-turn*.01f,-.53f,.53f),-forward.x).normalized;
                Vector3 up=Vector3.Cross(forward,right).normalized;
                right=Vector3.Cross(up,forward)*Cos(beat);
                float lift=Sin(beat);
                for(int i=0;i<wings.Length;i++)
                {
                    var v=wings[i];
                    float x=Abs(v.x);
                    float height=v.y+lift*Max(0,x-.026f)+x*x*(.34f-.49f*lift);
                    vertices[a.First+i]=p+(right*v.x+forward*v.z+up*height)*a.Span;
                }
            }
            mesh.SetVertices(vertices,0,vertices.Length,MeshUpdateFlags.DontRecalculateBounds);
        }

        void OnDestroy()
        {
            if(mesh)Destroy(mesh);
            if(material)Destroy(material);
        }
    }
}



