Shader "ChudSelect/BurningSchist"
{
 Properties {
  _Stone("Limestone",2D)="gray"{}
  _Patina("Marl",2D)="white"{}
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Tags {"LightMode"="UniversalForward"}
   Cull Off
   HLSLPROGRAM
   #pragma editor_sync_compilation
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Assets/ChudSelect/Art/HeroLighting.hlsl"
   TEXTURE2D(_Stone); SAMPLER(sampler_Stone);
   TEXTURE2D(_Patina); SAMPLER(sampler_Patina);
   TEXTURE2D(_TitanCut); SAMPLER(sampler_TitanCut);
   struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 stone:TEXCOORD1; };
   V vert(float3 pos:POSITION,float2 uv:TEXCOORD0,float2 layer:TEXCOORD1)
   {
    V o;
    float3 p=TransformObjectToWorld(pos);
    float ground=8*SAMPLE_TEXTURE2D_LOD(_TitanCut,sampler_TitanCut,p.xz/144.375+.5,0).a-2;
    p.y+=ground;
    // Terminate the shaft in dense smoke just above the distant valley mesh.
    p.y=max(p.y,-1.95+.12*(1-layer.x));
    o.ws=p;
    o.stone=float3(uv,layer.x);
    o.pos=TransformWorldToHClip(p);
    return o;
   }
   half4 frag(V i):SV_Target
   {
    float3 n=normalize(cross(ddy(i.ws),ddx(i.ws)));
    n=faceforward(n,i.ws-_WorldSpaceCameraPos,n);
    Light sun=HeroMainLight(i.ws);
    half3 patina=SAMPLE_TEXTURE2D(_Patina,sampler_Patina,i.ws.xz*.24).rgb;
    half3 rock=SAMPLE_TEXTURE2D(_Stone,sampler_Stone,i.stone.xy*.83).rgb;
    half shadow=sun.shadowAttenuation*HeroOcclusion(i.pos).directAmbientOcclusion;
    half3 lit=SampleSH(n)+sun.color*shadow*saturate(dot(n,sun.direction))+TitanBounce(i.ws,1);
    half depth=i.stone.z;
    half3 marl=rock*lerp(half3(.47,.38,.37),half3(1.2,.86,.55),saturate(1.7*patina.g));
    half3 c=marl*lit*(1-smoothstep(.14,.65,depth));
    // Narrow incandescent fissures provide an unambiguous edge in deep shade.
    half edge=abs(depth-.275+(patina.b-.5)*.058);
    half vein=1-smoothstep(.012,.05,edge);
    half smoke=sin(_Time.y*1.8+i.ws.x*.89+i.ws.z*1.33)*.1+.9;
    c+=half3(2.7,.58,.048)*(vein+.07*smoothstep(.16,.31,depth))*(.48+rock.g)*smoke;
    c=lerp(c,half3(.009,.004,.012),smoothstep(.34,.91,depth));
    return half4(c,1);
   }
   ENDHLSL
  }
 }
}
