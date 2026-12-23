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
// Reduced buffer to full size without bleeding over silhouettes: the four texels are weighted by how well their own depth matches this pixel's.
float4 FxSampleDepth(float2 uv,float raw){ float2 st=uv*_FxTexScale.xy/_FxTexScale.zw-.5, b=floor(st), f=st-b; float d0=LinearEyeDepth(raw,_ZBufferParams); float4 s=0; float ws=0; for(int k=0;k<4;k++){ float2 o=float2(k&1,k>>1), t=(b+o+.5)*_FxTexScale.zw; t=clamp(t,_FxTexScale.zw*.5,_FxTexScale.xy-_FxTexScale.zw*.5); float d=LinearEyeDepth(FxRawDepth(t/_FxTexScale.xy),_ZBufferParams); float2 l=lerp(1-f,f,o); float w=(l.x*l.y+.01)/(.02+abs(d-d0)/max(min(d,d0),.1)); s+=w*SAMPLE_TEXTURE2D_X_LOD(_FxTex,s_linear_clamp_sampler,t,0); ws+=w; } return s/ws; }
float FxRawFromPosition(float3 rws){ float4 c=mul(UNITY_MATRIX_VP,float4(rws,1)); return c.z/c.w; }
#endif
