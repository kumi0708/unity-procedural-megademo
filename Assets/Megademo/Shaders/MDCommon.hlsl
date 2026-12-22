#ifndef MD_COMMON
#define MD_COMMON
// Shared procedural toolbox. Requires HDRP ShaderVariables to be included first.
#define MD_TAU 6.28318530718
float _DT, _DTP; int _MDDebug; float _MDGen;
TEXTURE3D(_Noise3D); TEXTURE2D(_Noise2D);
#define N3(p) SAMPLE_TEXTURE3D_LOD(_Noise3D, s_linear_repeat_sampler, (p), 0)
#define N3L(p,l) SAMPLE_TEXTURE3D_LOD(_Noise3D, s_linear_repeat_sampler, (p), l)
#define N2(p) SAMPLE_TEXTURE2D_LOD(_Noise2D, s_linear_repeat_sampler, (p), 0)
#define N2L(p,l) SAMPLE_TEXTURE2D_LOD(_Noise2D, s_linear_repeat_sampler, (p), l)
#define N2G(p) SAMPLE_TEXTURE2D(_Noise2D, s_trilinear_repeat_sampler, (p))
uint mdPcg(uint v){ uint s=v*747796405u+2891336453u; uint w=((s>>((s>>28u)+4u))^s)*277803737u; return (w>>22u)^w; }
float mdH1(uint v){ return (mdPcg(v)>>8)/16777215.0; }
float3 mdH3(uint v){ return float3(mdH1(v*3u+1u),mdH1(v*3u+2u),mdH1(v*3u+3u)); }
float4 mdH4(uint v){ return float4(mdH1(v*4u+1u),mdH1(v*4u+2u),mdH1(v*4u+3u),mdH1(v*4u+4u)); }
float hash11(float p){ p=frac(p*.1031); p*=p+33.33; p*=p+p; return frac(p); }
float hash12(float2 p){ float3 q=frac(float3(p.xyx)*.1031); q+=dot(q,q.yzx+33.33); return frac((q.x+q.y)*q.z); }
float2 hash22(float2 p){ float3 q=frac(float3(p.xyx)*float3(.1031,.1030,.0973)); q+=dot(q,q.yzx+33.33); return frac((q.xx+q.yz)*q.zy); }
float hash13(float3 p){ p=frac(p*.1031); p+=dot(p,p.zyx+31.32); return frac((p.x+p.y)*p.z); }
float3 hash33(float3 p){ p=frac(p*float3(.1031,.1030,.0973)); p+=dot(p,p.yxz+33.33); return frac((p.xxy+p.yxx)*p.zyx); }
float2x2 mdR(float a){ float s=sin(a),c=cos(a); return float2x2(c,-s,s,c); }
float mdIGN(float2 p){ return frac(52.9829189*frac(dot(p,float2(.06711056,.00583715)))); }
float mdRemap(float x,float a,float b,float c,float d){ return c+(d-c)*saturate((x-a)/(b-a)); }
float mdWindow(float a,float b,float c,float d,float x){ return smoothstep(a,b,x)*(1-smoothstep(c,d,x)); }
float3 mdHue(float h){ return .5+.5*cos(MD_TAU*(h+float3(0,.33,.67))); }
float mdPhase(float mu,float g){ float k=1+g*g-2*g*mu; return (1-g*g)/(4*PI*k*sqrt(k)); }
float2 mdSphere(float3 o,float3 d,float r){ float b=dot(o,d),c=dot(o,o)-r*r,h=b*b-c; if(h<0) return float2(1e9,-1e9); h=sqrt(h); return float2(-b-h,-b+h); }
float mdSmin(float a,float b,float k){ float h=max(k-abs(a-b),0)/k; return min(a,b)-h*h*k*.25; }
#endif
