using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    public sealed partial class OnlineArena
    {
        // Each lane channel owns one spatial voice. A synchronized wave can contribute
        // at most one swing and one delayed contact, regardless of minion count.
        sealed class LaneVoice
        {
            readonly AudioSource source;
            float next;
            int sequence;

            public LaneVoice(Transform parent,string name,int priority,float range)
            {
                var child=new GameObject(name);
                child.transform.SetParent(parent,false);
                source=child.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.spatialBlend=1;
                source.dopplerLevel=0;
                source.rolloffMode=AudioRolloffMode.Linear;
                source.minDistance=9;
                source.maxDistance=range;
                source.priority=priority;
                source.reverbZoneMix=.35f;
            }

            public bool Play(BattlePlayer p,AudioClip clip,float gain,float pitch,float spacing,float delay=0,bool replace=false)
            {
                float now=Time.unscaledTime;
                if(!clip || !replace && (now<next || source.isPlaying))return false;
                if(replace)source.Stop();
                next=now+spacing;
                source.transform.position=new Vector3(p.X,p.Structure?2f:.9f,p.Z);
                source.clip=clip;
                source.pitch=pitch+.065f*Sin(++sequence*2.4f+p.Id);
                source.volume=gain;
                if(delay>0)source.PlayDelayed(delay);
                else source.Play();
                return true;
            }
        }

        LaneVoice skirmish,contactVoice,fallVoice;
        AudioClip clawRush,bladeRush,shellHit,brickHit,wallHit,shellFall,brickFall,towerFall,heroFall;
        readonly float[] laneHealth=new float[30];
        readonly Dictionary<BattlePlayer,int> falls=new Dictionary<BattlePlayer,int>();
        int localContacts;
        bool listening;

        void PrepareLaneVoices()
        {
            skirmish=new LaneVoice(transform,"Wave • swing",205,29);
            contactVoice=new LaneVoice(transform,"Wave • contact",190,33);
            fallVoice=new LaneVoice(transform,"Wave • collapse",135,43);
            clawRush=Resources.Load<AudioClip>("RatAudio/swish_soft");
            bladeRush=Resources.Load<AudioClip>("BriarAudio/Miss01");
            shellHit=Resources.Load<AudioClip>("RatAudio/wood");
            brickHit=Resources.Load<AudioClip>("BriarContact");
            wallHit=Resources.Load<AudioClip>("RatAudio/imp_deep");
            shellFall=Resources.Load<AudioClip>("BriarCrack");
            brickFall=Resources.Load<AudioClip>("DanielFoley/collapse");
            towerFall=Resources.Load<AudioClip>("BriarFracture");
            heroFall=Resources.Load<AudioClip>("RatAudio/rumble_short");
        }

        static float HearingDistance(BattlePlayer a,BattlePlayer b)
        {
            float x=a.X-b.X,z=a.Z-b.Z;
            return x*x+z*z;
        }

        // Sample before RenderLane advances attacks[]. This consumes the same state on
        // host and guests. Only the listener's own proximity affects the mix.
        void WaveAudio()
        {
            if(skirmish==null)PrepareLaneVoices();
            var me=battle.Me;
            bool audible=listening && battle.Ready && !market.Opening && Application.isFocused;
            listening=battle.Ready;
            bool localHit=localContacts!=me.Hits;
            localContacts=me.Hits;
            BattlePlayer swing=null,impact=null,fallen=null;
            float swingRange=19*19,impactRange=24*24;
            int rank=0;
            float fallDistance=0;
            foreach(var hero in battle.Players)
            {
                if(falls.TryGetValue(hero,out var prior) && hero.Deaths>prior)
                {
                    float d=HearingDistance(me,hero);
                    if(d<32*32 && (fallen==null || d<fallDistance))
                    {
                        fallen=hero;
                        rank=3;
                        fallDistance=d;
                    }
                }
                falls[hero]=hero.Deaths;
            }
            for(int i=0;i<battle.Units.Count;i++)
            {
                var unit=battle.Units[i];
                float before=laneHealth[i];
                laneHealth[i]=unit.Hp;
                if(!audible || before<=0 || unit.Respawn>0)continue;
                float d=HearingDistance(me,unit);
                if(unit.Hp<=0)
                {
                    int deathRank=unit.Structure?2:1;
                    if(d<(unit.Structure?34*34:21*21) && (deathRank>rank || deathRank==rank && d<fallDistance))
                    {
                        fallen=unit;
                        rank=deathRank;
                        fallDistance=d;
                    }
                    continue;
                }
                if(!unit.Structure && unit.Cast!=attacks[i] && d<swingRange)
                {
                    swing=unit;
                    swingRange=d;
                }
                // Ignore periodic damage and leave local melee confirmation to Feedback.
                if(before-unit.Hp<9 || localHit && !unit.Structure || d>24*24)continue;
                float priority=unit.Structure?d*.28f:d;
                if(priority<impactRange)
                {
                    impact=unit;
                    impactRange=priority;
                }
            }
            if(!audible)return;
            if(fallen!=null)
            {
                if(rank>=2)
                {
                    fallVoice.Play(fallen,rank==3?heroFall:towerFall,fallen==me?.37f:.25f,.86f,.6f,0,true);
                    return;
                }
                if(fallVoice.Play(fallen,fallen.Team==0?shellFall:brickFall,.107f,.97f,.36f))return;
            }
            bool whoosh=swing!=null && !localHit && skirmish.Play(swing,swing.Team==0?clawRush:bladeRush,
                swing.Team==0?.125f:.088f,swing.Reinforced?.83f:1.11f,.24f);
            if(impact!=null)
            {
                bool wall=impact.Structure;
                contactVoice.Play(impact,wall?wallHit:impact.Team==0?shellHit:brickHit,
                    wall?(localHit?.087f:.16f):.119f,wall?.94f:1.08f,wall?.35f:.20f,whoosh?.072f:0);
            }
        }
    }
}
