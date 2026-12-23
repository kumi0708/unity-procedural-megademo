Shader "Megademo/Rain"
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
            float _RainAmount,_Power; float3 _RainTint;
            struct VO { float4 pos:SV_POSITION; float3 q:TEXCOORD0; nointerpolation float3 c:TEXCOORD1; };
            VO Vert(uint vid:SV_VertexID)
            {
                VO o; uint id=vid/6u,k=vid%6u; float2 q=k==0||k==3?float2(-1,-1):k==1?float2(1,-1):k==5?float2(-1,1):float2(1,1); float4 h=mdH4(id); bool splash=(id&3u)==0u; float3 box=float3(44,26,44), cam=_WorldSpaceCameraPos; float3 P; o.c=0;
                if(!splash)
                {
                    float3 vel=float3(1.6,-(15+5*h.w),-.8); float3 p=h.xyz*box+vel*_DT; p-=cam; p=p-floor(p/box)*box-box*.5+cam; float3 d=normalize(vel); float3 V=normalize(p-cam); float3 s=normalize(cross(d,V)); float l=length(p-cam); float w=max(.0022,l*.00055); P=p+s*q.x*w+d*q.y*(.26+.22*h.w); float back=N3L(float3(p.x*.03,p.y*.05,p.z*.03),0).x; o.c=_RainTint*(.022+.09*pow(back,3))*smoothstep(1.2,4,l)*(1-smoothstep(16,22,l))*(.0022/w+.25); if(p.y<.1) o.c=0;
                }
                else
                { // splash crowns on the ground
                    float t=_DT*2.6+h.w*9; float n=floor(t), f=t-n; float2 g=mdH3(id*7u+(uint)max(n,0)*131u).xy; float3 p=float3(g.x*box.x,.16,g.y*box.z); p.xz-=cam.xz; p.xz=p.xz-floor(p.xz/box.xz)*box.xz-box.xz*.5+cam.xz; float3 V=normalize(cam-p); float3 s=normalize(cross(float3(0,1,0),V)); float R=.007+.016*f; P=p+s*q.x*R+float3(0,1,0)*(q.y+1)*R*.55*sin(f*3.1416); float l=length(p-cam); o.c=_RainTint*.055*(1-f)*(1-smoothstep(9,17,l))*smoothstep(.8,2,l);
                }
                o.c*=_RainAmount; o.q=float3(q,splash?1:0); o.pos=mul(UNITY_MATRIX_VP,float4(GetCameraRelativePositionWS(P),1)); if(!any(o.c>1e-5)) o.pos=float4(2,2,2,1); return o;
            }
            float4 Frag(VO i):SV_Target0 { float a=i.q.z>.5?smoothstep(.35,.0,abs(length(float2(i.q.x,(i.q.y+1)*.5))-.7)):(1-i.q.x*i.q.x)*(1-pow(abs(i.q.y),4)); return float4(i.c*a,0); }
            ENDHLSL
        }
    }
}
