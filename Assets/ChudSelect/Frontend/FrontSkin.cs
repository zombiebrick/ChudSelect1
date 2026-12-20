using UnityEngine;
using static UnityEngine.Mathf;
namespace ChudSelect.Frontend
{
    public sealed partial class FrontDoor
    {
        static readonly Color gold=new Color32(235,195,121,255),ivory=new Color32(255,243,214,255),
            dim=new Color32(173,191,202,255),teal=new Color32(99,231,211,255),ink=new Color32(5,12,22,247),
            line=new Color32(153,130,91,193),red=new Color32(255,127,100,255);
        static Color A(Color c,float a) { c.a=a; return c; }
        Font serif,sans,heavy;
        Texture2D fade,metal,rose,seal,slate;
        GUIStyle label,field;
        bool clearFocus,blocked;
        float w,h,cx;
        void Setup()
        {
            rose=Resources.Load<Texture2D>("Menu/Rose");
            seal=Resources.Load<Texture2D>("Menu/Seal");slate=Resources.Load<Texture2D>("Menu/Slate");
            serif=Font.CreateDynamicFontFromOSFont(new[]{"Palatino Linotype","Georgia","Times New Roman","Arial"},48);
            sans=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},22);
            heavy=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI Semibold","Segoe UI","Arial"},28);
            fade=new Texture2D(128,1); metal=new Texture2D(1,128);
            for(int i=0;i<128;i++)
            {
                float u=i/127f;
                fade.SetPixel(i,0,A(Color.white,1-SmoothStep(0,1,u)));
                metal.SetPixel(0,i,Color.Lerp(new Color32(174,114,48,255),new Color32(255,222,152,255),u*.82f+.18f*Floor(u*2)));
            }
            fade.wrapMode=metal.wrapMode=TextureWrapMode.Clamp;
            fade.Apply();metal.Apply();
        }
        void Cleanup()
        {
            Destroy(serif);Destroy(heavy);Destroy(sans);Destroy(fade);Destroy(metal);
        }
        static void Pic(Rect r,Texture texture,Color color)
        {
            if(Event.current.type!=EventType.Repaint || texture==null) return;
            GUI.color=color; GUI.DrawTexture(r,texture); GUI.color=Color.white;
        }
        static void Fill(float x,float y,float width,float height,Color color)=>Pic(new Rect(x,y,width,height),Texture2D.whiteTexture,color);
        static void Border(float x,float y,float width,float height,Color color)
        {
            Fill(x,y,width,1,color);Fill(x,y+height-1,width,1,color);
            Fill(x,y,1,height,color);Fill(x+width-1,y,1,height,color);
        }
        static void Gem(float x,float y,float size,Color color)
        {
            if(Event.current.type!=EventType.Repaint) return;
            var m=GUI.matrix;
            GUI.matrix=m*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,45),Vector3.one);
            x=y=0;
            Fill(x-size/2,y-size/2,size,size,color); GUI.matrix=m;
        }
        static void Trim(float x,float y,float width)
        {
            Fill(x,y,width,1,line);
            Gem(x+width/2,y,10,gold);
            Gem(x+width/2-14,y,4,gold); Gem(x+width/2+14,y,4,gold);
        }
        void Text(float x,float y,float width,float height,string value,int size,Color color,int align=0,bool display=false,bool bold=true)
        {
            if(Event.current.type!=EventType.Repaint) return;
            label.font=display?serif:bold?heavy:sans;
            label.fontSize=size;label.fontStyle=FontStyle.Normal;
            label.alignment=align<0?TextAnchor.MiddleLeft:align>0?TextAnchor.MiddleRight:TextAnchor.MiddleCenter;
            label.normal.textColor=color;
            GUI.Label(new Rect(x,y,width,height),value,label);
        }
        bool Hot(Rect r)=>!blocked && r.Contains(Event.current.mousePosition);
        bool Press(Rect r)
        {
            if(!Hot(r)||Event.current.type!=EventType.MouseDown||Event.current.button!=0) return false;
            Event.current.Use();GUI.FocusControl(null);
            sound.PlayOneShot(click,.75f);
            return true;
        }
        bool Button(float x,float y,float width,float height,string text,bool primary=false,int size=16,bool enabled=true)
        {
            var r=new Rect(x,y,width,height);
            bool focus=enabled && Hot(r);
            if(width>=165 && height>=40 && seal && slate)
            {
                var plate=primary||focus?seal:slate;
                y-=focus?2:0;
                Pic(new Rect(x,y+4,width,height),plate,A(Color.black,.55f));
                Pic(new Rect(x,y,width,height),plate,enabled?Color.white:A(Color.white,.65f));
                if(focus)Fill(x+width*.32f,y+height-3,width*.36f,2,ivory);
                float pad=width*.123f;
                Text(x+pad,y+2,width-pad*2,height,text,size,A(Color.black,.84f),0,true);
                Text(x+pad,y,width-pad*2,height,text,size,!enabled?dim:focus?Color.white:ivory,0,true);
                return enabled && Press(r);
            }
            if(primary && enabled)
            {
                Pic(r,metal,Color.white);
                if(focus) Fill(x,y,width,height,A(ivory,.27f));
                Border(x+3,y+3,width-6,height-6,A(ink,.53f));
            }
            else Fill(x,y,width,height,focus?(Color)new Color32(30,57,67,253):A(ink,.86f));
            Border(x,y,width,height,focus?ivory:enabled?line:A(dim,.2f));
            Text(x+4,y,width-8,height,text,size,!enabled?A(dim,.57f):primary?ink:focus?gold:ivory);
            return enabled && Press(r);
        }
        bool Link(float x,float y,float width,string text)
        {
            var r=new Rect(x,y,width,36);
            Text(x,y,width,36,text,16,Hot(r)?gold:ivory);
            if(Hot(r))Fill(x+12,y+33,width-24,1,gold);
            return Press(r);
        }
        void Inlay(float x,float y,float width,float height)
        {
            Fill(x+3,y+5,width,height,A(Color.black,.32f));
            Fill(x,y,width,height,A(ink,.94f));
            Pic(new Rect(x,y,width,80),metal,new Color(.56f,.43f,.28f,.21f));
            Border(x,y,width,height,line);
            Fill(x+1,y,width-2,2,gold);
            for(int i=0;i<2;i++)
            {
                float left=i==0?x:x+width;
                Gem(left,y+1,7,gold);
                Gem(left,y+1,3,ink);
            }
        }
        void Inscription(float x,float y,float width,float height,string value,int size,Color tone)
        {
            Text(x,y+4,width,height,value,size,A(Color.black,.84f),0,true);
            Text(x,y,width,height,value,size,tone,0,true);
        }
        string InputBox(string name,float x,float y,float width,string value,int length,string hint="")
        {
            if(blocked) { Text(x,y,width,40,value,16,dim,-1);return value; }
            Fill(x,y,width,42,A(ink,.95f));
            Border(x,y,width,42,GUI.GetNameOfFocusedControl()==name?teal:line);
            GUI.SetNextControlName(name);
            var s=GUI.TextField(new Rect(x+9,y+2,width-18,38),value,length,field);
            if(s=="" && GUI.GetNameOfFocusedControl()!=name) Text(x+12,y,width-20,42,hint,16,dim,-1,false,false);
            return s;
        }
        void Face(int i,float x,float y,float size,bool active)
        {
            Fill(x,y,size,size,active?(Color)new Color32(32,91,100,250):ink);
            Pic(new Rect(x,y,size,size),faces[i],Color.white);
            Border(x,y,size,size,active?gold:line);
            if(active) { Border(x-3,y-3,size+6,size+6,line); Gem(x+size*.5f,y+size,8,gold); }
        }
        void HuntEnd(SharedBattle result)
        {
            blocked=false;
            bool victory=result.Winner==result.Me.Team;
            float y=h*.5f;
            int seconds=Max(0,result.HuntTick-112)/60;
            Color accent=victory?gold:new Color32(247,146,115,255);
            Fill(0,0,w,h,A(ink,.55f));
            Fill(0,y-166,w,332,A(ink,.76f));
            Fill(0,y-166,w,1,line);
            Fill(0,y+165,w,1,line);
            Pic(new Rect(cx-51,y-217,102,102),rose,Color.white);
            Text(cx-260,y-109,520,30,"T I T A N   H U N T",17,gold);
            Inscription(cx-405,y-81,810,91,victory?"VICTORY":"DEFEAT",72,accent);
            Trim(cx-186,y+17,372);
            string detail=victory?"Chuddle slain":$"Chuddle survived with {CeilToInt(result.Claw.Hp)} HP";
            Text(cx-355,y+28,710,38,$"{detail}    ·    {seconds/60}:{seconds%60:00}",21,ivory);
            if(party.IsHost)
            {
                if(Button(cx-260,y+82,248,58,victory?"HUNT AGAIN":"RETRY",true,20))result.RetryHunt();
            }
            else Text(cx-305,y+82,315,58,"Waiting for the host to retry",18,dim);
            if(Button(cx+12,y+82,248,58,party.Members.Count>1?"PARTY TO LOBBY":"BACK TO LOBBY",false,18))
                party.ReturnToLobby();
        }
        void OnGUI()
        {
            if(party==null)return;
            if(label==null)
            {
                label=new GUIStyle{clipping=TextClipping.Clip,richText=false};
                field=new GUIStyle(GUI.skin.textField){font=sans,fontSize=17,alignment=TextAnchor.MiddleLeft,richText=false};
                field.normal.background=field.hover.background=field.focused.background=field.active.background=null;
                field.normal.textColor=field.hover.textColor=field.focused.textColor=field.active.textColor=ivory;
            }
            if(clearFocus) { GUI.FocusControl(null);clearFocus=false; }
            var previous=GUI.matrix;
            float scale=Min(Screen.width/1370f,Screen.height/810f);
            w=Screen.width/scale;h=Screen.height/scale;cx=w/2;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            GUI.depth=-500;
            if(match==null) DrawMenu();
            else if(panel=="" && match.HuntResult is SharedBattle result)HuntEnd(result);
            else if(panel!="")
            {
                blocked=false;Modal();
                if(error!="") Text(cx-410,h-90,820,60,error,19,red);
            }
            if(loaded && sceneAge<.48f)Fill(0,0,w,h,A(ink,1-SmoothStep(0,1,sceneAge/.48f)));
            if(FrontPrefs.Stats) Text(w-174,h-31,160,30,RoundToInt(fps)+" FPS    "+(1000/Max(fps,1)).ToString("0.0")+" ms",14,teal,1);
            GUI.matrix=previous;
        }
    }
}
