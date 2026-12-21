using UnityEngine;
using System.IO;

namespace ChudSelect.Frontend
{
    internal sealed partial class ZombieBrickView
    {
        // This rig has no BattlePlayer. Its pose continues through casts, jumps and steering.
        internal void DancePortrait(float age)
        {
            if(age<time)ResetMotion();
            float dt=Mathf.Clamp(age-time,0,.06f);
            time=age;
            skin.Sample(1+Mathf.Repeat(age*30,29));
            skin.Expression(age,true);
            Hands(0);
            ElectroDance(age,0,0,0);
            UpdateSprings(dt,Vector3.zero,0,0);
        }
    }

    public sealed partial class OnlineArena
    {
        // Blender owns every card's motion. Repaints, pause and packet catch-up
        // all sample the same host clock without scheduling local coroutines.
        sealed class DreamSheet
        {
            public readonly Texture chibi=Resources.Load<Texture>("ZombieBrick/Chibi");
            public readonly Texture candy=Resources.Load<Texture>("ZombieBrick/Candy");
            public readonly Texture paws=Resources.Load<Texture>("ZombieBrick/Paws");
            public readonly Texture idol=Resources.Load<Texture>("ZombieBrick/FX/Idol");
            public static Material prism;
            public readonly int tracks;
            public readonly Card[] cards;
            public struct Card
            {
                public int tile;
                public float x,y,height,angle,alpha;
            }
            public DreamSheet()
            {
                using(var r=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("ZombieBrick/Sugar").bytes)))
                {
                    tracks=r.ReadInt32();
                    cards=new Card[120*tracks];
                    for(int i=0;i<cards.Length;i++)
                        cards[i]=new Card{tile=r.ReadInt32(),x=r.ReadSingle(),y=r.ReadSingle(),
                            height=r.ReadSingle(),angle=r.ReadSingle(),alpha=r.ReadSingle()};
                }
            }
        }
        DreamSheet sugar;
        DanceStage dancer;

        // Use portrait layer 30 far from the inventory portrait. No battle camera,
        // controller, audio, stage effects or UI are copied into the cameo.
        sealed class DanceStage : System.IDisposable
        {
            readonly GameObject stage=new GameObject("Electro World dancer"){layer=30};
            readonly ZombieBrickView model;
            readonly Camera lens;
            readonly RenderTexture image;
            int last=-1;

            public DanceStage()
            {
                stage.transform.position=new Vector3(1536,0,1536);
                model=stage.AddComponent<ZombieBrickView>();
                var eye=new GameObject("Dance portrait"){layer=30};
                eye.transform.SetParent(stage.transform,false);
                eye.transform.localPosition=new Vector3(0,1.2f,4);
                eye.transform.localRotation=Quaternion.Euler(0,180,0);
                lens=eye.AddComponent<Camera>();
                lens.enabled=false;
                lens.orthographic=true;
                lens.orthographicSize=1.49f;
                lens.nearClipPlane=.2f;
                lens.farClipPlane=7;
                lens.cullingMask=1<<30;
                lens.clearFlags=CameraClearFlags.SolidColor;
                lens.backgroundColor=Color.clear;
                lens.allowHDR=false;
                lens.useOcclusionCulling=false;
                image=new RenderTexture(384,384,24,RenderTextureFormat.ARGB32){name="Electro World cameo"};
                image.Create();
                lens.targetTexture=image;
            }

            public void Sample(float age)
            {
                int frame=Mathf.FloorToInt(age*30);
                if(frame==last && image.IsCreated())return;
                model.DancePortrait(age);
                lens.Render();
                last=frame;
            }

            public void Draw(float w,float h,float age,float pulse)
            {
                float fade=Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(age*3,(10-age)*2)));
                float energy=FrontPrefs.Shake?pulse:0;
                float size=Mathf.Min(.45f*w,.52f*h)*(1+.055f*energy);
                float x=w*(.79f+.2f*(1-fade)),y=h*.54f;
                var rect=new Rect(x-size*.5f,y-size*.5f,size,size);
                GUI.color=new Color(.38f,.04f,.37f,.65f*fade);
                GUI.DrawTexture(new Rect(rect.x+size*.017f,rect.y+size*.02f,size,size),image);
                GUI.color=new Color(1,.77f,.94f,.85f*fade);
                GUI.DrawTexture(new Rect(rect.x-size*.012f,rect.y-size*.011f,size,size),image);
                GUI.color=new Color(1,1,1,fade);
                GUI.DrawTexture(rect,image);
            }

            public void Dispose()
            {
                lens.targetTexture=null;
                image.Release();
                Object.Destroy(image);
                Object.Destroy(stage);
            }
        }

        void UpdateDancer()
        {
            var me=battle.Me;
            if(me.Hp<=0 || !me.Overdrive || battle.Winner>=0)return;
            dancer??=new DanceStage();
            dancer.Sample(me.MusicAge);
        }
        void DrawIdol(BattlePlayer me,float w,float h)
        {
            if(Event.current.type!=EventType.Repaint)return;
            int tick=BattlePlayer.PawDuration-me.PawTicks;
            float age=tick/60f;
            float intro=Mathf.SmoothStep(0,1,Mathf.Min(tick/12f,me.PawTicks/10f));
            float beat=Mathf.Pow(.5f+.5f*Mathf.Cos(me.PawTicks*Mathf.PI/13),4);
            float height=h*(.31f+.018f*beat),width=height*.72f;
            var pivot=new Vector2(w-width*.66f+(1-intro)*width*1.55f,h*.31f);
            var basis=GUI.matrix;
            var tint=GUI.color;
            try
            {
                GUIUtility.RotateAroundPivot(4+2*Mathf.Sin(age*6),pivot);
                int f=Mathf.Clamp(tick*48/BattlePlayer.PawDuration,0,47);
                float x=pivot.x-width/2,y=pivot.y-height/2;
                GUI.color=new Color(.16f,.025f,.17f,.9f);
                GUI.DrawTexture(new Rect(x-8,y-8,width+16,height+19),Texture2D.whiteTexture);
                GUI.color=new Color(1,.35f+.42f*beat,.74f);
                GUI.DrawTexture(new Rect(x-5,y-5,width+10,height+10),Texture2D.whiteTexture);
                GUI.color=Color.white;
                GUI.DrawTextureWithTexCoords(new Rect(x,y,width,height),sugar.idol,
                    new Rect((f%8*176+1)/1408f,1-(f/8*312+262)/1872f,174/1408f,242/1872f));
                float star=height*.30f;
                GUI.DrawTextureWithTexCoords(new Rect(x-star*.5f,y-star*.4f,star,star),sugar.candy,new Rect(0,2f/3,.33f,.33f));
                GUI.color=new Color(.29f,.035f,.21f,.92f);
                GUI.DrawTexture(new Rect(x-9,y+height-24,width+18,30),Texture2D.whiteTexture);
                GUI.color=Color.white;
                Caption(pivot.x,y+height-20,width+12,tick<42?"BRICKMANCER!":"NYA!  "+(1+(tick-42)/26)+" / 6",new Color(1,.82f,.94f),14);
            }
            finally {GUI.matrix=basis;GUI.color=tint;}
        }
        // Offset three streams so the biggest stickers pop on different beats.
        // All coordinates are fractions of the current viewport.
        void StickerRush(float w,float h,float age,float pulse,Matrix4x4 basis)
        {
            float fade=Mathf.Clamp01(Mathf.Min(age*4,(10-age)*2));
            if(fade<=0 || !sugar.chibi)return;
            bool motion=FrontPrefs.Shake;
            int count=motion?34:10;
            for(int i=0;i<count;i++)
            {
                float seed=i*.61803399f;
                float cycle=seed+age*(motion?.31f+.042f*(i%5):0);
                float u=Mathf.Repeat(cycle,1);
                float pop=Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(u*8,(1-u)*6)));
                float side=(i&1)==0?1:-1;
                float swing=motion?Mathf.Sin(5*u+seed*29):0;
                float x,y,size;
                if(i>=28)
                {
                    // Large cameos peek in from the two sides.
                    x=.5f+side*(.51f-.10f*pop+.032f*swing);
                    y=.24f+.24f*((i-28)/2)+.065f*swing;
                    size=.23f;
                }
                else if(i%3==0)
                {
                    x=.05f+.90f*Mathf.Repeat(seed+.08f*swing,1);
                    y=side>0?.095f+.04f*swing:.767f+.042f*swing;
                    size=.11f;
                }
                else
                {
                    x=.5f+side*(.27f+.16f*Mathf.Repeat(seed*5,1)+.054f*swing);
                    y=.09f+.73f*(side>0?u:1-u);
                    size=.073f+.07f*Mathf.Repeat(seed*4,1);
                }
                float diameter=h*size*pop*(1+(motion?.24f:0)*pulse);
                int tile=(i*5+Mathf.FloorToInt(cycle)*2)%9;
                var center=new Vector2(w*x,h*y);
                GUI.matrix=basis;
                GUIUtility.RotateAroundPivot(side*(10+15*swing),center);
                GUI.color=new Color(1,1,1,fade*pop);
                GUI.DrawTextureWithTexCoords(new Rect(center.x-diameter*.5f,center.y-diameter*.5f,diameter,diameter),
                    sugar.chibi,new Rect((tile%3*418+4)/1254f,((2-tile/3)*418+8)/1254f,410/1254f,409/1254f));
            }
        }

        void DrawPickleDream(BattlePlayer me,float w,float h)
        {
            if(Event.current.type!=EventType.Repaint)return;
            sugar??=new DreamSheet();
            bool manual=me.TabDream<=0;
            float elapsed=me.Overdrive?me.MusicAge:(BattlePlayer.PawDuration-me.PawTicks)/60f;
            int ticks=Mathf.Max(0,(int)(elapsed*60));
            float pulse=me.Overdrive?IdolBeat.Pulse(elapsed):.5f+.5f*Mathf.Cos(me.PawTicks*Mathf.PI/13);
            int frame=(ticks/2)%120;
            var basis=GUI.matrix;
            var tint=GUI.color;
            try
            {
                if(!DreamSheet.prism)
                    DreamSheet.prism=new Material(Resources.Load<Shader>("ZombieBrick/FX/Prism")){hideFlags=HideFlags.HideAndDontSave};
                var prism=DreamSheet.prism;
                prism.SetFloat("_Clock",.2f+3.55f*elapsed/(me.Overdrive?10:2.87f));
                prism.SetFloat("_Aspect",w/h);
                Graphics.DrawTexture(new Rect(0,0,w,h),sugar.candy,prism);
                for(int i=0;i<sugar.tracks;i++)
                {
                    var card=sugar.cards[frame*sugar.tracks+i];
                    if(card.alpha<=.001f || card.height<=0)continue;
                    float height=h*card.height*(me.Overdrive?1:.72f)*(1+.25f*pulse),width=height;
                    int tile=card.tile;
                    Texture art=sugar.candy;
                    Rect uv;
                    if(!me.Overdrive && tile>=9)continue;
                    if(tile==9)
                    {
                        if(frame>=55)continue;
                        art=sugar.paws;
                        width*=9f/16;
                        uv=new Rect((frame%8*162+1)/2048f,1-(frame/8*288+287)/2048f,160/2048f,286/2048f);
                    }
                    else if(tile==10)
                    {
                        // The second cameo gets a delayed encore of the original clip.
                        int f=frame-58;
                        if(f<0 || f>=55)continue;
                        art=sugar.paws;
                        width*=9f/16;
                        uv=new Rect((f%8*162+1)/2048f,1-(f/8*288+287)/2048f,160/2048f,286/2048f);
                    }
                    else uv=new Rect((tile%3*340+2)/1024f,((2-tile/3)*340+2)/1024f,340/1024f,340/1024f);
                    var pivot=new Vector2(card.x*w,card.y*h);
                    GUI.matrix=basis;
                    GUIUtility.RotateAroundPivot(card.angle+((i&1)==0?1:-1)*pulse*12,pivot);
                    GUI.color=new Color(1,1,1,card.alpha*(me.Overdrive?Mathf.Clamp01((10-elapsed)*3):.7f));
                    GUI.DrawTextureWithTexCoords(new Rect(pivot.x-width*.5f,pivot.y-height*.5f,width,height),art,uv);
                }
                if(me.Overdrive)
                {
                    StickerRush(w,h,elapsed,pulse,basis);
                    GUI.matrix=basis;
                    dancer?.Draw(w,h,elapsed,pulse);
                }
            }
            finally {GUI.matrix=basis;GUI.color=tint;}
            if(!manual && ticks<180)PickleBurst(w,h,ticks/180f,true);
        }
    }
}
