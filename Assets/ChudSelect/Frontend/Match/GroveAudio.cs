using UnityEngine;
using ChudSelect.Champions.Broccosloan;

namespace ChudSelect.Frontend
{
    // Shared by the practice ring and lane. Stagger the three independent
    // beds so the dawn chorus does not repeat as one short loop.
    sealed class GroveAudio
    {
        readonly GameObject root;
        readonly AudioSource[] beds=new AudioSource[3];
        readonly string[] keys={"Wind","Birds","Wildlife"};
        readonly float[] gains={.21f,.085f,.032f};

        public GroveAudio(Transform parent)
        {
            root=new GameObject("Grove • ambience");
            root.transform.SetParent(parent,false);
            for(int i=0;i<keys.Length;i++)
            {
                string key=keys[i];
                var bed=beds[i]=root.AddComponent<AudioSource>();
                bed.clip=Resources.Load<AudioClip>("Grove"+key);
                SloanMix.RegisterEnvironment(key,key,bed.clip,gains[i],true);
                bed.loop=true;
                bed.priority=192;
                bed.volume=0;
                bed.Play();
            }
        }
        public void Sample(BattlePlayer p)
        {
            for(int i=0;i<beds.Length;i++)
            {
                beds[i].volume=Mathf.MoveTowards(beds[i].volume,gains[i]*SloanMix.Gain(keys[i]),Time.unscaledDeltaTime*.24f);
                beds[i].pitch=SloanMix.Pitch(keys[i]);
            }
        }
        public void Dispose()=>Object.Destroy(root);
    }
}
