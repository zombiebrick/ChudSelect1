using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using static UnityEngine.Mathf;

namespace ChudSelect.Champions.Broccosloan
{
    // Local presentation only. The selected map never affects combat timing.
    public static class SloanMix
    {
        public sealed class Cue
        {
            public readonly string key,label,group;
            public readonly float nominal;
            public readonly bool loop;

            readonly int bus;
            internal AudioClip clip;
            readonly AudioClip[,] variants;
            string prefix;
            int bank;
            public bool Blade=>key=="Hit" || key=="Miss";
            public int Bank=>Blade?(key=="Hit"?SwordSounds.Hit:SwordSounds.Miss):bank;
            public float Level { get;private set; }
            public float Tune { get;private set; }
            public bool Environment=>group=="Environment";
            public Cue(string id,string title,string section,float gain,int channel,bool repeating)
            {
                key=id;label=title;group=section;nominal=gain;loop=repeating;bus=channel;
                variants=new AudioClip[10,id=="Fist" || id=="Step" || id=="Walk" || id=="Run"?3:1];
                Reload();
            }
            internal void Reload()
            {
                prefix="F6."+(Environment?"World":Map.ToString())+"."+key;
                Level=Clamp(PlayerPrefs.GetFloat(prefix+".Level",1),0,2);
                Tune=Clamp(PlayerPrefs.GetFloat(prefix+".Tune",0),-8,8);
                bank=Environment?0:Clamp(PlayerPrefs.GetInt(prefix+".Bank",Map),0,9);
            }
            public void Choose(int index)
            {
                if(Environment)return;
                if(Blade){SwordSounds.Select(key=="Hit",index);return;}
                bank=Clamp(index,0,9);
                PlayerPrefs.SetInt(prefix+".Bank",bank);
            }
            public void Set(float level,float tune)
            {
                if(Abs(level-Level)>.0001f){Level=Clamp(level,0,2);PlayerPrefs.SetFloat(prefix+".Level",Level);}
                if(Abs(tune-Tune)>.0001f){Tune=Clamp(tune,-8,8);PlayerPrefs.SetFloat(prefix+".Tune",Tune);}
            }
            // Confirmed contacts share an onset across air, body, marker and
            // environmental layers. Keep headroom before 3D attenuation, also in F6.
            bool Layered=>bus==1 || key=="Pulse" || key=="Bloom" || key=="Miss" || key=="Effort";
            float Trim=>!Layered?1:key=="Miss" || key=="Marker"?Clamp(impactTrim[Map],.60f,1):impactTrim[Map];
            public float Gain=>Level*(Environment?1:levels[Map,bus]*Trim);
            // The return carries the entire four-second sequence in a single mix.
            // Keep its authored timing unless the player explicitly retunes it.
            public float Pitch=>Pow(2,(Tune+(Environment || key=="Recall"?0:steps[Map,bus]))/12);
            public AudioClip Sample()=>FromBank(Bank);
            public AudioClip FromBank(int index,int variant=0)
            {
                if(index<0)index=Map;
                if(Blade)return SwordSounds.Clip(key=="Hit",index);
                if(Environment)return clip;
                if(!variants[index,variant])
                {
                    string file=variants.GetLength(1)==3?key+(variant+1):key;
                    string resource="BriarAudio/Bank"+(index+1).ToString("00")+"/"+file;
                    variants[index,variant]=Resources.Load<AudioClip>(resource);
                }
                return variants[index,variant];
            }
        }

