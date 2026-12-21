using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    internal sealed partial class ZombieBrickView
    {
        // Secondary motion is driven by changes of velocity and head orientation.
        // Integrate at bounded intervals even on a slow frame or paused replay.
        struct Spring
        {
            public Vector3 x,v;
            public void Solve(Vector3 goal,float rate,float drag,float dt)
            {
                dt=Clamp(dt,0,.1f);
                int n=Max(1,CeilToInt(dt*120));
                float h=dt/n;
                for(int i=0;i<n;i++)
                {
                    v+=((goal-x)*rate*rate-v*(2*rate*drag))*h;
                    x+=v*h;
                }
            }
        }
        Spring crown,tips,cuffs,cotton;
        readonly List<Transform> locks=new List<Transform>();
        Vector3 drift;
        Quaternion priorHead;
        bool sampled;
        void ResetSprings()
        {
            sampled=false;drift=Vector3.zero;
            crown=tips=cuffs=cotton=default;
        }
        void UpdateSprings(float dt,Vector3 local,float run,float roll)
        {
            if(dt<=0)return;
            var velocity=Vector3.ClampMagnitude(local/dt,15);
            Quaternion facing=head.rotation;
            if(!sampled)
            {
                priorHead=facing;
                drift=velocity;
                sampled=true;
            }
            var spin=Quaternion.Inverse(priorHead)*facing;
            priorHead=facing;
            float k=(spin.w<0?-1:1)*2*Rad2Deg/dt;
            var twist=Vector3.ClampMagnitude(new Vector3(spin.x,spin.y,spin.z)*k,490);
            Vector3 force=(velocity-drift)*1.65f;
            drift=Vector3.Lerp(drift,velocity,1-Exp(-10*dt));
            Vector3 load=new Vector3(force.z+.6f*velocity.z+.33f*Abs(force.y),0,-force.x-.47f*velocity.x);
            crown.Solve(Vector3.ClampMagnitude(load-twist*.034f,21),17,.52f,dt);
            tips.Solve(Vector3.ClampMagnitude(crown.x*1.22f-twist*.014f,24),13,.48f,dt);
            for(int i=0;i<locks.Count;i++)
            {
                var bone=locks[i];
                float a=bone.localPosition.x;
                var lag=Vector3.Lerp(crown.x,tips.x,.5f+.45f*Sin(i*2.4f));
                lag.z+=a*Clamp(Abs(force.y)*3+run*36,0,84);
                lag.y*=.52f;
                bone.localRotation*=Quaternion.Euler(lag*(1-.52f*roll));
            }
            float breeze=Clamp01(velocity.magnitude/12);
            float gather=air*.53f+landing*.6f+.1f*breeze;
            float phase=Sin(travel-.68f)*run*.53f+Clamp(-force.x*.025f,-.45f,.45f);
            cotton.Solve(new Vector3(breeze*(.72f+.18f*Sin(2*travel))+.012f*force.z,
                gather+Max(0,phase),gather+Max(0,-phase)),20,.54f,dt);
            skin.Renderer.SetBlendShapeWeight(3,100*Clamp01(cotton.x.x));
            skin.Renderer.SetBlendShapeWeight(4,100*Clamp01(cotton.x.y));
            skin.Renderer.SetBlendShapeWeight(5,100*Clamp01(cotton.x.z));
            cuffs.Solve(new Vector3(Sin(travel-.54f)*run,Clamp(force.z*.055f,-1,1),Clamp(-force.x*.068f,-1,1)),18,.46f,dt);
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                float baseWeight=skin.Renderer.GetBlendShapeWeight(i);
                float ripple=side*(cuffs.x.x*42+cuffs.x.z*24)+cuffs.x.y*36;
                skin.Renderer.SetBlendShapeWeight(i,Clamp(baseWeight*.64f+18+ripple,0,100));
            }
        }
    }
}
