Shader "ChudSelect/Daniel/Squall"
{
    Properties { _Patina ("Cloud density", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "PreviewType"="Skybox" }
        Pass
        {
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Patina);
            SAMPLER(sampler_Patina);
            struct Sky { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
            Sky Vert(float3 p:POSITION)
            {
                Sky o;
                o.pos=TransformObjectToHClip(p);
                o.ray=p;
                return o;
            }
            half4 Frag(Sky i):SV_Target
            {
                float3 ray=normalize(i.ray);
                float h=saturate(ray.y);
                float2 uv=ray.xz/(.105+h)*.106;
                float2 drift=float2(-.0019,.00055)*_Time.y;
                float2 p=uv+drift;
                float a=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,p).g;
                float b=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,p*2.71+drift*.85).g;
                float c=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,p*6.01).b;
                float d=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,p*13.31).r;
                float density=a*.52+b*.275+c*.16+d*.045;
                float cloud=smoothstep(.105,.354,density);
                Light sun=GetMainLight();
                float alignment=saturate(dot(ray,sun.direction));
                float light=pow(alignment,6);
                half3 horizon=lerp(half3(.215,.27,.394),half3(.94,.58,.324),light);
                half3 clearSky=lerp(half3(.72,.38,.29),half3(.051,.136,.307),smoothstep(.05,.62,h));
                half3 bank=lerp(half3(.804,.566,.52),half3(.085,.095,.176),cloud);
                half lining=exp(-abs(density-.148)*24);
                bank+=half3(1,.61,.262)*lining*(.21+light*2.1);
                half3 sky=lerp(clearSky,bank,smoothstep(.055,.211,density));
                sky+=sun.color*(pow(alignment,27)*.62+pow(alignment,867)*1.16+
                    4.8*smoothstep(.99966,.99982,alignment))*(1-.86*cloud);
                return half4(lerp(horizon,sky,smoothstep(.01,.18,h)),1);
            }
            ENDHLSL
        }
    }
}
