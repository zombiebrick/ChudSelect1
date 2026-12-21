using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    // Presentation of augment procs. The host packs a 7-bit signal (serial and slot)
    // into each progress record, so guests and the host show the same moments.
    // Rings and pillars come from a fixed pool; nothing is allocated per proc.
    public sealed class AramAugmentFx : MonoBehaviour
    {
        const int Pool=12,Segments=40;
        SharedBattle battle;
        // The arena creates its stroke material after the lane, so it is handed over each frame.
        internal Material material;
        readonly LineRenderer[] rings=new LineRenderer[Pool],pillars=new LineRenderer[Pool];
        readonly float[] age=new float[Pool];
        readonly Vector3[] origin=new Vector3[Pool];
        readonly float[] radius=new float[Pool];
        readonly Color[] tint=new Color[Pool];
        readonly bool[] tall=new bool[Pool];
        readonly int[] seen=new int[8];
        readonly int[] ids=new int[8];
        readonly Vector3[] circle=new Vector3[Segments];
        int next;
        AramCard toast;
        static GUIStyle style;
        float toastAt=-10;

        public void Begin(SharedBattle battle)
        {
            this.battle=battle;
            for(int i=0;i<Pool;i++)
            {
                rings[i]=Line("Augment ring",Segments,true);
                pillars[i]=Line("Augment pillar",2,false);
                age[i]=-1;
            }
            for(int i=0;i<ids.Length;i++)ids[i]=int.MinValue;
        }

        LineRenderer Line(string name,int count,bool loop)
        {
            var line=new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(transform,false);
            line.useWorldSpace=true;
            line.positionCount=count;
            line.loop=loop;
            line.numCapVertices=2;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows=false;
            line.enabled=false;
            return line;
        }

        static float Reach(AugmentKind kind)=>kind switch{
            AugmentKind.ChaosEngine=>4.5f, AugmentKind.Shockwave=>4, AugmentKind.Starfall=>4,
            AugmentKind.ChainReaction=>6, AugmentKind.PhoenixRite=>5, AugmentKind.Ricochet=>5, _=>1.6f};

        void Spawn(BattlePlayer p,AramCard card)
        {
            int i=next;next=(next+1)%Pool;
            age[i]=0;
            origin[i]=new Vector3(p.X,p.Y+.15f,p.Z);
            radius[i]=Reach(card.Kind);
            tint[i]=AramMarket.RarityColor(card.Rarity);
            tall[i]=card.Rarity!=AugmentRarity.Silver;
            if(!material)return;
            rings[i].sharedMaterial=pillars[i].sharedMaterial=material;
            rings[i].enabled=true;
            pillars[i].enabled=tall[i];
        }

        void LateUpdate()
        {
            if(battle==null)return;
            int n=0;
            foreach(var p in battle.Players)
            {
                if(p.Build==null || n>=seen.Length)continue;
                int signal=p.Augments.Signal;
                if(ids[n]!=p.Id){ids[n]=p.Id;seen[n]=signal;}
                if(signal!=seen[n])
                {
                    seen[n]=signal;
                    var card=p.Augments.Owned(signal&7);
                    if(card!=null && p.Hp>0)
                    {
                        Spawn(p,card);
                        if(p==battle.Me){toast=card;toastAt=Time.unscaledTime;}
                    }
                }
                n++;
            }
            float dt=Time.unscaledDeltaTime;
            for(int i=0;i<Pool;i++)
            {
                if(age[i]<0)continue;
                age[i]+=dt;
                float t=age[i]/.7f;
                if(t>=1){age[i]=-1;rings[i].enabled=pillars[i].enabled=false;continue;}
                float e=1-Pow(1-t,3);
                float r=Lerp(.4f,radius[i],e);
                for(int k=0;k<Segments;k++)
                {
                    float a=k*2*PI/Segments;
                    circle[k]=origin[i]+new Vector3(Cos(a)*r,0,Sin(a)*r);
                }
                rings[i].SetPositions(circle);
                var c=tint[i];c.a=1-t;
                rings[i].startColor=rings[i].endColor=c;
                rings[i].widthMultiplier=Lerp(.32f,.04f,t);
                if(tall[i])
                {
                    pillars[i].SetPosition(0,origin[i]);
                    pillars[i].SetPosition(1,origin[i]+Vector3.up*Lerp(1,5.5f,e));
                    pillars[i].startColor=c;
                    pillars[i].endColor=new Color(1,1,1,0);
                    pillars[i].widthMultiplier=Lerp(.9f,.1f,t);
                }
            }
        }

        // Compact proc banner under the score strip for the local player.
        public void Toast(float w)
        {
            if(toast==null || Event.current.type!=EventType.Repaint)return;
            float t=(Time.unscaledTime-toastAt)/1.6f;
            if(t>=1)return;
            float a=Clamp01(Min(t*8,(1-t)*4));
            var tintColor=AramMarket.RarityColor(toast.Rarity);
            var saved=GUI.color;
            var box=new Rect(w/2-118,96-8*(1-a),236,40);
            GUI.color=new Color(0,0,0,.66f*a);
            GUI.DrawTexture(box,Texture2D.whiteTexture);
            GUI.color=new Color(tintColor.r,tintColor.g,tintColor.b,a);
            GUI.DrawTexture(new Rect(box.x,box.yMax-2,box.width,2),Texture2D.whiteTexture);
            GUI.color=saved;
            AramMarket.AugmentIcon(new Rect(box.x+4,box.y+4,32,32),toast,a);
            style??=new GUIStyle(GUI.skin.label){fontSize=14,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
            style.normal.textColor=new Color(1,.96f,.88f,a);
            GUI.Label(new Rect(box.x+44,box.y,box.width-48,box.height),toast.Name.ToUpperInvariant(),style);
            GUI.color=saved;
        }
    }
}
