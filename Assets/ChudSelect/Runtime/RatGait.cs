using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    // The simulation owns translation. Drive contacts from actual travelled metres
    // (gait.js) and solve in world space so FBX bone roll never defines the poles.
    sealed partial class RatGait
    {
        sealed class Leg
        {
            public Transform upper, shin, paw;
            public Quaternion sole;
            public bool rear, planted;
            public float side;
            public Vector3 contact;

            public void Reach(Vector3 goal, Vector3 pole, Quaternion rotation, float weight)
            {
                Vector3 a=upper.position, b=shin.position, c=paw.position;
                float l=(b-a).magnitude, m=(c-b).magnitude;
                Vector3 axis=(goal-a).normalized;
                float d=Clamp((goal-a).magnitude,Abs(l-m)+.008f,l+m-.001f);
                float along=(l*l+d*d-m*m)/(2*d);
                Vector3 elbow=axis*along+Vector3.ProjectOnPlane(pole,axis).normalized*Sqrt(Max(0,l*l-along*along));
                Quaternion u=upper.localRotation, s=shin.localRotation, p=paw.localRotation;
                upper.rotation=Quaternion.FromToRotation(b-a,elbow)*upper.rotation;
                shin.rotation=Quaternion.FromToRotation(paw.position-shin.position,axis*d-elbow)*shin.rotation;
                paw.rotation=rotation;
                if(weight>=1) return;
                upper.localRotation=Quaternion.Slerp(u,upper.localRotation,weight);
                shin.localRotation=Quaternion.Slerp(s,shin.localRotation,weight);
                paw.localRotation=Quaternion.Slerp(p,paw.localRotation,weight);
            }
        }

        readonly Transform root, body, head, thorax, lumbar, pelvis, tail;
        readonly Transform[] ears = new Transform[2];
        readonly Vector2[] earAngles = new Vector2[2], earRates = new Vector2[2];
        readonly SkinnedMeshRenderer coat;
        readonly MaterialPropertyBlock coatParams = new MaterialPropertyBlock();
        static readonly int CoatWind = Shader.PropertyToID("_CoatWind");
        Vector3 wind;
        float previousLift, liftRate;

        // The ears follow the animated skull with independent, damped lag.
        // Wind comes from measured displacement, including takeoff and landing.
        void FollowThrough(float dt, Vector3 delta, bool reset)
        {
            float lift = head.position.y;
            if (reset)
            {
                previousLift = lift;
                liftRate = 0;
                wind = Vector3.zero;
            }
            Vector3 flow = -Vector3.ClampMagnitude(delta/Max(dt,.001f),20)/15;
            wind = Vector3.Lerp(wind, reset ? Vector3.zero : flow, 1-Exp(-12*dt));
            coat.GetPropertyBlock(coatParams);
            coatParams.SetVector(CoatWind,new Vector4(wind.x,wind.y,wind.z,clock));
            coat.SetPropertyBlock(coatParams);
            float liftNow = Clamp((lift-previousLift)/Max(.001f,dt),-6,6);
            previousLift = lift;
            liftRate = Lerp(liftRate,liftNow,1-Exp(-21*dt));
            float pressure = -Vector3.Dot(wind,root.forward);
            float lateral = Vector3.Dot(wind,root.right);
            for(int i=0;i<ears.Length;i++)
            {
                if(reset) earAngles[i]=earRates[i]=Vector2.zero;
                float side = i==0 ? -1 : 1;
                float flutter = Sin(clock*(19+i*2.2f)+side)*wind.magnitude;
                var target = new Vector2(
                    Clamp(-38*pressure - 5*liftRate + 9*flutter,-62,25),
                    Clamp(-23*lateral + 13*turn + side*(5*flutter-8*Abs(pressure)),-32,32));
                float frequency = 22+i*2;
                for(float remaining=Min(.085f,dt);remaining>0;remaining-=.008f)
                {
                    float step = Min(.008f,remaining);
                    earRates[i] += ((target-earAngles[i])*frequency - earRates[i]*.91f)*frequency*step;
                    earAngles[i] += earRates[i]*step;
                }
                var angles=earAngles[i];
                ears[i].rotation = Quaternion.AngleAxis(angles.y,root.forward)
                    * Quaternion.AngleAxis(angles.x,root.right) * ears[i].rotation;
            }
        }
        readonly Leg[] legs = new Leg[4];
        RatCombat lastKit;
        Vector3 previous, direction;
        float cycle, speed, hold, stand=1, clock, turn, previousYaw, strafe, forward, grounding=1;
        float squat, sneak, strideTime, sprint, landing, eruptionDuration;
        bool jumping;

        static float Ramp(float t,float a,float b) => SmoothStep(0,1,InverseLerp(a,b,t));

        // The player owns the four-metre arc. Pose around the pelvis without
        // changing either travel or the instant the host tests for contact.
        void Plunge(float t,bool running)
        {
            float upright=stand*(1-Ramp(t,0,.16f));
            float crouch=running?0:Ramp(t,0,.105f)*(1-Ramp(t,.105f,.24f));
            float kick=Ramp(t,running?0:.1f,running?.125f:.26f)*(1-Ramp(t,.26f,.48f));
            float tuck=Ramp(t,.26f,.47f)*(1-Ramp(t,.47f,.73f));
            float spear=Ramp(t,.51f,.86f);
            float pitch=-63*upright-34*kick+72*Ramp(t,.39f,.9f);
            Vector3 axis=root.right;
            Quaternion tilt=Quaternion.AngleAxis(pitch,axis);
            Vector3 along=tilt*root.forward;
            Vector3 dorsal=tilt*Vector3.up;
            body.position+=Vector3.up*(.604f*upright-.14f*crouch)-root.forward*(.08f*upright);
            body.rotation=tilt*body.rotation;
            head.rotation=Quaternion.AngleAxis(57*upright+11*kick+14*tuck-6*spear,axis)*head.rotation;
            Vector3 extension=along*(.11f*kick-.125f*tuck+.075f*spear);
            pelvis.position-=extension;
            tail.position-=extension;
            lumbar.position+=dorsal*(.155f*tuck+.06f*crouch);
            thorax.position+=extension;
            head.position+=extension-dorsal*(.076f*tuck);
            thorax.rotation=Quaternion.AngleAxis(16*tuck,axis)*thorax.rotation;
            pelvis.rotation=Quaternion.AngleAxis(-16*tuck,axis)*pelvis.rotation;
            foreach(var leg in legs)
            {
                leg.upper.position+=leg.rear?-extension:extension;
                // Hind legs push off, fold under the belly, then trail as the
                // forepaws reach past the muzzle and rake into the surface.
                float stroke=leg.side*Sin(t*PI*6)*(tuck+.7f*spear);
                float reach=leg.rear?-.7f*kick+.22f*tuck-.65f*spear:.34f*kick-.23f*tuck+.78f*spear;
                float drop=leg.rear?.64f:.72f;
                drop-=.26f*tuck+.32f*spear+.12f*crouch;
                Vector3 goal=leg.upper.position+along*(reach+.105f*stroke)
                    -dorsal*(drop+.08f*stroke)+axis*leg.side*(.075f+.08f*tuck);
                Vector3 pole=leg.rear?along:axis*leg.side-along;
                Quaternion paw=Quaternion.AngleAxis(pitch+(leg.rear?32:-16)*spear,axis)*root.rotation*leg.sole;
                leg.Reach(goal,pole,paw,Ramp(t,0,.14f));
            }
        }

        // Preserve the sampled Emerge clip. A jump exit already has a launch
        // pose, so it only needs the extra burst and paw spread.
        void Emerge(float left,bool intoJump)
        {
            float t=1-Clamp01(left/eruptionDuration);
            float blend=1-Ramp(t,.24f,1);
            float burst=Sin(PI*t)*blend;
            float strength=eruptionDuration<.2f?.32f:1;
            float pitch=-(intoJump?18:52)*blend*strength;
            Vector3 axis=root.right;
            body.position+=Vector3.up*strength*(.24f*burst-.34f*(1-Ramp(t,0,.29f)));
            body.rotation=Quaternion.AngleAxis(pitch,axis)*body.rotation;
            head.rotation=Quaternion.AngleAxis(-.38f*pitch+14*burst,axis)*head.rotation;
            lumbar.position+=Vector3.up*(.095f*burst);
            foreach(var leg in legs)
            {
                float lift=(leg.rear?22:-48)*burst*strength;
                leg.upper.rotation=Quaternion.AngleAxis(leg.side*(leg.rear?12:31)*burst*strength,root.forward)
                    *Quaternion.AngleAxis(lift,axis)*leg.upper.rotation;
            }
        }

        void Flight(RatCombat k)
        {
            float t=1-k.Jump/.72f;
            float arc=Sin(PI*t);
            float gather=arc*arc;
            float dive=k.DivePitch;
            float pitch=Lerp(-32,27,SmoothStep(0,1,t))+43*dive;
            Vector3 axis=root.right;
            body.rotation=Quaternion.AngleAxis(pitch,axis)*body.rotation;
            head.rotation=Quaternion.AngleAxis((-.54f+.4f*dive)*pitch,axis)*head.rotation;
            lumbar.position+=Vector3.up*(.19f*gather);
            Vector3 tuck=root.forward*(.104f*gather);
            pelvis.position+=tuck;
            tail.position+=tuck;
            thorax.position-=tuck;
            head.position-=tuck+Vector3.up*(.056f*gather);
            pelvis.rotation=Quaternion.AngleAxis(-17*gather,axis)*pelvis.rotation;
            thorax.rotation=Quaternion.AngleAxis(17*gather,axis)*thorax.rotation;
            foreach(var leg in legs)
            {
                leg.upper.position+=leg.rear?tuck:-tuck;
                float reach=leg.rear?32*(1-t)+34*dive:-38*t-35*dive;
                leg.upper.rotation=Quaternion.AngleAxis(reach+(leg.rear?-26:26)*gather,axis)*leg.upper.rotation;
            }
        }
        public float Cycle => cycle;

        public RatGait(Animator model)
        {
            root=model.transform.parent;
            var bones=model.GetComponentsInChildren<Transform>(true);
            Transform Bone(string name) => System.Array.Find(bones,b=>b.name==name);
            body=Bone("Body");
            head=Bone("Head");
            muzzle=Bone("Muzzle");
            headScale=head.localScale;
            coat=model.GetComponentInChildren<SkinnedMeshRenderer>();
            ears[0]=Bone("EarL");
            ears[1]=Bone("EarR");
            pelvis=Bone("Spine0");
            lumbar=Bone("Spine1");
            thorax=Bone("Spine2");
            tail=Bone("RatTail0");
            for(int i=0;i<legs.Length;i++)
            {
                string name=(i<2?"Fore":"Rear")+(i%2==0?"L":"R");
                Transform paw=Bone(name+"Paw");
                legs[i]=new Leg {
                    upper=Bone(name), shin=Bone(name+"Shin"), paw=paw, rear=i>=2,
                    sole=Quaternion.Inverse(root.rotation)*paw.rotation,
                    side=Sign(Vector3.Dot(paw.position-root.position,root.right))
                };
            }
        }

        public void Apply(float dt,RatCombat k,float run)
        {
            head.localScale=headScale;
            Vector3 origin=root.position;
            Quaternion facing=root.rotation;
            float yaw=root.eulerAngles.y;
            Vector3 delta=origin-previous;
            Vector3 displacement=delta;
            delta.y=0;
            float distance=delta.magnitude;
            previous=origin;
            bool air=k.Jump>0 || k.Plunge>0 || k.Dig>0;
            bool reset=k!=lastKit || distance>3;
            if(reset)
            {
                lastKit=k;
                previousYaw=yaw;
                direction=root.forward;
                distance=turn=cycle=speed=hold=strafe=clock=strideTime=sprint=0;
                stand=grounding=forward=1;
                jumping=false;
                landing=eruptionDuration=squat=sneak=0;
                foreach(var leg in legs) leg.planted=false;
            }
            clock+=dt;
            float damp=1-Exp(-19*dt);
            turn=Lerp(turn,Clamp(DeltaAngle(previousYaw,yaw)/Max(.01f,dt*280),-1,1),damp);
            StepPivot(yaw,dt,reset || air || run>.08f || distance>.003f || k.Attack>0 ||
                k.N.Drag>0 || k.N.Channel>0 || k.Erupt>0);
            previousYaw=yaw;
            if(jumping && !air) landing=.16f;
            jumping=k.Jump>0;
            eruptionDuration=k.Erupt>0?Max(eruptionDuration,k.Erupt):0;
            if(air)
            {
                foreach(var leg in legs) leg.planted=false;
                squat=sneak=0;
                if(k.Slamming)
                {
                    float p=k.DropProgress;
                    body.rotation=Quaternion.AngleAxis(17+15*p,root.right)*body.rotation;
                    head.rotation=Quaternion.AngleAxis(-21*p,root.right)*head.rotation;
                    lumbar.position+=Vector3.up*(.17f*(1-p));
                    foreach(var leg in legs)
                    {
                        float dropReach=leg.rear?.37f:.45f+.34f*p;
                        var goal=leg.upper.position-root.up*dropReach+root.right*(leg.side*.19f)
                            +root.forward*(leg.rear?-.17f:.24f);
                        leg.Reach(goal,leg.rear?root.forward:-root.forward,root.rotation*leg.sole,1);
                    }
                }
                else if(k.Plunge>0) Plunge(1-k.Plunge/.45f,k.RunningDive);
                else if(jumping)
                {
                    Flight(k);
                    if(k.Erupt>0) Emerge(k.Erupt,true);
                }
                FollowThrough(dt,displacement,reset);
                grounding=hold=speed=strideTime=0;
                return;
            }

            // Sample speed over the complete interval between host ticks. Distance
            // stays authoritative for phase even on a 144 Hz display.
            strideTime+=dt;
            if(distance>.0002f)
            {
                if(hold<=0) cycle=0;
                direction=delta/distance;
                hold=.048f;
                speed=Lerp(speed,Min(22,distance/Max(.001f,strideTime)),1-Exp(-19*strideTime));
                strideTime=0;
            }
            else
            {
                hold=Max(0,hold-dt);
                if(hold<=0) { speed=Lerp(speed,0,damp); strideTime=0; }
            }
            landing=Max(0,landing-dt);
            float compress=Sin(PI*landing/.16f);
            grounding=MoveTowards(grounding,1,dt*8);
            strafe=Lerp(strafe,Vector3.Dot(direction,root.right),damp);
            forward=Lerp(forward,Vector3.Dot(direction,root.forward),damp);
            float move=Min(Clamp01(run*1.6f),Clamp01(speed/4));
            var n=k.N;
            bool gesture=n.Drag>0 || n.Channel>0 || n.Exhale>.65f;
            bool attacking=k.Whip>0;
            float brace=Ramp(k.SlamImpact,0,.20f);
            sneak=Lerp(sneak,k.Crawling?1:0,1-Exp(-dt*19));
            squat=Lerp(squat,k.Crouching && !k.Crawling?1:0,1-Exp(-dt*18));
            float biped=squat*(1-brace);
            float stalk=Max(brace,sneak);
            float low=gesture || attacking || !(k.Sprinting || n.Rush>0)?0:move;
            low=Max(low*(1-biped),stalk);
            if(brace>.9f) { stand=0; grounding=1; }
            stand=Lerp(stand,1-low,1-Exp(-dt*(gesture || attacking?30:15)));
            sprint=Lerp(sprint,k.Sprinting || n.Rush>0?1:0,1-Exp(-dt*12));
            float gallop=(1-stand)*move*(1-stalk);
            float length=Lerp(2.55f,3.34f+.84f*sprint,1-stand);
            float reach=Lerp(.326f,.424f+.061f*sprint,1-stand)*(.72f+.28f*Clamp01(speed/7));
            length=Lerp(length,1.92f,biped);
            reach=Lerp(reach,.295f,biped);
            length=Lerp(length,2.04f,stalk);
            reach=Lerp(reach,.36f,stalk);
            float contact=Min(.51f,2*reach/length);
            cycle=Repeat(cycle+distance/length,1);
            float phase=(.5f-contact*.5f+cycle)*2*PI;
            float swing=Sin(phase), step=Sin(2*phase-.5f);

            float snap=k.Attack>0?Sin(PI*DanielBeat.Age(k)/DanielBeat.Duration):0;
            float recovery=k.Erupt>0?Ramp(1-k.Erupt/eruptionDuration,.24f,1):1;
            float weight=grounding*(1-snap)*recovery;
            weight=Clamp01(weight);
            float up=stand*weight;
            // Paired forefeet land first, then the rear feet gather under the
            // belly. Push-off straightens the spine into a short aerial phase.
            float bound=(cycle-.82f)*2*PI;
            float extension=Cos(bound);
            float gather=Max(0,-extension);
            float flight=Max(0,extension)*gallop;
            float drive=gallop*weight*(.78f+.22f*sprint);
            float breath=Sin(clock*3.66f);
            float shift=(1-move)*Sin(clock*.91f)*(gesture?0:1);
            // Apply offsets to this frame's sampled pose, preserving facial motion,
            // authored attacks and the in-place sweep around the body axis.
            float pitch=-63.3f*up+weight*move*(3*forward+4*step*stand)+drive*8*Sin(bound)*forward;
            pitch+=biped*up*(19+2*move*step);
            pitch+=stalk*weight*(4.5f+1.2f*step*move);
            float twist=weight*move*((4+5*stand)*Cos(phase)+14*strafe);
            twist+=pivotLean*7;
            float roll=weight*(move*(4*swing-7*strafe)-8*turn);
            // Shift the hips back into bent knees. Keep both forepaws off the floor.
            body.position+=facing*new Vector3(0,-.388f-.032f*step*move,-.095f)*(biped*up);
            body.position+=facing*new Vector3(stalk*move*.042f*swing,
                -weight*stalk*(.041f+.015f*step*move)-.039f*brace,0);
            body.position+=facing*new Vector3(
                up*(.075f*move*swing+.049f*pivotShift),
                .604f*up-.09f*compress+weight*(-.076f*move+.075f*stand*step*move+.155f*flight+.04f*gallop*gather),
                -.08f*up+.054f*gallop*weight);
            body.rotation=facing*Quaternion.Euler(pitch,twist,roll)*Quaternion.Inverse(facing)*body.rotation;
            head.rotation=facing*Quaternion.Euler(-.9f*pitch,-.72f*twist+7*turn*weight,-.62f*roll)
                *Quaternion.Inverse(facing)*head.rotation;

            // The three spine bones are siblings under Body. Translate their
            // weighted sections separately so the limbs, head and tail never
            // inherit a non-uniform scale or change their segment lengths.
            Vector3 axial=facing*Vector3.forward*(drive*extension*.125f);
            Vector3 arch=Vector3.up*(drive*gather*.115f);
            pelvis.position-=axial;
            lumbar.position+=arch;
            // Idle breathing stays in the chest, avoiding a periodic force on
            // the pelvis and its floor-supported tail.
            Vector3 inhale=up*(1-move)*(root.right*(.023f*shift)+Vector3.up*(.015f*breath));
            thorax.position+=axial+inhale;
            head.position+=axial-arch*.35f+inhale-drive*(.082f*root.forward+.11f*Vector3.up);
            tail.position-=axial;
            Quaternion bend=Quaternion.AngleAxis(11*drive*gather,root.right);
            thorax.rotation=bend*thorax.rotation;
            pelvis.rotation=Quaternion.Inverse(bend)*pelvis.rotation;

            if(stalk>0)
            {
                float lowPose=stalk*weight;
                head.position+=lowPose*(root.forward*.063f+Vector3.up*(.026f*breath-.032f*brace));
                thorax.position+=Vector3.up*(lowPose*.019f*breath);
                foreach(var ear in ears)
                    ear.rotation=Quaternion.AngleAxis(-26*lowPose,root.right)*ear.rotation;
            }
            AnimateBite(k);
            foreach(var leg in legs)
            {
                bool rear=leg.rear;
                if((gesture || attacking) && !rear) { leg.planted=false; continue; }
                float side=leg.side;
                leg.upper.position+=rear?-axial:axial;
                float stagger=Lerp(.075f,.5f,stand);
                float t=Repeat(cycle-(side<0?stagger:0)-(rear?Lerp(.405f,.5f,stand):0),1);
                float stalkOffset=(side<0?.5f:0)+(rear?.5f:0);
                if(stalk>.001f) t=Repeat(t+stalk*(Repeat(cycle-stalkOffset-t+.5f,1)-.5f),1);
                float f=Clamp01((t-contact)/(1-contact));
                float rise=Sin(PI*f);
                Vector3 anchor=origin+facing*new Vector3(side*((rear?.375f:.305f)+.047f*stalk+.065f*biped),rear?.105f:.097f,
                    rear?-.813f+.493f*stand-.061f*biped:.536f);
                bool planted=t<contact && hold>0 && weight>.8f && (rear || stand<.2f);
                Vector3 goal=anchor;
                if(planted)
                {
                    if(!leg.planted) leg.contact=anchor+direction*(reach-t*length);
                    goal+=Vector3.ClampMagnitude(leg.contact-anchor,reach+.13f);
                }
                else
                {
                    float along=t<contact ? reach-t*length : SmoothStep(-reach,reach,f)-(.112f+.085f*gallop)*Sin(f*2*PI);
                    float lift=Lerp(.226f+.082f*gallop,.113f,Max(stalk,biped))*rise*(1.28f-.59f*f);
                    goal+=move*(direction*along+root.right*(side*.067f*rise)+Vector3.up*lift);
                }
                leg.planted=planted;
                float tip=rise*(.86f-1.24f*f)*forward*move*Rad2Deg*.5f;
                float bank=0;
                if(!rear)
                {
                    float arm=side*move*Sin(phase-1.07f);
                    Vector3 hand=leg.upper.position+facing*new Vector3(
                        side*(.22f+.025f*shift)+.11f*arm*strafe,
                        -.8f+.12f*Abs(arm)+.02f*breath,
                        .12f+.32f*arm*forward+.028f*Sin(1.71f*clock+side));
                    hand+=biped*(root.forward*.19f+Vector3.up*.18f-root.right*(side*.04f));
                    goal=Vector3.Lerp(goal,hand,stand);
                    tip=Lerp(tip,74-13*arm,stand);
                    bank=side*stand*62;
                }
                var soleFacing=facing;
                if(rear && pivoting)
                {
                    int foot=side<0?0:1;
                    soleFacing=Quaternion.AngleAxis(footYaw[foot],Vector3.up);
                    goal=origin+soleFacing*new Vector3(side*.375f,.105f+footLift[foot],-.32f);
                    tip+=footLift[foot]*97;
                }
                Vector3 pole=rear?root.forward:facing*new Vector3(side*(.91f-.61f*stand),0,-.64f-.36f*stand);
                leg.Reach(goal,pole,soleFacing*Quaternion.Euler(tip,0,bank)*leg.sole,weight);
            }
            if(k.Erupt>0) Emerge(k.Erupt,false);
            FollowThrough(dt,displacement,reset);
        }
    }
}
