using System;
using UnityEngine;

namespace ChudSelect.Frontend
{
    // UI sends catalogue IDs only. Prices, entitlements and consumed parts remain host decisions.
    public sealed partial class AramMarket
    {
        public bool Open {get; private set;}
        public bool Opening {get; private set;}
        public int UiCue {get;private set;}
        bool vows;
        int submittedAt=-1;
        float retryAt;
        int selected,tab,filter,tip;
        bool typing,affordable;
        string query="",tipAction;
        static Font titleFont,bodyFont;
        static readonly string[] Tabs={"Recommended","All items","Item sets"};
        // Filter n>0 shows AramItems.Class n-1.
        static readonly string[] Filters={"All","Basic","Attack","Mage","Tank","Support","Boots"};
        static readonly string[] SetTitles={"Crit carry","Archmage","Juggernaut"};
        static readonly int[][] Sets={
            new[]{58,17,25,22,18,24},new[]{61,28,27,33,30,29},new[]{59,37,38,43,39,45}
        };
        static readonly int[][] Picks={
            new[]{17,25,23},new[]{21,19,24},new[]{26,24,31},new[]{28,27,34},new[]{21,33,43},new[]{27,29,31}
        };
        static int[] Recommended(string id)=>Picks[id=="rat"?0:id=="burger"?1:id=="pickle"?2:id=="crab"?3:id=="zombiebrick"?5:4];
        static string Hero(string id)=>id=="rat"?"Daniel":id=="burger"?"Ben":id=="pickle"?"Sloan":id=="crab"?"Kacper":id=="zombiebrick"?"The Kawaii Brickmancer":"Crickykaiser";
        static string Purpose(AramItem t)=>t.Boots?"Move faster":t.Siege>0?"Break towers":t.Drain>=8?"Lifesteal":t.Auto>=14?"Basic attacks":t.Finish>0?"Finish weak enemies":
            t.Ultimate>0?"Ultimate damage":t.Open>0?"Opening burst":t.Magic>=20?"Raw ability power":t.Spell>0?"Ability damage":
            t.Aid>=20?"Healing and shields":t.Ward>=15?"Armor up":t.Health>0?"Survive fights":"All-round power";
        Texture2D rose;
        readonly byte[] seenSlots=new byte[6];
        bool initialized;
        string trade;
        float messageUntil;
        GUIStyle style;
        // Bright hextech surfaces: sapphire panels, burnished gold trim and an
        // azure accent. Kept light enough that icons and text read at a glance.
        static readonly Color Gold=new Color32(255,214,128,255),Ivory=new Color32(255,248,232,255),
            Teal=new Color32(140,210,255,255),Dim=new Color32(178,192,216,255),Line=new Color32(150,120,70,255),
            Ink=new Color32(20,34,60,255),Blue=new Color32(30,52,88,255),Glow=new Color32(58,92,140,255),
            Warn=new Color32(255,132,118,255),Sky=new Color32(44,82,132,255),Active=new Color32(96,72,26,255);
        static readonly Color Physical=new Color32(240,160,96,255),Arcane=new Color32(150,150,255,255),
            Essence=new Color32(214,130,255,255),Guard=new Color32(150,196,232,255),Swift=new Color32(120,220,226,255),
            Mend=new Color32(130,232,170,255);
        static readonly string[] TierNames={"Basic","Advanced","Legendary","Boots"};

        public void Close() { if(Opening)return; Open=false; typing=false; submittedAt=-1; }

        public void InputTick(SharedBattle battle)
        {
            if(battle.Practice)
            {
                Opening=vows=false;
                Close();
                return;
            }
            if(battle.Winner>=0 || !battle.Ready || battle.Me?.Build==null) { Close(); return; }
            if(battle.Me.Augments.Count==0)
            {
                Opening=Open=true;
                typing=false;
                return;
            }
            if(Opening || submittedAt>=0 && battle.Me.Augments.Count>submittedAt)
            {
                submittedAt=-1;
                Opening=Open=vows=false;
                return;
            }
            if(Time.unscaledTime>=retryAt)submittedAt=-1;
            if(selected==0)selected=Recommended(battle.Me.Champion)[0];
            if(Open && typing && !vows)
            {
                foreach(char c in Input.inputString)
                {
                    if(c=='\b' && query.Length>0)query=query.Substring(0,query.Length-1);
                    else if(c=='\n' || c=='\r')typing=false;
                    else if(!char.IsControl(c) && query.Length<30)query+=c;
                }
                return;
            }
            bool b=Input.GetKeyDown(KeyCode.B),g=Input.GetKeyDown(KeyCode.G);
            if(!b && !g) return;
            if(Open && g!=vows)UiCue++;
            submittedAt=-1;
            Open=!Open || g!=vows;
            vows=g;
        }

