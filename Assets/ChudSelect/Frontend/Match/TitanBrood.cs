using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // Pose only. Every contact, target and cooldown comes from the shared hunt.
    internal sealed class TitanBrood
    {
        sealed class Larva
        {
            readonly Transform body;
            readonly SkinnedMeshRenderer skin;
            readonly Material coat;
            readonly Mesh hatchling,cinder;
            readonly int roll,twist,left,right,gape;
            readonly int breath,coil,strike,flinch,emerge,burst;
            int death=-1,lastTick=-1,lastBirth=-1;
            float stride,lastX,lastZ,size=1.17f;
            Vector3 origin;
            Quaternion orientation;

            public Larva(Transform parent,GameObject source,Mesh red,Shader shader,Texture2D portrait)
            {
                body=new GameObject("Chuddle • hatchling").transform;
                body.SetParent(parent,false);
                body.localScale=Vector3.one*1.17f;
                skin=Object.Instantiate(source,body,false).GetComponentInChildren<SkinnedMeshRenderer>();
                coat=new Material(shader);
                coat.SetFloat("_Kind",4);
                coat.SetTexture("_Paint",portrait);
                coat.SetTexture("_Patina",Resources.Load<Texture2D>("DanielHarbour/Patina"));
                skin.sharedMaterial=coat;
                var mesh=hatchling=skin.sharedMesh;
                cinder=red;
                roll=mesh.GetBlendShapeIndex("Roll");
                twist=mesh.GetBlendShapeIndex("Twist");
                left=mesh.GetBlendShapeIndex("Left");
                right=mesh.GetBlendShapeIndex("Right");
                gape=mesh.GetBlendShapeIndex("Gape");
                breath=mesh.GetBlendShapeIndex("Breath");
                coil=mesh.GetBlendShapeIndex("Coil");
                strike=mesh.GetBlendShapeIndex("Strike");
                flinch=mesh.GetBlendShapeIndex("Flinch");
                emerge=mesh.GetBlendShapeIndex("Emerge");
                burst=mesh.GetBlendShapeIndex("Burst");
                skin.localBounds=new Bounds(Vector3.zero,Vector3.one*5.6f);
                if(Min(roll,twist,left,right,gape,breath,coil,strike,flinch,emerge,burst)<0)Debug.LogWarning("Hatchling channels incomplete");
                body.gameObject.SetActive(false);
            }

            void Pose(int key,float amount)
            {
                if(key>=0)skin.SetBlendShapeWeight(key,100*amount);
            }

            // Borrow dormant models only during the prelude. No combat slots
            // are spawned, targeted or killed by the theft.
            public void Run(Vector3 point,float yaw,float t,float distance,float speed,float grab,float stumble)
            {
                body.gameObject.SetActive(true);
                float walk=Clamp01(speed*19);
                float phase=distance*3.4f;
                float gait=walk*Sin(phase);
                Pose(breath,.34f+.22f*Sin(t*.064f));
                Pose(coil,.32f*(1-walk)*(1-grab));
                Pose(left,Max(0,gait));Pose(right,Max(0,-gait));
                Pose(gape,grab);Pose(flinch,Abs(stumble));
                Pose(roll,.52f*gait);Pose(twist,.45f*walk*Cos(phase));
                coat.SetColor("_Tint",new Color(.012f,.047f,.047f));
                coat.SetFloat("_Glow",.31f+.28f*grab);
                body.SetPositionAndRotation(point+Vector3.up*(.09f*Abs(gait)+.28f*grab),
                    Quaternion.Euler(-21*grab-18*Abs(stumble),yaw+180,5*gait+39*stumble));
            }
            public void Hide()=>body.gameObject.SetActive(false);

            public void Sample(BattlePlayer p,int tick,int slot,SharedBattle game)
            {
                if(p==null || p.Hp<=0)
                {
                    if(!body.gameObject.activeSelf)return;
                    if(death<0)
                    {
                        death=tick;
                        origin=body.position;
                        orientation=body.rotation;
                    }
                    int variant=(slot+death)%3;
                    float fall=Clamp01((tick-death)/(24f+5*variant));
                    float side=((slot+death)&1)==0?1:-1;
                    float split=1-Pow(1-fall,4);
                    Pose(burst,split);
                    Pose(gape,1-split);
                    body.position=origin+orientation*new Vector3(side*fall*.82f,
                        (3.5f+variant)*fall*(1-fall)-fall*fall,fall*(variant-.5f));
                    body.rotation=orientation*Quaternion.Euler(fall*(65+110*variant),side*fall*95,side*fall*143);
                    body.localScale=Vector3.one*size*(1-SmoothStep(0,1,InverseLerp(.68f,1,fall)));
                    coat.SetColor("_Tint",new Color(.06f,game.MutationCinematic?.09f:.43f,.075f)*Clamp01(1-6*fall));
                    if(fall>=1)body.gameObject.SetActive(false);
                    return;
                }
                death=-1;
                // Both single-material FBXs share the same axes and ordered
                // morph channels. Keep one renderer per slot across phases.
                bool enraged=game.SecondClaw && cinder!=null;
                var target=enraged?cinder:hatchling;
                if(skin.sharedMesh!=target)
                {
                    skin.sharedMesh=target;
                    skin.localBounds=new Bounds(Vector3.zero,Vector3.one*5.6f);
                }
                bool eating=p.Bite< -55;
                float gulp=eating?InverseLerp(-88,-55,p.Bite):1;
                float chew=eating?Sin(gulp*PI*4)*.5f+.5f:0;
                size=1.17f+.48f*(p.Feeds-1+SmoothStep(0,1,gulp));
                body.localScale=new Vector3(1+.13f*chew,1-.18f*chew,1+.05f*chew)*size;
                if(!body.gameObject.activeSelf)body.gameObject.SetActive(true);
                if(lastTick!=tick || lastBirth!=p.Born)
                {
                    int dt=tick-lastTick;
                    float speed=dt>0 && lastBirth==p.Born ? Sqrt(Pow(p.X-lastX,2)+Pow(p.Z-lastZ,2))*60/dt : 0;
                    stride=MoveTowards(stride,Clamp01(speed*.33f),.22f*Max(1,dt));
                    lastTick=tick;lastBirth=p.Born;lastX=p.X;lastZ=p.Z;
                }
                float age=tick-p.Born;
                float phase=age*(enraged?.44f:.34f)+slot*2.4f;
                float wind=p.Bite>0?InverseLerp(31,1,p.Bite):0;
                float snap=!eating && p.Bite<0?1-InverseLerp(-55,-42,p.Bite):0;
                float walk=stride*(1-Max(wind,snap));
                float air=.5f+.5f*Sin(age*.087f+slot*2.41f);
                float start=1-SmoothStep(0,1,age/16f);
                float recoil=Clamp01(p.Flash*6);
                Pose(burst,0);
                Pose(breath,air*(1-wind));
                float spring=p.Bite>0?InverseLerp(11,1,p.Bite):0;
                float arc=Sin(PI*spring);
                Pose(coil,Min(1,wind*1.6f)*(1-spring));
                Pose(strike,Max(spring,snap*snap));
                Pose(flinch,recoil);
                Pose(emerge,start);
                Pose(roll,Sin(phase)*(.4f+.56f*walk));
                Pose(twist,Cos(phase)*(.4f+.56f*walk));
                Pose(left,Max(0,Sin(phase))*walk);
                Pose(right,Max(0,-Sin(phase))*walk);
                Pose(gape,eating?chew:Max(SmoothStep(0,1,wind*1.4f),(.085f*air+.21f*recoil)*(1-snap)));
                var heading=Quaternion.Euler(0,p.Yaw,0);
                float rise=SmoothStep(-1,0,age/14);
                body.position=new Vector3(p.X,game.WalkingFloor(p.X,p.Z)+p.Y+rise+.88f*arc+.09f*walk*Abs(Sin(phase))+.09f*wind+.11f*snap,p.Z)+heading*Vector3.forward*(.34f*snap-.43f*wind*(1-spring));
                // Blender's +Y mouth imports facing -Z. Apply the axis correction
                // after the lunge so the open jaw points along the attack cone.
                body.rotation=heading*Quaternion.Euler(-35*wind+44*spring+32*snap+21*chew,(4+walk*5)*Sin(phase),(4+6*walk)*Cos(phase))*Quaternion.Euler(0,180,0);
                // The two guards take on the gold of the exposed plate.
                // Red bite anticipation still takes priority over their role.
                var baseTint=game.IsSentry(p)?new Color(.48f,.23f,.012f):
                    enraged?new Color(.064f,.004f,.001f):new Color(.012f,.047f,.047f);
                coat.SetColor("_Tint",baseTint+new Color(1.65f,.17f,.022f)*Min(1,wind*1.62f)+Color.white*Clamp01(p.Flash*5));
                float heat=enraged?.22f+.12f*air+.36f*wind:0;
                coat.SetFloat("_Glow",.25f+heat+.79f*wind+.23f*snap+.22f*p.Feeds+.6f*chew);
            }

            public void Dispose()
            {
                Object.Destroy(coat);
                Object.Destroy(body.gameObject);
            }
        }

        bool stealing;
        public void Thief(int index,Vector3 point,float yaw,float t,float distance,float speed,float grab,float stumble)
        {
            stealing=true;
            swarm[index]?.Run(point,yaw,t,distance,speed,grab,stumble);
        }

        float aftermath;
        readonly Larva[] swarm=new Larva[SharedBattle.BroodLimit];
        public TitanBrood(Transform root)
        {
            var source=Resources.Load<GameObject>("Titan/Hatchling");
            var shader=Resources.Load<Shader>("Titan/Vespers");
            var portrait=Resources.Load<Texture2D>("Titan/ChuddlePortrait");
            if(!source || !shader || !portrait){Debug.LogWarning("Missing Titan brood model, shader or portrait");return;}
            var red=Resources.Load<GameObject>("Titan/Cinder");
            var cinder=red?red.GetComponentInChildren<SkinnedMeshRenderer>()?.sharedMesh:null;
            var blue=source.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
            if(cinder && cinder.blendShapeCount==blue.blendShapeCount)
            {
                for(int i=0;i<blue.blendShapeCount;i++)
                    if(blue.GetBlendShapeName(i)!=cinder.GetBlendShapeName(i)){cinder=null;break;}
            }
            else cinder=null;
            if(!cinder)Debug.LogWarning("Missing or incompatible Cinder morphs, using the hatchling");
            for(int i=0;i<swarm.Length;i++)swarm[i]=new Larva(root,source,cinder,shader,portrait);
        }

        public void Tick(SharedBattle b)
        {
            if(stealing)
            {
                if(b.HuntTick < -350)return;
                for(int i=0;i<3;i++)swarm[i]?.Hide();
                stealing=false;
            }
            // The authoritative clock freezes at victory. Finish only the visual fall.
            if(b.Winner>=0)aftermath=Min(40,aftermath+Time.unscaledDeltaTime*60);
            for(int i=0;i<Min(swarm.Length,b.Brood.Length);i++)
                swarm[i]?.Sample(b.Winner>=0?null:b.Brood[i],b.HuntTick+(int)aftermath,i,b);
        }

        public void Dispose()
        {
            foreach(var larva in swarm)larva?.Dispose();
        }
    }
}
