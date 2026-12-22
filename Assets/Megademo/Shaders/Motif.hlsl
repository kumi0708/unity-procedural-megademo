#define MD_MINPX 1.0
#include "MDSprite.hlsl"
#include "WhaleSwim.hlsl"
StructuredBuffer<float4> _Pts; int _N; float _A,_B,_Mix,_Gather,_Glow; float4 _ColA,_ColB,_ColC,_ColD;
float3 motif(int k,uint id){ float4 q=_Pts[k*_N+id]; float3 p=q.xyz; if(k==2) p=whaleSwim(p/.62+float3(0,0,0),q.w,_DT,0)*.62+float3(4.4,0,0); return p; }
void MDSprite(uint id,out float3 P,out float r,out float3 c,out float4 e)
{
    float h=mdH1(id*3u+1u), k=mdH1(id*3u+2u), g=mdH1(id*3u+3u); int a=(int)_A,b=(int)_B; float m=saturate(_Mix*1.45-h*.45); m=m*m*(3-2*m); float3 pa=motif(a,id), pb=motif(b,id); float3 n=N3L(pa*.035+float3(h,k,g)*.25,0).xyz-.5; P=lerp(pa,pb,m)+n*sin(m*PI)*6.5; float sw=sin(m*PI)*1.1*(k-.5); P.xz=mul(mdR(sw),P.xz);
    float ga=saturate(_Gather*1.6-g*.6); ga=ga*ga*(3-2*ga); float sp=ga*(1-ga)*9; P.xz=mul(mdR(sp),P.xz); P*=1-ga; P+=normalize(n+1e-4)*ga*(1-ga)*1.2; float tw=.65+.35*sin(_DT*(2+6*k)+h*50);
    float3 ca=lerp(_ColA.rgb,_ColB.rgb,k), cb=lerp(_ColC.rgb,_ColD.rgb,k); c=lerp(ca,cb,m); c=lerp(c,float3(1.0,.80,.55),ga)*tw*(.22+1.5*pow(g,9))*_Glow*(1-.55*ga); r=.018+.030*g*g; e=0;
}
float4 MDShade(float2 q,float3 c,float4 e){ float d=dot(q,q); return float4(c*exp(-d*3.4)*saturate((1-d)*4),0); }
