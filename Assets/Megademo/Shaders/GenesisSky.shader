Shader "Hidden/Megademo/GenesisSky"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11
    #pragma vertex Vert
    #include "MDFullscreen.hlsl"
    #include "Sky.hlsl"
    TEXTURE2D(_HeightTex); float _FoamAmount, _FogBoost; float4 _Reveal;
    float tH(float2 p){ return SAMPLE_TEXTURE2D_LOD(_HeightTex,s_linear_clamp_sampler,p/4096.0+.5,0).r; }
    float cloudD(float3 p,bool hq){ float h=saturate((p.y-1500)/1300); float3 q=p*.000072+float3(_DT*.0016,0,_DT*.0007); float4 n=N3L(q,0); float base=n.x*.62+n.y*.48; float prof=smoothstep(0,.12,h)*smoothstep(1,.30,h); float d=base-lerp(.74,.50,_CloudCover)-.14*(1-prof); if(d<=0) return 0; if(hq){ float4 m=N3L(q*6.3+n.x*.2,0); d-=(1-m.y)*.085+(1-m.z)*.045; } return saturate(d*4.2)*prof; }
    float4 FragClouds(Varyings i):SV_Target
    {
        float2 uv=FxUV(i); float3 rd=FxRay(uv), ro=_WorldSpaceCameraPos; if(rd.y<.012||ro.y>1400||!FxIsSky(FxRawDepth(uv))) return float4(0,0,0,1);
        float t0=(1500-ro.y)/rd.y, t1=min((2800-ro.y)/rd.y,t0+7000); if(t0>42000) return float4(0,0,0,1); const int N=20; float dt=(t1-t0)/N; float t=t0+dt*frac(mdIGN(i.positionCS.xy)+frac(_TaaFrameInfo.z*.61803)); float T=1; float3 L=0; float mu=dot(rd,_SkySun); float ph=lerp(mdPhase(mu,.72),mdPhase(mu,-.15),.35)*4.5; float3 sc=lerp(float3(1,.95,.86),float3(1.5,.72,.36),_SkyWarm);
        for(int k=0;k<N&&T>.02;k++){ float3 p=ro+rd*t; float d=cloudD(p,true); if(d>.001){ float s=cloudD(p+_SkySun*120,false)*1.0+cloudD(p+_SkySun*340,false)*1.6; float h=saturate((p.y-1500)/1300); float li=exp(-s*1.9)+.25*exp(-s*.45); float3 amb=lerp(skyBase(float3(0,.25,.97)),skyBase(float3(0,1,0)),h)*(.55+.7*h); float3 c=sc*li*ph*(1-exp(-d*5))*2.1+amb*.62; float a=1-exp(-d*dt*.0075); L+=T*a*c; T*=1-a; } t+=dt; }
        float hz=exp(-t0*.000050); return float4(lerp(skyBase(rd)*(1-T),L,hz),lerp(1,T,smoothstep(0,.35,hz)));
    }
    float4 FragSky(Varyings i):SV_Target { float2 uv=FxUV(i); if(!FxIsSky(FxRawDepth(uv))) discard; float3 rd=FxRay(uv); float4 c=FxSample(uv); float3 sk=skyBase(rd); if(rd.y>.01)
        {   // high cirrus: stretched, warped noise on a distant sheet
            float2 q=rd.xz/(rd.y+.10); q=float2(q.x*.80+q.y*.60,q.y*.80-q.x*.60); float2 w=(N2L(q*.045+.3,0).xy-.5); float n=N2L(q*float2(.050,.150)+w*.55+_DT*.0004,0).x, m=N2L(q*float2(.16,.62)+w*1.4,0).y; float ci=smoothstep(.46,.74,n*.70+m*.42)*smoothstep(.02,.20,rd.y); float mu=saturate(dot(rd,_SkySun)); sk=lerp(sk,sk*.55+lerp(float3(.75,.72,.78),float3(1.30,.72,.46),_SkyWarm*(.35+.65*mu*mu))*.62,ci*.62);
        }
        return float4((sk+skySun(rd))*c.a+c.rgb,1); }
    float od(float2 uv,float raw){ float d=FxDistance(uv,raw); float3 rd=FxRay(uv); return fogOD(_WorldSpaceCameraPos.y,_WorldSpaceCameraPos.y+rd.y*d,d)*_FogBoost; }
    float4 FragFogT(Varyings i):SV_Target { float2 uv=FxUV(i); float r=FxRawDepth(uv); if(FxIsSky(r)) discard; float3 e=exp(-od(uv,r)*float3(.82,1,1.25)); return float4(e,1); }
    float4 FragFogA(Varyings i):SV_Target { float2 uv=FxUV(i); float r=FxRawDepth(uv); if(FxIsSky(r)) discard; float3 e=exp(-od(uv,r)*float3(.82,1,1.25)); return float4(fogColor(FxRay(uv))*(1-e),1); }

    // ---- ocean: analytic wave sum, fully seekable -------------------------------------------------------------------
    float waves(float2 p,int n){ float f=.055,a=1,s=0,w=0,sp=1.0; p*=1; float an=.4; for(int k=0;k<n;k++){ float2 d; sincos(an,d.y,d.x); float x=dot(d,p)*f+_DT*sp+k*1.7; float e=exp(sin(x)-1); float de=e*cos(x); p-=d*de*a*.34/f*.35; s+=e*a; w+=a; an+=2.39996; f*=1.215; a*=.815; sp*=1.085; } return s/w; }
    #define AMP 2.6
    float seaH(float2 p,int n){ return (waves(p,n)-.42)*AMP; }
    struct OD { float4 c:SV_Target; float z:SV_Depth; };
    float4 FragSeaDepth(Varyings i,out float z:SV_Depth):SV_Target { float2 uv=FxUV(i); float3 rd=FxRay(uv); float y=_WorldSpaceCameraPos.y; z=0; if(y<.05||rd.y>-.0005) discard; float t=y/-rd.y; if(t>30000) discard; z=FxRawFromPosition(rd*t); if(z<=0) discard; return 0; }
    float4 FragSea(Varyings i):SV_Target
    {
        float2 uv=FxUV(i); float3 rd=FxRay(uv), ro=_WorldSpaceCameraPos; if(rd.y>-.0005||ro.y<.05) discard; float tp=ro.y/-rd.y; float rawS=FxRawDepth(uv); if(!FxIsSky(rawS)&&FxDistance(uv,rawS)<tp*.985-1.0) discard;
        float fade=exp(-tp*.0011); float top=AMP*.62; float ta=max((ro.y-top)/-rd.y,0), tb=(ro.y+AMP*.42)/-rd.y; float t=ta, pt=ta; 
        if(fade>.03){ float hprev=1; const int S=14; for(int k=0;k<S;k++){ float3 p=ro+rd*t; float h=p.y-seaH(p.xz,9)*fade; if(h<.01+.0004*t){ break; } pt=t; t+=max(h*.85/max(-rd.y,.09)*max(-rd.y,.25),(tb-ta)/90); if(t>tb){ t=tb; break; } } float a=pt,b=t; for(int j=0;j<4;j++){ float m=.5*(a+b); float3 p=ro+rd*m; if(p.y>seaH(p.xz,9)*fade) a=m; else b=m; } t=.5*(a+b); } else t=tp;
        float3 p=ro+rd*t; float e=max(.018,t*.0011); int nn=t<60?26:t<300?18:12; float h0=seaH(p.xz,nn),hx=seaH(p.xz+float2(e,0),nn),hz=seaH(p.xz+float2(0,e),nn); float nf=exp(-t*.00075*(1+max(ro.y-60,0)*.006)); float3 N=normalize(float3((h0-hx)/e*nf,1,(h0-hz)/e*nf)); float rough=lerp(.32,.06,nf);
        float3 V=-rd; float ndv=max(dot(N,V),.02); float F=.02+.98*pow(1-ndv,5); F=lerp(F,.02+.55*pow(1-saturate(V.y),6),1-nf); float3 R=reflect(rd,N); R.y=abs(R.y)+.012; R=normalize(R); float3 refl=skyBase(R)*.95;
        float seabed=min(tH(p.xz),0); float depth=max(-seabed,0)+max(max(abs(p.x),abs(p.z))-1900,0)*.12; float dw=exp(-depth*.16); float3 deep=float3(.004,.030,.046), shallow=float3(.020,.17,.17); float up=lerp(.5,saturate(h0/AMP*1.3+.55),nf); float sss=pow(saturate(dot(V,-_SkySun)*.5+.55),3)*up*up; float3 body=lerp(deep,shallow,dw*.9)*(.6+.8*skyBase(float3(0,1,0)).b*2)+shallow*sss*lerp(float3(1,1,1),float3(1.3,1.0,.7),_SkyWarm)*1.1; body+=dw*dw*float3(.22,.20,.13)*exp(-depth*.7);
        float3 H=normalize(V+_SkySun); float ndh=saturate(dot(N,H)); float al=max(rough*rough,.0012); float d2=ndh*ndh*(al*al-1)+1; float D=al*al/(PI*d2*d2); float spec=min(D*.055,34)*F*saturate(_SkySun.y*6+.2); float3 col=lerp(body,refl,F)+float3(1.0,.62,.30)*spec*2.2;
        float cr=saturate((h0/AMP-.17)*3.6); float4 fn=N2L(p.xz*.045+_DT*.004,log2(1+t*.02)), f2=N2L(p.xz*.21-_DT*.006,log2(1+t*.08)); float foam=smoothstep(.62,1.0,cr+fn.x*.55+f2.w*.35-.28)*nf; float sh=smoothstep(1.5,.1,depth)*smoothstep(.55,.95,.5+.5*sin(depth*5+_DT*1.1+fn.x*9)); sh=max(sh,smoothstep(.30,.03,depth))*nf; foam=max(foam,sh*smoothstep(.30,.65,f2.x*.6+fn.w*.55))*_FoamAmount; float3 fc=(skyBase(float3(0,.8,.6))*1.0+float3(1.0,.70,.45)*saturate(dot(N,_SkySun)+.15)*.9); col=lerp(col,fc*.85,saturate(foam)*.88);
        float3 fe=exp(-fogOD(ro.y,0,t)*_FogBoost*float3(.82,1,1.25)); col=col*fe+fogColor(rd)*(1-fe); return float4(col,1);
    }
    // ---- light shafts: the bright sky around the sun, smeared away from it wherever something stands in front ---------------
    float2 sunUV(out float w){ float4 c=mul(UNITY_MATRIX_VP,float4(_SkySun*1000,1)); w=c.w; c.xy/=max(abs(c.w),1e-4); return float2(c.x*.5+.5,_ProjectionParams.x<0?.5+.5*c.y:.5-.5*c.y); }
    float4 FragRays(Varyings i):SV_Target
    {
        float2 uv=FxUV(i); float w; float2 s=sunUV(w); if(w<=0) return 0; float2 asp=float2(_ScreenSize.x/_ScreenSize.y,1); float2 d=s-uv; float L=length(d*asp); float fall=exp(-L*2.1); if(fall<.02) return 0; const int N=28; float j=mdIGN(i.positionCS.xy+5.588238*(_TaaFrameInfo.z%8)); float a=0,ws=0; float reach=min(1,.75/max(L,.01));
        for(int k=0;k<N;k++){ float t=(k+j)/N; float2 q=uv+d*t*reach; float wt=1-t*.55; ws+=wt; if(any(q<0)||any(q>1)) { a+=wt*.35; continue; } float r=FxRawDepth(q); a+=wt*(FxIsSky(r)?1:saturate((FxDistance(q,r)-700)/2600)*.6); }
        a/=ws; float dist=FxDistance(uv,FxRawDepth(uv)); float body=1-exp(-min(dist,1400)*.0035); float3 c=lerp(float3(1,.86,.66),float3(1,.62,.32),_SkyWarm); return float4(c*a*a*fall*body*.85,1);
    }
    float4 FragRaysAdd(Varyings i):SV_Target { return float4(FxSample(FxUV(i)).rgb,0); }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" } ZWrite Off ZTest Always Cull Off
        Pass { Name "Clouds" HLSLPROGRAM
        #pragma fragment FragClouds
        ENDHLSL }
        Pass { Name "Sky" HLSLPROGRAM
        #pragma fragment FragSky
        ENDHLSL }
        Pass { Name "FogT" Blend Zero SrcColor HLSLPROGRAM
        #pragma fragment FragFogT
        ENDHLSL }
        Pass { Name "FogA" Blend One One HLSLPROGRAM
        #pragma fragment FragFogA
        ENDHLSL }
        Pass { Name "SeaDepth" ZWrite On ZTest LEqual ColorMask 0 HLSLPROGRAM
        #pragma fragment FragSeaDepth
        ENDHLSL }
        Pass { Name "Sea" HLSLPROGRAM
        #pragma fragment FragSea
        ENDHLSL }
        Pass { Name "Rays" HLSLPROGRAM
        #pragma fragment FragRays
        ENDHLSL }
        Pass { Name "RaysAdd" Blend One One, Zero One HLSLPROGRAM
        #pragma fragment FragRaysAdd
        ENDHLSL }
    }
}
