Shader "ChudSelect/Daniel/Loam"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+3" "RenderType"="Transparent" }
  Pass
  {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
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
       float2 p=i.uv*2-1;
       float2 q=p*2.8+float2(0,-_Time.y*.86);
       float n=.57*grain(q)+.29*grain(q*2.32)+.14*grain(q*6.3);
       float r=length(p)+.62*(n-.5);
       float alpha=(1-smoothstep(.18,.84,r))*i.tint.a;
       float rim=smoothstep(.29,.79,r)*(.65+.35*p.y);
       half3 col=lerp(half3(.046,.029,.021),half3(.58,.44,.29),saturate(n*1.32-.41+rim));
       return half4(col*i.tint.rgb,alpha);
   }
   ENDHLSL
  }
 }
}
