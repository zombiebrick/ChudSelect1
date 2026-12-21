Shader "Hidden/Ben/Maximum"
{
    Properties { _MainTex("Drawing",2D)="white" {} _Poster("Poster",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZTest Always Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Poster;
            half4 frag(v2f_img i):SV_Target
            {
                float2 uv=i.uv;
                if(_Poster<.5)
                {
                    // The two expressions occupy adjacent halves of Ben's face atlas.
                    uv.x=.539+(frac(uv.x*2)-.505)*.72;
                    uv.y=.08+uv.y*.88;
                    return tex2D(_MainTex,uv);
                }
                float2 d=uv-.5;
                float2 p=d*2;
                if(_Poster>3.5)
                {
                    float dist=abs(p.x*p.y)*9+dot(p,p);
                    return half4(lerp(float3(1,1,1),float3(.43,.78,1),saturate(dist)),1-smoothstep(.92,1,dist));
                }
                if(_Poster>2.5)
                {
                    // Brilliant cut, five crown facets and a split pavilion.
                    float x=abs(p.x),y=p.y+.1;
                    float rim=max(max(y-.66,x+.62*y-1.04),max(x-.92,.93*x-y-.81));
                    float crown=step(.185,y);
                    float facet=step(x,.43*(y+.81));
                    float3 color=lerp(float3(.035,.15,.97),float3(.1,.83,1),facet);
                    if(crown>0)color=lerp(float3(.1,.38,.99),float3(.84,1,1),step(x,.33+.5*(.67-y)));
                    if(p.x<0)color*=.65;
                    if(abs(y-.185)<.025 || abs(x-.43*(y+.81))<.018 || rim>-.045)color=float3(.78,1,1);
                    return half4(color,1-smoothstep(0,.016,rim));
                }
                if(_Poster>1.5)
                {
                    float x=abs(p.x),y=p.y;
                    float cap=length(float2(x,(y-.16)*1.26))-.84;
                    float foot=length(float2(x,max(0,-y-.39)*2.6))-.84;
                    float edge=max(y>.16?cap:foot,x-.88);
                    float3 bun=float3(.97,.35,.033);
                    float3 color=y>.17?bun+float3(.02,.3,.09)*saturate(y):y>.04?float3(.25,.72,.035):
                        y>-.09?float3(.92,.045,.007):y>-.21?float3(1,.76,.025):y>-.46?float3(.19,.037,.01):bun;
                    if(y>.36 && length(frac(p*float2(4,6))-.5)<.17)color=float3(1,.93,.62);
                    if(edge>-.056)color=float3(.105,.03,.016);
                    return half4(color,1-smoothstep(0,.016,edge));
                }
                float a=atan2(d.y,d.x);
                float ray=pow(saturate(.5+.5*sin(a*76+sin(a*19)*5)),5);
                float r=length(d);
                float v=smoothstep(.22,.66,r);
                half3 c=lerp(half3(.012,.016,.048),half3(.54,.018,.026),v);
                c+=ray*half3(.58,.48,.46);
                return half4(c,v*(.59+.4*ray));
            }
            ENDHLSL
        }
    }
}
