Shader "ChudSelect/LeafburstWard"
{
    Properties { _Brushwork("Brushwork",2D)="white"{} _Wood("Timber",2D)="gray"{} _Grain("Earth",2D)="gray"{} _Flow("Ward time",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Wood);SAMPLER(sampler_Wood);
            TEXTURE2D(_Grain);SAMPLER(sampler_Grain);
            float _Flow;
            struct V {float4 pos:SV_POSITION; half4 tint:COLOR; float3 uv:TEXCOORD0; float3 world:TEXCOORD1;half fog:TEXCOORD2;};
            V vert(float3 p:POSITION,half4 c:COLOR,float3 uv:TEXCOORD0)
            {
                V o;
                o.world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.world);
                o.tint=c;o.uv=uv;
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float2 uv=i.uv.xy;
                half4 c=i.tint;
                half dirt=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*float2(4.,.74)).r;
                if(i.uv.z<1.)
                {
                    half stroke=Painted(float2(.35+.30*frac(uv.x),uv.y),0).a;
                    c.a*=stroke*saturate(.5+dirt);
                    c.rgb*=.54+.86*dirt+.31*stroke;
                }
                else if(i.uv.z<4.)
                {
                    float3 face=normalize(cross(ddy(i.world),ddx(i.world)));
                    Light sun=GetMainLight();
                    half3 light=.32+SampleSH(face)*.61+sun.color*abs(dot(face,sun.direction))*.78;
                    half grain=SAMPLE_TEXTURE2D(_Wood,sampler_Wood,uv).r;
                    c.rgb*=min(light,1.24)*(.19+grain*1.98);
                    c.rgb+=half3(1.15,.51,.092)*saturate(grain*2.-.82)*dirt;
                }
                else if(i.uv.z>11.5)
                {
                    // The mesh retires one gold leaf per countdown bay.
                    half thread=Painted(float2(.4+.2*uv.x,uv.y),8).a;
                    half bud=Painted(float2(.32+.46*uv.x,uv.y),14).a;
                    half3 rgb=c.rgb*thread+half3(1.94,1.21,.31)*bud;
                    return half4(MixFog(rgb,i.fog)*c.a,c.a*saturate(.52*thread+.76*bud));
                }
                else if(i.uv.z>10.5)
                {
                    half bark=SAMPLE_TEXTURE2D(_Wood,sampler_Wood,uv).r;
                    half vein=Painted(float2(.35+.3*uv.x,uv.y),8).a;
                    half sheen=Painted(float2(frac(uv.x*.55-_Flow*.78),uv.y),13).a;
                    c.rgb=c.rgb*(.27+bark)+half3(1.48,.88,.21)*vein*(.38+sheen);
                }
                else if(i.uv.z>9.5)
                {
                    half spark=Painted(uv,6).a;
                    return half4(MixFog(c.rgb*2.,i.fog)*spark*c.a,0.);
                }
                else if(i.uv.z>7.5 && i.uv.z<8.5)
                {
                    half rim=Painted(float2(.34+.32*uv.x,.5*uv.y),8).a;
                    half veil=Painted(float2(frac(uv.x-_Flow*.12),1.-uv.y),2).a;
                    half amount=(rim+.19*veil)*c.a;
                    return half4(MixFog(c.rgb,i.fog)*amount,.46*amount);
                }
                else if(i.uv.z>5.5)
                {
                    half grain=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,float2(uv.x-_Flow*.78,uv.y)).r;
                    half stroke=Painted(float2(.15+.7*uv.x,uv.y),0).a;
                    half vein=Painted(float2(.18+.64*uv.x,uv.y),8).a;
                    c.rgb=c.rgb*(.62+grain)+half3(.59,.32,.044)*vein;
                    c.a*=saturate(stroke*.73+vein*.64);
                }
                return half4(MixFog(c.rgb,i.fog)*c.a,c.a);
            }
            ENDHLSL
        }
    }
}
