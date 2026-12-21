using UnityEngine;
using UnityEngine.Rendering;

namespace ChudSelect.Frontend
{
    public sealed partial class ArenaGrade
    {
        // Kept for the current play session. No network or quality settings change.
        static readonly string[] Profiles={"Original","Slate court","High summer","Frost","Kiln","Moon garden","Amber basalt"};
        static readonly string[] Roads={"Original","Slate","Wash","Moss","Chalk","Basalt","Brick","Inlay"};
        static readonly string[] Walls={"Original","Wall","Chalk","Basalt","Brick","Moss"};
        static readonly string[] Plants={"Autumn","Muted","Pine","Copper","Frost"};
        static readonly string[] Finishes={"Detailed","Matte","Painted"};
        static readonly string[] Lights={"Original","Soft sky","Amber sun","Blue hour","Midday"};
        static readonly string[] Labels={"Preset","Ground","Masonry","Foliage","Shading","Sunlight","Colour"};
        static readonly string[][] Options={Profiles,Roads,Walls,Plants,Finishes,Lights,null};
        static readonly int[,] Choices={
            {0,0,0,0,0,FirstClear},
            {1,1,1,1,1,FirstClear+1},
            {3,2,2,2,4,FirstClear},
            {4,3,4,1,3,FirstClear+3},
            {6,4,3,1,2,FirstClear+2},
            {5,5,2,2,3,FirstClear+1},
            {5,3,2,0,2,0}
        };
        static readonly int[] selection=InitialSelection();
        static int[] InitialSelection()
        {
            var values=new int[7];
            values[0]=6; // Amber basalt
            for(int i=1;i<values.Length;i++)values[i]=Choices[values[0],i-1];
            return values;
        }
        static readonly int MaterialMode=Shader.PropertyToID("_ArenaFinish");
        static readonly int FloorMap=Shader.PropertyToID("_ArenaRoad");
        static readonly int WallMap=Shader.PropertyToID("_ArenaWall");
        static readonly int VergeMap=Shader.PropertyToID("_ArenaBank");
        static string[] ChoicesFor(int row)=>row==6?Names:Options[row];
        bool comparing,restoreLock;
        int closeFrame=-1;
        public bool PanelOpen {get;private set;}
        string message;
        Light changedSun;
        Color oldSun;
        float oldPower,oldShadow;
        GUIStyle heading,subhead,value,button;
        public static int ProfileCount=>Profiles.Length;
        public bool ControlsBlocked=>PanelOpen || closeFrame==Time.frameCount;

