#ifndef CHUD_TITAN_CARAPACE
#define CHUD_TITAN_CARAPACE

// The strips are shared by both tines. Reconstruct the distance along the
// neutral claw so that worn lips stay put even as Close and Crush deform it.
half3 PlateLight(half3 col, half3 base, float2 uv, float3 local, float3 n, float3 v,
                 float3 sunDir, float rim, float grain, float cap, float flash)
{
    float x = (frac(uv.y*3)-.024)/.952;
    float tine = step(1,uv.y*3);
    float tip = smoothstep(.52,1,x)*tine;
    float2 lip = shellWear(uv,grain);
    float2 plane = float2(local.x + .37*local.z,local.y - .57*local.z);
    float band = valueNoise(plane*float2(.79,1.42));
    float mineral = valueNoise(plane*float2(3.1,8.8)+band*.67);
    float width = max(length(ddx(plane)),length(ddy(plane)));
    float closeUp = 1-smoothstep(.019,.14,width);
    float grit = saturate(.58*grain+.42*mineral);
    float back = smoothstep(.1,.87,dot(-v,sunDir));
    float top = saturate(n.y*.62+.38);

    // Keep the painted low tones and dark seams. Compress the bright flakes
    // in the diffuse atlas before adding directional wear at exposed edges.
    half3 jade = half3(.046,.086,.078)*(.52+.55*band+.25*mineral);
    half3 amber = half3(.56,.34,.042)*(.65+.6*grit);
    float azimuth = (uv.x-.0125)/.975*6.2831853;
    float bite = smoothstep(.58,.98,-sin(azimuth))*tine;
    float scrape = smoothstep(.34,.73,mineral+.51*(grain-.5));
    float horn = saturate(.16*cap+.61*tip + (band-.5)*tip*.62 + bite*scrape*.29);
    half3 rock = lerp(jade,amber,horn)*(.53+.73*top);
    rock *= 1-.77*lip.x;
    half3 diffuse = col/(1+col*1.37);
    half3 plate = lerp(diffuse,rock,.47);
    plate += min(base,half3(.08,.14,.115))*.062;

    // Hairline fractures follow elongated strata. Fade at a pixel footprint
    // large enough to turn the fracture into an unstable subpixel highlight.
    float fault = abs(mineral-.5 + .21*(band-.5));
    float vein = (1-smoothstep(.005,.048,fault))*closeUp;
    float chips = smoothstep(.49,.76,grit+.15*(band-.5));
    float edge = lip.y*(.22+.78*chips);
    float glint = rim*(.04+.67*back)*(.13+.87*top)*(.34+.86*grit);
    float underside = smoothstep(.35,.89,-n.y);
    plate = lerp(plate,jade*(.51+.45*grit),underside*(1-cap)*.66);
    plate *= 1-.32*vein;
    plate += half3(.89,.43,.08)*rim*(.18+.42*back)*(.24+.76*grit);
    plate += half3(.85,.52,.19)*(edge*.39 + vein*chips*.15 + glint);
    plate += half3(.88,.49,.105)*(.18*bite*scrape+.34*rim*back*top);
    plate += half3(1,.8,.42)*smoothstep(.68,.95,grit)*(.19+.51*top)*closeUp;

    // A translucent sulphur core blooms only in the final portion of the
    // spike. A shorter near-white flash marks the exact point of contact.
    float burn = smoothstep(.894,1,x+.047*(grit-.5))*tine*(uv.y>.667?.55:1);
    float core = smoothstep(.965,1,x)*tine;
    plate += max(0,flash)*(half3(.63,.35,.042)*burn*(.61+.7*grit)
                           +half3(.99,.76,.28)*core*core);
    return plate;
}

#endif
