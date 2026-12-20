using System.Collections.Generic;
using UnityEngine;

namespace ChudSelect
{
    // Local mix derived from fx.js and view.js. Delayed layers use the audio clock.
    public sealed class RatAudio
    {
        readonly Dictionary<string,AudioClip> clips = new Dictionary<string,AudioClip>();
        readonly AudioSource[] pool = new AudioSource[24];
        readonly double[] until = new double[24];
        readonly AudioSource tunnel, intake, pulse, breath;
        readonly bool owner;
        float miss,slam;
        bool crouched,descending,airDive;
        int airEntries;
        readonly string[] steel = { "edge1","edge2","edge3","edge4","edge5","edge6","edge7","edge8","edge9","edge10" };
        int available;
        bool secondBreath;
        readonly GameObject root;
        readonly System.Random random = new System.Random();
        static readonly string[] effects =
        {
            "clack","confirm","cough","cue","heartbeat","ignite","imp_deep","imp_heavy_firm",
            "k_step","misfire","rumble_short","snap","swish_soft","whoosh_med","whoosh_slow"
        };
        static readonly float[] beats = { .13f, .63f, 1.08f, 1.215f, 1.32f };
        int hits, combo;
        float jump, plunge, dig, erupt, whip, drag, exhale, misfire, channel, rush, crash, cough;
        float footPhase, nextFoot, nextHeart;
        bool withdrawing;
        RatCombat current;

        public RatAudio(Transform player,bool localOwner=true)
        {
            owner=localOwner;
            foreach(var key in effects)
            {
                var clip=Resources.Load<AudioClip>("RatAudio/"+key);
                if(clip) clips.Add(key,clip);
            }
            foreach (var clip in Resources.LoadAll<AudioClip>("DanielFoley")) clips.Add(clip.name,clip);
            root = new GameObject("Daniel audio");
            root.transform.SetParent(player,false);
            intake=Source(28);
            pulse=Source(32);
            breath=Source(48);
            pulse.loop=true;
            tunnel = Source(64);
            tunnel.loop=true;
            tunnel.volume=0;
            if(clips.TryGetValue("tunnel",out var bed)) tunnel.clip=bed;
            for (int i=0;i<pool.Length;i++) pool[i] = Source(128);
        }

        AudioSource Source(int priority)
        {
            var s = root.AddComponent<AudioSource>();
            s.playOnAwake = false;
            // Remote instances play at their replicated actor, with no HUD or internal sounds.
            s.spatialBlend=owner?0:1;
            s.dopplerLevel=0;
            s.rolloffMode=AudioRolloffMode.Linear;
            s.minDistance=2;
            s.maxDistance=26;
            s.priority = priority;
            return s;
        }

        void Private(string key,float gain,float pitch=1,float delay=0)
        {
            if(owner) Play(key,gain,pitch,delay);
        }

        void StartTrack(AudioSource source,string key,float volume)
        {
            if(!clips.TryGetValue(key,out var clip)) return;
            source.clip=clip;
            source.volume=volume;
            source.Play();
        }

        void Play(string key, float gain, float pitch=1, float delay=0, float pan=0)
        {
            if (!clips.TryGetValue(key,out var clip)) return;
            double now = AudioSettings.dspTime;
            for (int i=0;i<pool.Length;i++)
            {
                if (until[i] > now) continue;
                var s = pool[i];
                s.clip = clip;
                s.pitch = pitch;
                s.volume = gain*.52f;
                s.panStereo = pan;
                if (delay > 0) s.PlayScheduled(now+delay);
                else s.Play();
                until[i] = now+delay+clip.length/pitch+.02;
                return;
            }
        }

        // Draw without replacement. The last take sits at zero when a bag runs out.
        void Edge(int index)
        {
            int pick=available==0 ? random.Next(1,steel.Length) : random.Next(available);
            if(available==0) available=steel.Length;
            string key=steel[pick];
            steel[pick]=steel[--available];
            steel[available]=key;
            Play(key,.91f,.94f+.13f*(float)random.NextDouble(),0,index%2==0?.12f:-.12f);
        }

