using UnityEngine;

namespace ChudSelect
{
    sealed class RatEffects
    {
        readonly Renderer ring;
        readonly Material material;
        readonly GameObject wave;
        readonly Material pulse;
        readonly RatParticles particles;
        readonly BurrowVfx burrow;
        readonly CastSector cone;
        float diameter,previousSlam,previousRush,age=1,lifetime=.6f;
        public RatEffects(Transform root,Camera view)
        {
            burrow=new BurrowVfx(root);
            cone=new CastSector(root);
            particles=new RatParticles(root,view);
            var marker=GameObject.CreatePrimitive(PrimitiveType.Quad);
            marker.name="Ability range";
            marker.GetComponent<Collider>().enabled=false;
            ring=marker.GetComponent<Renderer>();
            ring.transform.SetParent(root,false);
            ring.transform.rotation=Quaternion.Euler(90,0,0);
            ring.sharedMaterial=material=CombatArt.Paint(Motif.Silver);
            pulse=CombatArt.Paint(Motif.Fire);
            wave=GameObject.CreatePrimitive(PrimitiveType.Quad);
            wave.name="Daniel • impact";
            wave.GetComponent<Collider>().enabled=false;
            wave.GetComponent<Renderer>().sharedMaterial=pulse;
            wave.SetActive(false);
        }
        public void Show(RatCombat k,bool friendly,bool clash=false,float biteRange=RatCombat.BiteRange,float ground=0)
        {
            particles.Show(k,clash,biteRange,ground);
            burrow.Sample(k,k.Plunge,k.Dig,k.Hyper,k.Erupt,friendly);
            bool dig=k.Dig>0, pending=k.BitePending>0;
            cone.Show(pending || k.Attack>0,k.BiteOrigin,k.BiteFacing,biteRange,RatCombat.BiteCos,friendly,pending,ground);
            age+=Time.deltaTime;
            bool surge=k.N.Rush>previousRush;
            bool slam=k.SlamImpact>previousSlam;
            previousSlam=k.SlamImpact;
            if(surge || slam)
            {
                age=0;
                lifetime=surge?.74f:.32f;
                pulse.SetFloat("_Tile",(int)(surge?Motif.Storm:Motif.Fire));
                wave.transform.position=new Vector3(k.Position.x,.1f,k.Position.y);
                wave.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(k.Facing.x,k.Facing.y)*Mathf.Rad2Deg,0)
                    *Quaternion.Euler(90,0,0);
                diameter=surge?18:RatCombat.SlamRadius*2.08f;
            }
            previousRush=k.N.Rush;
            wave.SetActive(age<lifetime);
            if(age<lifetime)
            {
                float t=age/lifetime;
                wave.transform.localScale=Vector3.one*diameter*(1-.9f*(1-t)*(1-t));
                pulse.color=new Color(1.6f,1.6f,1.6f,1-Mathf.SmoothStep(0,1,t));
            }
            ring.enabled=k.Slamming || dig || k.N.Channel>0 || k.N.Rush>0;
            if(!ring.enabled) return;
            float radius=k.Slamming?RatCombat.SlamRadius:dig?1.27f:1.22f;

            material.color=k.Slamming?new Color(1,.52f,.11f):dig?(friendly?new Color(.23f,1,.56f):new Color(1,.1f,.06f)):
                k.Lit?new Color(1,.27f,.08f):new Color(1,.76f,.2f);
            ring.transform.position=new Vector3(k.Position.x,dig?.085f:.06f,k.Position.y);
            ring.transform.rotation=Quaternion.Euler(90,0,0);
            ring.transform.localScale=Vector3.one*(radius*2.05f);
        }
        public void Dispose()
        {
            cone.Dispose();
            burrow.Dispose();
            particles.Dispose();
            Object.Destroy(ring.gameObject);
            Object.Destroy(material);
            Object.Destroy(wave);
            Object.Destroy(pulse);
        }
    }
}
