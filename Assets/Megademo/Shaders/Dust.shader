Shader "Hidden/Megademo/Dust"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11
    #pragma vertex Vert
    #include "MDFullscreen.hlsl"
    float _Tau,_Lift,_CoreI,_Shock; float3 _MonoBase,_CoreP;
    float dens(float3 p,int lod)
    {
        float t=_Tau; float r=length(p.xz); if(r>100||p.y>62||p.y<-1.1) return 0; float front=62*(1-exp(-max(t-2.4,0)*.42)); float hgt=3.5+15*(1-exp(-max(t-2.2,0)*.32))*exp(-r*.012); if(r>front+7&&r>11+t*3+30) return 0; float ring=smoothstep(front+7,front-5,r)*(.45+.9*exp(-pow((r-front+5)/9,2))); float a=ring*exp(-max(p.y+1,0)/hgt)*step(2.4,t)*exp(-max(t-5.2,0)*.42); float burst=exp(-pow((p.y-21-(t)*1.5)/(5+t*4.5),2))*exp(-pow(r/(8+13*(1-exp(-t*.9))),2))*smoothstep(0,.35,t)*exp(-max(t-1,0)*.45); float col=exp(-pow(r/(11+t*1.3),2))*smoothstep(1.4,3,t)*exp(-max(p.y,0)/(20+t*2))*exp(-max(t-5,0)*.16)*.42; float d=(a*1.05+burst*1.15+col); d-=.012; if(d<=0) return 0; float3 q=p*float3(.021,.026,.021);q.y-=t*.018; q.xz-=normalize(p.xz+.01)*t*.012; float n=lod>1?N3L(q,lod).x*.62+.14+.065:N3L(q,lod).x*.62+N3L(q*2.6+.3,lod).y*.28+(lod>0?.065:N3L(q*6.1+.6,0).z*.13); return max(d*smoothstep(.40,.64,n+.10*saturate(d))*(1-.70*_Lift),0);
    }
    float4 Frag(Varyings i):SV_Target
    {
        float2 uv=FxUV(i); float raw=FxRawDepth(uv); float3 rd=FxRay(uv), ro=_WorldSpaceCameraPos-_MonoBase; float dist=FxIsSky(raw)?1e5:FxDistance(uv,raw); float ext=min(102,max(62*(1-exp(-max(_Tau-2.4,0)*.42))+8,42+_Tau*2.5)); float2 s=mdSphere(ro,rd,ext); if(s.x>1e8||_Tau<0) return float4(0,0,0,1); float t0=max(s.x,0), t1=min(s.y,dist); if(rd.y>0) t1=min(t1,(62-ro.y)/rd.y); if(t1<=t0) return float4(0,0,0,1);
        const int N=22; float jit=frac(mdIGN(i.positionCS.xy)+frac(_TaaFrameInfo.z*.61803)); float T=1; float3 L=0; float t=t0; float dt=(t1-t0)/N; float3 c0=_CoreP-_MonoBase; float up=-1; for(int k=0;k<N;k++){ float x=(k+jit)/N; float tt=t0+(t1-t0)*x; float3 p=ro+rd*tt; float d=dens(p,k<8?0:1); if(d>.002){ float3 l=c0-p; float l2=dot(l,l); float sh=exp(-dens(p+l*rsqrt(l2+1e-3)*4.5,2)*5.2); if(k%3==0||up<0) up=exp(-dens(p+float3(0,4,0),2)*2.2); float3 S=float3(1.0,.66,.36)*_CoreI*sh/(1+l2*.0045)*4.8+float3(.055,.080,.130)*up+float3(.16,.105,.070)*.10; float a=1-exp(-d*dt*.20); L+=T*a*S; T*=1-a; if(T<.01) break; } } return float4(L,T);
    }
    float4 Comp(Varyings i):SV_Target
    {
        float2 uv=FxUV(i); float raw=FxRawDepth(uv); float4 a=FxSampleDepth(uv,raw); float3 rd=FxRay(uv), ro=_WorldSpaceCameraPos-_CoreP; float dist=FxIsSky(raw)?1e5:FxDistance(uv,raw); float tc=clamp(-dot(ro,rd),0,dist); float d=length(ro+rd*tc); float3 core=float3(1.0,.74,.46)*_CoreI*(.020/(1+d*d*.10)+exp(-d*d*1.6)*.7*step(tc,dist-.01)); 
        // travelling pressure ring, drawn as a thin luminous shell on the ground plane
        if(_Shock>0&&_Shock<1){ float g=-(_WorldSpaceCameraPos.y-.2)/rd.y; if(g>0&&g<dist+.6){ float3 q=_WorldSpaceCameraPos+rd*g-_MonoBase; float r=length(q.xz), R=_Shock*120; core+=float3(.6,.85,1)*exp(-pow((r-R)/(1.2+R*.02),2))*(1-_Shock)*1.3; } } return float4(a.rgb+core*lerp(.35,1,a.a),a.a);
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" } ZWrite Off ZTest Always Cull Off
        Pass { HLSLPROGRAM
        #pragma fragment Frag
        ENDHLSL }
        Pass { Blend One SrcAlpha, Zero One HLSLPROGRAM
        #pragma fragment Comp
        ENDHLSL }
    }
}
