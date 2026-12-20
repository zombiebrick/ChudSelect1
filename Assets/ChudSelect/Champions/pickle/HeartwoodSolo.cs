using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    // OnlineArena supplies all commands and the ordinary orbit before this camera pass.
    [DefaultExecutionOrder(950)]
    public sealed class HeartwoodSolo : MonoBehaviour
    {
        internal PickleController player;
        Camera lens;
        internal void Bind(PickleController controller,Camera matchCamera)
        {
            player=controller;
            lens=matchCamera;
        }
        public static bool ShakeEnabled=true;
        public static Camera RitualLens;
        public static int RitualFrame=-1;
        public static float RitualAge;
        public static float ImpactStrength {get;private set;}
        public static int ContactFrame {get;private set;}=-1;
        public static Camera ContactLens {get;private set;}
        public static float Side {get;private set;}
        float recoil,side;
        long lastHit=-1;
        static float Impact(float tick,float frame)=>tick<frame?0:Exp(-.19f*(tick-frame));
        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
        void LateUpdate()
        {
            if(!player)return;
            if(!lens || !lens.isActiveAndEnabled)lens=Camera.main;
            if(!lens)return;
            var k=player.State;
            if(lastHit!=k.Tick)
            {
                lastHit=k.Tick;
                foreach(var cue in k.Events)
                {
                    if(cue.Raw<=0 && cue.Kind==ActionId.Blade)continue;
                    if(cue.Damage<=0 || k.Protected)continue;
                    recoil=Max(recoil,k.Transformed?1:k.Combo==3?.81f:.56f);
                    side=k.Combo==2?-1:1;
                }
            }
            if(k.Return==129){recoil=1;side=-1;}
            if(recoil>.01f && (!k.Protected || k.Return>0))
            {
                ContactLens=lens;ContactFrame=Time.frameCount;ImpactStrength=recoil;
                Side=side;
            }
            recoil*=Exp(-17*Time.deltaTime);
            Apply(lens,transform,k);
        }
        // Also callable by the offline roster capture after placing its review camera.
        public static void Apply(Camera lens,Transform actor,PickleCombat k)
        {
            if(!k.Transformed && !k.AirCatch)return;
            var cam=lens.transform;
            if(k.Ritual>0)
            {
                RitualLens=lens;
                RitualFrame=Time.frameCount;
                RitualAge=k.RitualPose;
                float tick=RitualAge;
                // Begin outside the sword arm. Settle onto the actual animated
                // portrait before craning back to show each new bough.
                float charge=Ease(18,56,tick);
                float close=Ease(57,71,tick)*(1-Ease(104,126,tick));
                float grow=Ease(120,200,tick);
                float shock=.51f*Impact(tick,55)+.29f*Impact(tick,130)+.65f*Impact(tick,175)+.37f*Impact(tick,200);
                if(!ShakeEnabled)shock=0;
                float angle=Deg2Rad*Lerp(Lerp(-108,-66,charge),26,Ease(100,181,tick));
                float radius=Lerp(8.4f-1.8f*charge,9.45f,grow);
                var eye=actor.TransformPoint(radius*Sin(angle),Lerp(2.26f,1.23f,grow)+.76f*Sin(PI*grow),radius*Cos(angle));
                var aim=actor.TransformPoint(.54f*(1-charge),Lerp(1.48f+.6f*Sin(charge*PI)-.35f*Ease(105,119,tick),2.65f,grow),-.34f+.72f*charge);
                if(close>0 && actor.TryGetComponent<PickleController>(out var hero) && hero.Warden!=null)
                {
                    var face=hero.Warden.Portrait;
                    var focus=face.MultiplyPoint3x4(new Vector3(0,1.815f,.208f));
                    var near=face.MultiplyPoint3x4(new Vector3(Lerp(-.215f,-.07f,Ease(58,108,tick)),
                        1.972f,1.015f-.135f*Ease(65,103,tick)));
                    eye=Vector3.Lerp(eye,near,close);
                    aim=Vector3.Lerp(aim,focus,close);
                }
                eye+=actor.right*(.022f*shock*Sin(2.3f*tick))+Vector3.up*(.031f*shock*Cos(1.71f*tick));
                var look=Quaternion.LookRotation(aim-eye,actor.up);
                if(tick<17)
                {
                    float enter=Ease(0,17,tick);
                    var toEye=Vector3.Slerp(cam.position-aim,eye-aim,enter);
                    var orient=Quaternion.LookRotation(-toEye);
                    var initial=Quaternion.Inverse(Quaternion.LookRotation(aim-cam.position))*cam.rotation;
                    cam.SetPositionAndRotation(aim+toEye,orient*Quaternion.Slerp(initial,Quaternion.identity,enter));
                    return;
                }
                if(tick<203)
                {
                    cam.SetPositionAndRotation(eye,look);
                    return;
                }
                // Match the incoming gameplay orbit, including its usual pullback.
                var end=cam.position+Vector3.up*1.85f-cam.forward*5.6f;
                float blend=Ease(203,216,tick);
                var direction=Vector3.Slerp(eye-aim,end-aim,blend);
                var residual=Quaternion.Inverse(Quaternion.LookRotation(aim-end))*cam.rotation;
                cam.SetPositionAndRotation(aim+direction,Quaternion.LookRotation(-direction)*
                    Quaternion.Slerp(Quaternion.identity,residual,blend));
                return;
            }
            if(k.Return>0)
            {
                float age=k.ReturnPose;
                float swing=Ease(0,42,age);
                float settle=Ease(209,240,age);
                var home=cam.position;
                var orbit=cam.rotation;
                float pull=Ease(99,153,age);
                var aim=actor.TransformPoint(0,Lerp(2.43f,1.21f,Ease(64,112,age)),
                    .2f-.71f*Ease(14,66,age)+1.05f*pull);
                float land=Ease(68,117,age);
                // Stay on the sword side. Look down past low garden walls and
                // keep the contact patch in frame as the camera comes closer.
                var offset=actor.TransformVector(7.65f-3.45f*pull,2.12f-.90f*land,4.39f-1.18f*pull);
                if(ShakeEnabled)offset+=actor.up*((.089f*Impact(age,96)+.062f*Impact(age,111))*Cos(age*2.41f));
                var from=home+Vector3.up*1.85f-cam.forward*5.6f;
                var move=Vector3.Slerp(from-aim,offset,swing);
                var end=Vector3.Slerp(move,home-aim,settle);
                var delta=Quaternion.Inverse(Quaternion.LookRotation(aim-from))*orbit;
                var back=Quaternion.Inverse(Quaternion.LookRotation(aim-home))*orbit;
                cam.SetPositionAndRotation(aim+end,Quaternion.LookRotation(-end)*
                    Quaternion.Slerp(Quaternion.Slerp(delta,Quaternion.identity,swing),back,settle));
                return;
            }
            float wide=k.AirCatch?Sin(PI*k.CatchAge/(PickleCombat.Lift+PickleCombat.Descent)):
                k.Return>0?Ease(0,26,k.Return):1;
            cam.position+=wide*(Vector3.up*(k.AirCatch?.45f:1.85f)-cam.forward*(k.AirCatch?3.8f:5.6f));
        }
    }
}
