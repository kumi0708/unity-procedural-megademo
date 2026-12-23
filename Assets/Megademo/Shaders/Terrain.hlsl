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
// Relief of the cliffs in metres. Its normal comes from three taps on the surface, not from screen derivatives, so it stays smooth at any distance.
float cragTap(float2 q,float lod){ float4 a=N2L(q*.0065,lod+2.7), b=N2L(q*.021+.37,lod+4.4), c=N2L(q*.075+.11,lod+6.2); return -abs(a.x-.5)*62-abs(b.y-.5)*20+c.x*3.2; }
float cragH(float3 P,float3 w,float lod){ float h=0; if(w.x>.05) h+=cragTap(P.zy*float2(1,.55),lod)*w.x; if(w.y>.05) h+=cragTap(P.xz,lod)*w.y; if(w.z>.05) h+=cragTap(P.xy*float2(1,.55),lod)*w.z; return h; }
float3 cragNormal(float3 P,float3 N,float dist,float k){ float3 w=pow(abs(N),4); w/=w.x+w.y+w.z; float e=max(.35,dist*.0011), lod=log2(max(dist*.00085,.02)); float3 T=normalize(cross(N,abs(N.y)<.9?float3(0,1,0):float3(1,0,0))),B=cross(N,T); float h=cragH(P,w,lod); float a=(cragH(P+T*e,w,lod)-h)/e, b=(cragH(P+B*e,w,lod)-h)/e; float2 g=float2(a,b); g*=min(1,1.5/max(length(g),1e-3)); return normalize(N-(T*g.x+B*g.y)*k); }
void MDSurface(MDIn i,inout MDOut o)
{
    float4 nt=SAMPLE_TEXTURE2D(_NormalTex,s_trilinear_clamp_sampler,i.uv0.xy); float2 nx=nt.xy*2-1; float3 N=normalize(float3(nx.x,sqrt(saturate(1-dot(nx,nx))),nx.y)); float flow=nt.z, ao=nt.w; float3 P=i.P; float slope=1-N.y; float dist=i.dist;
    float4 big=N2G(P.xz*.0021), mid=tri(P,N,.017), fine=tri(P,N,.11), mic=tri(P,N,.55); float nearW=exp(-dist*.012), midW=exp(-dist*.0010), fineW=exp(-dist*.0022); float4 crag=tri(P*float3(1,.45,1),N,.0065);
    float strata=sin(P.y*.24+mid.x*7+big.x*5)*.5+.5; strata=lerp(.5,strata,midW);
    float3 rock=lerp(float3(.115,.100,.088),float3(.27,.235,.20),mid.x*.7+fine.y*.5-.1); rock=lerp(rock,rock*float3(1.18,.96,.78),strata*.55); rock*=.72+.56*fine.w; rock*=lerp(1,.55+.9*smoothstep(.0,.16,abs(crag.x-.5)),midW); rock=lerp(rock,rock*float3(.80,.92,1.10),smoothstep(.45,.65,crag.y)*.6);
    float3 soil=lerp(float3(.10,.070,.043),float3(.19,.145,.09),fine.x); float3 grass=lerp(float3(.028,.052,.014),float3(.085,.098,.028),saturate(big.x*.9+fine.x*.6-.25)); grass=lerp(grass,float3(.15,.125,.045),smoothstep(.55,.8,big.y+.2*(mid.y-.5))); 
    float rockA=smoothstep(.20,.37,slope+(mid.x-.5)*.30+(fine.x-.5)*.12); float scree=smoothstep(.13,.25,slope+(fine.y-.5)*.2)*(1-rockA);
    float forest=smoothstep(.34,.18,slope)*smoothstep(4,14,P.y)*smoothstep(400,300,P.y+(mid.x-.5)*120)*smoothstep(.40,.60,big.z*.4+N2G(P.xz*.0011).x*.55+.08); 
    float3 al=lerp(grass,soil,scree*.8); al=lerp(al,lerp(lerp(float3(.012,.026,.010),float3(.030,.046,.016),fine.x),lerp(float3(.060,.042,.024),float3(.070,.095,.034),smoothstep(.42,.62,fine.x*.6+mic.x*.4)),nearW)*(.7+.6*mic.x),forest*.85); al=lerp(al,rock,rockA); al=lerp(al,al*float3(.62,.60,.60),smoothstep(.45,.85,flow)*.6);
    float gm=(1-rockA)*(1-scree)*(1-forest*.35)*smoothstep(4,9,P.y); { float4 tuft=N2G(P.xz*.9); al=lerp(al,lerp(float3(.040,.058,.015),float3(.105,.115,.036),saturate(tuft.x*.6+mid.y*.6-.1))*(.55+.75*tuft.w),gm*.8*smoothstep(8,32,dist)*exp(-dist*.0012)); }
    float snowL=390+130*(big.x-.5)*2+70*(mid.y-.5); float snow=smoothstep(snowL-60,snowL+70,P.y+(crag.x-.5)*160+(fine.x-.5)*50); snow=smoothstep(.35,.62,snow*smoothstep(.56,.30,slope+(fine.x-.5)*.26+(mid.x-.5)*.30)+(mic.x-.5)*.25); al=lerp(al,float3(.80,.84,.90)*(.92+.1*fine.x),snow);
    float beach=smoothstep(7.5,2.8,P.y+(mid.x-.5)*4)*smoothstep(.22,.10,slope); al=lerp(al,lerp(float3(.40,.345,.26),float3(.47,.415,.32),fine.x)*(.94+.12*mic.x),beach); float wet=smoothstep(2.2,.4,P.y); al*=1-.55*wet;
    float h=(1-beach*.8)*(fine.x*.9+fine.w*.25)*lerp(.28*nearW,1.0*nearW,rockA)*(1-snow*.8)*.9+(mid.x*3.6*.35*(1-rockA))*midW*(1-snow*.6)+mic.w*.05*nearW+forest*(1-nearW)*mid.w*2.2;
    float3 N2=N; [branch] if(rockA>.02) N2=cragNormal(P,N,dist,rockA*(1-snow*.7)*.85); o.normal=MDBump(P,N2,h*saturate(1.3-dist*.009),1); o.albedo=al*lerp(.72,1,ao); o.smoothness=lerp(.13,.30,rockA)+snow*.28+wet*.45; o.ao=ao*lerp(saturate(.55+.75*fine.x+.2*snow),.96,beach); o.emissive=o.albedo*lerp(float3(.20,.17,.13),float3(.36,.42,.56),saturate(o.normal.y))*(.50+1.7*forest*nearW+1.8*gm*exp(-dist*.004))*o.ao;
    if(_TerrainStage<.999){ float q=_TerrainStage*4; float3 iso=lerp(float3(.03,.05,.07),float3(.15,.5,.6),smoothstep(.06,0,abs(frac(P.y*.04)-.5)/max(fwidth(P.y*.04),1e-3)*.04)); if(q<2){ o.albedo=.35; o.emissive=iso*.25; } else if(q<3){ o.albedo=lerp(lerp(float3(.1,.35,.15),float3(.5,.45,.35),saturate(P.y/400)),float3(.7,.2,.1),rockA); } }
}
