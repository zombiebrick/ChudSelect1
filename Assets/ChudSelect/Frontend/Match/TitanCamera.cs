using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    internal static class TitanCamera
    {
        // Sample the ordinary orbit each frame. No lens settings or camera state
        // outlive the bind, even if the match ends halfway through a catch.
        public static void Frame(Camera lens,BattleActor defender,Vector3 contact,Vector3 wrist,float progress,bool shake)
        {
            float push=SmoothStep(0,1,InverseLerp(0,.15f,progress));
            float strain=SmoothStep(0,1,InverseLerp(.15f,.72f,progress));
            float repel=SmoothStep(0,1,InverseLerp(.74f,.94f,progress));
            float mix=push*(1-SmoothStep(0,1,InverseLerp(.81f,1,progress)));
            if(mix<=0)return;

            var cam=lens.transform;
            var feet=defender.Position;
            var up=Vector3.up;
            var arm=Vector3.ProjectOnPlane(wrist-contact,up);
            var along=arm.sqrMagnitude>.01f?arm.normalized:defender.Body.forward;
            // Approach the weapon shoulder consistently, even on a mirrored slam.
            // Keep the lens to the side of the actual arm. Looking straight
            // down the lever crops the dark plates and hides the weapon.
            var facing=Quaternion.Euler(0,defender.State.Yaw,0)*Vector3.forward;
            var broadside=Vector3.Cross(Vector3.up,along);
            if(Vector3.Dot(broadside,facing)>0)broadside=-broadside;
            var rail=(broadside+along*Lerp(-.24f,.19f,strain)).normalized;

            float height=defender.Height;
            var centre=feet+up*(height*.45f);
            var aim=Vector3.Lerp(centre,contact,.88f)+along*Lerp(2.4f,1.35f,strain)
                +up*(Lerp(1.75f,.85f,strain)+repel*2.3f);
            // Start beside the hero, sink lower under pressure, then pull back
            // far enough to see the huge pincer recoil into the sky.
            float halfAngle=Clamp(lens.fieldOfView,30,90)*Deg2Rad*.5f;
            float halfSpan=Max(height*1.45f,Lerp(4.55f,3.15f,strain)+repel*3.3f);
            float distance=halfSpan/Tan(halfAngle);
            distance/=Min(1,Max(.55f,lens.aspect));
            var eye=aim+rail*distance;
            eye.y=feet.y+Max(.62f,height*(.53f-.23f*strain+.35f*repel));
            if(shake)
            {
                float hit=Max(0,progress-.14f),lift=Max(0,progress-.74f);
                eye+=up*height*.036f*(Sin(hit*103)*Exp(-23*hit)+Sin(lift*90)*Exp(-18*lift));
            }

            // Arc around the defender rather than cutting across the near plane.
            var offset=cam.position-aim;
            var origin=aim+Vector3.Slerp(offset,eye-aim,mix);
            origin.y=Lerp(cam.position.y,eye.y,mix);
            var view=Quaternion.LookRotation(aim-origin,up);
            cam.SetPositionAndRotation(origin,Quaternion.Slerp(cam.rotation,view,mix));
        }
    }
}