        static void Paint(Rect rect,Color tint,Texture image=null)
        {
            if(Event.current.type!=EventType.Repaint)return;
            GUI.color=tint;
            GUI.DrawTexture(rect,image?image:Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        static void Frame(Rect rect,Color edge,Color fill)
        {
            Paint(rect,edge);
            Paint(new Rect(rect.x+1,rect.y+1,rect.width-2,rect.height-2),fill);
        }

        static bool Hover(Rect r)=>r.Contains(Event.current.mousePosition);
        static bool Press(Rect r)
        {
            var e=Event.current;
            if(e.type!=EventType.MouseDown || e.button!=0 || !Hover(r))return false;
            e.Use();
            return true;
        }

        void Label(Rect r,string value,int size,Color tint,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
        {
            if(Event.current.type!=EventType.Repaint)return;
            style.font=size>=18?titleFont:bodyFont;
            style.normal.textColor=tint;
            style.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            style.fontSize=size;
            style.alignment=align;
            GUI.Label(r,value,style);
        }

        bool Button(Rect r,string caption,bool active=false,bool enabled=true)
        {
            active &= enabled;
            bool hot=enabled && Hover(r);
            Frame(r,hot?Ivory:active?Gold:Line,hot?Glow:active?Active:Blue);
            Textures();
            Paint(new Rect(r.x+1,r.y+1,r.width-2,r.height*.55f),new Color(1,1,1,hot?.16f:.08f),fade);
            if(active || hot)Paint(new Rect(r.x+4,r.yMax-4,r.width-8,1),hot?Ivory:Gold);
            var captionBox=r;
            captionBox.y-=1;
            Label(captionBox,caption,15,enabled?active||hot?Ivory:Gold:Dim,true,TextAnchor.MiddleCenter);
            return enabled && Press(r);
        }

        public void Draw(SharedBattle battle,float w,float h)
        {
            if(battle.Practice || battle.Me?.Build==null || !battle.Ready || battle.Winner>=0)return;
            if(style==null)
            {
                if(!titleFont)titleFont=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman","Arial"},32);
                if(!bodyFont)bodyFont=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},20);
                style=new GUIStyle {wordWrap=true,richText=false,clipping=TextClipping.Clip};
                rose=Resources.Load<Texture2D>("Menu/Rose");
                
            }
            var p=battle.Me;
            var saved=GUI.color;
            PickFlourish(w,h);
            if(!Open){GUI.color=saved;return;}
            if(selected==0)selected=Recommended(p.Champion)[0];
            bool pending=p.Augments.Offer(p,p.Level,0)!=null;
            if(Opening || vows && pending)
            {
                DraftScreen(battle,p,w,h);
                GUI.color=saved;
                return;
            }
            Textures();
            Paint(new Rect(0,0,w,h),new Color(.02f,.05f,.1f,.5f));
            var panel=new Rect(Mathf.Round((w-1100)/2),Mathf.Round((h-624)/2),1100,624);
            Paint(new Rect(panel.x-90,panel.y-90,panel.width+180,panel.height+180),new Color(.35f,.6f,1,.22f),soft);
            GUI.BeginGroup(panel);
            Frame(new Rect(0,0,1100,624),Gold,Ink);
            // Sky gradient from the header down, a soft centre bloom and drifting motes.
            Paint(new Rect(1,1,1098,622),new Color(Sky.r,Sky.g,Sky.b,.95f),fade);
            Paint(new Rect(150,40,800,560),new Color(.55f,.75f,1,.12f),soft);
            Motes(new Rect(0,0,1100,624),Gold,.35f);
            Paint(new Rect(5,5,1090,64),new Color(.55f,.4f,.12f,.32f));
            Paint(new Rect(5,5,1090,64),new Color(1,.85f,.5f,.18f),fade);
            RatHud.Stamp(1,13,4,62,62,Blue);
            RatHud.Stamp(2,13,4,62,62,Gold);
            if(vows)AugmentIcon(new Rect(25,16,38,38),p.Augments.Owned(Math.Max(0,p.Augments.Count-1)));
            else Coin(44,35,14);
            Label(new Rect(83,8,350,30),"Crickykaiser's Abbey",23,Ivory,true);
            Label(new Rect(84,37,346,22),Hero(p.Champion)+"    /    Level "+p.Level,14,Dim,true);
            Coin(392,35,10);
            Label(new Rect(405,14,140,43),p.Build.Gold.ToString("N0"),22,Gold,true,TextAnchor.MiddleLeft);
            if(Event.current.type==EventType.MouseDown)typing=false;
            if(Button(new Rect(570,16,178,39),"[B]   Shop",!vows) && vows){UiCue++;vows=false;}
            if(Button(new Rect(756,16,236,39),"[G]   Augments"+(pending?"   •   Choose":""),vows) && !vows){UiCue++;vows=true;}
            if(Button(new Rect(1000,16,78,39),"Close"))Close();
            Rule(20,70,1060);
            Corners(new Rect(4,4,1092,616),Gold,21);
            if(vows)Review(p);
            else Shop(battle,p);
            GUI.EndGroup();
            GUI.color=saved;
        }

        static Texture2D atlas;
        static bool checkedAtlas;
        // Original painted icons from Authoring/AramItems/Icons.py, 8 x 8 cells, item 1 top left.
        public static void Icon(Rect rect,int id)
        {
            if(id<1 || id>=AramItems.All.Length || Event.current.type!=EventType.Repaint)return;
            if(!checkedAtlas)
            {
                atlas=ParishAssets.ItemIcons();
                checkedAtlas=true;
            }
            if(!atlas)return;
            int col=(id-1)%8,row=(id-1)/8;
            var saved=GUI.color;
            GUI.color=Color.white;
            GUI.DrawTextureWithTexCoords(rect,atlas,new Rect(col/8f,1-(row+1)/8f,1/8f,1/8f));
            GUI.color=saved;
        }

        // Slow golden motes rising through a panel.
        void Motes(Rect area,Color tint,float strength)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Textures();
            for(int i=0;i<22;i++)
            {
                float seed=i*12.9898f;
                float fx=Mathf.Repeat(Mathf.Sin(seed)*43758.55f,1);
                float speed=.025f+.03f*Mathf.Repeat(seed*.37f,1);
                float fy=1-Mathf.Repeat(Time.unscaledTime*speed+fx*3.1f,1);
                float x=area.x+fx*area.width+Mathf.Sin(Time.unscaledTime*.7f+i)*12,y=area.y+fy*area.height;
                float size=10+8*Mathf.Repeat(seed*.13f,1);
                float a=strength*Mathf.Sin(fy*Mathf.PI);
                Paint(new Rect(x-size/2,y-size/2,size,size),new Color(tint.r,tint.g,tint.b,a),soft);
            }
        }

