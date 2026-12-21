Shader "ChudSelect/Street brick"
{
 Properties
 {
    _BaseMap("Fired clay and paint", 2D)="white"{}
    _Surface("Clay slopes RG, pigment B",2D)="gray"{}
    [HDR] _PaintLight("Paint lift",Color)=(0.1,0.1,0.1,1)
 }
 SubShader
 {
    Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
    HLSLINCLUDE
    #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
    TEXTURE2D(_Surface); SAMPLER(sampler_Surface);
    CBUFFER_START(UnityPerMaterial)
        half4 _PaintLight;
    CBUFFER_END
    struct Varyings
    {
        float4 clip:SV_POSITION;
        float4 uv:TEXCOORD0;
        float3 world:TEXCOORD1;
        half3 normal:TEXCOORD2;
        half4 tangent:TEXCOORD3;
        half fog:TEXCOORD4;
    };
    Varyings Vert(float3 pos:POSITION, float3 n:NORMAL, float4 tangent:TANGENT, float2 uv:TEXCOORD0, float2 joint:TEXCOORD1)
    {
        Varyings o;
        o.world=TransformObjectToWorld(pos);
        o.clip=TransformWorldToHClip(o.world);
        o.normal=TransformObjectToWorldNormal(n);
        o.tangent=half4(TransformObjectToWorldDir(tangent.xyz),tangent.w*GetOddNegativeScale());
        o.uv=float4(uv,joint);
        o.fog=ComputeFogFactor(o.clip.z);
        return o;
    }
    half3 ClayNormal(Varyings i,half3 detail,out half seam)
    {
        // UV1 covers each physical face once. Break up the arris with clay grain.
        float2 side=i.uv.zw-.5;
        float2 edge=.5-abs(side);
        float chip=.012*abs(detail.x-detail.y);
        float2 lip=1-smoothstep(.0,.061,edge-chip);
        float d=min(edge.x,edge.y)-chip;
        float aa=min(.015,.42*fwidth(d));
        seam=smoothstep(.002-aa,.035+aa,d);
        half2 slope=(detail.xy-.5)*.9+sign(side)*lip*.87;
        half3 bitangent=cross(i.normal,i.tangent.xyz)*i.tangent.w;
        return normalize(i.normal+slope.x*i.tangent.xyz+slope.y*bitangent);
    }
    ENDHLSL
    Pass
    {
        Tags { "LightMode"="UniversalForwardOnly" }
        HLSLPROGRAM
        #pragma target 3.0
        #pragma vertex Vert
        #pragma fragment Frag
        #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
        #pragma multi_compile_fragment _ _SHADOWS_SOFT
        #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
        #pragma multi_compile _ _ADDITIONAL_LIGHTS
        #pragma multi_compile_fog
        half4 Frag(Varyings i):SV_Target
        {
            half3 detail=SAMPLE_TEXTURE2D(_Surface,sampler_Surface,i.uv.xy).rgb;
            half3 clay=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv.xy).rgb;
            half seam;
            InputData l=(InputData)0;
            l.positionWS=i.world;
            l.positionCS=i.clip;
            l.normalWS=ClayNormal(i,detail,seam);
            l.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);
            l.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
            l.shadowCoord=TransformWorldToShadowCoord(i.world);
            l.shadowMask=half4(1,1,1,1);
            l.bakedGI=SampleSH(l.normalWS);
            SurfaceData s=(SurfaceData)0;
            // Keep bare terracotta below the paint highlights in direct sun.
            clay*=lerp(half3(.56,.75,.76),half3(.83,1,1.16),detail.b);
            s.albedo=lerp(half3(.024,.010,.008),clay,seam);
            s.alpha=1;
            s.smoothness=saturate(.18+.25*detail.b-.2*abs(detail.g-.5));
            s.occlusion=.62+.38*seam;
            s.emission=clay*(detail.b*_PaintLight.rgb+.08)*seam+TitanBounce(i.world,0);
            half3 result=UniversalFragmentPBR(l,s).rgb;
            return half4(MixFog(result,i.fog),1);
        }
        ENDHLSL
    }
    Pass
    {
        Tags { "LightMode"="DepthNormals" }
        HLSLPROGRAM
        #pragma vertex Vert
        #pragma fragment Normals
        #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
        half4 Normals(Varyings i):SV_Target
        {
            half seam;
            return HeroEncodeNormal(ClayNormal(i,SAMPLE_TEXTURE2D(_Surface,sampler_Surface,i.uv.xy).rgb,seam));
        }
        ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
