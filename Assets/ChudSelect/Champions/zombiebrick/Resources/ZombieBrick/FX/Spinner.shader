Shader "ChudSelect/Spinning Pickle"
{
    Properties
    {
        _MainTex("Source still",2D)="white"{}
        _Turn("Turn",Float)=0
        _Icon("Icon",Float)=0
        _Tint("Tint",Color)=(1,1,1,1)
    }
    SubShader
    {
        Tags{"Queue"="Overlay" "RenderType"="Transparent"}
        Cull Off ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Turn,_Icon;
            fixed4 _Tint;
            struct Varying {float2 uv:TEXCOORD0;float4 vertex:SV_POSITION;};
            Varying vert(appdata_img v)
            {
                Varying o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord;
                return o;
            }
            fixed4 frag(Varying i):SV_Target
            {
                float2 p=i.uv-.5;
                float x=cos(_Turn);
                float width=max(.036,abs(x));
                p.x*= (x<0?-1:1)/width;
                p/=max(.5,1+.22*p.x*sin(_Turn));
                clip(.5-max(abs(p.x),abs(p.y)));
                float2 pixel=lerp(float2(1124,412)+656*p,float2(1220,583)+312*p,_Icon);
                float3 c=tex2D(_MainTex,pixel/float2(1920,1080)).rgb;
                // The workbench is neutral grey. Retain the ink contour and the pale eyes and brow.
                #if defined(UNITY_COLORSPACE_GAMMA)
                float3 rgb=c;
                #else
                float3 rgb=LinearToGammaSpace(c);
                #endif
                float matte=max(smoothstep(.04,.13,rgb.g-rgb.b),1-smoothstep(.16,.39,rgb.g));
                matte=max(matte,smoothstep(.71,.84,rgb.g));
                return fixed4(rgb,matte)*_Tint;
            }
            ENDCG
        }
    }
}
