#include "CityCommon.hlsl"
// 20,000 chips: closed-form ballistic flight with one bounce, so any time can be evaluated directly.
float _Tau,_TauP,_Lift,_LiftP; float3 _MonoBase;
float3 chip(uint id,float tau,float lift,out float ang,out float vis)
{
    float4 a=mdH4(id), b=mdH4(id+40009u); float y=lerp(1,64,pow(a.x,1.2)); float rel=y>27?.55+(y-27)*.012*a.w:y>14?.02+.3*a.w:1.2+2*a.w; bool late=a.w>.55; if(late) rel=y>27?sqrt(2*(y-4*b.x)/9.81)+.5+b.y*1.2:rel+b.y; float R=lerp(7.2,4.2,y/66); float an=a.y*MD_TAU; float3 p0=float3(sin(an)*R,y,cos(an)*R); float3 v=float3(sin(an),0,cos(an))*(2+13*b.x*b.x)+float3(b.y-.5,(b.z)*1.1,b.w-.5)*7; if(late&&y>27){ p0=float3(sin(an)*R*2,.6,cos(an)*R*2); v=float3(sin(an)*(6+22*b.z*b.z),3+12*b.w,cos(an)*(6+22*b.z*b.z)); }
    float t=tau-rel; vis=t>0?1:0; t=max(t,0); float drag=1/(1+t*.10); float tl=(v.y+sqrt(v.y*v.y+2*9.81*(p0.y+1.0)))/9.81; float3 p; if(t<tl){ p=p0+v*t*drag; p.y=p0.y+v.y*t-4.905*t*t; ang=t*(6+16*a.z); } else { float s=t-tl; float3 l=p0+v*tl/(1+tl*.10); float vy=(9.81*tl-v.y)*.22; float th=2*vy/9.81; float sh=min(s,th); float sl=1-exp(-s*2.4); p=l+float3(v.x,0,v.z)*.16*sl; p.y=-1.0+max(vy*sh-4.905*sh*sh,0); ang=tl*(6+16*a.z)+sl*5; }
    float d=length(p.xz); if(d<24&&p.y<.02-smoothstep(17.6,24,d)*1.02) p.y=max(p.y,.02-1.02*smoothstep(17.6,24,d)); float k=max(lift*1.5-b.z*.5,0); float e=k*k; float q=b.w*MD_TAU+e*3; p+=float3(cos(q)*e*(5+16*b.x),e*(30+85*b.y),sin(q)*e*(5+16*b.x)); ang+=e*4; return p;
}
void MDVertex(inout MDVert v,float t)
{
    uint id=MDInstance(); bool cur=t==_DT; float an,vis; float3 p=chip(id,cur?_Tau:_TauP,cur?_Lift:_LiftP,an,vis); float4 h=mdH4(id*3u+7u); float s=.05+.34*pow(h.x,5); float k=saturate(_Lift*1.5-mdH4(id+40009u).z*.5); s*=1-.55*k;
    float3 ax=normalize(h.yzw-.5+1e-3); float3 q=v.positionOS*float3(1,.55+.5*h.y,.7+.5*h.z), n=v.normalOS; float c=cos(an), sn=sin(an); q=q*c+cross(ax,q)*sn+ax*dot(ax,q)*(1-c); n=n*c+cross(ax,n)*sn+ax*dot(ax,n)*(1-c); v.uv0=float4(v.positionOS,h.w); v.uv1=float4(3,k,h.y,0); v.positionOS=_MonoBase+p+q*s*vis; v.normalOS=n; v.tangentOS=float4(ax,1);
}
void MDSurface(MDIn i,inout MDOut o){ float h=i.uv0.w,k=i.uv1.y; o.albedo=lerp(float3(.05,.05,.055),float3(.22,.20,.18),h)*(.8+.4*N3(i.uv0.xyz*2+h).x); o.smoothness=.3; o.metallic=.1; o.emissive=o.albedo*cityEnv(o.normal)*1.5+lerp(float3(1,.72,.40),float3(.55,.82,1),h)*smoothstep(.05,.7,k)*(.6+2.6*k); }
