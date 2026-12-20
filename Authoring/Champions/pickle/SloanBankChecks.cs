// Compile with SloanMix.cs and SwordSounds.cs using Mono in the project root.
// No Unity process, real preferences, or audio device is involved.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using ChudSelect.Champions.Broccosloan;

namespace UnityEngine
{
    public class Object {public static implicit operator bool(Object o)=>o!=null;}
    public class AudioClip : Object {public string name;}
    public class GameObject {public T AddComponent<T>() where T:new()=>new T();}
    public class AudioSource : Object
    {
        public GameObject gameObject=new GameObject();
        public bool mute,playOnAwake,isPlaying;
        public float pitch=1,spatialBlend,minDistance,maxDistance,dopplerLevel,volume;
        public int priority,rolloffMode,outputAudioMixerGroup;
        public static string Last;
        public void PlayOneShot(AudioClip clip,float gain){Last=clip.name;}
    }
    public static class Resources
    {
        static readonly HashSet<string> files=new HashSet<string>(Directory.GetFiles(
            "Assets/ChudSelect","*.*",SearchOption.AllDirectories)
            .Where(x=>x.EndsWith(".wav")||x.EndsWith(".mp3"))
            .Select(x=>x.Replace('\\','/')).Where(x=>x.Contains("/Resources/"))
            .Select(x=>x.Substring(x.IndexOf("/Resources/")+11)).Select(x=>x.Substring(0,x.Length-4)));
        public static T Load<T>(string path) where T:class
        {
            if(!files.Contains(path))throw new Exception("Unresolved Resources path "+path);
            return new AudioClip{name=path} as T;
        }
    }
    public static class Mathf
    {
        public static float Abs(float x)=>Math.Abs(x);
        public static float Pow(float x,float v)=>(float)Math.Pow(x,v);
        public static float Clamp(float x,float a,float b)=>Math.Max(a,Math.Min(b,x));
        public static int Clamp(int x,int a,int b)=>Math.Max(a,Math.Min(b,x));
    }
    public static class PlayerPrefs
    {
        static readonly Dictionary<string,float> store=new Dictionary<string,float>();
        public static void Save(){}
        public static void SetInt(string k,int v)=>store[k]=v;
        public static void SetFloat(string k,float v)=>store[k]=v;
        public static float GetFloat(string k,float fallback=0)=>store.TryGetValue(k,out float result)?result:fallback;
        public static int GetInt(string k,int fallback=0)=>(int)GetFloat(k,fallback);
    }
}

