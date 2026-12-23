// Photographs a tree model: albedo, coverage, normal and occlusion for the distant cards. Runs once while loading.
Shader "Hidden/Megademo/ImpostorBake"
{
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" } Cull Off ZWrite On ZTest LEqual
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "MDCommon.hlsl"
            #include "TreeSurface.hlsl"
            float3 _BakeF,_BakeR,_BakeU; float4 _BakeExt; float _BakeSpecies;
            struct A { float3 p:POSITION; float3 n:NORMAL; float2 a:TEXCOORD0; float2 b:TEXCOORD1; float2 c:TEXCOORD2; float2 d:TEXCOORD3; };
            struct V { float4 c:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float4 u0:TEXCOORD2; float4 u1:TEXCOORD3; };
            struct O { float4 a:SV_Target0; float4 b:SV_Target1; };
            V vert(A i){ V o; float3 q=i.p-float3(0,_BakeExt.z,0); o.c=float4(dot(q,_BakeR)/_BakeExt.x,-dot(q,_BakeU)/_BakeExt.y,.5+.45*dot(q,_BakeF)/_BakeExt.w,1); o.p=i.p; o.n=i.n; o.u0=float4(i.a,i.c); o.u1=float4(i.b,i.d); return o; }
            O frag(V i)
            {
                TreeShade s; float3 n=normalize(i.n); if(i.u1.x<.5) s=treeBark(_BakeSpecies,i.u0.y,i.p,i.u1.w); else { s=treeLeaf(_BakeSpecies,i.u0.z,i.u0.xy,i.u0.w,i.u1.z); clip(s.clip-.5); s.albedo*=lerp(1,.72,smoothstep(.75,.1,i.u1.w))*(.40+.70*s.ao); s.ao*=lerp(1,.45,smoothstep(.70,.15,i.u1.w)); }
                if(dot(n,_BakeF)<0&&i.u1.x<.5) n=-n; O o; o.a=float4(sqrt(s.albedo),1); o.b=float4(n*.5+.5,s.ao); return o;
            }
            ENDHLSL
        }
    }
}
