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
        // TEXCOORD1 is zero for world geometry and camera-space for soft sprites.
        readonly List<Vector2> offsets=new List<Vector2>(4096);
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
            if(whine)Object.Destroy(whine.clip);
            Object.Destroy(mesh); Object.Destroy(ink); Object.Destroy(root.gameObject);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,Motif art=Motif.Diamond,float progress=1)
        {
            int i=points.Count;
            uv.Add(new Vector4(0,0,(int)art,progress));uv.Add(new Vector4(1,0,(int)art,progress));
            uv.Add(new Vector4(1,1,(int)art,progress));uv.Add(new Vector4(0,1,(int)art,progress));
            points.Add(root.InverseTransformPoint(a)); points.Add(root.InverseTransformPoint(b));
            points.Add(root.InverseTransformPoint(c)); points.Add(root.InverseTransformPoint(d));
            for(int n=0;n<4;n++)colors.Add(tint);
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
        public Vector3 Muzzle;
        public bool Flash,Heavy;
        public float Shield;
        void Sprite(Vector3 p,float radius,Color color,Motif art,float spin=0)
        {
            int i=points.Count;
            Quad(p,p,p,p,color,art);
            while(offsets.Count<points.Count)offsets.Add(Vector2.zero);
            var x=new Vector2(Cos(spin),Sin(spin))*radius;
            var y=new Vector2(-x.y,x.x);
            offsets[i]=-x-y;offsets[i+1]=x-y;offsets[i+2]=x+y;offsets[i+3]=y-x;
        }

        float slide=-1,force;
        Vector3 travel;
        readonly Vector3[] soles=new Vector3[2],starts=new Vector3[2],pushOff=new Vector3[2];
        internal void Slide(float normalizedAge,Vector3 left,Vector3 right,Vector3 velocity)
        {
            if(normalizedAge>=0)
            {
                bool start=slide<0 || normalizedAge<slide;
                if(start)
                {
                    velocity.y=0;
                    force=Clamp(velocity.magnitude/10,.55f,1.4f);
                    travel=velocity.normalized;
                }
                for(int foot=0;foot<2;foot++)
                {
                    Vector3 p=foot==0?left:right;
                    p.y=Min(left.y,right.y)-.103f;
                    if(start)starts[foot]=p;
                    if(start || normalizedAge<.22f)pushOff[foot]=p;
                    if(start || normalizedAge<.51f)soles[foot]=p;
                }
            }
            slide=normalizedAge;
        }
        void Skid()
        {
            if(slide<0 || slide>=1)return;
            var across=Vector3.Cross(Up,travel);
            float fade=1-SmoothStep(0,1,InverseLerp(.38f,1,slide));
            for(int foot=0;foot<2;foot++)
            {
                Vector3 side=foot==0?-across:across;
                var heel=soles[foot];
                var tail=starts[foot]-travel*(force*.65f*Clamp01(slide*5));
                var width=side*.105f;
                Quad(tail-width*.3f,heel-width,heel+width,tail+width*.3f,new Color(.065f,.035f,.025f,.83f*fade),Motif.Comet);
                Quad(tail,heel,heel+width*.45f,tail+width*.25f,new Color(1,.72f,.42f,.66f*fade),Motif.Comet);
                for(int n=0;n<11;n++)
                {
                    float t=InverseLerp(.027f*n,.64f+.034f*n,slide);
                    if(t<=0 || t>=1)continue;
                    float seed=Sin(31*n+7*foot+2);
                    var source=n<6?starts[foot]:pushOff[foot];
                    var dir=side*(.59f+.41f*seed)-travel*(.64f+.46f*Cos(n*4));
                    float opacity=Min(1,t*9)*(1-t);
                    if(n%2==0)
                    {
                        var p=source+dir*(force*t*(2-t))+Up*(.045f+.27f*t);
                        Sprite(p,(.11f+.23f*t+.04f*seed)*force,new Color(.88f,.66f,.43f,.68f*opacity),Motif.Dust,n+t*seed);
                    }
                    else
                    {
                        var p=source+dir*(force*1.33f*t)+Up*((.28f+.18f*seed)*Sin(PI*t));
                        Sprite(p,.038f*force,new Color(.36f,.21f,.105f,opacity),Motif.Chip,seed+t*9);
                    }
                }
            }
        }

        public Vector3? ShotEnd;
        readonly (BenController.Shot shot,Vector3 origin,Vector3? end)[] launches=new (BenController.Shot,Vector3,Vector3?)[16];
        int rounds;
        static readonly Color Cream=new Color(2.4f,1.93f,.95f),Arc=new Color(.27f,1.38f,2.6f);
        void Ribbon(Vector3 start,Vector3 end,float width,Color rim,Color core)
        {
            var wing=Vector3.Cross(Up,end-start).normalized*width;
            Quad(start-wing*.12f,end-wing,end+wing,start+wing*.12f,rim,Motif.Comet);
            var v=Up*width*.68f;
            Quad(start-v*.12f,end-v,end+v,start+v*.12f,rim,Motif.Comet);
            v*=.38f;
            Quad(start-v*.1f,end-v,end+v,start+v*.1f,core,Motif.Comet);
        }
        AudioSource whine;
        public Vector3 FlightHead;
        Vector3 launch,impact;
        int burstTick=-100;
        bool flying;

        void Whistle(Vector3 pos)
        {
            if(!whine)
            {
                var source=new GameObject("Chud missile whistle");
                source.transform.SetParent(root,false);
                whine=source.AddComponent<AudioSource>();
                whine.spatialBlend=.86f;whine.minDistance=6;whine.volume=.42f;
                whine.dopplerLevel=.15f;whine.playOnAwake=false;
                const int rate=24000;
                var samples=new float[rate*4/10];
                float a=0;
                for(int i=0;i<samples.Length;i++)
                {
                    float t=i/(float)rate;
                    float hz=550+920*(1-Exp(-21*t))-710*t+58*Sin(115*t);
                    a+=2*PI*hz/rate;
                    float env=Clamp01(t*160)*Clamp01((.4f-t)*18)*Exp(-3*t);
                    samples[i]=env*(.38f*Sin(a)+.18f*Sin(2.01f*a)+.19f*Sin(.5f*a+Sin(64*t)));
                }
                whine.clip=AudioClip.Create("Cobalt shriek",samples.Length,1,rate,false);
                whine.clip.SetData(samples,0);
            }
            whine.transform.position=pos;
            whine.Play();
        }

        // The host sends the nose of the projectile each snapshot. Draw the wake
        // behind that point, never a second bullet running on a cosmetic timer.
        void Missile(BenController sim)
        {
            if(sim.InFlight)
            {
                Vector3 head=FlightHead;
                if(!flying)
                {
                    flying=true;launch=Muzzle;
                    Whistle(launch);
                }
                whine.transform.position=head;
                float length=Vector3.Distance(launch,head);
                var dir=(head-launch).normalized;
                var side=Vector3.Cross(dir,Up).normalized;
                var rise=Vector3.Cross(side,dir);
                float body=Min(2.25f,length);
                var nozzle=head-dir*body;
                var blue=new Color(.025f,.18f,1.8f);
                var core=new Color(.89f,1.4f,2);
                float size=.44f*Clamp01(length/1.45f);
                var shoulder=head-dir*(body*.42f);
                // Pointed, bright nose, indigo casing and a flared exhaust collar.
                Ribbon(head,shoulder,size*1.46f,blue,core);
                Ribbon(nozzle-dir*.22f,shoulder,size*1.55f,blue,Ice);
                Ribbon(shoulder,nozzle,size*1.4f,blue,core);
                for(int i=0;i<10;i++)
                {
                    float angle=i*(PI*.2f)+now*.24f;
                    var radial=side*Cos(angle)+rise*Sin(angle);
                    var ridge=shoulder+radial*size;
                    var vent=nozzle+radial*size*.86f;
                    Ribbon(head,ridge,.072f,Ice,core);
                    Ribbon(ridge,vent,.09f,blue,i%2==0?core:Ice);
                    Ribbon(vent,vent-dir*.25f+radial*.12f,.09f,Violet,Ice);
                    float trail=Min(Max(0,length-body),3.4f+1.35f*Sin(angle*3));
                    Ribbon(vent-dir*trail+radial*.15f,vent,.11f,blue,Ice);
                }
                Sprite(shoulder,size*1.9f,blue,Motif.Glow);
                Sprite(nozzle,size*1.65f,Ice,Motif.Spark,now*.37f);
                Ribbon(head-dir*Min(7,length),nozzle,.49f,Violet,core);
            }
            else if(flying)
            {
                flying=false;whine.Stop();
                impact=FlightHead;
                burstTick=now;
            }
            float fade=1-(now-burstTick)/10f;
            if(fade<=0)return;
            Sprite(impact,1.45f*fade,Ice,Motif.Glow);
            Sprite(impact,1.15f*fade,Color.white,Motif.Spark,fade);
            for(int j=0;j<12;j++)
            {
                var ray=Ray(j*2.4f)+Up*(j%5-2)*.55f;
                Ribbon(impact+ray*(1.8f-1.55f*fade),impact+ray*(1.8f-fade),.085f*fade,Violet,Ice);
            }
        }

        void Tracer(BenController.Shot p)
        {
            // Freeze the point of discharge instead of dragging the trail with a strafing player.
            float distance=(p.Piercing?24:ShotEnd.HasValue?18:17)-p.Range;
            if(distance<=p.Speed/60+.001f)
                launches[rounds++%launches.Length]=(p,Muzzle,ShotEnd);
            var dir=At(p.Direction,p.Slope);
            var head=At(p.Position,p.Y);
            for(int i=0;i<launches.Length;i++)
                if(launches[i].shot==p)
                {
                    var start=launches[i].origin;
                    if(launches[i].end is Vector3 end)
                    {
                        float length=(end-start).magnitude;
                        if(length<.001f)return;
                        if(p.Blue && distance>=length)
                        {
                            float burst=(distance-length)/4;
                            if(burst<1)
                            {
                                float scale=.72f;
                                Sprite(end,scale*(.4f+burst),new Color(.02f,.32f,1.9f,1-burst),Motif.Impact,burst);
                                Sprite(end,scale*(1-burst),Ice,Motif.Spark,-burst*.6f);
                            }
                            return;
                        }
                        if(distance>length+2)return;
                        dir=(end-start)/length;
                        distance=Min(length,distance);
                        head=start+dir*distance;
                    }
                    else head=Vector3.Lerp(start+dir*distance,head,Clamp01(distance/12));
                    break;
                }
            if(p.Blue)
            {
                // Counter-rotating streamers leave the cyan core readable from behind the gun.
                float size=.18f;
                float reach=Min(distance,2.6f);
                var blue=new Color(.025f,.24f,1.8f,.95f);
                var white=new Color(.78f,1.4f,2);
                var across=Vector3.Cross(dir,Up).normalized;
                var rise=Vector3.Cross(across,dir);
                var back=head-dir*reach;
                Ribbon(back,head,size*1.45f,blue,Ice);
                Ribbon(back,head,size*.52f,Ice,white);
                for(int side=-1;side<=1;side+=2)
                {
                    var previous=head;
                    for(int j=1;j<=12;j++)
                    {
                        float u=j/12f,angle=9*u-distance*1.1f;
                        var next=head-dir*(reach*u)+(across*Cos(angle)+rise*Sin(angle))*(side*size*1.52f*Sin(PI*u));
                        Ribbon(next,previous,size*.19f,blue,Ice);
                        previous=next;
                    }
                }
                Sprite(head,size*2.1f,blue,Motif.Glow);
                Sprite(head,size,Ice,Motif.Storm,distance*.35f);
                Sprite(head,size*.62f,white,Motif.Spark,-distance*.42f);
                return;
            }
            bool heavy=p.Kind==Skill.Heavy;
            var rim=p.Piercing?Violet:heavy?Hot:Gold;
            var core=p.Piercing?Arc:Cream;
            float width=heavy?.13f:.069f;
            var tail=head-dir*Min(distance,heavy?2.5f:p.Piercing?1.9f:1.37f);
            Ribbon(tail,head,width,rim,core);
            Sprite(head,width*1.5f,core,Motif.Glow);
            if(heavy)
            {
                var spread=Vector3.Cross(dir,Up)*.17f;
                Ribbon(tail+spread,head,.038f,rim,core);
                Ribbon(tail-spread,head,.038f,rim,core);
                Sprite(head,.22f,core,Motif.Spark,distance*.31f);
            }
        }

        readonly (int born,Vector3 at,bool heavy,bool piercing)[] impacts=new (int,Vector3,bool,bool)[12];
        int now,hitCount;
        readonly Vector3[] firedFrom=new Vector3[12];
        internal void Impact(Vector3 point,bool heavy,bool piercing)
        {
            var face=point-root.forward*.42f;
            impacts[hitCount++%impacts.Length]=(now+1,face,heavy,piercing);
        }
        void Sparks()
        {
            for(int i=0;i<Min(hitCount,impacts.Length);i++)
            {
                var hit=impacts[i];
                float age=(now-hit.born)/(hit.heavy?14f:9f);
                if(age<0 || age>=1)continue;
                float size=hit.heavy?1.6f:1;
                var tint=hit.piercing?Arc:Cream;
                tint.a=1-age;
                if(now==hit.born)firedFrom[i]=Muzzle;
                // Short hitscan burn-in connects the muzzle to a confirmed hit,
                // including close targets hidden behind the shoulder in chase view.
                if(age<.52f)
                {
                    float flash=1-age/.52f;
                    var ember=hit.piercing?Violet:hit.heavy?Hot:Gold;
                    ember.a=flash*.85f;
                    Ribbon(Vector3.Lerp(firedFrom[i],hit.at,age),hit.at,.082f*size*flash,ember,tint);
                    Sprite(hit.at,.54f*size*flash,ember,Motif.Glow,i);
                }
                Sprite(hit.at,.49f*size*tint.a,tint,Motif.Impact,i);
                for(int n=0;n<7;n++)
                {
                    var dir=Ray(n*2.4f+i)+Up*(.43f+.62f*Sin(n*17+i));
                    var end=hit.at+dir*((.1f+age*.7f)*size)-Up*(age*age*.27f);
                    Ribbon(end-dir*(.26f*tint.a),end,.044f*tint.a,tint,tint);
                }
            }
        }
        readonly (int born,Vector3 pos,Vector3 velocity)[] shells=new (int,Vector3,Vector3)[16];
        int spent;
        public void Eject(int tick,Vector3 port,Vector3 side,bool heavy)
        {
            shells[spent++%shells.Length]=(tick,port,side*(2+.4f*Sin(tick))+Up*(heavy?3:2.1f)-root.forward*.75f);
        }

        void Brass(BenController sim)
        {
            if(Flash)
            {
                var light=sim.Missile || sim.BlueBolt?Ice:sim.Glide>0?Arc:Heavy?Hot:Gold;
                float r=sim.Missile?.6f:sim.BlueBolt?.41f:Heavy?.35f:.21f;
                Sprite(Muzzle,r*1.65f,light,Motif.Glow);
                Sprite(Muzzle,r,Cream,Motif.Spark,sim.Tick*1.17f);
                for(int n=-1;n<=1;n++)
                    Ribbon(Muzzle+(root.forward*(n==0?2.2f:1.15f)+root.right*n+Up*.18f)*r,Muzzle,r*.48f,light,Cream);
            }
            for(int i=0;i<Min(spent,shells.Length);i++)
            {
                var shell=shells[i];
                float t=(sim.Tick-shell.born)/60f;
                if(t>.68f)continue;
                var p=shell.pos+shell.velocity*t-Up*(8*t*t);
                if(p.y<.03f)continue;
                var end=(Ray(i+17*t)+Up*Cos(24*t))*.066f;
                var width=Vector3.Cross(end,root.forward).normalized*.025f;
                Quad(p-end-width,p+end-width,p+end+width,p-end+width,Gold,Motif.Silk);
                Sprite(p-end,.037f,Cream,Motif.Glow);
            }
        }

        public void Capture(BenController sim)
        {
            foreach(var e in sim.Events)
            {
                if(sim.Arena && (e.Kind==Skill.Q || e.Kind==Skill.Splash))continue;
                if(e.Radius>0 || e.Damage>0) pulses.Add((e,sim.Tick));
            }
        }
        public void Draw(BenController sim,IReadOnlyList<BenTarget> foes,Transform hand,float bellPhase)
        {
            uv.Clear();points.Clear(); indices.Clear(); colors.Clear();offsets.Clear();
            now=sim.Tick;
            Skid();
            Sparks();
            Brass(sim);
            Missile(sim);
            if(Shield>0 && !sim.Down)
            {
                // A broken shield immediately loses its facets, even while the speed ring lasts.
                var center=At(sim.Position,sim.Y+.23f);
                for(int i=0;i<8;i++)
                {
                    float a=i*PI*.25f+sim.Tick*.015f;
                    var l=Ray(a-.35f);var r=Ray(a+.35f);
                    var top=Up*(1.23f+.085f*Sin(a*2));
                    Quad(center+l*.86f,center+r*.86f,center+r+top,center+l+top,new Color(.1f,.8f,1,.34f),Motif.Silver);
                    Gem(center+Ray(a)+top,.06f,Ice,a);
                }
            }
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
                if(p.Kind!=Skill.Q){Tracer(p);continue;}
                if(sim.Arena)continue;
                Vector3 head=At(p.Position,p.Y), back=head-At(p.Direction,p.Slope);
                Vector3 side=Vector3.Cross(Up,head-back).normalized*p.Radius*.13f;
                Quad(back-side,head-side,head+side,back+side,Hot,Motif.Comet);
                var h=Up*p.Radius*.16f;
                Quad(back-h,head-h,head+h,back+h,Hot,Motif.Comet);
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
            while(offsets.Count<points.Count)offsets.Add(Vector2.zero);
            mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetUVs(1,offsets,0,points.Count); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
        }
    }
}
