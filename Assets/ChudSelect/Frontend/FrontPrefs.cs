using UnityEngine;
namespace ChudSelect.Frontend
{
    public static class FrontPrefs
    {
        public static bool MenuOpen;
        public static float Sensitivity=1, Volume=1;
        public static bool Shake=true, Stats, Quiet, Lite;
        public static void Load()
        {
            Sensitivity=PlayerPrefs.GetFloat("Front.look",1);
            Volume=PlayerPrefs.GetFloat("Front.volume",1);
            Shake=PlayerPrefs.GetInt("Front.shake",1)>0;
            Stats=PlayerPrefs.GetInt("Front.stats")>0;
            Quiet=PlayerPrefs.GetInt("Front.mute")>0;
            Lite=PlayerPrefs.GetInt("Front.lite")>0;
        }
        public static void Save()
        {
            PlayerPrefs.SetFloat("Front.look",Sensitivity);
            PlayerPrefs.SetFloat("Front.volume",Volume);
            PlayerPrefs.SetInt("Front.shake",Shake?1:0);
            PlayerPrefs.SetInt("Front.stats",Stats?1:0);
            PlayerPrefs.SetInt("Front.mute",Quiet?1:0);
            PlayerPrefs.SetInt("Front.lite",Lite?1:0);
            PlayerPrefs.Save();
        }
    }
}