class SloanBankChecks
{
    static void Check(bool ok,string key){if(!ok)throw new Exception(key);}
    // Dry mono estimate at the source, before listener distance and pan.
    // Checks aligned default onsets, not arbitrary F6 user boosts or multiplayer sums.
    static void CheckTransients()
    {
        const int rate=32000;
        var mix=new float[rate*3];
        float worst=0;
        void Layer(string key,float gain,int tick=0,float pitch=1)
        {
            var path="Assets/ChudSelect/Champions/pickle/Resources/"+SloanMix.Clip(key).name+".wav";
            if(Environment.GetEnvironmentVariable("SLOAN_STAGE")=="1")
                path="Authoring/Build/pickle/Forest/"+SloanMix.Clip(key).name.Substring("BriarAudio/".Length)+".wav";
            var pcm=File.ReadAllBytes(path);
            Check(BitConverter.ToInt32(pcm,24)==rate && BitConverter.ToInt16(pcm,22)==1 &&
                BitConverter.ToInt16(pcm,34)==16 && BitConverter.ToInt32(pcm,40)==pcm.Length-44,path);
            int start=rate/2+(int)Math.Round(rate*tick/60.0);
            float step=pitch*SloanMix.Pitch(key),level=gain*SloanMix.Gain(key)/32768;
            for(int j=0;j+start<mix.Length;j++)
            {
                int offset=44+2*(int)(j*step);
                if(offset+1>=pcm.Length)break;
                mix[start+j]+=BitConverter.ToInt16(pcm,offset)*level;
            }
        }
        void Peak(string action)
        {
            float peak=mix.Max(x=>Math.Abs(x));
            Check(peak<.96f && peak>.05f,action+" bank "+SloanMix.Map+" mono "+peak);
            worst=Math.Max(worst,peak);
            Array.Clear(mix,0,mix.Length);
        }
        void Marker()=>Layer("Marker",.35f);
        void Spell(){Marker();Layer("Crack",.26f);Layer("Firm",.18f);}
        for(int i=0;i<10;i++)
        {
            SloanMix.Select(i);
            Layer("Charged",.79f);Layer("Tear",.54f,0,.89f);Layer("Hit",.43f);Marker();
            Layer("Effort",.47f,-12,.85f);Layer("Miss",.58f,-7);Peak("Charged");
            Layer("Miss",.46f,-8);Layer("Hit",.43f);Marker();Layer("Effort",.32f,-16);
            Layer("Ground1",.58f,12);Peak("Cleave");
            Layer("Rupture",.67f);Layer("Pulse",.41f);Spell();Peak("Leafburst");
            Layer("Weight",.55f,0,.74f);Layer("Contact",.46f,0,.74f);Layer("Crush",.4f,0,.74f);
            Layer("Miss",.58f,-7);Layer("Effort",.47f,-12,.85f);Spell();Peak("Upheaval");
            Layer("Fist",.78f);Layer("Hit",.43f);Marker();Peak("Fist");
            Layer("Break",.87f);Layer("Fracture",.31f);Spell();Peak("Stonecast");
        }
        string preview=Environment.GetEnvironmentVariable("SLOAN_LISTEN");
        if(!string.IsNullOrEmpty(preview))
        {
            mix=new float[rate*8];
            SloanMix.Select(0);
            for(int i=0;i<3;i++)
            {
                int contact=13+68*i;
                Layer("Lift"+(i+1),.135f,contact-32);
                if(i!=1)Layer("Effort",i==0?.16f:.25f,contact-16);
                Layer("Miss",.46f,contact-8);
                if(i!=0){Layer("Hit",.43f,contact);Layer("Marker",.35f,contact);}
                Layer("Ground"+(i+1),.58f,contact+12);
            }
            Layer("Rise",.37f,208);Layer("Heart",.43f,208);
            Layer("Heart",.42f,253,.93f);Layer("Heart",.54f,298,.81f);Layer("Bind",.23f,298,1.17f);
            Layer("Effort",.47f,313,.85f);Layer("Miss",.58f,318);
            Layer("Charged",.79f,325);Layer("Tear",.54f,325,.89f);
            Layer("Hit",.43f,337);Layer("Marker",.35f,337);
            Layer("Effort",.47f,362,.85f);Layer("Miss",.58f,367);
            Layer("Crush",.4f,374,.74f);Layer("Contact",.46f,374,.74f);Layer("Weight",.55f,374,.74f);
            for(int j=1;j<6;j++)Layer("Fault",.135f,374+j*4,.74f);
            Layer("Marker",.35f,386);Layer("Crack",.26f,386);Layer("Firm",.18f,386);
            Check(mix.Max(v=>Math.Abs(v))<.99f,"Overload in listening take");
            using(var writer=new BinaryWriter(File.Create(preview)))
            {
                writer.Write(0x46464952);writer.Write(36+mix.Length*2);writer.Write(0x45564157);
                writer.Write(0x20746d66);writer.Write(16);writer.Write((short)1);writer.Write((short)1);
                writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);
                writer.Write(0x61746164);writer.Write(mix.Length*2);
                foreach(float v in mix)writer.Write((short)Math.Round(v*32767));
            }
        }
        Console.WriteLine("PASS 60 default dry mono sums, peak "+worst.ToString("0.000"));
    }
    static void Main()
    {
        CheckTransients();
        var emitter=new UnityEngine.AudioSource();
        foreach(string key in new[]{"Wind","Birds","Wildlife"})
            SloanMix.RegisterEnvironment(key,key,UnityEngine.Resources.Load<UnityEngine.AudioClip>("Grove"+key),.3f);
        int count=0;
        foreach(var cue in SloanMix.All)
        {
            var names=new HashSet<string>();
            for(int i=0;i<10;i++)
            {
                SloanMix.Select(i);
                var selected=cue.Sample();
                Check(selected!=null,cue.key);
                names.Add(selected.name);
                if(!cue.Environment)
                {
                    Check(cue.Bank==i,"Wrong default "+cue.key);
                    if(!cue.Blade)Check(selected.name.StartsWith("BriarAudio/Bank"+(i+1).ToString("00")+"/"),"Legacy clip "+cue.key);
                    Check(cue.FromBank((i+1)%10).name!=selected.name,"Preview alias "+cue.key);
                    Check(cue.Sample().name==selected.name,"Preview changed live source");
                    count++;
                }
                if(cue.key=="Fist" || cue.key=="Step" || cue.key=="Walk" || cue.key=="Run")
                    for(int v=0;v<3;v++)
                    {
                        SloanMix.WardenHit(emitter,cue.key,v,1);
                        Check(UnityEngine.AudioSource.Last==cue.FromBank(i,v).name,"Variant mismatch");
                        if(v>0)count++;
                    }
            }
            Check(names.Count==(cue.Environment?1:10),"Bank coverage "+cue.key);
            SloanMix.Select(3);
            cue.Set(.64f,-1.5f);cue.Choose(8);
            SloanMix.Select(0);
            Check(cue.Environment || cue.Bank==0 && cue.Level==1,"Override leaked "+cue.key);
            SloanMix.Select(3);
            Check(cue.Level==.64f && cue.Tune==-1.5f,"Trim lost "+cue.key);
            Check(cue.Environment || cue.Bank==8 && cue.Sample().name==cue.FromBank(8).name,"Swap lost "+cue.key);
            if(!cue.Environment)
            {
                if(cue.Blade)SwordSounds.Play(emitter,cue.key=="Hit",1);else SloanMix.Play(emitter,cue.key,1);
                Check(UnityEngine.AudioSource.Last==cue.Sample().name,"Playback bypass "+cue.key);
            }
        }
        Check(count==600,"Expected all 600 slots, got "+count);
        SwordSounds.Select(true,-1);
        string previous="";
        for(int i=0;i<100;i++){
            SwordSounds.Play(emitter,true,.43f);
            Check(previous!=UnityEngine.AudioSource.Last,"Shuffle repeated");
            previous=UnityEngine.AudioSource.Last;
        }
        Console.WriteLine("PASS "+count+" cue/variation slots across 10 presets, swaps, trims, preview isolation, fixed world mix and shuffle");
    }
}
