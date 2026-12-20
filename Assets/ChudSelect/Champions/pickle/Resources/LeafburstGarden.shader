Shader "ChudSelect/LeafburstGarden"
{
    Properties { _Clock("Growth",Vector)=(0,0,0,0) _Edge("Team",Color)=(.23,.46,.29,1) }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma multi_compile_fog
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Clock;
            half4 _Edge;
            CBUFFER_END
            struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 tint:COLOR;half fog:TEXCOORD1;};
            V vert(float3 p:POSITION,float3 root:TEXCOORD0,half4 color:COLOR)
            {
                float seed=root.y;
                float h=saturate(p.y);
                float growth=smoothstep(0.,.39,_Clock.x-.17*frac(seed*.463)-.12*h);
                growth*=1.-smoothstep(.0,1.,_Clock.w);
                float wind=_Clock.y*3.85+seed;
                float2 ray=normalize(root.xz);
                float sway=.11*sin(wind+h*3.)+.036*cos(wind*2.4);
                p.xz+=float2(-ray.y,ray.x)*h*sway+ray*h*h*_Clock.z*.19;
                p.xz*=growth*(.72+.28*growth);
                p.y*=growth*(1.+.21*_Clock.z);
                p.xz+=root.xz;
                p.y-=.076;
                V o;
                o.world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.world);
                o.fog=ComputeFogFactor(o.pos.z);
                float tip=h*h*(.06+.055*sin(wind)+.14*_Clock.z);
                o.tint=color.rgb*(.87+h*.43)+_Edge.rgb*tip;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 face=normalize(cross(ddy(i.world),ddx(i.world)));
                Light sun=GetMainLight();
                half3 light=SampleSH(face)*.68+.25+.75*sun.color*abs(dot(face,sun.direction));
                return half4(MixFog(i.tint*light,i.fog),1);
            }
            ENDHLSL
        }
    }
}