        void Light(RatNicotine n)
        {
            if (n.Drag > drag)
            {
                breath.Stop();
                Private("packet",.98f);
            }
            if (n.Drag>0)
            {
                float from = drag>0 ? RatNicotine.LightDuration-drag : 0;
                float to = RatNicotine.LightDuration-n.Drag;
                foreach (float beat in beats)
                    if (from<beat && to>=beat) Private("heartbeat",.46f);
                if(from<.55f && to>=.55f) Private("clack",.46f,1.18f);
                if(RatSmoke.Clicked(drag,n.Drag,RatSmoke.FirstStrike)) Play("wheel",.81f);
                if(RatSmoke.Clicked(drag,n.Drag,RatSmoke.SecondStrike)) Play("wheel",.93f,1.13f);
                const float cue = RatNicotine.IgniteAt-RatNicotine.Window;
                if (from<cue && to>=cue) Private("cue",1.04f);
            }
            if (n.Exhale>exhale)
            {
                Play("ignite",1.1f); Play("snap",.48f,.93f);
                Play("whoosh_slow",.55f,.87f,.06f); Play("rumble_short",.35f,.98f,.17f);
                Private("draw",.77f,.96f,.035f);
            }
            if (exhale>.36f && n.Exhale<=.36f && n.Channel==0 && n.Drag==0)
            {
                Private("swish_soft",.3f,.48f); Play("whoosh_slow",.19f,.5f,.11f);
            }
            if (n.Misfire>misfire || (channel>0 && n.Channel==0 && n.Rush==0))
            {
                Private("misfire",1); Play("clack",.43f,1.2f); Play("clack",.27f,1.54f,.143f);
            }
            drag=n.Drag; exhale=n.Exhale; misfire=n.Misfire;
        }

        void Rush(RatNicotine n)
        {
            if(n.Channel>channel)
            {
                breath.Stop();
                StartTrack(intake,"vacuum",.47f);
            }
            if(n.Channel==0 && channel>0) intake.Stop();
            if(n.Rush>rush)
            {
                breath.Stop();
                Play("surge",1.24f,n.ShortRush?1.12f:1);
                StartTrack(pulse,"pulse",0);
            }
            if(n.Rush>0)
                pulse.volume=(owner?.18f:.12f)*Mathf.Clamp01(n.Rush*4)*
                    Mathf.Clamp01(((n.ShortRush?5:10)-n.Rush)*4);
            else if(rush>0) pulse.Stop();
            if(n.Crash>crash) Play("collapse",.69f,.82f);
            if(n.Cough>cough) Play("cough",.65f,.95f);
            bool distress=n.Withdrawal && n.Drag==0 && n.Channel==0 && n.Rush==0 && n.Cough==0;
            if(!withdrawing && distress && owner)
            {
                StartTrack(breath,secondBreath?"rasp2":"rasp",.32f);
                secondBreath=!secondBreath;
            }
            if(!distress && withdrawing) breath.Stop();
            if(distress && (!withdrawing || Time.time>=nextHeart))
            {
                Private("heartbeat",withdrawing?.29f:.82f);
                nextHeart=Time.time+1;
            }
            withdrawing=n.Withdrawal;
            channel=n.Channel; rush=n.Rush; crash=n.Crash; cough=n.Cough;
        }

