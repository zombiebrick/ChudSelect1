Shader "ChudSelect/Hemolymph"
{
 Properties {
    _Fibre("Muscle",2D)="white"{}
    _Cycle("Molt",Vector)=(0,0,0,0)
    _Fluid("Drain",Vector)=(0,0,0,0)
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_Fibre); SAMPLER(sampler_Fibre);
 CBUFFER_START(UnityPerMaterial)
 float4 _Cycle,_Fluid;
 CBUFFER_END
 struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 normal:TEXCOORD1; float3 raw:TEXCOORD2; float2 tag:TEXCOORD3; };
 V vert(float3 p:POSITION,float3 n:NORMAL,float2 tag:TEXCOORD0,float3 mid:TEXCOORD1){
    V o;
    o.tag=tag;
    o.raw=p;
    float t=_Cycle.x,beat=_Cycle.y,clock=_Cycle.z;
    float k=tag.x,seed=tag.y;
    
    float3 radial=normalize(float3(0,mid.y,mid.z)+.001);
    float3 fall=0;
    if(k<8.5){
        float emerge=smoothstep(42,49,t-seed*4);
        float size=emerge;
        if(k==7){
            // The old shell stays attached. Its scars close under the red growth.
            size=0;
        }else if(k==8){
            size=smoothstep(58,66,t-mid.x*.34-seed*1.7);
            size*=1-smoothstep(seed*.72,.24+seed*.72,_Fluid.z);
            p+=radial*.16*beat;
        }else{
            float hard=smoothstep(57,76,t);
            float expose=max(1-hard,smoothstep(.12,.75,_Fluid.z));
            p.yz*=lerp(.71,1,expose);
            if(k<3){
                float wave=sin(clock*5+mid.x*.83+seed*3);
                p+=n*(.17*beat+.065*wave);
                p.yz*=1+.034*beat;
            }
            if(k==5)p.x+=.48*(beat-.35);
        }
        p=mid+(p-mid)*size;
    }else if(k==12){
        float run=frac(clock*1.49+seed);
        float leak=saturate(1-_Fluid.x+_Fluid.y*2);
        float3 offset=p-mid;
        p=mid+offset*(leak*(1-run));
        p.xz*=1+run*2;
        fall.y=-4*run*run;
    }
    o.ws=TransformObjectToWorld(p)+fall;
    o.normal=TransformObjectToWorldNormal(n);
    o.pos=TransformWorldToHClip(o.ws);
    return o;
 }
 half4 frag(V i):SV_Target{
    float3 n=normalize(i.normal),v=GetWorldSpaceNormalizeViewDir(i.ws);
    Light key=GetMainLight();
    float3 h=normalize(v+key.direction);
    float shine=pow(saturate(dot(n,h)),31);
    float rim=pow(1-saturate(dot(n,v)),3);
    float3 p=i.raw;
    float k=round(i.tag.x),seed=i.tag.y;
    float beat=_Cycle.y;
    float2 uv=p.xy*.12+p.z*float2(.054,.067);
    half3 meat=SAMPLE_TEXTURE2D(_Fibre,sampler_Fibre,uv).rgb;
    float stria=SAMPLE_TEXTURE2D(_Fibre,sampler_Fibre,uv.yx*3.1).r;
    float direct=saturate(dot(n,key.direction));
    float3 c=float3(.18,.009,.032);
    if(k<3){
        c=k==0?float3(.54,.042,.067):k==1?float3(.28,.009,.034):float3(.89,.28,.15);
        c*=.49+meat.r+.53*stria+.37*beat;
        c+=float3(.21,.045,.028)*rim;
    }else if(k<6){
        c=k==3?float3(.029,.021,.03):k==4?float3(.53,.257,.079):float3(.51,.58,.61);
        c*=.51+stria;
        shine+=.44*pow(saturate(dot(n,h)),7);
    }else if(k==6){
        c=float3(.012,.32,.59)*(.38+.69*beat+.32*sin(p.x*1.8-_Cycle.z*8))*(1-_Fluid.y);
    }else if(k==7){
        c=float3(.079,.088,.038)*(.29+1.19*stria);
        return half4(c*(.54+.78*direct)+float3(.136,.087,.034)*(rim+.84*shine),1);
    }else if(k==8){
        c=float3(.68,.029,.015)*(.47+stria+.42*beat);
        c+=float3(.75,.16,.024)*rim;
    }else{
        float fill=(.28+.72*_Fluid.x)*(1-_Fluid.y);
        float meniscus=p.y+.057*sin(p.x*11+_Cycle.z*7)+.035*sin(p.z*7-_Cycle.z*5);
        float full=1-smoothstep(-.02,.02,meniscus+.76-1.52*fill);
        c=lerp(float3(.012,.039,.063),float3(.016,.8,2.3)*(.68+stria+.3*beat),full);
        if(k==11)c=float3(2.3,1.32,.11)*(.19+fill);
        if(k==12)c=float3(.09,1.31,2.4);
        c+=float3(.11,.37,.57)*rim;
    }
    return half4(c*(.6+.69*direct)+(.69*shine+.16*rim)*float3(1,.86,.77),1);
 }
 ENDHLSL
 }
 }
}
