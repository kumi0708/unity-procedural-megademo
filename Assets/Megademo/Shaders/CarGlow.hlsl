#define MD_MINPX 1.0
#define MD_MAXPX 60.0
#include "MDSprite.hlsl"
struct CarData { int first; int count; float len; float s0; float4 look; };
StructuredBuffer<float4> _LanePts; StructuredBuffer<CarData> _Cars; float _Power,_CityOn;
float3 lanePt(CarData c,float s){ float x=clamp(s/4,0,c.count-1.001); int i=(int)x; return lerp(_LanePts[c.first+i].xyz,_LanePts[c.first+i+1].xyz,x-i); }
void MDSprite(uint id,out float3 P,out float r,out float3 c,out float4 e)
{
    CarData k=_Cars[id>>2]; uint b=id&3; float s=k.s0+14*_DT; s-=floor(s/k.len)*k.len; float L=(k.count-1)*4.; float vis=step(1,s)*step(s,L-6); float3 p=lanePt(k,s), f=normalize(lanePt(k,s+2.2)-lanePt(k,s-2.2)+float3(1e-5,0,0)), R=normalize(cross(float3(0,1,0),f)); bool head=b<2; float sd=(b&1)?.56:-.56; P=p+R*sd+float3(0,head?.62:.74,0)+f*(head?2.32:-2.34);
    float3 V=_WorldSpaceCameraPos-P; float l=length(V); V/=l; float a=dot(V,head?f:-f); float g=pow(saturate(a),head?5:2); c=(head?float3(1,.90,.74)*2.2:float3(1,.05,.02)*.9)*g*vis*_Power*smoothstep(.5,3,l); r=(head?.40:.24)*(1+l*.004); e=0;
}
float4 MDShade(float2 q,float3 c,float4 e){ float d=dot(q,q); return float4(c*(exp(-d*22)+.13*exp(-d*3.6))*saturate((1-d)*3),0); }
