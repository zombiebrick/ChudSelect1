Shader "ChudSelect/Tab Prism"
{
    Properties
    {
        _MainTex("Painted star",2D)="white"{}
        _Clock("Dream age",Float)=0
        _Aspect("Aspect",Float)=1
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
            float _Clock,_Aspect;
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
                // Fold the painted sticker atlas into mirrored sectors. The ring
                // breathes over the perimeter, leaving the reticle unobstructed.
                float2 p=(i.uv-.5)*float2(_Aspect,1);
                float r=length(p);
                float angle=atan2(p.y,p.x+.00001)/6.2831853;
                float sector=abs(frac(10*angle+.32*_Clock+.13*sin(r*12-_Clock*3))-.5)*2;
                float band=abs(frac(r*3.3-_Clock*.51)-.5)*2;
                float2 card=(float2(sector,band)*.94+.03+float2(0,0))/3;
                half4 stars=tex2D(_MainTex,card);
                half3 rainbow=.53+.47*cos(6.2831853*(angle*2-_Clock*.21+r*.95+sector*.21+float3(0,.67,.33)));
                float t=saturate(_Clock*4)*saturate((4-_Clock)*3);
                float visibility=smoothstep(.16,.55,r)*t;
                return half4(lerp(rainbow,stars.rgb,.47*stars.a),visibility*(.13+.31*stars.a+.11*band));
            }
            ENDCG
        }
    }
}
