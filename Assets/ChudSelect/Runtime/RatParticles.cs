using UnityEngine;
using static UnityEngine.Mathf;
namespace ChudSelect
{
    // Reuse world-space emitters. Presentation randomness is separate from gameplay.
    sealed class RatParticles
    {
        readonly ParticleSystem sparks,dust,shards,loam;
        readonly Material[] mats=new Material[4];
        readonly Transform jaws,upper,lower;
        readonly Material enamel;
        readonly Camera view;
        float biteAge=1;
        bool snapped;
        const float Duration=.264f;
        readonly Transform root, mouth;
        readonly System.Random rand=new System.Random(278);
        static readonly Color Gold=new Color(1,.62f,.09f), Ember=new Color(1,.19f,.025f),
            Acid=new Color(.59f,1,.105f), Earth=new Color(.38f,.24f,.15f);
        float prevSlam,prevAttack,prevPlunge,prevDig,prevErupt,prevRush,prevExhale,prevDrag;
        int hits,airEntries;
        float ambient, trailTick;
        RatCombat last;
        float Range(float a,float b)=>Lerp(a,b,(float)rand.NextDouble());
        static Vector3 Radial(float a)=>new Vector3(Sin(a),0,Cos(a));
        public RatParticles(Transform player, Camera camera)
        {
            root=player;
            var all=root.GetComponentsInChildren<Transform>(true);
            mouth=System.Array.Find(all,t=>t.name=="SocketMouth");
            mats[0]=CombatArt.Paint(Motif.Star);
            mats[1]=CombatArt.Paint(Motif.Dust);
            mats[2]=CombatArt.Paint(Motif.Chip);
            sparks=Make("Spark",0);
            dust=Make("Dust",1);
            mats[3]=new Material(Resources.Load<Shader>("DanielHarbour/Loam"));
            loam=Make("Loam",3);
            shards=Make("Fragments",2);
            view=camera;
            jaws=new GameObject("Daniel • incisors").transform;
            var mesh=Object.Instantiate(Resources.Load<GameObject>("Gnash"),jaws,false).transform;
            Vector3 origin=mesh.Find("Origin").position;
            Vector3 up=mesh.Find("Up").position-origin;
            var front=mesh.Find("Front").position-origin;
            mesh.rotation=Quaternion.Inverse(Quaternion.LookRotation(front,up))*mesh.rotation;
            mesh.localScale/=up.magnitude;
            upper=mesh.Find("TopTeeth");
            lower=mesh.Find("BottomTeeth");
            enamel=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            enamel.color=new Color(.57f,.34f,.115f);
            enamel.SetFloat("_Smoothness",.3f);
            enamel.EnableKeyword("_EMISSION");
            foreach(var r in mesh.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial=enamel;
            jaws.gameObject.SetActive(false);
        }
        ParticleSystem Make(string label,int style)
        {
            var p=new GameObject(label).AddComponent<ParticleSystem>();
            p.transform.SetParent(root,false);
            p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;
            main.playOnAwake=false;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=style==0?384:288;
            main.gravityModifier=style==2?1.55f:style==1 || style==3?0:.22f;
            var emission=p.emission; emission.enabled=false;
            var shape=p.shape; shape.enabled=false;
            var size=p.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,style==1 || style==3?AnimationCurve.EaseInOut(0,.3f,1,1.3f):
                AnimationCurve.EaseInOut(0,1,1,0));
            var renderer=p.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=mats[style];
            if(style==0)
            {
                renderer.renderMode=ParticleSystemRenderMode.Stretch;
                renderer.velocityScale=.043f;
                renderer.lengthScale=1.4f;
            }
            if(style==2)
            {
                var rot=p.rotationOverLifetime; rot.enabled=true;
                rot.z=new ParticleSystem.MinMaxCurve(-9,9);
            }
            var fade=p.colorOverLifetime; fade.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.76f,.32f),new GradientAlphaKey(0,1)});
            fade.color=gradient;
            p.Play();
            return p;
        }

        void Emit(ParticleSystem p,Vector3 pos,Vector3 v,Color col,float size,float life)
        {
            p.Emit(new ParticleSystem.EmitParams {position=pos,velocity=v,startColor=col,startLifetime=life,
                startSize=size,rotation=Range(-90,90)},1);
        }
        void Burst(Vector3 at,int count,Color color,float force,bool debris=false)
        {
            for(int i=0;i<count;i++)
            {
                Vector3 dir=Radial(i*2.4f+Range(-.3f,.3f));
                var v=(dir*Range(.32f,1)+Vector3.up*Range(-.12f,1))*force;
                Emit(sparks,at,v,i%3==0?Color.Lerp(color,Color.white,.55f):color,Range(.06f,.19f),Range(.14f,.43f));
                if(debris && i%2==0)
                    Emit(shards,at,v*.63f+Vector3.up*2,color,Range(.09f,.245f),Range(.27f,.63f));
            }
        }
        void BreakGround(Vector3 center,bool outward,bool lit)
        {
            // Irregular fans with a clear core. The low layer travels ahead of the columns.
            int fans=outward?13:8;
            float seed=Range(0,6.28f);
            for(int j=0;j<fans;j++)
            {
                float theta=seed+6.283f*j/fans+Range(-.14f,.14f);
                var dir=Radial(theta);
                float height=Range(1.7f,4.4f);
                var rim=center+dir*(outward?.47f:Range(.93f,1.44f));
                var drift=outward?dir*Range(4,6):dir*-2.65f+Radial(theta+1.57f)*1.1f;
                Emit(loam,rim,drift+Vector3.up*.43f,new Color(1,1,1,.75f),
                    outward?2.3f:1.48f,outward?.77f:.43f);
                for(int i=1;i<=3;i++)
                {
                    var jet=drift*.46f+Vector3.up*(outward?height*i/3f:.32f*i);
                    Emit(loam,rim,jet,new Color(.86f,.78f,.71f,.67f),Range(1.1f,1.85f),
                        outward?Range(.53f,.93f):.39f);
                    Emit(shards,rim,jet*1.57f+Vector3.up*1.4f,Earth,Range(.055f,.16f),outward?.7f:.34f);
                }
                if(outward)
                    Emit(sparks,rim,drift*1.62f+Vector3.up*height,lit?Ember:Gold,.067f,.23f);
            }
        }

        void Dirt(Vector3 at,float scale)
        {
            for(int i=0;i<14;i++)
            {
                var v=Radial(i*2.4f);
                Emit(dust,at+v*.73f,v*scale*1.9f+Vector3.up*Range(.48f,1.9f),Color.Lerp(new Color(.29f,.18f,.12f,.83f),new Color(.78f,.62f,.43f,.64f),Range(0,1)),Min(2.7f,scale*Range(1.15f,2.15f)),Range(.48f,.96f));
                Emit(shards,at+v*.23f,v*scale*3.2f+Vector3.up*Range(3,7),Earth,Range(.08f,.23f),.62f);
            }
        }
        // view.js gnash. Force one open and one fully snapped frame even at low FPS.
        void Chomp(RatCombat k,float range,float ground)
        {
            if(k.Attack>prevAttack)
            {
                biteAge=0;
                snapped=false;
                jaws.gameObject.SetActive(true);
            }
            if(k.Attack<=0 || biteAge>=Duration)
            {
                if(jaws.gameObject.activeSelf) jaws.gameObject.SetActive(false);
                return;
            }
            float f=k.BitePending>0?.39f*Clamp01(DanielBeat.Age(k)/DanielBeat.Contact):
                !snapped?.39f:Mathf.Lerp(.39f,1,InverseLerp(DanielBeat.Contact,DanielBeat.Duration,DanielBeat.Age(k)));
            var aim=k.BiteOrigin+k.BiteFacing*(range*.79f);
            float height=ground;
            if(k.ChompTarget>=0)
            {
                var target=k.Targets[k.ChompTarget];
                aim=target.Position;
                height=ground+target.Height;
            }
            var victim=new Vector3(aim.x,1.18f+height,aim.y);
            float close=f>=.38999f?1:Clamp01((f-.21f)/.18f);
            float after=Clamp01((f-.39f)/.61f);
            float gap=(.65f+.16f*Sin(PI*Min(1,f/.36f)))*(1-close*close*close)+.06f*Pow(Sin(PI*after),2);
            // Hold the compression on a real connection. A whiff folds away immediately.
            bool connected=k.ChompTarget>=0 && k.BitePending==0;
            float punch=connected?Exp(-6*after):0;
            if(!connected && k.BitePending==0) gap+=after*.36f;
            float size=.58f*(1+.04f*k.ChompStacks)*(1-SmoothStep(0,1,InverseLerp(.68f,1,f)));
            if(!connected && k.BitePending==0) size*=.77f*(1-SmoothStep(0,1,after*2));
            var cam=view.transform;
            float angle=k.Combo==1?-.27f:k.Combo==2?.28f:-.07f;
            var seam=victim+Vector3.up*(connected?.08f:.24f)-cam.forward*(.45f+.10f*punch);
            jaws.SetPositionAndRotation(seam,cam.rotation*Quaternion.Euler(12,22,-angle*Rad2Deg*(1-.48f*after)));
            float stretch=DanielBeat.Stretch(DanielBeat.Age(k));
            float heightScale=1+.23f*stretch-.24f*punch+.11f*Sin(PI*after);
            jaws.localScale=size*new Vector3(.66f/heightScale,heightScale,.83f);
            upper.position=seam+jaws.up*(size*gap);
            lower.position=seam-jaws.up*(size*gap);
            enamel.SetColor("_EmissionColor",connected?
                new Color(1,k.Lit?.28f:.54f,.09f)*(.045f+(.20f+.03f*k.ChompStacks)*punch):
                new Color(.04f,.018f,.005f));
            if(close>=1 && !snapped && k.BitePending==0)
            {
                snapped=true;
                if(k.ChompTarget<0) return;
                var at=seam-cam.forward*.33f;
                Burst(at,12+4*k.ChompStacks,Gold,5+k.ChompStacks,true);
                // Venom beads leave the compressed bite, then fall through the enamel spray.
                for(int i=0;i<16+4*k.ChompStacks;i++)
                {
                    float a=i*2.4f;
                    var jet=cam.right*(Cos(a)*Range(2,6))+cam.up*(Sin(a)*Range(1,4)+1.35f);
                    Emit(shards,at,jet-cam.forward*.78f,Acid,Range(.052f,.132f),Range(.23f,.48f));
                    if(i%3==0) Emit(dust,at+jet*.063f,jet*.43f,
                        new Color(.42f,.91f,.045f,.55f),Range(.48f,.83f),Range(.28f,.5f));
                }
                // The closed bite sheds a pair of fan-shaped rows of enamel chips.
                for(int j=-1;j<=1;j+=2)
                    for(int i=-4;i<=4;i++)
                    {
                        var velocity=cam.up*(j*Range(3,6))+cam.right*(i*1.5f)-cam.forward*1.2f;
                        Emit(shards,at+cam.right*(i*.11f),velocity,
                            i%2==0?Color.white:Gold,Range(.08f,.17f),Range(.19f,.38f));
                    }
                for(int i=0;i<12;i++)
                    Emit(sparks,at,cam.right*(Range(4,10)*(i%2==0?1:-1))+cam.up*Range(-3,4),
                        i%3==0?Color.white:k.Lit?Ember:Gold,Range(.13f,.29f),Range(.12f,.27f));
            }
            if(f>=1) biteAge=Duration;
        }
        public void Show(RatCombat k,bool clash=false,float range=RatCombat.BiteRange,float ground=0)
        {
            if(k!=last)
            {
                last=k;
                biteAge=1;
                hits=airEntries=0;
                prevSlam=prevAttack=prevPlunge=prevDig=prevErupt=prevRush=prevExhale=prevDrag=0;
                dust.Clear(); loam.Clear(); shards.Clear(); sparks.Clear();
            }
            var n=k.N;
            var world=root.position;
            var floor=new Vector3(world.x,.09f,world.z);
            var t=k.Targets[0];
            var victim=new Vector3(t.Position.x,1.18f+t.Height,t.Position.y);
            if(clash)jaws.gameObject.SetActive(false);
            else Chomp(k,range,ground);
            if(k.Attack>prevAttack)
                Burst(mouth.position+root.forward*.25f,7,k.Lit?Ember:Gold,2.7f);
            if(k.Hits>hits)
            {
                var color=k.Detonated>0?Gold:k.Lit?Ember:k.LastSkill=="Slash"?new Color(.9f,.19f,.08f):Color.white;
                if(k.LastSkill!="Chomp" && k.Detonated==0) Burst(victim,12,color,4);
                if(t.Bury>0) Dirt(victim-Vector3.up,2.1f);
            }
            if(k.SlamImpact>prevSlam)
            {
                for(int i=0;i<23;i++)
                {
                    Vector3 v=Radial(i*2.4f);
                    Emit(loam,floor+v*.47f,v*Range(6,9)+Vector3.up*.42f,Color.white,1.66f,.46f);
                    Emit(shards,floor+v*.61f,v*Range(3,6)+Vector3.up*Range(2,5),Earth,.13f,.52f);
                    Emit(sparks,floor+v*.74f,v*10+Vector3.up*.75f,Gold,.08f,.24f);
                }
            }
            prevSlam=k.SlamImpact;
            if(k.Plunge>prevPlunge || airEntries!=k.AirEntries) BreakGround(floor,false,k.Lit);
            airEntries=k.AirEntries;
            if(k.Dig>prevDig) Dirt(floor,.82f);
            if(k.Erupt>prevErupt && k.Erupt>.15f) BreakGround(floor,true,k.Lit);
            if(RatSmoke.Clicked(prevDrag,n.Drag,RatSmoke.FirstStrike) ||
               RatSmoke.Clicked(prevDrag,n.Drag,RatSmoke.SecondStrike))
                Burst(mouth.position+root.forward*.36f-Vector3.up*.14f,4,Gold,1.1f);
            if(n.Exhale>prevExhale) Burst(mouth.position+root.forward*.35f,n.Perfect?24:11,Gold,2.8f);
            if(n.Rush>prevRush)
            {
                Burst(world+Vector3.up,92,Ember,12,true);
                Burst(floor,36,Gold,9);
            }
            if(Time.time>=trailTick)
            {
                trailTick=Time.time+.04f;
                if(k.Dig>0) Dirt(floor,.94f);
                if(k.Plunge>0 || k.DivePitch>.18f || n.Rush>0)
                    Emit(sparks,world+Vector3.up*.62f,-root.forward*4+Vector3.up,k.Lit?Ember:Gold,.21f,.3f);
            }
            if(Time.time>=ambient)
            {
                ambient=Time.time+.085f;
                if(k.Sprinting) Emit(dust,floor-root.forward*.68f,Vector3.up*.64f,new Color(.55f,.53f,.4f,.36f),.83f,.39f);
                if(t.Stun>0)
                    for(int j=0;j<3;j++)
                        Emit(sparks,victim+Vector3.up*.95f+Radial(Time.time*7+j*2*PI/3)*.55f,Vector3.up*.26f,Gold,.18f,.13f);
                if(t.Burn>0) Burst(victim,3,Ember,2.2f);
                if(t.Poison>0)
                    for(int i=0;i<t.PoisonStacks;i++)
                        Emit(sparks,victim+Radial(Time.time*3+i*2*PI/t.PoisonStacks)*.85f,Vector3.up*1.4f,Acid,.16f,.28f);
                if(n.Channel>0)
                {
                    var v=Radial(Time.time*31);
                    Emit(sparks,world+v*3+Vector3.up*1.7f,-v*7,Gold,.21f,.46f);
                }
            }
            hits=k.Hits; prevAttack=k.Attack; prevDig=k.Dig; prevPlunge=k.Plunge;
            prevErupt=k.Erupt; prevExhale=n.Exhale; prevRush=n.Rush; prevDrag=n.Drag;
        }
        public void Dispose()
        {
            foreach(var mat in mats) Object.Destroy(mat);
            foreach(var p in new[]{sparks,dust,shards,loam}) Object.Destroy(p.gameObject);
            if(jaws) Object.Destroy(jaws.gameObject);
            Object.Destroy(enamel);
        }
    }
}
