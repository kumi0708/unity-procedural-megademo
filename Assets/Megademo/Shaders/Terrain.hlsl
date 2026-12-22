#include "Sky.hlsl"
StructuredBuffer<float4> _Nodes; TEXTURE2D(_HeightTex); TEXTURE2D(_NormalTex); float _PatchN,_LodRange; float3 _LodCam; float _TerrainStage;
#define T_SIZE 4096.0
float tH(float2 p){ return SAMPLE_TEXTURE2D_LOD(_HeightTex,s_linear_clamp_sampler,p/T_SIZE+.5,0).r; }
void MDVertex(inout MDVert v,float t)
{
    float4 n=_Nodes[MDInstance()]; float2 g=v.uv0.xy; float s=n.z; float2 p=n.xy+g/_PatchN*s; float3 w=float3(p.x,tH(p),p.y); float d=distance(w,_LodCam);
    float hi=2*s*_LodRange, k=saturate((d-hi*.72)/(hi*.24)); g-=frac(g*.5)*2*k; p=n.xy+g/_PatchN*s; float h=tH(p);
    v.positionOS=float3(p.x,h,p.y); v.normalOS=float3(0,1,0); v.tangentOS=float4(1,0,0,1); v.uv0=float4(p/T_SIZE+.5,0,0); v.uv1=float4(n.w,0,0,0);
}
float4 tri(float3 p,float3 n,float s){ float3 w=pow(abs(n),4); w/=w.x+w.y+w.z; return N2G(p.zy*s)*w.x+N2G(p.xz*s)*w.y+N2G(p.xy*s)*w.z; }
void MDSurface(MDIn i,inout MDOut o)
{
    float4 nt=SAMPLE_TEXTURE2D(_NormalTex,s_trilinear_clamp_sampler,i.uv0.xy); float2 nx=nt.xy*2-1; float3 N=normalize(float3(nx.x,sqrt(saturate(1-dot(nx,nx))),nx.y)); float flow=nt.z, ao=nt.w; float3 P=i.P; float slope=1-N.y; float dist=i.dist;
    float4 big=N2G(P.xz*.0021), mid=tri(P,N,.017), fine=tri(P,N,.11), mic=tri(P,N,.55); float nearW=exp(-dist*.012), midW=exp(-dist*.0016);
    float strata=sin(P.y*.24+mid.x*7+big.x*5)*.5+.5; strata=lerp(.5,strata,midW);
    float3 rock=lerp(float3(.115,.100,.088),float3(.27,.235,.20),mid.x*.7+fine.y*.5-.1); rock=lerp(rock,rock*float3(1.18,.96,.78),strata*.55); rock*=.72+.56*fine.w;
    float3 soil=lerp(float3(.10,.070,.043),float3(.19,.145,.09),fine.x); float3 grass=lerp(float3(.028,.052,.014),float3(.085,.098,.028),saturate(big.x*.9+fine.x*.6-.25)); grass=lerp(grass,float3(.15,.125,.045),smoothstep(.55,.8,big.y+.2*(mid.y-.5))); 
    float rockA=smoothstep(.20,.37,slope+(mid.x-.5)*.30+(fine.x-.5)*.12); float scree=smoothstep(.13,.25,slope+(fine.y-.5)*.2)*(1-rockA);
    float forest=smoothstep(.34,.18,slope)*smoothstep(4,14,P.y)*smoothstep(400,300,P.y+(mid.x-.5)*120)*smoothstep(.40,.60,big.z*.4+N2G(P.xz*.0011).x*.55+.08); 
    float3 al=lerp(grass,soil,scree*.8); al=lerp(al,lerp(lerp(float3(.012,.026,.010),float3(.030,.046,.016),fine.x),lerp(float3(.060,.042,.024),float3(.070,.095,.034),smoothstep(.42,.62,fine.x*.6+mic.x*.4)),nearW)*(.7+.6*mic.x),forest*.85); al=lerp(al,rock,rockA); al=lerp(al,al*float3(.62,.60,.60),smoothstep(.45,.85,flow)*.6);
    float snowL=390+130*(big.x-.5)*2+70*(mid.y-.5); float snow=smoothstep(snowL-60,snowL+70,P.y)*smoothstep(.50,.30,slope+(fine.x-.5)*.16); al=lerp(al,float3(.80,.84,.90)*(.92+.1*fine.x),snow);
    float beach=smoothstep(7.5,2.8,P.y+(mid.x-.5)*4)*smoothstep(.22,.10,slope); al=lerp(al,lerp(float3(.33,.27,.19),float3(.46,.40,.30),fine.x),beach); float wet=smoothstep(2.2,.4,P.y); al*=1-.55*wet;
    float h=(fine.x*.9+fine.w*.25)*lerp(.28,1.15,rockA)*(1-snow*.8)*nearW*.9+(mid.x*3.6*lerp(.35,1.3,rockA)+strata*.9*rockA)*midW*(1-snow*.6)+mic.w*.05*nearW+forest*(1-nearW)*mid.w*2.2;
    o.normal=MDBump(P,N,h,1); o.albedo=al*lerp(.72,1,ao); o.smoothness=lerp(.13,.30,rockA)+snow*.28+wet*.45; o.ao=ao*saturate(.55+.75*fine.x+.2*snow); o.emissive=o.albedo*lerp(float3(.20,.17,.13),float3(.36,.42,.56),saturate(o.normal.y))*(.50+1.7*forest*nearW)*o.ao;
    if(_TerrainStage<.999){ float q=_TerrainStage*4; float3 iso=lerp(float3(.03,.05,.07),float3(.15,.5,.6),smoothstep(.06,0,abs(frac(P.y*.04)-.5)/max(fwidth(P.y*.04),1e-3)*.04)); if(q<2){ o.albedo=.35; o.emissive=iso*.25; } else if(q<3){ o.albedo=lerp(lerp(float3(.1,.35,.15),float3(.5,.45,.35),saturate(P.y/400)),float3(.7,.2,.1),rockA); } }
}