        public void Show(RatCombat k, float run,float stride)
        {
            if (current!=k)
            {
                current=k;
                combo=hits=0;
                jump=plunge=dig=erupt=whip=drag=exhale=misfire=channel=rush=crash=cough=0;
                withdrawing=false;
                slam=miss=0; airEntries=0; crouched=descending=airDive=false; nextFoot=0; pulse.Stop(); intake.Stop(); breath.Stop(); tunnel.Stop(); tunnel.volume=0;
                for(int i=0;i<pool.Length;i++) { pool[i].Stop(); until[i]=0; }
            }
            Light(k.N);
            Rush(k.N);
            if(k.Combo!=combo && k.Combo!=0) Play("swish_soft",.54f,1.35f);
            if(k.Miss>miss) Private("clack",.47f,.79f);
            miss=k.Miss;
            if(k.Whip>whip) Edge(k.SwingIndex);
            if(k.Hits>hits)
            {
                if(k.LastSkill=="Chomp")
                {
                    int stacks=k.ChompStacks;
                    Play("bite",1.18f,1.04f-.045f*stacks);
                    Play("crack",.65f+.07f*stacks,1.09f-.053f*stacks,.024f);
                    if(stacks==3) Play("imp_deep",.78f,.83f,.071f);
                }
                else if(k.LastSkill=="Slash")
                {
                    Play("contact",1.09f,.88f+.21f*(float)random.NextDouble(),.036f);
                    Private("snap",.58f,1.23f,.043f);
                }
                else Private("confirm",.68f);
            }
            if(k.Crouching!=crouched && k.SlamImpact==0 && k.Jump==0 && !k.Invincible)
                Private("swish_soft",.24f,k.Crouching?.76f:1.13f);
            if(k.Slamming && !descending) Play("whoosh_med",.72f,1.43f);
            if(k.SlamImpact>slam)
            {
                Play("imp_heavy_firm",1.1f,.62f);
                Play("collapse",.89f,1.32f,.023f);
                if(k.Stunned>0) Private("contact",.64f,.72f,.055f);
            }
            slam=k.SlamImpact;
            crouched=k.Crouching;
            descending=k.Slamming;
            bool entry=k.AirEntries!=airEntries;
            if(k.AirDive && !airDive) Play("whoosh_med",.66f,1.26f);
            if(k.Plunge>plunge || entry) Play("collapse",.93f);
            airEntries=k.AirEntries;
            airDive=k.AirDive;
            if (k.Dig>dig && tunnel.clip)
            {
                tunnel.pitch=k.Hyper?1.22f:.91f;
                tunnel.Play();
            }
            float soil=k.Hyper?.18f:Mathf.Lerp(.085f,.19f,Mathf.InverseLerp(.68f,2,k.Dig));
            tunnel.volume=Mathf.MoveTowards(tunnel.volume,soil*Mathf.Clamp01(k.Dig*7),Time.deltaTime*6);
            if(k.Dig==0 && tunnel.volume==0 && tunnel.isPlaying) tunnel.Stop();
            if (k.Erupt>erupt && k.Erupt>.15f) Play("upheaval",1.08f,k.Hyper?.88f:1);
            else if(dig>0 && k.Dig==0 && k.Erupt>0) Private("swish_soft",.38f,.72f);
            if (k.Jump>jump) { Play("whoosh_med",.42f,1.14f); Play("k_step",.32f,.74f); }
            if (!entry && jump>0 && k.Jump==0 && !k.Invincible && k.SlamImpact==0)
            {
                Play("imp_heavy_firm",.36f,.76f); Play("k_step",.49f,.91f);
            }
            // Sync to actual distance-based contacts, including slow lighting steps.
            float prev=footPhase;
            footPhase=stride;
            if (run>.15f && k.Jump==0 && !k.Invincible && k.N.Channel==0 && Time.time>=nextFoot &&
                (footPhase<prev || (prev<.5f && footPhase>=.5f)))
            {
                Play("k_step",(k.Crouching?.055f:k.Sprinting?.15f:.11f)*run,footPhase<.5f?1.62f:1.7f,0,footPhase<.5f?-.13f:.13f);
                nextFoot=Time.time+.095f;
            }
            jump=k.Jump; plunge=k.Plunge; dig=k.Dig; erupt=k.Erupt; whip=k.Whip; hits=k.Hits; combo=k.Combo;
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root);
        }
    }
}
