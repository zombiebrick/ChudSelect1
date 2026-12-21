using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    // Keep camera orbit separate from the body heading sent to combat and Relay.
    public static class ChampionOrbit
    {
        [System.Serializable]
        public sealed class Settings
        {
            [Tooltip("Vertical follow time for falls and landings."),Min(.01f)] public float followSmoothTime=.105f;
            [Min(0)] public float lookSensitivity=1;
            [Tooltip("Seconds to contract the spring arm."),Min(.01f)] public float collisionInSpeed=.05f;
            [Tooltip("Seconds to extend the spring arm."),Min(.01f)] public float collisionOutSpeed=.35f;
            [Min(.01f)] public float cutsceneBlendTime=.5f;
            public LayerMask sceneryMask=1;
        }

        // Input and combat consume the same heading. LateUpdate still handles
        // vertical follow, wheel zoom and scenery clearance once per frame.
        public sealed class FreeLook
        {
            float targetYaw,targetPitch,targetZoom,zoomRate;
            Vector3 pivot;
            float verticalVelocity;
            bool anchored,locked;
            float armLength=-1,armVelocity;
            public void Reset(float yaw,float pitch,float zoom)
            {
                Target(yaw,pitch);
                targetZoom=zoom;
                zoomRate=0;
                anchored=locked=false;
                armLength=-1;armVelocity=0;
                verticalVelocity=0;
            }
            public void Target(float heading,float elevation)
            {
                targetYaw=Repeat(heading+180,360)-180;
                targetPitch=Clamp(elevation,-35,84);
            }
            public void Sample(float sensitivity,float limit,float dt)
            {
                bool captured=Cursor.lockState==CursorLockMode.Locked;
                // Discard the first OS cursor warp on recapture.
                float dx=captured && locked?Input.GetAxisRaw("Mouse X"):0;
                float dy=captured && locked?Input.GetAxisRaw("Mouse Y"):0;
                locked=captured;
                var stick=Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Orbit X"),Input.GetAxisRaw("Orbit Y")),1);
                Target(targetYaw+sensitivity*(2*dx+165*dt*stick.x),
                    targetPitch-sensitivity*(1.6f*dy+130*dt*stick.y));
                targetZoom=Clamp(targetZoom-Input.mouseScrollDelta.y*.5f,3,limit);
            }
            public void Release()=>locked=false;
            // Exact critically damped step for a constant target. Input deltas
            // are already displacements. Only stick rates are integrated by dt.
            static float Damp(float current,float target,ref float speed,float seconds,float dt)
            {
                float w=2/Max(.01f,seconds),decay=Exp(-w*dt);
                float delta=current-target,k=speed+w*delta;
                speed=(speed-w*k*dt)*decay;
                return target+(delta+k*dt)*decay;
            }
            public void ApplyLook(ref float yaw,ref float pitch,Transform eye=null,Vector3 anchor=default)
            {
                if(yaw==targetYaw && pitch==targetPitch)return;
                yaw=targetYaw;
                pitch=targetPitch;
                if(!eye)return;
                // Reticle raycasts run in Update. Orbit the existing boom now so
                // their bearing and shoulder offset both include this input.
                var rotation=Quaternion.Euler(pitch,yaw,0);
                var offset=Quaternion.Inverse(eye.rotation)*(eye.position-anchor);
                eye.SetPositionAndRotation(anchor+rotation*offset,rotation);
            }
            public void AdvanceZoom(ref float zoom,float dt)
            {
                if(dt>0)zoom=Damp(zoom,targetZoom,ref zoomRate,.15f,dt);
            }
            public float Arm(float clear,Settings settings,float dt)
            {
                float target=Max(.65f,clear);
                if(armLength<0)armLength=target;
                // A spring switching to its slower return should never carry
                // inward momentum through the first clear frames (or vice versa).
                if((target-armLength)*armVelocity<0)armVelocity=0;
                float seconds=target<armLength?settings.collisionInSpeed:settings.collisionOutSpeed;
                if(dt>0)armLength=SmoothDamp(armLength,target,ref armVelocity,Max(.01f,seconds),Mathf.Infinity,dt);
                return armLength;
            }
            // In the other arenas preserve the authored hero shots. Smooth
            // only the portion of the boom lost to static scenery.
            public void ProtectView(Camera lens,Vector3 origin,Settings settings,float dt)
            {
                Vector3 arm=lens.transform.position-origin;
                float reach=arm.magnitude;
                if(reach<.001f)return;
                float clear=Frontend.TitanCamera.Clearance(null,origin,arm,reach,.29f,settings.sceneryMask);
                if(clear>=reach && armLength<0)return;
                float limit=Arm(clear,settings,dt);
                lens.transform.position=origin+arm.normalized*Min(limit,reach);
                if(clear>=reach && Abs(limit-reach)<.01f){armLength=-1;armVelocity=0;}
            }
            public Vector3 Follow(Vector3 focus,float seconds,float dt)
            {
                if(!anchored || (focus-pivot).sqrMagnitude>225)
                {
                    anchored=true;verticalVelocity=0;return pivot=focus;
                }
                pivot.x=focus.x;
                pivot.z=focus.z;
                if(dt>0)pivot.y=SmoothDamp(pivot.y,focus.y,ref verticalVelocity,Max(.01f,seconds),Mathf.Infinity,dt);
                return pivot;
            }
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
            float distance,extension,plunge;
            bool initialized;
            public void Tick(Camera lens,Vector3 focus,float pitch,float yaw,float zoom,float kick,bool sprint,float dt,float diveZoom=0,bool filtered=false)
            {
                pitch=Clamp(pitch,-35,84);
                zoom=Clamp(zoom,3,12);
                if(!initialized || (pivot-focus).sqrMagnitude>25)
                {
                    pivot=focus; distance=zoom; extension=plunge=0;
                    initialized=true;
                }
                float height=filtered?focus.y:Lerp(pivot.y,focus.y,1-Exp(-13*dt));
                pivot=focus;
                pivot.y=height;
                distance=Lerp(distance,zoom,1-Exp(-15*dt));
                extension=Lerp(extension,sprint?.55f:0,1-Exp(-6*dt));
                ShoulderView(lens,pivot,pitch,yaw,distance+extension,0,kick);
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

        public static void ShoulderView(Camera lens,Vector3 pivot,float pitch,float yaw,float zoom,float shot,float kick)
        {
            pivot.y+=Lerp(.22f,4.42f,shot);
            var right=Quaternion.Euler(0,yaw,0)*Vector3.right;
            pivot+=right*(.045f*kick*Sin(Time.time*70));
            // Translate the rig sideways as a unit. Turning the lens toward
            // the bite endpoint made W travel diagonally across the reticle.
            var rotation=Quaternion.Euler(Lerp(pitch,-9,shot),yaw,0);
            float offset=Max(.94f,Min(1.04f,zoom*.132f)*Min(1,lens.aspect/1.6f))
                *(1-shot);
            var forward=rotation*Vector3.forward;
            float arm=Lerp(zoom,14,shot);
            if(forward.y>0)arm=Min(arm,Max(.65f,(pivot.y-.35f)/forward.y));
            var pos=pivot+right*offset-forward*arm;
            pos.y=Max(.35f,pos.y);
            lens.transform.SetPositionAndRotation(pos,rotation);
        }

        public static void Follow(Camera lens,Vector3 focus,float pitch,float yaw,float zoom,float kick,bool melee=false)
        {
            if(melee)
            {
                pitch=Clamp(pitch,-35,84);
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
