Shader "ChudSelect/Daniel/Hone"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+3" "RenderType"="Transparent" }
  Pass
  {
   Cull Off ZWrite Off Blend One One
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct In { float4 pos:POSITION; half4 tint:COLOR; float2 uv:TEXCOORD0; };
   struct Out { float4 pos:SV_POSITION; half4 tint:COLOR; float2 uv:TEXCOORD0; };
   Out vert(In v)
   {
       Out o;
       o.pos=TransformObjectToHClip(v.pos.xyz);
       o.uv=v.uv;
       o.tint=v.tint;
       return o;
   }
   float hash(float2 p)
   {
       float3 h=frac(p.xyx*float3(.1031,.103,.0973));
       h+=dot(h,h.yzx+33.33);
       return frac((h.x+h.y)*h.z);
   }
   float grain(float2 p)
   {
       float2 a=floor(p),f=frac(p);
       f=f*f*(3-2*f);
       return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),
                   lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
   }
   half4 frag(Out i):SV_Target
   {
       float u=saturate(i.uv.x);
       float v=i.uv.y-.5;
       float arc=4*u*(1-u);
       float cut=v-.16*arc+.055;
       float aa=max(.009,fwidth(cut)*.65);
       float edge=1-smoothstep(.01*arc,.01*arc+aa,abs(cut));
       float mist=exp2(-abs(cut)*lerp(11,35,step(0,cut)));
       float n=grain(float2(13*u-_Time.y*6,48*cut));
       float drag=saturate(-cut*12)*exp2(-abs(cut)*5)*n*n;
       float thread=1-smoothstep(.002,.002+aa,abs(cut+.23*(1-u)));
       half3 fire=i.tint.rgb*(mist*.75+drag*1.4+thread*n*.9);
       fire+=half3(3.3,2.85,2.18)*edge*(.5+n);
       fire+=half3(3,2.6,2.1)*exp2(-abs(u-.83)*40-abs(cut)*14);
       return half4(fire*arc*i.tint.a,0);
   }
   ENDHLSL
  }
 }
}
