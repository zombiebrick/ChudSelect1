#ifndef CHUD_ARENA_FINISH
#define CHUD_ARENA_FINISH
// Local match preview. Zero preserves the authored surfaces.
float4 _ArenaFinish; // road, masonry, foliage, shading
TEXTURE2D(_ArenaWall);
TEXTURE2D(_ArenaRoad);
TEXTURE2D(_ArenaBank);
SAMPLER(sampler_ArenaRoad);
SAMPLER(sampler_ArenaWall);
half3 arenaStone(float3 p,half3 normal)
{
    float3 axis=pow(abs(normal),4);
    axis/=max(.001,axis.x+axis.y+axis.z);
    return SAMPLE_TEXTURE2D(_ArenaWall,sampler_ArenaWall,p.zy*.17).rgb*axis.x
          +SAMPLE_TEXTURE2D(_ArenaWall,sampler_ArenaWall,p.xz*.17).rgb*axis.y
          +SAMPLE_TEXTURE2D(_ArenaWall,sampler_ArenaWall,p.xy*.17).rgb*axis.z;
}
half3 arenaLeaf(half3 col)
{
    if(_ArenaFinish.z<.5)return col;
    half light=dot(col,half3(.25,.62,.13));
    half3 dye=_ArenaFinish.z<1.5?half3(.92,1,.87):_ArenaFinish.z<2.5?
        half3(.39,1.26,.82):_ArenaFinish.z<3.5?half3(1.85,.63,.18):half3(1.12,1.62,2.15);
    return lerp(col,dye*light,_ArenaFinish.z<1.5?.57:.91);
}
half3 arenaShade(half3 colour)
{
    if(_ArenaFinish.w<.5)return colour;
    if(_ArenaFinish.w<1.5)return colour*.93+.009;
    // Wide, softened value bands. Retain the original hue and highlights.
    half y=dot(colour,half3(.2126,.7152,.0722));
    half v=.042+.069*smoothstep(.05,.098,y)+.118*smoothstep(.135,.205,y)
           +.19*smoothstep(.27,.4,y)+max(0,y-.47);
    return lerp(colour,colour*(v/max(y,.028)),.68);
}
#endif
