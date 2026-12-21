using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using B=ChudSelect.Champions.Ben;

namespace ChudSelect.Frontend
{
    // Presentation reads the host clocks. A later cast may replace the world pose
    // without restarting the song, moving a locked bell or cutting off the insert.
    internal sealed class BenEncore : System.IDisposable
    {
        readonly B.BenView view;
        readonly Camera lens;
        readonly bool local;
        readonly Transform root;
        readonly AudioSource track,toll;
        readonly Texture drawing,keyboard,doorbell;
        readonly RenderTexture burger,gem,star;
        int startHits,shownHits;
        readonly string[] shouts={"SPACEGLIDER","ABSOLUTE CINEMA","SCROLL WHEEL ABUSE","MOUSE ON FIRE"};
        readonly RenderTexture mask,poster;
        readonly Material brass;
        readonly Mesh bell;
        readonly Transform falling;
        readonly Transform[] meals=new Transform[2];
        readonly Vector3[] foodHome=new Vector3[2];
        readonly float[] chewing=new float[2];
        float foodScale,biteAge=10;
        int lastMeals;
        float mealTime;
        readonly LineRenderer warning;
        readonly Material line;
        Transform stage,actor;
        Camera inset;
        RenderTexture image;
        AnimationClip chud,bite;
        Transform snack,chin,palm;
        SkinnedMeshRenderer portraitSkin;
        int[] portraitForms;
        Vector3 home;
        Quaternion facing;
        GUIStyle title;
        int prevE,prevC;
        bool wasMasked;
        public Texture Mask=>mask;

        static RenderTexture Print(int tile)
        {
            var material=new Material(Resources.Load<Shader>("Ben/MaximumMask"));
            material.SetFloat("_Poster",tile);
            var target=new RenderTexture(tile==1?1024:tile==0?512:192,tile==1?576:tile==0?256:192,0,RenderTextureFormat.ARGB32);
            var old=RenderTexture.active;
            Graphics.Blit(Resources.Load<Texture2D>("Ben/ChudFace"),target,material);
            RenderTexture.active=old;
            Object.Destroy(material);
            return target;
        }

        public BenEncore(B.BenView model,Transform parent,Camera camera,bool owner)
        {
            view=model;local=owner;lens=camera;
            root=new GameObject("Ben • Encore").transform;
            root.SetParent(parent,false);
            mask=Print(0);
            if(local)
            {
                drawing=Resources.Load<Texture2D>("Ben/ChudFace");
                for(int i=0;i<meals.Length;i++)
                {
                    var drop=meals[i]=Object.Instantiate(view.Treat,root,false);
                    drop.name="Burger Bulk "+i;
                    drop.localScale=Vector3.one;
                    drop.gameObject.SetActive(true);
                    float span=drop.GetComponent<Renderer>().bounds.size.magnitude;
                    foodScale=1.4f/Max(.001f,span);
                    drop.localScale=Vector3.one*foodScale;
                    drop.gameObject.SetActive(false);
                }
                keyboard=Resources.Load<Texture2D>("Ben/Keyboard");
                doorbell=Resources.Load<Texture2D>("Ben/Doorbell");
                poster=Print(1);burger=Print(2);gem=Print(3);star=Print(4);
                track=root.gameObject.AddComponent<AudioSource>();
                track.playOnAwake=false;track.spatialBlend=0;
                track.clip=Resources.Load<AudioClip>("Ben/Maximum");
            }
            var vertices=new List<Vector3>();var uv=new List<Vector4>();
            var colors=new List<Color>();var indices=new List<int>();
            bell=new Mesh{name="Gem Alarm • bronze"};
            brass=CombatArt.Paint(Motif.Batch);
            CombatArt.Place(Relic.Bell,root,root.position,root.right,root.up,root.forward,Color.white,vertices,uv,colors,indices);
            bell.SetVertices(vertices);bell.SetColors(colors);bell.SetUVs(0,uv);bell.SetTriangles(indices,0);
            falling=Bell(root,0);
            toll=falling.gameObject.AddComponent<AudioSource>();
            toll.playOnAwake=false;toll.spatialBlend=local?0:.86f;toll.minDistance=5;
            toll.clip=Resources.Load<AudioClip>("Ben/Toll");
            line=CombatArt.Paint(Motif.Silk);
            warning=Line(root,0,65,.16f);
            warning.enabled=false;falling.gameObject.SetActive(false);
        }

