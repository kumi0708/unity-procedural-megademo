Shader "Megademo/Trails"
{
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "ForwardOnly" Tags { "LightMode"="ForwardOnly" } Blend One One ZWrite Off ZTest LEqual Cull Off ColorMask RGB 0 ColorMask 0 1 ColorMask 0 2 ColorMask 0 3
            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "MDCommon.hlsl"
            #include "Fractal.hlsl"
            #define SEG 72
            float _TrailFade,_Weave,_CamZ,_TrailGather; float3 _GatherP;
            // Analytic curve: no history buffer. s is the arc parameter (metres along z), id selects the strand.
            float3 curve(float4 h,float4 k,float s)
            {
                float a=h.x*MD_TAU, R=9+26*h.y*h.y; float3 w=float3(cos(a+s*.012*(k.x-.5)*4+sin(s*.021+k.y*9)*.9)*R,sin(a+s*.012*(k.x-.5)*4+sin(s*.017+k.z*9)*.9)*R*.72,s); w.xy+=float2(sin(s*.047+k.w*20),cos(s*.053+k.x*20))*3.2*h.z;
                // order: strands lock onto the ribs and rails the fractal is built on
                float3 g; if(h.w<.62){ float n=floor(h.x*16); float ang=(n+.5)*MD_TAU/16; float rr=TUNNEL_R-floor(h.y*3)*.28; float2 sq=float2(cos(ang),sin(ang)); sq/=max(abs(sq.x),abs(sq.y)); g=float3(sq*rr,s); } else { float n=floor(k.x*40); float zc=(floor(_CamZ/CELL_Z)+n-8)*CELL_Z; float ang=h.x*MD_TAU+s*.045*(k.y>.5?1:-1); float rr=TUNNEL_R-floor(h.y*3)*.28; float2 sq=float2(cos(ang),sin(ang)); sq/=max(abs(sq.x),abs(sq.y)); g=float3(sq*rr,zc); }
                g=tunnelBend(g); return lerp(w,g,_Weave);
            }
            struct VO { float4 pos:SV_POSITION; float2 q:TEXCOORD0; float3 c:TEXCOORD1; };
            VO Vert(uint vid:SV_VertexID)
            {
                uint id=vid/(SEG*6u), r=vid%(SEG*6u), sg=r/6u, k=r%6u; float e=(k==1||k==2||k==4)?1:0, sd=(k==2||k==4||k==5)?1:-1; float4 h=mdH4(id), m=mdH4(id+7001u); float u=(sg+e)/SEG; float len=lerp(38,120,m.z), sp=lerp(70,190,m.w); float span=520; float head=frac(h.z*7.1+(_DT-140)*sp/span)*span-140+_CamZ; float s=head-u*len;
                float4 hh=float4(h.xy,m.x,m.y), kk=mdH4(id+15013u); float3 P=curve(hh,kk,s), Q=curve(hh,kk,s+.6); if(_TrailGather>0){ float g=saturate(_TrailGather*1.5-h.y*.5); g*=g; P=lerp(P,_GatherP,g); Q=lerp(Q,_GatherP+float3(0,0,.1),g); }
                float3 cam=_WorldSpaceCameraPos, T=normalize(Q-P+1e-5), V=normalize(P-cam); float3 S=cross(T,V); float sl=length(S); S/=max(sl,1e-4); float l=length(P-cam); float w0=lerp(.018,.10,pow(h.x,4)), w=max(w0*4,l*.0016); float at=w0*4/w; // keeps a minimum pixel width, energy conserved
                VO o; o.q=float2(u,sd); float3 c=lerp(float3(.12,.50,1.0),float3(1.0,.42,.16),smoothstep(.35,.75,h.y+.25*(m.x-.5))); c=lerp(c,float3(.72,.30,1.0),step(.86,m.y)*.8); float body=pow(max(1-u,1e-3),1.7), hd=exp(-u*30)*3.5; float ends=smoothstep(.55,.2,abs(s-_CamZ-110)/260); o.c=c*(body+hd)*at*(1.6+1.8*pow(m.x,3))*_TrailFade*smoothstep(1.0,5,l)*lerp(.25,1,saturate(sl*2.5))*ends;
                o.c=min(max(o.c,0),60); float3 X=P+S*sd*w*(1+hd*.2); o.pos=mul(UNITY_MATRIX_VP,float4(GetCameraRelativePositionWS(X),1)); return o;
            }
            float4 Frag(VO i):SV_Target0 { float d=i.q.y*i.q.y; return float4(max(i.c,0)*(exp(-d*26)*1.6+.16*exp(-d*4))*(1-d),0); }
            ENDHLSL
        }
    }
}
