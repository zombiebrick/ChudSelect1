using UnityEngine;
using ChudSelect.Champions.Broccosloan;

namespace ChudSelect.Frontend
{
    [DefaultExecutionOrder(1100)]
    public sealed class SwordAudition : MonoBehaviour
    {
#if UNITY_EDITOR
        public bool ReviewOpen;
#endif
        public bool Open {get; private set;}
        AudioSource preview;
        SloanMix.Cue selected;
        static readonly string[] groups={"Sword","Impacts","Movement","Vinehook","Canopy","Warden"};
        int group,playing=-1;
        bool environment,cycling;
        float next;
        GUIStyle label,button;
        const float Width=988, Height=616;
        static readonly Color Gold=new Color(1,.82f,.49f),Green=new Color(.56f,.94f,.79f),
            Paper=new Color(.9f,.94f,.92f),Mute=new Color(.65f,.75f,.75f),
            Deep=new Color(.035f,.064f,.074f),Panel=new Color(.069f,.105f,.115f);

        public bool Controls(bool enabledForHero)
        {
#if UNITY_EDITOR
            if(ReviewOpen && Open)return true;
#endif
            if(!enabledForHero || FrontPrefs.MenuOpen || !Application.isFocused)
            {
                if(Open)Close(false);
                return false;
            }
            if(Input.GetKeyDown(KeyCode.F6))
            {
                if(Open)Close(true);else Show();
                return Open;
            }
            if(cycling && Time.unscaledTime>=next)
            {
                if(playing>=9)cycling=false;
                else Play(playing+1);
            }
            return Open;
        }
        public void Show()
        {
            Open=true;
            Cursor.visible=true;
            Cursor.lockState=CursorLockMode.None;
            if(!preview)
            {
                preview=gameObject.AddComponent<AudioSource>();
                preview.playOnAwake=false;
                preview.spatialBlend=0;
                preview.priority=5;
            }
            if(selected==null)ChooseGroup(0,false);
        }
        void OnDisable(){if(Open)Close(false);}
        void Close(bool relock)
        {
            Stop();
            Open=false;
            PlayerPrefs.Save();
            if(relock){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
        }
        void Stop()
        {
            cycling=false;
            playing=-1;
            if(preview)preview.Stop();
        }
        string Group=>environment?"Environment":groups[group];
        void ChooseGroup(int index,bool world)
        {
            Stop();
            group=index;environment=world;selected=null;
            foreach(var cue in SloanMix.All)
                if(cue.group==Group){selected=cue;break;}
        }
        void Play(int sample=-1)
        {
            playing=sample;
            preview.Stop();
            preview.clip=sample<0?selected.Sample():selected.FromBank(sample);
            if(!preview.clip){cycling=false;return;}
            preview.loop=selected.loop && !cycling;
            preview.volume=Mathf.Clamp01(selected.nominal*selected.Gain);
            preview.pitch=selected.Pitch;
            preview.Play();
            next=Time.unscaledTime+preview.clip.length/preview.pitch+.22f;
        }
        static void Fill(float x,float y,float w,float h,Color tint)
        {
            GUI.color=tint;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        void Label(float x,float y,float w,string value,Color color,int size=14,bool bold=false)
        {
            label.fontSize=size;
            label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            label.normal.textColor=color;
            GUI.Label(new Rect(x,y,w,28),value,label);
        }
        bool Button(float x,float y,float w,float h,string text,bool active=false)
        {
            var rect=new Rect(x,y,w,h);
            bool hover=rect.Contains(Event.current.mousePosition);
            Fill(x,y,w,h,active?new Color(.13f,.33f,.29f):hover?new Color(.2f,.26f,.27f):new Color(.106f,.158f,.17f));
            if(active)Fill(x,y,3,h,Green);
            button.normal.textColor=button.hover.textColor=button.active.textColor=active?Green:Paper;
            return GUI.Button(rect,text,button);
        }
        void OnGUI(){if(!FrontPrefs.MenuOpen)Draw();}
        public void Draw()
        {
            if(!Open)return;
            label??=new GUIStyle{alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip};
            button??=new GUIStyle{alignment=TextAnchor.MiddleCenter,fontSize=14,clipping=TextClipping.Clip};
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
            GUI.depth=-10000;
            GUI.matrix=Matrix4x4.identity;
            Fill(0,0,Screen.width,Screen.height,new Color(.008f,.013f,.02f,.72f));
            float scale=Mathf.Min(Screen.width/(Width+30),Screen.height/(Height+30),Mathf.Max(1,Screen.height/850f));
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-Width*scale)/2,(Screen.height-Height*scale)/2,0),
                Quaternion.identity,new Vector3(scale,scale,1));
            Fill(0,0,Width,Height,Deep);
            Fill(0,0,Width,3,Gold);
            Label(24,17,270,"AUDIO   /   F6",Gold,20,true);
            if(Button(291,14,150,36,"Sloan",!environment))ChooseGroup(0,false);
            if(Button(447,14,150,36,"Environment",environment))ChooseGroup(0,true);
            if(Button(841,14,122,36,"F6    Close"))Close(true);
            Fill(20,66,246,502,Panel);Fill(275,66,274,502,Panel);Fill(558,66,410,502,Panel);
            if(environment)
            {
                Label(37,80,205,"WORLD MIX",Gold,14,true);
                Label(37,121,205,"Environment settings",Paper,16,true);
                Label(37,151,215,"Apply across all presets.",Mute);
                Label(37,195,210,"Select a cue to listen.",Mute);
                Label(37,219,215,"Loops play until stopped.",Mute);
                if(selected==null)ChooseGroup(0,true);
            }
            else Maps();
            Cues();
            if(selected!=null)Editor();
            Label(25,577,760,"Presets and trims apply live. Preview a clip, then choose Use clip to save it in this preset.",Mute,13);
            if(Button(828,576,137,28,"Save and close"))Close(true);
            GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;
        }
        void Maps()
        {
            Label(36,79,209,"SLOAN PRESET",Gold,14,true);
            for(int i=0;i<10;i++)
            {
                if(Button(35,119+39*i,216,34,(i+1).ToString("00")+"     "+SwordSounds.Names[i],i==SloanMix.Map))
                {
                    Stop();
                    SloanMix.Select(i);
                    if(selected!=null)Play();
                }
            }
            Label(36,519,218,SloanMix.Descriptions[SloanMix.Map],Green,13);
        }
        void Cues()
        {
            float top=118;
            Label(290,79,225,"INDIVIDUAL CUES",Gold,14,true);
            if(!environment)
            {
                for(int i=0;i<groups.Length;i++)
                    if(Button(290+124*(i%2),115+33*(i/2),119,29,groups[i],group==i))ChooseGroup(i,false);
                top=215;
            }
            foreach(var cue in SloanMix.All)
            {
                if(cue.group!=Group)continue;
                bool swapped=!cue.Environment && cue.Bank!=SloanMix.Map;
                if(Button(290,top,243,29,cue.label+(swapped?"   ◆":""),selected==cue))
                {
                    Stop();selected=cue;Play();
                }
                top+=31;
            }
            if(selected==null)Label(290,top,244,"No cues loaded for this map.",Mute);
        }
        void Editor()
        {
            Label(578,79,205,selected.label,Paper,19,true);
            bool available=selected.Sample();
            if(available && Button(793,80,78,30,"Play")){Stop();Play();}
            if(Button(876,80,73,30,"Stop",preview.isPlaying))Stop();
            if(!available)Label(578,114,365,"Cue unavailable in this match",Gold);
            else Label(578,114,365,playing>=0?"Preview    /    "+SwordSounds.Names[playing]:
                (environment?"Environment":selected.Bank<0?"Shuffle":SwordSounds.Names[selected.Bank])+"    /    "+Group,Mute);
            Label(578,153,102,"Volume",Paper);
            Label(888,153,65,Mathf.RoundToInt(selected.Level*100)+"%",Green);
            float level=GUI.HorizontalSlider(new Rect(667,162,205,20),selected.Level,0,2);
            Label(578,194,102,"Pitch",Paper);
            Label(888,194,67,selected.Tune.ToString("+0.0;-0.0;0")+" st",Green);
            float tune=GUI.HorizontalSlider(new Rect(667,203,205,20),selected.Tune,-8,8);
            if(Button(578,239,120,30,"Reset cue"))
            {
                level=1;tune=0;
                Stop();
                if(!environment)selected.Choose(SloanMix.Map);
            }
            if(Button(705,239,111,30,"Mute",level==0))level=level==0?1:0;
            selected.Set(level,tune);
            if(preview.isPlaying)
            {
                preview.volume=Mathf.Clamp01(selected.nominal*selected.Gain);
                preview.pitch=selected.Pitch;
            }
            Fill(578,285,368,1,Mute);
            if(!environment)Samples();
            else
            {
                Label(578,305,365,"PLAYBACK",Gold,14,true);
                Label(578,342,360,selected.loop?"Looping":"One shot",Paper);
                Label(578,375,360,"Base volume    "+Mathf.RoundToInt(selected.nominal*100)+"%",Mute);
                Label(578,405,360,"Map and trim    "+selected.Gain.ToString("0.00")+"× gain",Mute);
                Label(578,435,360,"Pitch ratio    "+selected.Pitch.ToString("0.00")+"×",Mute);
            }
        }
        void Samples()
        {
            int active=selected.Bank;
            Label(578,294,370,"PREVIEW CLIP    /    In use    "+(active<0?"Shuffle":SwordSounds.Names[active]),Gold,13,true);
            for(int i=0;i<10;i++)
                if(Button(578+i%2*187,330+i/2*35,181,30,(i==playing?"›  ":"")+SwordSounds.Names[i],active==i))
                {
                    Stop();Play(i);
                }
            if(Button(578,516,119,32,cycling?"Stop cycle":"Hear all 10",cycling))
            {
                if(cycling)Stop();else{cycling=true;Play(0);}
            }
            if(Button(702,516,119,32,"Use clip",playing>=0 && playing!=active) && playing>=0 && preview.clip)
            {
                cycling=false;
                selected.Choose(playing);
                PlayerPrefs.Save();
                Play();
            }
            if(Button(826,516,120,32,selected.Blade?"Shuffle":"Use preset",selected.Blade?active<0:active==SloanMix.Map))
            {
                Stop();
                selected.Choose(selected.Blade?-1:SloanMix.Map);
                PlayerPrefs.Save();
                Play();
            }
        }
    }
}
