using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    sealed partial class TitanCourt
    {
        SkinnedMeshRenderer seal;
        Light jade;
        Vector3 treasure;
        Vector3 lastJaw;
        Quaternion lastJawRotation;
        const int ReturnAt=SharedBattle.DrainTicks+SharedBattle.RetreatTicks-98;

        // Keep the wounded palm below the eyes, then sink to a low
        // angle as Chuddle drops the hand and fixes on the hunter.
        void ReactionView(float age)
        {
            moltShot=true;
            var cam=lens.transform;
            float push=Ease(98,160,age);
            float mix=Ease(0,49,age)*(1-Ease(SharedBattle.ReactionTicks-45,SharedBattle.ReactionTicks,age));
            var eye=Vector3.Lerp(new Vector3(14,31,-12),new Vector3(4,12,-9),push);
            var focus=shell.position+Vector3.Lerp(new Vector3(25,-21,-5),new Vector3(0,-5,0),push);
            var origin=Vector3.Lerp(cam.position,eye,mix);
            origin.y+=4*Sin(PI*mix);
            cam.SetPositionAndRotation(origin,Quaternion.Slerp(cam.rotation,Quaternion.LookRotation(focus-eye),mix));
            lens.fieldOfView=Lerp(arrivalField,32-15*push,mix);
        }

        void WithdrawHands()
        {
            float t=b.FinaleAge;
            float heave=Ease(143,258,t);
            float sink=Ease(260,416,t);
            ReadyPose(b.HuntTick,b.Side,false,out var rest,out var turn,out _);
            var recoil=new Vector3(18*b.Side,22,27)*Sin(PI*heave);
            claw.SetPositionAndRotation(Vector3.Lerp(lastJaw,rest,heave)+recoil+
                new Vector3(31,-153,126)*sink,Quaternion.Slerp(lastJawRotation,turn,heave)*
                Quaternion.Euler(0,0,-51*sink));
            jaw.SetBlendShapeWeight(0,36+46*heave);
            if(muscle)muscle.SetBlendShapeWeight(0,jaw.GetBlendShapeWeight(0));
            hook.position+=new Vector3(28,-78,115)*Ease(236,407,t);
            secondArm.Pose(hook,shell,-b.Side,false,-sink);
            if(t>=ReturnAt)
            {
                claw.gameObject.SetActive(false);
                hook.gameObject.SetActive(false);
                secondArm.Pose(hook,shell,-b.Side);
                shell.gameObject.SetActive(false);
                if(mantle)mantle.gameObject.SetActive(false);
                if(muscle)muscle.enabled=false;
            }
        }

        void ReturnAmulet(float time)
        {
            danger.enabled=pulse.enabled=inner.enabled=outer.enabled=false;
            bool show=b.FinaleAge>=ReturnAt && b.Winner<0;
            goal.enabled=show;
            relic.gameObject.SetActive(show);
            if(jade)jade.enabled=show;
            if(!show){Shader.SetGlobalFloat("_JadeLight",0);return;}
            float rise=Ease(0,63,b.FinaleAge-ReturnAt);
            var centre=new Vector3(SharedBattle.AmuletX,b.WalkingFloor(SharedBattle.AmuletX,SharedBattle.AmuletZ),SharedBattle.AmuletZ);
            Circle(goal,centre,SharedBattle.PickupRadius);
            if(seal)seal.transform.position=centre-Vector3.up*.72f*(1-rise);
            relic.SetPositionAndRotation(centre+Vector3.up*(.22f+rise*(1.55f+.13f*Sin(time*3))),
                Quaternion.Euler(0,18*Sin(time*2),0));
            Shader.SetGlobalFloat("_JadeLight",rise);
            if(jade){jade.transform.position=relic.position-Vector3.forward*.46f;jade.intensity=rise*3;}
        }

        void RetreatView(float t)
        {
            moltShot=true;
            var cam=lens.transform;
            Vector3 eye,aim;
            float fov;
            if(t<142)
            {
                var cell=new Vector3(b.BlueCellX(b.ActiveCell),b.TineTop(1.5f),b.BlueCellZ(b.ActiveCell));
                float orbit=Ease(0,142,t);
                eye=cell+new Vector3(-b.Side*(5+2*orbit),2.6f+2*orbit,-(5-3*orbit));
                aim=cell+new Vector3(.65f*b.Side,.38f,0);
                fov=49;
            }
            else if(t<ReturnAt)
            {
                float fall=Ease(206,ReturnAt,t);
                eye=new Vector3(-31,31+5*fall,8);
                aim=new Vector3(130,147+8*Sin(PI*fall)-67*fall,339);
                fov=36-6*fall;
            }
            else
            {
                float dolly=Ease(ReturnAt,ReturnAt+90,t);
                var centre=new Vector3(0,b.WalkingFloor(0,0),0);
                eye=centre+new Vector3(3-2*dolly,3.4f,-9+3*dolly);
                aim=centre+Vector3.up*(.7f+.91f*dolly);
                fov=42;
            }
            float mix=Ease(0,46,t)*(1-Ease(ReturnAt+60,ReturnAt+98,t));
            cam.SetPositionAndRotation(Vector3.Lerp(cam.position,eye,mix),
                Quaternion.Slerp(cam.rotation,Quaternion.LookRotation(aim-eye),mix));
            lens.fieldOfView=Lerp(arrivalField,fov,mix);
        }
        void MakeReliquary()
        {
            var baseplate=Model("Reliquary",Vector3.up*b.WalkingFloor(0,0));
            if(baseplate)seal=baseplate.GetComponentInChildren<SkinnedMeshRenderer>();
            jade=new GameObject("Holy Crick • reflected light").AddComponent<Light>();
            jade.transform.SetParent(root,false);
            jade.type=LightType.Point;
            jade.range=8;
            jade.color=new Color(.18f,1,.71f);
        }

        // Render-only reactions after the gait sample. Never feed a cinematic
        // turn, stagger or head tilt into the authoritative movement state.
        internal static void React(BattleActor actor,float t)
        {
            if(t< -960 || t>=80)return;
            float glance=Ease(-956,-895,t)-2*Ease(-894,-820,t)+Ease(-820,-750,t);
            float shock=Ease(-546,-528,t)-Ease(-528,-472,t);
            float brace=Ease(-517,-492,t)-Ease(-492,-449,t);
            float up=Ease(-472,-395,t)-Ease(-64,80,t);
            float side=actor.Position.x<0?-1:1;
            actor.Body.position=actor.Position+new Vector3(side*(.24f*shock-.12f*brace),0,-.26f*shock);
            actor.Body.rotation=Quaternion.Euler(11*shock-15*up,
                side*33*glance+up*(18+16*Sin(t*.019f)),side*(13*shock-8*brace));
        }

        static float ThiefDistance(float time)=>10.3f*Ease(-1050,-749,time)+8.25f*Ease(-695,-611,time)
            +4.8f*Ease(-601,-538,time)+11.2f*Ease(-500,-397,time);
        void Theft(float t)
        {
            float awaken=Ease(-770,-706,t);
            float snatch=Ease(-619,-592,t);
            float rumble=Ease(-546,-533,t)-Ease(-530,-482,t);
            float fade=1-Ease(-417,-356,t);
            Vector3 centre=new Vector3(0,b.WalkingFloor(0,0),0);
            if(seal)
            {
                float aperture=3*Ease(-764,-710,t);
                Morph(seal,"Unseal1",100*Max(0,1-Abs(aperture-1)));
                Morph(seal,"Unseal2",100*Max(0,1-Abs(aperture-2)));
                Morph(seal,"Unseal3",100*Max(0,aperture-2));
                seal.transform.position=centre-Vector3.up*.72f*Ease(-620,-557,t);
            }
            treasure=centre+Vector3.up*(.81f+.92f*awaken+.062f*Sin(t*.102f));
            for(int i=0;i<3;i++)
            {
                float time=t-i*8;
                float side=i==1?1:-1;
                float stalk=Ease(-1050,-749,time);
                float approach=Ease(-695,-611,time);
                float flee=.3f*Ease(-601,-538,time)+.7f*Ease(-500,-397,time);
                float stumble=rumble*Sin((time+546)*.14f);
                float x=side*((1-approach)*8+(i==0?0:2.07f))+.56f*stumble+side*9*(1-stalk);
                float z=(i==0?.32f:1.5f)+16*flee+(1-approach)*2+5*(1-stalk);
                var at=new Vector3(x,b.WalkingFloor(x,z),z);
                float yaw=Lerp(-side*103,0,Ease(-612,-569,time));
                // The carrier glances straight back down the aisle before
                // turning away. Let the flanking guards watch the pendant.
                float glance=Ease(-657,-621,time)-Ease(-615,-578,time);
                if(i==0)yaw+=60*glance;
                float distance=ThiefDistance(time);
                brood.Thief(i,at,yaw,time,distance,distance-ThiefDistance(time-1),Ease(-639,-616,time)-Ease(-609,-579,time),stumble);
                if(i==0)treasure=Vector3.Lerp(treasure,at+Vector3.up*(1.19f+.055f*Sin(distance*3.4f)-.45f*Abs(stumble)),snatch);
            }
            relic.gameObject.SetActive(true);
            relic.SetPositionAndRotation(treasure,Quaternion.Euler(4+34*snatch+12*rumble,
                -19+42*awaken+8*Sin(t*.08f),snatch*(16+7*Sin(t*.32f))+28*rumble*Sin(t*.16f)));
            Shader.SetGlobalFloat("_JadeLight",awaken*fade*(1+.21f*Sin(t*.15f)));
            jade.transform.position=treasure+new Vector3(0,.36f,-.56f);
            jade.intensity=fade*awaken*(6+2*Sin(t*.12f)+5*(1-snatch));
        }

        void Opening(float t,Vector3 orbit,Quaternion bearing)
        {
            var cam=lens.transform;
            lens.nearClipPlane=Lerp(.58f,arrivalNear,Ease(-980,-820,t));
            Shader.SetGlobalVector("_HuntCloud",new Vector4(1,t<SharedBattle.FirstRise?1:0,1,1-Ease(18,96,t)));
            if(t< -350 && jade)Theft(t);
            else if(jade && jade.enabled)
            {
                Shader.SetGlobalFloat("_JadeLight",0);
                jade.enabled=false;
                if(seal)seal.enabled=false;
            }
            if(t< -770)
            {
                float push=Ease(-996,-770,t);
                bool tall=b.Me.Champion=="kaiser";
                var eye=trackedFeet+new Vector3(.82f*push,2.2f+.43f*push,-6.2f+2.1f*push);
                if(tall)eye+=new Vector3(1.25f,1.4f,-2.25f-1.15f*push);
                cam.SetPositionAndRotation(eye,Quaternion.LookRotation(new Vector3(-.04f*push,-.09f+.04f*push-(tall?.084f:0),1)));
                lens.fieldOfView=Lerp(arrivalField,tall?54:47,push);
                return;
            }
            Vector3 from,aim;
            float fov,roll=0;
            if(t< -520)
            {
                float circle=Ease(-770,-604,t);
                float pull=Ease(-628,-520,t);
                from=new Vector3(1.54f-3*circle,2.35f-.7f*circle+1.5f*pull,-4.1f+.62f*circle-1.2f*pull);
                aim=treasure-Vector3.up*(.16f+.46f*Sin(PI*circle)+.38f*pull+.16f*Ease(-690,-634,t)*(1-pull));
                fov=38+13*pull+5*Ease(-690,-634,t)*(1-pull);
            }
            else if(t<SharedBattle.RidgeShot)
            {
                float tilt=Ease(-475,-408,t);
                from=trackedFeet+new Vector3(3.5f-1.1f*tilt,1.36f-.6f*tilt,3.8f);
                aim=trackedFeet+Vector3.up*(1.54f+.97f*tilt);
                fov=41+9*tilt;
            }
            else
            {
                // Clear the hills before the tips cross the skyline. Leave the
                // lens still for the crest and settle into the playable guard.
                float climb=Ease(SharedBattle.RidgeShot+30,SharedBattle.FirstRise-6,t);
                float widen=Ease(SharedBattle.FirstRise-14,SharedBattle.SecondRise+12,t);
                float release=.95f*Ease(37,112,t);
                from=Vector3.Lerp(new Vector3(12,37,97),new Vector3(-33,32,8),widen);
                aim=new Vector3(130,101+73*climb-66*widen,339);
                fov=35-13*climb+25*widen;
                var gaze=Quaternion.LookRotation(aim-from);
                cam.SetPositionAndRotation(Vector3.Lerp(from,orbit,release),Quaternion.Slerp(gaze,bearing,release));
                lens.fieldOfView=Lerp(fov,arrivalField,release);
                return;
            }
            if(FrontPrefs.Shake)
            {
                float tremor=Ease(-546,-534,t)-Ease(-532,-436,t);
                from.y+=.065f*tremor*Sin(t*.72f);
                roll+=1.2f*tremor*Sin(t*.41f);
            }
            cam.SetPositionAndRotation(from,Quaternion.LookRotation(aim-from)*Quaternion.Euler(0,0,roll));
            lens.fieldOfView=fov;
        }
    }
}
