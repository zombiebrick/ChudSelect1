using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    public sealed partial class OnlineArena
    {
        readonly AudioSource[] cannon=new AudioSource[6];
        readonly bool[] tracking=new bool[6];
        AudioSource alarm;
        AudioClip warning,blast,coin;
        int purchases,blessings,lastCue;
        AudioClip strike,rumble,clack,wood,glint,grip,crack,heartbeat;
        float nextHeartbeat;
        bool wasOpen;
        void Feedback(BattlePlayer p)
        {
            float t=Time.unscaledTime;
            CombatFeedback(p,t);
            if(p.Hp>0)
            {
                if(p.Hp<p.MaxHp*.23f && !market.Open && t>=nextHeartbeat)
                {
                    alarm.PlayOneShot(heartbeat,.23f);
                    nextHeartbeat=t+1.42f;
                }
            }
            if(wasOpen!=market.Open)alarm.PlayOneShot(wood,market.Open?.27f:.15f);
            if(market.UiCue!=lastCue)
            {
                if(market.UiCue>lastCue)alarm.PlayOneShot(clack,.21f);
                else alarm.PlayOneShot(strike,.18f);
                lastCue=market.UiCue;
            }
            if(p.Augments.Count>blessings)alarm.PlayOneShot(glint,.40f);
            blessings=p.Augments.Count;
            wasOpen=market.Open;
        }
        bool inSights;

        void ArmSentries()
        {
            warning=ParishAssets.Sound("Tocsin");
            blast=ParishAssets.Sound("Bombard");
            coin=ParishAssets.Sound("Purse");
            strike=Resources.Load<AudioClip>("RatAudio/imp_heavy_firm");
            rumble=Resources.Load<AudioClip>("RatAudio/boom_med");
            clack=ParishAssets.Sound("Latch");
            wood=ParishAssets.Sound("Ledger");
            glint=ParishAssets.Sound("Vow");
            grip=Resources.Load<AudioClip>("RatAudio/stretch");
            crack=ParishAssets.Sound("Iron");
            heartbeat=Resources.Load<AudioClip>("RatAudio/heartbeat");
            alarm=gameObject.AddComponent<AudioSource>();
            alarm.playOnAwake=false;
            PrepareCombatFoley();
            if(!battle.Lane)return;
            for(int i=0;i<6;i++)
            {
                var a=cannon[i]=pieces[i].gameObject.AddComponent<AudioSource>();
                a.playOnAwake=false;a.spatialBlend=1;a.minDistance=10;a.maxDistance=53;
                a.rolloffMode=AudioRolloffMode.Linear;a.dopplerLevel=0;
                a.pitch=i%3==2?.76f:1;
            }
        }
        void Sentries()
        {
            inSights=false;
            var me=battle.Me;
            Feedback(me);
            if(me.Purchases!=purchases)
            {
                alarm.PlayOneShot(clack,.11f);
                alarm.PlayOneShot(coin,.52f);
                purchases=me.Purchases;
            }
            if(!battle.Lane)return;
            var nearest=battle.Objective(1-me.Team);
            for(int i=0;i<6;i++)
            {
                var p=battle.Units[i];
                if(p.Hp>0 && p.Team!=me.Team && Abs(p.Z-me.Z)<Abs(nearest.Z-me.Z))nearest=p;
                bool locked=p.Hp>0 && p.Command==me.Id && me.Hp>0;
                if(locked && !tracking[i])alarm.PlayOneShot(warning,.75f);
                tracking[i]=locked;
                inSights|=locked;
                if(p.Cast!=attacks[i])
                {
                    var source=cannon[i];
                    source.pitch=(i%3==2?.79f:1)+.04f*Sin(p.Cast*1.71f+i);
                    source.PlayOneShot(blast,.69f);
                    source.PlayOneShot(rumble,.36f);
                }
            }
            district.Sentry(me,nearest);
        }
    }
}
