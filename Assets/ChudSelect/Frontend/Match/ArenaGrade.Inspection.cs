using UnityEngine;

namespace ChudSelect.Frontend
{
    public sealed partial class ArenaGrade
    {
        SharedBattle hunt;
        bool ownsPause,priorAudio,viewSaved;
        float priorScale,flyYaw,flyPitch,playerFov,flyFov;
        Vector3 flyPoint,playerEye,velocity;
        Quaternion playerAngle,flightAngle;

        internal void BindHunt(SharedBattle game)
        {
            if(game.SoloHunt)hunt=game;
        }
        internal bool FlightControl=>hunt!=null && hunt.Flying && !ControlsBlocked &&
            !FrontPrefs.MenuOpen && Application.isFocused;

        public void Inspection(bool paused,bool god,bool fly)
        {
            if(hunt==null)return;
            bool entering=fly && !hunt.Flying;
            hunt.InspectHunt(paused,god,fly);
            if(hunt.HuntPaused && !ownsPause)
            {
                priorScale=Time.timeScale;
                priorAudio=AudioListener.pause;
                Time.timeScale=0;
                AudioListener.pause=true;
                ownsPause=true;
            }
            else if(!hunt.HuntPaused && ownsPause)
            {
                Time.timeScale=priorScale;
                AudioListener.pause=priorAudio;
                ownsPause=false;
            }
            if(entering && hunt.Flying)
            {
                flyPoint=lens.transform.position;
                flightAngle=lens.transform.rotation;
                flyYaw=flightAngle.eulerAngles.y;
                flyPitch=Mathf.DeltaAngle(0,flightAngle.eulerAngles.x);
                flyFov=lens.fieldOfView;
                velocity=Vector3.zero;
                Panel(false);
            }
            if(!hunt.Flying)RestoreHunter();
            notice=0;
        }

        internal void RestoreHunter()
        {
            if(!viewSaved || !lens)return;
            lens.transform.SetPositionAndRotation(playerEye,playerAngle);
            lens.fieldOfView=playerFov;
            viewSaved=false;
        }

        internal void FlyCamera()
        {
            if(hunt==null || !hunt.Flying)return;
            playerEye=lens.transform.position;
            playerAngle=lens.transform.rotation;
            playerFov=lens.fieldOfView;
            viewSaved=true;
            if(FlightControl)
            {
                float dt=Mathf.Min(.06f,Time.unscaledDeltaTime);
                float weight=1-Mathf.Exp(-16*dt);
                flyYaw+=Input.GetAxisRaw("Mouse X")*2*FrontPrefs.Sensitivity;
                flyPitch=Mathf.Clamp(flyPitch-Input.GetAxisRaw("Mouse Y")*2*FrontPrefs.Sensitivity,-89,89);
                flightAngle=Quaternion.Slerp(flightAngle,Quaternion.Euler(flyPitch,flyYaw,0),weight);
                float lift=(Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0);
                var direction=flightAngle*new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"))+Vector3.up*lift;
                float speed=Input.GetKey(KeyCode.LeftShift)?54:Input.GetKey(KeyCode.LeftControl)?2:11;
                velocity=Vector3.Lerp(velocity,Vector3.ClampMagnitude(direction,1)*speed,weight);
                flyPoint+=velocity*dt;
                flyFov=Mathf.Clamp(flyFov-Input.mouseScrollDelta.y*3,22,92);
            }
            else velocity=Vector3.zero;
            lens.transform.SetPositionAndRotation(flyPoint,flightAngle);
            lens.fieldOfView=flyFov;
        }

#if UNITY_EDITOR
        public void PreviewFlight()
        {
            if(hunt==null || !hunt.Flying)return;
            flyPoint+=new Vector3(7,8,2);
            flightAngle=Quaternion.LookRotation(playerEye+playerAngle*Vector3.forward*12-flyPoint);
            flyYaw=flightAngle.eulerAngles.y;
            flyPitch=Mathf.DeltaAngle(0,flightAngle.eulerAngles.x);
        }
#endif
        void InspectionKeys()
        {
            if(hunt==null)return;
            if(Input.GetKeyDown(KeyCode.P))Inspection(!hunt.HuntPaused,hunt.GodMode,hunt.Flying);
            if(Input.GetKeyDown(KeyCode.H))Inspection(hunt.HuntPaused,!hunt.GodMode,hunt.Flying);
            if(Input.GetKeyDown(KeyCode.V))Inspection(hunt.HuntPaused,hunt.GodMode,!hunt.Flying);
        }
        bool Inspecting=>hunt!=null && (hunt.Flying || hunt.GodMode || hunt.HuntPaused);
        string InspectionLabel()
        {
            string state=hunt.HuntPaused?"Paused [P]":"Live";
            if(hunt.GodMode)state+="   God [H]";
            if(hunt.Flying)state+="   Fly [V]   WASD   Q/E height   Shift boost   Ctrl slow   Wheel zoom";
            return state;
        }
    }
}

