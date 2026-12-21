using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // Augment draft, review and pick flourish. Immediate-mode GUI only, drawn
    // inside the scaled 1140 x 660 canvas of OnlineArena. Card art comes from
    // Resources/Aram/Augments/Icons (Authoring/AramAugments/Icons.py).
    public sealed partial class AramMarket
    {
        static Texture2D augmentIcons,soft,fade,rays;
        float draftShownAt=-10,flourishAt=-10,hoverSince;
        int draftKey=-1,hovered=-1,pickedSlot=-1;
        AramCard flourish;
        float alpha=1;

        static readonly Color SilverEdge=new Color32(206,222,240,255),SilverDeep=new Color32(64,80,104,255),SilverGlow=new Color32(140,192,255,255);
        static readonly Color GoldEdge=new Color32(250,212,124,255),GoldDeep=new Color32(120,70,18,255),GoldGlow=new Color32(255,168,58,255);
        static readonly Color PrismEdge=new Color32(206,170,255,255),PrismDeep=new Color32(56,26,104,255),PrismGlow=new Color32(150,110,255,255);
        static readonly Color CardInk=new Color32(9,10,18,255),CardPanel=new Color32(17,18,31,255);

        public static Color RarityColor(AugmentRarity r)=>r==AugmentRarity.Prismatic?PrismEdge:r==AugmentRarity.Gold?GoldEdge:SilverEdge;
        static Color RarityDeep(AugmentRarity r)=>r==AugmentRarity.Prismatic?PrismDeep:r==AugmentRarity.Gold?GoldDeep:SilverDeep;
        static Color RarityGlow(AugmentRarity r)=>r==AugmentRarity.Prismatic?PrismGlow:r==AugmentRarity.Gold?GoldGlow:SilverGlow;
        public static Color CategoryColor(AugmentCategory c)=>c switch{
            AugmentCategory.Offense=>new Color32(240,110,88,255),
            AugmentCategory.Arcane=>new Color32(120,176,255,255),
            AugmentCategory.Defense=>new Color32(170,196,224,255),
            AugmentCategory.Sustain=>new Color32(118,214,146,255),
            AugmentCategory.Mobility=>new Color32(112,226,230,255),
            AugmentCategory.Economy=>new Color32(244,204,96,255),
            _=>new Color32(226,128,255,255)};

        // Animated spectrum for prismatic edges. Offset walks the hue around the card.
        static Color Spectrum(float offset)
        {
            float h=Repeat(Time.unscaledTime*.12f+offset,1);
            var c=Color.HSVToRGB(Lerp(.5f,.86f,.5f+.5f*Sin(h*2*PI)),.42f,1);
            return c;
        }
        static Color Edge(AugmentRarity r,float offset)=>r==AugmentRarity.Prismatic?Spectrum(offset):RarityColor(r);

        static void Textures()
        {
            if(soft)return;
            soft=new Texture2D(64,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            fade=new Texture2D(1,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            rays=new Texture2D(128,128,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            var px=new Color32[64*64];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {
                float d=Sqrt((x-31.5f)*(x-31.5f)+(y-31.5f)*(y-31.5f))/32;
                px[y*64+x]=new Color(1,1,1,SmoothStep(1,0,d)*SmoothStep(1,0,d));
            }
            soft.SetPixels32(px);soft.Apply();
            var column=new Color32[64];
            for(int y=0;y<64;y++)column[y]=new Color(1,1,1,y/63f);
            fade.SetPixels32(column);fade.Apply();
            var burst=new Color32[128*128];
            for(int y=0;y<128;y++)for(int x=0;x<128;x++)
            {
                float dx=x-63.5f,dy=y-63.5f,d=Sqrt(dx*dx+dy*dy)/64;
                float a=Atan2(dy,dx);
                float beam=Pow(Abs(Cos(a*8)),14)+.45f*Pow(Abs(Cos(a*8+PI/2)),30);
                burst[y*128+x]=new Color(1,1,1,Clamp01(beam*SmoothStep(1,.15f,d)*SmoothStep(0,.18f,d)));
            }
            rays.SetPixels32(burst);rays.Apply();
            augmentIcons=Resources.Load<Texture2D>("Aram/Augments/Icons");
        }

        // Paint with the current entrance fade.
        void Wash(Rect r,Color tint,Texture image=null)
        {
            tint.a*=alpha;
            Paint(r,tint,image);
        }

        public static void AugmentIcon(Rect r,AramCard card,float opacity=1)
        {
            Textures();
            if(card==null || !augmentIcons || Event.current.type!=EventType.Repaint)return;
            int col=card.Icon%8,row=card.Icon/8;
            var saved=GUI.color;
            GUI.color=new Color(1,1,1,opacity);
            GUI.DrawTextureWithTexCoords(r,augmentIcons,new Rect(col/8f,1-(row+1)/8f,1/8f,1/8f));
            GUI.color=saved;
        }

        // Metal frame: a dark keyline, three bevel steps and an inner hairline.
        void Bevel(Rect r,AugmentRarity rarity,bool hot)
        {
            Color edge=RarityColor(rarity),deep=RarityDeep(rarity);
            Wash(new Rect(r.x-1,r.y-1,r.width+2,r.height+2),new Color(0,0,0,.85f));
            for(int side=0;side<4;side++)
            {
                // Prismatic sides each sample a different point of the moving spectrum.
                Color c=Edge(rarity,side*.25f);
                Color lit=Color.Lerp(c,Color.white,hot?.45f:.15f);
                Rect a=side==0?new Rect(r.x,r.y,r.width,4):side==1?new Rect(r.xMax-4,r.y,4,r.height):
                    side==2?new Rect(r.x,r.yMax-4,r.width,4):new Rect(r.x,r.y,4,r.height);
                Wash(a,Color.Lerp(deep,c,side==0||side==3?.9f:.55f));
                Rect b=side==0?new Rect(r.x+1,r.y+1,r.width-2,1):side==1?new Rect(r.xMax-2,r.y+1,1,r.height-2):
                    side==2?new Rect(r.x+1,r.yMax-2,r.width-2,1):new Rect(r.x+1,r.y+1,1,r.height-2);
                Wash(b,lit);
            }
            Wash(new Rect(r.x+6,r.y+6,r.width-12,1),new Color(edge.r,edge.g,edge.b,.35f));
            Wash(new Rect(r.x+6,r.yMax-7,r.width-12,1),new Color(edge.r,edge.g,edge.b,.35f));
            Wash(new Rect(r.x+6,r.y+6,1,r.height-12),new Color(edge.r,edge.g,edge.b,.25f));
            Wash(new Rect(r.xMax-7,r.y+6,1,r.height-12),new Color(edge.r,edge.g,edge.b,.25f));
            for(int i=0;i<4;i++)Gem(i%2==0?r.x+2:r.xMax-2,i<2?r.y+2:r.yMax-2,rarity==AugmentRarity.Silver?7:9,Edge(rarity,i*.2f),hot);
        }

        void Gem(float x,float y,float size,Color tint,bool hot)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var saved=GUI.matrix;
            GUIUtility.RotateAroundPivot(45,new Vector2(x,y));
            Wash(new Rect(x-size/2-1,y-size/2-1,size+2,size+2),new Color(0,0,0,.9f));
            Wash(new Rect(x-size/2,y-size/2,size,size),Color.Lerp(tint,Color.white,hot?.5f:.2f));
            Wash(new Rect(x-size/4,y-size/4,size/2,size/2),Color.white);
            GUI.matrix=saved;
        }

        void Halo(Rect r,Color tint,float strength)
        {
            tint.a=strength;
            Wash(r,tint,soft);
        }

        // Gold and prismatic cards carry a slow light sweep across the face.
        void Sheen(Rect r,float phase,float strength)
        {
            float t=Repeat(Time.unscaledTime*.35f+phase,2.2f)-.6f;
            if(t<-.2f || t>1.2f)return;
            GUI.BeginGroup(r);
            var saved=GUI.matrix;
            float x=t*r.width;
            GUIUtility.RotateAroundPivot(18,new Vector2(x,r.height/2));
            Wash(new Rect(x-26,-40,52,r.height+80),new Color(1,1,1,strength),soft);
            GUI.matrix=saved;
            GUI.EndGroup();
        }

        // Small spark that circles the frame of prismatic cards.
        void Orbit(Rect r,float phase,Color tint)
        {
            float perimeter=2*(r.width+r.height);
            float d=Repeat(Time.unscaledTime*180+phase*perimeter,perimeter);
            Vector2 at=d<r.width?new Vector2(r.x+d,r.y):d<r.width+r.height?new Vector2(r.xMax,r.y+d-r.width):
                d<2*r.width+r.height?new Vector2(r.xMax-(d-r.width-r.height),r.yMax):new Vector2(r.x,r.yMax-(d-2*r.width-r.height));
            Halo(new Rect(at.x-22,at.y-22,44,44),tint,.9f);
            Wash(new Rect(at.x-2,at.y-2,4,4),Color.white);
        }

        static string RoundTitle(int round)=>round==0?"Opening blessing":"Blessing "+(round+1)+" of "+AramAugments.Slots;

        void AugmentCard(Rect r,AramCard card,bool hot,float lift,bool chosen,float sincePick)
        {
            var rarity=card.Rarity;
            Color edge=RarityColor(rarity),glow=RarityGlow(rarity);
            float pulse=.5f+.5f*Sin(Time.unscaledTime*2.4f+r.x*.01f);
            // Aura behind the card. Prismatic breathes, gold glows warm, silver stays cool and quiet.
            float aura=(rarity==AugmentRarity.Prismatic?.55f+.2f*pulse:rarity==AugmentRarity.Gold?.42f:.22f)+(hot?.25f:0);
            Halo(new Rect(r.x-70,r.y-70,r.width+140,r.height+140),rarity==AugmentRarity.Prismatic?Spectrum(.1f):glow,aura);
            // Drop shadow and body.
            Wash(new Rect(r.x+6,r.y+12,r.width,r.height),new Color(0,0,0,.55f));
            Wash(r,CardInk);
            var deep=RarityDeep(rarity);
            Wash(new Rect(r.x,r.y,r.width,r.height*.62f),new Color(deep.r,deep.g,deep.b,.85f),fade);
            Wash(new Rect(r.x,r.y+r.height*.45f,r.width,r.height*.55f),new Color(CardPanel.r,CardPanel.g,CardPanel.b,.9f));
            float cx=r.center.x;

            // Rarity ribbon.
            Rect ribbon=new Rect(cx-74,r.y-1,148,26);
            Wash(ribbon,new Color(0,0,0,.75f));
            Wash(new Rect(ribbon.x+2,ribbon.yMax-3,ribbon.width-4,2),Edge(rarity,.6f));
            Label(ribbon,card.Tier.ToUpperInvariant(),13,Edge(rarity,.3f)*new Color(1,1,1,alpha),true,TextAnchor.MiddleCenter);

            // Emblem with burst rays.
            float iconSize=126+(hot?8:0);
            Rect icon=new Rect(cx-iconSize/2,r.y+44-lift*.2f,iconSize,iconSize);
            if(rarity!=AugmentRarity.Silver || hot)
            {
                var saved=GUI.matrix;
                GUIUtility.RotateAroundPivot(Time.unscaledTime*(rarity==AugmentRarity.Prismatic?14:6),icon.center);
                Color ray=rarity==AugmentRarity.Prismatic?Spectrum(.4f):glow;
                ray.a=(rarity==AugmentRarity.Prismatic?.75f:.45f)+(hot?.2f:0);
                Wash(new Rect(icon.x-60,icon.y-60,icon.width+120,icon.height+120),ray,rays);
                GUI.matrix=saved;
            }
            Halo(new Rect(icon.x-24,icon.y-24,icon.width+48,icon.height+48),glow,.55f+(hot?.25f:0));
            AugmentIcon(icon,card,alpha);

            // Name, category pill and divider.
            float y=icon.yMax+10;
            Label(new Rect(r.x+14,y,r.width-28,32),card.Name,card.Name.Length>16?21:24,new Color(1,.97f,.9f,alpha),true,TextAnchor.MiddleCenter);
            y+=34;
            string category=card.Category.ToString().ToUpperInvariant();
            if(card.Exclusive!=null)category+="  •  "+Hero(card.Exclusive).ToUpperInvariant()+" ONLY";
            float pill=Max(90,category.Length*8.4f+26);
            var cat=CategoryColor(card.Category);
            Wash(new Rect(cx-pill/2,y,pill,22),new Color(cat.r*.25f,cat.g*.25f,cat.b*.25f,.95f));
            Wash(new Rect(cx-pill/2,y,3,22),cat);
            Wash(new Rect(cx+pill/2-3,y,3,22),cat);
            Label(new Rect(cx-pill/2,y,pill,22),category,11,cat*new Color(1,1,1,alpha),true,TextAnchor.MiddleCenter);
            y+=30;
            Ornament(r.x+28,y,r.width-56,Edge(rarity,.5f));
            y+=9;
            Label(new Rect(r.x+20,y,r.width-40,86),card.Description,14,new Color(.86f,.88f,.93f,alpha),false,TextAnchor.UpperCenter);
            y+=88;
            // Numeric highlights.
            int n=Math.Min(3,card.Stats.Length);
            for(int i=0;i<n;i++)
            {
                Rect chip=new Rect(r.x+22,y+i*24,r.width-44,21);
                Wash(chip,new Color(edge.r*.16f,edge.g*.16f,edge.b*.2f,.95f));
                Wash(new Rect(chip.x,chip.y,2,chip.height),Edge(rarity,.15f*i));
                Label(new Rect(chip.x+10,chip.y,chip.width-14,chip.height),card.Stats[i],13,new Color(edge.r,edge.g,edge.b,alpha),true,TextAnchor.MiddleLeft);
            }
            Label(new Rect(r.x+16,r.yMax-34,r.width-32,24),card.Flavor,12,new Color(.6f,.62f,.7f,.9f*alpha),false,TextAnchor.MiddleCenter);

            if(rarity!=AugmentRarity.Silver)Sheen(r,r.x*.003f,rarity==AugmentRarity.Prismatic?.18f:.12f);
            Bevel(r,rarity,hot);
            if(rarity==AugmentRarity.Prismatic)
            {
                Orbit(r,0,Spectrum(0));
                Orbit(r,.5f,Spectrum(.5f));
            }
            if(chosen)
            {
                float flash=Clamp01(1-sincePick/.35f);
                Wash(r,new Color(1,1,1,.55f*flash));
                Halo(new Rect(r.x-120,r.y-120,r.width+240,r.height+240),Color.white,.8f*flash);
            }
        }

        void Ornament(float x,float y,float width,Color tint)
        {
            float mid=x+width/2;
            Wash(new Rect(x,y,width/2-12,1),new Color(tint.r,tint.g,tint.b,.45f));
            Wash(new Rect(mid+12,y,width/2-12,1),new Color(tint.r,tint.g,tint.b,.45f));
            Gem(mid,y,8,tint,false);
            Gem(mid-18,y,4,tint,false);
            Gem(mid+18,y,4,tint,false);
        }

        void DraftScreen(SharedBattle battle,BattlePlayer p,float w,float h)
        {
            Textures();
            var a=p.Augments;
            int key=a.Count*1000+p.Level;
            if(key!=draftKey){draftKey=key;draftShownAt=Time.unscaledTime;hovered=-1;pickedSlot=-1;}
            float age=Time.unscaledTime-draftShownAt;
            var first=a.Offer(p,p.Level,0);
            if(first==null)return;
            var rarity=first.Rarity;

            // Backdrop: deep vignette and a rarity-coloured bloom behind the cards.
            alpha=Clamp01(age/.25f);
            Wash(new Rect(0,0,w,h),new Color(.01f,.012f,.03f,Opening?.9f:.78f));
            Halo(new Rect(w/2-620,h/2-380,1240,760),RarityGlow(rarity),.22f);
            Wash(new Rect(0,0,w,120),new Color(0,0,0,.6f),fade);

            // Header.
            alpha=Clamp01((age-.05f)/.3f);
            Label(new Rect(0,20,w,40),"CHOOSE AN AUGMENT",30,new Color(1,.94f,.8f,alpha),true,TextAnchor.MiddleCenter);
            Ornament(w/2-210,66,420,Edge(rarity,0));
            string sub=RoundTitle(a.Count)+"   •   "+first.Tier+" round"+(Opening?"   •   Choose to leave the fountain":"");
            Label(new Rect(0,74,w,26),sub,15,Edge(rarity,.2f)*new Color(1,1,1,alpha),true,TextAnchor.MiddleCenter);

            const float width=282,height=446,gap=36;
            float left=w/2-(3*width+2*gap)/2,top=Max(110,h/2-height/2+28);
            int over=-1;
            for(int i=0;i<3;i++)
            {
                if(new Rect(left+i*(width+gap),top-10,width,height+20).Contains(Event.current.mousePosition))over=i;
            }
            if(over!=hovered)
            {
                if(over>=0 && pickedSlot<0)UiCue++;
                hovered=over;hoverSince=Time.unscaledTime;
            }
            for(int i=0;i<3;i++)
            {
                var card=a.Offer(p,p.Level,i);
                if(card==null)continue;
                float t=Clamp01((age-.18f-i*.11f)/.42f);
                float enter=1-Pow(1-t,3);
                bool hot=over==i && pickedSlot<0;
                bool chosen=pickedSlot==i;
                float hover=hot?SmoothStep(0,1,(Time.unscaledTime-hoverSince)/.15f):0;
                float lift=(1-enter)*80+hover*14;
                var rect=new Rect(left+i*(width+gap),top-lift+(1-enter)*0,width,height);
                alpha=enter*(pickedSlot>=0 && !chosen?.35f:1);
                var saved=GUI.matrix;
                float scale=1+.05f*hover+(chosen?.06f:0);
                if(Abs(scale-1)>.001f)GUIUtility.ScaleAroundPivot(new Vector2(scale,scale),rect.center);
                AugmentCard(rect,card,hot,lift,chosen,Time.unscaledTime-flourishAt);
                GUI.matrix=saved;
                if(enter>.6f && pickedSlot<0 && Press(new Rect(left+i*(width+gap),top-10,width,height+20)))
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
                            pickedSlot=i;
                            flourish=card;
                            flourishAt=Time.unscaledTime;
                            UiCue++;
                        }
                    }
                    alpha=1;
                    return;
                }
            }
            alpha=Clamp01((age-.6f)/.3f);
            string hint=Opening?"Click a card to choose.":"Click a card to choose   •   G or Esc to decide later";
            Label(new Rect(0,top+height+14,w,24),hint,14,new Color(.62f,.66f,.76f,alpha),false,TextAnchor.MiddleCenter);
            alpha=1;
            if(!Opening && over<0 && Event.current.type==EventType.MouseDown && Event.current.button==0)
            {
                Event.current.Use();
                Close();
            }
        }

        // The chosen card rises and dissolves after the draft closes.
        void PickFlourish(float w,float h)
        {
            if(flourish==null)return;
            float t=(Time.unscaledTime-flourishAt)/1.1f;
            if(t>=1 || t<0){if(t>=1)flourish=null;return;}
            if(Open)return;
            Textures();
            float e=SmoothStep(0,1,t);
            alpha=1-SmoothStep(.45f,1,t);
            var glow=RarityGlow(flourish.Rarity);
            var saved=GUI.matrix;
            GUIUtility.RotateAroundPivot(t*90,new Vector2(w/2,h*.42f));
            Wash(new Rect(w/2-260,h*.42f-260,520,520),flourish.Rarity==AugmentRarity.Prismatic?Spectrum(t):glow,rays);
            GUI.matrix=saved;
            float size=150-30*e;
            var icon=new Rect(w/2-size/2,h*.42f-size/2-40*e,size,size);
            Halo(new Rect(icon.x-50,icon.y-50,icon.width+100,icon.height+100),glow,.8f);
            AugmentIcon(icon,flourish,alpha);
            Label(new Rect(0,icon.yMax+12,w,34),flourish.Name.ToUpperInvariant(),26,new Color(1,.95f,.82f,alpha),true,TextAnchor.MiddleCenter);
            Label(new Rect(0,icon.yMax+46,w,22),flourish.Tier.ToUpperInvariant()+" AUGMENT ACQUIRED",13,RarityColor(flourish.Rarity)*new Color(1,1,1,alpha),true,TextAnchor.MiddleCenter);
            alpha=1;
        }

        // Owned cards in the G panel. The last slot shows the next unlock.
        void Review(BattlePlayer p)
        {
            Textures();
            var a=p.Augments;
            string title=a.Count==AramAugments.Slots?"All seven augments chosen":"Next augment at level "+AramAugments.Unlock(a.Count);
            Label(new Rect(24,82,520,37),title,23,Ivory,true);
            Label(new Rect(540,83,534,36),"Hover a card for details.",15,Dim,false,TextAnchor.MiddleRight);
            const float cardW=142,cardH=220,top=136;
            AramCard focus=null;int focusSlot=-1;
            for(int i=0;i<AramAugments.Slots;i++)
            {
                var r=new Rect(22+i*151,top,cardW,cardH);
                var card=a.Owned(i);
                if(card==null)
                {
                    Wash(r,new Color(0,0,0,.45f));
                    Frame(r,Line,Ink);
                    Center(new Rect(r.x,r.y+70,r.width,30),"LEVEL "+AramAugments.Unlock(i),15,Dim);
                    Center(new Rect(r.x,r.y+98,r.width,24),p.Level>=AramAugments.Unlock(i)?"Available now":"Locked",13,p.Level>=AramAugments.Unlock(i)?Gold:Line,false);
                    continue;
                }
                bool hot=Hover(r);
                if(hot){focus=card;focusSlot=i;}
                var glow=RarityGlow(card.Rarity);
                Halo(new Rect(r.x-26,r.y-26,r.width+52,r.height+52),card.Rarity==AugmentRarity.Prismatic?Spectrum(i*.1f):glow,hot?.5f:.25f);
                Wash(r,CardInk);
                var deep=RarityDeep(card.Rarity);
                Wash(new Rect(r.x,r.y,r.width,r.height*.6f),new Color(deep.r,deep.g,deep.b,.85f),fade);
                AugmentIcon(new Rect(r.center.x-44,r.y+22,88,88),card);
                Label(new Rect(r.x+6,r.y+116,r.width-12,44),card.Name,15,Ivory,true,TextAnchor.MiddleCenter);
                Center(new Rect(r.x,r.y+160,r.width,18),card.Tier.ToUpperInvariant(),11,RarityColor(card.Rarity));
                Center(new Rect(r.x,r.y+180,r.width,18),card.Category.ToString().ToUpperInvariant(),11,CategoryColor(card.Category));
                int stacks=a.Stacks(i);
                if(stacks>0)Center(new Rect(r.x,r.y+196,r.width,18),"× "+stacks,13,Gold);
                Bevel(r,card.Rarity,hot);
            }
            if(focus==null)focus=a.Owned(Math.Max(0,a.Count-1));
            if(focus==null)return;
            var box=new Rect(22,top+cardH+26,1056,170);
            Frame(box,RarityColor(focus.Rarity),Ink);
            AugmentIcon(new Rect(box.x+18,box.y+20,128,128),focus);
            Label(new Rect(box.x+166,box.y+14,600,34),focus.Name,24,Ivory,true);
            Label(new Rect(box.x+166,box.y+46,600,22),focus.Tier.ToUpperInvariant()+"   •   "+focus.Category.ToString().ToUpperInvariant()+
                (focus.Exclusive!=null?"   •   "+Hero(focus.Exclusive).ToUpperInvariant()+" ONLY":""),13,RarityColor(focus.Rarity),true);
            Label(new Rect(box.x+166,box.y+72,560,70),focus.Description,16,Ivory);
            for(int i=0;i<focus.Stats.Length && i<3;i++)
            {
                var chip=new Rect(box.x+760,box.y+24+i*34,276,28);
                Frame(chip,Line,Blue);
                Label(new Rect(chip.x+10,chip.y,chip.width-12,chip.height),focus.Stats[i],14,RarityColor(focus.Rarity),true);
            }
            Label(new Rect(box.x+166,box.y+138,600,24),focus.Flavor,13,Dim);
        }
    }
}
