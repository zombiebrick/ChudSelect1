using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    public sealed partial class OnlineArena
    {
        Vector3 guardAim;
        float guardYawOffset, previousGuardTime=2;

        // A shoulder push on top of the live orbit. Both clients retain their
        // own heading, zoom and mouse tracking as the bind releases.
        void PanGuard(Vector3 point,BattleActor attacker,BattleActor defender,float t,float jolt)
        {
            var up=Vector3.up;
            var a=attacker.Body.position;
            var b=defender.Body.position;
            var middle=(a+b)*.5f;
            var chest=middle+up*((attacker.Height+defender.Height)*.32f);
            // The contact slides a little as the weapons scrape. Avoid following
            // the high-frequency shake or a rising weapon in the follow-through.
            var target=chest+.44f*Vector3.ClampMagnitude(point-chest,1.35f);
            if(t<previousGuardTime)
            {
                guardAim=target;
                var back=Vector3.ProjectOnPlane(worldEye-middle,up);
                if(back.sqrMagnitude<.01f)back=-(worldLook*Vector3.forward);
                var line=Vector3.ProjectOnPlane(b-a,up);
                if(Vector3.Dot(line,back)<0)line=-line;
                // Clear the nearer shoulder without switching sides mid-bind.
                float angle=Vector3.SignedAngle(line,back,up);
                guardYawOffset=(angle<0?-1:1)*Max(0,39-Abs(angle));
            }
            else guardAim=Vector3.Lerp(guardAim,target,1-Exp(-16*PresentationDelta));
            previousGuardTime=t;

            float weight=Ramp(t,0,.32f)*(1-Ramp(t,.67f,1));
            if(weight<=0)return;
            var arm=worldEye-guardAim;
            if(arm.sqrMagnitude<.01f)return;
            var flat=Vector3.ProjectOnPlane(arm,up);
            if(flat.sqrMagnitude<.01f)flat=-(worldLook*Vector3.forward);
            var shoulder=Quaternion.AngleAxis(guardYawOffset,up)*flat.normalized;
            float elevation=Clamp(Atan2(arm.y,flat.magnitude)*Rad2Deg,24,52);
            var radial=shoulder*Cos(elevation*Deg2Rad)+up*Sin(elevation*Deg2Rad);
            var desired=Quaternion.LookRotation(-radial,up);
            var inverse=Quaternion.Inverse(desired);
            float vertical=Tan(.5f*lens.fieldOfView*Deg2Rad);
            float horizontal=vertical*Max(.5f,lens.aspect);
            // Fit the top of each head, shoulders and the actual weapon contact.
            // Grow the radius for a distant slam or a narrow display.
            float Fit(Vector3 p,float pad)
            {
                var v=inverse*(p-guardAim);
                return Max((Abs(v.x)+pad)/(.83f*horizontal),(Abs(v.y)+pad)/(.84f*vertical))-v.z;
            }
            float radius=Max(Fit(a+up*attacker.Height,.33f),Fit(b+up*defender.Height,.33f));
            radius=Max(radius,Fit(point,.62f));
            float height=Max(attacker.Height,defender.Height);
            radius=Max(radius,height*.85f/vertical);
            float depth=Lerp(arm.magnitude,radius+.075f*jolt,weight);
            var direction=Vector3.Slerp(arm.normalized,radial,weight);
            // Keep the contact on a straight path to centre as the arm swings.
            // Interpolating the aim separately would leave it behind the pan.
            var initialOffset=Quaternion.Inverse(Quaternion.LookRotation(-arm,up))*worldLook;
            var look=Quaternion.LookRotation(-direction,up)*
                Quaternion.Slerp(initialOffset,Quaternion.identity,weight);
            lens.transform.SetPositionAndRotation(guardAim+direction*depth,look);
        }
    }
}
