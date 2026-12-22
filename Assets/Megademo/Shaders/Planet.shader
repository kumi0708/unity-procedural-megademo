Shader "Hidden/Megademo/Planet"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11
    #pragma vertex Vert
    #include "MDFullscreen.hlsl"
    #include "Space.hlsl"
    float4 _Planet; float3 _PlanetSun; float _PlanetSpin,_PlanetCloud,_SpaceBg,_PlanetWarm;
    float fbmP(float3 p,int o){ float s=0,a=.5,w=0; for(int k=0;k<o;k++){ s+=a*N3L(p,0).x; w+=a; p=p*2.03+float3(.17,.31,.07); a*=.52; } return s/w; }
    float land(float3 n,int o){ float3 q=n*.36+.21; q+=(N3L(n*.22+.6,0).xyz-.5)*.20; float r=1-abs(fbmP(n*.9+.4,min(o,5))*2-1); return fbmP(q,o)*1.0+(r-.8)*.13; }
    float cloudP(float3 n,int o){ float3 q=n; float a=_DT*.006; q.xz=mul(mdR(a),q.xz); q+=(N3L(q*.5,0).xyz-.5)*.30; float c=fbmP(q*float3(.55,.95,.55),o); float cell=N3L(q*1.6,0).y; return smoothstep(.505,.68,c+cell*.10-.045); }
    float4 Frag(Varyings i):SV_Target
    {
        float2 uv=FxUV(i); float3 rd=FxRay(uv), ro=_WorldSpaceCameraPos-_Planet.xyz; float R=_Planet.w; float3 L=_PlanetSun; float3 col=starField(rd)*_SpaceBg; float sm=dot(rd,L); 
        float2 h=mdSphere(ro,rd,R), a=mdSphere(ro,rd,R*1.045); if(h.x>1e8||h.y<0) col+=(smoothstep(.99965,.9999,sm)*40+pow(saturate(sm),900)*6+pow(saturate(sm),60)*.35)*float3(1,.88,.72)*_SpaceBg;
        float px=1.2/_ScreenSize.y;
        if(a.y>0&&a.x<1e8)
        {
            float t0=max(a.x,0), t1=a.y; bool hit=h.y>0&&h.x<1e8; if(hit) t1=h.x;
            float3 surf=0;
            if(hit)
            {
                float3 p=ro+rd*h.x, n=p/R; float3 m=n; m.xz=mul(mdR(_PlanetSpin),m.xz); int oc=(int)clamp(log2(R/max(h.x,1)*8)+5,5,10); float e=lerp(.0022,.0007,saturate(oc-6)/4.); float l0=land(m,oc); float3 tx=normalize(cross(m,float3(0,1,0.01))), ty=cross(m,tx); float lx=land(normalize(m+tx*e),oc), ly=land(normalize(m+ty*e),oc); const float sea=.515; float isL=smoothstep(sea-.002,sea+.004,l0); float el=saturate((l0-sea)*7);
                float3 g=(tx*(lx-l0)+ty*(ly-l0))/e; float3 nm=normalize(m-g*.13*isL); float3 Lm=L; Lm.xz=mul(mdR(_PlanetSpin),Lm.xz); float ndl=dot(m,Lm); float dl=saturate(dot(nm,Lm))*smoothstep(-.10,.12,ndl);
                float lat=abs(m.y)+.16*(l0-.5)*2; float moist=N3L(m*.6+.77,0).x; float3 gc=lerp(float3(.30,.215,.115),float3(.045,.095,.030),smoothstep(.40,.60,moist+.08*(1-lat))); gc=lerp(gc,float3(.21,.175,.145),smoothstep(.28,.75,el)); gc=lerp(gc,float3(.80,.84,.88),smoothstep(.62,.95,el)); float ice=smoothstep(.80,.90,lat); gc=lerp(gc,float3(.78,.84,.90),ice);
                float shelf=smoothstep(sea-.055,sea,l0); float3 oc2=lerp(float3(.006,.022,.060),float3(.016,.105,.130),shelf*shelf); oc2=lerp(oc2,float3(.70,.78,.86),ice*.85); float3 al=lerp(oc2,gc,isL);
                float cl=cloudP(m,oc-1)*_PlanetCloud; float csh=cloudP(normalize(m+Lm*.016),5)*_PlanetCloud; float3 term=lerp(float3(1.0,.42,.18),float3(1,.96,.90),smoothstep(-.02,.30,ndl)); surf=al*dl*term*(1-.68*csh)*2.7; float3 rv=reflect(rd,n); surf+=pow(saturate(dot(rv,L)),90)*float3(1.0,.72,.45)*1.9*(1-isL)*(1-ice)*(1-csh)*step(0,ndl); surf+=pow(saturate(dot(rv,L)),14)*float3(.30,.24,.18)*(1-isL)*(1-csh)*.5*step(0,ndl);
                float cx=cloudP(normalize(m+tx*.006),6)-cloudP(normalize(m-tx*.006),6), cy=cloudP(normalize(m+ty*.006),6)-cloudP(normalize(m-ty*.006),6); float cshade=saturate(ndl*1.0+.12-dot(tx*cx+ty*cy,Lm)*.9*_PlanetCloud); float3 cc=term*cshade*smoothstep(-.06,.10,ndl)*2.25+float3(.02,.03,.05)*smoothstep(-.2,.3,ndl); surf=lerp(surf,cc,cl*.93); surf+=al*float3(.012,.018,.030)*smoothstep(-.3,.3,ndl);
                col=0;
            }
            // single scattering through a thin exponential shell
            float3 bR=float3(5.8,13.5,33.1)*.052/R*11; float H=R*.0085; float3 sc=0; float od=0; const int N=14; float dt=(t1-t0)/N; for(int k=0;k<N;k++){ float t=t0+(k+.5)*dt; float3 p=ro+rd*t; float hh=length(p)-R; float d=exp(-max(hh,0)/H); od+=d*dt; float3 pn=p/length(p); float c=dot(pn,L); float path=H*d*rcp(max(c+.16,.05))*1.1; float sun=smoothstep(-.20,.10,c); sc+=d*dt*sun*exp(-(path+od)*bR*.55); }
            float3 Tr=exp(-od*bR); float ph=.75*(1+sm*sm); col=(col+surf)*Tr+sc*bR*ph*2.6+sc*bR.bbb*.10*mdPhase(sm,.72)*float3(1,.8,.6);
        }
        return float4(max(col,0),1);
    }
    ENDHLSL
    SubShader { Tags { "RenderPipeline"="HDRenderPipeline" } ZWrite Off ZTest Always Cull Off Pass { HLSLPROGRAM
    #pragma fragment Frag
    ENDHLSL } }
}
