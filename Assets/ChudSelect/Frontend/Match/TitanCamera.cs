using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    public static class TitanCamera
    {
        // The camera runs on Unity's main thread. Reuse the hit buffers even
        // while holding the orbit against scenery for an entire encounter.
        static readonly RaycastHit[] hits=new RaycastHit[48];
        static readonly Collider[] overlaps=new Collider[32];
        static bool Scenery(Collider c)=>c && !c.attachedRigidbody && c.gameObject.isStatic;

        public static float Clearance(SharedBattle battle,Vector3 anchor,Vector3 axis,float limit,float radius,int mask)
        {
            if(limit<=0 || axis.sqrMagnitude<.000001f)return 0;
            axis.Normalize();
            radius=Max(.01f,radius);
            // PhysX sweeps omit colliders overlapping their initial sphere.
            if(mask!=0)
            {
                int count=Physics.OverlapSphereNonAlloc(anchor,radius,overlaps,mask,QueryTriggerInteraction.Ignore);
                bool inside=false;
                for(int i=0;i<count;i++)
                {
                    inside|=Scenery(overlaps[i]);
                    overlaps[i]=null;
                }
                if(inside)return 0;
                count=Physics.SphereCastNonAlloc(anchor,radius,axis,hits,limit,mask,QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++)
                    if(hits[i].distance<limit && Scenery(hits[i].collider))limit=hits[i].distance;
            }
            if(battle==null || !battle.Titan)return limit;
            // The host owns the changing terrain, platforms and ruins. Bracket
            // first contact then bisect to remove visible steps while orbiting.
            float stride=Clamp(radius*.7f,.07f,.21f);
            if(Blocked(battle,anchor,radius))return 0;
            for(float lo=0;lo<limit;)
            {
                float hi=Min(limit,lo+stride);
                if(!Blocked(battle,anchor+axis*hi,radius)){lo=hi;continue;}
                for(int i=0;i<7;i++)
                {
                    float mid=(lo+hi)*.5f;
                    if(Blocked(battle,anchor+axis*mid,radius))hi=mid;else lo=mid;
                }
                return lo;
            }
            return limit;
        }

        static bool Blocked(SharedBattle b,Vector3 p,float r)
        {
            float x=p.x,z=p.z;
            float gap=p.y-b.ScarHeight(x,z);
            if(gap<=r)return true;
            // A steep bank can touch the side of the sphere well before the
            // bottom reaches it. Project the local slope onto its normal.
            if(gap<r*5)
            {
                float dx=b.ScarHeight(x+r,z)-b.ScarHeight(x-r,z);
                float dz=b.ScarHeight(x,z+r)-b.ScarHeight(x,z-r);
                if(gap*gap<=r*r+.25f*(dx*dx+dz*dz))return true;
            }
            if(b.CourtSolid(x,z,p.y-r,2*r,r))return true;
            // Include the exposed edges of the stair slabs and the open space
            // below a gallery. CourtSolid already handles their support piers.
            if(Deck(b,p,r))return true;
            if(Abs(z-13)<3+r && (b.HuntTick<360 && Bell(p,r,-23,1,1) ||
                b.RuinTick[11]==0 && Bell(p,r,13,.88f,.61f)))return true;
            // Only landed keystones block the boom. Ignore flying fragments.
            for(int i=0;i<b.RuinTick.Length;i++)
            {
                if(b.RuinTick[i]==0 || Abs(x-SharedBattle.SiteX(i))>7+r || Abs(z-SharedBattle.SiteZ(i))>7+r)continue;
                for(int j=0;j<3;j++)
                {
                    if(b.HuntTick-b.RuinTick[i]<SharedBattle.StoneTime(j))continue;
                    float sx=SharedBattle.StoneX(i,j),sz=SharedBattle.StoneZ(i,j);
                    float dx=x-sx,dz=z-sz;
                    if(dx*dx+dz*dz>(1.35f+r)*(1.35f+r))continue;
                    float dy=Max(0,Abs(p.y-b.ScarHeight(sx,sz)-.75f)-.75f);
                    float edge=Max(0,Sqrt(dx*dx+dz*dz)-1.35f);
                    if(edge*edge+dy*dy<=r*r)return true;
                }
            }
            return false;
        }

        static bool Deck(SharedBattle b,Vector3 p,float r)
        {
            if(p.y>10+r || p.y< -1.12f-r)return false;
            float x=p.x,z=p.z;
            if(Abs(x)<13-r && (z<10-r || z>28+r))return false;
            float top=SharedBattle.Floor(x,z,b.RuinTick);
            if(top>0)
            {
                // Fastest stair run rises .6 m per metre. Expand along its
                // normal, keeping level decks at exactly one radius of clearance.
                float pad=top==6 || top==10?r:r*1.1662f;
                if(p.y<=top+pad && p.y>=top-1.12f-pad)return true;
            }
            return Edge(b,x+r,z,p.y) || Edge(b,x-r,z,p.y) || Edge(b,x,z+r,p.y) || Edge(b,x,z-r,p.y);
        }

        static bool Edge(SharedBattle b,float x,float z,float y)
        {
            float top=SharedBattle.Floor(x,z,b.RuinTick);
            return top>0 && y<=top && y>=top-1.12f;
        }

        static bool Bell(Vector3 p,float r,float x,float width,float height)
        {
            // Abbey/abbey.py, with the shorter east bell's stage scale.
            if(p.y< -r || p.y>18.1f*height+r)return false;
            float y=(p.y-r)/height;
            float half=width*(y<=3.06f?2.9f:y<=9.75f?2.7f:y<=14.57f?2.93f:Max(.15f,2.93f*(17.78f-y)/3.21f));
            float dx=Max(0,Abs(p.x-x)-half),dz=Max(0,Abs(p.z-13)-half);
            return dx*dx+dz*dz<=r*r;
        }

        // Sample the ordinary orbit each frame. No lens settings or camera state
        // outlive the bind, even if the match ends halfway through a catch.
        internal static void Frame(Camera lens,BattleActor defender,Vector3 contact,Vector3 wrist,float progress,bool shake)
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
