#define MD_MINPX 1.15
#include "MDSprite.hlsl"
#include "WhaleSwim.hlsl"
#include "Underwater.hlsl"
struct Dot { float3 p; float part; float3 n; float seed; float4 uv; };
StructuredBuffer<Dot> _Dots; float _WhaleGlow,_Rise;
void MDSprite(uint id,out float3 P,out float r,out float3 c,out float4 e)
{
    Dot d=_Dots[id]; float2 s=float2(d.seed,mdH1(id*7u+3u)); float s3=mdH1(id*13u+5u); float3 N,T; whaleFrame(d.p,d.n,d.part,_DT,P,N,T);
    float gen=_MDGen>=1?1:smoothstep(0,.02,(_MDGen*7-6)*1.3-id/90000.0);
    // detachment: each particle leaves at its own time, tail last
    float t0=saturate((_Rise*1.35-s.x*.75-saturate(d.uv.x)*.35)/.45); float peel=t0*t0; float a=s.y*40+_DT*.8; 
    P+=N*(.025+peel*(.5+1.4*s3))+float3(sin(a),0,cos(a*1.1))*peel*(.35+1.6*s.y)+float3(.8,3.1,-.35)*peel*peel*(1.0+4.2*s.y);
    float3 V=normalize(_WorldSpaceCameraPos-P); float fr=pow(1-saturate(abs(dot(N,V))),2.2); float x=-d.p.x;
    float wave=pow(.5+.5*sin(x*.75-_DT*2.6),12); float line1=pow(.5+.5*sin(x*2.4+sin(d.p.z*2+d.p.y*3)*1.3),14); float facing=smoothstep(-.15,.15,dot(N,V));
    float tw=.6+.4*sin(_DT*(2+5*s.y)+s.x*60);
    float glow=.035+.55*fr+1.9*wave*(.25+line1)+.30*line1; glow=lerp(glow*facing,1.7*tw,saturate(peel*1.6));
    c=lerp(float3(.05,.52,1.0),float3(1.0,.66,.26),smoothstep(.25,.85,s.y*wave+peel*1.1))*glow*_WhaleGlow*gen*2.6*((d.part>.5&&d.part<4.5)?lerp(.26,1,saturate(peel*2)):1)*(1-smoothstep(.55,1.,peel)*.55);
    float l=length(P-_WorldSpaceCameraPos); c*=waterTrans(l*.7)*smoothstep(.3,1.2,l); r=(.010+.016*s.y*s.y)*(1+peel*1.1); e=0;
}
float4 MDShade(float2 q,float3 c,float4 e){ float d=dot(q,q); return float4(c*exp(-d*3.4)*saturate((1-d)*4),0); }
