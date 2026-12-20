using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using ChudSelect.Champions.Broccosloan;

namespace ChudSelect.Frontend
{
    public sealed partial class OnlineArena
    {
        // Observable presentation counters. Replicas never emit a cue for a raw button press.
        public int CombatWindups {get;private set;}
        public int CombatContacts {get;private set;}
        public int ControlFreezes {get;private set;}
        public int ControlResumes {get;private set;}
        public int SloanReadyCues {get;private set;}

        sealed class CombatVoice
        {
            public AudioSource motion,impact;
            public int cast,hits,slot,contactSlot;
            public float contactAt=-1,earliest,q;
            public bool alive,stunned,rooted,warden;
        }
        readonly Dictionary<int,CombatVoice> combatVoices=new Dictionary<int,CombatVoice>();
        AudioClip ratContact,ratBite,packet,draw,tunnel,grind,weight,soft,hard,pop,pages,
            firm,turn,release,ice,snap,slide;

        void PrepareCombatFoley()
        {
            AudioClip Clip(string key)=>Resources.Load<AudioClip>(key);
            ratContact=Clip("DanielFoley/contact");
            ratBite=Clip("DanielFoley/bite");
            packet=Clip("DanielFoley/packet");
            draw=Clip("DanielFoley/draw");
            tunnel=Clip("DanielFoley/upheaval");
            grind=Clip("DanielFoley/crack");
            weight=Clip("RatAudio/imp_deep");
            firm=Clip("RatAudio/imp_med");
            hard=Clip("RatAudio/swish_hard");
            soft=Clip("RatAudio/swish_soft");
            pop=Clip("RatAudio/pop_big_out");
            ice=Clip("RatAudio/glass");
            snap=Clip("RatAudio/snap");
            slide=Clip("RatAudio/shutter");
            release=Clip("RatAudio/rwhoosh");
            turn=Clip("RatAudio/wood");
            pages=Clip("RatAudio/scissors");
        }

        static AudioSource CombatChannel(Transform body,bool local,int priority)
        {
            var emitter=body.gameObject.AddComponent<AudioSource>();
            emitter.playOnAwake=false;
            emitter.dopplerLevel=0;
            emitter.priority=local?priority:priority+65;
            emitter.spatialBlend=local?0:1;
            emitter.minDistance=6;
            emitter.maxDistance=34;
            emitter.rolloffMode=AudioRolloffMode.Linear;
            emitter.volume=local?1:.43f;
            return emitter;
        }

        // Hero rigs already play their own swing, vocal and spell clips. The
        // preparation layer is a separate sound of the hand, armour or weapon.
        void Windup(AudioSource source,string hero,int slot)
        {
            bool basic=slot==5;
            switch(hero)
            {
                case "boss":
                    source.PlayOneShot(basic?hard:grind,basic?.41f:.71f);
                    if(!basic)source.PlayOneShot(release,.53f);
                    break;
                case "rat":
                    source.PlayOneShot(slot==1?draw:slot==2?grip:slot==3?packet:slot==4?release:slide,basic?.15f:.25f);
                    break;
                case "burger":
                    source.PlayOneShot(slot==2?hard:slot==3?slide:packet,basic?.22f:.27f);
                    if(basic || slot==4)source.PlayOneShot(soft,.14f);
                    break;
                case "crab":
                    source.PlayOneShot(slot==3?wood:pages,.23f);
                    source.PlayOneShot(slot==4?release:soft,basic?.22f:.28f);
                    break;
                case "pickle":
                    // BriarEffects handles the entire basic swing at release.
                    if(!basic)SloanMix.Play(source,slot==2?"Stretch":slot==3?"Air":"Cast",.16f);
                    break;
            }
        }
        void Contact(AudioSource source,string hero,int slot)
        {
            bool basic=slot==5;
            switch(hero)
            {
                case "boss":
                    source.PlayOneShot(basic?firm:weight,basic?.61f:.83f);
                    source.PlayOneShot(basic?snap:strike,.45f);
                    break;
                case "rat":
                    source.PlayOneShot(slot==1?ratBite:slot==2?tunnel:ratContact,basic?.34f:.49f);
                    source.PlayOneShot(basic?firm:grind,.19f);
                    break;
                case "burger":
                    source.PlayOneShot(slot==2?strike:pop,.33f);
                    source.PlayOneShot(basic?turn:firm,.21f);
                    break;
                case "crab":
                    source.PlayOneShot(ice,basic?.15f:.24f);
                    source.PlayOneShot(slot==4?weight:firm,.28f);
                    break;
                case "pickle":
                    if(basic)break; // BattleActor.ConfirmHit owns basic contact.
                    SloanMix.Play(source,"Crack",.26f);
                    SloanMix.Play(source,"Firm",.18f);
                    break;
            }
        }
        void ControlEdges(BattlePlayer p,CombatVoice voice)
        {
            if(p.Stun>0 && !voice.stunned)
            {
                alarm.PlayOneShot(strike,.39f);
                alarm.PlayOneShot(ice,.26f);
                ControlFreezes++;
            }
            if(p.RootTicks>0 && !voice.rooted)alarm.PlayOneShot(grip,.32f);
            if(p.Stun<=0 && voice.stunned)
            {
                alarm.PlayOneShot(snap,.24f);
                alarm.PlayOneShot(release,.17f);
                ControlResumes++;
            }
            if(p.Champion=="pickle" && p.Life<=0 && !voice.warden && voice.q>0 && p.Cd[1]<=0)
            {
                SloanMix.Play(alarm,"Ready",.105f);
                SloanReadyCues++;
            }
        }