        Transform Bell(Transform parent,int layer)
        {
            var obj=new GameObject("Gem Alarm"){layer=layer};
            obj.transform.SetParent(parent,false);
            obj.AddComponent<MeshFilter>().sharedMesh=bell;
            var r=obj.AddComponent<MeshRenderer>();
            r.sharedMaterial=brass;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return obj.transform;
        }
        LineRenderer Line(Transform parent,int layer,int count,float width)
        {
            var obj=new GameObject("Bell line"){layer=layer};
            obj.transform.SetParent(parent,false);
            var r=obj.AddComponent<LineRenderer>();
            r.positionCount=count;r.widthMultiplier=width;r.sharedMaterial=line;
            r.useWorldSpace=true;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            r.startColor=r.endColor=new Color(.27f,.83f,1);
            return r;
        }

        void CreateInset()
        {
            stage=new GameObject("Ben • portrait camera").transform;
            stage.position=new Vector3(630,-80,640);
            actor=Object.Instantiate(view.MeshRoot,stage,false);
            home=actor.localPosition;facing=actor.localRotation;
            foreach(var node in actor.GetComponentsInChildren<Transform>(true))
            {
                node.gameObject.layer=30;
                if(node.name=="Treat"){snack=node;node.gameObject.SetActive(false);}
                if(node.name=="Fist1")palm=node;
                if(node.name=="Head")chin=node;
                if(node.name=="BenGlider")node.GetComponent<Renderer>().enabled=false;
                if(node.name=="BenEveryday")
                {
                    portraitSkin=node.GetComponent<SkinnedMeshRenderer>();
                    portraitSkin.enabled=true;
                    portraitForms=B.BenView.FeastIndex(portraitSkin.sharedMesh);
                }
            }
            foreach(var clip in Resources.LoadAll<AnimationClip>("Ben/Tailored"))
            {
                if(clip.name.EndsWith("BEN_Chud"))chud=clip;
                if(clip.name.EndsWith("BEN_Eat"))bite=clip;
            }
            inset=new GameObject("Ben • transparent lens").AddComponent<Camera>();
            inset.transform.SetParent(stage,false);
            image=new RenderTexture(512,512,24,RenderTextureFormat.ARGB32){antiAliasing=2};
            inset.depth=lens.depth-5;inset.targetTexture=image;
            inset.clearFlags=CameraClearFlags.SolidColor;inset.backgroundColor=Color.clear;
            inset.cullingMask=1<<30;inset.nearClipPlane=.04f;inset.farClipPlane=8;
            inset.useOcclusionCulling=false;inset.allowHDR=false;
        }

        void Dinner(float u)
        {
            if(!stage)CreateInset();
            stage.gameObject.SetActive(true);
            bite.SampleAnimation(actor.gameObject,u*bite.length);
            actor.localPosition=home;actor.localRotation=facing;
            vintage??=FindBone(actor,"Vintage");
            vintage.localScale=Vector3.one*.0001f;
            B.BenView.Expression(portraitSkin,portraitForms,u);
            snack.gameObject.SetActive(u<.4f);
            float close=SmoothStep(0,1,InverseLerp(.315f,.394f,u));
            var mouth=chin.position+Vector3.forward*.32f;
            var held=palm.position+new Vector3(-.064f,.083f,.1f);
            snack.position=Vector3.Lerp(held,mouth,close);
            snack.rotation=Quaternion.Euler(-90,15,7);
            snack.localScale=view.Treat.localScale*(.93f*(1-close));
            inset.fieldOfView=41;
            inset.transform.position=stage.position+new Vector3(.32f,2.21f,1.48f-.18f*B.BenView.Jaw(u));
            inset.transform.LookAt(chin.position+Vector3.up*.035f);
        }

