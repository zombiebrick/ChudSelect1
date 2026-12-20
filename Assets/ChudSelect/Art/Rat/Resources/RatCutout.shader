Shader "ChudSelect/PortraitCutout"
{
    Properties { _MainTex ("Daniel",2D)="black"{} }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 frag(v2f_img i) : SV_Target
            {
                half4 c=tex2D(_MainTex,i.uv);
                c.rgb*=half3(1.15,1.04,.98);
                c.a*=smoothstep(0,.24,i.uv.y)*smoothstep(0,.08,min(i.uv.x,1-i.uv.x));
                return c;
            }
            ENDCG
        }
    }
}
