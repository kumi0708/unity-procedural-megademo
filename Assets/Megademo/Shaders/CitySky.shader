Shader "Hidden/Megademo/CitySky"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11
    #pragma vertex Vert
    #include "MDFullscreen.hlsl"
    float _SkyGlow,_CityFog,_FogH; float3 _GlowCol; float4 _Dust; // dust: ring radius, density, height, time
    float3 sky(float3 d)
    {
        float y=max(d.y,0); float3 c=lerp(float3(.020,.022,.034),float3(.0025,.004,.011),pow(y,.5)); c+=_GlowCol*exp(-y*5.5)*_SkyGlow;
        if(d.y>.02){ float2 p=d.xz/(d.y+.12)*.055+float2(_DT*.0010,0); float n=N2L(p,0).x*.6+N2L(p*2.7+.3,0).y*.28+N2L(p*7+.1,0).z*.12; float m=smoothstep(.42,.72,n); c=lerp(c,_GlowCol*.50*(_SkyGlow+.12)*(.35+1.1*exp(-y*3))*(.5+n),m*.8*smoothstep(.02,.12,d.y)); float s=hash13(floor(d*310)); c+=(1-m)*step(.9988,s)*smoothstep(.2,.7,d.y)*.12; } return c;
    }
    float4 FragSky(Varyings i):SV_Target { float2 uv=FxUV(i); if(!FxIsSky(FxRawDepth(uv))) discard; return float4(sky(FxRay(uv)),1); }
    // exponential height fog, closed form; tinted by the light the streets put into it
    void fog(float2 uv,out float T,out float3 L)
    {
        float raw=FxRawDepth(uv); float3 rd=FxRay(uv); float dist=FxIsSky(raw)?4500:FxDistance(uv,raw); float h=_WorldSpaceCameraPos.y; float k=1./_FogH; float a=_CityFog*exp(-h*k); float b=rd.y*k; float od=a*(abs(b)<1e-4?dist:(1-exp(-clamp(b*dist,-40,40)))/b); T=exp(-max(od,0)); float low=exp(-max(h+rd.y*min(dist,260),0)/46); L=(float3(.010,.012,.018)+_GlowCol*(.10+.36*low)*(_SkyGlow*1.2+.02));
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
