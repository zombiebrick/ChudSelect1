using UnityEngine;
using V=System.Numerics.Vector2;

namespace ChudSelect.Champions.Kacper
{
    // Add to an empty, unit-scale object. The host drives Step, with no keyboard or clock ownership here.
    public sealed class KacperController : MonoBehaviour
    {
        public KacperCombat Combat { get; private set; }
        KacperPose pose;
        KacperEffects effects;
        ChampionStatuses markers;
        AudioSource voice;
        int voiceReady, actionStart=-100;
        string action;
        internal static Vector3 World(V p,float y)=>new Vector3(p.X,y,p.Y);

        void Awake()
        {
            var p=transform.position;
            var f=transform.forward;
            Combat=new KacperCombat{Position=new V(p.x,p.z),Facing=new V(f.x,f.z)};
            voice=gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            voice.spatialBlend=.65f;
            voice.minDistance=4;
            pose=new KacperPose(transform);
            effects=new KacperEffects(transform);
            Render();
        }

        // Optional shared status overlay for training target zero. The host owns the target transform.
        public void BindMarkers(Transform target)
        {
            markers?.Dispose();
            markers=target?new ChampionStatuses(transform,target):null;
        }
        public void DrawMarkers(Camera camera,float scale=1)
        {
            if(camera && markers!=null)markers.DrawMarkers(camera,scale);
        }

        public void Receive(double damage)
        {
            int first=Combat.Events.Count;
            Combat.Receive(damage);
            for(int j=first;j<Combat.Events.Count;j++) Present(Combat.Events[j]);
            Render();
        }

        public void Step(Command input)
        {
            Combat.Step(input);
            foreach(var e in Combat.Events) Present(e);
            Render();
        }

        void Present(Cue e)
        {
            effects.Add(e,Combat.Tick);
            if(e.Damage>0 || e.Kind=="wave" || e.Kind=="mount")return;
            action=e.Kind;
            actionStart=Combat.Tick;
            string clip=null;
            switch(action)
            {
                case "chill":clip="bober";break;
                case "napfield":clip="papers";break;
                case "drift":clip="miau";break;
                case "bigsleep":clip="eagle";break;
                case "returnCat":case "stand":clip=action;break;
            }
            if(clip==null || Combat.Tick<voiceReady && clip!="eagle" && clip!="stand" && clip!="returnCat")return;
            var audioClip=Resources.Load<AudioClip>("Kacper/voice_"+clip);
            if(audioClip)voice.PlayOneShot(audioClip,.7f);
            voiceReady=Combat.Tick+84;
        }

        void Render()
        {
            var k=Combat;
            transform.SetPositionAndRotation(World(k.Position,k.Y),Quaternion.LookRotation(World(k.Facing,0)));
            pose.Draw(k,action,(k.Tick-actionStart)/60f);
            effects.Draw(k);
            if(markers==null)return;
            markers.Self.Clear();
            markers.Target.Clear();
            if(k.Targets.Count>0 && k.Targets[0].HP>0)
            {
                var e=k.Targets[0];
                markers.Target.Add(ChampionStatuses.Kind.Slow,e.Slow/60f,.7f);
                markers.Target.Add(ChampionStatuses.Kind.Air,e.Air/60f,e.Flight/60f);
            }
            markers.RenderBodies(k.Dead);
        }

        void OnDestroy()
        {
            markers?.Dispose();
            pose?.Dispose();
            effects?.Dispose();
            if(voice)Destroy(voice);
        }
    }
}
