using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    // Keep camera orbit separate from the body heading sent to combat and Relay.
    public static class ChampionOrbit
    {
        public static void Read(ref float yaw,ref float pitch,ref float zoom,float sensitivity,bool sword=false,float maxZoom=12f,bool arrowOrbit=false)
        {
            if(Cursor.lockState==CursorLockMode.Locked)
            {
                yaw+=Input.GetAxisRaw("Mouse X")*2*sensitivity;
                pitch=Clamp(pitch-Input.GetAxisRaw("Mouse Y")*1.6f*sensitivity,-10,sword?78:50);
            }
            if(arrowOrbit)yaw+=((Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0))*172*Time.deltaTime;
            zoom=Clamp(zoom-Input.mouseScrollDelta.y*.5f,3,maxZoom);
        }
        // One vertical spring per view. A change of floor is continuous even
        // when simulation drops a supporting platform in a single tick.
        public struct Elevation
        {
            float height,velocity;
            bool ready;
            public float Follow(float target,float dt,bool relocate=false)
            {
                if(!ready || relocate)
                {
                    ready=true;
                    velocity=0;
                    return height=target;
                }
                if(dt<=0)return height;
                // Ease small tread changes. Catch up on sustained falls, without
                // discontinuously clamping the camera to the landing surface.
                float lag=Abs(target-height);
                float settle=Lerp(target<height?.23f:.17f,.105f,SmoothStep(0,1,InverseLerp(.55f,2.8f,lag)));
                return height=SmoothDamp(height,target,ref velocity,settle,24,Min(.08f,dt));
            }
        }

        public static float Face(float pose,float aim,float x,float z,bool action,float dt)
        {
            if(action)return aim;
            if(x*x+z*z<.0001f)return pose;
            return MoveTowardsAngle(pose,Atan2(x,z)*Rad2Deg,dt*960);
        }
        public static float SwordFace(float pose,float aim,float x,float z,bool striking,float dt)
        {
            // Keep steering on release until the active stroke is through its recovery.
            if(!striking && x*x+z*z<.0001f)return pose;
            float target=striking?aim:Atan2(x,z)*Rad2Deg;
            float delta=DeltaAngle(pose,target);
            float step=Min(Abs(delta)*(1-Exp(-(striking?43:22)*dt)),dt*(striking?1050:690));
            return Abs(delta)<.12f?target:pose+Sign(delta)*step;
        }
        // One tracker per player view. Keep the body and target simulation independent.
        public sealed class Tracker
        {
            Vector3 pivot;
            float tilt,heading,distance,extension,plunge;
            bool initialized;
            public void Tick(Camera lens,Vector3 focus,float pitch,float yaw,float zoom,float kick,bool sprint,float dt,float diveZoom=0,bool filtered=false)
            {
                pitch=Clamp(pitch,-10,78);
                zoom=Clamp(zoom,3,12);
                if(!initialized || (pivot-focus).sqrMagnitude>25)
                {
                    pivot=focus; tilt=pitch; heading=yaw; distance=zoom; extension=plunge=0;
                    initialized=true;
                }
                float height=filtered?focus.y:Lerp(pivot.y,focus.y,1-Exp(-13*dt));
                pivot=Vector3.Lerp(pivot,focus,1-Exp(-40*dt));
                pivot.y=height;
                float look=1-Exp(-47*dt);
                tilt=Lerp(tilt,pitch,look);
                heading=LerpAngle(heading,yaw,look);
                distance=Lerp(distance,zoom,1-Exp(-15*dt));
                extension=Lerp(extension,sprint?.55f:0,1-Exp(-6*dt));
                ShoulderView(lens,pivot,tilt,heading,distance+extension,0,kick,3.6f);
                // Dolly along the E reticle ray so the target stays under the cursor.
                plunge=Lerp(plunge,Clamp01(diveZoom),1-Exp(-(diveZoom>plunge?24:12)*dt));
                if(plunge>.001f)
                {
                    var eye=lens.transform;
                    var travel=lens.ViewportPointToRay(new Vector3(.5f,.5f,0)).direction*(Min(.94f,.12f*distance)*plunge);
                    travel.y=Max(travel.y,1.12f-eye.position.y);
                    eye.position+=travel;
                }
            }
        }
        // Both Daniel views widen for the oversized cigarette, then return
        // to the player's original orbit without changing the aiming bearing.
        public static float InhaleShot(float current,float channel,float dt)
            => Lerp(current,channel>0?SmoothStep(0,1,Min(1,channel*2)):0,1-Exp(-dt*8));

        public static void ShoulderView(Camera lens,Vector3 pivot,float pitch,float yaw,float zoom,float shot,float kick,float reach=RatCombat.BiteRange)
        {
            pivot.y+=Lerp(.22f,4.42f,shot);
            var right=Quaternion.Euler(0,yaw,0)*Vector3.right;
            pivot+=right*(.045f*kick*Sin(Time.time*70));
            var pos=pivot-Quaternion.Euler(Lerp(pitch,-9,shot),yaw-21*shot,0)*Vector3.forward*Lerp(zoom,14,shot);
            // Keep the player left of centre without moving the melee aim point.
            float offset=Min(5.2f,zoom*.46f)*Min(1,lens.aspect/1.6f)*(1-SmoothStep(0,1,InverseLerp(42,76,pitch)));
            var shoulder=right*(offset*(1-shot));
            pos+=shoulder;
            // The shoulder ray crosses Daniel’s forward axis at the end of Chomp.
            pivot+=shoulder*(reach/(zoom*Cos(pitch*Deg2Rad)+reach));
            pos.y=Max(.35f,pos.y);
            lens.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(pivot-pos));
        }

        public static void Follow(Camera lens,Vector3 focus,float pitch,float yaw,float zoom,float kick,bool melee=false)
        {
            if(melee)
            {
                pitch=Clamp(pitch,-10,78);
                float scale=SmoothStep(.52f,1,InverseLerp(3,8,zoom));
                float overhead=SmoothStep(0,1,InverseLerp(38,78,pitch));
                var flat=Quaternion.Euler(0,yaw,0);
                var side=flat*Vector3.right;
                var ahead=flat*Vector3.forward;
                var view=Quaternion.Euler(pitch,yaw,0)*Vector3.forward;
                // Raise the whole boom near the turf, retaining the requested sight angle.
                // At steep angles centre the weapon as well as the player's feet.
                var pivot=focus+side*(.9f*scale)+ahead*(scale*Lerp(.9f,.25f,overhead));
                pivot.y+=Max(0,1.12f-(pivot.y-view.y*zoom));
                var origin=pivot-view*zoom+side*(scale*Lerp(1.15f,0,overhead)+kick*.45f*Sin(Time.time*48));
                lens.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(pivot-origin));
                return;
            }
            var rot=Quaternion.Euler(pitch,yaw,0);
            var right=rot*Vector3.right;
            var eye=focus-rot*Vector3.forward*zoom+right*(1.38f+kick*Sin(Time.time*84));
            eye.y=Max(.35f,eye.y);
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus+right*.55f-eye));
        }
    }

    // Local training presentation. The camera owns aim, independent of idle body yaw.
    sealed class DanielOrbit
    {
        float remaining;
        int swing;
        Vector2 strike;
        public bool Holding {get; private set;}

        public void Reset()
        {
            remaining=0;
            Holding=false;
            swing=0;
            strike=Vector2.up;
        }

        // Render contact once before holding both actors. Do not replay elapsed
        // combat ticks after release or change global timeScale.
        public void Contact(int stacks) => remaining=.085f+.01f*Clamp(stacks,0,3);

        public float Advance(float dt)
        {
            float held=Min(dt,remaining);
            remaining-=held;
            Holding=held>0 && dt<=held;
            return dt-held;
        }

        public float FaceYaw(float pose,RatCombat k,Vector2 move,float dt)
        {
            if(swing!=k.SwingIndex) { swing=k.SwingIndex; strike=k.Facing; }
            bool bite=k.Attack>0;
            bool action=k.AirDive || bite || k.Whip>0 || k.Invincible || k.Erupt>0;
            Vector2 heading=bite?k.BiteFacing:k.Whip>0?strike:action?k.Facing:move;
            if(heading.sqrMagnitude<.0001f) return pose;
            float desired=Atan2(heading.x,heading.y)*Rad2Deg;
            return ChampionOrbit.Face(pose,desired,heading.x,heading.y,action && !k.AirDive,dt);
        }
    }
}
