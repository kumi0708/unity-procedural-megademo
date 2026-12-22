Shader "Hidden/Megademo/Underwater"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11
    #pragma vertex Vert
    #include "MDFullscreen.hlsl"
    #include "Underwater.hlsl"
    float4 _Body0,_Body1; float _ShaftGain; float _FxAmount;
    // Shadow of the whale (capsule) cast into the light shafts.
    float bodyShadow(float3 p){ float3 a=_Body0.xyz,b=_Body1.xyz-a; float3 n=cross(b,_WaterSun); float nl=length(n); if(nl<1e-3) return 1; float d=abs(dot(p-a,n/nl)); float3 m=cross(_WaterSun,n); float u=dot(p-a,m)/dot(b,m); float up=dot(a+b*u-p,_WaterSun); float R=1.5*sqrt(saturate(1-pow(abs(u*2-.85)*.95,2))); float inside=smoothstep(R*1.25,R*.55,d)*smoothstep(-.03,.03,u)*smoothstep(1.03,.97,u)*step(0,up); return 1-.92*inside*_Body0.w; }
    float4 FragShafts(Varyings i):SV_Target
    {
        float2 uv=FxUV(i); float3 rd=FxRay(uv), ro=_WorldSpaceCameraPos; float raw=FxRawDepth(uv); float tmax=min(FxDistance(uv,raw),46); if(FxIsSky(raw)) tmax=46;
        if(rd.y>.001) tmax=min(tmax,(_WaterSurf-ro.y)/rd.y); const int N=26; float dt=tmax/N; float t=dt*frac(mdIGN(i.positionCS.xy)+frac(_TaaFrameInfo.z*.61803)); float3 sum=0; float mu=saturate(dot(rd,_WaterSun)); float ph=.24+1.3*pow(mu,3)+1.3*pow(mu,14);
        for(int k=0;k<N;k++){ float3 p=ro+rd*t; float2 q=p.xz-_WaterSun.xz/_WaterSun.y*(p.y-_WaterSurf); float depth=max(_WaterSurf-p.y,0); float c=caustL(q*.62,1.6+depth*.035); c=c*c*1.5; sum+=c*bodyShadow(p)*exp(-depth*float3(.055,.026,.022))*waterTrans(t)*smoothstep(0,9,t)*dt; t+=dt; }
        return float4(sum*float3(.40,.90,.92)*ph*_ShaftGain*_WaterLight*.055,1);
    }
    float3 surface(float3 ro,float3 rd,float3 col)
    {   // underside of the sea: Snell window broken up by waves
        float t=(_WaterSurf-ro.y)/rd.y; if(rd.y<.012||t<0) return col; float2 p=(ro+rd*t).xz; float2 n=0; 
        // slope of a sum of directional waves, domain warped so that no lattice is visible; short waves fade with distance
        float2 q=p+(N2L(p*.011,0).xy-.5)*9; float lod=log2(1+t*.10); float k=.32,am=.085,an=.7;
        for(int j=0;j<9;j++){ float2 d=float2(cos(an),sin(an)); float ph=dot(q,d)*k+_DT*sqrt(9.8*k)*.8+j*1.7; float e=exp(sin(ph)-1); n+=d*(e*cos(ph))*am*2.2/(1+pow(t*k*.030,2)); an+=2.399; k*=1.42; am*=.93; }
        n+=(N2L(p*.16-_DT*.02,lod+1).xy-.5)*.22;
        float3 N=normalize(float3(n.x,-1.,n.y)); float ci=saturate(dot(-rd,N)); float si=1.333*sqrt(saturate(1-ci*ci)); float window=1-smoothstep(.80,1.14,si);
        float3 T=normalize(refract(rd,N,1.333)+1e-5); float sun=pow(saturate(dot(T,_WaterSun)),160); float3 sky=lerp(float3(.05,.30,.42),float3(.24,.66,.74),saturate(T.y*1.1))+sun*float3(1,.97,.85)*11; float3 refl=waterColor(reflect(rd,N))*.9;
        float3 s=lerp(refl,sky,window)*_WaterLight; s+=caustL(p*.8,lod*.7)*float3(.25,.62,.62)*.35*_WaterLight; return lerp(col,s,exp(-t*.020));
    }
    float4 FragTrans(Varyings i):SV_Target { float2 uv=FxUV(i); float raw=FxRawDepth(uv); if(FxIsSky(raw)) return 0; float3 T=waterTrans(FxDistance(uv,raw)); return float4(lerp(1,T,_FxAmount),1); }
    float4 FragAdd(Varyings i):SV_Target { float2 uv=FxUV(i); float raw=FxRawDepth(uv); float3 rd=FxRay(uv); float3 bg=waterColor(rd); float3 c; if(FxIsSky(raw)) c=surface(_WorldSpaceCameraPos,rd,bg); else c=bg*(1-waterTrans(FxDistance(uv,raw))); return float4((c+FxSample(uv).rgb)*_FxAmount,1); }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" } ZWrite Off ZTest Always Cull Off
        Pass { Name "Shafts" HLSLPROGRAM
        #pragma fragment FragShafts
        ENDHLSL }
        Pass { Name "Transmittance" Blend Zero SrcColor HLSLPROGRAM
        #pragma fragment FragTrans
        ENDHLSL }
        Pass { Name "Inscatter" Blend One One HLSLPROGRAM
        #pragma fragment FragAdd
        ENDHLSL }
    }
}
