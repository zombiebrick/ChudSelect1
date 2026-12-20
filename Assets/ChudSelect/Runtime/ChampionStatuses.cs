using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;

namespace ChudSelect
{
    // Presentation only. The source of truth for all gameplay durations stays in RatCombat.
    public sealed class ChampionStatuses
    {
        public enum Kind { Bleed, Plague, Burn, Slow, Buried, Air, Bait, Withdrawal, Cough, Crash, Lit, Rush, Dig }
        static readonly Color[] palette = {
            new Color(1,.24f,.25f), new Color(.66f,1,.22f), new Color(1,.58f,.12f),
            new Color(.39f,.9f,1), new Color(.98f,.67f,.37f), new Color(.67f,.94f,1),
            new Color(1,.82f,.34f), new Color(1,.32f,.28f), new Color(.92f,.84f,.69f),
            new Color(.86f,.67f,1), new Color(1,.73f,.33f), new Color(1,.44f,.23f), new Color(.46f,1,.75f)
        };
        internal struct Mark
        {
            public Kind kind;
            public float remaining, total;
            public int stacks;
        }
        public sealed class Row
        {
            internal readonly Mark[] marks=new Mark[8];
            internal int count;
            public void Clear() => count=0;
            public void Add(Kind kind,float remaining,float total,int stacks=0)
            {
                if(remaining>0 && count<marks.Length) marks[count++]=new Mark{kind=kind,remaining=remaining,total=total,stacks=Clamp(stacks,0,99)};
            }
        }
        readonly Row self=new Row(), victim=new Row();
        public Row Self => self;
        public Row Target => victim;
        readonly Transform player,dummy;
        readonly Texture2D atlas;
        readonly Material material;
        readonly Mesh mesh;
        readonly GameObject body;
        readonly List<Vector3> centers=new List<Vector3>(256);
        readonly List<Vector2> offsets=new List<Vector2>(256), texcoords=new List<Vector2>(256);
        readonly List<Color> colors=new List<Color>(256);
        readonly List<int> indices=new List<int>(384);
        readonly string[] times=new string[101];
        readonly string[] stacks={"","×1","×2","×3","×4","×5"};
        GUIStyle label;
        RatCombat kit;
        float bleeding;
        int hits;
        const float BleedDuration=1.12f;

        public ChampionStatuses(Transform player,Transform dummy)
        {
            this.player=player;
            this.dummy=dummy;
            for(int i=0;i<times.Length;i++) times[i]=(i*.1f).ToString("0.0");
            atlas=Resources.Load<Texture2D>("CombatArt/Conditions");
            material=new Material(Resources.Load<Shader>("StatusSprites")){mainTexture=atlas};
            mesh=new Mesh{name="Body status glyphs"};
            mesh.MarkDynamic();
            body=new GameObject("Champion status effects");
            body.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=body.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }

        // The same silhouettes are used for the overhead timers and for the body effects.
        static Rect UV(Kind k) => new Rect((int)k%4*.25f,(3-(int)k/4)*.25f,.25f,.25f);

        void Sprite(Kind kind, Vector3 center, float size, float alpha)
        {
            int index=centers.Count;
            var c=palette[(int)kind];
            c.a=alpha;
            var uv=UV(kind);
            for(int i=0;i<4;i++)
            {
                var corner=new Vector2(i%2,i/2);
                offsets.Add((corner-Vector2.one*.5f)*size);
                texcoords.Add(uv.position+corner*.25f);
                centers.Add(center);
                colors.Add(c);
            }
            indices.Add(index); indices.Add(index+1); indices.Add(index+2);
            indices.Add(index+2); indices.Add(index+1); indices.Add(index+3);
        }

        void Body(Row row,Transform anchor,bool onPlayer)
        {
            for(int i=0;i<row.count;i++)
            {
                var m=row.marks[i];
                if(m.kind==Kind.Dig) continue;
                bool falling=m.kind==Kind.Bleed || m.kind==Kind.Slow || m.kind==Kind.Buried;
                for(int j=0;j<3;j++)
                {
                    float t=Repeat(Time.time*(falling?1.61f:1.12f)+j*.3333f+(int)m.kind*.21f,1);
                    float angle=j*2.0944f+(int)m.kind*1.19f;
                    var p=anchor.position;
                    if(onPlayer) p+=Vector3.up*.86f+new Vector3(.6f*Cos(angle+Time.time),0,.57f*Sin(angle+Time.time));
                    else p+=anchor.right*(.54f*Sin(angle))+Vector3.up*.35f+anchor.forward*(j==2?.22f:-.25f);
                    p.y+=(falling?.5f-t:t-.5f)*1.14f;
                    Sprite(m.kind,p,(falling?.27f:.21f)*(.7f+.5f*t),Sin(t*PI)*Clamp01(m.remaining*5));
                }
            }
        }

