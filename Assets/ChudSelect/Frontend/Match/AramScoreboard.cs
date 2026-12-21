using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    public sealed partial class FrontDoor
    {
        internal Texture2D ScorePortrait(string champion)=>faces[Hero(champion)];
        internal static string ScoreHero(string champion)=>names[Hero(champion)];
    }

    public sealed partial class OnlineArena
    {
        public bool ReviewScoreboard;
        bool scoreVisible,scoreCursor;
        CursorLockMode scoreLock;
        FrontDoor scoreGallery;
        GUIStyle scoreLabel;
        static readonly int[] ScoreRelics={9,7,8,15,5,27,33,31,29,14,26,20,22,1,24};
        static readonly Color[] ScoreRarity={
            new Color32(191,205,205,255),new Color32(126,190,255,255),new Color32(206,152,255,255),
            new Color32(88,232,160,255),Gold,new Color32(255,134,156,255)};
        static readonly Color ScoreMute=new Color32(172,195,193,255),ScoreBlack=new Color32(6,16,22,255);
        string scoreTitle,scoreInfo;
        Color scoreTone;

        void SetScoreboard(bool visible,bool restore)
        {
            if(visible==scoreVisible)return;
            scoreVisible=visible;
            if(visible)
            {
                if(!scoreGallery)scoreGallery=FindObjectOfType<FrontDoor>();
                scoreLock=Cursor.lockState;
                scoreCursor=Cursor.visible;
                Cursor.lockState=CursorLockMode.None;
                Cursor.visible=true;
            }
            else if(restore)
            {
                Cursor.lockState=scoreLock;
                Cursor.visible=scoreCursor;
            }
        }

        void ScoreText(float x,float y,float width,string value,Color color,int size=14,bool left=false)
        {
            scoreLabel.normal.textColor=color;
            scoreLabel.alignment=left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            scoreLabel.fontSize=size;
            GUI.Label(new Rect(x,y,width,23),value,scoreLabel);
        }

        void ScoreHint(Rect rect,string title,string info,Color tint)
        {
            if(!rect.Contains(Event.current.mousePosition))return;
            scoreTitle=title;
            scoreInfo=info;
            scoreTone=tint;
        }

        void ScoreRow(BattlePlayer p,float y,Color team)
        {
            bool self=p==battle.Me,alive=p.Hp>0;
            var build=p.Build;
            Box(545,y,1058,62,Color.Lerp(ScoreBlack,team,self?.154f:.046f));
            Box(18,y,4,62,self?Gold:team);
            if(build==null)
            {
                // Targets and bosses have neither champion portraits nor equipment.
                Jewel(51,y+31,31,team);
                ScoreText(87,y+6,154,p.Name,Parchment,16,true);
                ScoreText(87,y+28,154,p.Champion=="dummy"?"Training target":"Boss",ScoreMute,13,true);
                ScoreText(245,y+19,76,p.Kills+" / "+p.Deaths,Parchment,16);
                ScoreText(321,y+19,88,FloorToInt(p.Damage).ToString("N0"),Parchment,15);
                if(battle.Practice)
                {
                    PracticeRow(p,y);
                    return;
                }
                Box(776,y+29,550,9,ScoreBlack);
                float remaining=546*Clamp01(p.Hp/HealthScale(p));
                if(remaining>0)Box(503+remaining/2,y+31,remaining,5,team);
                ShieldSegment(p,503,y+31,546,5);
                ScoreText(501,y+6,550,CeilToInt(p.Hp)+" / "+CeilToInt(p.MaxHp)+" HP",Parchment,12);
                if(p.Stun>0 || p.RootTicks>0)ScoreText(501,y+37,550,ControlState(p),Gold,12);
                return;
            }
            var portrait=scoreGallery?scoreGallery.ScorePortrait(p.Champion):null;
            Box(51,y+7,48,48,self?Gold:Brass);
            Box(51,y+8,46,46,Ink);
            if(portrait)
            {
                GUI.color=alive?Color.white:Color.gray;
                GUI.DrawTexture(new Rect(28,y+8,46,46),portrait,ScaleMode.ScaleAndCrop);
                GUI.color=Color.white;
            }
            else ScoreText(27,y+19,48,FrontDoor.ScoreHero(p.Champion).Substring(0,1),Gold,21);
            RatHud.Stamp(5,55,y+36,26,26,ScoreBlack);
            RatHud.Stamp(6,55,y+36,26,26,Gold);
            ScoreText(55,y+37,26,p.Level.ToString(),Gold,12);
            string hero=FrontDoor.ScoreHero(p.Champion);
            ScoreText(87,y+6,154,p.Name,self?Gold:Parchment,16,true);
            ScoreText(87,y+27,155,alive?hero:p.TabDown>0?"Pickle Tab":battle.Titan?hero+"   DOWN":hero+"   "+CeilToInt(p.Respawn)+"s",alive?ScoreMute:Enemy,13,true);
            Box(161,y+51,148,4,ScoreBlack);
            float hp=148*Clamp01(p.Hp/HealthScale(p));
            if(hp>0)Box(87+hp/2,y+51,hp,4,team);
            ShieldSegment(p,87,y+51,148,4);
            string mana=p.Champion=="zombiebrick"?"     "+p.Bricks+"/20 bricks":p.Champion=="kaiser"?"     "+CeilToInt(p.MogPercent)+" MOG":build.MaxMana>0?"     "+FloorToInt(build.Mana)+" / "+build.MaxMana+" MP":"";
            ScoreHint(new Rect(18,y,225,62),hero+"     •     "+p.Name+(p.Bot?"   (bot)":""),
                CeilToInt(p.Hp)+" / "+p.MaxHp+" HP"+mana+(battle.Practice?"":"     •     "+build.Stats),team);
            ScoreText(245,y+19,76,p.Kills+" / "+p.Deaths,Parchment,16);
            ScoreText(321,y+19,88,FloorToInt(p.Damage).ToString("N0"),Parchment,15);
            if(battle.Practice)
            {
                PracticeRow(p,y);
                return;
            }
            ScoreText(410,y+19,76,build.Gold.ToString("N0"),Gold,15);
            ScoreHint(new Rect(245,y,241,62),hero+"     •     "+p.Hits+" hits",
                "Kills and deaths, total damage dealt including objectives, and current unspent gold.",team);
            for(int j=0;j<build.Slots.Length;j++)
            {
                int id=build.Slots[j];
                float x=498+j*39;
                var cell=new Rect(x,y+13,36,36);
                bool hot=cell.Contains(Event.current.mousePosition);
                Box(x+18,y+13,36,36,hot?Parchment:id>0?Brass:new Color(.13f,.21f,.23f));
                Box(x+18,y+14,34,34,ScoreBlack);
                if(id<=0 || id>=AramItems.All.Length)continue;
                var item=AramItems.All[id];
                AramMarket.Icon(new Rect(x+2,y+15,32,32),id);
                ScoreHint(cell,item.Name+"   •   "+item.Price+" gold",item.Description,Gold);
            }
            Box(739,y+8,1,46,Brass);
            for(int i=0;i<AramAugments.Slots;i++)
            {
                var card=p.Augments.Owned(i);
                float x=767+i*47;
                var cell=new Rect(x-23,y,46,62);
                bool hot=cell.Contains(Event.current.mousePosition);
                if(card==null)
                {
                    Jewel(x,y+24,23,Slate);
                    ScoreText(x-23,y+36,46,"Lv "+AramAugments.Unlock(i),ScoreMute,11);
                    continue;
                }
                Color tint=ScoreRarity[System.Array.IndexOf(AramAugments.Tiers,card.Tier)];
                RatHud.Stamp(1,x-21,y+3,42,42,Color.Lerp(ScoreBlack,tint,.35f));
                RatHud.Stamp(2,x-21,y+3,42,42,hot?Color.white:tint);
                AramMarket.Icon(new Rect(x-12,y+12,24,24),ScoreRelics[card.Second]);
                ScoreText(x-23,y+37,46,AramAugments.Relics[card.Second],tint,11);
                ScoreHint(cell,card.Name+"   •   "+card.Tier+(card.Exclusive==null?"":"   •   "+hero+" only"),card.Description,tint);
            }
        }

        void PracticeRow(BattlePlayer p,float y)
        {
            var b=p.Build;
            string state=p.TabDown>0?"Reviving":p.Hp<=0?(battle.Titan?(p.Id==0?"Slain":"Downed"):"Respawning"):ControlState(p);
            if(state=="")state=p.Canopy>0?"Leafburst":p.Burn>0?"Burning":p.Slow>0?"Slowed":p.Shield>0?"Shielded":"Ready";
            ScoreText(410,y+19,76,p.Hits.ToString("N0"),Parchment,15);
            ScoreText(492,y+19,190,CeilToInt(p.Hp)+" / "+CeilToInt(p.MaxHp),Ally,15);
            ScoreText(682,y+19,178,p.Champion=="zombiebrick"?p.Bricks+"/20 bricks":p.Champion=="kaiser"?CeilToInt(p.MogPercent)+" MOG":b!=null && b.MaxMana>0?FloorToInt(b.Mana)+" / "+b.MaxMana:"—",Azure,15);
            ScoreText(860,y+19,211,state,Parchment,14);
        }

        void DrawScoreboard(float w,float h)
        {
            scoreLabel??=new GUIStyle(GUI.skin.label){richText=false,wordWrap=false,fontStyle=FontStyle.Bold,
                clipping=TextClipping.Clip,padding=new RectOffset(),stretchWidth=false};
            int mine=battle.Me.Team;
            float height=201+battle.Players.Count*64;
            Box(w*.5f,0,w,h,new Color(.01f,.018f,.028f,.58f));
            GUI.BeginGroup(new Rect((w-1090)/2,(h-height)/2,1090,height));
            Box(545,0,1090,height,Brass);
            Box(545,2,1086,height-4,ScoreBlack);
            Box(545,5,1078,44,Slate);
            scoreTitle="Hold TAB to inspect the match";
            scoreInfo=battle.Titan?"Catch the tip with F. Attack the gold circle after impact.":battle.Practice?"Hover a champion for details.   Training continues while you inspect.":
                "Hover a champion, item or augment for details.   The battle continues while you inspect.";
            scoreTone=Gold;
            string title=battle.Titan?"TITAN HUNT":battle.Lane?"ARAM":"TRAINING";
            ScoreText(23,16,280,title+"     /     SCOREBOARD",Gold,16,true);
            ScoreText(375,15,124,"ALLIES",Ally,15);
            ScoreText(484,13,48,battle.Scores[mine].ToString(),Parchment,21);
            Jewel(545,26,15,Gold);
            ScoreText(556,13,48,battle.Scores[1-mine].ToString(),Parchment,21);
            ScoreText(594,15,124,"ENEMIES",Enemy,15);
            ScoreText(874,15,195,battle.Winner<0?MatchGoal:battle.Winner==mine?"Victory":"Defeat",Gold);
            float y=54;
            for(int group=0;group<2;group++)
            {
                int team=group==0?mine:1-mine;
                Color tint=group==0?Ally:Enemy;
                Box(545,y,1058,29,Color.Lerp(ScoreBlack,tint,.115f));
                ScoreText(28,y+3,214,(group==0?"ALLIES":"ENEMIES")+(battle.Lane?(team==0?"     /     GROVE":"     /     PARISH"):""),tint,13,true);
                ScoreText(245,y+3,76,"K / D",ScoreMute,12);
                ScoreText(321,y+3,88,"DAMAGE",ScoreMute,12);
                if(battle.Practice)
                {
                    ScoreText(410,y+3,76,"HITS",ScoreMute,12);
                    ScoreText(492,y+3,190,"HEALTH",Gold,12);
                    ScoreText(682,y+3,178,"MANA",Gold,12);
                    ScoreText(860,y+3,211,"STATUS",Gold,12);
                }
                else
                {
                    ScoreText(410,y+3,76,"GOLD",ScoreMute,12);
                    ScoreText(492,y+3,238,"ITEMS",Gold,12);
                    ScoreText(743,y+3,328,"AUGMENTS",Gold,12);
                }
                y+=31;
                foreach(var p in battle.Players)
                    if(p.Team==team){ScoreRow(p,y,tint);y+=64;}
                y+=6;
            }
            Box(545,y,1058,1,Brass);
            ScoreText(22,y+6,1046,scoreTitle,scoreTone,16);
            ScoreText(22,y+30,1046,scoreInfo,Parchment,14);
            GUI.EndGroup();
        }
    }
}
