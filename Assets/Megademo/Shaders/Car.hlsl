#include "CityCommon.hlsl"
struct CarData { int first; int count; float len; float s0; float4 look; };
StructuredBuffer<float4> _LanePts; StructuredBuffer<CarData> _Cars; float _CarFade;
float3 lanePt(CarData c,float s){ float x=clamp(s/4,0,c.count-1.001); int i=(int)x; return lerp(_LanePts[c.first+i].xyz,_LanePts[c.first+i+1].xyz,x-i); }
void MDVertex(inout MDVert v,float t)
{
    CarData c=_Cars[MDInstance()]; float s=c.s0+14*t; s-=floor(s/c.len)*c.len; float L=(c.count-1)*4.; float vis=step(1,s)*step(s,L-6); float3 p=lanePt(c,s), f=lanePt(c,s+2.2)-lanePt(c,s-2.2); f=normalize(f+float3(1e-5,0,0)); float3 r=normalize(cross(float3(0,1,0),f)), u=cross(f,r);
    float3 q=v.positionOS, n=v.normalOS; float k=c.look.y; float part=v.uv1.x; q*=float3(1,lerp(.95,1.12,k),lerp(.92,1.08,c.look.z)); if(c.look.w>.5){ q.y=part==2?.85+(q.y-.85)*2.1:q.y*1.12; q.z=part==2?lerp(-2.15,1.35,saturate((q.z+1.75)/2.8)):q.z; } q*=vis;
    v.uv0=float4(v.positionOS,c.look.x); v.uv1=float4(part,c.look.y,c.look.z,0); v.positionOS=p+r*q.x+u*q.y+f*q.z; v.normalOS=normalize(r*n.x+u*n.y+f*n.z); v.tangentOS=float4(f,1);
}
void MDSurface(MDIn i,inout MDOut o)
{
    float part=i.uv1.x, h=i.uv0.w; float3 R=reflect(-i.V,o.normal); float fr=.04+.96*pow(1-saturate(dot(i.V,o.normal)),5); float3 paint=h<.28?float3(.012,.013,.016):h<.52?float3(.45,.46,.47):h<.70?float3(.20,.21,.225):h<.80?float3(.30,.016,.014):h<.90?float3(.014,.045,.16):float3(.46,.33,.06);
    if(part<1.5){ o.albedo=paint; o.metallic=.25; o.smoothness=.80; o.coat=1; float seam=smoothstep(.012,.0,abs(i.uv0.z-.25))+smoothstep(.012,.0,abs(i.uv0.z+.72)); o.albedo*=1-.7*saturate(seam); o.emissive=cityEnv(R)*fr*3+paint*cityEnv(i.N)*2; }
    else if(part<2.5){ bool roof=i.uv0.y>1.40; o.albedo=roof?paint:float3(.008,.009,.011); o.smoothness=roof?.8:.95; o.emissive=cityEnv(R)*fr*4; }
    else if(part<3.5){ float r=length(i.uv0.yz-float2(.33,i.uv0.z>0?1.38:-1.36)); o.albedo=r<.20?.32:.015; o.metallic=r<.20?.9:0; o.smoothness=r<.2?.7:.2; }
    else if(part<4.5){ o.albedo=0; o.emissive=float3(1,.93,.80)*9*_Power; } else { o.albedo=0; o.emissive=float3(1,.035,.015)*4.5*_Power; }
}
