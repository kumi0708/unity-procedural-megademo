// 50,000 particles leave the whale's glow above the clouds and settle into windows.
#define MD_MINPX 1.0
#include "MDSprite.hlsl"
StructuredBuffer<float4> _Pts; float _Fall;
void MDSprite(uint id,out float3 P,out float r,out float3 c,out float4 e)
{
    float4 q=_Pts[id]; float s=q.w, h=mdH1(id*5u+1u), k=mdH1(id*9u+2u); float d=length(q.xz-float2(0,120))/1250.; float u=saturate((_Fall*1.9-d*.75-s*.35)/.8); float v=1-pow(1-u,2.4); float a=h*MD_TAU+_DT*.5+(1-v)*4; float3 from=float3(cos(a)*(60+260*k),430+150*s,-520+sin(a)*(60+260*k)*.8); float3 n=N3L(float3(h*3,s*3,_DT*.02),0).xyz-.5;
    P=lerp(from,q.xyz,v)+n*160*v*(1-v)+float3(0,90,0)*v*(1-v); float gone=smoothstep(.93,1,u); c=lerp(float3(.30,.72,1.0),float3(1.0,.70,.36),smoothstep(.2,.95,u))*(1.2+1.6*pow(s,6))*(1-gone)*smoothstep(0,.06,_Fall+.02); r=.55+.5*k; e=0;
}
float4 MDShade(float2 q,float3 c,float4 e){ float d=dot(q,q); return float4(c*exp(-d*4)*saturate((1-d)*4),0); }
