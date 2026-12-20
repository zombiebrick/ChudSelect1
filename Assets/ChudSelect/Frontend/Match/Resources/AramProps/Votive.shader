Shader "ChudSelect/Aram/Votive"
{
    Properties
    {
        _City("City",Float)=0
        _Ford("Stream bank",Float)=0
        _Monument("Monument",Float)=0
        _Patina("Stone and leather",2D)="gray"{}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Assets/ChudSelect/Champions/rat/Resources/DanielHarbour/Grove.hlsl"
        TEXTURE2D(_Patina);
        SAMPLER(sampler_Patina);
        CBUFFER_START(UnityPerMaterial)
            float _City;
            float _Ford;
            float _Monument;
        CBUFFER_END
        float3 bankWind(float3 p)
        {
            if(_Ford>.5)
            {
                float sway=sin(p.x*1.2+p.z*.68-_Time.y*2.5)+.32*sin(p.x*3.3-_Time.y*4.8);
                // Anchor reeds at the mud line, leave short bank stones still.
                p.xz+=float2(.09,.035)*sway*smoothstep(.47,1.28,p.y);
            }
            return p;
        }
        ENDHLSL
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            struct Attributes
            {
                float3 pos:POSITION;
                float3 normal:NORMAL;
                float4 paint:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 clip:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float4 paint:TEXCOORD2;
                float4 localFog:TEXCOORD3;
            };
            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.world=TransformObjectToWorld(bankWind(v.pos));
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                int kind=(int)round(v.paint.w*255);
                float3 color=pow(abs(v.paint.rgb),2.2);
                if(kind==1)color=lerp(color,float3(.32,.043,.024),_City);
                if(kind==2)color=lerp(color,float3(.84,.18,.034),_City);
                if(kind==3)color=lerp(float3(.033,1,.68),float3(1,.22,.027),_City);
                float emission=kind==3?1.25:kind==4?2.6:kind>=32?2.5*(1-saturate((kind-32)/223.)):0;
                o.paint=float4(color,emission);
                o.localFog=float4(v.pos,ComputeFogFactor(o.clip.z));
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 c=i.paint.rgb;
                float3 n=normalize(i.normal);
                float3 v=GetWorldSpaceNormalizeViewDir(i.world);
                float rim=pow(1-saturate(abs(dot(v,n))),3);
                Light key=GetMainLight(TransformWorldToShadowCoord(i.world));
                float3 p=i.localFog.xyz;
                float2 uv=float2(p.x*.81+p.z*.63,p.y+.24*p.z);
                float patina=LinearToSRGB(SAMPLE_TEXTURE2D(_Patina,sampler_Patina,uv*.81).rgb).r;
                c*=lerp(.57,1.44,patina);
                if(_Monument>.5)
                {
                    // Triplanar pitting follows curved metal and wood without dragging
                    // the texture along individual facets. Share the parish stone map.
                    float3 wt=n*n;wt*=wt;wt/=max(.0001,dot(wt,float3(1,1,1)));
                    float3 grain=LinearToSRGB(
                        SAMPLE_TEXTURE2D(_Patina,sampler_Patina,p.xy*.68).rgb*wt.z+
                        SAMPLE_TEXTURE2D(_Patina,sampler_Patina,p.yz*.68).rgb*wt.x+
                        SAMPLE_TEXTURE2D(_Patina,sampler_Patina,p.xz*.68).rgb*wt.y);
                    float2 upright=float2(p.x+p.z*.63,p.y);
                    float3 runs=LinearToSRGB(SAMPLE_TEXTURE2D(_Patina,sampler_Patina,upright*float2(.83,.085)).rgb);
                    float pit=smoothstep(.31,.68,.48*grain.g+.32*runs.b+.20*patina);
                    float moss=smoothstep(.38,.65,runs.r*.36+grain.g*.4+.2*n.y+.22*saturate(1-p.y*.48));
                    float core=smoothstep(.08,1.62,i.paint.w);
                    float copper=smoothstep(.02,.18,c.r-c.b);
                    float3 oxide=lerp(float3(.034,.066,.033),float3(.026,.079,.077),copper);
                    float3 lichen=lerp(float3(.028,.043,.015),float3(.131,.16,.053),grain.g);
                    float3 base=lerp(c,dot(c,float3(.26,.64,.10)).xxx,.26);
                    base*=lerp(.38,.91,pit)*lerp(float3(.87,.91,.85),float3(.81,.88,.96),_City);
                    base=lerp(base,oxide,.63*copper*smoothstep(.45,.73,runs.b*.44+grain.b*.56));
                    base=lerp(base,lichen,moss*.77);
                    base*=.53+.47*smoothstep(0,.7,p.y);
                    n=normalize(n+(grain-.5)*.39+(runs-.5)*float3(.24,.08,.22));
                    float facing=saturate(dot(n,v));
                    float3 light=SampleSH(n)+.09+key.color*key.shadowAttenuation*(.08+.62*saturate(dot(n,key.direction)));
                    float3 surface=base*light;
                    float bounced=(.45+.55*max(0,n.y))*(1-smoothstep(1.4,4.5,p.y));
                    surface+=bounced*(.008+.017*pit)*lerp(float3(.55,.86,.76),float3(.91,.82,.67),_City);
                    surface+=.024*rim*float3(.57,.72,.89);
                    float glint=pow(saturate(dot(n,SafeNormalize(key.direction+v))),26);
                    surface+=key.color*glint*(.012+.069*copper)*key.shadowAttenuation;
                    // Flawed sea glass with a luminous centre, a dark rim and irregular seams.
                    float vein=abs(frac(p.y*1.1+grain.b*.48+.22*runs.g+.17*sin(3*p.x+1.7*p.z))-.5);
                    float current=.86+.14*sin(2*p.y+3*runs.r-_Time.y*1.15);
                    float3 glass=lerp(float3(.116,.50,.35),float3(.72,.39,.123),_City);
                    glass*=current*(.32+.83*facing*facing)*(.55+.68*pit);
                    glass+=float3(.12,.135,.094)*(.32+pit)*smoothstep(.39,.49,vein);
                    glass+=glint*.19;
                    surface=lerp(surface,glass,core);
                    return half4(horizon(i.world,surface,key.direction),1);
                }
                float3 lit=c*(.24+SampleSH(n)+key.color*saturate(dot(n,key.direction))*key.shadowAttenuation);
                float bevel=pow(saturate(dot(n,SafeNormalize(key.direction+v))),18);
                float metal=saturate((c.r-c.b)*3.4)*saturate(4*c.g);
                lit+=bevel*key.shadowAttenuation*key.color*(.024+metal*.27);
                float emanation=1+.075*sin(4*p.y-_Time.y*1.3);
                lit+=i.paint.w*(i.paint.rgb*(.52+.37*abs(dot(n,v)))*emanation+.22*rim);
                return half4(MixFog(lit,i.localFog.w),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex castShadow
            #pragma fragment shadowFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection;
            float3 _LightPosition;
            struct ShadowInput
            {
                float3 pos:POSITION;
                float3 normal:NORMAL;
                float4 paint:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            float4 castShadow(ShadowInput i):SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 p=TransformObjectToWorld(bankWind(i.pos));
                float3 n=TransformObjectToWorldNormal(i.normal);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 l=normalize(_LightPosition-p);
                #else
                    float3 l=_LightDirection;
                #endif
                float4 h=TransformWorldToHClip(ApplyShadowBias(p,n,l));
                #if UNITY_REVERSED_Z
                    h.z=min(h.z,h.w*UNITY_NEAR_CLIP_VALUE);
                #else
                    h.z=max(h.z,h.w*UNITY_NEAR_CLIP_VALUE);
                #endif
                return h;
            }
            half4 shadowFragment():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