        void ChudPortrait(float t)
        {
            if(!stage)CreateInset();
            stage.gameObject.SetActive(true);
            snack.gameObject.SetActive(false);
            chud.SampleAnimation(actor.gameObject,Repeat(t,chud.length));
            actor.localPosition=home;actor.localRotation=facing;
            // Sampling imported takes writes the face curves too. Only Dinner
            // may open the jaw or inflate the cheeks.
            B.BenView.Expression(portraitSkin,portraitForms,1);
            vintage??=FindBone(actor,"Vintage");
            vintage.localScale=Vector3.one;
            inset.fieldOfView=46;
            inset.transform.localPosition=new Vector3(-1.28f,1.84f,2.05f);
            inset.transform.LookAt(stage.position+new Vector3(0,1.65f,.34f));
        }
        Transform vintage;
        static Transform FindBone(Transform model,string key)
        {
            foreach(var t in model.GetComponentsInChildren<Transform>(true))if(t.name==key)return t;
            throw new System.InvalidOperationException("Missing Ben joint "+key);
        }
        void GroundBell(BattlePlayer p,SharedBattle game,int age)
        {
            bool active=p.BellTicks>0 && age<110;
            falling.gameObject.SetActive(active);warning.enabled=active && age<73;
            if(!active)return;
            float x=p.BellPoint.X,z=p.BellPoint.Y;
            var at=new Vector3(x,game!=null && game.Titan?game.WalkingFloor(x,z):0,z);
            int since=age-BattlePlayer.BellContact;
            float f=Clamp01(age/(float)BattlePlayer.BellContact);
            float radius=BattlePlayer.BellRadius;
            if(since>0)radius*=1+.15f*Sin(PI*Clamp01(since/30f));
            for(int i=0;i<=64;i++)
            {
                float a=i*PI/32;
                warning.SetPosition(i,at+new Vector3(radius*Cos(a),.09f,radius*Sin(a)));
            }
            warning.widthMultiplier=since<0?.15f+.1f*Sin(age*.45f):.45f*Clamp01(1-since/31f);
            float size=1.82f*(1-SmoothStep(0,1,InverseLerp(68,110,age)));
            float rebound=since<=0?0:Abs(Sin(since*.19f))*Exp(-since*.052f);
            falling.localScale=Vector3.one*size;
            falling.position=at+Vector3.up*(size*.95f+11*(1-f*f)+rebound);
            falling.rotation=Quaternion.Euler(0,age*2,12*rebound);
            if(since>=0 && (prevC==0 || BattlePlayer.BellDuration-prevC<BattlePlayer.BellContact))
                toll.PlayOneShot(toll.clip,.85f);
        }
        void Snacks(BattlePlayer p,SharedBattle game,float dt)
        {
            biteAge+=dt;mealTime+=dt;
            bool ate=p.Meals!=lastMeals && p.Hp>0;
            if(ate){view.Eat();biteAge=0;}
            lastMeals=p.Meals;
            if(!local)return;
            for(int i=0;i<2;i++)
            {
                var drop=meals[i];
                if(p.Hp<=0){drop.gameObject.SetActive(false);chewing[i]=0;continue;}
                if(p.Burgers[i] is System.Numerics.Vector2 spot)
                {
                    float floor=game!=null && game.Titan?game.WalkingFloor(spot.X,spot.Y):0;
                    float t=mealTime*3+i*PI;
                    foodHome[i]=new Vector3(spot.X,floor+.72f+.105f*Sin(t),spot.Y);
                    drop.gameObject.SetActive(true);
                    drop.SetPositionAndRotation(foodHome[i],Quaternion.Euler(8*Sin(t),t*34,9)*Quaternion.Euler(-90,0,0));
                    drop.localScale=Vector3.one*foodScale;
                    chewing[i]=0;
                    continue;
                }
                if(ate && drop.gameObject.activeSelf && chewing[i]<=0)chewing[i]=1;
                if(chewing[i]<=0){drop.gameObject.SetActive(false);continue;}
                float u=view.Meal;
                float grab=SmoothStep(0,1,InverseLerp(0,.15f,u));
                float biteIn=SmoothStep(0,1,InverseLerp(.31f,.395f,u));
                var hand=Vector3.Lerp(foodHome[i],view.Palm-view.transform.right*.07f+view.transform.forward*.115f,grab)+Vector3.up*(.45f*Sin(PI*grab));
                drop.position=Vector3.Lerp(hand,view.Mouth,biteIn);
                drop.rotation=Quaternion.Euler(-90,0,6f);
                drop.localScale=Vector3.one*(foodScale*Lerp(1,.38f,grab)*(1-biteIn));
                if(u>=.4f){chewing[i]=0;drop.gameObject.SetActive(false);}
            }
        }

