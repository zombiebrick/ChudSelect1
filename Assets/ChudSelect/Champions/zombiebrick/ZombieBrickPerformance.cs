using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    internal sealed partial class ZombieBrickView
    {
        sealed class Side
        {
            public readonly Transform upper,elbow,hand,hip,knee,foot;
            public readonly int sign;
            public bool planted;
            public Vector3 anchor;
            public float floor;
            public Side(Dictionary<string,Transform> bones,string suffix,int side)
            {
                upper=bones["UpperArm"+suffix];elbow=bones["Forearm"+suffix];hand=bones["Hand"+suffix];
                hip=bones["Thigh"+suffix];knee=bones["Shin"+suffix];foot=bones["Foot"+suffix];
                sign=side;
            }
        }
        Side left,right;
        Transform spine,head,pelvis;
        float stride,travel,air,sideStep,along,gallop,ride,contactFraction,phaseRate;
        float previousHeight,flight,impactAge=1,jumpAge;
        bool jumping;
        float landing;
        readonly List<Transform> joints=new List<Transform>();
        Quaternion[] previous,transition;
        Vector3 priorSpine,fromSpine;
        int take=-1;
        float blend;

        void BindMotion()
        {
            var b=skin.Bones;
            left=new Side(b,".L",1);right=new Side(b,".R",-1);
            spine=b["Spine"];head=b["Head"];pelvis=b["Pelvis"];
            foreach(var pair in b)
            {
                joints.Add(pair.Value);
                if(pair.Key.StartsWith("Hair.",System.StringComparison.Ordinal))locks.Add(pair.Value);
            }
            previous=new Quaternion[joints.Count];transition=new Quaternion[joints.Count];
        }

        void ResetMotion()
        {
            take=-1;stride=travel=air=sideStep=gallop=ride=0;
            along=impactAge=1;
            left.planted=right.planted=false;
            left.floor=right.floor=jumpAge=0;
            previousHeight=flight=landing=sideStep=0;
            jumping=false;
            ResetSprings();
        }
        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
        void Animate(BattlePlayer p,float dt,Vector3 delta)
        {
            float age=time-cast;
            bool preview=p==null;
            float roll=preview?0:Sin(PI*Clamp01(p.RollTicks/32f));
            bool surfing=preview?skill==6:p.SurfTicks>0 && !fallen;
            ride=preview?(surfing?1:0):MoveTowards(ride,surfing?1:0,dt*9);
            float board=SmoothStep(0,1,ride)*(1-roll);
            var local=transform.InverseTransformDirection(delta);
            var horizontal=new Vector2(local.x,local.z);
            float distance=horizontal.magnitude;
            float speed=preview || fallen?0:p.Speed;
            float moving=Clamp01(speed/1.35f);
            gallop=Lerp(gallop,InverseLerp(8,12,speed),1-Exp(-12*dt));
            stride=MoveTowards(stride,moving,dt*6.8f);
            float height=preview || fallen?0:p.Y;
            float vertical=dt>.0001f?(height-previousHeight)/dt:0;
            if(height>.015f && !jumping)
            {
                jumpAge=0;
                jumping=true;
            }
            if(jumping && height<.01f)
            {
                jumping=false;
                impactAge=0;
            }
            if(jumping)jumpAge+=dt;
            previousHeight=height;
            air=MoveTowards(air,jumping?1:0,dt*(jumping?9:12));
            flight=Lerp(flight,jumping?Clamp(vertical/5,-1,1):0,1-Exp(-19*dt));
            impactAge+=dt;
            landing=Ease(0,.066f,impactAge)*(1-Ease(.066f,.29f,impactAge))*(1-roll);
            float walk=1-InverseLerp(2,8,speed);
            phaseRate=Lerp(Lerp(1.62f,1.35f,gallop),3.6f,walk);
            contactFraction=Lerp(Lerp(.225f,.195f,gallop),.50f,walk);
            if(distance>.0001f)
            {
                float damper=1-Exp(-17*dt);
                along=Lerp(along,local.z/distance,damper);
                sideStep=Lerp(sideStep,local.x/distance,damper);
                // One complete left/right stride per cycle. Cap guest corrections.
                if(!jumping && !surfing)
                    travel=Repeat(travel+Min(distance*phaseRate,dt*18),PI*2);
            }
            // Frames from the new Blender take. Use host counters for multi-hit
            // timing and revival so a guest can enter either sequence midway.
            int mode=0;
            float frame=preview?1+49*(.5f-.5f*Cos(time*1.78f)):391+Repeat(time*30,120);
            if(fallen)
            {
                mode=6;frame=308+15*Clamp01((p.TabDown>0?(48-p.TabDown)/60f:downAge)/.44f);
            }
            else if(!preview && p.TabDream>BattlePlayer.TabDreamTicks-35 && age>p.MusicAge)
            {
                mode=7;frame=323+p.MusicAge*30;
            }
            else if(preview?skill==4 && age<2.91f:p.PawTicks>0)
            {
                mode=4;frame=211+(preview?age*30:(172-p.PawTicks)*.5f);
            }
            else if(skill==3 && launch && age<.84f)
            {
                mode=5;frame=167+age*30;
            }
            else if(preview?skill==3 && !launch:p.BrickRecall>0 || p.BoulderReady)
            {
                mode=3;frame=113+Min(43,age*107)+2*Sin(5*time);
            }
            if(mode!=take)
            {
                if(take>=0)
                {
                    System.Array.Copy(previous,transition,joints.Count);
                    fromSpine=priorSpine;
                    blend=0;
                }
                else blend=1;
                take=mode;
            }
            skin.Sample(frame);
            // The Blender takes share a left heel contact at phase zero.
            // Evaluate only the active layers. Reuse the pose table for every actor.
            float run=stride*(1-air)*(1-roll)*(1-board);
            if(mode==0 && !preview)
            {
                if(stride>0 && board<1)
                {
                    float phase=travel/(2*PI);
                    skin.Sample(512+32*phase,stride);
                    if(gallop>0)skin.Sample(545+24*phase,gallop*stride);
                }
                if(jumping)
                {
                    float jumpFrame=flight>=0?570+10*Clamp01(jumpAge/.39f):580+8*(1-Clamp01(height/1.78f));
                    skin.Sample(jumpFrame,air);
                }
                else if(impactAge<.31f)
                    skin.Sample(588+12*impactAge/.31f,1-Ease(.055f,.31f,impactAge));
                if(board>0)skin.Sample(1,board);
            }
            if(blend<1)
            {
                blend=Min(1,blend+dt*8);
                float mix=SmoothStep(0,1,blend);
                for(int i=0;i<joints.Count;i++)
                    joints[i].localRotation=Quaternion.Slerp(transition[i],joints[i].localRotation,mix);
                spine.localPosition=Vector3.Lerp(fromSpine,spine.localPosition,mix);
            }
            for(int i=0;i<joints.Count;i++)previous[i]=joints[i].localRotation;
            priorSpine=spine.localPosition;
            float dip=run*(.075f+.031f*gallop+.037f*Cos(4*PI*(travel/(2*PI)-.11f)));
            pelvis.localPosition+=new Vector3(.017f*run*Sin(travel),-dip-.18f*roll-.103f*landing,-.032f*landing);
            spine.localRotation*=Quaternion.Euler(49*roll,0,-10*sideStep*run);
            head.localRotation*=Quaternion.Euler(29*roll,0,4*sideStep*run);
            if(!preview && !fallen)
            {
                Leg(left,run,roll,board,dt);
                Leg(right,run,roll,board,dt);
            }
            skin.Expression(time,false);
            if(!fallen)
            {
                bool charging=!preview && p.StormCharge>0;
                bool performing=!preview && p.Overdrive;
                if(board>0)Surf(board,mode==0);
                if(charging)WindStorm(Ease(0,10,p.StormCharge),0);
                else if(skill==5 && age<.465f)Throw(age);
                else if(skill==1 && age<.58f)CastStorm(age);
                else if(skill==2 && age<.74f)Drink(age);
                else if(mode==4)CatClap(preview?age:(BattlePlayer.PawDuration-p.PawTicks)/60f);
                else if(mode==3 || mode==5)Conjure(age,mode==5);
                else if(mode==0 && performing)ElectroDance(p.MusicAge,run,board,roll);
            }
            if(roll>.001f)
            {
                Reach(left,new Vector3(.1f,-.75f,.53f),new Vector3(-.32f,.55f,.61f),roll,0);
                Reach(right,new Vector3(-.1f,-.75f,.53f),new Vector3(.32f,.55f,.61f),roll,0);
            }
            UpdateSprings(dt,local,run,roll);
        }

        // Preserve the deck contact plane while the torso aims independently.
        void Surf(float w,bool balance)
        {
            float swell=Sin(time*5.2f),bank=sideStep*.72f+.28f*Sin(time*2.6f);
            float tuck=air*(1-.65f*Abs(flight));
            // Knees and shoes turn broadside on the board. Counter-rotate the
            // chest and eyes to follow the aim without moving the projectile.
            pelvis.localRotation*=Quaternion.Euler(0,-78*w,0);
            pelvis.localPosition+=new Vector3(.055f*bank,.112f-.032f*swell-.11f*tuck,-.032f)*w;
            Quaternion broadside=transform.rotation*Quaternion.Euler(0,-78,0);
            for(int i=0;i<2;i++)
            {
                Side leg=i==0?left:right;
                float s=leg.sign;
                var foot=transform.TransformPoint(.05f*s,.342f+.018f*s*Sin(time*7),s*.261f);
                Solve(leg,foot,broadside*new Vector3(.46f*s,0,1),
                    broadside*Quaternion.Euler(0,s*18,0),w);
                if(balance)
                    Reach(leg,new Vector3(.44f*s,-.33f+.29f*s*bank+.31f*tuck,.92f*s),
                        new Vector3(.38f*s,.13f-.3f*s*bank+.5f*tuck,.77f*s),w,18*s*bank);
            }
            spine.localRotation*=Quaternion.Euler((12+16*tuck)*w,38*w,-13*bank*w);
            head.localRotation*=Quaternion.Euler((-10-9*tuck)*w,36*w,7*bank*w);
        }

        // The supplied 32-frame, 10 fps dance opens the arms, draws a heart,
        // then lifts the opposite heel for the paired cheek pose.
        void ElectroDance(float seconds,float run,float board,float roll)
        {
            float t=Repeat(seconds,3.2f);
            float w=Ease(.55f,.83f,seconds)*(1-Ease(9.67f,10,seconds))*(1-roll);
            float heart=Ease(.94f,1.33f,t)*(1-Ease(1.91f,2.18f,t));
            float paws=Ease(1.91f,2.18f,t)*(1-Ease(2.83f,3.2f,t));
            float pulse=IdolBeat.Pulse(seconds);
            float turn=Cos(t*PI*.625f);
            float kick=w*(1-run)*(1-board)*(1-air);
            float hop=SmoothStep(0,1,heart+paws);
            pelvis.localPosition+=kick*new Vector3(.096f*(heart-paws),
                (.10f+.049f*pulse)*hop-.027f*pulse,0);
            pelvis.localRotation*=Quaternion.Euler(0,turn*18*kick,0);
            spine.localRotation*=Quaternion.Euler((6*heart-8*paws)*w,turn*12*w,(-11*paws+7*heart)*w);
            head.localRotation*=Quaternion.Euler((6*pulse-4)*w,-turn*(12*w+18*kick),(-12*heart+17*paws)*w);
            for(int i=0;i<2;i++)
            {
                Side side=i==0?left:right;
                int s=side.sign;
                float heel=(s<0?heart:paws)*kick;
                side.hip.localRotation*=Quaternion.Euler(13*heel,16*s*heel,6*s*heel);
                side.knee.localRotation*=Quaternion.Euler(74*heel,0,0);
                side.foot.localRotation*=Quaternion.Euler(20*heel,0,0);
                Vector3 upper=new Vector3(s,-.53f+.34f*pulse,.21f);
                Vector3 lower=new Vector3(.94f*s,-.26f+.23f*pulse,.22f);
                upper=Vector3.Lerp(upper,new Vector3(.26f*s,-.42f,.86f),heart);
                lower=Vector3.Lerp(lower,new Vector3(-s,.34f,.06f),heart);
                upper=Vector3.Lerp(upper,new Vector3(.62f*s,-.37f,.51f),paws);
                lower=Vector3.Lerp(lower,new Vector3(-.5f*s,1,.02f),paws);
                Reach(side,upper,lower,w,28+39*paws+9*pulse);
                side.hand.localRotation*=Quaternion.Euler(0,-s*(57*heart+16*paws)*w,10*s*w);
            }
        }

        void CatClap(float seconds)
        {
            float w=Ease(0,.19f,seconds)*(1-Ease(2.66f,2.87f,seconds));
            float beat=(60*seconds-42)/BattlePlayer.PawInterval;
            float lean=Cos(PI*beat);
            head.localRotation*=Quaternion.Euler(6*Cos(2*PI*beat)*w,0,14*lean*w);
            spine.localRotation*=Quaternion.Euler(0,-9*lean*w,-6*lean*w);
            if(beat<0)
            {
                float amount=w*(1-Ease(-.55f,0,beat));
                Paw(left,amount,0);Paw(right,amount,0);
            }
        }

        void Conjure(float age,bool toss)
        {
            float w=toss?Sin(PI*Clamp01(age/.8f)):Ease(0,.35f,age);
            float nod=toss?1:Sin(5*time);
            spine.localRotation*=Quaternion.Euler((toss?14:-6)*w,0,6*nod*w);
            head.localRotation*=Quaternion.Euler((toss?-5:-11)*w,-5*nod*w,-10*nod*w);
            left.hand.localRotation*=Quaternion.Euler(12*w,0,23*nod*w);
            right.hand.localRotation*=Quaternion.Euler(12*w,0,-23*nod*w);
        }
        readonly RaycastHit[] contacts=new RaycastHit[8];
        void Leg(Side side,float run,float roll,float board,float dt)
        {
            int s=side.sign;
            float cycle=Repeat(travel/(2*PI)+(s<0?.5f:0),1);
            float contact=contactFraction;
            float reach=PI*contact/phaseRate;
            float sweep=Clamp01((cycle-contact)/(1-contact));
            float strideZ=cycle<contact?Lerp(reach,-reach,cycle/contact):
                reach*(-Cos(PI*sweep)-.16f*Sin(2*PI*sweep));
            float lift=Sin(PI*sweep);
            float up=lift*lift*(.24f+.23f*gallop)*(1+.33f*Cos(PI*sweep));
            float weight=Clamp01(run+landing)*(1-board)*(1-roll);
            if(weight>.001f)
            {
                var goal=transform.TransformPoint(s*.195f+sideStep*strideZ*run,.113f+up*run,.045f+along*strideZ*run);
                // Lock the support ankle in world space through toe-off. Release
                // on hard steering, knockback or a guest position correction.
                bool plant=cycle<contact && run>.76f;
                if(plant && (!side.planted || (side.anchor-goal).sqrMagnitude>.065f))side.anchor=goal;
                if(plant)goal=side.anchor;
                side.planted=plant;
                float floor=0;
                Vector3 normal=Vector3.up;
                var ground=goal;
                ground.y=transform.position.y+.34f;
                int hits=Physics.RaycastNonAlloc(ground,Vector3.down,contacts,.65f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                float nearest=float.PositiveInfinity;
                for(int i=0;i<hits;i++)
                {
                    var hit=contacts[i];
                    if(hit.distance>=nearest || hit.normal.y<.68f || hit.rigidbody ||
                        hit.collider.transform.IsChildOf(transform))continue;
                    nearest=hit.distance;
                    normal=hit.normal;
                    floor=Clamp(hit.point.y-transform.position.y,-.17f,.19f);
                }
                // Some modes have no terrain colliders. Fall back to the
                // authoritative deck height already carried on the actor root.
                side.floor=MoveTowards(side.floor,floor,dt*3);
                goal.y+=side.floor;
                float toe=run*lift*(19+34*gallop)*Cos(PI*sweep);
                var slope=Quaternion.FromToRotation(Vector3.up,Vector3.Lerp(normal,Vector3.up,lift));
                float correction=1-lift*.28f*(1-Abs(sideStep));
                Solve(side,goal,transform.forward+transform.right*(s*.14f+sideStep*.27f),
                      slope*transform.rotation*Quaternion.Euler(toe,s*6,0),weight*correction);
            }
            else
            {
                side.planted=false;
                side.floor=0;
            }
            side.hip.localRotation*=Quaternion.Euler(-roll*96,0,0);
            side.knee.localRotation*=Quaternion.Euler(roll*98,0,0);
            side.foot.localRotation*=Quaternion.Euler(roll*4,0,0);
        }

        static void Solve(Side side,Vector3 goal,Vector3 pole,Quaternion facing,float weight)
        {
            var hip=side.hip;var knee=side.knee;var foot=side.foot;
            float a=Vector3.Distance(hip.position,knee.position);
            float b=Vector3.Distance(knee.position,foot.position);
            var axis=(goal-hip.position).normalized;
            float d=Clamp(Vector3.Distance(goal,hip.position),Abs(a-b)+.001f,a+b-.002f);
            float u=(a*a+d*d-b*b)/(2*d);
            var bend=Vector3.ProjectOnPlane(pole,axis).normalized;
            var thigh=axis*u+bend*Sqrt(Max(0,a*a-u*u));
            var shin=axis*d-thigh;
            hip.rotation=Quaternion.Slerp(hip.rotation,Quaternion.FromToRotation(knee.position-hip.position,thigh)*hip.rotation,weight);
            knee.rotation=Quaternion.Slerp(knee.rotation,Quaternion.FromToRotation(foot.position-knee.position,shin)*knee.rotation,weight);
            foot.rotation=Quaternion.Slerp(foot.rotation,facing,weight);
        }

        void AimSegment(Transform a,Transform b,Vector3 target,float strength)
        {
            Vector3 axis=b.position-a.position;
            if(axis.sqrMagnitude<1e-8f)return;
            var turn=Quaternion.FromToRotation(axis,transform.TransformDirection(target));
            a.rotation=Quaternion.Slerp(Quaternion.identity,turn,strength)*a.rotation;
        }
        void Reach(Side arm,Vector3 upper,Vector3 lower,float amount,float pitch)
        {
            AimSegment(arm.upper,arm.elbow,upper,amount);
            AimSegment(arm.elbow,arm.hand,lower,amount);
            arm.hand.rotation=Quaternion.Slerp(arm.hand.rotation,transform.rotation*Quaternion.Euler(pitch,0,0),amount);
        }
        // Draw the elbow back past the shoulder. Lead with it, then straighten
        // the forearm through the release and let the wrist cross the body.
        void Throw(float age)
        {
            int s=throwingSide;
            Side lead=s>0?left:right,brace=s>0?right:left;
            float pull=Ease(0,.081f,age),drive=Ease(.083f,.17f,age);
            float snap=Ease(.111f,.18f,age),follow=Ease(.203f,.314f,age);
            float weight=pull*(1-Ease(.275f,.454f,age));
            float twist=s*Lerp(34,-31,drive)*weight;
            spine.localRotation*=Quaternion.Euler(weight*Lerp(-9,15,drive),twist,weight*s*Lerp(-9,8,drive));
            head.localRotation*=Quaternion.Euler(-6*drive*weight,-twist*.76f,0);
            var reach=new Vector3(-s*.075f,aimLift+.055f,1);
            Vector3 upper=Vector3.Lerp(new Vector3(s*.8f,.18f,-.86f),reach,drive);
            upper+=new Vector3(s*.31f,.91f,0)*Sin(PI*drive);
            Vector3 lower=Vector3.Lerp(new Vector3(-s*.17f,.98f,-.27f),reach,snap);
            lower+=Vector3.up*(.79f*Sin(PI*snap));
            Reach(lead,Vector3.Lerp(upper,new Vector3(-s*.22f,-.58f,.77f),follow),
                Vector3.Lerp(lower,new Vector3(-s*.64f,-.42f,.67f),follow),weight,-24+36*snap+27*follow);
            Reach(brace,new Vector3(-s*.69f,-.56f,.44f-drive),new Vector3(s*.37f,.64f,.76f),.88f*weight,23*drive);
            head.localRotation*=Quaternion.Euler(0,0,s*10*follow*weight);
        }
        void Peace()
        {
            skin.Expression(time,true);
            float sway=Sin(time*2.7f);
            float wink=Ease(0,.38f,.38f-Abs(Repeat(time,7.42f)-1.01f));
            spine.localRotation*=Quaternion.Euler(7+3*wink,8,-5+sway);
            head.localRotation*=Quaternion.Euler(-7,-9,10+2*sway+5*wink);
            Reach(right,new Vector3(-.29f,-.84f,-.54f),new Vector3(.84f,-.48f,-.08f),1,50);
            Reach(left,new Vector3(.37f,-.22f,.91f),new Vector3(-.59f,.83f,.19f),1,0);
            left.hand.rotation=transform.rotation*Quaternion.LookRotation(
                new Vector3(-.32f+.06f*sway-.11f*wink,.94f,.12f),Vector3.forward);
            left.hip.localRotation*=Quaternion.Euler(-5,14,13);
            left.foot.localRotation*=Quaternion.Euler(5,0,-13);
        }
        void CastStorm(float age)
        {
            WindStorm(1-Ease(.24f,.56f,age),Ease(0,.105f,age));
        }
        void WindStorm(float w,float thrust)
        {
            float coil=w*(1-thrust),push=w*thrust;
            head.localRotation*=Quaternion.Euler(-9*w,18*coil+12*push,-8*coil+6*push);
            spine.localRotation*=Quaternion.Euler(-12*coil+17*push,25*coil-31*push,-5*coil+6*push);
            float stance=(1-ride)*(1-stride)*(1-air);
            pelvis.localPosition+=new Vector3(.06f*coil-.11f*push,-.042f*w,0)*stance;
            for(int i=0;i<2;i++)
            {
                var arm=i==0?left:right;
                int s=arm.sign;
                arm.hip.localRotation*=Quaternion.Euler(-14*w*stance,10*s*w*stance,14*s*w*stance);
                arm.knee.localRotation*=Quaternion.Euler(26*w*stance,0,0);
                arm.foot.localRotation*=Quaternion.Euler(-12*w*stance,0,-14*s*w*stance);
                // One extended palm on the firing line, one elbow drawn back.
                var upper=s>0?new Vector3(-.1f,.16f,1):new Vector3(-.72f,.11f,-.83f);
                var lower=s>0?new Vector3(-.06f,.17f,1):new Vector3(.57f,.86f,.13f);
                Reach(arm,Vector3.Lerp(new Vector3(.48f*s,-.55f,.61f),upper,thrust),
                    Vector3.Lerp(new Vector3(.72f-.34f*s,.85f,.42f),lower,thrust),w,38*(1-thrust)-42*thrust);
            }
        }
        void Paw(Side side,float w,float f)
        {
            int s=side.sign;
            Reach(side,Vector3.Lerp(new Vector3(.5f*s,-.68f,.38f),new Vector3(s*.47f,.83f,.6f),f),
                Vector3.Lerp(new Vector3(-.65f*s,.86f,.1f),new Vector3(.23f*s,.85f,.49f),f),w,58-34*f);
        }
        void Drink(float age)
        {
            float w=Ease(0,.23f,age)*(1-Ease(.41f,.73f,age));
            Reach(right,new Vector3(-.18f,-.53f,.86f),new Vector3(.66f,.8f,-.28f),w,-40);
            Reach(left,new Vector3(.94f,-.26f,.13f),new Vector3(-.62f,.83f,.27f),w,54);
            head.localRotation*=Quaternion.Euler(-17*w,-12*w,13*w);
            spine.localRotation*=Quaternion.Euler(-6*w,0,-7*w);
        }
    }
}
