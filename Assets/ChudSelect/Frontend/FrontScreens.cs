using UnityEngine;
using static UnityEngine.Mathf;
namespace ChudSelect.Frontend
{
    public sealed partial class FrontDoor
    {
        bool pendingFriends;
        void DrawMenu()
        {
            blocked=panel!="";
            bool title=phase==PartyPhase.Offline;
            float mid=h/2;
            if(!loaded || phase==PartyPhase.Loading) { Loading();return; }
            if(phase!=party.Phase) return;
            float center=title?w*.67f:cx, size=Min(h*.97f,w*.6f);
            bool lineup=!title && party.Connected;
            if(!demo)
            {
                if(title)Fill(0,0,w*.23f,h,A(ink,.92f));
                Pic(new Rect(title?w*.23f:0,0,title?w*.30f:w*.35f,h),fade,A(ink,title?.92f:.83f));
                Fill(0,h-65,w,65,A(ink,.79f));
            }
            var r=new Rect(center-size/2,mid-size*.52f,size,size);
            if(lineup) DrawLineup(); else Pic(r,stage.Image,Color.white);
            var e=Event.current;
            if(!blocked && e.type==EventType.MouseDown && new Rect(center-size*.31f,mid-260,size*.62f,385).Contains(e.mousePosition)) dragging=true;
            if(e.type==EventType.MouseUp) dragging=false;
            if(dragging && e.type==EventType.MouseDrag) drag-=e.delta.x*.64f;
            if(demo)
            {
                if(Button(34,h-74,168,46,"BACK TO TITLE")) demo=false;
                Text(cx-300,h-110,600,74,names[featured],40,ivory,0,true);
                return;
            }
            if(title) Title(center);
            else if(phase==PartyPhase.Connecting)
            {
                Fill(0,0,w,h,A(ink,.88f));Text(cx-300,mid-80,600,80,"Connecting…",37,gold,0,true);
                if(Button(cx-90,mid+40,180,46,"CANCEL")) party.Leave();
            }

            else Lobby();
            blocked=false;
            if(panel!="") Modal();
            string note=toastTime>0?toast:error!=""?error:party.Error;
            if(!string.IsNullOrEmpty(note))
            {
                Fill(cx-435,h-54,870,43,ink);
                Text(cx-425,h-54,850,43,note,16,toastTime>0?teal:red);
            }
        }
        void Title(float center)
        {
            float x=w*.073f,y=h/2-320;
            Pic(new Rect(x+161,y-22,88,88),rose,Color.white);
            Fill(x+41,y+22,106,1,line); Fill(x+263,y+22,106,1,line);
            Gem(x+147,y+22,6,gold);Gem(x+263,y+22,6,gold);
            Inscription(x-22,y+53,454,132,"CHUD",113,ivory);
            Inscription(x-22,y+149,454,106,"SELECT",90,gold);
            Trim(x+37,y+256,336);
            Text(x,y+266,410,36,"UNDERWORLD  ASCENSION",17,dim);
            if(Button(x-8,y+325,426,70,"Play with friends",true,28)) Open("friends");
            if(Button(x-8,y+403,426,62,"Solo play",false,25)) { Host(true);party.SetMode("aram"); }
            if(Button(x-8,y+473,426,62,"Training ground",false,25)) Host(true);
            if(Link(x-8,y+552,120,"CONTROLS")) Open("controls");
            if(Link(x+128,y+552,140,"SETTINGS")) Open("settings");
            if(Link(x+296,y+552,120,"SHOWCASE")) { demo=true;demoTime=5; }
            Caption(center,h-156,true);
            Fill(0,h-65,w,1,line);
            if(Link(40,h-51,145,"QUIT GAME")) Open("quit");
            Text(cx-270,h-60,540,54,"Drag to rotate",17,dim);
            if(Link(w-294,h-51,260,nickname+"    /    EDIT NAME")) Open("profile");
        }
        void Caption(float x,float y,bool can)
        {
            Inlay(x-224,y,448,80);
            Text(x-175,y+7,350,22,roles[featured],15,gold);
            Text(x-175,y+25,350,49,names[featured],31,ivory,0,true);
            if(can && Button(x-220,y+13,44,54,"‹",false,29)) Feature(featured-1);
            if(can && Button(x+176,y+13,44,54,"›",false,29)) Feature(featured+1);
        }
        void Messages(float x,float y)
        {
            if(solo) return;
            Fill(x,y,308,187,A(ink,.89f));Border(x,y,308,187,line);
            Text(x+13,y+2,280,33,"PARTY CHAT",14,gold,-1);
            int n=party.Chat.Count;
            for(int i=Max(0,n-4);i<n;i++)
                Text(x+13,y+113-(n-1-i)*25,282,24,party.Chat[i],15,ivory,-1,false,false);
            chat=InputBox("chat",x+9,y+136,226,chat,120,"Message");
            var e=Event.current;
            bool enter=e.type==EventType.KeyDown && e.keyCode==KeyCode.Return && GUI.GetNameOfFocusedControl()=="chat";
            if(Button(x+241,y+136,58,42,"SEND",false,13)||enter)
            {
                if(enter) e.Use();
                if(chat.Trim()!="") party.Say(chat);
                chat="";
            }
        }
        void Lobby()
        {
            bool ready=party.Me.Ready;
            Fill(0,0,w,76,A(ink,.94f));Fill(0,75,w,1,line);
            if(Button(24,12,176,52,"‹   Leave",true,23)) Open("leave");
            Text(223,0,252,76,solo?"Solo":"Party   /   "+party.Members.Count+" of 5",27,ivory,-1,true);
            if(Link(w-310,20,132,"CONTROLS")) Open("controls");
            if(Link(w-158,20,130,"SETTINGS")) Open("settings");
            if(!solo)
            {
                Text(cx-215,8,183,58,review?"PRIVATE":party.Code,22,gold);
                if(Button(cx-22,12,211,51,"Copy join code",false,17)) { GUIUtility.systemCopyBuffer=party.Code;Notify("Invitation copied"); }
            }
            else if(Button(cx-105,12,210,51,"Play with friends"))
            { party.Leave();pendingFriends=true;return; }
            Gallery(ready);
            Messages(26,h-275);
            float x=w-323,y=h-303;
            Inlay(x,y,294,218);
            Text(x+14,y+9,266,31,"GAME MODE",16,gold);
            if(Button(x+10,y+40,274,53,titles[Mode]+(party.IsHost?"   ›":""),false,19,party.IsHost)) Open("mode");
            Text(x+10,y+95,274,35,ready?"Waiting for your party":solo?"Solo session":party.Members.Count==1?"Invite friends to fight together":Mode==0?"Team sparring":Mode==1?"Team battle":"Cooperative hunt",15,dim);
            if(Button(x+10,y+135,274,63,ready?"Unready":solo?"Enter arena":"Ready up",true,25)) party.Ready(!ready);
            Text(cx-430,h-65,860,65,solo?"Drag to rotate     /     Select an ability to preview":"Choose a champion, then ready up with your party.",18,ivory,0,false,false);
        }

        void Loading()
        {
            Fill(0,0,w,h,A(ink,.93f));
            float y=h/2-65;
            float t=Time.unscaledTime;
            float progress=loaded?Clamp01(1-party.Seconds/PartySession.LoadTime):frames/(float)ids.Length;
            Pic(new Rect(cx-235,y-235,470,470),rose,Color.white);
            for(int i=0;i<ids.Length;i++)
            {
                float a=i*PI*2/ids.Length-PI*.5f;
                float size=featured==i?78:62;
                Face(i,cx+Cos(a)*169-size/2,y+Sin(a)*169-size/2,size,featured==i);
            }
            for(int i=0;i<72;i++)
            {
                float a=i*PI/36;
                Gem(cx+Sin(a)*244,y-Cos(a)*244,i%6==0?6:3,i<progress*72?ivory:line);
            }
            Text(cx-390,y+255,780,62,loaded?titles[Mode]:"Chud Select",40,ivory,0,true);
            Text(cx-350,y+320,700,32,loaded?"E N T E R I N G   T H E   A R E N A":"A S S E M B L I N G   T H E   R O S T E R",14,A(gold,.83f+.17f*Sin(t*4)));
        }
    }
}
