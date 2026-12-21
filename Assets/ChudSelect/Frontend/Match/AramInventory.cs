using System;
using UnityEngine;
using Object=UnityEngine.Object;

namespace ChudSelect.Frontend
{
    // A private preview actor remains animated while the world actor is down,
    // transformed, off camera or waiting to respawn.
    public sealed class AramInventory : IDisposable
    {
        readonly HeroStage stage;
        readonly Material frame;
        readonly RenderTexture portrait;
        bool disposed;

        public AramInventory(string champion)
        {
            stage=new HeroStage(faceOnly:true);
            try
            {
                stage.Show(champion);
                frame=new Material(Resources.Load<Shader>("Aram/Medallion"));
                frame.SetFloat("_Gain",champion=="rat"?2.25f:champion=="pickle"?1.55f:champion=="burger"?1.8f:1f);
                portrait=new RenderTexture(256,256,0,RenderTextureFormat.ARGB32)
                {
                    name="ARAM • Enamel portrait",
                    filterMode=FilterMode.Bilinear,
                    wrapMode=TextureWrapMode.Clamp
                };
                portrait.Create();
            }
            catch { Dispose(); throw; }
        }

#if UNITY_EDITOR
        public RenderTexture ReviewFace=>(RenderTexture)stage.Image;
#endif
        public void BenFace(Texture mask)=>stage.BenFace(mask);
        public void Tick(float dt)
        {
            if(!disposed)stage.Tick(dt,0);
        }

        public void Draw(Rect portraitRect)
        {
            if(disposed || Event.current.type!=EventType.Repaint)return;
            var target=RenderTexture.active;
            var tint=GUI.color;
            try
            {
                Graphics.Blit(stage.Image,portrait,frame);
                RenderTexture.active=target;
                GUI.color=Color.white;
                GUI.DrawTexture(portraitRect,portrait,ScaleMode.ScaleToFit,true);
            }
            finally
            {
                GUI.color=tint;
                RenderTexture.active=target;
            }
        }

        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            stage.Dispose();
            if(frame)Object.Destroy(frame);
            if(portrait)
            {
                portrait.Release();
                Object.Destroy(portrait);
            }
        }
    }
}
