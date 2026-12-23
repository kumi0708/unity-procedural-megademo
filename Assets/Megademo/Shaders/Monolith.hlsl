#include "CityCommon.hlsl"
StructuredBuffer<float4> _Poses,_Rest; int _PoseBodies,_PoseFrames; float _Tau,_TauP,_Charge,_Crack,_Lift,_LiftP; float3 _MonoBase; float3 _CoreLight;
float3 qrot(float4 q,float3 v){ return v+2*cross(q.xyz,cross(q.xyz,v)+q.w*v); }
float4 qmul(float4 a,float4 b){ return float4(a.w*b.xyz+b.w*a.xyz+cross(a.xyz,b.xyz),a.w*b.w-dot(a.xyz,b.xyz)); }
// The physics track supplies position and rotation; the ascent after 130 s is analytic and layered on top.
void bodyPose(uint b,float tau,float lift,out float3 p,out float4 q)
{
    if(tau<0){ p=_Rest[b*2].xyz; q=float4(0,0,0,1); } else { float x=min(tau*30,_PoseFrames-1.001); uint f=(uint)x; float u=x-f; uint i=(f*_PoseBodies+b)*2, j=i+_PoseBodies*2; p=lerp(_Poses[i].xyz,_Poses[j].xyz,u); q=normalize(lerp(_Poses[i+1],_Poses[j+1],u)); }
    float h=mdH1(b*3u+1u), k=mdH1(b*3u+2u); float l=max(lift*1.35-h*.35,0); if(l>0){ float e=l*l; float a=k*MD_TAU+e*2.2; p+=float3(cos(a)*e*(4+9*h),e*(26+58*k),sin(a)*e*(4+9*h)); float3 ax=normalize(mdH3(b+91u)-.5); float an=e*(2+4*h); q=qmul(float4(ax*sin(an*.5),cos(an*.5)),q); }
}
// Generation view: 0 solid, 1 Voronoi cells, 2 separated fragments, 3 the solved motion. 9 = the film.
int monoStage(){ return _MDGen>=1?9:(int)floor(_MDGen*4); }
void MDVertex(inout MDVert v,float t)
{
    uint b=(uint)(v.uv1.y+.5); float3 p; float4 q; bool cur=t==_DT; bodyPose(b,cur?_Tau:_TauP,cur?_Lift:_LiftP,p,q); if(monoStage()==2){ float k=smoothstep(0,.8,frac(_MDGen*4)); p+=float3(p.x*1.6,(p.y-21)*.22+4,p.z*1.6)*k; } float lk=saturate((_Lift*1.35-mdH1(b*3u+1u)*.35)); float s=1-.72*smoothstep(.45,1.1,lk);
    float3 tr=(_Tau<0?1:0)*_Crack*.05*(mdH3(b*7u+(uint)(t*24))-.5); v.uv1.z=mdH1(b*11u+5u); v.uv1.w=lk; v.positionOS=_MonoBase+p+tr+qrot(q,v.positionOS*s); v.normalOS=qrot(q,v.normalOS); v.tangentOS=float4(qrot(q,float3(0,1,0)),1);
}
void MDSurface(MDIn i,inout MDOut o)
{
    int st=monoStage(); if(st<3){ float lit=.30+.70*saturate(dot(i.N,normalize(float3(.55,.6,-.6)))); float ew=.05+fwidth(i.uv0.w); float ed=1-smoothstep(ew*.4,ew,i.uv0.w); o.albedo=0; o.smoothness=.1; o.metallic=0; o.emissive=st==0?float3(.34,.38,.42)*lit:mdHue(i.uv1.z)*float3(.42,.42,.46)*lit+ed*float3(.8,.95,1)*.8; return; }
    float3 r=i.uv0.xyz; float n=N3(r*.11).x, f=N3(r*.55).y, g=N3(r*1.9).z; float lk=i.uv1.w; bool inner=i.uv1.x>1.5; float edge=i.uv0.w; float pulse=.7+.3*sin(_DT*MD_TAU*1.6-r.y*.18);
    float3 hot=lerp(float3(.30,.72,1.0),float3(1.0,.62,.28),.25+.5*n); float3 R=reflect(-i.V,o.normal);
    if(!inner)
    {
        float a=atan2(r.x,r.z)/MD_TAU*6-r.y/66*1.289; float2 u=float2(a*7,r.y/1.65); u.x+=.5*fmod(floor(u.y),2); float2 e=min(frac(u),1-frac(u)); float2 w=fwidth(u)+.001; float seam=1-smoothstep(.012,.012+max(w.x,w.y),min(e.x*1.1,e.y)); float h=hash12(floor(u)+floor(r.y/11)*7);
        o.albedo=lerp(float3(.030,.033,.040),float3(.075,.078,.085),h*.6+f*.4); o.metallic=.45; o.smoothness=lerp(.62,.86,h)*lerp(1,.8,g); o.normal=normalize(o.normal+(h-.5)*.02+(N3(r*.35).xyz-.5)*.03); o.albedo*=1-.7*seam;
        float vein=smoothstep(.985,.999,sin(a*MD_TAU+sin(r.y*.35)*.12)*.5+.5); float hw=hash12(floor(u*float2(.5,1))+31), pane=step(.42,hw)*smoothstep(.30,.36,frac(u.y))*smoothstep(.94,.88,frac(u.y))*smoothstep(.03,.07,min(frac(u.x),1-frac(u.x))); float glyph=step(.93,h)*step(.35,frac(u.y))*step(frac(u.y),.62)*step(.15,frac(u.x))*step(frac(u.x),.85); float run=pow(.5+.5*sin(r.y*.42-_DT*2.4),5); o.emissive=hot*(vein*(1.2+3*run)+glyph*(.25+1.4*run))*(.35+1.9*_Charge)*(1-saturate(lk*2))*(_Tau>3?exp(-(_Tau-3)*.8):1); o.emissive+=pane*lerp(float3(1,.74,.46),float3(.60,.80,1),step(.55,frac(hw*17)))*(.10+.75*pow(frac(hw*53),2))*(_Tau<0?1-.85*_Crack:.0);
    }
    else { float3 b=lerp(float3(.105,.090,.080),float3(.23,.205,.185),f*.6+g*.4); b*=.65+.6*n; float vn=smoothstep(.012,.0,abs(N3(r*.16+.3).x-.5))*smoothstep(.45,.62,n); float sl=abs(frac(r.y/3.3)-.5)*3.3; float slab=smoothstep(.20,.15,sl); b*=lerp(.42+.5*f,1.25,slab); float bar=smoothstep(.05,.02,abs(sl-.09))*smoothstep(.16,.10,abs(frac(atan2(r.x,r.z)*14)-.5)); b=lerp(b,float3(.16,.07,.035),bar); b*=.75+.5*N3(r*4.5).x; o.albedo=b; o.metallic=0; o.smoothness=.22+.2*g; float cool=_Tau<0?1:exp(-max(_Tau-1.2,0)*.42); o.normal=normalize(o.normal+(float3(N3(r*.8).x,N3(r*.8+.3).x,N3(r*.8+.6).x)-.5)*.55); o.emissive=hot*(vn*3.2+.10)*cool; }
    // luminous fracture lines before the break, then edges and finally the whole fragment turn into light
    float cr=_Crack*(1-smoothstep(0,.018+.030*_Crack+fwidth(edge),edge)); float grow=smoothstep(.0,.35,_Crack*1.4-abs(r.y-21)/60-n*.35); o.emissive+=lerp(float3(1.0,.40,.11),hot,.18)*1.25*cr*grow*(_Tau<0?(2.2+2.6*_Crack*_Crack)*pulse:3*exp(-max(_Tau,0)*.8)); float ln=smoothstep(.1,.8,lk); o.emissive+=lerp(float3(1,.72,.40),float3(.55,.82,1),i.uv1.z)*(ln*ln*(.05+.22*lk+(.8+1.2*lk)*exp(-edge*3.2)+1.6*pow(saturate(1-abs(f-.5)*9),3))+(1-smoothstep(0,.06,edge))*smoothstep(0,.35,lk)*2.0); o.emissive+=cityEnv(R)*(.04+.96*pow(1-saturate(dot(i.V,o.normal)),5))*.8+o.albedo*cityEnv(o.normal)*(inner?4.5:2.5);
}
