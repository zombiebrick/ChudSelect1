Shader "ChudSelect/Combat illustration"
{
    Properties
    {
        _Brushwork("Brushwork",2D)="white"{}
        _Parish("Parish lit relief",2D)="white"{}
        _Flight("Ordos bird",2D)="black"{}
        _Patina("Metal wear",2D)="white"{}
        _Tile("Sheet index",Float)=-1
        _Color("Tint",Color)=(1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            TEXTURE2D(_Parish); SAMPLER(sampler_Parish);
            TEXTURE2D(_Flight); SAMPLER(sampler_Flight);
            TEXTURE2D(_Patina); SAMPLER(sampler_Patina);
            CBUFFER_START(UnityPerMaterial)
            float _Tile;
            float4 _Color;
            CBUFFER_END
            struct V { float4 clip:SV_POSITION; float4 uv:TEXCOORD0; half4 tint:COLOR; float3 world:TEXCOORD1; };
            V vert(float3 pos:POSITION, float4 data:TEXCOORD0, half4 tint:COLOR, float2 offset:TEXCOORD1)
            {
                V o;
                o.world=TransformObjectToWorld(pos);
                float3 view=TransformWorldToView(o.world);
                if(_Tile<0 && data.z>=0) view.xy+=offset;
                o.clip=mul(UNITY_MATRIX_P,float4(view,1));
                o.uv=float4(data.xy,_Tile<0?data.z:_Tile,_Tile<0?data.w:1);
                o.tint=tint*_Color;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                if(i.uv.z<0)
                {
                    half wear=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,i.uv.xy*.5+.5).r;
                    float3 facet=cross(ddy(i.world),ddx(i.world));
                    float3 normal=facet*rsqrt(max(1e-12,dot(facet,facet)));
                    float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                    if(i.uv.z < -1.5)
                    {
                        Light sun=GetMainLight();
                        if(dot(normal,eye)<0) normal=-normal;
                        half metal=saturate((i.tint.r-i.tint.b)*4);
                        half3 baseTone=i.tint.rgb*lerp(.78,1.17,wear);
                        BRDFData enamel;
                        half opacity=1;
                        InitializeBRDFData(baseTone,lerp(.2,.85,metal),half3(.04,.04,.04),.49+.22*wear,opacity,enamel);
                        half3 lit=LightingPhysicallyBased(enamel,sun,normal,eye);
                        half3 env=SampleSH(normal)*enamel.diffuse;
                        half3 bloom=baseTone*lerp(.84,.5,metal);
                        return half4(lit+env+bloom,saturate(i.tint.a*(1+.38*metal)));
                    }
                    float3 key=normalize(float3(-.45,.79,-.38));
                    half glint=pow(saturate(abs(dot(normal,normalize(key+eye)))),24);
                    return half4(i.tint.rgb*(.68+.4*wear+abs(dot(normal,key))*.28)+
                        half3(.38,.31,.22)*wear*glint,i.tint.a);
                }
                if(i.uv.z>19.5)
                {
                    half alpha=SAMPLE_TEXTURE2D(_Flight,sampler_Flight,i.uv.xy).r;
                    return half4(i.tint.rgb,alpha*i.tint.a);
                }
                if(i.uv.z>16.5)
                {
                    float2 uv=lerp(.002,.998,i.uv.xy);
                    float2 at=i.uv.z<17.5?float2(uv.x,.5+.5*uv.y):
                        float2(i.uv.z>18.5?.5:0,0)+uv*.5;
                    half4 relic=SAMPLE_TEXTURE2D(_Parish,sampler_Parish,at);
                    if(i.uv.z<17.5)
                    {
                        half wear=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,uv*float2(2,1)).r;
                        half hot=saturate((relic.b-relic.r)*3);
                        relic.rgb*=.87+.27*wear;
                        relic.rgb+=half3(.03,.46,.66)*hot*i.tint.a;
                    }
                    return relic*i.tint;
                }
                if(i.uv.w>0 && i.uv.w<.9999)
                {
                    float2 d=i.uv.xy-.5;
                    clip(i.uv.w-frac(atan2(d.x,d.y)/6.2831853+1));
                }
                // Keep the team and danger edges continuous across the UV seam.
                if(_Tile>15.5)return Painted(float2(.38+.24*i.uv.x,.32+.36*i.uv.y),0)*i.tint;
                return Painted(i.uv.xy,i.uv.z)*i.tint;
            }
            ENDHLSL
        }
    }
}
