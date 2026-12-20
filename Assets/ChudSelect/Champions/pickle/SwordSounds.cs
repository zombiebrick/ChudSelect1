using UnityEngine;

namespace ChudSelect.Champions.Broccosloan
{
    // Shared by the local wardrobe and all instances heard on this client.
    public static class SwordSounds
    {
        public static readonly string[] Names={"Basalt","Fieldstone","Mossfall","Slate Splitter","Boulder",
            "Quarry","Flint","Undertow","Tempest","Cliff Face"};
        static string Key(bool hit)=>(hit?"Sloan.Hit":"Sloan.Miss")+(SloanMix.Map==0?"":"."+SloanMix.Map);
        public static int Hit {get;private set;}
        public static int Miss {get;private set;}
        static SwordSounds()=>Reload();
        internal static void Reload()
        {
            Hit=Mathf.Clamp(PlayerPrefs.GetInt(Key(true),SloanMix.Map),-1,9);
            Miss=Mathf.Clamp(PlayerPrefs.GetInt(Key(false),SloanMix.Map),-1,9);
        }
        static readonly AudioClip[,] clips=new AudioClip[2,10];
        static int lastHit=-1,lastMiss=-1;
        static readonly System.Random shuffle=new System.Random();
        public static AudioClip Clip(bool hit,int i)
        {
            int row=hit?1:0;
            if(!clips[row,i])clips[row,i]=Resources.Load<AudioClip>("BriarAudio/"+(hit?"Hit":"Miss")+(i+1).ToString("00"));
            return clips[row,i];
        }
        public static void Load()
        {
            for(int i=0;i<10;i++){Clip(true,i);Clip(false,i);}
        }
        public static void Select(bool hit,int i)
        {
            if(hit)Hit=i;else Miss=i;
            PlayerPrefs.SetInt(Key(hit),i);
            PlayerPrefs.Save();
        }
        public static void Play(AudioSource source,bool hit,float gain)
        {
            int index=hit?Hit:Miss;
            if(index<0)
            {
                int last=hit?lastHit:lastMiss;
                index=last<0?shuffle.Next(10):(last+1+shuffle.Next(9))%10;
            }
            if(hit)lastHit=index;else lastMiss=index;
            var sound=Clip(hit,index);
            if(sound)SloanMix.PlayClip(source,hit?"Hit":"Miss",sound,gain);
        }
    }
}
