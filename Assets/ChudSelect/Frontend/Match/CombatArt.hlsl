#ifndef CHUD_COMBAT_ART
#define CHUD_COMBAT_ART
TEXTURE2D(_Brushwork); SAMPLER(sampler_Brushwork);
half4 Painted(float2 uv,float motif)
{
    float id=floor(motif+.5);
    float2 offset=float2(fmod(id,4),3-floor(id/4));
    float2 pos=(offset+lerp(.009,.991,saturate(uv)))*.25;
    half4 ink=SAMPLE_TEXTURE2D(_Brushwork,sampler_Brushwork,pos);
    float2 border=min(uv,1-uv);
    ink.a*=smoothstep(0,.045,min(border.x,border.y));
    return ink;
}
#endif
