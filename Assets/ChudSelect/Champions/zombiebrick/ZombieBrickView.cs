using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // Presentation consumes authoritative casts, never writes to battle state.
    internal sealed partial class ZombieBrickView : MonoBehaviour
    {
        CasterSkin skin;
        Transform leftPalm,rightPalm;
        Vector3 origin,forward,last;
        int serial,skill;
        bool owner,living,fallen,launch;
        float time,cast=-10,downAge,aimLift;
        int throwingSide;

        void Awake()
        {
            skin=new CasterSkin(transform);
            skin.Root.localScale=Vector3.one*1.21f;
            BindMotion();
            leftPalm=Palm(left.hand);
            rightPalm=Palm(right.hand);
            InitEffects();
        }
        Transform Palm(Transform hand)
        {
            var p=new GameObject("Hover socket").transform;
            p.SetParent(hand,false);
            p.localPosition=new Vector3(0,0,.057f);
            return p;
        }
        internal void BindOwner()=>owner=true;
        void OnDestroy()
        {
            DisposeEffects();
            skin?.Dispose();
        }
        public void Preview(float seconds,int pose=-1,float age=0,bool portrait=false)
        {
            float dt=Clamp(seconds-time,0,.05f);
            time=seconds;
            pose=pose==0?2:pose==2?5:pose;
            skill=pose+1;
            cast=pose<0?-10:seconds-age;
            launch=pose==2 && age>=1.25f;
            if(launch)cast+=1.25f;
            origin=transform.position;forward=transform.forward;
            Animate(null,dt,Vector3.zero);
            bool greeting=pose<0 && !portrait;
            skin.Renderer.SetBlendShapeWeight(2,greeting?100:0);
            if(greeting)Peace();
            if(portrait)skin.Expression(0,false);
            PreviewEffects(pose,age);
            if(pose==3)PinkCostume(Mathf.RoundToInt(age*60));
            if(greeting || portrait)Hands(0);
        }
        public void Present(BattlePlayer p,float dt)
        {
            time+=dt;
            bool reset=!living || p.Cast<serial || (fallen && p.Hp>0 && p.TabDream==0);
            if(reset)
            {
                living=true;
                last=transform.position;
                serial=p.Cast;
                skill=0;cast=-10;
                ResetMotion();
            }
            fallen=p.Hp<=0;
            downAge=fallen?downAge+dt:0;
            if(p.Cast!=serial)
            {
                serial=p.Cast;cast=time;skill=p.Skill;
                origin=new Vector3(p.X,p.Deck+p.Y,p.Z);
                forward=Quaternion.Euler(0,p.Yaw,0)*Vector3.forward;
                launch=skill==3 && p.BoulderTicks>0;
                if(skill==5)
                {
                    throwingSide=(p.Combo&1)==0?1:-1;
                    float dx=p.ShotPoint.X-origin.x,dz=p.ShotPoint.Y-origin.z;
                    aimLift=Clamp((p.ShotHeight-origin.y-1.63f)/Max(1,Sqrt(dx*dx+dz*dz)),-.72f,.8f);
                }
            }
            Vector3 delta=transform.position-last;
            last=transform.position;
            if(delta.sqrMagnitude>4){delta=Vector3.zero;ResetMotion();}
            Animate(p,dt,delta);
            ShowEffects(p,dt);
        }
    }
}
