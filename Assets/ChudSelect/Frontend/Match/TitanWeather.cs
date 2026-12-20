using UnityEngine;

namespace ChudSelect.Frontend
{
    // The court is match-local. The sky and all distant meshes share these
    // linear-light colours so the eye sockets cannot reveal a second horizon.
    static class TitanWeather
    {
        static readonly int Front=Shader.PropertyToID("_HuntFront");
        static readonly int Ridge=Shader.PropertyToID("_HuntRidge");
        static readonly int Vault=Shader.PropertyToID("_HuntVault");
        static readonly int Fire=Shader.PropertyToID("_HuntFire");
        static Light owner;
        static Color original;
        public static void Apply(int trial,Light sun)
        {
            Reset(owner);
            if(trial<1 || trial>10)return;
            owner=sun;
            if(owner)original=owner.color;
            void Sky(int ridge,int vault,int fire,int key,float speed)
            {
                Color Ink(int hex)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
                Shader.SetGlobalVector(Front,new Vector4(trial,speed,0,0));
                Shader.SetGlobalVector(Ridge,Ink(ridge).linear);
                Shader.SetGlobalVector(Vault,Ink(vault).linear);
                Shader.SetGlobalVector(Fire,Ink(fire).linear);
                if(owner)owner.color=Ink(key);
            }
            switch(trial)
            {
                case 1:Sky(0xff9852,0x592439,0xff6525,0xffa370,1.5f);break;
                case 2:Sky(0x9bcada,0x14294a,0xb2fff8,0xafe5ff,.58f);break;
                case 3:Sky(0xfad77d,0x41401f,0xffc54c,0xffe6a1,1.1f);break;
                case 4:Sky(0xa49bd1,0x161838,0x939bff,0xc2c9ff,3);break;
                case 5:Sky(0xff6652,0x380d2a,0xff3636,0xff9581,1.7f);break;
                case 6:Sky(0x86a5dd,0x10173a,0x48ffd8,0xc0e0ff,.7f);break;
                case 7:Sky(0xf2a7ce,0x42206b,0xef95ff,0xffd5ed,.6f);break;
                case 8:Sky(0xd9532b,0x101324,0xff832c,0xffb384,2);break;
                case 9:Sky(0xafdf91,0x113432,0x89ff76,0xc4ffb0,1.25f);break;
                case 10:Sky(0xf4a46a,0x171628,0xffc670,0xffca95,.4f);break;
            }
        }
        public static void Reset(Light sun)
        {
            if(owner)owner.color=original;
            owner=null;
            Shader.SetGlobalVector(Front,Vector4.zero);
        }
    }
}