        // Columns: moving steel, stone, growth, movement, exertion. Pitch offsets
        // are in semitones, so a map can brighten foliage while deepening stone.
        // Verified against the close mono sums in SloanBankChecks. Quieter
        // movement and continuous drag retain their independent calibration.
        static readonly float[] impactTrim={.59f,.67f,.87f,.65f,.42f,.67f,.73f,.54f,.46f,.44f};
        static readonly float[,] levels={
            {1,1,1,1,.62f}, {.91f,.75f,1.08f,.92f,.56f}, {.75f,.66f,1.17f,.85f,.36f},
            {1.15f,.8f,.63f,.65f,.41f}, {.86f,1.17f,.85f,1.07f,.79f}, {.9f,1.04f,.64f,1.25f,.53f},
            {1.13f,.68f,.86f,.75f,.4f}, {.68f,1.05f,1.12f,.62f,.5f}, {1.16f,1.05f,.72f,.54f,.75f},
            {.94f,1.18f,.9f,.84f,.91f}
        };
        static readonly float[,] steps={
            {0,0,0,0,0}, {2,1,2,1,1}, {-2,-1,4,-2,0}, {4,2,1,3,1},
            {-3,-5,-2,-3,-3}, {-1,-2,-4,-4,-1}, {5,4,3,2,2}, {-5,-4,2,-5,-2},
            {3,-2,4,2,1}, {-2,-3,-3,1,-4}
        };
        public static readonly string[] Descriptions={
            "Basalt • dry stone", "Clack • quick decay", "Timber • soft foliage",
            "Steel • sharp cracks", "Bass • deep rubble", "Grit • crumbling rock",
            "Glass • brittle snaps", "Water • muted depths", "Thunder • rushing air", "Heavy • cavern echo"
        };
        public static int Map {get;private set;}=Clamp(PlayerPrefs.GetInt("Sloan.Map",0),0,9);
        static readonly Dictionary<string,Cue> cues=new Dictionary<string,Cue>();
        public static IEnumerable<Cue> All=>cues.Values;
        static void Add(string key,string label,string group,float gain,int channel,bool loop=false)
        {
            cues.Add(key,new Cue(key,label,group,gain,channel,loop));
        }
        static SloanMix()
        {
            Add("Marker","Hit confirmation","Sword",.35f,1);
            Add("Tear","Ground split","Sword",.54f,1);
            Add("Walk","Boot steps","Movement",.38f,3);
            Add("Run","Running steps","Movement",.53f,3);
            Add("Jump","Jump","Movement",.38f,3);
            Add("Land","Landing","Movement",.55f,3);
            Add("Miss","Blade sweep","Sword",.48f,0);
            Add("Hit","Confirmed hit","Sword",.43f,1);
            for(int i=1;i<=3;i++)
            {
                Add("Lift"+i,"Lift "+i,"Sword",.26f,0);
                Add("Ground"+i,"Ground strike "+i,"Sword",.58f,1);
            }
            Add("Drag","Stone drag","Movement",.3f,3,true);
            Add("Soil","Grass drag","Movement",.3f,3,true);
            Add("Step","Warden step","Movement",.39f,3);
            Add("Lever","Sword hoist","Warden",.62f,0);
            Add("Pierce","Impale","Warden",.88f,1);
            Add("Bark","Bark growth","Warden",.43f,2);
            Add("Bind","Cocoon","Warden",.52f,2);
            Add("Limb","Branch strain","Warden",.51f,2);
            Add("Heave","Root extraction","Warden",.72f,2);
            Add("Emerge","Warden rise","Warden",.62f,2);
            Add("Swing","Fist swing","Warden",.42f,0);
            Add("Fist","Fist impact","Warden",.78f,1);
            Add("Break","Ground rupture","Warden",.81f,1);
            Add("Effort","Heavy exertion","Movement",.59f,4);
            Add("Charged","Charged slam","Impacts",.88f,1);
            Add("Crush","Earth crush","Impacts",.4f,1);
            Add("Weight","Low thump","Impacts",.55f,1);
            Add("Contact","Heavy contact","Impacts",.42f,1);
            Add("Fault","Upheaval front","Impacts",.135f,1);
            Add("Fracture","Rock fracture","Impacts",.65f,1);
            Add("Quake","Slam","Impacts",.62f,1);
            Add("Ready","Q ready","Impacts",.105f,2);
            Add("Plant","Sword plant","Vinehook",.55f,1);
            Add("Pull","Vine pull","Vinehook",.72f,2);
            Add("Recall","Warden return","Warden",.86f,2);
            Add("Heart","Heartbeat","Vinehook",.66f,2);
            Add("Rise","Charge","Vinehook",.5f,2);
            Add("Bloom","Bloom","Canopy",.68f,2);
            Add("Ward","Shield cast","Canopy",.48f,2);
            Add("Warning","Shield warning","Canopy",.52f,2);
            Add("Rupture","Shield break","Canopy",.67f,1);
            Add("Pulse","Shield impact","Canopy",.41f,1);
            Add("Grove","Stillgrove","Canopy",.7f,2);
            Add("Cast","Skill sweep","Impacts",.16f,0);
            Add("Stretch","Vine stretch","Vinehook",.16f,0);
            Add("Air","Shield sweep","Canopy",.16f,0);
            Add("Crack","Skill crack","Impacts",.26f,1);
            Add("Firm","Skill thud","Impacts",.18f,1);
        }
        public static void RegisterEnvironment(string key,string label,AudioClip clip,float gain,bool loop=false)
        {
            if(!cues.ContainsKey(key))
                Add(key,label,"Environment",gain,3,loop);
            cues[key].clip=clip;
        }

