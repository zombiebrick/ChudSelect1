using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace ChudSelect.Frontend
{
    sealed partial class TitanCourt
    {
        sealed class Bough
        {
            public Renderer maple, lamp, moth;
            public Quaternion treeRest, lampRest, mothRest;
            public Vector3 mothSize;
            public float phase;
        }
        readonly List<Bough> boughs=new List<Bough>(8);
        readonly MaterialPropertyBlock crownFade=new MaterialPropertyBlock();

        // Root sockets from Autumn/autumn.py. Canopy bounds drift away from the trunk.
        const float CrownScale=.89f;
        static Vector3 GroveSeat(string id)
        {
            int s=id.Contains("West")?-1:1;
            int n=id[id.Length-1]-'0';
            if(id.StartsWith("Lantern"))
                return -(n==0?new Vector3(s*6.3f,0,17.6f):n==1?new Vector3(s*8.8f,0,5+s*2):new Vector3(s*6,0,-12+s));
            return -(n==0?new Vector3(s*8.3f,0,18):n==1?new Vector3(s*17.6f,0,10):
                n==2?new Vector3(s*11.5f,0,2):new Vector3(s*14,0,-9));
        }

        void BuildGrove(Transform autumn)
        {
            if(!autumn)return;
            var parts=new Dictionary<string,Renderer>();
            foreach(var r in autumn.GetComponentsInChildren<Renderer>())parts[r.name]=r;
            foreach(var pair in parts)
            {
                if(!pair.Key.StartsWith("Maple"))continue;
                string id=pair.Key.Substring(5);
                if(!parts.TryGetValue("Pendant"+id,out var lamp) || !parts.TryGetValue("Fae"+id,out var moth))
                {
                    Debug.LogWarning("Missing autumn bough for "+pair.Key);
                    continue;
                }
                var tree=pair.Value;
                // The FBX origin sits on the fork, two metres above the wick.
                var seat=GroveSeat(pair.Key);
                lamp.transform.position=seat+(lamp.transform.position-seat)*CrownScale+Vector3.up*SharedBattle.Relief(seat.x,seat.z);
                lamp.transform.SetParent(tree.transform,true);
                lamp.shadowCastingMode=moth.shadowCastingMode=ShadowCastingMode.Off;
                boughs.Add(new Bough{maple=tree,lamp=lamp,moth=moth,
                    treeRest=tree.transform.rotation,lampRest=lamp.transform.rotation,
                    mothRest=moth.transform.rotation,mothSize=moth.transform.localScale,
                    phase=boughs.Count*2.39996f});
            }
        }

        readonly Vector4[] groveFeet=new Vector4[8];
        void BrushLeaves()
        {
            int count=0;
            foreach(var p in b.Players)
            {
                if(p.Hp<=0 || p.Build==null)continue;
                groveFeet[count++]=new Vector4(p.X,p.Deck+p.Y+.73f,p.Z,.4f+.6f*Clamp01(Abs(p.MoveX)+Abs(p.MoveZ)));
                if(count==groveFeet.Length)break;
            }
            Shader.SetGlobalVectorArray("_GroveFeet",groveFeet);
            Shader.SetGlobalInt("_GroveCount",count);
        }

        void AnimateGrove()
        {
            float t=Time.time;
            foreach(var a in boughs)
            {
                if(!a.maple || !a.lamp || !a.moth)continue;
                Transform lamp=a.lamp.transform,moth=a.moth.transform;
                float lean=Quaternion.Angle(a.treeRest,a.maple.transform.rotation);
                bool lit=a.maple.enabled && lean<65 && lamp.position.y>2.8f;
                a.lamp.enabled=a.moth.enabled=lit;
                if(!lit)continue;
                a.maple.GetPropertyBlock(crownFade);
                a.lamp.SetPropertyBlock(crownFade);
                a.moth.SetPropertyBlock(crownFade);
                // Two metre pendulum. A nearby slam excites a damped secondary swing.
                float swing=0;
                for(int i=b.Scars.Count-1;i>=0;i--)
                {
                    var scar=b.Scars[i];
                    float age=(b.HuntTick-scar.Tick)/60f;
                    if(age>4)break;
                    if(age<0)continue;
                    float d=Vector3.Distance(lamp.position,new Vector3(scar.X,0,scar.Z));
                    swing+=Sign(lamp.position.x-scar.X)*Clamp01(1-d/34)*Exp(-age)*Sin(age*2.2f);
                }
                float p=a.phase,tide=t*2.2f+p;
                lamp.rotation=Quaternion.Euler(4*Sin(tide+.87f),11*Sin(t*.62f+p),
                    7*Sin(tide)+Clamp(swing*28,-24,24))*a.lampRest;
                Vector3 wick=lamp.position+lamp.rotation*Quaternion.Inverse(a.lampRest)*Vector3.down*2.1f;
                float path=t*1.26f+p;
                moth.position=wick+new Vector3(1.7f*Cos(path),.65f*Sin(path*2)+.09f*Sin(7*t+p),.98f*Sin(path));
                moth.rotation=Quaternion.Euler(0,-path*Rad2Deg,22*Sin(path*2))*a.mothRest;
                moth.localScale=Vector3.Scale(a.mothSize,new Vector3(.57f+.42f*Sin(t*33+p),1,1));
            }
        }
    }
}
