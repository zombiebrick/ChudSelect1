using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    internal sealed partial class ZombieBrickView
    {
        // World-space sprites are sampled from the replicated cast clock. No
        // screen-space effect, camera, projectile or particle packet per observer.
        sealed class Marks
        {
            readonly ParticleSystem ps;
            readonly ParticleSystem.Particle[] particles=new ParticleSystem.Particle[192];
            readonly int tiles;
            int count;
            bool visible;

            public Marks(Transform root,string name,Material art,int columns)
            {
                tiles=columns*columns;
                var go=new GameObject(name){layer=root.gameObject.layer};
                go.transform.SetParent(root,false);
                ps=go.AddComponent<ParticleSystem>();
                ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=ps.main;
                main.playOnAwake=false;main.loop=false;main.startSpeed=0;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.maxParticles=particles.Length;
                var em=ps.emission;em.enabled=false;
                var shape=ps.shape;shape.enabled=false;
                var sheet=ps.textureSheetAnimation;
                sheet.enabled=true;sheet.numTilesX=columns;sheet.numTilesY=columns;
                sheet.frameOverTime=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,1));
                var draw=go.GetComponent<ParticleSystemRenderer>();
                draw.sharedMaterial=art;
                draw.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                draw.receiveShadows=false;
            }
            public void Add(Vector3 pos,int tile,float size,Color tint,float turn=0)
            {
                if(size<.012f || count>=particles.Length)return;
                particles[count++]=new ParticleSystem.Particle{
                    position=pos,startSize=size,startColor=tint,rotation=turn,
                    startLifetime=100,remainingLifetime=100*(1-(tile+.5f)/tiles)
                };
            }
            public void Commit()
            {
                if(count!=0 || visible)ps.SetParticles(particles,count);
                visible=count!=0;
                count=0;
            }
        }

        Marks candyMarks,lightMarks;
        Material stickers;
        static readonly Color Mango=new Color(1,.66f,.08f);
        static readonly Color Aqua=new Color(.21f,1,.93f);
        static readonly Color Rose=new Color(1,.22f,.59f);
        void BindMarks()
        {
            var stars=Resources.Load<Material>(FxPath+"StreetMagic");
            stickers=new Material(stars){name="Dream stickers",hideFlags=HideFlags.DontSave};
            stickers.SetTexture("_BaseMap",Resources.Load<Texture>("ZombieBrick/Chibi"));
            stickers.SetColor("_BaseColor",Color.white);
            stickers.SetFloat("_Cutoff",.32f);
            candyMarks=new Marks(show,"Electro World",stickers,3);
            lightMarks=new Marks(show,"Cast boundaries",stars,2);
        }
        static Vector3 Radial(float angle)=>new Vector3(Cos(angle),0,Sin(angle));
        void Boundary(Vector3 center,float radius,float remaining,Color color)
        {
            int n=Clamp(CeilToInt(radius*6),24,56);
            for(int i=0;i<n;i++)
            {
                var v=Radial(i*2*PI/n);
                lightMarks.Add(center+v*radius,3,(i%4==0?.6f:.31f)*(1.35f-.45f*remaining),color,45);
                if(i%3==0)lightMarks.Add(center+v*(radius*(1-remaining)),3,.3f,color);
            }
        }
        static readonly int Sakura=Shader.PropertyToID("_Sakura");
        MaterialPropertyBlock costume;

        // Expression writes a fresh property block each pose, so the ordinary
        // outfit returns even if a stun, death or reset cancels the sequence.
        void PinkCostume(int elapsed)
        {
            int left=BattlePlayer.PawDuration-elapsed;
            if(elapsed<0 || left<=0)return;
            float surge=left<=130?Clamp01(1-((130-left)%26)/12f):0;
            costume??=new MaterialPropertyBlock();
            skin.Renderer.GetPropertyBlock(costume);
            costume.SetVector(Sakura,new Vector4(Clamp01(left/10f),-.12f+2.24f*Clamp01(elapsed/18f),surge,0));
            skin.Renderer.SetPropertyBlock(costume);
        }

        void Coronation(int elapsed,Vector3 feet)
        {
            PinkCostume(elapsed);
            float seconds=elapsed/60f;
            float fade=Clamp01((BattlePlayer.PawDuration-elapsed)/10f);
            // Twin ribbons spiral from the shoes to a crown on the wind-up.
            // Each impact kicks a small pulse outwards along the same path.
            float beat=elapsed<42?0:Clamp01(1-((elapsed-42)%26)/14f);
            for(int i=0;i<24;i++)
            {
                float u=Repeat(seconds*.85f+(i/2)/12f,1);
                float h=Min(1,elapsed/18f);
                float a=seconds*5+u*5.6f+(i%2)*PI;
                float radius=.84f+.18f*Sin(PI*u)+beat*.32f;
                var pos=feet+Radial(a)*radius+Vector3.up*(.12f+2.5f*u*h);
                float size=(.16f+.14f*beat)*fade*Sin(PI*u);
                lightMarks.Add(pos,3,size,i%4<2?Color.white:Rose,a*Rad2Deg);
            }
            for(int i=0;i<8;i++)
            {
                float u=Repeat(seconds*.65f+i*.125f,1);
                float a=i*PI*.25f-seconds*3.2f;
                float y=.22f+u*2.3f;
                lightMarks.Add(feet+Radial(a)*(1.15f+.25f*beat)+Vector3.up*y,
                    0,.35f*fade*Sin(PI*u),Color.white,22*Sin(a));
            }
        }
        void CastMarks(BattlePlayer p)
        {
            Vector3 feet=transform.position;
            if(p.Overdrive)
            {
                float age=p.MusicAge,beat=IdolBeat.Pulse(age);
                float fade=Clamp01(Min(age*6,(10-age)*3));
                // Keep the center of the silhouette open. The crowned pickle and
                // rainbows stay recognizable even without the owner's camera pass.
                for(int i=0;i<6;i++)
                {
                    float a=i*PI/3+age*2;
                    float wave=Sin(2*a+age*3);
                    var pos=feet+Radial(a)*(1.32f+.16f*beat)+Vector3.up*(1.42f+.76f*wave);
                    candyMarks.Add(pos,(i+3*FloorToInt(age/2))%9,fade*(.55f+.18f*beat),Color.white,18*Cos(a));
                    for(int j=1;j<=4;j++)
                    {
                        float b=a-.12f*j;
                        lightMarks.Add(feet+Radial(b)*1.34f+Vector3.up*(1.42f+.76f*Sin(2*b+age*3)),
                            3,fade*(.26f-.046f*j),Color.HSVToRGB(Repeat(.16f*i+.16f*age+.04f*j,1),.84f,1));
                    }
                }
                for(int i=0;i<20;i++)
                    lightMarks.Add(feet+Radial(i*PI*.1f+age)*1.16f+Vector3.up*.11f,3,
                        fade*(.18f+beat*.12f),Color.HSVToRGB(Repeat(i*.05f+.27f*age,1),.86f,1));
            }
            if(p.SurfTicks>0)
            {
                for(int i=-1;i<=1;i+=2)
                    lightMarks.Add(board.position+transform.right*(i*.32f),3,.55f,Aqua,time*170);
            }
            if(p.StormCharge>0 && cannon.gameObject.activeSelf)
            {
                float power=p.StormCharge/(float)BattlePlayer.FullStorm;
                for(int i=0;i<10;i++)
                {
                    float a=i*.2f*PI+time*4;
                    var dir=transform.right*Cos(a)+Vector3.up*Sin(a);
                    lightMarks.Add(cannon.position+dir*(.5f+.38f*power),3,
                        (.16f+power*.21f)*(i%2==0?1:.58f),Mango,a*Rad2Deg);
                }
            }
            if(p.StormTicks>0)
                Boundary(Point(p.StormCenter,p.Deck+.15f),p.StormRadius,
                    p.StormTicks>40?(p.StormTicks-40)/44f:p.StormTicks%20/20f,Mango);
            if(p.BrickRecall>0 || p.BoulderReady)
            {
                float t=1-p.BrickRecall/(float)BattlePlayer.RecallTicks;
                float radius=p.BoulderReady?p.BoulderRadius:.22f+.22f*Pow(p.FieldCount,1f/3);
                var center=Store(feet,radius);
                for(int i=0;i<18;i++)
                {
                    float a=i*PI/9+time*3;
                    var v=Radial(a);
                    var point=Vector3.Lerp(feet+v*3,center+v*(radius+.18f),t);
                    lightMarks.Add(point+Vector3.up*(Sin(3*a)*.21f),3,i%3==0?.51f:.28f,Aqua);
                }
            }
            if(p.BoulderTicks>0)
                Boundary(Point(p.BoulderPoint,p.Deck+.15f),p.BlastRadius,p.BoulderTicks/(float)BattlePlayer.FlightTicks,Aqua);
            if(p.PawTicks>0)
            {
                Coronation(BattlePlayer.PawDuration-p.PawTicks,feet);
                int count=Min(6,1+(p.PawTicks-1)/26);
                int left=p.PawTicks-(count-1)*26;
                var target=Point(p.PawPoint,p.Deck+.16f);
                Boundary(target,3.6f,left/(count==6?42f:26f),Rose);
                for(int j=0;j<count;j++)
                    lightMarks.Add(feet+Vector3.up*2.98f+transform.right*((j-(count-1)*.5f)*.42f),
                        0,j==count-1?.52f:.35f,Color.white);
            }
            candyMarks.Commit();
            lightMarks.Commit();
        }
    }
}