        void BeginAppearance()
        {
            RenderPipelineManager.beginCameraRendering+=LightScene;
            RenderPipelineManager.endCameraRendering+=AfterScene;
            ApplyAppearance();
        }
        void LightScene(ScriptableRenderContext context,Camera cam)
        {
            if(cam!=lens || comparing || selection[5]==0 || !RenderSettings.sun)return;
            RestoreSun();
            changedSun=RenderSettings.sun;
            oldSun=changedSun.color;oldPower=changedSun.intensity;oldShadow=changedSun.shadowStrength;
            Color colour;float energy,shadow;
            switch(selection[5]){
                case 1:colour=new Color(.94f,.97f,1);energy=.81f;shadow=.48f;break;
                case 2:colour=new Color(1,.58f,.31f);energy=1.17f;shadow=.92f;break;
                case 3:colour=new Color(.51f,.74f,1);energy=.66f;shadow=.72f;break;
                default:colour=new Color(1,.96f,.84f);energy=1.3f;shadow=.63f;break;
            }
            changedSun.color=colour;changedSun.intensity=oldPower*energy;changedSun.shadowStrength=shadow;
        }
        void AfterScene(ScriptableRenderContext context,Camera cam){if(cam==lens)RestoreSun();}
        void RestoreSun()
        {
            if(!changedSun)return;
            changedSun.color=oldSun;changedSun.intensity=oldPower;changedSun.shadowStrength=oldShadow;
            changedSun=null;
        }
        void EndAppearance()
        {
            Inspection(false,false,false);
            hunt=null;
            RenderPipelineManager.beginCameraRendering-=LightScene;
            RenderPipelineManager.endCameraRendering-=AfterScene;
            RestoreSun();
            Shader.SetGlobalVector(MaterialMode,Vector4.zero);
            Shader.SetGlobalTexture(FloorMap,null);Shader.SetGlobalTexture(WallMap,null);Shader.SetGlobalTexture(VergeMap,null);
        }
        static Texture2D Map(string id)=>Resources.Load<Texture2D>("ArenaFinishes/"+id);
        void ApplyAppearance()
        {
            var mode=comparing?Vector4.zero:new Vector4(selection[1],selection[2],selection[3],selection[4]);
            if(mode.x>0){Shader.SetGlobalTexture(FloorMap,Map(Roads[selection[1]]));Shader.SetGlobalTexture(VergeMap,Map("Bank"));}
            if(mode.y>0)Shader.SetGlobalTexture(WallMap,Map(Walls[selection[2]]));
            Shader.SetGlobalVector(MaterialMode,mode);
            SelectLook(comparing?FirstClear:selection[6]);
        }
        public void SetPreset(int id)
        {
            selection[0]=Mathf.Clamp(id,0,Profiles.Length-1);
            for(int i=1;i<selection.Length;i++)selection[i]=Choices[selection[0],i-1];
            ApplyAppearance();
            message="F2    /    "+Profiles[selection[0]];
            notice=Time.unscaledTime+1.45f;
        }
        public void ChangeRow(int row,int direction)
        {
            int count=ChoicesFor(row).Length;
            int id=(selection[row]+direction+count)%count;
            if(row==0){SetPreset(id);return;}
            selection[row]=id;
            ApplyAppearance();
        }
        public void Compare(bool held)
        {
            if(comparing==held)return;
            comparing=held;ApplyAppearance();notice=0;
        }
        string ProfileName()
        {
            for(int i=1;i<selection.Length;i++)if(selection[i]!=Choices[selection[0],i-1])return "Custom";
            return Profiles[selection[0]];
        }
        public void Panel(bool open)
        {
            if(open==PanelOpen)return;
            PanelOpen=open;
            if(open){restoreLock=Cursor.lockState==CursorLockMode.Locked;return;}
            closeFrame=Time.frameCount;
        }
        internal void ReadAppearance(bool available)
        {
            bool allowed=available && Application.isFocused;
            if(!available)Panel(false);
            Compare(allowed && Input.GetKey(KeyCode.F4));
            if(!allowed)return;
            InspectionKeys();
            if(Input.GetKeyDown(KeyCode.F1))Panel(!PanelOpen);
            if(!comparing && Input.GetKeyDown(KeyCode.F2))ChangeRow(0,1);
            if(!comparing && Input.GetKeyDown(KeyCode.F7))CycleLook();
            if(!ControlsBlocked && restoreLock){
                Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;restoreLock=false;
            }
        }
        void DrawAppearance()
        {
            float scale=Mathf.Min(Screen.height/680f,Screen.width/1120f);
            var last=GUI.matrix;var old=GUI.color;var depth=GUI.depth;
            GUI.depth=-30;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            GUI.color=Color.white;
            if(heading==null){
                heading=new GUIStyle(GUI.skin.label){fontSize=21,fontStyle=FontStyle.Bold};
                subhead=new GUIStyle(GUI.skin.label){fontSize=13};
                value=new GUIStyle(subhead){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
                button=new GUIStyle(value){fontSize=18};
            }
            Color gold=new Color(1,.81f,.48f),ivory=new Color(.94f,.97f,.91f);
            heading.normal.textColor=value.normal.textColor=ivory;
            subhead.normal.textColor=button.normal.textColor=gold;
            void Fill(float x,float y,float w,float h,Color c){
                GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
            }
            bool Key(float x,float y,float w,string label){
                var r=new Rect(x,y,w,29);
                bool hover=r.Contains(Event.current.mousePosition);
                Fill(x,y,w,29,hover?new Color(.24f,.39f,.36f):new Color(.12f,.22f,.22f));
                return GUI.Button(r,label,button);
            }
            if(PanelOpen){
                Fill(18,64,313,hunt==null?421:543,new Color(.022f,.057f,.062f,.99f));
                Fill(18,64,313,2,gold);
                GUI.Label(new Rect(34,76,236,32),"Arena appearance",heading);
                if(Key(279,77,34,"×"))Panel(false);
                GUI.Label(new Rect(34,109,282,23),"F1   Close     /     F2   Next preset",subhead);
                bool wasEnabled=GUI.enabled;GUI.enabled=!comparing;
                for(int row=0;row<Labels.Length;row++){
                    float y=143+37*row;
                    GUI.Label(new Rect(34,y+4,80,25),Labels[row],subhead);
                    if(Key(112,y,29,"‹"))ChangeRow(row,-1);
                    GUI.Label(new Rect(141,y,142,29),row==0?ProfileName():ChoicesFor(row)[selection[row]],value);
                    if(Key(283,y,29,"›"))ChangeRow(row,1);
                }
                if(Key(34,410,92,"Reset"))SetPreset(0);
                GUI.enabled=wasEnabled;
                GUI.Label(new Rect(137,411,178,28),comparing?"Showing original":"Hold F4 to compare",subhead);
                if(hunt==null)GUI.Label(new Rect(34,450,285,23),"Local only   /   Match continues",subhead);
                else
                {
                    Fill(34,453,278,1,gold);
                    GUI.Label(new Rect(34,460,280,22),"SOLO HUNT    /    "+(hunt.HuntPaused?"Paused":"Live"),subhead);
                    if(Key(34,488,133,hunt.HuntPaused?"P   Resume":"P   Pause"))
                        Inspection(!hunt.HuntPaused,hunt.GodMode,hunt.Flying);
                    if(Key(176,488,136,hunt.GodMode?"H   God on":"H   God off"))
                        Inspection(hunt.HuntPaused,!hunt.GodMode,hunt.Flying);
                    if(Key(34,525,278,hunt.Flying?"V   Return to hunter":"V   Fly camera"))
                        Inspection(hunt.HuntPaused,hunt.GodMode,!hunt.Flying);
                    GUI.Label(new Rect(34,564,280,33),"Flight protects your hunter automatically.",subhead);
                }
            }else if(Inspecting && !comparing && notice<=Time.unscaledTime){
                float width=hunt.Flying?655:222;
                float x=(Screen.width/scale-width)*.5f;
                Fill(x,98,width,28,new Color(.02f,.06f,.06f,.91f));
                GUI.Label(new Rect(x,98,width,28),InspectionLabel(),value);
            }else{
                float x=Screen.width/scale*.5f-149;
                Fill(x,96,298,32,new Color(.02f,.06f,.06f,.94f));
                GUI.Label(new Rect(x,96,298,32),comparing?"F4    /    Original":message,value);
            }
            GUI.matrix=last;GUI.color=old;GUI.depth=depth;
        }
    }
}

