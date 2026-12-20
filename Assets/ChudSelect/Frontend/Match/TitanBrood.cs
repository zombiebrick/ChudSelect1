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
            readonly int roll,twist,left,right,gape;
            int death=-1;

            public Larva(Transform parent,GameObject source,Shader shader)
            {
                body=new GameObject("Chuddle • hatchling").transform;
                body.SetParent(parent,false);
                body.localScale=Vector3.one*1.17f;
                skin=Object.Instantiate(source,body,false).GetComponentInChildren<SkinnedMeshRenderer>();
                coat=new Material(shader);
                coat.SetFloat("_Kind",4);
                skin.sharedMaterial=coat;
                var mesh=skin.sharedMesh;
                roll=mesh.GetBlendShapeIndex("Roll");
                twist=mesh.GetBlendShapeIndex("Twist");
                left=mesh.GetBlendShapeIndex("Left");
                right=mesh.GetBlendShapeIndex("Right");
                gape=mesh.GetBlendShapeIndex("Gape");
                if(Min(roll,twist,left,right,gape)<0)Debug.LogWarning("Hatchling channels incomplete");
                body.gameObject.SetActive(false);
            }

            void Pose(int key,float amount)
            {
                if(key>=0)skin.SetBlendShapeWeight(key,100*amount);
            }

            public void Sample(BattlePlayer p,int tick,int slot,int[] ruins)
            {
                if(p==null || p.Hp<=0)
                {
                    if(!body.gameObject.activeSelf)return;
                    if(death<0)death=tick;
                    float fall=Clamp01((tick-death)/33f);
                    var pos=body.position;
                    pos.y=Sin(fall*PI)*.89f-fall*fall;
                    body.position=pos;
                    body.rotation=Quaternion.Euler(0,body.eulerAngles.y,178*fall);
                    coat.SetColor("_Tint",Color.black);
                    if(fall>=1)body.gameObject.SetActive(false);
                    return;
                }
                death=-1;
                if(!body.gameObject.activeSelf)body.gameObject.SetActive(true);
                float age=tick-p.Born;
                float phase=age*.34f+slot*2.4f;
                float wind=p.Bite>0?InverseLerp(31,1,p.Bite):0;
                float snap=p.Bite<0?1-InverseLerp(-55,-42,p.Bite):0;
                float walk=1-Max(wind,snap);
                Pose(roll,Sin(phase)*(.4f+.56f*walk));
                Pose(twist,Cos(phase)*(.4f+.56f*walk));
                Pose(left,Max(0,Sin(phase))*walk);
                Pose(right,Max(0,-Sin(phase))*walk);
                Pose(gape,Max(wind,.12f+.1f*Sin(phase)));
                var heading=Quaternion.Euler(0,p.Yaw,0);
                float rise=SmoothStep(-1,0,age/14);
                body.position=new Vector3(p.X,SharedBattle.Floor(p.X,p.Z,ruins)+p.Y+rise+.19f*wind+.11f*snap,p.Z)+heading*Vector3.forward*(.65f*snap-.1f*wind);
                // Blender's +Y mouth imports facing -Z. Apply the axis correction
                // after the lunge so the open jaw points along the attack cone.
                body.rotation=heading*Quaternion.Euler(-24*wind+14*snap,4*Sin(phase),4*Cos(phase))*Quaternion.Euler(0,180,0);
                coat.SetColor("_Tint",new Color(1.2f,.13f,.019f)*wind*wind+Color.white*Clamp01(p.Flash*5));
                coat.SetFloat("_Glow",.11f+.23f*snap);
            }

            public void Dispose()
            {
                Object.Destroy(coat);
                Object.Destroy(body.gameObject);
            }
        }

        float aftermath;
        readonly Larva[] swarm=new Larva[6];
        public TitanBrood(Transform root)
        {
            var source=Resources.Load<GameObject>("Titan/Hatchling");
            var shader=Resources.Load<Shader>("Titan/Vespers");
            if(!source || !shader){Debug.LogWarning("Missing Titan brood");return;}
            for(int i=0;i<swarm.Length;i++)swarm[i]=new Larva(root,source,shader);
        }

        public void Tick(SharedBattle b)
        {
            // The authoritative clock freezes at victory. Finish only the visual fall.
            if(b.Winner>=0)aftermath=Min(40,aftermath+Time.unscaledDeltaTime*60);
            for(int i=0;i<Min(swarm.Length,b.Brood.Length);i++)
                swarm[i]?.Sample(b.Winner>=0?null:b.Brood[i],b.HuntTick+(int)aftermath,i,b.RuinTick);
        }

        public void Dispose()
        {
            foreach(var larva in swarm)larva?.Dispose();
        }
    }
}
