Shader "ChudSelect/Daniel/Veil"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
        Varyings Vert(uint id:SV_VertexID)
        {
            Varyings o;
            o.pos=GetFullScreenTriangleVertexPosition(id);
            o.uv=GetFullScreenTriangleTexCoord(id);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "Light through branches"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Integrate
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 Integrate(Varyings i):SV_Target
            {
                float raw=SampleSceneDepth(i.uv);
                float eye=LinearEyeDepth(raw,_ZBufferParams);
                // Reconstruct at a finite NDC distance, including when the sky is at infinity.
                float3 ray=normalize(ComputeWorldSpacePosition(i.uv,.5,UNITY_MATRIX_I_VP)-_WorldSpaceCameraPos);
                float reach=min(46.0,eye/max(.1,dot(ray,-UNITY_MATRIX_V[2].xyz)));
                Light sun=GetMainLight();
                float toward=saturate(dot(ray,sun.direction));
                float phase=.12+.52*pow(toward,6.0)+1.3*pow(toward,36.0);
                // Stable interleaved offsets trade banding for low-amplitude grain.
                float jitter=frac(52.982*frac(dot(i.pos.xy,float2(.06711056,.00583715))));
                const int Steps=18;
                float stride=reach/Steps;
                float energy=0;
                [loop] for(int j=0;j<Steps;j++)
                {
                    float distanceAlong=(j+jitter)*stride;
                    float3 p=_WorldSpaceCameraPos+ray*distanceAlong;
                    float visibility=MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
                    float density=exp2(-max(0.0,p.y)*.18-distanceAlong*.026);
                    energy+=visibility*density*smoothstep(1.8,6.4,distanceAlong);
                }
                float3 tint=sun.color*float3(1,.86,.66);
                return float4(tint*(phase*energy*stride*.013),min(eye,46.0));
            }
            ENDHLSL
        }

        Pass
        {
            Name "Depth aware scatter"
            ColorMask RGB
            Blend One One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Resolve
            TEXTURE2D(_CourtyardScatter);
            SAMPLER(sampler_CourtyardScatter);
            float4 _CourtyardGrid;
            half4 Resolve(Varyings i):SV_Target
            {
                float eye=min(46.0,LinearEyeDepth(SampleSceneDepth(i.uv),_ZBufferParams));
                float2 grid=i.uv*_CourtyardGrid.xy-.5;
                float2 baseUV=(floor(grid)+.5)*_CourtyardGrid.zw;
                float2 f=frac(grid);
                float3 total=0;
                float weight=.002;
                [unroll] for(int j=0;j<4;j++)
                {
                    float2 k=float2(j&1,j>>1);
                    float2 w=lerp(1-f,f,k);
                    float4 v=SAMPLE_TEXTURE2D_LOD(_CourtyardScatter,sampler_CourtyardScatter,
                        baseUV+k*_CourtyardGrid.zw,0);
                    float delta=(eye-v.w)/(.55+.087*eye);
                    float confidence=w.x*w.y*exp2(-delta*delta);
                    total+=v.rgb*confidence;
                    weight+=confidence;
                }
                return half4(total/weight,0);
            }
            ENDHLSL
        }
    }
}
