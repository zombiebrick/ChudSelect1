Shader "ChudSelect/Evensong"
{
 SubShader {
 Tags {"Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "PreviewType"="Skybox"}
 Pass {
 Cull Off ZWrite Off
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct Sky { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
 Sky Vert(float3 p:POSITION)
 {
     Sky o;o.pos=TransformObjectToHClip(p);o.ray=p;return o;
 }
 #include "EveningSky.hlsl"
 half4 Frag(Sky i):SV_Target { return EveningSky(i.ray); }
 ENDHLSL
 }
 }
}
