Shader "ChudSelect/GroveMotes"
{
 Properties { _BaseMap ("Atlas",2D)="white"{} _Fog ("Loam",Float)=0 _Leaf ("Single leaf",Float)=0 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   Cull Off ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   float _Fog,_Leaf;
   struct Data {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
   Data vert(float3 p:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR)
   {
     Data o;o.pos=TransformObjectToHClip(p);o.uv=uv;o.color=color;return o;
   }
   half4 frag(Data i):SV_Target
   {
     half4 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
     if(_Leaf>.5)
     {
       float y=i.uv.y;
       float x=i.uv.x-.5+.046*sin(y*5);
       float rib=abs(x);
       float vein=abs(frac((y-rib*.68)*8)-.5);
       float width=.245*pow(saturate(sin(y*3.14159)),.91)*(1.29-.6*y)+.038*vein;
       float mask=1-smoothstep(0,max(.006,fwidth(x)),rib-width);
       float veins=1-smoothstep(.006,.021,rib);
       veins+=.51*(1-smoothstep(.012,.076,vein));
       float light=.65+.56*tex.r+.55*veins+.32*step(0,x)+.4*smoothstep(.69,.99,y);
       return half4(i.color.rgb*light,i.color.a*mask);
     }
     half alpha=lerp(tex.a,saturate(tex.a*tex.r*2.6),_Fog);
     return half4(i.color.rgb*(.38+tex.r*.74),i.color.a*alpha);
   }
   ENDHLSL
  }
 }
}