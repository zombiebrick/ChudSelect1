Shader "ChudSelect/October Maple"
{
 Properties {
    _Leaf("October",2D)="white"{}
    _Tint("Autumn",Color)=(1,1,1,1)
    _Wake("In flight",Float)=0
    [HideInInspector] _PierFade("Camera",Float)=0
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest"}
 Cull Off
 HLSLINCLUDE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Assets/ChudSelect/Art/ArenaFinish.hlsl"
 TEXTURE2D(_Leaf); SAMPLER(sampler_Leaf);
 TEXTURE2D(_TitanCut); SAMPLER(sampler_TitanCut);
 float _TitanExcavation;
 float4 _GroveFeet[8];
 int _GroveCount;
 CBUFFER_START(UnityPerMaterial)
 float4 _Tint;
 float _Wake,_PierFade;
 CBUFFER_END
 struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; half4 dye:COLOR; };
 V vert(float3 vertexOS:POSITION, float3 normal:NORMAL, float2 uv:TEXCOORD0, float2 seed:TEXCOORD1, half4 colour:COLOR)
 {
    V o;
    float3 p=TransformObjectToWorld(vertexOS);
    float phase=seed.x*6.283185;
    float3 n=TransformObjectToWorldNormal(normal);
    if(_Wake<.5){
        float litter=step(1.5,seed.y);
        if(litter>.5 && _TitanExcavation>.5)
            p.y+=8*SAMPLE_TEXTURE2D_LOD(_TitanCut,sampler_TitanCut,p.xz/144.375+.5,0).a-2;
        float gust=sin(dot(p.xz,float2(.63,.37))+_Time.y*1.83);
        float flutter=sin(_Time.y*5.7+phase+gust*1.72);
        float flex=uv.y*(1-.94*litter);
        p+=float3(.125*gust,.066*flutter,.08*flutter)*flex;
        n.xz+=float2(flutter,gust)*flex*.31;
        for(int k=0;k<_GroveCount;k++){
            float3 d=p-_GroveFeet[k].xyz;
            float r=dot(d,d);
            float brush=(1-smoothstep(.12,3.24,r))*_GroveFeet[k].w;
            p.xz+=d.xz*rsqrt(r+.03)*brush*(.43*uv.y+.12);
            p.y+=brush*(.12+.25*uv.y+.08*flutter);
            n.xz+=d.xz*brush;
        }
    }
    o.p=p; o.n=normalize(n); o.uv=uv; o.pos=TransformWorldToHClip(p);
    o.dye=_Wake>.5?colour:half4(.93+.17*cos(phase),.93+.2*sin(phase),.92,1);
    return o;
 }
 half4 Leaf(V i){
    half4 tex=SAMPLE_TEXTURE2D(_Leaf,sampler_Leaf,i.uv);
    clip(tex.a*i.dye.a-.39);
    if(_Wake<.5 && _TitanExcavation>.5 && i.p.y<6.5)
        clip(.2-SAMPLE_TEXTURE2D(_TitanCut,sampler_TitanCut,i.p.xz/144.375+.5).r);
    return tex;
 }
 ENDHLSL
 Pass {
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 half4 frag(V i):SV_Target {
    half3 paint=Leaf(i).rgb;
    float3 ray=_WorldSpaceCameraPos-i.p;
    float dist=length(ray);
    clip(smoothstep(.9,2.05,dist)*(1-_PierFade)-frac(52.982*frac(dot(i.pos.xy,float2(.06711,.00584)))));
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.p));
    half3 n=normalize(i.n);
    half back=pow(saturate(dot(-ray/max(.01,dist),sun.direction)),3);
    half wrap=.24+.76*abs(dot(n,sun.direction));
    half3 colour=paint*half3(1.3,2.2,2.6)*(.26+.9*sqrt(_Tint.rgb))*i.dye.rgb;
    half luma=dot(colour,half3(.2126,.7152,.0722));
    colour=arenaLeaf(.78*lerp(colour,luma.xxx,.18));
    if(_ArenaFinish.z>.5)colour*=i.p.y<2?.4:.91;
    half3 lit=colour*(half3(.36,.39,.43)+sun.color*wrap*(.17+.57*sun.shadowAttenuation));
    lit+=colour*half3(1.55,.94,.36)*back*(.38+sun.shadowAttenuation);
    return half4(lerp(lit,half3(.33,.19,.12),.56*smoothstep(21,81,dist)),1);
 }
 ENDHLSL
 }
 Pass {
 Tags {"LightMode"="ShadowCaster"}
 ColorMask 0
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment depth
 half4 depth(V i):SV_Target {Leaf(i);return 0;}
 ENDHLSL
 }
 Pass {
 Tags {"LightMode"="DepthOnly"}
 ColorMask 0
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment depth
 half4 depth(V i):SV_Target {Leaf(i);return 0;}
 ENDHLSL
 }
 }
}
