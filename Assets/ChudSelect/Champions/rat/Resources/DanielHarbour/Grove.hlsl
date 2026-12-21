#ifndef FALLOW_GROVE_INCLUDED
#define FALLOW_GROVE_INCLUDED
float3 lampRay(float3 world,float3 first)
{
    // Eight equidistant lamps. Fold into the closest octant in camera-independent space.
    float2 axis=normalize(first.xz+float2(.00001,.00001));
    float2 side=float2(-axis.y,axis.x);
    float2 p=float2(dot(world.xz,axis),dot(world.xz,side));
    float2 corner=abs(p);
    float2 l=corner.x>corner.y?float2(1,0):float2(0,1);
    if(min(corner.x,corner.y)>.41421356*max(corner.x,corner.y)) l=.70710678;
    float2 q=l*lerp(-1.0,1.0,step(0,p))*20.63;
    return float3((axis*q.x+side*q.y).x,1.94,(axis*q.x+side*q.y).y)-world;
}
half3 lantern(float3 p,half3 n,float3 first)
{
    float3 ray=lampRay(p,first);
    float d2=dot(ray,ray);
    float flutter=.96+.045*sin(_Time.y*6.72+dot(p+ray,float3(.63,.87,.25)));
    return half3(1,.326,.061)*flutter*16.0*saturate(.21+dot(n,ray)*rsqrt(.05+d2))*saturate(1-d2/43)/(1.25+d2);
}
half3 horizon(float3 p,half3 c,float3 sun)
{
    float3 v=p-_WorldSpaceCameraPos;
    float d=length(v);
    float light=pow(saturate(dot(v/max(.001,d),sun)),5);
    float low=exp(-max(0,p.y)*.068);
    float a=1-exp(-max(0,d-9)*(.012+.009*low));
    return lerp(c,lerp(half3(.215,.27,.394),half3(.94,.58,.324),light),a);
}
float gustField(float3 p)
{
    return sin(dot(p,float3(1.32,.6,.31))-_Time.y*2.51)*.62+
        sin(dot(p,float3(.3,.71,-1.8))-_Time.y*5.4)*.38;
}
float coverFade(float3 p,float3 actor)
{
    float3 toward=actor-_WorldSpaceCameraPos;
    float3 delta=p-_WorldSpaceCameraPos;
    float t=saturate(dot(toward,delta)/max(.01,dot(toward,toward)));
    return smoothstep(.52,2.7,length(delta-t*toward)+smoothstep(.87,1,t)*3);
}
// Signed distance in metres to the edge of the Titan court paving.
// Both the ground and the grass use this so the sight lines stay open.
float titanPavingEdge(float2 xz)
{
    float2 route=float2(18,-9);
    float2 south=float2(abs(xz.x),xz.y+5);
    float track=length(south-route*saturate(dot(south,route)/dot(route,route)));
    float crossStreet=abs(xz.y-13)+max(0,abs(xz.x+5)-18);
    float fork=smoothstep(1,20,xz.y);
    float climb=abs(abs(xz.x)-11+5*fork+sign(xz.x)*fork*(1-fork)*5);
    climb+=max(0,abs(xz.y-11)-9);
    float nave=min(length(xz)-7.75,abs(xz.x)-3.64);
    return min(nave,min(climb-1.55,min(crossStreet-2.05,track-1.64)));
}
#endif