        public void Sample(BattlePlayer p,SharedBattle game,float dt)
        {
            Snacks(p,game,dt);
            bool alive=p.Hp>0 && (game==null || game.Winner<0);
            bool masked=p.ChudTicks>0 && alive;
            if(wasMasked!=masked){view.SetFace(masked?mask:null);wasMasked=masked;}
            int age=BattlePlayer.BellDuration-p.BellTicks;
            if(alive)GroundBell(p,game,age);
            else {falling.gameObject.SetActive(false);warning.enabled=false;}
            if(local)
            {
                if(p.GlideTicks==0)startHits=p.Hits;
                shownHits=Max(0,p.Hits-startHits);
                float time=(BattlePlayer.ChudDuration-p.ChudTicks)/60f;
                if(masked && (prevE==0 || p.ChudTicks>prevE))
                {
                    track.time=Min(track.clip.length-.02f,time);track.Play();
                }
                if(!masked && prevE>0)track.Stop();
                if(masked && Abs(track.time-time)>.45f && time<track.clip.length-.1f)track.time=time;
                track.volume=.48f*Clamp01(p.ChudTicks/36f);
                if(alive && p.BellTicks==0 && view.Meal<1)Dinner(view.Meal);
                else if(masked && p.BellTicks==0 && time<2.5f)ChudPortrait(time);
                else if(stage)stage.gameObject.SetActive(false);
            }
            prevE=masked?p.ChudTicks:0;prevC=p.BellTicks;
        }

        public float Scope;
        public void Draw(BattlePlayer p,float w,float h)
        {
            var saved=GUI.color;var matrix=GUI.matrix;
            title??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.BoldAndItalic};
            bool lite=FrontPrefs.Lite;
            bool alarmLive=p.BellTicks>0;
            float beat=FrontPrefs.Shake?1:0;

