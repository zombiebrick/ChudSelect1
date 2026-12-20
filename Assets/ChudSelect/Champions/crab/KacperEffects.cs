using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static ChudSelect.Champions.Kacper.KacperController;

namespace ChudSelect.Champions.Kacper
{
    // One dynamic mesh for telegraphs, pages, wing silhouettes and impacts.
    internal sealed class KacperEffects
    {
        readonly List<Vector3> points=new List<Vector3>(4096);
        readonly List<Color> colors=new List<Color>(4096);
        readonly List<int> indices=new List<int>(6144);
        readonly Mesh mesh=new Mesh{name="Illuminated manuscript"};
        readonly Material ink=CombatArt.Paint(Motif.Batch);
        readonly List<Vector4> uv=new List<Vector4>(4096);
        readonly Transform root;
        static readonly Color paper=new Color(1,.85f,.48f), red=new Color(1,.055f,.09f), blue=new Color(.11f,.78f,1);
        static readonly Vector3 up=Vector3.up;
        struct Burst { public Vector3 center; public float radius; public int tick; public Color color; }
        readonly List<Burst> bursts=new List<Burst>();
        public KacperEffects(Transform parent)
        {
            root=new GameObject("Grimoire effects").transform;
            root.SetParent(parent,false);
            mesh.MarkDynamic();
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=ink;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        public void Add(Cue e,int tick)
        {
            if(e.Radius<=0 && e.Damage==0)return;
            bursts.Add(new Burst{center=World(e.Position,e.Damage>0?.83f:.08f),tick=tick,
                radius=e.Damage>0?.74f:e.Radius,color=e.Damage>0?paper:blue});
        }
        static Vector3 Radial(float a)=>new Vector3(Sin(a),0,Cos(a));
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,Motif art=Motif.Diamond,float progress=1)
        {
            int i=points.Count;
            uv.Add(new Vector4(0,0,(int)art,progress));uv.Add(new Vector4(1,0,(int)art,progress));
            uv.Add(new Vector4(1,1,(int)art,progress));uv.Add(new Vector4(0,1,(int)art,progress));
            points.Add(root.InverseTransformPoint(a));points.Add(root.InverseTransformPoint(b));
            points.Add(root.InverseTransformPoint(c));points.Add(root.InverseTransformPoint(d));
            for(int j=0;j<4;j++)colors.Add(tint);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }
        void Ring(Vector3 p,float radius,float width,Color color,float alpha=1,float fraction=1)
        {
            if(fraction<=0 || radius<=0)return;
            color.a=alpha;
            var x=Vector3.right*radius;
            var y=Vector3.forward*radius;
            Quad(p-x-y,p+x-y,p+x+y,p-x+y,color,width>=radius?Motif.Rose:Motif.Silver,fraction);
        }
        void Page(Vector3 p,Vector3 x,Vector3 y,Color tint)
        {
            x*=1.38f;
            Quad(p-x-y,p+x-y,p+x+y,p-x+y,Color.Lerp(tint,Color.white,.8f),Motif.Folio);
        }
        void Dive(Spell z,Vector3 center,float time)
        {
            float f=Clamp01((z.Life-z.Age)/27.6f);
            var forward=World(z.Direction,0);
            var side=Vector3.Cross(up,forward);
            var p=center+up*(.3f+9*f)-forward*5*f;
            float span=1.7f+.38f*z.Beat;
            var x=side*span;
            var y=forward*span+up*(.7f+.45f*Sin(time*14));
            Quad(p-x-y,p+x-y,p+x+y,p-x+y,new Color(1.6f,1.15f,.68f),Motif.Falcon);
        }
        public void Draw(KacperCombat k)
        {
            uv.Clear();points.Clear();colors.Clear();indices.Clear();
            float time=k.Tick/60f;
            foreach(var z in k.Zones)
            {
                var p=World(z.Position,.055f);
                float progress=(float)z.Age/z.Life;
                bool eagle=z.Kind=="eagle";
                var tint=eagle?red:blue;
                Ring(p,z.Radius,z.Radius,tint,.07f);
                Ring(p,z.Radius,.074f,tint,.85f);
                Ring(p,z.Radius-.13f,.048f,paper,1,1-progress);
                if(eagle){Dive(z,p,time);continue;}
                if(z.Kind=="napfield")
                {
                    for(int s=-1;s<=1;s+=2)
                    {
                        var x=Vector3.right*s*1.5f+up*(.23f+.12f*Sin(5*time));
                        Page(p+x,x,Vector3.forward*2.12f,new Color(.23f,.065f,.025f));
                    }
                }
                for(int j=0;j<6;j++)
                {
                    float a=j*PI/3+time*3;
                    var dir=Radial(a);
                    if(z.Kind=="leaves")
                        Page(p+dir*3.9f+up*(1+.35f*Sin(2*a)),Radial(a+PI/2)*.34f,up*.43f+dir*.18f,red);
                    else
                    {
                        var tip=p+dir*(4-Repeat(time*3,1.5f))+up*.12f;
                        Quad(tip,tip+Radial(a+.55f)*.62f,tip+dir*.32f,tip+Radial(a-.55f)*.62f,blue);
                    }
                }
            }
            foreach(var shot in k.Shots)
            {
                var p=World(shot.Position,shot.Y);
                var f=World(shot.Direction,0);
                var x=Vector3.Cross(up,f);
                if(shot.Kind=="calm") Page(p,x*(shot.Big?.66f:.36f),f*.46f+up*.21f,shot.Big?red:blue);
                Quad(p-f*1.45f-x*.15f,p-x*.15f,p+x*.15f,p-f*1.45f+x*.15f,new Color(1,.66f,.17f,.56f),Motif.Comet);
            }
            foreach(var e in k.Targets)
            {
                if(e.HP<=0)continue;
                var p=World(e.Position,e.Y+.1f);
                if(e.Gnawed>0) Ring(p,.96f,.115f,paper,1,e.Gnawed/240f);
                if(e.Root>0) Ring(p+up*.28f,.8f,.1f,blue,1,e.Root/51f);
            }
            if(k.Human && !k.Dead) Ring(World(k.Position,.095f),1.12f,.13f,k.Power==100?blue:paper,1,k.Power*.01f);
            for(int i=bursts.Count-1;i>=0;i--)
            {
                var b=bursts[i];
                float a=(k.Tick-b.tick)/18f;
                if(a>=1){bursts.RemoveAt(i);continue;}
                Ring(b.center,b.radius*Sqrt(a+.01f),.14f*(1-a),b.color,1-a);
                for(int j=0;j<8;j++)
                {
                    var dir=Radial(PI*j/4);
                    var tip=b.center+dir*(a*b.radius)+up*(3*a*(1-a));
                    var x=Vector3.Cross(up,dir)*.06f*(1-a);
                    Quad(tip-x,tip+up*.26f*(1-a),tip+x,tip-dir*.15f,b.color);
                }
            }
            mesh.Clear();
            if(points.Count==0)return;
            if(points.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
        }
        public void Dispose()
        {
            Object.Destroy(root.gameObject);Object.Destroy(ink);Object.Destroy(mesh);
        }
    }
}
