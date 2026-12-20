using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect
{
    // World-space, length-constrained chain. This replaces Tail Animator on Daniel:
    // there is one pose writer, no authored wave, and a free particle beyond the
    // final bone so RatTail17 has its own inertia and orientation.
    sealed class RatTail
    {
        sealed class Link
        {
            public Transform bone;
            public Vector3 axis, offset, point, velocity, impulse;
            public float length, radius, fraction;
        }

        readonly Link[] links = new Link[18];
        Vector3 last, anchor, travel;
        float previousYaw, resting;
        bool reset=true;

        public RatTail(Animator model)
        {
            var bones=model.GetComponentsInChildren<Transform>(true);
            for(int i=0;i<links.Length;i++)
            {
                var bone=System.Array.Find(bones,b=>b.name=="RatTail"+i);
                float f=(i+1f)/links.Length;
                links[i]=new Link { bone=bone, offset=bone.localPosition, fraction=f, radius=Lerp(.119f,.018f,f) };
            }
            for(int i=0;i<links.Length;i++)
            {
                var link=links[i];
                if(i+1<links.Length)
                {
                    link.axis=links[i+1].offset.normalized;
                    link.length=Vector3.Distance(link.bone.position,links[i+1].bone.position);
                }
                else
                {
                    link.axis=links[i-1].axis;
                    link.length=links[i-1].length;
                }
            }
        }

        public void Reset() => reset=true;
        public void Disable() => Reset();

        // Project onto the fixed-length sphere and its intersection with y=radius.
        // Clamping only the height would shorten a bone on every ground contact.
        static Vector3 Constrain(Vector3 parent,Vector3 direction,Link link)
        {
            float clearance=(parent.y-link.radius)/link.length;
            // Round into contact ahead of the floor. A late hard clamp creates
            // a visible corner where the airborne portion meets the ground.
            float minY=Clamp(Max(-clearance,-Sqrt(.24f*Max(0,clearance))),-1,1);
            if(direction.y<minY)
            {
                direction.y=0;
                direction=direction.normalized*Sqrt(Max(0,1-minY*minY));
                direction.y=minY;
            }
            return parent+link.length*direction;
        }

        void Repose(Vector3 root,float yaw)
        {
            var parent=root;
            foreach(var link in links)
            {
                float bend=yaw+.3f*link.fraction*link.fraction;
                var backward=new Vector3(-Sin(bend),-.48f*(1-link.fraction),-Cos(bend));
                link.point=Constrain(parent,backward.normalized,link);
                link.velocity=link.impulse=Vector3.zero;
                parent=link.point;
            }
            last=anchor=root;
            travel=Vector3.zero;
            previousYaw=yaw;
            resting=0;
            reset=false;
        }

        void Integrate(Vector3 root,float yaw,float h)
        {
            float angle=yaw;
            var back=new Vector3(-Sin(angle),0,-Cos(angle));
            var side=new Vector3(back.z,0,-back.x);
            var drift=root-anchor;
            var speed=Vector3.ClampMagnitude(drift/h,34);
            travel=Vector3.Lerp(travel,speed,1-Exp(-8*h));
            anchor=root;
            var lateral=Vector3.ProjectOnPlane(travel,Vector3.up);
            // Split steady movement from the real kicks of the pelvis. Each
            // segment passes its transient to its neighbour, so a stride bends
            // the base before it reaches the tip. No clock or idle noise.
            var kick=speed-travel;
            var impulse=side*Clamp(-.29f*Vector3.Dot(kick,side),-.55f,.55f)
                +Vector3.up*Clamp(-.14f*kick.y,-.45f,.45f);
            float transport=1-Exp(-110*h);
            float run=Clamp01(lateral.magnitude/14);
            float slide=Clamp(-Vector3.Dot(lateral,side)*.085f,-1,1);
            var tangent=(back+Vector3.up*-.34f).normalized;
            var oldParent=root-drift;
            var parent=root;
            foreach(var link in links)
            {
                float f=link.fraction;
                // Transport the previous link direction independently of parent
                // projection. An upstream correction must never become tip speed.
                var old=link.point;
                var direction=(old-oldParent).normalized;
                oldParent=old;
                link.impulse=Vector3.Lerp(link.impulse,impulse,transport);
                impulse=link.impulse;
                var goal=(back+side*(slide*(.1f+.95f*f)+.24f*f*f*(1-.75f*run))
                    +Vector3.up*(.085f*run-.46f*(1-f)-Clamp(travel.y*.042f,-.34f,.4f)*f)
                    +.96f*impulse).normalized;
                // Angular spring in the plane perpendicular to the link.
                // Lower distal stiffness leaves a visible follow-through on
                // rapid turns without feeding length corrections into velocity.
                float rate=Lerp(54,21,f);
                link.velocity+=h*(rate*rate*(goal-direction)-1.34f*rate*link.velocity);
                link.velocity=Vector3.ProjectOnPlane(link.velocity,direction);
                direction=(direction+link.velocity*h).normalized;
                direction=Vector3.RotateTowards(tangent,direction,.2f,0);
                var next=Constrain(parent,direction,link);
                if(next.y<=link.radius+.001f && link.velocity.y<0) link.velocity.y=0;
                link.point=next;
                tangent=(next-parent)/link.length;
                parent=next;
            }
        }

        public void Simulate(float dt,float yaw)
        {
            if(dt<=0) return;
            var root=links[0].bone.position;
            if(reset || dt>.25f || (root-last).sqrMagnitude>16) Repose(root,yaw);
            float turn=DeltaAngle(previousYaw*Rad2Deg,yaw*Rad2Deg)*Deg2Rad;
            // Sleep the settled chain, including its tip. Wake immediately on
            // translation, turning or a new body pose.
            resting=(root-last).sqrMagnitude<1e-10f && Abs(turn)<1e-5f ? resting+dt : 0;
            int steps=Max(1,CeilToInt(dt*180));
            float h=dt/steps;
            for(int i=1;resting<.75f && i<=steps;i++)
            {
                float t=(float)i/steps;
                Integrate(Vector3.Lerp(last,root,t),previousYaw+turn*t,h);
            }
            for(int i=0;i<links.Length;i++)
            {
                var l=links[i];
                if(i>0) l.bone.localPosition=l.offset;
                var direction=l.point-l.bone.position;
                l.bone.rotation=Quaternion.FromToRotation(l.bone.TransformDirection(l.axis),direction)*l.bone.rotation;
            }
            previousYaw=yaw;
            last=root;
        }
    }
}
