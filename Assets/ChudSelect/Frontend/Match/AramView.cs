using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    public sealed partial class OnlineArena
    {
        readonly AramMarket market=new AramMarket();
        readonly Transform[] pieces=new Transform[30];
        readonly LineRenderer[] bolts=new LineRenderer[30];
        readonly ParishPiece[] rigs=new ParishPiece[30];
        AramInventory inventory;
        AramAugmentFx augmentFx;
        Texture2D frameArt;
        readonly float[] pulse=new float[30];
        readonly int[] attacks=new int[30];
        // Wave units stay on screen briefly after death to play their fall.
        readonly float[] dying=new float[30];
        readonly bool[] standing=new bool[30];
        const float FallTime=.9f;
        public bool CloseMarket()
        {
            if(!market.Open || market.Opening)return false;
            market.Close();
            return true;
        }
        void BeginLane()
        {
            AramProps.Create(transform,"ford",0).transform.localPosition=Vector3.back*79;
            for(int i=0;i<30;i++)
            {
                var unit=battle.Units[i];
                int team=unit.Team;
                var t=pieces[i]=AramProps.Create(transform,unit.Champion,team).transform;
                t.localPosition=new Vector3(unit.X,0,unit.Z);
                t.localRotation=Quaternion.Euler(0,team*180,0);
                if(!unit.Structure){rigs[i]=t.GetComponent<ParishPiece>();rigs[i].autoAnimate=false;t.gameObject.SetActive(false);}
                var bolt=bolts[i]=new GameObject("Votive flame").AddComponent<LineRenderer>();
                bolt.transform.SetParent(transform,false);
                bolt.positionCount=2;
                bolt.numCapVertices=4;
                bolt.enabled=false;
                bolt.startColor=team==0?new Color(.12f,1,.82f):new Color(1,.43f,.08f);
                bolt.endColor=Color.white;
            }
            augmentFx=gameObject.AddComponent<AramAugmentFx>();
            augmentFx.Begin(battle);
            gameObject.AddComponent<AramWildlife>().Begin(battle);
            gameObject.AddComponent<ParishAir>().Begin(battle);
        }
        // Hide objectives in the camera boom, retaining their cast shadows.
        void ClearView(Vector3 focus)
        {
            Vector3 start=lens.transform.position;
            Vector3 axis=focus-start;
            for(int i=0;i<30;i++)
            {
                if(i>=6)continue;
                var t=pieces[i];
                Vector3 offset=t.position-start;
                float fraction=Clamp01(Vector2.Dot(new Vector2(offset.x,offset.z),new Vector2(axis.x,axis.z))/
                    Max(.01f,axis.x*axis.x+axis.z*axis.z));
                var gap=start+axis*fraction-t.position;
                bool hidden=gap.y<(6.6f) && gap.x*gap.x+gap.z*gap.z<(5);
                t.GetComponent<MeshRenderer>().shadowCastingMode=hidden?
                    UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly:UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }
        void RenderLane()
        {
            WaveAudio();
            if(augmentFx)augmentFx.material=stroke;
            for(int i=0;i<30;i++)
            {
                var p=battle.Units[i];
                var t=pieces[i];
                var bolt=bolts[i];
                bool live=p.Hp>0;
                if(!p.Structure)
                {
                    if(standing[i] && !live)dying[i]=FallTime;
                    standing[i]=live;
                    if(!live && dying[i]>0 && t.gameObject.activeSelf)
                    {
                        dying[i]-=Time.unscaledDeltaTime;
                        Fall(i,p,t,1-Max(0,dying[i])/FallTime);
                        bolt.enabled=false;
                        if(dying[i]>0)continue;
                    }
                }
                bool appeared=!t.gameObject.activeSelf;
                t.gameObject.SetActive(live);
                if(!live){bolt.enabled=false;continue;}
                if(attacks[i]!=p.Cast){attacks[i]=p.Cast;pulse[i]=.21f;}
                pulse[i]=Max(0,pulse[i]-Time.unscaledDeltaTime);
                if(!p.Structure)
                {
                    float emerging=SmoothStep(0,1,Clamp01(p.Respawn));
                    float rise=p.Team==0?1.53f:2.24f;
                    var point=new Vector3(p.X,p.Y-rise*emerging,p.Z);
                    rigs[i].Pose(Time.unscaledDeltaTime,p.Speed,pulse[i]/.21f);
                    t.position=appeared?point:Vector3.Lerp(t.position,point,1-Exp(-27*Time.unscaledDeltaTime));
                    t.rotation=Quaternion.Euler(-16*emerging,p.Yaw,0);
                    t.localScale=Vector3.one*(p.Reinforced?1.45f:1);
                }
                bolt.enabled=false;
                bool aiming=p.Structure && p.Command>0;
                if(!aiming && pulse[i]<=0)continue;
                var q=p.Command<0?battle.Units[-p.Command-1]:battle.Players.Find(v=>v.Id==p.Command);
                if(q==null)continue;
                bolt.enabled=true;
                bolt.sharedMaterial=stroke;
                bolt.startWidth=pulse[i]*(p.Structure?1.1f:.42f);
                bolt.endWidth=.02f;
                if(p.Structure)
                {
                    Color beam=p.Team==battle.Me.Team?Ally:Enemy;
                    beam.a=pulse[i]>0 || tracking[i]?1:.48f;
                    bolt.startColor=beam;
                    bolt.endColor=pulse[i]>0?Color.white:beam;
                    bolt.endWidth=tracking[i]?.045f:.022f;
                    bolt.startWidth+=bolt.endWidth;
                }
                bolt.SetPosition(0,t.position+Vector3.up*(p.Structure?4.2f:1));
                bolt.SetPosition(1,new Vector3(q.X,q.Y+1,q.Z));
            }
        }
        // Chuddle flips onto his shell with curled legs and sinks into the ground.
        // The brick knight topples forward. Both fade into the road at the end.
        void Fall(int i,BattlePlayer p,Transform t,float k)
        {
            bool crab=p.Champion=="chuddle";
            rigs[i].Pose(Time.unscaledDeltaTime,0,0,Clamp01(k*2.2f));
            float flip=SmoothStep(0,1,Clamp01(k*2.4f));
            float sink=SmoothStep(0,1,Clamp01((k-.45f)/.55f));
            float hop=crab?Sin(Clamp01(k*2.4f)*PI)*.45f:0;
            t.position=new Vector3(t.position.x,p.Y+hop-sink*(crab?1.1f:1.6f),t.position.z);
            t.rotation=crab?Quaternion.Euler(0,p.Yaw,172*flip):Quaternion.Euler(84*flip,p.Yaw,0);
            t.localScale=Vector3.one*(p.Reinforced?1.45f:1)*(1-.25f*sink);
        }
        void LaneHud(float w,float h,float scale)
        {
            var me=battle.Me;
            // Reserve the score, objective and warning bands before stacking world labels.
            nameplates.Add(new Rect(0,0,w,56));
            if(inSights)nameplates.Add(new Rect(w/2-119,80,238,35));
            for(int i=0;i<30;i++)
            {
                var t=pieces[i];
                if(!t.gameObject.activeSelf || i<6 && t.GetComponent<MeshRenderer>().shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)continue;
                var u=battle.Units[i];
                bool big=u.Structure;
                if(!big && (u.Respawn>.35f || u.Hp<=0))continue;
                var pos=lens.WorldToScreenPoint(t.position+Vector3.up*(u.Structure?(u.Champion=="nexus"?5.4f:6.5f):(u.Team==0?1.75f:2.27f)*(u.Reinforced?1.45f:1)));
                if(pos.z<1 || pos.z>(big?39:27))continue;
                float x=pos.x/scale,y=h-pos.y/scale;
                if(y<52 || y>h-40)continue;
                if(big)
                {
                    Rect box=new Rect(x-70,y-23,140,35);
                    for(int j=0;j<nameplates.Count;j++)
                    {
                        if(!box.Overlaps(nameplates[j]))continue;
                        box.y=nameplates[j].yMax+2;
                        j=-1;
                    }
                    nameplates.Add(box);
                    y=box.y+23;
                }
                var tint=u.Team==me.Team?Ally:Enemy;
                float width=big?132:32;
                if(big)
                {
                    RatHud.Stamp(0,x-89,y-24,178,34,Slate);
                    string title=u.Champion=="nexus"?"Nexus":Abs(u.Z)>45?"Inhibitor":"Outer tower";
                    Caption(x,y-21,width+13,title+"   "+(battle.Locked(u)?"Sealed":CeilToInt(u.Hp).ToString()),Parchment,12);
                }
                Box(x,y,width+6,big?10:6,Ink);
                float hp=width*Clamp01(u.Hp/u.MaxHp);
                Box(x-width*.5f+hp*.5f,y+2,hp,big?6:2,tint);
                if(big)
                {
                    Jewel(x-width/2-3,y+5,11,tint);
                    Jewel(x+width/2+3,y+5,11,tint);
                    for(int n=1;n<5;n++)Box(x+width*(.2f*n-.5f),y+2,1,6,Slate);
                }
            }
            damageBursts.Units(battle,lens,w,h,scale);
            TopStrip(w,h,scale,me);
            if(augmentFx)augmentFx.Toast(w);
        }
    }
}
