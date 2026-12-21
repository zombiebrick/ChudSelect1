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
                // Separate occupancy and visibility so a filtered silhouette
                // never accidentally decodes as an occluded interior.
                return half4(1,i.screen.w-depth>.23 ? 0 : 1,0,1);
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
            half4 _RimTint;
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
                float2 h=_HunterMask_TexelSize.xy*.38;
                half2 mask=.25*(SAMPLE_TEXTURE2D_LOD(_HunterMask,sampler_HunterMask,i.uv+h,0).rg+
                    SAMPLE_TEXTURE2D_LOD(_HunterMask,sampler_HunterMask,i.uv-h,0).rg+
                    SAMPLE_TEXTURE2D_LOD(_HunterMask,sampler_HunterMask,i.uv+float2(h.x,-h.y),0).rg+
                    SAMPLE_TEXTURE2D_LOD(_HunterMask,sampler_HunterMask,i.uv+float2(-h.x,h.y),0).rg);
                clip(mask.x-.005);
                float2 d=_HunterMask_TexelSize.xy*max(1.48,_HunterMask_TexelSize.w*.00145);
                half sides=Mask(i.uv+float2(d.x,0))+Mask(i.uv-float2(d.x,0))+
                           Mask(i.uv+float2(0,d.y))+Mask(i.uv-float2(0,d.y));
                d*=.7071;
                half diagonals=Mask(i.uv+d)+Mask(i.uv-d)+Mask(i.uv+float2(d.x,-d.y))+Mask(i.uv-float2(d.x,-d.y));
                half edge=1-smoothstep(.46,.99,(sides+diagonals)*.125);
                half visible=saturate(mask.y/max(mask.x,.01));
                half4 hidden=lerp(half4(.04,.29,.22,.22),half4(.35,1,.78,.85),edge);
                // A restrained fill keeps the local silhouette readable in shadow.
                half4 fill=lerp(half4(.084,.14,.17,.10),half4(_RimTint.rgb,_RimTint.a),edge);
                half4 col=lerp(hidden,fill,visible);
                col.a*=smoothstep(.03,.94,mask.x);
                return col;
            }
            ENDHLSL
        }
    }
}
