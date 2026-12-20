using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    // TrainingPlayer supplies this frame's raw orbit, zoom and cinematic pose.
    // Damping affects the lens position only. Never feed it back into player yaw.
    sealed class DanielCamera
    {
        readonly RaycastHit[] contacts=new RaycastHit[24];
        RatCombat previous;
        Vector3 position, localLag, velocity;
        float lastYaw, yawSpeed, boom, zoomSpeed, obstruction, lean, lastJump, land, weight;
        float impact, impactRate;
        int hits;

        public void Apply(TrainingPlayer player)
        {
            var k=player.Kit;
            var body=player.transform;
            var view=player.view;
            var cam=view.transform;
            var pivot=body.position+Vector3.up*1.23f;
            float dt=Clamp(Time.deltaTime,.0001f,.08f);
            float yaw=player.OrbitYaw;
            float pitch=DeltaAngle(0,cam.eulerAngles.x);
            float distance=Vector3.Distance(cam.position,pivot);
            Vector3 delta=body.position-position;
            bool reset=k!=previous || delta.sqrMagnitude>16 || Time.deltaTime>.18f;
            if(reset)
            {
                previous=k;
                lastYaw=yaw;
                weight=k.N.Channel>0?0:1;
                lastJump=k.Jump;
                hits=k.Hits;
                boom=distance;
                yawSpeed=lean=land=obstruction=zoomSpeed=impact=impactRate=0;
                delta=velocity=localLag=Vector3.zero;
            }
            position=body.position;
            // Preserve the authored close-up and its return from the channel.
            if(k.N.Channel>0)
            {
                lastYaw=yaw;
                weight=0;
                boom=distance;
                hits=k.Hits;
                yawSpeed=lean=land=obstruction=zoomSpeed=impact=impactRate=0;
                velocity=localLag=Vector3.zero;
                return;
            }
            float rate=DeltaAngle(lastYaw,yaw)/Max(dt,.001f);
            lastYaw=yaw;
            weight=Lerp(weight,1,1-Exp(-8*dt));
            float chase=weight*SmoothStep(0,1,InverseLerp(3,7,distance));
            float frame=SmoothStep(0,1,InverseLerp(3,18,pitch))*
                (1-SmoothStep(0,1,InverseLerp(25,49,pitch)))*
                SmoothStep(0,1,InverseLerp(4,8,distance))*weight;
            cam.position-=Vector3.up*(.132f*distance*frame);
            cam.rotation*=Quaternion.Euler(-11.1f*frame,0,0);
            var basis=Quaternion.Euler(0,yaw,0);
            // Keep the world-space centre of the melee lane fixed as the lens trails.
            // Converge horizontally at full reach. Pitch is always under player control.
            Vector3 focus=cam.position+cam.forward*(distance+RatCombat.AutoRange);
            var lane=pivot+basis*Vector3.forward*RatCombat.AutoRange;
            float aim=weight*(1-SmoothStep(0,1,InverseLerp(27,48,Abs(pitch))));
            focus.x=Lerp(focus.x,lane.x,aim);
            focus.z=Lerp(focus.z,lane.z,aim);
            focus.y+=.96f*frame;
            var travel=Quaternion.Inverse(basis)*Vector3.ClampMagnitude(delta/Max(.001f,dt),21);
            yawSpeed=Lerp(yawSpeed,Clamp(rate/260,-1,1),1-Exp(-14*dt));
            if(player.CameraShake && lastJump>0 && k.Jump==0) land=k.SlamImpact>0?2.8f:1;
            lastJump=k.Jump;
            land*=Exp(-13*dt);
            float lateral=Clamp(travel.x/12,-1,1);
            float forward=Clamp(travel.z/14,-1,1);
            Vector3 target=new Vector3(-.54f*lateral-.39f*yawSpeed,
                Clamp(-travel.y*.048f,-.38f,.34f)-.22f*land,
                -.54f*forward-(k.Sprinting?.61f:0));
            localLag=Vector3.SmoothDamp(localLag,target,ref velocity,.205f,11,dt);
            lean=Lerp(lean,-1.24f*yawSpeed-.89f*lateral,1-Exp(-9*dt));
            // Separate critically damped impulse so rapid hits cannot stack unbounded.
            if(k.SlamImpact>.303f && impactRate<1 && impact<.03f) impactRate=9;
            if(k.Hits>hits && k.Feedback>0)
            {
                float push=k.LastSkill=="Chomp"?7.6f+k.ChompStacks:
                    k.LastSkill=="Erupt"?8.8f:1.65f;
                impactRate=Min(11,Max(0,impactRate)+push);
            }
            hits=k.Hits;
            if(!player.CameraShake) impactRate=impact=0;
            float q=impactRate+18*impact, decay=Exp(-18*dt);
            impact=(impact+dt*q)*decay;
            impactRate=(impactRate-18*dt*q)*decay;
            boom=SmoothDamp(boom,distance,ref zoomSpeed,.092f,20,dt);
            float slide=weight*Lerp(.3f,1.14f,InverseLerp(3,9,distance));
            Vector3 lens=cam.position+cam.right*slide+chase*(basis*localLag+
                cam.forward*(Clamp(distance-boom,-.65f,.65f)+impact)+Vector3.up*(impact*.31f));
            lens.y=Max(lens.y,.36f);
            // A short arm retracts immediately behind cover, then eases back out.
            // Ignore the actor, training target, effects and portrait-only layers.
            Vector3 arm=lens-pivot;
            float length=arm.magnitude;
            if(length<.01f) return;
            float needed=0;
            if(weight>.99f && !k.Invincible)
            {
                int mask=view.cullingMask & Physics.DefaultRaycastLayers & ~((1<<29)|(1<<30));
                int count=Physics.SphereCastNonAlloc(pivot,.23f,arm/length,contacts,length,mask,QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++)
                {
                    var hit=contacts[i];
                    if(hit.transform.IsChildOf(body) || (player.dummy && hit.transform.IsChildOf(player.dummy))) continue;
                    needed=Max(needed,length-hit.distance+.095f);
                }
            }
            obstruction=Max(needed,Lerp(obstruction,0,1-Exp(-9*dt)));
            lens-=arm/length*Min(obstruction,Max(0,length-.58f));
            cam.SetPositionAndRotation(lens,Quaternion.LookRotation(focus-lens,Vector3.up)*
                Quaternion.AngleAxis(lean*chase,Vector3.forward));
        }
    }
}
