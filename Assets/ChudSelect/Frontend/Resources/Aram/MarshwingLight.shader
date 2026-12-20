Shader "ChudSelect/Aram/MarshwingLight"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A {float3 p:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            struct V {float4 clip:SV_POSITION;float4 tint:COLOR;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
            V vert(A i)
            {
                V o;
                float3 p=TransformObjectToWorld(i.p);
                float3 v=TransformWorldToView(p);
                o.uv=i.uv;o.world=p;
                o.tint=float4(pow(abs(i.color.rgb),2.2),smoothstep(2.3,5,-v.z)*(1-smoothstep(20,38,-v.z)));
                if(i.uv.x>2)
                {
                    float pulse=.57+.43*sin(_Time.y*3.1+p.z*2.1+p.x);
                    v.xy+=(i.uv-float2(4,0))*(.094+.093*pulse);
                    o.tint.a*=.47+.53*pulse;
                }
                o.clip=mul(UNITY_MATRIX_P,float4(v,1));
                return o;
            }
            half4 frag(V i):SV_Target
            {
                if(i.uv.x>2)
                {
                    float r=length(i.uv-float2(4,0));
                    float core=1-smoothstep(.05,.23,r);
                    i.tint.rgb*=1.4+4*core;
                    i.tint.a*=saturate(core+.64*pow(saturate(1-r),3));
                }
                else
                {
                    float3 n=normalize(cross(ddx(i.world),ddy(i.world)));
                    float sun=abs(dot(n,float3(.39,.84,-.38)));
                    float rim=1-saturate(abs(dot(n,normalize(_WorldSpaceCameraPos-i.world))));
                    i.tint.rgb*=.65+.47*sun;
                    i.tint.rgb+=float3(.11,.16,.19)*rim*rim*(.19+abs(i.uv.x)*2);
                    if(i.uv.y>.5)i.tint.a*=.59;
                }
                float2 ndc=i.clip.xy/_ScaledScreenParams.xy-.5;
                i.tint.a*=lerp(.2,1,smoothstep(.035,.16,length(ndc)));
                return i.tint;
            }
            ENDHLSL
        }
    }
}

