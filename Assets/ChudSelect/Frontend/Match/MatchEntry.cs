using System;
using UnityEngine;

namespace ChudSelect.Frontend
{
    // Owns runtime changes to the existing training scene for one trip out of the lobby.
    public sealed class MatchEntry : IDisposable
    {
        readonly TrainingPlayer pilot;
        readonly Vector3 spawn, target, scale;
        readonly Quaternion orientation;
        readonly Pose lens;
        readonly float fov;
        readonly GameObject match;
        OnlineArena online;
        bool dummyActive;

        bool disposed;
        internal SharedBattle HuntResult=>online?online.HuntResult:null;
        public MatchEntry(PartySession session,bool retry=false)
        {
            pilot=UnityEngine.Object.FindObjectOfType<TrainingPlayer>();
            if(!pilot) throw new InvalidOperationException("Activate RatTraining before starting the match.");
            spawn=pilot.transform.position;
            orientation=pilot.transform.rotation;
            target=pilot.dummy.position;
            scale=pilot.dummy.localScale;
            lens=new Pose(pilot.view.transform.position,pilot.view.transform.rotation);
            fov=pilot.view.fieldOfView;

            dummyActive=pilot.dummy.gameObject.activeSelf;

            match=new GameObject("Local match");
            
            try
            {
                pilot.enabled=false;
                pilot.GetComponent<CharacterController>().enabled=false;
                pilot.model.gameObject.SetActive(false);
                pilot.dummy.gameObject.SetActive(false);
                online=match.AddComponent<OnlineArena>();
                online.Begin(pilot,session,retry);
            }
            catch { Dispose(); throw; }
        }

        public bool CloseMarket()=>online && online.CloseMarket();

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            if(online)online.Shutdown();
            if(match)
            {
                match.SetActive(false);
                UnityEngine.Object.Destroy(match);
            }
            if(!pilot || !pilot.dummy || !pilot.view || !pilot.model) return;
            var controller=pilot.GetComponent<CharacterController>();
            controller.enabled=false;
            pilot.transform.SetPositionAndRotation(spawn,orientation);
            controller.enabled=true;
            pilot.TargetMaxHp=1670;
            pilot.dummy.gameObject.SetActive(dummyActive);
            pilot.dummy.position=target;
            pilot.dummy.localScale=scale;
            pilot.view.fieldOfView=fov;
            pilot.view.transform.SetPositionAndRotation(lens.position,lens.rotation);
            pilot.model.gameObject.SetActive(true);
            pilot.enabled=true;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }
    }
}
