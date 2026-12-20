using UnityEngine;
using static UnityEngine.Mathf;
namespace ChudSelect.Frontend
{
    public sealed partial class FrontDoor
    {
        static readonly string[] onlineModes={"Spar in teams with unlimited respawns.",AramGoal,"Defeat the guardian together before the party falls.","Fight together to bring down the titan Chuddle."};
        void Modal()
        {
            Fill(0,0,w,h,A(Color.black,.64f));
            float height=panel=="friends"||panel=="profile"?402:panel=="settings"?600:550;
            float x=cx-318,y=(h-height)/2+18*Exp(-panelAge*16);
            string back=match!=null && panel!="pause"?"pause":"";
            Fill(x,y,636,height,ink);Border(x,y,636,height,line);
            Border(x+6,y+6,624,height-12,A(line,.5f));Trim(x+82,y+86,472);
            if(!NeedName && Button(x+574,y+21,40,40,"×",false,24)) { Open(back);return; }
            string title=panel=="friends"?"Play with friends":panel=="settings"?"Settings":panel=="controls"?"Controls":
                panel=="profile"?"Choose a display name":panel=="pause"?"Game menu":panel=="mode"?"Game mode":
                panel=="cancel"?"Return to lobby?":panel=="leave"?"Leave party?":"Quit game?";
            Text(x+68,y+15,500,62,title,34,ivory,0,true);
            x+=46;y+=111;
            switch(panel)
            {
                case "profile":
                    Text(x,y+2,544,35,"Your name appears in the party and above your champion.",17,dim,0,false,false);
                    draftName=InputBox("name",x,y+63,544,draftName,16,"Display name");
                    Text(x,y+107,544,40,"1–16 characters   •   saved on this device",15,gold);
                    if((Button(x,y+177,544,64,"Continue",true,23)||SubmitField("name")) && ValidName()) { Remember();Open(""); }
                    break;
                case "friends":
                    if(Button(x,y+7,544,70,"Host lobby",true,24)) { Host(false);return; }
                    Trim(x+92,y+110,360);
                    Text(x,y+131,544,32,"J O I N   W I T H   A   C O D E",14,gold);
                    code=InputBox("invite",x,y+184,326,code,12,"Paste join code");
                    if(Button(x+340,y+174,204,62,"Join",false,21)||SubmitField("invite")) Join();
                    break;
                case "pause":
                    if(Button(x,y+8,544,67,"Resume",true,22))Open("");
                    if(Button(x,y+93,544,62,"Settings",false,20))Open("settings");
                    if(Button(x,y+171,544,62,"Controls",false,20))Open("controls");
                    if(Button(x,y+249,544,62,"Return to lobby",false,20))Open("cancel");
                    Text(x,y+340,544,38,solo?"Esc   /   Resume":"Online play continues while the menu is open.",15,dim);
                    break;
                case "mode":
                    for(int i=0;i<modes.Length;i++)
                    {
                        float yy=y+i*98;
                        if(Button(x,yy,544,55,titles[i],i==Mode,21))
                        { party.SetMode(modes[i]);Open("");return; }
                        Text(x,yy+54,544,35,party.Members.Count>1?onlineModes[i]:descriptions[i],16,dim,0,false,false);
                    }

                    break;
                case "settings":
                    Text(x,y,205,40,"Display name",18,ivory,-1,false,false);
                    draftName=InputBox("settingsName",x+248,y,296,draftName,16);
                    y+=55;
                    FrontPrefs.Sensitivity=Slider(x,y,"Look sensitivity",FrontPrefs.Sensitivity,.25f,2.5f);
                    FrontPrefs.Volume=Slider(x,y+58,"Master volume",FrontPrefs.Volume,0,1);
                    Toggle(x,y+118,"Camera shake",ref FrontPrefs.Shake);
                    Toggle(x,y+169,"Mute sound",ref FrontPrefs.Quiet);
                    Toggle(x,y+220,"Limit frame rate to 60",ref FrontPrefs.Lite);
                    Toggle(x,y+271,"Frame statistics    /    F3",ref FrontPrefs.Stats);
                    if(GUI.changed) Apply();
                    if(Button(x,y+331,544,54,"Save settings",true,19) && ValidName())
                    { Remember();Apply();if(!review) FrontPrefs.Save();Open(back); }
                    break;
                case "controls":
                    string[] keys={"W A S D","MOUSE   /   RMB","SHIFT    /    CTRL","SPACE","LMB   /   F","Q   E   C   R","M    /    T","ESC"};
                    string[] actions={"Move","Look around   /   capture cursor","Sprint   /   crouch","Jump or erupt from Sewer Dive","Basic attack   /   hold to guard","Champion abilities","Daniel’s dummy patrol   /   reset","Open game menu"};
                    for(int i=0;i<keys.Length;i++)
                    {
                        Text(x,y+47*i,200,46,keys[i],16,gold,-1);
                        Text(x+202,y+47*i,342,46,actions[i],17,ivory,-1,false,false);
                        Fill(x,y+47*i+46,544,1,A(line,.5f));
                    }
                    break;
                default:
                    Text(x,y+108,544,65,panel=="cancel"?"Return everyone to the lobby?":panel=="quit"?"Close Chud Select?":
                        party.IsHost&&!solo?"Leaving closes this room for everyone.":"Return to the title screen?",20,ivory);
                    if(Button(x,y+284,264,57,"Stay")) Open(back);
                    if(Button(x+280,y+284,264,57,"Confirm",true))
                    {
                        if(panel=="cancel") party.ReturnToLobby();
                        else if(panel=="quit")
                        {
#if UNITY_EDITOR
                            UnityEditor.EditorApplication.isPlaying=false;
#else
                            Application.Quit();
#endif
                        }
                        else party.Leave();
                        Open("");
                    }
                    break;
            }
        }
        static bool SubmitField(string name)
        {
            var e=Event.current;
            if(e.type!=EventType.KeyDown || (e.keyCode!=KeyCode.Return && e.keyCode!=KeyCode.KeypadEnter) ||
                GUI.GetNameOfFocusedControl()!=name)return false;
            e.Use();
            return true;
        }
        bool ValidName()
        {
            if(PartySession.ValidName(draftName.Trim()))return true;
            error="Choose a name using letters, digits, spaces, dashes or underscores.";
            return false;
        }
        float Slider(float x,float y,string name,float value,float lo,float hi)
        {
            Text(x,y,240,36,name,18,ivory,-1,false,false);
            Text(x+465,y,77,36,value.ToString("0.00"),16,gold,1);
            return GUI.HorizontalSlider(new Rect(x+251,y+11,217,22),value,lo,hi);
        }
        void Toggle(float x,float y,string name,ref bool value)
        {
            Text(x,y,415,38,name,18,ivory,-1,false,false);
            if(Button(x+435,y,109,38,value?"ON":"OFF",value)) { value=!value;Apply(); }
        }
    }
}
