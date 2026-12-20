$ErrorActionPreference='Stop'
$audio=Get-Content Assets/ChudSelect/Runtime/RatAudio.cs -Raw
$smoke=Get-Content Assets/ChudSelect/Runtime/RatSmoke.cs -Raw
$click=$smoke.Substring($smoke.IndexOf('internal const float FirstStrike'))
$click=$click.Substring(0,$click.IndexOf('static float Flick'))
$test=@"
namespace UnityEngine {
 public class Transform {public void SetParent(Transform t,bool b){}}
 public class Object { public static implicit operator bool(Object x)=>x!=null; public static void Destroy(Object x){} }
 public class GameObject:Object {
   public Transform transform=new Transform();
   public GameObject(string name){}
   public T AddComponent<T>() where T:new()=>new T();
 }
 public class AudioClip:Object { public string name; public float length=.4f; }
 public enum AudioRolloffMode { Linear }
 public class AudioSource {
   public bool loop,isPlaying,playOnAwake;
   public int priority;
   public float pitch,volume,panStereo,spatialBlend,dopplerLevel,minDistance,maxDistance;
   public AudioRolloffMode rolloffMode;
   public AudioClip clip;
   public static List<string> log=new List<string>();
   public static List<AudioSource> tracks=new List<AudioSource>();
   public AudioSource(){tracks.Add(this);}
   public void Play(){isPlaying=true; log.Add(clip.name);}
   public void PlayScheduled(double time){Play();}
   public void Stop(){isPlaying=false;}
 }
 public static class Resources {
   public static T Load<T>(string path) where T:AudioClip,new()=>new T{name=System.IO.Path.GetFileName(path)};
   public static T[] LoadAll<T>(string path) where T:AudioClip,new()=>System.Array.ConvertAll(
      System.IO.Directory.GetFiles("Assets/ChudSelect/Champions/rat/Resources/"+path,"*.wav"),
      p=>new T{name=System.IO.Path.GetFileNameWithoutExtension(p)});
 }
 public class Time { public static float time,deltaTime=.02f; }
 public class AudioSettings {public static double dspTime=>Time.time;}
 public class Mathf {
   public static float Clamp01(float x)=>System.Math.Clamp(x,0,1);
   public static float Lerp(float a,float b,float t)=>a+(b-a)*t;
   public static float InverseLerp(float a,float b,float x)=>Clamp01((x-a)/(b-a));
   public static float MoveTowards(float a,float b,float d)=>a+System.Math.Clamp(b-a,-d,d);
 }
}
namespace ChudSelect {
 public class RatNicotine {
   public const float LightDuration=1.8f, IgniteAt=1.32f, Window=.19f;
   public float Drag,Exhale,Misfire,Channel,Rush,Cough,Crash;
   public bool ShortRush,Withdrawal;
 }
 public class RatCombat {
   public RatNicotine N=new RatNicotine();
   public float Jump,Plunge,Dig,Erupt,Whip,Miss;
   public int Combo,SwingIndex,Hits,ChompStacks;
   public bool Hyper,Invincible,Sprinting,Lit,Crouching,Slamming;
   public float SlamImpact;
   public int Stunned,AirEntries;
   public bool AirDive;
   public string LastSkill;
 }
 public class RatSmoke { $click }
 public class Test {
   public static void Run(bool owner){
     var tracks=AudioSource.tracks; tracks.Clear();
     var log=AudioSource.log; log.Clear();
     var mix=new RatAudio(new Transform(),owner);
     var k=new RatCombat(); var n=k.N;
     void Step(float dt=.04f){ Time.deltaTime=dt; Time.time+=dt; mix.Show(k,0,0); }
     void Count(string name,int count){
       if(log.FindAll(x=>x==name).Count!=count)throw new System.Exception(name+" expected "+count+" got "+string.Join(",",log));
     }
     Step(); k.Whip=.28f; Step(); Count("contact",0);
     k.Hits++; k.LastSkill="Slash"; Step(); Step(); Count("contact",1);
     k.Combo=1; Step(); k.Miss=.48f; Step(); Count("bite",0);
     k.Hits++; k.LastSkill="Chomp"; k.ChompStacks=3; Step(); Step(); Count("bite",1); Count("crack",1); Count("confirm",0);
     n.Withdrawal=true; Step(); Step(10); Step(10); Count("rasp",owner?1:0); Count("rasp2",0);
     n.Drag=1.8f; Step(); n.Drag=.6f; Step(1.2f); Count("wheel",2); Count("ignite",0);
     n.Drag=0; n.Withdrawal=false; n.Exhale=1; Step(); Count("ignite",1);
     n.Exhale=0; Step(1); n.Channel=2; Step(); n.Channel=0; Step(.6f);
     if(tracks.Exists(s=>s.isPlaying && s.clip.name=="vacuum"))throw new System.Exception("interrupted intake");
     n.Channel=2; Step(); n.Channel=0; n.Rush=10; Step(2); n.Rush=9; Step(1);
     Count("vacuum",2); Count("surge",1); Count("pulse",1);
     n.Rush=0; n.Crash=.74f; Step(9); k.Dig=2; Step(); k.Dig=0; k.Erupt=.15f; Step(.1f);
     Count("upheaval",0);
     k.Slamming=true; Step(); k.Slamming=false; k.SlamImpact=.32f; k.Stunned=1; Step(); Step();
     Count("imp_heavy_firm",1); Count("contact",owner?2:1);
     if(tracks.Exists(s=>s.loop && s.isPlaying))throw new System.Exception("loop playing");
     foreach(var key in new[]{"packet","cue","draw"}) Count(key,owner?1:0);
     if(tracks.Exists(s=>s.spatialBlend!=(owner?0:1)))throw new System.Exception("wrong routing");
     log.Clear();
     k.AirDive=true; k.Jump=.42f; Step(1);
     Count("collapse",0);
     k.AirDive=false; k.Jump=0; k.AirEntries=1; k.Dig=2; Step(.42f); Step();
     Count("collapse",1); Count("imp_heavy_firm",0);
     mix.Dispose();
   }
 }
}
"@
Add-Type -TypeDefinition ($audio+$test)
[ChudSelect.Test]::Run($true)
[ChudSelect.Test]::Run($false)
"Local and remote mix event checks passed"
