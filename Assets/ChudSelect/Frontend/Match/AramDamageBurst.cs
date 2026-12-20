using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    public sealed partial class OnlineArena
    {
        readonly AramDamageBurst damageBursts=new AramDamageBurst();
    }

    // One readout per target. Repainting a snapshot never repeats its impact.
    sealed class AramDamageBurst
    {
        static readonly Color Physical=new Color32(211,143,86,255);
        static readonly Color Magic=new Color32(81,166,255,255);
        static readonly Color Poison=new Color32(122,236,78,255);
        static readonly Color Burn=new Color32(255,73,61,255);
        static readonly Color Outline=new Color32(4,10,22,255);
        static Texture2D flare;
        static Font font;
        GUIStyle label;
        int previousHits;
        float lastContact=-10,lastSeen=-10;

        sealed class Readout
        {
            public float Hp,MaxHp,Seen=-10;
            public int Serial,DamageSerial;
            public float Pending,Flush;
            public DamageKind TickKind;
            public readonly Hit[] Hits=new Hit[3];
        }

        struct Hit
        {
            public float Start,Value;
            public string Digits,Bonus;
            public DamageKind Kind;
            public bool Heavy;
        }

        readonly Dictionary<BattlePlayer,Readout> targets=new Dictionary<BattlePlayer,Readout>();
        Readout Sample(BattlePlayer p,bool visible)
        {
            if(!targets.TryGetValue(p,out var target))
                targets.Add(p,target=new Readout());
            float now=Time.unscaledTime;
            if(!visible || now-target.Seen>.22f || target.Hp<=0 && p.Hp>0)
                {target.Serial=0;target.Pending=0;}
            else if(p.DamageSerial!=target.DamageSerial)
            {
                if(p.LastKind==DamageKind.Burn || p.LastKind==DamageKind.Poison)
                {
                    if(target.Pending==0)target.Flush=now+.24f;
                    target.Pending+=p.LastDamage;
                    target.TickKind=p.LastKind;
                }
                else Push(target,p.LastDamage,p.LastMagicBonus,p.LastKind,p.LastHeavy,now);
            }
            else if(p.DamageSerial==0 && target.MaxHp==p.MaxHp && target.Hp>p.Hp)
                Push(target,target.Hp-p.Hp,0,DamageKind.Physical,false,now);

            if(target.Pending>0 && now>=target.Flush)
            {
                Push(target,target.Pending,0,target.TickKind,false,now);
                target.Pending=0;
            }
            target.DamageSerial=p.DamageSerial;
            target.Hp=p.Hp;
            target.MaxHp=p.MaxHp;
            target.Seen=now;
            return target;
        }

        static string Digits(float amount)=>Max(1,RoundToInt(amount)).ToString();

        static void Push(Readout target,float value,float bonus,DamageKind kind,bool heavy,float now)
        {
            if(value<=0 && bonus<=0)return;
            if(value<=0){value=bonus;bonus=0;kind=DamageKind.Magic;}
            target.Hits[target.Serial++%target.Hits.Length]=new Hit{
                Digits=Digits(value),Value=value,Start=now,Kind=kind,Heavy=heavy,
                Bonus=bonus>0?"+"+Digits(bonus):null
            };
        }

        public void Hitmarker(BattlePlayer me,float w,float h)
        {
            float now=Time.unscaledTime;
            if(now-lastSeen>.22f || me.Hits<previousHits)lastContact=-10;
            else if(me.Hits>previousHits)lastContact=now;
            previousHits=me.Hits;
            lastSeen=now;
            float t=(now-lastContact)/.19f;
            if(t>=1)return;
            var matrix=GUI.matrix;
            var color=GUI.color;
            var center=new Vector2(w*CombatHud.Centre,h*CombatHud.Centre);
            float alpha=1-SmoothStep(0,1,InverseLerp(.24f,1,t));
            float gap=9+9*Exp(-14*t)+4*t;
            for(int i=0;i<4;i++)
            {
                GUI.matrix=matrix*Matrix4x4.Translate(center)*Matrix4x4.Rotate(Quaternion.Euler(0,0,45+90*i));
                GUI.color=new Color(0,0,0,.85f*alpha);
                GUI.DrawTexture(new Rect(gap-1,-2.5f,13,5),Texture2D.whiteTexture);
                GUI.color=new Color(1,1,.94f,alpha);
                GUI.DrawTexture(new Rect(gap,-1.25f,11,2.5f),Texture2D.whiteTexture);
            }
            GUI.matrix=matrix;
            GUI.color=color;
        }
        public void DrawHero(BattleActor actor,float u,float v)
        {
            var t=Sample(actor.State,true);
            // The plate itself is clamped at the viewport edge. Flip the label
            // inwards as well, including the wider hits on the practice target.
            float width=Screen.width/Min(Screen.width/1140f,Screen.height/660f);
            float side=u>width-220?-1:1;
            Draw(t,u+side*112,v+5,1,side);
        }

        public void Units(SharedBattle battle,Camera lens,float w,float h,float scale)
        {
            foreach(var p in battle.Units)
            {
                if(p.Team==battle.Me.Team)continue;
                float height=p.Structure?4.3f:(p.Team==0?1.75f:2.27f)*(p.Reinforced?1.45f:1);
                Vector3 pos=lens.WorldToScreenPoint(new Vector3(p.X,height,p.Z));
                float x=pos.x/scale,y=h-pos.y/scale;
                bool visible=pos.z>1 && pos.z<(p.Structure?39:27) && x>=0 && x<=w && y>54 && y<h-60;
                var t=Sample(p,visible);
                if(visible && t.Serial>0)
                    Draw(t,x+((p.Id&1)==0?-17:17),y-12,p.Structure?.87f:.69f);
            }
        }

        void Draw(Readout t,float x,float y,float scale,float side=1)
        {
            if(t.Serial==0)return;
            float screenWidth=Screen.width/Min(Screen.width/1140f,Screen.height/660f);
            float limit=Screen.height/Min(Screen.width/1140f,Screen.height/660f)-48;
            float direction=y<210?1:-1;
            float next=direction>0?66:limit;
            for(int i=0;i<Min(t.Serial,t.Hits.Length);i++)
            {
                int index=t.Serial-1-i;
                var hit=t.Hits[index%t.Hits.Length];
                float age=(Time.unscaledTime-hit.Start)/(hit.Heavy?1.03f:.76f);
                if(age>=1)continue;
                if(label==null)
                {
                    if(!font)font=Font.CreateDynamicFontFromOSFont(new[]{"Arial Black","Impact","Arial"},36);
                    label=new GUIStyle{font=font,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=false};
                    if(!flare)flare=Resources.Load<Texture2D>("CombatArt/Brushwork");
                }
                bool tick=hit.Kind==DamageKind.Poison || hit.Kind==DamageKind.Burn;
                float peak=hit.Heavy?1.63f:1.24f;
                float pop=age<.075f?Lerp(.87f,peak,age/.075f):Lerp(peak,1,SmoothStep(0,1,(age-.075f)*5));
                float strength=hit.Heavy?1.56f:tick?.77f:Lerp(.91f,1.13f,InverseLerp(30,350,hit.Value));
                float size=scale*pop*strength;
                float lift=scale*(46*age+13*(1-Exp(-10*age)));
                float shift=side*scale*(14+22*age+(hit.Heavy?26:0));
                float alpha=1-SmoothStep(0,1,InverseLerp(.60f,1,age));
                Color tint=hit.Kind switch {
                    DamageKind.Magic=>Magic, DamageKind.True=>Color.white,
                    DamageKind.Burn=>Burn, DamageKind.Poison=>Poison, _=>Physical
                };
                float extra=hit.Bonus==null?0:27*size;
                float cy=direction>0?Max(y+lift,next+17*size):Min(y-lift,next-17*size-extra);
                next=cy+direction*(17*size+3)+(direction>0?extra:0);
                float cx=x+shift;
                if(hit.Heavy)cx+=Sin(age*101)*7*Max(0,1-age*5);
                Number(cx,cy,size,alpha,hit.Digits,tint,screenWidth,!tick || hit.Heavy);
                if(hit.Bonus!=null)Number(cx,cy+extra,size*.74f,alpha,hit.Bonus,Magic,screenWidth,false);
            }
        }

        void Number(float x,float y,float size,float alpha,string digits,Color tint,float screenWidth,bool shard)
        {
            Color saved=GUI.color;
            Color dark=Outline;dark.a=alpha;
            tint.a=alpha;
            label.fontSize=Max(12,RoundToInt(size*31));
            float width=label.CalcSize(new GUIContent(digits)).x;
            float side=size*32;
            x=Clamp(x,width*.5f+(shard?side:0)+6,screenWidth-width*.5f-6);
            if(shard)
            {
                Rect burst=new Rect(x-width/2-side+.13f*side,y-side*.63f,side,side);
                GUI.color=dark;
                GUI.DrawTextureWithTexCoords(new Rect(burst.x-2*size,burst.y-size,side+4*size,side+7*size),flare,new Rect(.25f,.25f,.25f,.25f));
                GUI.color=tint;GUI.DrawTextureWithTexCoords(burst,flare,new Rect(.25f,.25f,.25f,.25f));
            }
            GUI.color=Color.white;
            label.normal.textColor=dark;
            var rect=new Rect(x-width*.5f-8,y-side,width+16,side*2);
            GUI.Label(new Rect(rect.x,rect.y+4*size,rect.width,rect.height),digits,label);
            for(int i=0;i<8;i++)
            {
                float angle=i*PI/4;
                GUI.Label(new Rect(rect.x+Cos(angle)*2*size,rect.y+Sin(angle)*2*size,rect.width,rect.height),digits,label);
            }
            label.normal.textColor=tint;
            GUI.Label(rect,digits,label);
            GUI.color=saved;
        }

    }
}
