#ifndef MD_FULLSCREEN
#define MD_FULLSCREEN
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"
#include "MDCommon.hlsl"
float4 _FxSize, _FxTexScale; TEXTURE2D_X(_FxTex);
float2 FxUV(Varyings i){ return i.positionCS.xy*_FxSize.zw; }
// Camera-relative ray through uv.
float3 FxRay(float2 uv){ float3 p=ComputeWorldSpacePosition(uv,UNITY_RAW_FAR_CLIP_VALUE,UNITY_MATRIX_I_VP); return normalize(p-GetCameraRelativePositionWS(_WorldSpaceCameraPos)); }
float FxRawDepth(float2 uv){ return LoadCameraDepth(uint2(min(uv*_ScreenSize.xy,_ScreenSize.xy-1))); }
float FxDistance(float2 uv,float raw){ return length(ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP)); }
bool FxIsSky(float raw){ return raw==UNITY_RAW_FAR_CLIP_VALUE; }
float4 FxSample(float2 uv){ float2 lim=_FxTexScale.zw*.5; return SAMPLE_TEXTURE2D_X_LOD(_FxTex,s_linear_clamp_sampler,min(uv*_FxTexScale.xy,_FxTexScale.xy-lim),0); }
float FxRawFromPosition(float3 rws){ float4 c=mul(UNITY_MATRIX_VP,float4(rws,1)); return c.z/c.w; }
#endif
