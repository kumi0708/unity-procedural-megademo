#include "Underwater.hlsl"
struct FishData { float4 p; float4 f; float4 q; };
StructuredBuffer<FishData> _FishBuf;
void MDVertex(inout MDVert v,float t)
{
    FishData d=_FishBuf[MDInstance()]; float3 f=d.f.xyz, r=normalize(cross(float3(0,1,0),f)+float3(1e-4,0,0)), u=cross(f,r);
    float3 q=v.positionOS, n=v.normalOS; float seed=abs(d.q.w); float bank=.35*sin(d.f.w+t*.7); 
    q.y*=lerp(.85,1.2,frac(seed*7.3)); float w=sin(q.x*5-t*(12+5*seed)+d.f.w); q.z+=w*.085*(.55-q.x); n.x+=.3*cos(q.x*5-t*(12+5*seed)+d.f.w)*n.z*.4;
    float cb=cos(bank), sb=sin(bank); q.yz=float2(q.y*cb-q.z*sb,q.y*sb+q.z*cb); n.yz=float2(n.y*cb-n.z*sb,n.y*sb+n.z*cb); q*=d.p.w;
    float3 P=(t==_DT)?d.p.xyz:d.q.xyz;
    q*=smoothstep(2.2,5,distance(P,_WorldSpaceCameraPos)); // the shoal keeps clear of the viewer
    v.uv0=float4(v.positionOS,seed); v.uv1=float4(d.q.w<0?2:1,0,0,0);
    v.positionOS=P+f*q.x+u*q.y+r*q.z; v.normalOS=normalize(f*n.x+u*n.y+r*n.z); v.tangentOS=float4(f,1);
}
void MDSurface(MDIn i,inout MDOut o)
{
    float y=i.uv0.y, x=i.uv0.x, seed=i.uv0.w; float back=smoothstep(.01,.075,y); bool small=i.uv1.x>1.5;
    float3 silver=lerp(float3(.55,.62,.66),float3(.70,.66,.52),small?.7:.0); float3 al=lerp(silver,float3(.035,.085,.13),back);
    float sc=.88+.12*sin(x*160)*sin(y*190+x*60); al*=sc; al=lerp(al,float3(.55,.45,.12),smoothstep(.014,.0,abs(y-.030))*.6*(small?1:.35));
    float eye=length(float2(x-.36,(y-.028)*1.0)); al=eye<.022?float3(.01,.01,.012):al; if(eye<.032&&eye>=.022) al=float3(.6,.6,.5);
    o.albedo=al; o.metallic=.55*(1-back)*step(-.42,x); o.smoothness=.68; 
    float fr=pow(1-saturate(dot(o.normal,i.V)),3); float3 R=reflect(-i.V,o.normal); o.emissive=al*(waterColor(o.normal)*2.2+float3(.02,.11,.14)*_WaterLight)+waterColor(R)*(.30+.7*fr)*(1-.6*back)+pow(saturate(dot(R,_WaterSun)),14)*float3(.6,.95,.98)*1.5*_WaterLight*(1-back);
}
