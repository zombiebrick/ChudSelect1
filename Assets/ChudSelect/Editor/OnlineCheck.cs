using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Services.Authentication;
using Unity.Services.Core;
using ChudSelect.Frontend;

namespace ChudSelect.Editor
{
    [InitializeOnLoad]
    static class OnlineCheck
    {
        const string Key="Front.Online", Report="Library/Front.online.result";
        static PartySession host,guest;
        static FrontDoor menu;
        static SharedBattle battle;
        static int step,frame;
        static float since;
        static bool active;
        static OnlineCheck()
        {
            EditorApplication.delayCall+=()=>{
                if(!File.Exists("Library/Front.online")||EditorApplication.isPlayingOrWillChangePlaymode)return;
                File.Delete("Library/Front.online"); Run();
            };
            EditorApplication.playModeStateChanged+=s=>{
                if(!SessionState.GetBool(Key,false)) return;
                if(s==PlayModeStateChange.EnteredPlayMode) Start();
                if(s==PlayModeStateChange.ExitingPlayMode)
                {
                    active=false;
                    EditorApplication.update-=Tick;
                    battle?.Dispose();battle=null;
                    guest?.Dispose();guest=null;
                    SessionState.EraseBool(Key);

                }
            };
        }
        [MenuItem("Chud Select/Test private Relay online")]
        static void Run()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.name!="RatTraining"||scene.isDirty||EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.WriteAllText(Report,"Starting");
            SessionState.SetBool(Key,true);

            EditorApplication.isPlaying=true;
        }
        static async void Start()
        {
            active=true;
            try
            {
                await UnityServices.InitializeAsync(new InitializationOptions().SetProfile("fronttesthost"));
                if(!active)return;
                if(AuthenticationService.Instance.Profile!="fronttesthost")
                    throw new InvalidOperationException("A different profile is active.");
                frame=step=0;since=Time.realtimeSinceStartup;
                EditorApplication.update+=Tick;
            }
            catch(Exception e) { Stop("FAIL initializing "+e.GetType().Name+" "+e.GetBaseException().Message.Split('\n')[0]); }
        }
        static void Stop(string reason)
        {
            if(!active)return;
            File.AppendAllText(Report,"\n"+reason);
            active=false;EditorApplication.update-=Tick;
            EditorApplication.isPlaying=false;
        }
        static void Next(string mark)
        {
            File.AppendAllText(Report,"\n"+mark);step++;since=Time.realtimeSinceStartup;
        }
        static void Tick()
        {
            if(!active||!EditorApplication.isPlaying||frame==Time.frameCount)return;
            frame=Time.frameCount;
            try
            {
                if(Time.realtimeSinceStartup-since>48){Stop("FAIL timeout at "+step);return;}
                if(!menu)menu=UnityEngine.Object.FindObjectOfType<FrontDoor>();
                if(!menu||!menu.Loaded)return;
                guest?.Tick(Time.unscaledDeltaTime);
                if(host!=null && host.Error!=""){Stop("FAIL host "+host.Error);return;}
                if(guest!=null && guest.Error!=""){Stop("FAIL client "+guest.Error);return;}
                switch(step)
                {
                    case 0:
                        if(!PartySession.RelayAvailable)throw new InvalidOperationException();
                        menu.Host(false);
                        host=menu.Session;
                        Next("Host requested");break;
                    case 1:
                        if(!host.ViaRelay)throw new InvalidOperationException("Relay session replaced");
                        if(!host.Connected)return;
                        AuthenticationService.Instance.SignOut();
                        AuthenticationService.Instance.SwitchProfile("fronttestguest");
                        guest=new PartySession();
                        guest.JoinRelay("Arthur",host.Code);
                        Next("Private allocation established");break;
                    case 2:
                        if(!guest.Connected||!guest.ViaRelay||host.Members.Count!=2)return;
                        guest.Rename("Knight");guest.Pick("kaiser");guest.Say("Testing the link");guest.Ready(true);
                        Next("Second identity joined");break;
                    case 3:
                        if(host.Members[1].Name!="Knight"||host.Chat.Count!=1||!host.Members[1].Ready||host.Members[1].Champion!="kaiser")return;
                        host.Ready(true);Next("Chat and ready received");break;
                    case 4:
                        if(host.Phase!=PartyPhase.Loading||guest.Phase!=PartyPhase.Loading)return;
                        Next("Guests entered loading together");break;
                    case 5:
                        if(guest.Phase!=PartyPhase.Playing||!menu.InGame)return;
                        battle=new SharedBattle(guest);Next("Both entered after rename");break;
                    case 6:
                        var me=battle.Me;
                        bool near=me.Z<-3.9f;
                        battle.Step(Mathf.Min(.06f,Time.unscaledDeltaTime),0,near?0:-1,180,near,false,false,near&&me.Cd[1]<=0?1:0);
                        var target=battle.Players.Find(m=>m.Id==host.Me.Id);
                        if(!near||me.Cd[1]<=0||target.Hp>=target.MaxHp||me.Cast<2)return;
                        ScreenCapture.CaptureScreenshot("Docs/Previews/Front/RelayCombat.png");
                        Next("Guest moved, attacked and cast Q. Host HP replicated "+target.Hp+"/"+target.MaxHp);break;
                    case 7:
                        if(Time.realtimeSinceStartup-since<.65f)return;
                        battle.Dispose();battle=null;
                        guest.ReturnToLobby();Next("Returning together");break;
                    case 8:
                        if(guest.Phase!=PartyPhase.Lobby||menu.InGame)return;
                        host.Leave();Stop("PASS online Relay");break;
                }
            }
            catch(Exception e){ Stop("FAIL step "+step+" "+e.GetType().Name+" "+e.Message); }
        }
    }
}




