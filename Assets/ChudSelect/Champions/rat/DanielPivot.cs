using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    sealed partial class RatGait
    {
        readonly Transform muzzle;
        readonly Vector3 headScale;
        readonly float[] footYaw=new float[2], footLift=new float[2];
        float pivotLean, pivotShift, stepAge, startAngle, stepDuration;
        int stepping=-1, lastFoot=-1;
        bool pivoting;

        // Keep simulation facing and the head responsive. Only the planted paws
        // resist yaw. Transfer support one paw at a time, even after input stops.
        void StepPivot(float yaw,float dt,bool reset)
        {
            if(reset)
            {
                footYaw[0]=footYaw[1]=yaw;
                footLift[0]=footLift[1]=pivotLean=pivotShift=0;
                stepping=lastFoot=-1;
                pivoting=false;
                return;
            }
            float a=DeltaAngle(footYaw[0],yaw), b=DeltaAngle(footYaw[1],yaw);
            if(stepping<0 && (Max(Abs(a),Abs(b))>10 || (pivoting && Max(Abs(a),Abs(b))>2)))
            {
                stepping=Abs(Abs(a)-Abs(b))>2?(Abs(a)>Abs(b)?0:1):
                    lastFoot<0?(a>0?1:0):1-lastFoot;
                stepAge=0;
                startAngle=footYaw[stepping];
                stepDuration=Lerp(.155f,.088f,Clamp01(Abs(turn)));
                pivoting=true;
            }
            float shift=0;
            if(stepping>=0)
            {
                stepAge+=dt;
                float u=Clamp01(stepAge/stepDuration);
                float lift=4*u*(1-u);
                startAngle=yaw+Clamp(DeltaAngle(yaw,startAngle),-34,34);
                footYaw[stepping]=startAngle+DeltaAngle(startAngle,yaw)*SmoothStep(0,1,u);
                footLift[stepping]=lift*Lerp(.058f,.117f,Abs(turn));
                shift=(stepping==0?1:-1)*lift;
                if(u>=1) { lastFoot=stepping; stepping=-1; }
            }
            else if(Max(Abs(a),Abs(b))<=2) pivoting=false;
            for(int i=0;i<2;i++)
                footYaw[i]=yaw+Clamp(DeltaAngle(yaw,footYaw[i]),-34,34);
            pivotShift=Lerp(pivotShift,shift,1-Exp(-24*dt));
            pivotLean=Lerp(pivotLean,pivoting?turn:0,1-Exp(-18*dt));
        }

        void AnimateBite(RatCombat k)
        {
            if(k.Attack<=0 || k.N.Drag>0 || k.N.Channel>0) return;
            float age=DanielBeat.Age(k);
            float stretch=DanielBeat.Stretch(age);
            float squash=DanielBeat.Compression(k);
            float open=Ramp(age,0,.092f)*(1-Ramp(age,.113f,.15f));
            float snap=Ramp(age,.093f,.15f)*(1-Ramp(age,.177f,.293f));
            float pull=Ramp(age,.169f,.215f)*(1-Ramp(age,.215f,.295f));
            float contact=k.ChompTarget>=0?1:0;
            float dip=snap*(.85f+.15f*contact);
            Vector3 thrust=root.forward*(.155f*dip-.059f*open-.042f*pull)
                +Vector3.up*(.055f*open-.081f*dip);
            head.position+=thrust+root.forward*(.055f*stretch)-Vector3.up*(.027f*squash);
            // Head is a vertical bone. Compress the vertical axis on the bite
            // and recover the volume across the other two axes.
            float height=1+.054f*stretch-.076f*squash;
            float width=1/Sqrt(height);
            head.localScale=Vector3.Scale(headScale,new Vector3(width,height,width));
            thorax.position+=thrust*.51f;
            head.rotation=Quaternion.AngleAxis(12*dip-8*open-4*pull,root.right)*head.rotation;
            // Daniel21's Jaw is an unweighted helper. Muzzle carries the facial vertices.
            if(muzzle)
                muzzle.rotation=Quaternion.AngleAxis(-1.4f*open+.65f*dip-.45f*pull,root.right)*muzzle.rotation;
        }
    }
}
