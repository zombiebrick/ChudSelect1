using System;
using UnityEngine;

namespace ChudSelect.Frontend
{
    // UI sends catalogue IDs only. Prices, entitlements and consumed parts remain host decisions.
    public sealed class AramMarket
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
        static readonly string[] Filters={"All","Physical","Magic","Essence","Defence","Sustain","Mana"};
        static readonly string[] SetTitles={"Siegebreaker","High priest","Front line"};
        static readonly int[][] Sets={
            new[]{25,35,27,28,21,36},new[]{22,23,29,31,32,33},new[]{24,32,27,21,34,33}
        };
        static readonly int[][] Picks={
            new[]{30,21,35},new[]{28,26,36},new[]{27,30,32},new[]{23,22,31},new[]{32,33,29},new[]{22,32,24}
        };
        static int[] Recommended(string id)=>Picks[id=="rat"?0:id=="burger"?1:id=="pickle"?2:id=="crab"?3:id=="zombiebrick"?5:4];
        static string Hero(string id)=>id=="rat"?"Daniel":id=="burger"?"Ben":id=="pickle"?"Sloan":id=="crab"?"Kacper":id=="zombiebrick"?"The Kawaii Brickmancer":"Crickykaiser";
        static string Purpose(AramItem t)=>t.Siege>0?"Break towers":t.Auto>0?"Basic attacks":t.Finish>0?"Finish weak enemies":
            t.Ultimate>0?"Ultimate damage":t.Spell>0?"Ability damage":t.Open>0?"Opening burst":
            t.Aid>=20?"Healing and shields":t.Health>0?"Survive fights":"Drain health";
        Texture2D rose;
        readonly byte[] seenSlots=new byte[6];
        bool initialized;
        string trade;
        float messageUntil;
        GUIStyle style;
        static readonly Color Gold=new Color32(241,199,121,255),Ivory=new Color32(255,244,220,255),
            Teal=new Color32(100,231,207,255),Dim=new Color32(167,188,201,255),Line=new Color32(95,89,76,255),
            Ink=new Color32(6,19,24,255),Blue=new Color32(13,39,45,255),Glow=new Color32(25,72,75,255);
        static readonly Color[] Rarity={Dim,new Color32(126,190,255,255),new Color32(206,152,255,255),
            new Color32(88,232,160,255),Gold,new Color32(255,134,156,255)};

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
            Frame(r,hot?Ivory:active?Gold:Line,hot?Glow:active?(Color)new Color32(17,83,80,255):Blue);
            if(active || hot)Paint(new Rect(r.x+4,r.yMax-4,r.width-8,1),hot?Ivory:Gold);
            var captionBox=r;
            captionBox.y-=1;
            Label(captionBox,caption,15,enabled?active||hot?Ivory:Gold:Dim,true,TextAnchor.MiddleCenter);
            return enabled && Press(r);
        }

        public void Draw(SharedBattle battle,float w,float h)
        {
            if(battle.Practice || !Open || battle.Me?.Build==null || !battle.Ready || battle.Winner>=0)return;
            if(style==null)
            {
                if(!titleFont)titleFont=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman","Arial"},32);
                if(!bodyFont)bodyFont=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},20);
                style=new GUIStyle {wordWrap=true,richText=false,clipping=TextClipping.Clip};
                rose=Resources.Load<Texture2D>("Menu/Rose");
                
            }
            var p=battle.Me;
            if(selected==0)selected=Recommended(p.Champion)[0];
            var saved=GUI.color;
            if(Opening)
            {
                Paint(new Rect(0,0,w,h),new Color(.016f,.034f,.052f));
                RatHud.Stamp(0,0,0,w,h,new Color(.04f,.15f,.17f,.83f));
                if(rose)Paint(new Rect((w-h)/2,0,h,h),new Color(.9f,.74f,.39f,.22f),rose);
            }
            else Paint(new Rect(0,0,w,h),new Color(0,.02f,.05f,.63f));
            var panel=new Rect(Mathf.Round((w-1100)/2),Mathf.Round((h-624)/2),1100,624);
            bool pending=p.Augments.Offer(p,p.Level,0)!=null;
            if(!Opening && vows && pending && !Hover(panel) && Press(new Rect(0,0,w,h)))
            {
                Close();
                GUI.color=saved;
                return;
            }
            GUI.BeginGroup(panel);
            if(Opening || vows && pending)
            {
                ChoiceCards(battle,p);
                GUI.EndGroup();
                GUI.color=saved;
                return;
            }
            Frame(new Rect(0,0,1100,624),Gold,Ink);
            Paint(new Rect(5,5,1090,64),new Color(.07f,.19f,.22f,.51f));
            RatHud.Stamp(1,13,4,62,62,Blue);
            RatHud.Stamp(2,13,4,62,62,Gold);
            Sigil(vows?12:1,44,35,Teal);
            Label(new Rect(83,8,350,30),"Crickykaiser's Abbey",23,Ivory,true);
            Label(new Rect(84,37,346,22),Hero(p.Champion)+"    /    Level "+p.Level,14,Dim,true);
            Label(new Rect(349,14,190,43),p.Build.Gold.ToString("N0")+" gold",17,Gold,true,TextAnchor.MiddleRight);
            if(Event.current.type==EventType.MouseDown)typing=false;
            if(Button(new Rect(570,16,178,39),"[B]   Shop",!vows) && vows){UiCue++;vows=false;}
            if(Button(new Rect(756,16,236,39),"[G]   Augments"+(pending?"   •   Choose":""),vows) && !vows){UiCue++;vows=true;}
            if(Button(new Rect(1000,16,78,39),"Close"))Close();
            Rule(20,70,1060);
            Corners(new Rect(4,4,1092,616),Gold,21);
            if(vows && !pending)Review(p);
            else if(vows)ChoiceCards(battle,p);
            else Shop(battle,p);
            GUI.EndGroup();
            GUI.color=saved;
        }

        static Texture2D atlas;
        static bool checkedAtlas;
        public static void Icon(Rect rect,int id)
        {
            if(id<1 || id>36 || Event.current.type!=EventType.Repaint)return;
            if(!checkedAtlas)
            {
                atlas=ParishAssets.ItemPhotos();
                checkedAtlas=true;
            }
            if(!atlas)return;
            int col=(id-1)%6,row=(id-1)/6;
            var saved=GUI.color;
            GUI.color=Color.white;
            GUI.DrawTextureWithTexCoords(rect,atlas,new Rect((col+.02f)/6,(5-row+.02f)/6,.96f/6,.96f/6));
            GUI.color=saved;
        }

        int consumed;
        void MarkParts(AramBuild b,int id)
        {
            int slot=Array.IndexOf(b.Slots,(byte)id);
            if(slot>=0 && (consumed & 1<<slot)==0) {consumed|=1<<slot;return;}
            foreach(int child in AramItems.All[id].Parts)MarkParts(b,child);
        }

        static int Group(int id)=>id<=8?0:id<=20?1:2;
        static Color Accent(AramItem item)
        {
            if(item.Essence>0)return Rarity[2];
            if(item.Magic+item.Mana>0)return Rarity[1];
            if(item.Physical>0)return Gold;
            return Teal;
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
        void Art(Rect r,int id,bool focus=false)
        {
            var accent=Accent(AramItems.All[id]);
            Frame(r,focus?Gold:Line,focus?Glow:Ink);
            var wash=accent;wash.a=.12f;
            Paint(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),wash);
            Icon(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),id);
            if(focus)Corners(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),Ivory,8);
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
            Label(new Rect(x+78,y+47,240,21),Cost(build,tip)+"   /   "+item.Price+" g total",14,Gold,true);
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
            Tooltip(b);
        }

        void PicksPanel(BattlePlayer p)
        {
            var b=p.Build;
            Label(new Rect(23,129,630,33),"Recommended for "+Hero(p.Champion),21,Ivory,true);
            string focus=p.Champion=="zombiebrick"?"Magic for damage. Buy defence to survive between recalls.":
                p.Champion=="crab"?"Build magic for attacks and spells. Essence also boosts C.":
                p.Champion=="kaiser"?"Physical attacks and Q. Essence strengthens C and R.":
                p.Champion=="burger"?"Physical Tommy gun and heavy rounds. Magic for Q, C and burns.":
                p.Champion=="pickle"?"Physical attacks. Mix physical and essence for abilities.":
                "Physical attacks, Q and E. Essence strengthens R.";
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
                case 1:return t.Physical>0;
                case 2:return t.Magic>0;
                case 3:return t.Essence>0;
                case 4:return t.Ward+t.Health>0;
                case 5:return t.Drain+t.Aid>0;
                case 6:return t.Mana>0;
                default:return true;
            }
        }

        void SmallItem(AramBuild b,int id,float x,float y,float size)
        {
            var r=new Rect(x,y,size,size+20);
            Art(new Rect(x,y,size,size),id,id==selected || Hover(r));
            int cost=b.Price(id);
            if(b.Owns(id))Held(new Rect(x,y,size,size));
            Center(new Rect(x-3,y+size,size+6,20),Cost(b,id),13,b.Owns(id)?Teal:cost>=0 && cost<=b.Gold?Gold:Dim);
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
            int n=0;
            foreach(var t in AramItems.All)
            {
                if(t.Id==0 || !Match(t,b))continue;
                SmallItem(b,t.Id,31+(n%9)*71,172+(n/9)*77,50);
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
                Label(new Rect(35,y+54,155,27),i==0?"Towers and damage":i==1?"Magic and essence":"Health and ward",14,Dim);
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
            bool relic=Group(item.Id)==2;
            if(!relic)
            {
                Label(new Rect(702,95,122,58),"Builds into",17,Gold,true);
                int count=0;
                foreach(var t in AramItems.All)
                    if(Array.IndexOf(t.Parts,item.Id)>=0)count++;
                float x=808,size=Mathf.Min(49,250f/Math.Max(1,count)-4);
                foreach(var t in AramItems.All)
                {
                    if(Array.IndexOf(t.Parts,item.Id)<0)continue;
                    var r=new Rect(x,124-size/2,size,size);
                    Art(r,t.Id,Hover(r));
                    if(Inspect(r,t.Id,"View upgrade"))selected=t.Id;
                    x+=size+4;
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
            Center(new Rect(697,433,368,29),item.Name,20,Ivory);
            string[] stats=item.Description.Split(new[]{", "},StringSplitOptions.None);
            int split=(stats.Length+1)/2;
            string line1=string.Join("    •    ",stats,0,split);
            string line2=string.Join("    •    ",stats,split,stats.Length-split);
            Center(new Rect(702,462,358,47),line2.Length==0?line1:line1+"\n"+line2,14,Dim,false);
            string hint=sell?(b.Gold+refund)+" gold after sale":
                price<0?"Sell an item or use a held part":price>b.Gold?"Need "+(price-b.Gold)+" more gold":
                (consumed!=0?"Uses marked parts   /   ":"")+(b.Gold-price)+" gold left";
            Center(new Rect(701,513,360,23),hint,14,!sell && price>b.Gold?Rarity[5]:consumed!=0?Teal:Gold);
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
        static Color Tint(AramCard card)=>Rarity[Array.IndexOf(AramAugments.Tiers,card.Tier)];

        static readonly string[] art={"rat","burger","crab","kaiser"};
        static readonly Texture2D[] runes=new Texture2D[4];
        static readonly int[] symbols={12,3,15,10,10,13,9,7,5,14,10,0,9,12,14};
        static void Sigil(int effect,float x,float y,Color tint)
        {
            int symbol=symbols[effect],page=symbol/4;
            if(!runes[page])runes[page]=Resources.Load<Texture2D>("Aram/Hud/Glyphs"+art[page]);
            RatHud.Stamp(1,x-19,y-19,38,38,Ink);
            RatHud.Stamp(2,x-19,y-19,38,38,tint);
            if(runes[page])
            {
                GUI.color=Ivory;
                GUI.DrawTextureWithTexCoords(new Rect(x-10,y-10,20,20),runes[page],new Rect(symbol%4*.25f,0,.25f,1));
                GUI.color=Color.white;
            }
        }

        static string Effects(AramCard card)
        {
            string effect=card.Description.Substring(AramAugments.Conditions[card.Trigger].Length+2);
            int end=effect.LastIndexOf(" (",StringComparison.Ordinal);
            return end>0?effect.Substring(0,end):effect;
        }

        // Existing CC0 object photos as devotional emblems. The two small glyphs identify
        // the actual effects, while the central object matches the card name.
        static readonly int[] relicPhotos={9,7,8,15,5,27,33,31,29,14,26,20,22,1,24};

        static string Capitalize(string text)=>text.Length==0?text:char.ToUpperInvariant(text[0])+text.Substring(1);

        static void Crest(Rect r, Color tint, bool hot)
        {
            Paint(new Rect(r.x+3,r.y+8,r.width,r.height),new Color(0,0,0,.46f));
            Frame(r,hot?Ivory:tint,Ink);
            Frame(new Rect(r.x+5,r.y+5,r.width-10,r.height-10),
                Color.Lerp(Ink,tint,hot?.7f:.35f),Ink);
            Corners(new Rect(r.x+5,r.y+5,r.width-10,r.height-10),hot?Ivory:Gold,20);
            // Soft tinted wash behind the emblem. No separate frame around the three choices.
            if(Event.current.type!=EventType.Repaint)return;
            for(int i=0;i<26;i++)
            {
                Color tone=Color.Lerp(hot?Glow:Blue,tint,hot?.22f:.13f);
                tone.a=1-Mathf.SmoothStep(0,1,i/25f);
                Paint(new Rect(r.x+6,r.y+6+i*9,r.width-12,9),tone);
            }
            float cx=r.center.x;
            RatHud.Stamp(1,cx-11,r.y-11,22,22,Ink);
            RatHud.Stamp(2,cx-11,r.y-11,22,22,Gold);
            RatHud.Stamp(1,cx-4,r.y-4,8,8,tint);
        }

        void ChoiceCards(SharedBattle battle,BattlePlayer p)
        {
            var a=p.Augments;
            bool over=false;
            for(int i=0;i<3;i++)
            {
                var card=a.Offer(p,p.Level,i);
                if(card==null)return;
                const float width=308,height=392;
                float x=55+i*341;
                Rect target=new Rect(x,109,width,height+7);
                bool hot=Hover(target);
                over|=hot;
                float y=116-(hot?7:0);
                float cx=x+width*.5f;
                Color tint=Tint(card);
                Crest(new Rect(x,y,width,height),tint,hot);
                string rarity=card.Tier.ToUpperInvariant();
                if(card.Exclusive!=null)rarity+="    •    "+Hero(card.Exclusive).ToUpperInvariant();
                Center(new Rect(x+10,y+15,288,24),rarity,14,tint);
                if(rose)Paint(new Rect(cx-78,y+22,156,156),new Color(1,1,1,hot?.5f:.29f),rose);
                RatHud.Stamp(1,cx-56,y+45,112,112,Ink);
                RatHud.Stamp(2,cx-56,y+45,112,112,hot?Ivory:Gold);
                Icon(new Rect(cx-34,y+67,68,68),relicPhotos[card.Second]);
                Center(new Rect(x+11,y+160,286,51),card.Name,21,Ivory);
                Rule(x+26,y+216,256);

                var condition=AramAugments.Conditions[card.Trigger];
                int exclusive=condition.IndexOf(" only, ",StringComparison.Ordinal);
                if(exclusive>=0)condition=Capitalize(condition.Substring(exclusive+7));
                Center(new Rect(x+9,y+224,290,28),condition,16,Teal);

                // Preserve the conjunction in "cleanse slows and burns".
                string effect=Effects(card);
                int split=card.First==9?effect.LastIndexOf(" and ",StringComparison.Ordinal):
                    effect.IndexOf(" and ",StringComparison.Ordinal);
                if(split<0) Center(new Rect(x+17,y+252,274,84),effect,16,Ivory,false);
                else
                {
                    Sigil(card.First,x+37,y+273,tint);
                    Sigil(card.Second,x+37,y+317,tint);
                    Label(new Rect(x+62,y+251,233,44),Capitalize(effect.Substring(0,split)),16,Ivory);
                    Label(new Rect(x+62,y+295,233,44),Capitalize(effect.Substring(split+5)),16,Ivory);
                }
                Center(new Rect(x+10,y+347,288,26),card.Seconds+"s cooldown",14,Dim,false);
                if(Press(target))
                {
                    if(submittedAt<0 || Time.unscaledTime>=retryAt)
                    {
                        int count=a.Count;
                        if(battle.Request(2,i,card.Id))
                        {
                            // Wait for host confirmation. A retransmit keeps the original
                            // expected card ID check and cannot spend another draft.
                            submittedAt=count;
                            retryAt=Time.unscaledTime+1.4f;
                        }
                    }
                    return;
                }
            }
            if(!Opening && !over && Event.current.type==EventType.MouseDown && Event.current.button==0)
            {
                Event.current.Use();
                Close();
            }
        }

        void Review(BattlePlayer p)
        {
            var a=p.Augments;
            string title=a.Count==AramAugments.Slots?"All seven augments chosen":"Next augment at level "+AramAugments.Unlock(a.Count);
            Label(new Rect(24,82,501,37),title,23,Ivory,true);
            Label(new Rect(540,83,534,36),"Effects trigger on direct hits against champions.",16,Dim,false,TextAnchor.MiddleRight);
            const float top=130;
            var first=a.Owned(0);
            if(first==null)return;
            Frame(new Rect(22,top,1055,49),Tint(first),Ink);
            Icon(new Rect(32,top+6,37,37),relicPhotos[first.Second]);
            Label(new Rect(77,top,248,49),first.Name,16,Tint(first),true);
            Label(new Rect(330,top,630,49),first.Description,14,Ivory);
            Center(new Rect(968,top,100,49),a.Count+" / 7",16,Gold);
            for(int i=0;i<6;i++)
            {
                float x=22+355*(i%3),y=top+56+(i/3)*195;
                var card=a.Owned(i+1);
                Frame(new Rect(x,y,345,180),card==null?Line:Tint(card),Ink);
                if(card==null)
                {
                    float mid=y+90;
                    RatHud.Stamp(2,x+40,mid-15,30,30,Line);
                    RatHud.Stamp(2,x+275,mid-15,30,30,Line);
                    Center(new Rect(x+77,mid-15,191,30),(p.Level>=3*(i+1)?"Available now":"Unlocks at level "+3*(i+1)),15,Dim);
                    continue;
                }
                Icon(new Rect(x+277,y+9,51,51),relicPhotos[card.Second]);
                Label(new Rect(x+12,y+3,263,30),card.Name,17,Tint(card),true);
                Label(new Rect(x+12,y+31,320,26),card.Tier.ToUpperInvariant(),13,Dim,true);
                Label(new Rect(x+12,y+59,320,103),card.Description,16,Ivory);
            }
        }
    }
}
