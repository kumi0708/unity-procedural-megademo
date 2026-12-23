#include "CityCommon.hlsl"
struct CarData { int first; int count; float len; float s0; float4 look; };
StructuredBuffer<float4> _LanePts; StructuredBuffer<CarData> _Cars; float _CarFade;
float3 lanePt(CarData c,float s){ float x=clamp(s/4,0,c.count-1.001); int i=(int)x; return lerp(_LanePts[c.first+i].xyz,_LanePts[c.first+i+1].xyz,x-i); }
void MDVertex(inout MDVert v,float t)
{
    CarData c=_Cars[MDInstance()]; float s=c.s0+14*t; s-=floor(s/c.len)*c.len; float L=(c.count-1)*4.; float vis=step(1,s)*step(s,L-6); float3 p=lanePt(c,s), f=lanePt(c,s+2.2)-lanePt(c,s-2.2); f=normalize(f+float3(1e-5,0,0)); float3 r=normalize(cross(float3(0,1,0),f)), u=cross(f,r);
    float3 q=v.positionOS, n=v.normalOS; float k=c.look.y; float part=v.uv1.x; q*=float3(1,lerp(.95,1.12,k),lerp(.92,1.08,c.look.z)); if(c.look.w>.5){ q.y=part==2?.85+(q.y-.85)*2.1:q.y*1.12; q.z=part==2?lerp(-2.15,1.35,saturate((q.z+1.75)/2.8)):q.z; } q*=vis;
    v.uv0=float4(v.positionOS,c.look.x); v.uv1=float4(part,c.look.y,c.look.z,v.uv1.y); v.positionOS=p+r*q.x+u*q.y+f*q.z; v.normalOS=normalize(r*n.x+u*n.y+f*n.z); v.tangentOS=float4(f,1);
}
void MDSurface(MDIn i,inout MDOut o)
{
    float part=i.uv1.x, h=i.uv0.w; float3 R=reflect(-i.V,o.normal); float fr=.04+.96*pow(1-saturate(dot(i.V,o.normal)),5); float3 paint=h<.28?float3(.012,.013,.016):h<.52?float3(.45,.46,.47):h<.70?float3(.20,.21,.225):h<.80?float3(.30,.016,.014):h<.90?float3(.014,.045,.16):float3(.46,.33,.06);
    float3 q=i.uv0.xyz; float wh=min(length(q.yz-float2(.33,1.38)),length(q.yz-float2(.33,-1.36))); float3 refl=cityEnv(R)*fr;
    float sx=R.y; refl+=float3(1,.76,.50)*exp(-pow((sx-.10)*6,2))*.55*fr*_Power*(.5+.8*N2(float2(i.P.z*.09+R.z*1.3,.3)).x); refl+=float3(1,.70,.40)*smoothstep(.90,.99,R.y)*.25*_Power; // shop fronts and street lamps mirrored in the paint
    if(part<1.5)
    {
        float seam=smoothstep(.011,.004,abs(q.z-.62))+smoothstep(.011,.004,abs(q.z+.34))+smoothstep(.011,.004,abs(q.z+1.05))*step(q.y,.95); seam*=step(.70,abs(q.x))*step(.30,q.y); seam+=smoothstep(.011,.004,abs(q.z-1.28))*step(.80,q.y); bool arch=wh<.405&&abs(q.x)>.55; bool sill=q.y<.30; bool grille=q.z>2.12&&q.y>.34&&q.y<.60&&abs(q.x)<.50; bool plate=q.z<-2.20&&q.y>.56&&q.y<.70&&abs(q.x)<.24;
        o.albedo=paint*(1-.8*saturate(seam)); o.metallic=.30; o.smoothness=.84; o.coat=1; o.emissive=refl*2.6+paint*cityEnv(i.N)*2; if(arch||sill||grille){ o.albedo=.012; o.metallic=0; o.smoothness=arch?.1:.45; o.coat=0; o.emissive=arch?0:refl*.4; if(grille) o.albedo*=.4+1.6*step(.5,frac(q.y*22)); } if(plate){ o.albedo=.55; o.coat=0; o.smoothness=.4; o.emissive=.06*_Power; }
    }
    else if(part<2.5){ bool side=abs(i.N.x)>.45; bool roof=q.y>1.375||(side&&(abs(q.z+.34)<.045||q.y<.915)); o.albedo=roof?paint:float3(.006,.007,.009); o.metallic=roof?.3:0; o.smoothness=roof?.84:.96; o.coat=roof?1:0; o.emissive=refl*(roof?2.6:3.4); if(!roof&&side) o.emissive+=float3(.05,.06,.08)*.12*_Power; }
    else if(part<3.5){ float2 w=q.yz-float2(.33,q.z>0?1.38:-1.36); float r=length(w), a=atan2(w.x,w.y); float sp=smoothstep(.30,.42,abs(frac(a/MD_TAU*5)-.5)); bool rim=r<.235; o.albedo=rim?lerp(.03,.42,max(sp,step(.205,r))):.014; o.metallic=rim?.9:0; o.smoothness=rim?.75:.25; o.emissive=rim?cityEnv(R)*.6*sp:0; }
    else if(part<4.5){ o.albedo=0; o.emissive=float3(.92,.96,1)*13*_Power; } else { o.albedo=float3(.2,.01,.01); o.emissive=float3(1,.018,.010)*(i.uv1.w>.5?5:7)*_Power; }
}