        int consumed;
        void MarkParts(AramBuild b,int id)
        {
            int slot=Array.IndexOf(b.Slots,(byte)id);
            if(slot>=0 && (consumed & 1<<slot)==0) {consumed|=1<<slot;return;}
            foreach(int child in AramItems.All[id].Parts)MarkParts(b,child);
        }

        static int Tier(int id)=>AramItems.All[id].Boots?3:AramItems.All[id].Parts.Length==0?0:2;
        static Color TierColor(int id)=>Tier(id)==2?Gold:Tier(id)==1?Arcane:Tier(id)==3?Swift:Dim;
        static Color Accent(AramItem item)
        {
            switch(AramItems.Class(item.Id))
            {
                case 1:return Physical;
                case 2:return Essence;
                case 3:return Guard;
                case 4:return Mend;
                case 5:return Swift;
            }
            if(item.Magic>0)return Arcane;
            if(item.Physical>0 || item.Auto>0)return Physical;
            if(item.Aid>0)return Mend;
            return Guard;
        }

        static string Cost(AramBuild b,int id)
        {
            int price=b.Price(id);
            return b.Owns(id)?"Owned":price<0?"Full":price+" g";
        }

        static void Rule(float x,float y,float width)
        {
            Paint(new Rect(x,y,width,1),Line);
            float mid=x+width/2;
            for(int k=-3;k<=3;k++)
                Paint(new Rect(mid-3+Math.Abs(k),y+k,7-2*Math.Abs(k),1),Gold);
            Paint(new Rect(mid-13,y-1,3,3),Gold);
            Paint(new Rect(mid+10,y-1,3,3),Gold);
        }