        public void Sample(RatCombat k)
        {
            if(kit!=k) { hits=0; bleeding=0; kit=k; }
            var t=k.Targets[0];
            var n=k.N;
            self.count=victim.count=0;
            bleeding=Max(0,bleeding-Time.deltaTime);
            if(k.Hits>hits && (k.LastSkill=="Slash" || k.LastSkill=="Chomp"))
                bleeding=BleedDuration;
            hits=k.Hits;
            if(!t.Alive) bleeding=0;
            else
            {
                victim.Add(Kind.Bleed,bleeding,BleedDuration);
                victim.Add(Kind.Plague,t.Poison,4,t.PoisonStacks);
                victim.Add(Kind.Burn,t.Burn,3);
                victim.Add(Kind.Slow,t.Slow,1.23f);
                victim.Add(Kind.Buried,t.Bury,1);
                victim.Add(Kind.Air,t.Air,t.AirMax);
                victim.Add(Kind.Bait,t.Bait,2);
            }
            if(n.Withdrawal) self.Add(Kind.Withdrawal,1,0);
            self.Add(Kind.Cough,n.Cough,1);
            self.Add(Kind.Crash,n.Crash,.74f);
            if(n.Rush>0) self.Add(Kind.Rush,n.Rush,n.ShortRush?5:10);
            else self.Add(Kind.Lit,n.Nicotine,n.Perfect?7:6);
            self.Add(Kind.Dig,k.Dig,k.Hyper?.2f:2);
            RenderBodies(k.Dig>0);
        }

        public void RenderBodies(bool hidden)
        {
            centers.Clear(); offsets.Clear(); colors.Clear(); texcoords.Clear(); indices.Clear();
            if(!hidden) Body(self,player,true);
            Body(victim,dummy,false);
            mesh.Clear();
            if(centers.Count==0) return;
            mesh.SetVertices(centers);
            mesh.SetUVs(0,texcoords);
            mesh.SetUVs(1,offsets);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            var bounds=mesh.bounds;
            bounds.Expand(1);
            mesh.bounds=bounds;
        }

        static void Fill(Rect rect,Color c)
        {
            GUI.color=c;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
        }

        static float Width(Mark m) => m.stacks>0?69:m.total==0?28:52;
        void DrawRow(Row row,float x,float y,float w)
        {
            if(row.count==0 || y<2 || x<0 || x>w) return;
            float length=0;
            for(int i=0;i<row.count;i++) length+=Width(row.marks[i]);
            x=Round(Clamp(x-length*.5f,4,w-length-4));
            y=Round(y);
            for(int i=0;i<row.count;i++)
            {
                var m=row.marks[i];
                float width=Width(m);
                var tint=palette[(int)m.kind];
                Fill(new Rect(x,y,width-2,24),new Color(.072f,.045f,.042f,.94f));
                GUI.color=tint;
                GUI.DrawTextureWithTexCoords(new Rect(x+2,y+1,20,20),atlas,UV(m.kind));
                if(m.stacks>0) GUI.Label(new Rect(x+21,y,17,21),stacks[Min(5,m.stacks)],label);
                if(m.total>0)
                {
                    GUI.color=Color.white;
                    GUI.Label(new Rect(x+width-31,y,28,21),times[Clamp(CeilToInt(m.remaining*10),1,100)],label);
                    Fill(new Rect(x,y+22,(width-2)*Clamp01(m.remaining/m.total),2),tint);
                }
                x+=width;
            }
        }

        public void Draw(Camera view,float scale)
        {
            if(kit==null || kit.N.Channel>0) return;
            var n=kit.N;
            DrawMarkers(view,scale,kit.Dig>0,kit.Targets[0].Bury>0,n.Drag+n.Misfire+n.Exhale>0,
                kit.LastSkill=="Chomp" && kit.Feedback>0);
        }

        public void DrawMarkers(Camera view,float scale,bool hidden=false,bool buried=false,bool close=false,bool shift=false)
        {
            if(label==null)
            {
                label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=12,fontStyle=FontStyle.Bold,padding=new RectOffset()};
                label.normal.textColor=Color.white;
            }
            var original=GUI.color;
            float w=Screen.width/scale,h=Screen.height/scale;
            var p=view.WorldToScreenPoint(dummy.position+Vector3.up*(1.5f+(buried?1:0)));
            float x=p.x/scale,y=h-p.y/scale;
            if(shift) x+=x+270<w?164:-164;
            bool visible=p.z>0 && y>82 && !(close && p.x/scale>w*.58f-110 && y<h*.53f);
            if(visible) DrawRow(victim,x,y-82,w);
            var a=view.WorldToScreenPoint(player.position+Vector3.up*(hidden?.55f:1.93f));
            float ax=a.x/scale,ay=h-a.y/scale-26;
            if(visible && victim.count>0 && Abs(ax-x)<220 && ay>y-110 && ay<y) ax+=ax+300<w?220:-220;
            if(a.z>0 && !close) DrawRow(self,ax,ay,w);
            GUI.color=original;
        }

        public void Dispose()
        {
            Object.Destroy(body);
            Object.Destroy(mesh);
            Object.Destroy(material);

        }
    }
}