            void Panel(Rect box,Color ink)
            {
                GUI.color=ink;
                GUI.DrawTexture(box,Texture2D.whiteTexture);
            }
            void Words(string words,float x,float y,float size,Color ink)
            {
                title.fontSize=RoundToInt(size);
                var box=new Rect(x-380,y-size,760,size*2);
                GUI.color=new Color(.025f,.013f,.06f,ink.a);
                for(int j=0;j<4;j++)
                {
                    var shadow=box;shadow.x+=j%2==0?2:-2;shadow.y+=j<2?4:-1;
                    GUI.Label(shadow,words,title);
                }
                GUI.color=ink;GUI.Label(box,words,title);
            }
            void Sticker(Texture art,float x,float y,float size,float angle,float alpha)
            {
                GUIUtility.RotateAroundPivot(angle,new Vector2(x,y));
                GUI.color=new Color(1,1,1,alpha);
                GUI.DrawTexture(new Rect(x-size*.5f,y-size*.5f,size,size),art);
                GUI.matrix=matrix;
            }
            void Shower(Texture art,float t,float alpha,int count,float span,bool spin)
            {
                for(int i=0;i<(lite?count/3:count);i++)
                {
                    float r=Repeat(.618034f*i+.33f,1);
                    float u=Repeat(i*.283f+t*(.51f+.25f*Sin(i*47)),1);
                    float x=(.012f+.26f*Repeat(i*.732f,.99f))*w+Sin(i+t*4)*26;
                    if(i%2==1)x=w-x;
                    float size=span*(.32f+.8f*r);
                    Sticker(art,x,(h+size)*u-size*.5f,size,spin?i*38+t*180:24*Sin(t*2+i),alpha*(.32f+.68f*r));
                }
            }
            if(biteAge<.86f)
            {
                float a=Clamp01((.86f-biteAge)*4);
                float y=h*.58f-biteAge*52;
                Sticker(burger,w*.32f-58,y,72,-16,a);
                Words(p.Fat>0?"BULK UP!":"HEAL!",w*.32f+15,y,32,new Color(1,.86f,.36f,a));
            }
            if(p.ChudTicks>0)
            {
                float t=(BattlePlayer.ChudDuration-p.ChudTicks)/60f;
                float intro=Clamp01((2.5f-t)*1.7f);
                float alpha=Clamp01(p.ChudTicks/28f);
                GUI.color=new Color(1,1,1,alpha*(.62f+.33f*intro));
                GUI.DrawTexture(new Rect(0,0,w,h),poster);
                Shower(star,t*.39f,alpha*.85f,42,16,false);
                for(int i=0;i<(lite?4:12);i++)
                {
                    float wave=Sin(t*3+i*7);
                    float s=(76+24*wave)*(1+.51f*intro);
                    float x=i%2==0?s*.41f:w-s*.41f;
                    float y=Repeat(t*64+i*.178f*h,h);
                    if(i%2==1 && alarmLive && y<h*.58f)continue;
                    Sticker(drawing,x,y,s,21*wave,alpha*(.42f+.39f*intro));
                }
                // The actual supplied keyboard GIF runs beside Ben's in-world stance.
                float side=Min(174,h*.245f);
                float left=30,top=h*.31f;
                GUIUtility.RotateAroundPivot(-7,new Vector2(left+side/2,top+side/2));
                Panel(new Rect(left-5,top-5,side+10,side+34),new Color(.025f,.02f,.06f,alpha));
                Panel(new Rect(left-3,top-3,side+6,side+6),new Color(.97f,.93f,.8f,alpha));
                int frame=FloorToInt(t*10)%12;
                GUI.color=new Color(1,1,1,alpha);
                GUI.DrawTextureWithTexCoords(new Rect(left,top,side,side),keyboard,
                    new Rect((frame%4)*.25f,(2-frame/4)/3f,.25f,1/3f));
                Words("LIVE BEN REACTION",left+side/2,top+side+15,15,new Color(1,.87f,.45f,alpha));
                Panel(new Rect(left+4,top+4,46,17),new Color(.85f,.025f,.04f,alpha));
                Words("REC",left+27,top+12,13,new Color(1,1,1,alpha));
                GUI.matrix=matrix;
                if(intro>0)
                {
                    float x=w*.36f,y=h*.183f;
                    GUIUtility.RotateAroundPivot(-6+beat*Sin(7*t),new Vector2(x,y));
                    Words("BEN HAS ENTERED",x,y-34,20,new Color(1,1,1,intro));
                    Words("MAXIMUM CHUD",x+4,y+5,48,new Color(1,.04f,.08f,intro));
                    Words("MAXIMUM CHUD",x,y,48,new Color(1,.92f,.42f,intro));
                    GUI.matrix=matrix;
                }
            }
            if(p.Spewing)
            {
                float t=Time.time;
                Shower(burger,t%1.25f,.82f,13,75,true);
                float tx=w*.21f,ty=p.ChudTicks>0?h*.49f:h*.19f;
                GUIUtility.RotateAroundPivot(-6+3*Sin(t*12),new Vector2(tx,ty));
                Words("BURGER BOKE!",tx,ty,32,new Color(1,.78f,.18f));
                Words(p.Fat>0?"BULK   "+CeilToInt(p.Fat):"HP   "+CeilToInt(100*p.Hp/p.MaxHp)+"%   /   50%",tx,ty+34,22,p.Fat>0?Color.white:new Color(1,.42f,.27f));
                GUI.matrix=matrix;
            }
            if(alarmLive)
            {
                float t=(BattlePlayer.BellDuration-p.BellTicks)/60f;
                float fade=Clamp01(p.BellTicks/20f);
                GUI.color=new Color(.22f,.77f,1,fade*(.38f+.52f*Exp(-Abs(t-.7f)*6)));
                GUI.DrawTexture(new Rect(0,0,w,h),poster);
                Shower(gem,t,fade,32,68,false);
                if(t>.63f)
                {
                    for(int i=0;i<3;i++)
                    {
                        float pulse=Repeat(t-.63f-i*.14f,1);
                        Words("DING!",w*(.11f+.068f*i),h*(.68f-.065f*i)-pulse*55,34,
                            new Color(.52f,.94f,1,fade*(1-pulse)));
                    }
                }
            }
            if(p.GlideTicks>0)
            {
                float t=(420-p.GlideTicks)/60f,fade=Clamp01(p.GlideTicks/20f);
                GUI.color=new Color(.7f,.45f,1,fade*(.72f+.1f*Sin(t*6)));
                GUI.DrawTexture(new Rect(0,0,w,h),poster);
                Shower(star,t*1.32f,fade,32,42,true);
                float x=p.Buff>0?w*.16f:w*.8f,y=p.Buff>0?h*.19f:h*.67f;
                GUIUtility.RotateAroundPivot(-8,new Vector2(x,y));
                Words(shouts[Min(3,shownHits/12)],x,y-36,22,new Color(.6f,1,1,fade));
                Words(shownHits+" HITS",x,y,55+beat*3*Sin(t*14),new Color(1,.86f,.23f,fade));
                Words(p.Missile && p.Cd[0]>0?"RIFLE CYCLING":p.DrumRate+" ROUNDS / SEC",x,y+39,17,new Color(1,1,1,fade));
                GUI.matrix=matrix;
            }
            if(alarmLive)
            {
                // The doorbell sheet starts at the top left. Frame 15 carries the impact flash.
                int age=BattlePlayer.BellDuration-p.BellTicks;
                int frame=Clamp(RoundToInt(age*64f/BattlePlayer.BellDuration),0,63);
                float size=Min(320,h*.585f-84),x=w-size-16,y=66;
                float a=Clamp01(p.BellTicks/16f);
                float flash=Exp(-Abs(age-BattlePlayer.BellContact)*.16f);
                Panel(new Rect(x-5,y-5,size+10,size+10),new Color(.015f,.022f,.052f,a));
                Panel(new Rect(x-3,y-3,size+6,size+6),new Color(.32f+flash*.68f,.82f,1,a));
                GUI.color=new Color(1,1,1,a);
                const float insetUV=2f/3072;
                GUI.DrawTextureWithTexCoords(new Rect(x,y,size,size),doorbell,
                    new Rect(frame%8*.125f+insetUV,(7-frame/8)*.125f+insetUV,.125f-2*insetUV,.125f-2*insetUV));
            }
            else if(stage && stage.gameObject.activeSelf)
            {
                float size=Min(335,h*.48f);
                float x=w-size-14,y=62;
                bool dinner=view.Meal<1;
                float a=dinner?Clamp01((1-view.Meal)*8):Clamp01((p.ChudTicks-BattlePlayer.ChudDuration+150)/15f);
                GUI.color=new Color(1,1,1,a);
                GUI.DrawTexture(new Rect(x,y,size,size),image);
                if(dinner)
                {
                    float u=view.Meal;
                    Words(u<.36f?"INHALE!":u<.52f?"CRONCH!":u<.8f?"YUMMY SCRUM":"BURGER BULK",x+size*.5f,y+size*.92f,32,new Color(1,.79f,.25f,a));
                    if(u>.37f && u<.73f)
                        for(int i=0;i<14;i++)
                        {
                            float d=(u-.37f)*size;
                            Panel(new Rect(x+size*.5f+d*1.7f*Cos(i*2.4f),y+size*.55f+d*Sin(i*2.4f)+d*d*.007f,6,4),
                                new Color(1,.48f+.37f*Sin(i),.09f,a));
                        }
                }
            }
            // Paint mechanics last so the sticker shower cannot cover the timers.
            void Readout(float x,float y,float width,float height,float ratio,Color tone)
            {
                Panel(new Rect(x-width/2,y,width,height),new Color(.018f,.022f,.05f,.94f));
                Panel(new Rect(x-width/2,y+height-4,width*Clamp01(ratio),4),tone);
            }
            if(p.ChudTicks>0)
            {
                float x=132,y=h*.63f;
                var gold=new Color(.24f,.84f,1);
                Readout(x,y,240,79,p.ChudTicks/(float)BattlePlayer.ChudDuration,gold);
                Words("E   RAPID FIRE  •  3RD BOLT",x,y+15,15,gold);
                int count=3-p.ShotsToHeavy;
                for(int i=0;i<3;i++)
                {
                    var box=new Rect(x-104+i*70,y+29,66,16);
                    Panel(box,i<count?gold:i==2?new Color(.09f,.32f,.86f):new Color(.22f,.24f,.3f));
                }
                Words(count==2?"BOLT READY":(3-count)+" TO BOLT",x-33,y+60,16,count==2?gold:Color.white);
                Words((p.ChudTicks/60f).ToString("0.0")+"s",x+79,y+60,16,Color.white);
            }
            if(p.Buff>0)
            {
                float x=w-151,y=h*.585f;
                var ice=new Color(.34f,.91f,1);
                Readout(x,y,276,103,p.Buff/4,ice);
                Words("C   "+(p.Shield>0?CeilToInt(p.Shield)+" SHIELD":"SHIELD DOWN")+"    "+p.Buff.ToString("0.0")+"s",x,y+15,18,ice);
                Words("+25% MOVE    +15% SHOT DMG",x,y+39,16,Color.white);
                Words("R BOOST   "+(p.ChudTicks>0?30:20)+" SHOTS / SEC",x,y+61,15,ice);
                Words(BellLabel(p),x,y+83,15,new Color(1,.81f,.34f));
            }
            bool cycling=p.Missile && p.Cd[0]>0;
            if(Scope>.025f || cycling)
            {
                var center=new Vector2(w*.5f,h*.5f);
                float radius=Min(h*.32f,w*.22f);
                var cyan=new Color(.25f,.89f,1,Scope);
                if(Scope>.025f)
                {
                    var shadow=new Color(.006f,.025f,.085f,.46f*Scope);
                    for(int i=0;i<64;i++)
                    {
                        GUIUtility.RotateAroundPivot(i*5.625f,center);
                        float len=i%16==0?30:i%4==0?15:5;
                        Panel(new Rect(center.x-1,center.y-radius,2,len),shadow);
                        Panel(new Rect(center.x-.7f,center.y-radius,1.4f,len),cyan);
                        if(i%16==0)
                        {
                            Panel(new Rect(center.x-1,center.y-radius*.55f,2,radius*.55f-24),shadow);
                            for(int j=1;j<=4;j++)Panel(new Rect(center.x-3,center.y-22-j*13,6,1.5f),cyan);
                        }
                        GUI.matrix=matrix;
                    }
                }
                float y=center.y+radius*.53f;
                Panel(new Rect(center.x-105,y-14,210,29),new Color(.01f,.03f,.08f,.83f));
                float ready=cycling?Clamp01(1-p.Cd[0]/BattlePlayer.RifleDelay):1;
                Panel(new Rect(center.x-105,y+12,210*ready,3),Color.cyan);
                Words(cycling?"RECHAMBER   "+p.Cd[0].ToString("0.0")+"s":"CHUD MISSILE   •   READY",center.x,y-1,15,cycling?Color.white:cyan);
            }
            GUI.color=saved;GUI.matrix=matrix;
        }

        static string BellLabel(BattlePlayer p)
        {
            int remaining=p.BellTicks-(BattlePlayer.BellDuration-BattlePlayer.BellContact);
            return remaining>0?"BELL SLAM IN "+(Ceil(remaining/6f)/10f).ToString("0.0")+"s":"BELL SLAM   •   0.55s AREA STUN";
        }

        public void Dispose()
        {
            if(stage)Object.Destroy(stage.gameObject);
            if(inset)inset.targetTexture=null;
            Object.Destroy(root.gameObject);Object.Destroy(mask);Object.Destroy(poster);Object.Destroy(image);
            Object.Destroy(burger);Object.Destroy(gem);Object.Destroy(star);
            Object.Destroy(brass);Object.Destroy(bell);Object.Destroy(line);
        }
    }
}
