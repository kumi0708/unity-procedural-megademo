#ifndef WHALE_SWIM
#define WHALE_SWIM
// Shared by the skin and the surface particles. CPU mirror: Runtime/Scenes/Life/WhaleGeometry.cs (WhaleSwim).
float4x4 _WhaleM, _WhaleMP; float _WhaleBend, _WhaleBendP; float _PrevA; float _WhaleRest; // 1 = rest pose (generation view)
float3 whaleSwim(float3 p,float part,float t,float bend)
{
    float w=t*1.9;
    if(part>1.5&&part<3.5)
    {
        float sd=part<2.5?1:-1, z=p.z*sd, sp=max(z-1,0), k=smoothstep(0,1.1,sp);
        float a=(.26*sin(w*.5+.6-sp*.28)+.04)*k*(1-_WhaleRest); float y=p.y+.78, zz=z-1, sa,ca; sincos(a,sa,ca);
        p.y=-.78+y*ca+zz*sa; z=1+zz*ca-y*sa; p.z=z*sd; p.x-=sp*.09*sin(w*.5-.5)*k;
    }
    float d=-p.x, s=max(d/14,0); const float pv=13.1; float e=max(d-pv,0), dm=min(d,pv); s=min(s,e>0?pv/14:s);
    float A=.05+1.15*pow(s+1e-6,2.2), dA=1.15*2.2*pow(s+1e-6,1.2)/14; A*=(1-_WhaleRest)*(1+_PrevA); dA*=(1-_WhaleRest)*(1+_PrevA);
    float ph=dm*.30-w, yc=A*sin(ph), slope=atan(dA*sin(ph)+A*.30*cos(ph));
    float2 b=float2(-dm+p.y*sin(slope),yc+p.y*cos(slope));
    if(e>0){ float g=slope+.42*cos(ph+.5)*smoothstep(0,.5,e)*(1-_WhaleRest); b=float2(-dm-e*cos(g)+p.y*sin(g),yc+e*sin(g)+p.y*cos(g)); }
    float q=max(d-4,0); return float3(b,p.z+bend*q*q*.01);
}
float3 whaleWorld(float3 p,float part,float t){ bool prev=t!=_DT; return mul(prev?_WhaleMP:_WhaleM,float4(whaleSwim(p,part,t,prev?_WhaleBendP:_WhaleBend),1)).xyz; }
void whaleFrame(float3 p,float3 n,float part,float t,out float3 P,out float3 N,out float3 T)
{
    float3 a=normalize(cross(n,abs(n.z)<.9?float3(0,0,1):float3(0,1,0))), b=cross(n,a); const float h=.02;
    P=whaleWorld(p,part,t); T=whaleWorld(p+a*h,part,t)-P; float3 B=whaleWorld(p+b*h,part,t)-P;
    N=normalize(cross(T,B)); T=normalize(T); float3 n0=mul((float3x3)_WhaleM,n); if(dot(N,n0)<0) N=-N;
}
#endif
