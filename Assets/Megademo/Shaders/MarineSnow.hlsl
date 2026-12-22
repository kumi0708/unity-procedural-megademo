#include "MDSprite.hlsl"
#include "Underwater.hlsl"
float _Rise,_SnowAmount,_Bubbles;
void MDSprite(uint id,out float3 P,out float r,out float3 c,out float4 e)
{
    float4 s=mdH4(id); float3 box=float3(30,20,30); float bub=step(1-_Bubbles,mdH1(id*31u+9u)); float t=_DT;
    float3 v=s.xyz*box+float3(sin(t*.23+s.x*50)*.7,-t*.10+sin(t*.37+s.y*50)*.35,t*.12+cos(t*.19+s.z*40)*.7)+bub*float3(sin(t*2.1+s.w*60)*.18,t*(1.6+s.w*1.2),cos(t*1.7+s.w*50)*.18);
    float3 cam=_WorldSpaceCameraPos; v=v-cam; P=v-floor(v/box)*box-box*.5+cam; float l=length(P-cam);
    r=bub>0?.008+.018*s.w*s.w:.006+.022*pow(s.w,7); float2 cp=P.xz-_WaterSun.xz/_WaterSun.y*(P.y-_WaterSurf); float lit=.25+1.5*caustL(cp,1.);
    c=lerp(float3(.30,.62,.66),float3(.9,1.0,1.0),bub)*(lit*.55+.05)*waterTrans(l)*smoothstep(.35,1.6,l)*(1-smoothstep(11,15,l))*_SnowAmount*_WaterLight*(bub>0?.38:1.0); if(P.y>_WaterSurf-.05) c=0; e=float4(bub,0,0,0);
}
float4 MDShade(float2 q,float3 c,float4 e){ float d=length(q); float soft=pow(saturate(1-d),1.6); float ring=smoothstep(.62,.9,d)*smoothstep(1,.92,d)+.8*smoothstep(.28,.0,length(q-float2(-.35,.4))); return float4(c*lerp(soft,ring,e.x),0); }
