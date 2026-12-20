#ifndef CHUD_TITAN_IRIS_INCLUDED
#define CHUD_TITAN_IRIS_INCLUDED

// Include after EveningSky.hlsl. The eye root stays upright during the ascent.
// Project along the exported axes without adding translation from the flight.
half3 IrisLight(half3 paint,float3 pos,float3 n,float3 v,float rim,float sheen,float flash)
{
    float2 p=mul((float3x3)GetObjectToWorldMatrix(),pos).xy;
    float2 q=float2(p.x,p.y+.09*p.x);
    float grain=valueNoise(p*5.1);
    float cloud=valueNoise(p*.58);
    float jade=smoothstep(.025,.095,paint.g-paint.r)*(1-smoothstep(.04,.13,paint.r));
    float gold=smoothstep(.045,.105,min(paint.r,paint.g)-paint.b);
    float white=smoothstep(.14,.34,paint.b)*(1-smoothstep(.61,.74,paint.g));
    float glint=smoothstep(.66,.84,paint.g);
    float height=q.y+.017*q.x*q.x;
    float lidShade=1-.69*smoothstep(.3,5.5,height);
    half3 result=paint*lerp(.91,1.05,grain);
    result*=lerp(1,lidShade,saturate(white+gold));
    result*=lerp(1,.43+.55*cloud+.3*grain+.21*n.y,jade);

    // Fine capillaries wind toward the outer corners, under a warm tear film.
    float2 branch=float2(abs(q.x),q.y)*float2(.69,1.76);
    branch.y+=.31*cloud+.16*grain-.027*branch.x*q.y;
    float thin=abs(valueNoise(branch)-.48);
    float vessel=(1-smoothstep(.012,.074,thin))*smoothstep(5.3,12,abs(q.x));
    result*=lerp(half3(1,1,1),half3(.94,.43,.32),vessel*white*.31);
    result+=white*half3(.12,.037,.017)*smoothstep(5,14,abs(q.x));

    // The Blender iris already has radial fibres. Darken valleys and light
    // the inner ring without putting any emission into the pupil.
    result*=lerp(half3(1,1,1),half3(1.34,.83,.31)*(.6+.65*grain),gold);
    result+=gold*half3(.47,.23,.04)*smoothstep(.34,.61,paint.r);
    float2 uv=q+float2(v.x,v.y)*1.45;
    float reflection=abs(uv.y+.046*uv.x*uv.x-2.42);
    float skylight=(1-smoothstep(.02,.57,reflection))*(1-smoothstep(3,9,abs(q.x)));
    result+=half3(.18,.26,.36)*skylight*(.32+.71*cloud);
    result+=half3(1.07,.88,.59)*glint;
    result+=half3(.18,.21,.22)*rim+.16*sheen;
    return result+half3(1.53,.41,.08)*flash*(.07+gold+white*.56);
}
#endif
