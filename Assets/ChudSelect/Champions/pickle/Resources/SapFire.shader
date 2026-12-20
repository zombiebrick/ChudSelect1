Shader "ChudSelect/SapFire"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+8" "RenderType"="Transparent" }
  Pass
  {
   ZWrite Off Cull Off Blend One OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 col:COLOR;};
   V vert(float3 pos:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR)
   {
    V o;o.pos=TransformObjectToHClip(pos);o.uv=uv*2-1;o.col=color;return o;
   }
   half4 frag(V i):SV_Target
   {
    float2 q=i.uv;
    float2 p=abs(q);
    float glint=saturate(1-p.x-p.y-13*p.x*p.y);
    float rib=abs(q.x+.14*(1-q.y*q.y));
    float f=rib-.29*(1-p.y)*(1+.43*q.y);
    float body=1-smoothstep(-.03,max(.04,fwidth(f)),f);
    float halo=pow(saturate(1-dot(q,q)),3);
    half3 shell=i.col.rgb*(.46+1.25*step(q.x,0)+.4*q.y);
    half3 light=shell*body + i.col.rgb*(halo*.34+glint*3.1)+glint*glint*1.75;
    return half4(light*i.col.a,body*i.col.a);
   }
   ENDHLSL
  }
 }
}
