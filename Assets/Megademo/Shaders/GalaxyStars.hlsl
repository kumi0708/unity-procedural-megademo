#define MD_MINPX 1.05
#include "MDSprite.hlsl"
float _Grow,_Fade,_Burst,_Tilt; float _StarCount; float3 _GalaxyC;
float gauss(float a,float b){ return sqrt(-2*log(max(a,1e-5)))*cos(MD_TAU*b); }
#include "GalaxyShape.hlsl"
void MDSprite(uint id,out float3 P,out float r,out float3 c,out float4 e)
{
    float4 h=mdH4(id), k=mdH4(id+7919u*131u); float kind=k.x; float3 p; float rr; float temp; float bright=.05+pow(k.y,14)*2.6; e=0; float g1=gauss(h.z,h.w), g2=gauss(k.z,k.w), g3=gauss(h.y,k.y);
    if(kind<.17){ rr=abs(g1)*3.0; float3 d=normalize(float3(g2,g3*.62,gauss(h.x,k.w))+1e-4); p=d*rr*float3(1,.72,1); temp=.05+.25*h.x; bright*=1.25; }
    else if(kind<.93){ rr=1.6+17.5*pow(h.x,.78); float arm=floor(h.y*2); float minor=step(.72,k.w); float a=armAngle(rr)+arm*PI+minor*PI*.5; float w=(.44+.12*g3)*(minor>.5?1.8:1); a+=g1*w*lerp(1.0,.52,saturate(rr/16)); p=float3(cos(a)*rr,g2*.20*(1+.4*rr/18),sin(a)*rr); float on=exp(-g1*g1*.9); temp=.45+.5*on*h.w; bright*=.35+1.0*on; if(k.y>.9955&&on>.6){ temp=2; bright=.8+1.6*h.w; } }
    else { rr=6+26*h.x; float3 d=normalize(float3(g1,g2,g3)+1e-4); p=d*rr; temp=.3*h.y+.2; bright*=.45; }
    float rot=-_DT*1.15/(1.8+rr*.42); p.xz=mul(mdR(rot),p.xz); float gen=_MDGen*4; if(gen<1) p=(mdH3(id*3u)-.5)*30; else if(gen<2) p=lerp((mdH3(id*3u)-.5)*30,float3(normalize(g1.xx+float2(.01,0)).x*rr*cos(h.y*6.28),p.y,rr*sin(h.y*6.28)),.9);
    // birth: every star leaves the first light along an expanding shell and settles into the disc
    float bt=.55*k.z*k.z; float gr=saturate((_Grow-bt)/(1.0-bt)); float eo=1-pow(1-gr,3); float swirl=(1-eo)*(3.5+2*h.y); p.xz=mul(mdR(swirl),p.xz); float3 dir=normalize(p+float3(g1,g2,g3)*.6); p=lerp(dir*_Burst*(.03+1.35*k.z*sqrt(k.z)),p,eo);
    p.y*=exp2(_PrevB*2.6*smoothstep(2,6,rr)); float ct,st; sincos(_Tilt,st,ct); p=float3(p.x,p.y*ct-p.z*st,p.y*st+p.z*ct); P=p+_GalaxyC;
    c=temp>1.5?float3(1.0,.34,.46):lerp(float3(1.0,.62,.30),float3(.46,.68,1.0),saturate(temp)); c*=bright*_Fade*(1.05+1.4*exp(-rr*.35))*lerp(.10,.55,gr); float l=length(P-_WorldSpaceCameraPos); c*=smoothstep(.15,.9,l); r=.010+.018*k.y*k.y+(temp>1.5?.05:0); r*=1.0; c*=lerp(1.8,1,gr); if(gen<3) c=float3(.30,.36,.42)*.55*_Fade; // before the emission step every star is an equal, unlit sample
}
float4 MDShade(float2 q,float3 c,float4 e){ float d=dot(q,q); return float4(c*exp(-d*3.2)*saturate((1-d)*4),0); }
