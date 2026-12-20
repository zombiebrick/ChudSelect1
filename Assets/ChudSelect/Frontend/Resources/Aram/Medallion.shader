Shader "ChudSelect/Aram/Medallion"
{
    Properties { _MainTex("Hero",2D)="black"{} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Gain;
            half4 frag(v2f_img input) : SV_Target
            {
                float2 p=input.uv*2-1;
                float r=length(p);
                half4 head=tex2D(_MainTex,input.uv);
                // Teal enamel with a diffuse pool behind the face.
                half3 enamel=lerp(half3(.008,.015,.026),half3(.054,.18,.19),
                    saturate(1.12-length(p-float2(-.13,.19))));
                half3 face=head.rgb*_Gain+enamel*(1-head.a);
                face*=1-.46*smoothstep(.68,.93,r);
                float edgeLight=.5+.5*dot(p,float2(-.55,.83));
                half3 bronze=lerp(half3(.24,.089,.025),half3(.96,.66,.26),saturate(edgeLight));
                half3 metal=bronze*(.61+.44*smoothstep(.88,.95,r));
                metal+=half3(.48,.32,.13)*(1-smoothstep(.002,.017,abs(r-.933)));
                half3 ink=half3(.008,.006,.012);
                half3 c=lerp(face,ink,smoothstep(.857,.868,r));
                c=lerp(c,metal,smoothstep(.883,.895,r));
                c=lerp(c,ink,smoothstep(.947,.957,r));
                c=lerp(c,bronze,smoothstep(.958,.966,r));
                c=lerp(c,ink,smoothstep(.977,.987,r));
                return half4(c,1-smoothstep(.988,1,r));
            }
            ENDCG
        }
    }
}