        void CombatFeedback(BattlePlayer me,float now)
        {
            foreach(var actor in actors)
            {
                var p=actor.State;
                if(p.Champion=="dummy")continue;
                bool local=p.Id==me.Id;
                if(!combatVoices.TryGetValue(p.Id,out var voice) || !voice.motion || voice.motion.transform!=actor.Body)
                {
                    // Baseline a new actor from its current snapshot. Never replay history.
                    voice=new CombatVoice{cast=p.Cast,hits=p.Hits,
                        motion=CombatChannel(actor.Body,local,104),impact=CombatChannel(actor.Body,local,94)};
                    combatVoices[p.Id]=voice;
                }
                bool alive=p.Hp>0;
                if(alive && voice.alive)
                {
                    if(local)ControlEdges(p,voice);
                    bool audible=local || (actor.Position-lens.transform.position).sqrMagnitude<34*34;
                    bool cast=p.Cast>voice.cast && p.Skill>0;
                    if(cast)
                    {
                        voice.slot=p.Skill;
                        if(audible && p.Champion!="kaiser")
                        {
                            voice.motion.pitch=1+.074f*Sin(p.Cast*2.41f);
                            Windup(voice.motion,p.Champion,voice.slot);
                            if(local)CombatWindups++;
                        }
                    }
                    // Instant sweeps can update both counters on the same tick.
                    // Separate those transients slightly, never delay a timed impact.
                    if(audible && p.Champion!="kaiser" && p.Hits>voice.hits && now>=voice.earliest && voice.contactAt<0)
                    {
                        voice.contactSlot=voice.slot;
                        voice.contactAt=now+(cast && p.Champion!="pickle"?.046f:0);
                        voice.earliest=now+.12f;
                    }
                    if(voice.contactAt>=0 && now>=voice.contactAt)
                    {
                        voice.impact.pitch=1+.068f*Cos(p.Hits*2.19f);
                        if(local && p.Champion=="pickle")
                            SloanMix.Play(voice.impact,"Marker",.35f,1+.026f*Sin(p.Hits*2.4f));
                        Contact(voice.impact,p.Champion,voice.contactSlot);
                        voice.contactAt=-1;
                        if(local)CombatContacts++;
                    }
                }
                else voice.contactAt=-1;
                voice.alive=alive;
                voice.stunned=p.Stun>0;
                voice.rooted=p.RootTicks>0;
                voice.warden=p.Life>0;
                voice.q=p.Cd[1];
                voice.cast=p.Cast;
                voice.hits=p.Hits;
            }
        }
    }
}