        public static void Select(int index)
        {
            Map=Clamp(index,0,9);
            foreach(var cue in All)if(!cue.Environment)cue.Reload();
            SwordSounds.Reload();
            PlayerPrefs.SetInt("Sloan.Map",Map);
            PlayerPrefs.Save();
        }
        public static AudioClip Clip(string key)=>cues[key].Sample();
        public static float Gain(string key)=>cues[key].Gain;
        public static float Pitch(string key)=>cues[key].Pitch;

        // Each family shares its F6 controls. Sequence counters live on the actor.
        internal static void WardenHit(AudioSource source,string key,int variant,float gain,float pitch=1)
        {
            var cue=cues[key];
            PlayClip(source,key,cue.FromBank(cue.Bank,variant),gain,pitch);
        }

        // A pitch change on a shared AudioSource also retunes every active
        // one-shot. Reuse up to six independent pitch voices per emitter.
        static readonly ConditionalWeakTable<AudioSource,AudioSource[]> voices=new ConditionalWeakTable<AudioSource,AudioSource[]>();
        public static void Play(AudioSource source,string key,float baseGain,float basePitch=1)
            =>PlayClip(source,key,Clip(key),baseGain,basePitch);
        internal static void PlayClip(AudioSource source,string key,AudioClip clip,float level,float pitch=1)
        {
            if(!source || source.mute || !clip || level<=0)return;
            var cue=cues[key];
            level*=cue.Gain;
            if(level<=0)return;
            pitch=Clamp(pitch*cue.Pitch,.32f,2.6f);
            if(Abs(source.pitch-pitch)<.001f){source.PlayOneShot(clip,level);return;}
            if(!voices.TryGetValue(source,out var pool))
            {
                pool=new AudioSource[6];
                voices.Add(source,pool);
            }
            var selected=pool[0];
            for(int i=0;i<pool.Length;i++)
            {
                var v=pool[i];
                if(!v)
                {
                    v=pool[i]=source.gameObject.AddComponent<AudioSource>();
                    v.playOnAwake=false;
                    v.spatialBlend=source.spatialBlend;v.minDistance=source.minDistance;
                    v.maxDistance=source.maxDistance;v.rolloffMode=source.rolloffMode;
                    v.priority=source.priority;v.dopplerLevel=source.dopplerLevel;
                    v.outputAudioMixerGroup=source.outputAudioMixerGroup;
                }
                if(!v.isPlaying || Abs(v.pitch-pitch)<.001f){selected=v;break;}
            }
            if(!selected.isPlaying)selected.pitch=pitch;
            selected.volume=source.volume;
            selected.PlayOneShot(clip,level);
        }
    }
}