        static void Corners(Rect r,Color c,int length)
        {
            if(Event.current.type!=EventType.Repaint)return;
            for(int i=0;i<4;i++)
            {
                float x=i%2==0?r.x:r.xMax-1,y=i<2?r.y:r.yMax-1;
                Paint(new Rect(i%2==0?x:x-length+1,y,length,1),c);
                Paint(new Rect(x,i<2?y:y-length+1,1,length),c);
            }
        }

        void Center(Rect r,string text,int size,Color tint,bool bold=true)=>Label(r,text,size,tint,bold,TextAnchor.MiddleCenter);
        // Every item sits on the same dark velvet tile. The frame metal shows the tier:
        // pewter components, azure upgrades, gold legendaries and cyan boots.
        void Art(Rect r,int id,bool focus=false)
        {
            var accent=Accent(AramItems.All[id]);
            var tier=TierColor(id);
            Textures();
            if(focus)Paint(new Rect(r.x-r.width*.35f,r.y-r.height*.35f,r.width*1.7f,r.height*1.7f),new Color(tier.r,tier.g,tier.b,.45f),soft);
            Paint(new Rect(r.x-1,r.y-1,r.width+2,r.height+2),new Color(0,0,0,.6f));
            Frame(r,focus?Ivory:Color.Lerp(Line,tier,.7f),Ink);
            Paint(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),new Color(accent.r*.42f,accent.g*.42f,accent.b*.5f));
            Paint(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),new Color(accent.r,accent.g,accent.b,.35f),fade);
            Icon(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),id);
            Paint(new Rect(r.x+2,r.y+2,r.width-4,1),new Color(tier.r,tier.g,tier.b,focus?.9f:.5f));
            if(Tier(id)==2)Corners(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),focus?Ivory:Gold,Mathf.Max(5,Mathf.RoundToInt(r.width*.14f)));
            else if(focus)Corners(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),Ivory,8);
        }

        // Stamped gold coin used beside every price.
        static void Coin(float x,float y,float radius)
        {
            Textures();
            Paint(new Rect(x-radius*1.6f,y-radius*1.6f,radius*3.2f,radius*3.2f),new Color(1,.7f,.25f,.35f),soft);
            var saved=GUI.matrix;
            GUIUtility.RotateAroundPivot(45,new Vector2(x,y));
            Paint(new Rect(x-radius*.75f,y-radius*.75f,radius*1.5f,radius*1.5f),new Color32(120,74,20,255));
            Paint(new Rect(x-radius*.62f,y-radius*.62f,radius*1.24f,radius*1.24f),Gold);
            Paint(new Rect(x-radius*.28f,y-radius*.28f,radius*.56f,radius*.56f),new Color32(255,240,190,255));
            GUI.matrix=saved;
        }

        int boughtId;
        float boughtAt=-10;
        // Gold burst over the inventory slot and a rising name after each purchase.
        void PurchaseFlash(AramBuild b)
        {
            float t=Time.unscaledTime-boughtAt;
            if(t>1.2f || boughtId==0)return;
            int slot=Array.IndexOf(b.Slots,(byte)boughtId);
            if(slot<0)return;
            Textures();
            var r=new Rect(22+72*slot,527,64,64);
            float e=Mathf.Clamp01(t/1.2f);
            Paint(new Rect(r.x-40,r.y-40,r.width+80,r.height+80),new Color(1,.78f,.35f,(1-e)*.8f),soft);
            var saved=GUI.matrix;
            GUIUtility.RotateAroundPivot(e*120,r.center);
            Paint(new Rect(r.center.x-70,r.center.y-70,140,140),new Color(1,.85f,.5f,(1-e)*.7f),rays);
            GUI.matrix=saved;
            Center(new Rect(r.x-60,r.y-30-28*e,r.width+120,24),"+ "+AramItems.All[boughtId].Name,14,new Color(Gold.r,Gold.g,Gold.b,1-e*e));
        }

        SharedBattle shopBattle;
        AramBuild.Purchase pinned;
        static string QuickHint(AramBuild.Purchase plan,int id)
        {
            if(plan.Count==0)return "No affordable parts";
            return "Right-click to buy "+(plan.Includes(id)?"item":"best parts")+"   •   "+plan.Cost+" g";
        }
        void Quick(int id,bool pin)
        {
            var e=Event.current;
            if(e.type!=EventType.MouseDown || e.button!=1)return;
            e.Use();
            if(pin)selected=id;
            var p=shopBattle.Me;
            if(SharedBattle.Market(p) && p.Build.QuickPlan(id).Count>0 && shopBattle.Request(4,id))return;
            UiCue--;
            tipSince=Time.unscaledTime-1;
        }
        bool Inspect(Rect r,int id,string action="Click to view recipe",bool inventory=false)
        {
            if(!Hover(r))return false;
            tip=id;tipAction=action;
            if(!inventory)
            {
                var p=shopBattle.Me;
                if(!p.Build.Owns(id))
                {
                    tipAction=SharedBattle.Market(p)?QuickHint(p.Build.QuickPlan(id),id):"Trade at base or while fallen";
                    Quick(id,true);
                }
            }
            return Press(r);
        }

        int previousTip;
        float tipSince;
        void Tooltip(AramBuild build)
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(tip!=previousTip){previousTip=tip;tipSince=Time.unscaledTime;}
            if(tip==0 || Time.unscaledTime-tipSince<.28f)return;
            Vector2 m=Event.current.mousePosition;
            float x=m.x>550?m.x-404:m.x+73,y=Mathf.Clamp(m.y-64,13,442);
            if(tab==0 && m.y>=196 && m.y<470 && m.x<659)
                x=m.x<237?248:m.x<452?463:105;
            var item=AramItems.All[tip];
            Paint(new Rect(x+4,y+5,331,164),new Color(0,0,0,.58f));
            Frame(new Rect(x,y,331,164),Gold,Ink);
            Corners(new Rect(x+4,y+4,323,156),Line,12);
            Art(new Rect(x+14,y+14,52,52),tip);
            Label(new Rect(x+78,y+7,240,43),item.Name,17,Ivory,true);
            Label(new Rect(x+78,y+47,240,21),TierNames[Tier(tip)].ToUpperInvariant()+"   •   "+Cost(build,tip)+"   /   "+item.Price+" g",13,TierColor(tip),true);
            Label(new Rect(x+15,y+69,303,52),item.Description,15,Dim);
            Paint(new Rect(x+14,y+124,303,1),Line);
            Label(new Rect(x+15,y+126,302,32),tipAction,14,Teal,true);
        }

        void Shop(SharedBattle battle,BattlePlayer p)
        {
            shopBattle=battle;
            tip=0;
            ObserveInventory(p.Build);
            var b=p.Build;
            for(int i=0;i<3;i++)
            {
                var r=new Rect(21+132*i,83,128,36);
                if(Button(r,Tabs[i],tab==i)) {if(tab!=i)UiCue++;tab=i;filter=0;query="";affordable=false;}
            }
            Rect search=new Rect(426,83,233,36);
            Frame(search,typing?Teal:Line,Ink);
            Label(new Rect(437,84,183,34),query.Length==0&&!typing?"Search all items":query.Substring(Math.Max(0,query.Length-19))+(typing?"|":""),15,query.Length>0?Ivory:Dim);
            if(query.Length>0 && Button(new Rect(626,86,30,30),"×"))query="";
            if(Press(search)){if(tab!=1)UiCue++;typing=true;tab=1;}
            if(tab==0)PicksPanel(p);
            else if(tab==1)Catalogue(b);
            else BuildSets(b);
            Paint(new Rect(671,83,1,519),Line);
            consumed=0;
            if(!b.Owns(selected))MarkParts(b,selected);
            Details(battle,p);
            Rule(22,484,634);
            Label(new Rect(22,490,155,29),"INVENTORY",14,Gold,true);
            Label(new Rect(150,490,509,29),b.Stats,14,Dim,false,TextAnchor.MiddleRight);
            for(int i=0;i<6;i++)
            {
                int id=b.Slots[i];
                var r=new Rect(22+72*i,527,64,64);
                bool used=(consumed & 1<<i)!=0;
                if(id==0)
                {
                    Frame(r,Line,Ink);Center(r,"+",22,Line);continue;
                }
                Art(r,id,selected==id || Hover(r));
                if(used)Held(r);
                if(Inspect(r,id,"Inspect to sell for "+AramItems.All[id].Price*7/10+" gold",true))selected=id;
            }
            if(Button(new Rect(465,528,193,40),"Undo last trade",false,p.CanUndo && SharedBattle.Market(p)))
                battle.Request(3,0);
            bool recent=Time.unscaledTime<messageUntil;
            Center(new Rect(450,571,214,35),recent?trade:SharedBattle.Market(p)?"Select an item to sell":"Return to base to trade",13,recent?Teal:Dim,false);
            PurchaseFlash(b);
            Tooltip(b);
        }

        void PicksPanel(BattlePlayer p)
        {
            var b=p.Build;
            Label(new Rect(23,129,630,33),"Recommended for "+Hero(p.Champion),21,Ivory,true);
            string focus=p.Champion=="zombiebrick"?"Ability power for damage. Buy armor to survive between recalls.":
                p.Champion=="crab"?"Ability power for attacks and spells. Mana items keep the ink flowing.":
                p.Champion=="kaiser"?"Attack damage for basics and Q. Ability power strengthens C and R.":
                p.Champion=="burger"?"Attack damage for the Tommy gun. Hybrid items help Q, C and burns.":
                p.Champion=="pickle"?"Attack damage for basics. Ability power helps the abilities.":
                "Attack damage for basics, Q and E. Ability power strengthens R.";
            Label(new Rect(23,162,631,25),focus,15,Dim);
            for(int i=0;i<3;i++)
            {
                int id=Recommended(p.Champion)[i];
                var item=AramItems.All[id];
                float x=22+i*215;
                var r=new Rect(x,202,205,263);
                bool active=selected==id;
                Frame(r,active?Gold:Line,active || Hover(r)?Glow:Blue);
                Corners(new Rect(x+4,206,197,255),active?Gold:Line,14);
                if(rose)Paint(new Rect(x+19,207,167,167),new Color(1,1,1,.13f),rose);
                Center(new Rect(x+5,213,195,26),Purpose(item),15,Teal);
                Art(new Rect(x+56,246,93,93),id,active);
                Center(new Rect(x+8,344,189,53),item.Name,18,Ivory);
                Rule(x+18,403,169);
                Center(new Rect(x+6,411,193,38),active?"Viewing recipe":Cost(b,id)+"    •    View",15,Gold);
                if(Inspect(r,id))selected=id;
            }
        }

        bool Match(AramItem t,AramBuild b)
        {
            if(affordable && (b.Price(t.Id)<0 || b.Price(t.Id)>b.Gold))return false;
            if(query.Length>0 && t.Name.IndexOf(query,StringComparison.OrdinalIgnoreCase)<0 &&
                t.Description.IndexOf(query,StringComparison.OrdinalIgnoreCase)<0)return false;
            switch(filter)
            {
                case 0:return true;
                default:return AramItems.Class(t.Id)==filter-1;
            }
        }

        void SmallItem(AramBuild b,int id,float x,float y,float size,int text=13)
        {
            var r=new Rect(x,y,size,size+(text<13?14:20));
            Art(new Rect(x,y,size,size),id,id==selected || Hover(r));
            int cost=b.Price(id);
            if(b.Owns(id))Held(new Rect(x,y,size,size));
            Center(new Rect(x-8,y+size,size+16,text<13?14:20),Cost(b,id),text,b.Owns(id)?Teal:cost>=0 && cost<=b.Gold?Gold:Dim);
            if(Inspect(r,id))selected=id;
        }

        bool Filter(Rect r,string text,bool active)
        {
            bool hot=Hover(r);
            if(hot || active)Paint(r,hot?Glow:Blue);
            if(active)Paint(new Rect(r.x,r.yMax-2,r.width,2),Teal);
            Center(r,text,14,active?Teal:hot?Ivory:Dim,active);
            return Press(r);
        }

        // Acknowledgements follow inventory snapshots, including guest trades and undo.
        void ObserveInventory(AramBuild build)
        {
            int added=0,removed=0,quantity=0;
            for(int i=0;i<seenSlots.Length;i++)
            {
                int before=seenSlots[i],after=build.Slots[i];
                if(before==after)continue;
                seenSlots[i]=(byte)after;
                if(after!=0){added=after;quantity++;}
                if(before!=0)removed=before;
            }
            if(initialized && (added!=0 || removed!=0))
            {
                if(added!=0){boughtId=added;boughtAt=Time.unscaledTime;}
                trade=quantity>1?quantity+" parts added":added!=0?AramItems.All[added].Name+" added":AramItems.All[removed].Name+" removed";
                messageUntil=Time.unscaledTime+1.65f;
            }
            initialized=true;
        }

        static void Held(Rect r)
        {
            float x=r.xMax-13,y=r.y-1;
            Paint(new Rect(x,y,15,15),Teal);
            for(int i=0;i<4;i++)
                Paint(new Rect(x+2+i,y+7+i,2,2),Ink);
            for(int i=0;i<7;i++)
                Paint(new Rect(x+5+i,y+10-i,2,2),Ink);
        }

        void Catalogue(AramBuild b)
        {
            for(int i=0;i<Filters.Length;i++)
                if(Filter(new Rect(21+i*78,130,75,32),Filters[i],filter==i))filter=i;
            if(Filter(new Rect(568,130,91,32),"Affordable",affordable))affordable=!affordable;
            int total=0;
            foreach(var t in AramItems.All)if(t.Id!=0 && Match(t,b))total++;
            // Nine large tiles per row, or a compact twelve-column grid for the full list.
            bool compact=total>36;
            int columns=compact?12:9;
            float stepX=compact?53:71,stepY=compact?51:77,size=compact?36:50;
            int n=0;
            foreach(var t in AramItems.All)
            {
                if(t.Id==0 || !Match(t,b))continue;
                SmallItem(b,t.Id,compact?30+(n%columns)*stepX:31+(n%columns)*stepX,170+(n/columns)*stepY,size,compact?11:13);
                n++;
            }
            if(n==0)
            {
                Center(new Rect(23,235,636,50),"No matching items",21,Dim);
                if(Button(new Rect(242,301,193,39),"Clear filters")) {filter=0;query="";affordable=false;}
            }
        }

        void BuildSets(AramBuild b)
        {
            for(int i=0;i<3;i++)
            {
                float y=141+110*i;
                Frame(new Rect(22,y,636,101),Line,Blue);
                Label(new Rect(35,y+13,160,42),SetTitles[i],19,Gold,true);
                Label(new Rect(35,y+54,155,27),i==0?"Crits and lifesteal":i==1?"Ability power":"Health and armor",14,Dim);
                for(int j=0;j<6;j++)SmallItem(b,Sets[i][j],201+75*j,y+11,56);
            }
        }
        void Branch(float center,float y,float spread)
        {
            Paint(new Rect(center-1,y,2,10),Line);
            Paint(new Rect(center-spread-1,y+9,2*spread+2,2),Line);
            Paint(new Rect(center-spread-1,y+10,2,9),Line);
            Paint(new Rect(center+spread-1,y+10,2,9),Line);
        }

        void Component(SharedBattle battle,AramBuild b,int id,float x,float y,float size)
        {
            var r=new Rect(x-size/2,y,size,size+22);
            bool held=b.Owns(id),here=SharedBattle.Market(battle.Me);
            int cost=b.Price(id);
            bool allowed=here && !held && cost>=0 && cost<=b.Gold;
            Art(new Rect(r.x,y,size,size),id,Hover(r));
            if(pinned.Includes(id))Corners(new Rect(r.x-2,y-2,size+4,size+4),Teal,11);
            if(held)Held(new Rect(r.x,y,size,size));
            Center(new Rect(x-40,y+size,80,21),Cost(b,id),14,held?Teal:allowed?Gold:Dim);
            string hint=held?"Already in inventory":!here?"Trade at base or while fallen":
                cost<0?"Inventory full":!allowed?"Need "+(cost-b.Gold)+" more gold":"Click to buy   •   "+(b.Gold-cost)+" gold left";
            if(Hover(r))
            {
                tip=id;tipAction=hint;
                if(!held && here)
                {
                    var plan=b.QuickPlan(id);
                    if(!allowed && plan.Count>0)tipAction=QuickHint(plan,id);
                    Quick(id,false);
                }
            }
            var e=Event.current;
            if(!allowed && e.type==EventType.MouseDown && (e.button==0 || e.button==1) && r.Contains(e.mousePosition))
            {
                UiCue--;
                tipSince=Time.unscaledTime-1;
            }
            BuyPart(battle,r,id,allowed,e);
        }

        static void BuyPart(SharedBattle battle,Rect r,int id,bool allowed,Event e)
        {
            if(e.type!=EventType.MouseDown || (e.button!=0 && e.button!=1) || !r.Contains(e.mousePosition))return;
            e.Use();
            if(allowed)battle.Request(0,id);
        }

        void Details(SharedBattle battle,BattlePlayer p)
        {
            var b=p.Build;
            var item=AramItems.All[selected];
            bool market=SharedBattle.Market(p),sell=b.Owns(item.Id);
            int price=b.Price(item.Id),refund=item.Price*7/10;
            pinned=market?b.QuickPlan(item.Id):default;
            const float mid=881;
            Frame(new Rect(684,83,394,516),Line,Ink);
            Corners(new Rect(688,87,386,508),Gold,14);
            bool relic=Tier(item.Id)==2;
            if(!relic)
            {
                Label(new Rect(702,95,122,58),"Builds into",17,Gold,true);
                int count=0;
                foreach(var t in AramItems.All)
                    if(Array.IndexOf(t.Parts,item.Id)>=0)count++;
                // One row of large icons, or two rows of smaller ones for popular parts.
                int perRow=count<=5?Math.Max(1,count):(count+1)/2;
                float size=count<=5?46:Mathf.Min(32,250f/perRow-4);
                int n=0;
                foreach(var t in AramItems.All)
                {
                    if(Array.IndexOf(t.Parts,item.Id)<0)continue;
                    float x=808+(n%perRow)*(size+4);
                    float y=count<=5?124-size/2:94+(n/perRow)*(size+4);
                    var r=new Rect(x,y,size,size);
                    Art(r,t.Id,Hover(r));
                    if(Inspect(r,t.Id,"View upgrade"))selected=t.Id;
                    n++;
                }
                Rule(705,165,352);
            }
            else Center(new Rect(698,94,366,25),(sell?"IN INVENTORY":price>=0 && price<item.Price?"RECIPE    /    "+(item.Price-price)+" g credited":"PINNED RECIPE"),14,Gold);
            float y=relic?124:item.Parts.Length==0?225:184;
            if(rose)Paint(new Rect(mid-100,y-44,200,200),new Color(1,1,1,.11f),rose);
            Art(new Rect(mid-33,y,66,66),item.Id,true);
            if(!sell)Inspect(new Rect(mid-33,y,66,87),item.Id);
            Center(new Rect(mid-90,y+67,180,21),Cost(b,item.Id),15,Gold);
            if(item.Parts.Length>0)
            {
                Branch(mid,y+89,93);
                for(int i=0;i<2;i++)
                {
                    int id=item.Parts[i];
                    var part=AramItems.All[id];
                    float cx=mid+(i==0?-93:93);
                    Component(battle,b,id,cx,y+108,50);
                    if(part.Parts.Length==0 || b.Owns(id))continue;
                    Branch(cx,y+180,43);
                    for(int j=0;j<2;j++)Component(battle,b,part.Parts[j],cx+(j==0?-43:43),y+199,44);
                }
            }
            Center(new Rect(694,393,374,23),sell?"In inventory":!market?"Browse now, trade at base or while fallen":
                pinned.Count>0?QuickHint(pinned,item.Id):"Right-click an item to buy its best parts",14,Teal,false);
            Rule(703,425,356);
            Center(new Rect(697,429,368,27),item.Name,20,Ivory);
            Center(new Rect(697,452,368,14),TierNames[Tier(item.Id)].ToUpperInvariant(),11,TierColor(item.Id));
            string[] stats=item.Description.Split(new[]{", "},StringSplitOptions.None);
            int split=(stats.Length+1)/2;
            string line1=string.Join("    •    ",stats,0,split);
            string line2=string.Join("    •    ",stats,split,stats.Length-split);
            Center(new Rect(702,466,358,45),line2.Length==0?line1:line1+"\n"+line2,14,Ivory,false);
            string hint=sell?(b.Gold+refund)+" gold after sale":
                price<0?"Sell an item or use a held part":price>b.Gold?"Need "+(price-b.Gold)+" more gold":
                (consumed!=0?"Uses marked parts   /   ":"")+(b.Gold-price)+" gold left";
            Center(new Rect(701,513,360,23),hint,14,!sell && price>b.Gold?Warn:consumed!=0?Teal:Gold);
            bool parts=pinned.Count>0 && !pinned.Includes(item.Id);
            string caption=!market?"Trade at base or while fallen":sell?"Sell   +"+refund+" g":
                parts?"Buy "+pinned.Count+" marked part"+(pinned.Count==1?"":"s")+"   •   "+pinned.Cost+" g":
                price<0?"Inventory full":(consumed!=0?"Craft   ":"Buy   ")+price+" g";
            var confirm=new Rect(701,541,360,42);
            if(!sell && Hover(confirm))Quick(item.Id,false);
            if(Button(confirm,caption,true,market && (sell || pinned.Count>0)))
            {
                if(sell)battle.Request(1,Array.IndexOf(b.Slots,(byte)item.Id),item.Id);
                else battle.Request(parts?4:0,item.Id);
            }
        }
    }
}
