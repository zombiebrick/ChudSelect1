using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    // Hand and projectile traces carry the brush texture. Impact roots come from Relics.blend.
    internal sealed class WardenSurge
    {
        struct Rupture
        {
            public ActionId kind;
            public Vector3 point,forward;
            public int age,life;
        }
        readonly Rupture[] breaks=new Rupture[3];
        readonly Vector3[,] trace=new Vector3[3,12];
        readonly int[] lengths=new int[3];
        int next,maul;
        Mesh mesh;
        Material sap;
        MeshRenderer view;
        List<Vector3> positions;
        List<Vector4> uv;
        List<int> triangles;
        readonly List<Color> colors=new List<Color>(8192);
        Matrix4x4 local;
        static readonly Vector3 Up=Vector3.up;
        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

        void Create(PickleController owner)
        {
            var obj=new GameObject("Heartwood • living fault"){layer=owner.gameObject.layer};
            obj.transform.SetParent(owner.transform,false);
            mesh=new Mesh{name="Warden sap and fractured bark"};
            mesh.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            view=obj.AddComponent<MeshRenderer>();
            view.shadowCastingMode=ShadowCastingMode.Off;
            view.receiveShadows=false;
            sap=new Material(Resources.Load<Shader>("WardenSurge"));
            CombatArt.Bind(sap);
            sap.SetTexture("_Grain",owner.GrainMap);
            sap.SetTexture("_Wood",Resources.Load<Texture2D>("LeafburstWood"));
            view.sharedMaterial=sap;
            positions=new List<Vector3>(4096);
            uv=new List<Vector4>(4096);
            triangles=new List<int>(16384);
        }

        void Cast(int slot,Vector3 point,Vector3 right,Vector3 forward,float age,float power,bool wing)
        {
            if(power<=.001f){lengths[slot]=0;return;}
            int length=lengths[slot]=Min(12,lengths[slot]+1);
            for(int i=length-1;i>0;i--)trace[slot,i]=trace[slot,i-1];
            trace[slot,0]=point;
            if(length<2)return;
            float width=power*(wing?.84f:.51f);
            for(int i=0;i<length;i++)
            {
                float u=i/(float)(length-1);
                Vector3 across=right*width;
                int a=positions.Count;
                for(int j=0;j<2;j++)
                {
                    positions.Add(local.MultiplyPoint3x4(trace[slot,i]+across*(2*j-1)));
                    uv.Add(new Vector4(1-u,j,(int)Motif.Silk,1));
                    colors.Add(new Color(2.2f,1.28f,.28f,power*(1-u)));
                }
                if(i==0)continue;
                triangles.Add(a-2);triangles.Add(a-1);triangles.Add(a);
                triangles.Add(a-1);triangles.Add(a+1);triangles.Add(a);
            }
        }

        void Erupt(Rupture hit)
        {
            float t=hit.age/(float)hit.life;
            bool punch=hit.kind==ActionId.Fault,quake=hit.kind==ActionId.Quake,stone=hit.kind==ActionId.Meteor;
            float range=punch?PickleCombat.SmashRadius:quake?PickleCombat.HeavyRadius:
                stone?PickleCombat.HurlRadius:PickleCombat.LeapRadius;
            int count=punch?7:quake?16:stone?11:14;
            var right=Vector3.Cross(Up,hit.forward);
            for(int j=0;j<count;j++)
            {
                float variant=Sin(19.7f*j+1.3f);
                float a=punch?Lerp(-1.26f,1.26f,j/(float)(count-1)):j*2*PI/count+.079f*variant;
                var ray=hit.forward*Cos(a)+right*Sin(a);
                var side=Vector3.Cross(Up,ray);
                float progress=Clamp01((t-.022f*(j%4))*1.07f);
                float opening=1-Pow(1-Clamp01(progress*2.67f),3);
                float retract=Ease(.41f,1,progress);
                if(opening<=0 || retract>=1)continue;
                float reach=range*(.83f+.115f*variant);
                float amplitude=(quake?2.43f:stone?1.89f:punch?.89f:1.51f)*(.78f+.21f*Cos(7*j));
                float width=(punch?.21f:quake?.43f:.32f)*(1-retract);
                float rise=amplitude*opening*(1-retract);
                float anchor=.38f+.16f*variant;
                var at=hit.point+ray*(reach*anchor*opening)-Up*(.17f+.2f*retract);
                var run=ray*(reach*(1-anchor)*opening)-Up*(rise*(.38f+.13f*variant));
                var crown=Up*(rise*(.87f+.17f*variant))+side*(.24f*variant*opening);
                CombatArt.Place(Relic.Rootbreaker,view.transform,at,run,crown,side*(width*1.55f),
                    new Color(1.12f,1,.85f,1-retract),positions,uv,colors,triangles);
            }
        }

        public void Tick(PickleController owner,PickleCombat k,Transform stone)
        {
            if(k.Life<=0 || owner.Warden==null)
            {
                if(view && view.enabled)view.enabled=false;
                if(next!=0){System.Array.Clear(breaks,0,breaks.Length);next=0;}
                lengths[0]=lengths[1]=lengths[2]=0;
                maul=0;
                return;
            }
            if(!mesh)Create(owner);
            colors.Clear();positions.Clear();uv.Clear();triangles.Clear();
            local=view.transform.worldToLocalMatrix;
            var forward=owner.transform.forward;
            var right=owner.transform.right;
            var a=owner.Warden.RightFist;
            var b=owner.Warden.LeftFist;
            float age=k.Smash>0?52-k.Smash:k.Heavy>0?PickleCombat.HeavyTicks-k.Heavy:45-k.Leap;
            float power=k.Smash>0?Ease(4,17,age)*(1-Ease(29,34,age)):
                k.Heavy>0?Ease(8,27,age)*(1-Ease(47,53,age)):k.Leap>0?Ease(0,9,age):0;
            // Remember the raised hand through the downstroke, even when it
            // crosses below the free hand on its way into the soil.
            if(k.Smash==0 || age<7)maul=0;
            else if(maul==0 && age<26)maul=a.y>b.y?1:-1;
            Cast(0,a,right,forward,age,maul<0?0:power,k.Leap>0);
            Cast(1,b,right,forward,age,maul>0?0:power,k.Leap>0);
            if(stone && stone.gameObject.activeSelf)
                Cast(2,stone.position,right,forward,PickleCombat.HurlTicks-k.Hurl,Ease(16,27,PickleCombat.HurlTicks-k.Hurl),false);
            else lengths[2]=0;

            foreach(var e in k.Events)
            {
                if(e.Raw!=0 || (e.Kind!=ActionId.Quake && e.Kind!=ActionId.Meteor &&
                    e.Kind!=ActionId.Slam && e.Kind!=ActionId.Fault))continue;
                var p=owner.World(e.Point,.074);
                if(e.Kind==ActionId.Fault)
                {
                    var fist=maul==0?(a.y<b.y?a:b):maul>0?a:b;
                    p=new Vector3(fist.x,p.y,fist.z);
                    owner.Growth.Chips(p,forward*.6f,1.23f,18);
                    owner.Growth.Splinter(p,.89f,11);
                }
                breaks[next++%breaks.Length]=new Rupture{kind=e.Kind,point=p,forward=forward,
                    life=e.Kind==ActionId.Fault?22:e.Kind==ActionId.Quake?44:35};
            }
            for(int i=0;i<breaks.Length;i++)
            {
                if(breaks[i].age>=breaks[i].life)continue;
                breaks[i].age++;
                Erupt(breaks[i]);
            }
            view.enabled=positions.Count>0;
            if(!view.enabled)return;
            sap.SetFloat("_Enemy",owner.Hostile?1:0);
            mesh.Clear(false);
            mesh.SetVertices(positions);
            mesh.SetColors(colors);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);
        }

        public void Dispose()
        {
            if(view)Object.Destroy(view.gameObject);
            if(mesh)Object.Destroy(mesh);
            if(sap)Object.Destroy(sap);
        }
    }
}
