using UnityEngine;
using V=System.Numerics.Vector2;
using ChudSelect.Champions.Broccosloan;

namespace ChudSelect.Frontend
{
    // The current simulation walks the practice deck at y=0 inside its 42 m square.
    public sealed class VineAim
    {
        public V? Target {get;private set;}
        public bool Lane,Titan;
        float invalidUntil;
        public void Cancel(){Target=null;invalidUntil=0;}
        // Project through the shared reticle. The shoulder offset
        // makes the orbit yaw alone inaccurate, especially when aiming down.
        public static float StrikeYaw(Camera lens,Vector3 origin,float fallback)
        {
            if(!lens)return fallback;
            var ray=lens.ViewportPointToRay(new Vector3(CombatHud.Centre,CombatHud.Centre,0));
            Vector3 to=ray.direction.y<-.001f
                ?ray.GetPoint(-ray.origin.y/ray.direction.y)-origin:ray.direction;
            if(to.x*to.x+to.z*to.z<.0001f)return fallback;
            return Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg;
        }
        // The high Warden camera puts the feet below the normal reticle even at
        // maximum pitch. Compress the final few degrees to let both casts land in place.
        public static Vector3 WardenPoint(Camera lens,Vector3 origin,float reach,bool lane=false,bool titan=false)
        {
            var ray=lens.ViewportPointToRay(new Vector3(CombatHud.Centre,CombatHud.Centre,0));
            Vector3 to=ray.direction.y<-.001f
                ?ray.GetPoint(-ray.origin.y/ray.direction.y)-origin:ray.direction*1000;
            to.y=origin.y=0;
            float pitch=Mathf.DeltaAngle(0,lens.transform.eulerAngles.x);
            float underfoot=Mathf.SmoothStep(0,1,Mathf.InverseLerp(51,75,pitch));
            var p=origin+Vector3.ClampMagnitude(to,reach)*(1-underfoot);
            if(lane){p.z=Mathf.Clamp(p.z,-100,100);float w=SharedBattle.Width(p.z);p.x=Mathf.Clamp(p.x,-w,w);return p;}
            if(titan)return Vector3.ClampMagnitude(p,SharedBattle.CourtRadius);
            p.x=Rootstock.Bound(p.x);
            p.z=Rootstock.Bound(p.z);
            return p;
        }
        public bool ReadHurl(Camera lens,Vector3 origin,bool leap=false)
        {
            if(!Input.GetKeyDown(leap?KeyCode.C:KeyCode.E) || !Application.isFocused)return false;
            var p=WardenPoint(lens,origin,leap?PickleCombat.LeapRange:PickleCombat.HurlRange,Lane,Titan);
            if(!(Lane?SharedBattle.InLane(p.x,p.z):Titan?SharedBattle.InCourt(p.x,p.z):CanStand(p.x,p.z)))
            {
                invalidUntil=Time.unscaledTime+.58f;
                Target=null;
                return false;
            }
            invalidUntil=0;
            Target=new V(p.x,p.z);
            return true;
        }
        public static bool CanStand(float x,float z)
        {
            if(!(Mathf.Abs(x)<=21 && Mathf.Abs(z)<=21))return false;
            if(!Physics.Raycast(new Vector3(x,.25f,z),Vector3.down,out var hit,.30f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return false;
            return hit.normal.y>.75f && Mathf.Abs(hit.point.y)<.05f &&
                !Physics.CheckCapsule(new Vector3(x,.34f,z),new Vector3(x,1.66f,z),
                    .31f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }
        public static bool Project(Camera lens,Vector2 uv,out Vector3 point,bool lane=false,bool titan=false)
        {
            point=default;
            var ray=lens.ViewportPointToRay(uv);
            if(ray.direction.y>=0)return false;
            float distance=-ray.origin.y/ray.direction.y;
            if(distance<0)return false;
            point=ray.GetPoint(distance);
            point.y=0;
            return lane?SharedBattle.InLane(point.x,point.z):titan?SharedBattle.InCourt(point.x,point.z):CanStand(point.x,point.z);
        }
        public bool Read(Camera lens,int frame,bool ready)
        {
            if(!Input.GetKeyDown(KeyCode.E) || !Application.isFocused)return false;
            if(frame>=0)return true;
            if(!ready)return false;
            Vector3 p;
            if(Lane)
            {
                var ray=lens.ViewportPointToRay(new Vector3(CombatHud.Centre,CombatHud.Centre,0));
                p=ray.direction.y<-.001f?ray.GetPoint(-ray.origin.y/ray.direction.y):ray.GetPoint(1000);
            }
            else if(!Project(lens,new Vector2(CombatHud.Centre,CombatHud.Centre),out p,false,Titan))
            {
                invalidUntil=Time.unscaledTime+.58f;
                Target=null;
                return false;
            }
            invalidUntil=0;
            Target=new V(p.x,p.z);
            return true;
        }
        public float Resolve(Vector3 origin,ref float yaw)
        {
            if(!Target.HasValue)return Rootstock.Reach;
            var start=new V(origin.x,origin.z);
            var d=Target.Value-start;
            if(Lane)
            {
                if(d.Length()>PickleCombat.LaneReach)d=V.Normalize(d)*PickleCombat.LaneReach;
                float z=Mathf.Clamp(start.Y+d.Y,-100,100);
                float width=SharedBattle.Width(z);
                Target=new V(Mathf.Clamp(start.X+d.X,-width,width),z);
                d=Target.Value-start;
            }
            if(d.LengthSquared()>.00001f)yaw=Mathf.Atan2(d.X,d.Y)*Mathf.Rad2Deg;
            return d.Length();
        }
        public void Draw()
        {
            if(Time.unscaledTime<invalidUntil)
                GUI.Box(new Rect(Screen.width*.5f-90,Screen.height*CombatHud.Centre+20,180,26),"Aim at walkable ground");
        }
    }
}
