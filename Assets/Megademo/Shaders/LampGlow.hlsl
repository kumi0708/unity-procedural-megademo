#define MD_MINPX 1.0
#define MD_MAXPX 260.0
#include "MDSprite.hlsl"
StructuredBuffer<float4> _Lamps; float _Power,_CityOn,_Haze;
// Light scattered by the humid air around every street lamp.
void MDSprite(uint id,out float3 P,out float r,out float3 c,out float4 e)
{
    float4 L=_Lamps[id]; P=L.xyz+float3(0,-.15,0); float l=length(_WorldSpaceCameraPos-P); float d=length(P.xz-float2(0,120))/1250.; float on=smoothstep(0,.10,_CityOn*1.45-d-.1*.30); r=3.4; c=lerp(float3(1,.60,.30),float3(1,.74,.50),L.w)*on*_Power*_Haze*smoothstep(1.5,9,l)*exp(-l*.0022); e=0;
}
float4 MDShade(float2 q,float3 c,float4 e){ float d=dot(q,q); float cone=lerp(.55,1,smoothstep(.3,-.6,q.y)); return float4(c*(exp(-d*120)*1.1+.20*exp(-d*9)+.055*exp(-d*2.4)*cone)*saturate((1-d)*2.5),0); }
