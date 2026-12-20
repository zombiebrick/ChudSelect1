Shader "ChudSelect/Hunter Rim"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            Blend One One
            BlendOp Max
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct V { float4 pos:SV_POSITION; float4 screen:TEXCOORD0; };
            V Vert(float3 vertexOS:POSITION)
            {
                V o;
                o.pos=TransformObjectToHClip(vertexOS);
                o.screen=ComputeScreenPos(o.pos);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float depth=LinearEyeDepth(SampleSceneDepth(i.screen.xy/i.screen.w),_ZBufferParams);
                return i.screen.w-depth>.23 ? .5 : 1;
            }
            ENDHLSL
        }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_HunterMask); SAMPLER(sampler_HunterMask);
            float4 _HunterMask_TexelSize;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V Vert(uint id:SV_VertexID)
            {
                V o;
                o.pos=GetFullScreenTriangleVertexPosition(id);
                o.uv=GetFullScreenTriangleTexCoord(id);
                return o;
            }
            half Mask(float2 uv){return SAMPLE_TEXTURE2D_LOD(_HunterMask,sampler_HunterMask,uv,0).r;}
            half4 Frag(V i):SV_Target
            {
                half value=Mask(i.uv);
                clip(.22-abs(value-.5));
                float2 d=_HunterMask_TexelSize.xy;
                half edge=min(min(Mask(i.uv+d.xy),Mask(i.uv-d.xy)),min(Mask(i.uv+d.xy*float2(1,-1)),Mask(i.uv+d.xy*float2(-1,1))));
                return edge<.2 ? half4(.35,1,.78,.87) : half4(.04,.29,.22,.29);
            }
            ENDHLSL
        }
    }
}
