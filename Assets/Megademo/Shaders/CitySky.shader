Shader "Hidden/Megademo/CitySky"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11
    #pragma vertex Vert
    #include "MDFullscreen.hlsl"
    float _RainAmount,_SkyGlow,_CityFog,_FogH; float3 _GlowCol; float4 _Dust; // dust: ring radius, density, height, time
    float3 sky(float3 d)
    {
        float y=max(d.y,0); float3 c=lerp(float3(.020,.022,.034),float3(.0025,.004,.011),pow(y,.5)); c+=_GlowCol*exp(-y*5.5)*_SkyGlow;
        if(d.y>.02){ float2 p=d.xz/(d.y+.12)*.055+float2(_DT*.0010,0); float n=N2L(p,0).x*.6+N2L(p*2.7+.3,0).y*.28+N2L(p*7+.1,0).z*.12; float m=smoothstep(.42,.72,n); c=lerp(c,_GlowCol*.85*(_SkyGlow+.12)*(.50+1.1*exp(-y*3))*(.5+n),m*.8*smoothstep(.02,.12,d.y)); float s=hash13(floor(d*310)); c+=(1-m)*step(.9988,s)*smoothstep(.2,.7,d.y)*.12*(1-_RainAmount); } return c;
    }
    float3 horizon(){ return float3(.018,.020,.031)+_GlowCol*.92*_SkyGlow; }
    // Beyond the modelled blocks the city goes on as a carpet of lights: streets, windows and roof lamps evaluated on the ground plane.
    float3 carpet(float3 ro,float3 rd)
    {
        float t=ro.y/max(-rd.y,1e-4); float2 p=ro.xz+rd.xz*t; float w=t*.0011/max(-rd.y,.05); float2 g=p/96; float2 f=abs(frac(g+.5)-.5)*96; float2 b=floor(g); float fade=saturate(1.4-w/60); float road=max(smoothstep(9+w,3,f.x)*(.55+.45*step(.5,frac(b.x/3))),smoothstep(9+w,3,f.y)*(.55+.45*step(.5,frac(b.y/4)))); float dens=smoothstep(.30,.62,N2L(p*.00016,0).x+.12);
        float2 q=p/11; float2 c=floor(q); float h=hash12(c+17); float2 o=frac(q)-.2-.6*hash22(c); float s=exp(-dot(o,o)*30)*step(.72,h)*saturate(2-w/6); float3 col=lerp(float3(1,.66,.36),float3(.70,.85,1),step(.93,h)); float3 r=float3(1,.62,.32)*road*.30*lerp(.35,1,fade)+col*s*2.6+float3(1,.70,.45)*.050; return r*dens*_SkyGlow*(.6+.4*fade);
    }
    float4 FragSky(Varyings i):SV_Target { float2 uv=FxUV(i); if(!FxIsSky(FxRawDepth(uv))) discard; float3 rd=FxRay(uv); float3 ro=_WorldSpaceCameraPos; if(rd.y<-.0005){ float t=ro.y/-rd.y; return float4(lerp(sky(normalize(float3(rd.x,0,rd.z))),carpet(ro,rd),exp(-t*.00026)),1); } return float4(sky(rd),1); }
    // exponential height fog, closed form; tinted by the light the streets put into it
    void fog(float2 uv,out float T,out float3 L)
    {
        float raw=FxRawDepth(uv); float3 rd=FxRay(uv); bool isSky=FxIsSky(raw); float dist=isSky?(rd.y<-.0005?min(_WorldSpaceCameraPos.y/-rd.y,4500):4500):FxDistance(uv,raw); float h=_WorldSpaceCameraPos.y; float k=1./_FogH; float a=_CityFog*exp(-h*k); float b=rd.y*k; float od=a*(abs(b)<1e-4?dist:(1-exp(-clamp(b*dist,-40,40)))/b); T=exp(-max(od,0)); float low=exp(-max(h+rd.y*min(dist,260),0)/46); L=(float3(.010,.012,.018)+_GlowCol*(.10+.36*low)*(_SkyGlow*1.2+.02)); L=lerp(L,horizon()*.85,smoothstep(200,2600,dist)*exp(-max(rd.y,0)*6));
    }
    float4 FragT(Varyings i):SV_Target { float T; float3 L; fog(FxUV(i),T,L); return float4(T.xxx,1); }
    float4 FragL(Varyings i):SV_Target { float T; float3 L; fog(FxUV(i),T,L); return float4(L*(1-T),1); }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" } ZWrite Off ZTest Always Cull Off
        Pass { HLSLPROGRAM
        #pragma fragment FragSky
        ENDHLSL }
        Pass { Blend DstColor Zero, Zero One HLSLPROGRAM
        #pragma fragment FragT
        ENDHLSL }
        Pass { Blend One One, Zero One HLSLPROGRAM
        #pragma fragment FragL
        ENDHLSL }
    }
}
