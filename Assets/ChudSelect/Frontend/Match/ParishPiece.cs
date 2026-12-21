using UnityEngine;

namespace ChudSelect.Frontend
{
    // Reusable visual prefab. No match, host, input or camera requirement.
    [DisallowMultipleComponent]
    public sealed class ParishPiece : MonoBehaviour
    {
        public enum Model { Chuddle, BrickKnight, GroveTower, ParishTower, GroveNexus, ParishNexus, Ford }
        [SerializeField] Model model;
        public Model Kind => model;
        public float speed;
        public float windup;
        public bool autoAnimate=true;
        WaveRig rig;
        bool bound;
        void Awake() => Bind();
        internal void Bind()
        {
            if(bound)return;
            var owner=transform.parent ? transform.parent : transform;
            if(!owner.TryGetComponent(out AramProps cache))cache=owner.gameObject.AddComponent<AramProps>();
            rig=cache.Attach(gameObject,model);
            bound=true;
        }
        void Update()
        {
            if(autoAnimate)Pose(Time.deltaTime,speed,windup);
        }
        public void Pose(float dt,float metresPerSecond,float attackPulse,float death=0)
            =>rig?.Pose(dt,metresPerSecond,attackPulse,death);
    }

    public static class ParishAssets
    {
        public static ParishPiece Spawn(ParishPiece.Model model,Transform parent=null)
        {
            var template=Resources.Load<ParishPiece>("ParishPieces/"+model);
            if(!template)throw new System.InvalidOperationException("Missing parish prefab "+model);
            var piece=Object.Instantiate(template,parent,false);
            piece.Bind();
            return piece;
        }
        public static AudioClip Sound(string name)=>Resources.Load<AudioClip>("ParishFoley/"+name);
        public static Texture2D Hud(string champion)=>Resources.Load<Texture2D>("Aram/Hud/"+champion);
        public static Texture2D ItemPhotos()=>Resources.Load<Texture2D>("Aram/ItemPhotos");
    }
}
