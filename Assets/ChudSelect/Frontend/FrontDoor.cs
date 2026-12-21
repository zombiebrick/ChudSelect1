using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    [DefaultExecutionOrder(-800)]
    public sealed partial class FrontDoor : MonoBehaviour
    {
        const string ScenePath="Assets/ChudSelect/Scenes/RatTraining.unity";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=ScenePath) return;
#if UNITY_EDITOR
            if(UnityEditor.SessionState.GetBool("Roster.Batch",false)||UnityEditor.SessionState.GetBool("ChudSelect.TestRunning",false)) return;
#endif
            new GameObject("Chud Select • front door").AddComponent<FrontDoor>();
        }

        readonly List<GameObject> world=new List<GameObject>();
        readonly Texture2D[] faces=new Texture2D[ids.Length];
        static readonly string[] ids=new List<string>(PartySession.Heroes).ToArray();
        static readonly string[] names={"Daniel the Rat","Ben Burgerbuns","Sloan the Briarbound","Kacper","Crickykaiser","The Kawaii Brickmancer"};
        static readonly string[] roles={"MELEE ASSASSIN","RAPID-FIRE SKIRMISHER","BRIAR KNIGHT","RANGED MAGE","IRON JUGGERNAUT","TANK / BATTLEMAGE"};
        static readonly string[] modes=new List<string>(PartySession.Modes).ToArray();
        static readonly string[] titles={"Training Ground","ARAM Mayhem","Titan Hunt"};
        const string AramGoal="Push past two towers and destroy the nexus.";
        static readonly string[] descriptions={"Practise your kit against a moving target.",AramGoal,"Hunt a titan solo. Learn its attacks and strike back."};
        internal static int Hero(string id)=>Max(0,System.Array.IndexOf(ids,id));
#if UNITY_EDITOR
        public static void CheckGallery()
        {
            // These indices also select poses, locks, icons and transformed forms.
            if(string.Join(",",ids)!="rat,burger,pickle,crab,kaiser,zombiebrick" ||
               names.Length!=ids.Length || roles.Length!=ids.Length || strips.Length!=ids.Length ||
               abilityNames.Length!=4*ids.Length || tips.Length!=abilityNames.Length)
                throw new System.InvalidOperationException("Review gallery slots and champion order");
            for(int i=0;i<abilityNames.Length;i++)
                if((i!=19)!=( !string.IsNullOrWhiteSpace(abilityNames[i]) && !string.IsNullOrWhiteSpace(tips[i])))
                    throw new System.InvalidOperationException("Check ability slot "+i);
            if(string.Join(",",modes)!="training,aram,titan" || titles.Length!=modes.Length ||
               descriptions.Length!=modes.Length || onlineModes.Length!=modes.Length ||
               descriptions[1]!=onlineModes[1] || !AramGoal.Contains("nexus"))
                throw new System.InvalidOperationException("Review mode order, descriptions and ARAM objective");
        }
