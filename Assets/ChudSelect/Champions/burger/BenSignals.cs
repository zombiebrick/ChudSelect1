using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V = System.Numerics.Vector2;

namespace ChudSelect.Champions.Ben
{
    // Single dynamic mesh for warnings, status glyphs, impacts and trails.
    internal sealed class BenSignals
    {
        readonly Mesh mesh=new Mesh{name="Ben signals"};
        readonly Material ink=CombatArt.Paint(Motif.Batch);
        readonly List<Vector4> uv=new List<Vector4>(4096);
        readonly List<Vector3> points=new List<Vector3>(4096);
        readonly List<Color> colors=new List<Color>(4096);
        readonly List<int> indices=new List<int>(6144);
        readonly List<(BenController.Cue cue,int tick)> pulses=new List<(BenController.Cue,int)>();
        readonly Transform root;
        static readonly Color Ice=new Color(.16f,.87f,1.5f), Hot=new Color(1.5f,.19f,.025f),
            Violet=new Color(.48f,.28f,1.6f), Gold=new Color(1.4f,.74f,.08f);
        static readonly Vector3 Up=Vector3.up;
        static Vector3 At(V v,float y=.045f) => new Vector3(v.X,y,v.Y);
        static Vector3 Ray(float angle) => new Vector3(Cos(angle),0,Sin(angle));
        public BenSignals(Transform parent)
        {
            var obj=new GameObject("Ben signals");
            root=obj.transform;
            root.SetParent(parent,false);
            mesh.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=ink;
        }
        public void Dispose()
        {
            Object.Destroy(mesh); Object.Destroy(ink); Object.Destroy(root.gameObject);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,Motif art=Motif.Diamond,float progress=1)
        {
            int i=points.Count;
            uv.Add(new Vector4(0,0,(int)art,progress));uv.Add(new Vector4(1,0,(int)art,progress));
            uv.Add(new Vector4(1,1,(int)art,progress));uv.Add(new Vector4(0,1,(int)art,progress));
            points.Add(root.InverseTransformPoint(a)); points.Add(root.InverseTransformPoint(b));
            points.Add(root.InverseTransformPoint(c)); points.Add(root.InverseTransformPoint(d));
            for(int n=0;n<4;n++) colors.Add(tint);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i); indices.Add(i+2); indices.Add(i+3);
        }
        void Ring(Vector3 center,float radius,float width,Color tint,float fraction=1)
        {
            if(fraction<=0 || radius<=0)return;
            Vector3 x=Vector3.right*radius,y=Vector3.forward*radius;
            Motif art=tint==Violet?Motif.Storm:tint==Hot?Motif.Fire:Motif.Silver;
            Quad(center-x-y,center+x-y,center+x+y,center-x+y,tint,art,fraction);
        }
        void Gem(Vector3 pos,float size,Color tint,float spin)
        {
            Vector3 h=Up*size*1.9f;
            Vector3 x=Ray(spin)*size*1.25f;
            if(size<.155f)
            {
                Quad(pos-x-h,pos+x-h,pos+x+h,pos-x+h,tint,Motif.Spark);
                return;
            }
            var tone=tint==Ice?Color.white:tint;
            CombatArt.Place(Relic.Crystal,root,pos,x,h,Vector3.Cross(Up,x),tone,points,uv,colors,indices);
        }
        void Bell(Transform hand,float swing)
        {
            Vector3 top=hand.position+root.forward*.12f-Up*.06f;
            Vector3 drop=Quaternion.AngleAxis(35*Sin(swing*21),root.forward)*Vector3.down*.32f;
            CombatArt.Place(Relic.Bell,root,top+drop,Vector3.Cross(root.forward,drop),-drop,
                -root.forward*.32f,Color.white,points,uv,colors,indices);
        }
        public void Capture(BenController sim)
        {
            foreach(var e in sim.Events)
                if(e.Radius>0 || e.Damage>0) pulses.Add((e,sim.Tick));
        }
        public void Draw(BenController sim,IReadOnlyList<BenTarget> foes,Transform hand,float bellPhase)
        {
            uv.Clear();points.Clear(); indices.Clear(); colors.Clear();
            if(bellPhase<1) Bell(hand,bellPhase);
            float spin=sim.Tick*.074f;
            foreach(var w in sim.Waves)
            {
                if(w.Kind!=Skill.Stomp) continue;
                float imminent=Clamp01(1-(w.Due-sim.Tick)/24f);
                Ring(At(w.Position),w.Radius,.064f,Hot);
                Ring(At(w.Position),w.Radius*(1-imminent),.13f,Gold);
                Gem(At(w.Position,4-3*imminent),.26f,Hot,spin);
            }
            for(int i=0;i<foes.Count;i++)
            {
                var t=foes[i];
                if(t.Hp<=0) continue;
                int left=sim.GemTicks(t);
                if(left>0)
                {
                    Vector3 head=At(t.Position,t.Y+t.Height+.53f+.06f*Sin(spin));
                    Gem(head,.24f,Ice,spin);
                    Ring(head-Up*.23f,.36f,.065f,Color.white,left/156f);
                }
                if(t.SlowTicks>0) Ring(At(t.Position),t.Radius+.14f,.08f,Ice);
                if(t.AirTicks>0) Ring(At(t.Position,t.Y+.08f),t.Radius,.07f,Gold);
            }
            if(sim.Fury>0) Ring(At(sim.Position),1.1f,.065f,Ice,sim.Fury/241f);
            if(sim.Glide>0)
            {
                Ring(At(sim.Position),1.34f,.11f,Violet,sim.Glide/421f);
                for(int i=0;i<5;i++) Gem(At(sim.Position,.3f)+Ray(spin+i*PI*.4f)*1.16f,.09f,Violet,spin);
            }
            foreach(var p in sim.Shots)
            {
                Vector3 head=At(p.Position,p.Y), back=head-At(p.Direction,p.Slope)*(p.Piercing?2.1f:1);
                Color c=p.Kind==Skill.Heavy?Gold:p.Piercing?Violet:Hot;
                Vector3 side=Vector3.Cross(Up,head-back).normalized*p.Radius*.35f;
                Quad(back-side,head-side,head+side,back+side,c,Motif.Comet);
                var h=Up*p.Radius*.42f;
                Quad(back-h,head-h,head+h,back+h,c,Motif.Comet);
                if(p.Kind!=Skill.Q) Gem(head,p.Radius*.5f,c,spin);
            }
            for(int n=pulses.Count-1;n>=0;n--)
            {
                var item=pulses[n];
                var e=item.cue;
                bool hit=e.Damage>0;
                float f=(sim.Tick-item.tick)/(hit?8f:22f);
                if(f>=1) { pulses.RemoveAt(n); continue; }
                Color c=e.Kind==Skill.Bell || e.Kind==Skill.Shatter?Ice:Hot;
                c.a=1-f;
                Vector3 center=At(e.Position,hit?1.3f:.07f);
                float r=hit?.52f:e.Radius;
                if(!hit)
                {
                    Ring(center,r*(1-(1-f)*(1-f)),.18f*(1-f),c);
                    Ring(center+Up*.08f,r*f,.055f,new Color(1,1,.8f,1-f));
                }
                int count=hit?4:12;
                for(int j=0;j<count;j++)
                    Gem(center+Ray(j*2*PI/count)*r*f+Up*(hit?.3f:1.2f)*Sin(PI*f),
                        (hit?.07f:.14f)*(1-f),c,spin+j);
            }
            mesh.Clear();
            if(points.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);mesh.SetUVs(0,uv); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
        }
    }
}
