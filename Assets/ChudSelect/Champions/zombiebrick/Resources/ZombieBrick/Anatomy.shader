Shader "ChudSelect/Anatomy"
{
 Properties
 {
    _BaseMap("Anatomy atlas", 2D)="white"{}
    _Surface("Detail slopes and cavity",2D)="gray"{}
 }
 SubShader
 {
    Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
    HLSLINCLUDE
    #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
    TEXTURE2D(_Surface); SAMPLER(sampler_Surface);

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
    half3 DetailNormal(Varyings i,half3 detail)
    {
        half3 bitangent=cross(i.normal,i.tangent.xyz)*i.tangent.w;
        half2 slope=(detail.rg-.5)*.78;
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
            half3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv.xy).rgb;

            InputData l=(InputData)0;
            l.positionWS=i.world;
            l.positionCS=i.clip;
            l.normalWS=DetailNormal(i,detail);
            l.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);
            l.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
            l.shadowCoord=TransformWorldToShadowCoord(i.world);
            l.shadowMask=half4(1,1,1,1);
            l.bakedGI=SampleSH(l.normalWS);
            SurfaceData s=(SurfaceData)0;
            // The Blender UV grid separates the response of muscle, sclera, bone,
            // velvet and metal without splitting the skin into extra submeshes.
            float2 cell=floor(float2(i.uv.x,1-i.uv.y)*8);
            float id=cell.x+4*cell.y;
            // Lower half is the hand-painted costume and wound projection.
            if(i.uv.y<.5)id=(i.uv.x>.60 && i.uv.y>.204 && i.uv.y<.33)?5:16;
            else if(i.uv.x>.5)id=16;
            half wet=(id==5 || id==6 || id==8 || id==14);
            half tissue=(id==5 || id==6);
            half skin=(id==0 || id==1 || id==13);
            half velvet=(id==10 || id==11);
            half rim=Pow4(1-saturate(dot(l.normalWS,l.viewDirectionWS)));
            half cavity=saturate(detail.b*2);
            half3 tint=lerp(half3(1,1,1),half3(.78,1.12,.83),skin);
            tint=lerp(tint,half3(1.08,.66,.74),tissue);
            s.albedo=base*tint;
            s.metallic=(id==9)?.75:0;
            s.smoothness=.21+.43*wet+.1*skin+.37*s.metallic+.16*(id==2)+.08*cavity;
            s.occlusion=.78+.22*cavity;
            s.alpha=1;
            half3 edge=half3(.14,.019,.031)*tissue+half3(.135,.049,.18)*velvet;
            s.emission=rim*edge+s.albedo*(.16+.28*tissue+.38*(id==14)+.12*(id==8)+.13*(id==7)+.45*(id==11)+.12*(id==9))+TitanBounce(i.world,rim);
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

            return HeroEncodeNormal(DetailNormal(i,SAMPLE_TEXTURE2D(_Surface,sampler_Surface,i.uv.xy).rgb));
        }
        ENDHLSL
    }
    UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
