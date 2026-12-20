#ifndef CHUDSELECT_HERO_LIGHTING_INCLUDED
#define CHUDSELECT_HERO_LIGHTING_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Fragment SV_POSITION includes the current render scale. URP returns unity
// factors when SSAO is disabled or composited after opaque rendering.
AmbientOcclusionFactor HeroOcclusion(float4 positionCS)
{
    return GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(positionCS));
}

Light HeroMainLight(float3 positionWS)
{
    // Dynamic skins have no baked shadow mask. This overload also fades
    // realtime main-light shadows at the pipeline's configured distance.
    return GetMainLight(TransformWorldToShadowCoord(positionWS), positionWS, half4(1,1,1,1));
}

struct HeroNormalOutput
{
    float4 positionCS : SV_POSITION;
    float3 normalWS : TEXCOORD0;
};

float4 HeroDepthVertex(float3 p : POSITION) : SV_POSITION
{
    return TransformObjectToHClip(p);
}

half4 HeroDepthFragment() : SV_Target
{
    return 0;
}

HeroNormalOutput HeroNormalsVertex(float3 p : POSITION, float3 n : NORMAL)
{
    HeroNormalOutput o;
    o.positionCS = TransformObjectToHClip(p);
    o.normalWS = TransformObjectToWorldNormal(n);
    return o;
}

half4 HeroEncodeNormal(float3 normalWS)
{
    normalWS = NormalizeNormalPerPixel(normalWS);
    #if defined(_GBUFFER_NORMALS_OCT)
        float2 oct = PackNormalOctQuadEncode(normalWS);
        return half4(PackFloat2To888(saturate(oct * .5 + .5)), 0);
    #else
        return half4(normalWS, 0);
    #endif
}

half4 HeroNormalsFragment(HeroNormalOutput i) : SV_Target
{
    return HeroEncodeNormal(i.normalWS);
}

#endif
