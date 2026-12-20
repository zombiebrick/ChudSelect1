Shader "ChudSelect/BriarStroke"
{
    Properties { _Brushwork("Brushwork",2D)="white"{} _Grain("Grain",2D)="white"{} _Rock("Rock",2D)="white"{} _Leaf("Leaf",2D)="white"{} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/ChudSelect/Frontend/Match/CombatArt.hlsl"
            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
            TEXTURE2D(_Leaf); SAMPLER(sampler_Leaf);
            TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
            struct V { float4 p:SV_POSITION; half4 c:COLOR;float3 uv:TEXCOORD0; };
            V vert(float3 p:POSITION,half4 c:COLOR,float3 uv:TEXCOORD0)
            {
                V o;
                o.p=TransformObjectToHClip(p);
                o.c=c;o.uv=uv;
                return o;
            }
            half4 frag(V i, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC):SV_Target
            {
                float2 uv=i.uv.xy;
                float kind=i.uv.z;
                half4 col=i.c;
                if(kind<.5)
                {
                    half4 stroke=Painted(uv,0);
                    col.rgb*=1.65;
                    col.a*=stroke.a;
                }
                else if(kind<2.5)
                {
                    half4 leaf=SAMPLE_TEXTURE2D(_Leaf,sampler_Leaf,uv);
                    col.rgb*=.58+leaf.r*.67;
                    col.a*=lerp(kind<1.5?.45:.05,1,leaf.a);
                }
                else if(kind<3.5)
                {
                    half4 rock=SAMPLE_TEXTURE2D(_Rock,sampler_Rock,uv);
                    col.rgb*=.54+rock.rgb*2;
                    col.a*=.46+.54*rock.a;
                }
                else if(kind>6.5)
                {
                    half4 art=Painted(float2(1-uv.x,uv.y),kind>10.5?15:kind>9.5?8:0);
                    half3 tint=kind>11.5 || (kind>8.5 && kind<9.5)
                        ?half3(3.2,1.75,.65):half3(1.35,2.15,1.68);
                    col=half4(art.rgb*tint,art.a*col.a);
                }
                else if(kind>5.5)
                {
                    // The stem is closed. Discard the back wall in this transparent pass.
                    clip(IS_FRONT_VFACE(facing,1.0,-1.0));
                    half grain=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*float2(3,.42)).r;
                    half bark=SAMPLE_TEXTURE2D(_Rock,sampler_Rock,uv*float2(1,.56)).r;
                    half ridge=sin(uv.x*56.55+grain*5+bark*2);
                    col.rgb*=.62+grain*.58+bark*.63+.19*ridge;
                }
                else
                {
                    if(kind<4.5)
                    {
                        half4 art=Painted(float2(1-uv.x,uv.y),8);
                        col.rgb*=art.rgb*1.75;
                        col.a*=art.a;
                    }
                    else
                    {
                        half n=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv+_Time.y*.37).r;
                        col.a*=saturate(n*2.4+.12);
                    }
                }
                return col;
            }
            ENDHLSL
        }
    }
}
