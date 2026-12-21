#ifndef CHUD_TITAN_IRIS_INCLUDED
#define CHUD_TITAN_IRIS_INCLUDED

// Shared by both eyes, the spectacles and the ridge. The cloud coordinates
// follow the viewing ray so the two Blender meshes share the same fog.
float SummitBank(float3 ray)
{
    float2 uv=ray.xy*float2(10,57)+float2(_HuntCloud.x>.5?0:.026*_Time.y,0);
    return .63*valueNoise(uv)+.25*valueNoise(uv*2.3)+.12*valueNoise(uv*5.8);
}
half3 SummitVeil(float3 ray,float3 skull,float altitude,float rise,half3 sky,half3 rock,half3 surface,float visibility)
{
    float bank=SummitBank(ray);
    float wake=smoothstep(.41,.92,rise);
    float air=smoothstep(70,145,altitude);
    half3 under=lerp(sky,rock*half3(1.28,1.09,.78)+half3(.049,.031,.011),
        visibility*(1-wake)*smoothstep(.16,.29,ray.y+.07*(bank-.5))*.64);
    float fury=saturate(rise-1);
    surface*=lerp(half3(1,1,1),half3(1.17,.86,.76),fury);
    if(_HuntCloud.x<.5)return lerp(under,surface,saturate(visibility*wake*air));
    // Keep the eye strip solid. A fixed cloud shelf overlaps
    // the brow and jaw while the same silhouette changes from rock to shell.
    float storm=SummitBank(ray+float3(.08,.031,0));
    float lip=skull.y+14*(bank-.5)+6*(storm-.5);
    float clear=smoothstep(-11,-6,lip)*(1-smoothstep(-2,9,lip));
    half3 shelf=lerp(half3(.013,.018,.021),half3(.094,.084,.063),smoothstep(.26,.85,storm));
    half3 summit=lerp(rock*.71,surface*(.56+.44*clear),wake*air);
    summit=lerp(summit,shelf,(1-clear)*(.24+.5*bank));
    // A nearly black brow remains integrated into the fixed cloud bank.
    // The separate eye mesh keeps its natural amber highlights.
    if(_Kind==2){
        half3 umbra=lerp(half3(.005,.009,.013),half3(.039,.039,.035),storm);
        summit=lerp(summit,umbra,(.75+.13*_HuntCloud.w)*wake);
        summit=lerp(summit,shelf,.78*(1-clear)*wake);
    }
    return lerp(sky,RidgeStorm(summit,ray),saturate(visibility));
}

// Project along the exported axes.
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
    // Preserve the pupil and glass. Only the gold ring catches the fever light.
    result*=lerp(half3(1,1,1),half3(1.18,.40,.24),flash*saturate(white+gold));
    return result+half3(1.48,.12,.02)*flash*(gold+.16*white+.25*vessel*white);
}
#endif
