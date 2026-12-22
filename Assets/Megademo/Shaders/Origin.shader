Shader "Hidden/Megademo/Origin"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11
    #pragma vertex Vert
    #include "MDFullscreen.hlsl"
    #include "Space.hlsl"
    #include "GalaxyShape.hlsl"
    float _Grow,_Fade,_Tilt,_StarBg,_Spark; float3 _GalaxyC; float4 _Hole; float _HoleFade; float3 _HoleAxis;
    float3 toGal(float3 p){ float c,s; sincos(-_Tilt,s,c); return float3(p.x,p.y*c-p.z*s,p.y*s+p.z*c); }
    // density: x stars, y dust, z HII
    float3 gal(float3 p){ float r=length(p.xz); if(r>21) return 0; float th=.32+.018*r; float v=exp(-abs(p.y)/th); float a=atan2(p.z,p.x)+_DT*1.15/(1.8+r*.42); float ph=a-armAngle(r); float3 n=N3L(float3(cos(a)*r,p.y*3,sin(a)*r)*.055+.2,0).xyz, m=N3L(float3(cos(a)*r,p.y*2.5,sin(a)*r)*.21+.5,0).xyz; ph+=(n.x-.5)*1.5+(m.x-.5)*.45; float arm=pow(.5+.5*cos(ph*2),2.6), dl=pow(.5+.5*cos((ph+.46)*2),5); float fall=exp(-r*.155)*smoothstep(21,13,r); float d=fall*v*(.10+1.5*arm*saturate(n.y*.9+m.x*1.0-.42)); d+=exp(-dot(p,p)*.23)*1.9; float dust=v*v*dl*smoothstep(1.0,3.2,r)*smoothstep(18,8,r)*smoothstep(.36,.62,m.y*.55+n.x*.55)*2.6; float hii=fall*v*pow(arm,3)*smoothstep(.60,.80,m.z*.6+n.z*.55)*3; return float3(d,dust,hii); }
    float4 FragGalaxy(Varyings i):SV_Target
    {
        float2 uv=FxUV(i); float3 rd=toGal(FxRay(uv)), ro=toGal(_WorldSpaceCameraPos-_GalaxyC); float H=1.7; float ta=(-H-ro.y)/rd.y, tb=(H-ro.y)/rd.y; float t0=max(min(ta,tb),0), t1=min(max(ta,tb),70); float2 s=mdSphere(ro,rd,20.5*max(_Grow,.05)); if(s.x>1e8) return float4(0,0,0,1); t0=max(t0,s.x); t1=min(t1,s.y); if(t1<=t0) return float4(0,0,0,1);
        const int N=40; float dt=(t1-t0)/N; float t=t0+dt*frac(mdIGN(i.positionCS.xy)+frac(_TaaFrameInfo.z*.61803)); float T=1; float3 L=0; float g=smoothstep(.35,1,_Grow); for(int k=0;k<N;k++){ float3 p=ro+rd*t; float3 d=gal(p/max(_Grow*_Grow,.05)); float r=length(p.xz); float3 sc=lerp(float3(1.0,.60,.28),float3(.26,.46,1.0),smoothstep(1.2,7.5,r)); L+=T*dt*(sc*d.x*.32+float3(1.0,.16,.28)*d.z*.12); T*=exp(-dt*(d.y*1.35+d.x*.03)); t+=dt; } return float4(L*g*_Fade,lerp(1,T,g));
    }
    float4 FragBack(Varyings i):SV_Target
    {
        float2 uv=FxUV(i); float3 rd=FxRay(uv); float4 g=FxSample(uv); float3 c=starField(rd)*_StarBg*g.a+g.rgb; float3 o=-_WorldSpaceCameraPos+_GalaxyC; float tc=max(dot(o,rd),.01); float d=length(o-rd*tc)/tc; // the first light: tight core, soft halo, expanding rings
        float pu=.72+.28*sin(_DT*MD_TAU*1.6)*exp(-_DT*.15); float3 sp=float3(1.,.86,.66)*(exp(-d*d*90000)*30+.00042/(d*d+.00006)*pu+.010/(d+.03)*pu*.35)*_Spark; float ang=atan2(rd.y,rd.x); 
        float R=length(o); for(int k=0;k<4;k++){ float a=_DT-.8-k*1.05; if(a<0) continue; float rr=a*1.15*(1+.2*k); float tt=dot(o,float3(0,1,0))/dot(rd,normalize(float3(.12*k,1,.18*k-.2))); float3 nrm=normalize(float3(.25*k-.3,1,.30*k-.45)); tt=dot(o,nrm)/dot(rd,nrm); if(tt>0){ float q=length(rd*tt-o); float w=.018+.05*a*.3; sp+=lerp(float3(1,.75,.45),float3(.4,.7,1.),k/3.)*(exp(-pow((q-rr)/w,2))*.9+exp(-abs(q-rr)/(w*5))*.12)*exp(-a*.75)*_Spark; } }
        return float4(c+sp,1);
    }
    // Simplified Schwarzschild-like bending integrated per pixel. Artistic model, not a physically exact solver.
    float3 disk(float3 p,float3 rd,float rs,out float alpha){ float r=length(p.xz)/rs; float a=atan2(p.z,p.x); float om=5.5/pow(r,1.5); float tm=_DT*om; float swirl=a+tm; float l=log(r)*6; float n=N3L(float3(cos(swirl)*r*.16,l*.13,sin(swirl)*r*.16),0).x; float n2=N3L(float3(cos(swirl+.4*l)*.9,r*.55,sin(swirl+.4*l)*.9)*.55,0).x; float n3=N2L(float2(r*.42,(a+tm*.0)*.05+r*.01),0).w; float band=saturate(.25+1.6*(n*.55+n2*.55-.36)); band*=.70+.6*n3; float pr=smoothstep(2.6,3.3,r)*smoothstep(13,6.5,r); float3 vdir=normalize(float3(-p.z,0,p.x)); float beta=.52/sqrt(max(r*.4,1)); float dop=1/(1+beta*dot(rd,vdir)); float T=pow(3.1/r,.75)*dop; float3 col=lerp(float3(1.0,.16,.025),float3(1.0,.58,.22),smoothstep(.30,.75,T)); col=lerp(col,float3(.82,.92,1.15),smoothstep(.85,1.5,T)); alpha=saturate(band*pr*1.15); return col*pow(T,3.0)*band*pr*5.4; }
    float4 FragHole(Varyings i):SV_Target
    {
        float2 uv=FxUV(i); float3 rd=FxRay(uv), ro=_WorldSpaceCameraPos-_Hole.xyz; float rs=_Hole.w; float3 up=normalize(_HoleAxis), fx=normalize(cross(up,float3(0,0,1))), fz=cross(fx,up); float3x3 M=float3x3(fx,up,fz); float3 p=mul(M,ro), v=mul(M,rd); float3 L=0; float T=1; float h2=dot(cross(p,v),cross(p,v)); bool cap=false; float glow=0; float3 pj=p+v*(length(p)*.004)*mdIGN(i.positionCS.xy); 
        for(int k=0;k<150;k++){ float r2=dot(p,p), r=sqrt(r2); if(r<rs){ cap=true; break; } if(r>length(ro)*1.6+rs*20&&dot(p,v)>0) break; float dt=clamp((r-rs*.6)*.115,rs*.018,rs*3.2); float3 a=-1.5*rs*h2*p/(r2*r2*r); float3 v2=v+a*dt; float3 q=p+v2*dt; if(p.y*q.y<0){ float3 c=lerp(p,q,p.y/(p.y-q.y)); float rr=length(c.xz)/rs; if(rr>2.55&&rr<13.2){ float al; float3 e=disk(c,normalize(v2),rs,al); L+=T*e; T*=1-al*.86; } } glow+=dt*exp(-abs(r/rs-1.55)*7)/rs; p=q; v=v2; if(T<.02) break; }
        v=normalize(v); float3 wd=mul(v,M); float3 bg=cap?0:starField(wd)*1.7; L+=T*bg+T*glow*float3(1.0,.60,.28)*.030; return float4(L*_HoleFade,1);
    }
    float4 FragCopy(Varyings i):SV_Target { return float4(FxSample(FxUV(i)).rgb,1); }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" } ZWrite Off ZTest Always Cull Off
        Pass { Name "Galaxy" HLSLPROGRAM
        #pragma fragment FragGalaxy
        ENDHLSL }
        Pass { Name "Back" HLSLPROGRAM
        #pragma fragment FragBack
        ENDHLSL }
        Pass { Name "Hole" HLSLPROGRAM
        #pragma fragment FragHole
        ENDHLSL }
        Pass { Name "Copy" HLSLPROGRAM
        #pragma fragment FragCopy
        ENDHLSL }
    }
}
