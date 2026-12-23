#include "CityCommon.hlsl"
// People on the pavements. Every pose is a function of time: the distance walked drives the legs.
// uv1.x part: 1 coat 2 leg 3 skin 4 hair 5 umbrella 6 shaft 7 arm 8 shoe; uv1.y: side, uv1.z: umbrella arm
struct Walker { float4 path; float4 move; float4 look; }; StructuredBuffer<Walker> _Walkers;
float2 rectPos(float4 r,float s){ float w=r.z-r.x,h=r.w-r.y,P=2*(w+h); s-=floor(s/P)*P; if(s<w) return float2(r.x+s,r.y); s-=w; if(s<h) return float2(r.z,r.y+s); s-=h; if(s<w) return float2(r.z-s,r.w); return float2(r.x,r.w-(s-w)); }
float2 walkPos(Walker w,float s){ if(w.move.z>.5) return w.path.xy+w.path.z*float2(sin(s/w.path.z),cos(s/w.path.z)); return (rectPos(w.path,s-.9)+rectPos(w.path,s)+rectPos(w.path,s+.9))/3; }
void MDVertex(inout MDVert v,float t)
{
    Walker w=_Walkers[MDInstance()]; bool still=w.move.z>1.5; float s=w.move.x+(still?0:w.move.y*t); float2 p=walkPos(w,s), f=walkPos(w,s+.35)-walkPos(w,s-.35); f=normalize(f+1e-5)*(w.move.y<0?-1:1); if(still){ float a=w.look.x*MD_TAU; f=lerp(normalize(w.path.xy-p+1e-4),float2(sin(a),cos(a)),.45); f=normalize(f); }
    float part=v.uv1.x, side=v.uv1.y; float3 q=v.positionOS, n=v.normalOS; float ph=still?0:s*4.55+w.look.y*6, amp=still?0:1; bool umb=w.look.w<.55; float bob=abs(cos(ph))*.030*amp+(still?.006*sin(t*1.7+w.look.y*20):0);
    if(part==2||part==8){ float a=sin(ph+(side>0?0:PI))*.46*amp; float k=saturate(sin(ph+(side>0?0:PI)-1.9))*.85*amp; float2 h=float2(q.y-.88,q.z); float lower=smoothstep(.52,.44,q.y); float2 kn=float2(q.y-.48,q.z); float ck=cos(k),sk=sin(k); float2 bent=float2(kn.x*ck+kn.y*sk,-kn.x*-sk*-1+kn.y*ck); h=lerp(h,float2(bent.x-.40,bent.y),lower); float ca=cos(a),sa=sin(a); q.y=.88+h.x*ca+h.y*sa; q.z=-h.x*sa+h.y*ca; }
    else if(part==7){ bool hold=umb&&side>0; float a=hold?-1.05:sin(ph+(side>0?PI:0))*.38*amp; float2 h=float2(q.y-1.40,q.z); float lower=smoothstep(1.18,1.06,q.y); if(hold){ float2 e=float2(q.y-1.12,q.z); float b=-1.75; h=lerp(float2(h.x,h.y),float2(-.28+e.x*cos(b)+e.y*sin(b),-e.x*sin(b)+e.y*cos(b)),lower); a=-.12; } float ca=cos(a),sa=sin(a); q.y=1.40+h.x*ca+h.y*sa; q.z=-h.x*sa+h.y*ca; }
    if((part==5||part==6)&&!umb) q=float3(0,1.2,0); if(part==5||part==6){ q.x+=.14; q.z+=.20; }
    if(part==1&&q.y<1.0) q.y-= (1.0-q.y)*w.look.z*.9; q.y+=bob; q.z+=(q.y-.9)*.035*amp; q*=w.move.w*float3(1,1,1);
    float dist=distance(float3(p.x,1,p.y),_WorldSpaceCameraPos); q*=dist>240?0:1; if(dist<2.7) q=0;
    float3 F=float3(f.x,0,f.y), R=float3(f.y,0,-f.x); v.uv0=float4(v.positionOS.xyz,w.look.x); v.uv1=float4(part,w.look.y,w.look.z,w.look.w); v.positionOS=float3(p.x,.15,p.y)+R*q.x+float3(0,q.y,0)+F*q.z; v.normalOS=normalize(R*n.x+float3(0,n.y,0)+F*n.z); v.tangentOS=float4(R,1);
}
void MDSurface(MDIn i,inout MDOut o)
{
    float part=i.uv1.x, h=i.uv0.w, h2=i.uv1.y; float3 c; o.smoothness=.30; float weave=N3(i.uv0.xyz*9).x;
    if(part<1.5||part>6.5&&part<7.5){ c=h<.30?float3(.018,.020,.026):h<.48?float3(.030,.042,.085):h<.62?float3(.26,.20,.13):h<.74?float3(.16,.16,.165):h<.83?float3(.16,.025,.030):h<.92?float3(.060,.070,.040):float3(.42,.40,.36); if(part>6.5&&i.uv0.y<.90) c=float3(.30,.20,.15); c*=.8+.4*weave; if(part<1.5) c*=1-.5*smoothstep(.012,.004,abs(i.uv0.x))*step(0,i.uv0.z); }
    else if(part<2.5) c=lerp(float3(.018,.020,.028),float3(.075,.070,.065),frac(h2*5.1));
    else if(part<3.5){ c=lerp(float3(.42,.27,.20),float3(.20,.12,.08),frac(h2*3.3)); o.smoothness=.42; }
    else if(part<4.5){ c=lerp(float3(.010,.009,.008),float3(.085,.050,.028),frac(h2*7.7)); o.smoothness=.5; }
    else if(part<5.5){ float k=frac(h2*9.1); c=k<.35?float3(.35,.38,.40):k<.62?float3(.014,.015,.018):k<.76?float3(.35,.02,.03):k<.88?float3(.04,.09,.24):float3(.45,.34,.06); float a=atan2(i.uv0.x,i.uv0.z)/MD_TAU*8; c*=1-.45*smoothstep(.06,.0,abs(frac(a)-.5)*.6*length(i.uv0.xz)); o.smoothness=.82; if(i.N.y<0) c*=.5; }
    else { c=.03; o.smoothness=.6; }
    float wet=_Wet; o.albedo=c; o.smoothness=lerp(o.smoothness,.75,part<1.5&&i.N.y>.5?wet*.6:0); float side=saturate(dot(i.N,normalize(float3(i.P.x>0?1:-1,.15,0)))*.5+.5); float far=smoothstep(60,110,i.dist);
    float fr=pow(1-saturate(dot(i.V,i.N)),4); o.emissive=c*cityEnv(i.N)*2.2+(c+.010*fr)*float3(1.0,.70,.44)*(.50*side*side+.30*far)*_Power; if(part>4.5&&part<5.5) o.emissive+=c*float3(1,.72,.46)*.35*_Power; o.ao=part==2||part==8?.6+.4*saturate(i.uv0.y*1.4):1;
}