#endif
        int Mode=>Max(0,System.Array.IndexOf(modes,party.Mode));
        PartySession party;
        PartyPhase phase;
        HeroStage stage;
        CathedralHall hall;
        SkyIsles islands;
        string draftName;
        float panelAge, sceneAge;
        CursorLockMode priorCursor;
        bool priorVisible;
        int suppressUntil;
        bool restorePointer;
        bool NeedName=>string.IsNullOrEmpty(nickname);
        MatchEntry match;
        AudioListener listener;
        AudioSource sound;
        AudioClip click,confirm,turn;
        int featured,frames,initialVsync,initialRate;
        float oldVolume,drag,toastTime,age,fps;
        string nickname,code="",chat="",panel="",toast="",error="";
        bool defaultBackground;
        bool solo,dragging,review,loaded,demo;
        float demoTime;
        public PartySession Session=>party;
        public bool Loaded=>loaded;
        public bool InGame=>match!=null;
        public string Panel=>panel;
        public void Open(string id)
        {
            if(NeedName && id!="profile") id="profile";
            if(panel=="settings" && !review && id!="settings") { FrontPrefs.Load();Apply(); }
            if(id=="profile"||id=="settings")draftName=nickname;
            if(match!=null && panel=="" && id!="")
            {
                restorePointer=false;priorCursor=Cursor.lockState;priorVisible=Cursor.visible;
                Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
                FrontPrefs.MenuOpen=true;
            }
            else if(match!=null && id=="" && panel!="")
            {
                restorePointer=true;
                suppressUntil=Time.frameCount+1;
            }
            if(loaded && panel!=id && id!="")sound.PlayOneShot(turn,.46f);
            panel=id;panelAge=0;dragging=false;
            error="";
            clearFocus=true;
        }
        // Keep saved IDs and the editor's character review path intact during reworks.
        bool LockedPick(int index)=>!review && ids[index]=="crab";
        public void Feature(int i)
        {
            preview=0;
            sound.PlayOneShot(turn,.58f);
            int direction=i<featured?-1:1;
            featured=(i+ids.Length)%ids.Length;
            if(LockedPick(featured))featured=(featured+ids.Length+direction)%ids.Length;
            if(!demo && !review && ids[featured]=="zombiebrick")
                sound.PlayOneShot(Resources.Load<AudioClip>("ZombieBrick/FX/Chan0"),.8f);
            if(party.Connected) party.Pick(ids[featured]);
            if(!review && !demo) PlayerPrefs.SetString("Front.hero",ids[featured]);
        }
        public void Host(bool local,bool testRoom=false)
        {
            if(NeedName){Open("profile");return;}
            solo=local;
            party.Dispose();
            party=new PartySession(local||review);
            if(local) party.HostSolo(nickname);
#if UNITY_EDITOR
            else if(testRoom && review)party.Host(nickname);
#endif
            else party.HostRelay(nickname);
            Open("");
        }
        void Remember()
        {
            nickname=draftName.Trim();
            if(party.Connected)party.Rename(nickname);
            if(!review){PlayerPrefs.SetInt("Front.named",1);PlayerPrefs.SetString("Front.name",nickname);PlayerPrefs.Save();}
        }
        void Join()
        {
            solo=false;
            party.JoinRelay(nickname,code.Trim().ToUpperInvariant());
            if(party.Phase!=PartyPhase.Offline) Open("");
        }
        void Awake()
        {
#if UNITY_EDITOR
            review=UnityEditor.SessionState.GetBool("Chud.Tools.Worker",false)||UnityEditor.SessionState.GetBool("Aram.Review",false)||UnityEditor.SessionState.GetBool("Front.Review",false)||UnityEditor.SessionState.GetBool("Front.Online",false);
#endif
            foreach(var root in gameObject.scene.GetRootGameObjects())
                if(root!=gameObject && root.activeSelf) world.Add(root);
            initialVsync=QualitySettings.vSyncCount;
            initialRate=Application.targetFrameRate;
            oldVolume=AudioListener.volume;
            defaultBackground=Application.runInBackground;
            FrontPrefs.Load();
            Apply();
            nickname=review?"Daniel":PlayerPrefs.GetString("Front.name","").Trim();
            if(!PartySession.ValidName(nickname))nickname="";
            if(nickname=="Player"&&!PlayerPrefs.HasKey("Front.named"))nickname="";
            FrontPrefs.MenuOpen=false;
            featured=review?0:Hero(PlayerPrefs.GetString("Front.hero","rat"));
            if(LockedPick(featured))featured=0;
            party=new PartySession(review);

            listener=gameObject.AddComponent<AudioListener>();
            sound=gameObject.AddComponent<AudioSource>();
            click=ChapelAudio.Click();confirm=ChapelAudio.Confirm();turn=ChapelAudio.Turn();
            Setup();
            EnterMenu();
        }
        void Apply()
        {
            QualitySettings.vSyncCount=FrontPrefs.Lite?0:initialVsync;
            Application.targetFrameRate=FrontPrefs.Lite?60:initialRate;
            AudioListener.volume=FrontPrefs.Quiet?0:FrontPrefs.Volume;
        }
        void EnterMenu()
        {
            foreach(var g in world) if(g) g.SetActive(false);
            match?.Dispose();match=null;
            listener.enabled=true;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            SwitchScene();
            stage=new HeroStage();
            stage.Show(ids[featured]);
            if(!loaded) StartCoroutine(Portraits());
        }
        IEnumerator Portraits()
        {
            var end=new WaitForEndOfFrame();
            // The podium framing includes a full weapon and dais. Use the same
            // per-hero head framing as the HUD for the small selection icons.
            using(var portrait=new HeroStage(0,true))
            for(int i=0;i<ids.Length;i++)
            {
                portrait.Show(ids[i]);
                for(int j=0;j<5;j++)portrait.Tick(.08f,0);
                yield return end;
                var prev=RenderTexture.active;
                RenderTexture.active=(RenderTexture)portrait.Image;
                int size=portrait.Image.width;
                var face=new Texture2D(size,size,TextureFormat.RGBA32,true);
                face.ReadPixels(new Rect(0,0,size,size),0,0);
                face.Apply(true,true);
                faces[i]=face;
                RenderTexture.active=prev;
                frames++;
            }
            stage.Show(ids[featured]);
            loaded=true;
            sceneAge=0;
            if(NeedName)Open("profile");
        }
        void SwitchScene()
        {
            if(phase==PartyPhase.Lobby || phase==PartyPhase.Loading || phase==PartyPhase.Searching)
            {
                if(islands!=null)return;
                hall?.Dispose();hall=null;
                islands=new SkyIsles();
            }
            else
            {
                if(hall!=null)return;
                islands?.Dispose();islands=null;
                hall=new CathedralHall();
            }
            sceneAge=0;
            if(loaded)sound.PlayOneShot(turn,.83f);
        }
        void CloseStage()
        {
            islands?.Dispose();islands=null;
            ClearGuests();stage?.Dispose();stage=null;
            hall?.Dispose();hall=null;
        }
        int matchRevision;
        void EnterGame(bool retry=false)
        {
            matchRevision=party.Revision;
            CloseStage();
            listener.enabled=false;
            foreach(var g in world) if(g) g.SetActive(true);
            try { match=new MatchEntry(party,retry); }
            catch(System.Exception ex)
            {
                Debug.LogException(ex);
                party.ReturnToLobby();
                EnterMenu();
                Notify("Could not load the arena");
            }
        }
        void Notify(string s) { toast=s;toastTime=2.7f; }
        void Update()
        {
            float dt=Time.unscaledDeltaTime;
            fps=Lerp(fps,1/Max(.001f,dt),.075f);
            if(Input.GetKeyDown(KeyCode.F3)) FrontPrefs.Stats=!FrontPrefs.Stats;
            if(!loaded) return;
            if(party==null)return; // A script reload during Play invalidates live session handles.
            if(panel=="" && Time.frameCount>suppressUntil)
            {
                FrontPrefs.MenuOpen=false;
                if(restorePointer && match!=null)
                {
                    Cursor.lockState=priorCursor;Cursor.visible=priorVisible;
                }
                restorePointer=false;
            }
            panelAge+=dt;sceneAge+=dt;
            party.Tick(dt);
            age+=dt;
            toastTime-=dt;
            if(party.Phase!=phase)
            {
                var prev=phase;
                phase=party.Phase;
                Application.runInBackground=review || defaultBackground || (!solo && phase!=PartyPhase.Offline);
                age=0;Open("");
                if(phase==PartyPhase.Lobby && prev<=PartyPhase.Connecting) party.Pick(ids[featured]);
                if(phase==PartyPhase.Playing) { EnterGame(); }
                else if(match!=null) EnterMenu();
                if(phase==PartyPhase.Offline && solo) { solo=false;party.Dispose();party=new PartySession(review); }
                if(pendingFriends && phase==PartyPhase.Offline) { pendingFriends=false; Open("friends"); }
                if(phase==PartyPhase.Playing)sceneAge=0;
                if(listener.enabled && phase==PartyPhase.Loading) sound.PlayOneShot(confirm);
            }
            // Host and guests see a new revision without leaving Playing.
            else if(match!=null && party.Mode=="titan" && matchRevision!=party.Revision)
            {
                Open("");
                restorePointer=false;
                match.Dispose();match=null;
                EnterGame(true);
                sceneAge=0;
            }
            if(Input.GetKeyDown(KeyCode.Escape))
            {
                if(panel=="" && match!=null && match.CloseMarket())return;
                if(match!=null) Open(panel=="pause"?"":"pause");
                else if(demo) demo=false;
                else if(panel!="") Open("");
                else if(phase==PartyPhase.Searching) party.Ready(false);
                else if(phase==PartyPhase.Connecting) party.Leave();
                else if(phase==PartyPhase.Lobby) Open("leave");
                
            }
            if(match!=null) return;
            if(panel=="" && phase==PartyPhase.Offline)
            {
                if(Input.GetKeyDown(KeyCode.LeftArrow)) Feature(featured-1);
                if(Input.GetKeyDown(KeyCode.RightArrow)) Feature(featured+1);
                if(Input.GetKeyDown(KeyCode.Return)) Open("friends");
            }
            if(demo && (demoTime-=dt)<=0) { Feature(featured+1);demoTime=5; }
            if(party.Me!=null) featured=Hero(party.Me.Champion);
            SwitchScene();
            if(hall!=null){hall.Frame(.67f);hall.Tick(dt);}
            else islands.Tick(dt);
            stage.Show(ids[featured]);
            UpdateGuests(dt);
            stage.Tick(dt,drag+(demo?dt*30:0));drag=0;
        }
        void OnDestroy()
        {
            party?.Dispose();match?.Dispose();CloseStage();
            foreach(var face in faces) if(face) Destroy(face);
            Destroy(click);Destroy(confirm);Destroy(turn);
            FrontPrefs.MenuOpen=false;
            Cleanup();
            QualitySettings.vSyncCount=initialVsync;
            Application.targetFrameRate=initialRate;
            AudioListener.volume=oldVolume;
            Application.runInBackground=defaultBackground;
        }
    }
}

