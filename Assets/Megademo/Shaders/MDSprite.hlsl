#ifndef MD_SPRITE
#define MD_SPRITE
// Procedural camera-facing sprites. The includer implements:
//   void MDSprite(uint id, out float3 worldPos, out float radius, out float3 radiance, out float4 extra);
//   float4 MDShade(float2 q, float3 radiance, float4 extra);   (additive result)
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
#include "MDCommon.hlsl"
struct SV { float4 pos:SV_POSITION; float2 q:TEXCOORD0; nointerpolation float3 c:TEXCOORD1; nointerpolation float4 e:TEXCOORD2; };
#ifndef MD_MINPX
#define MD_MINPX 1.3
#endif
#ifndef MD_MAXPX
#define MD_MAXPX 220.0
#endif
void MDSprite(uint id,out float3 P,out float r,out float3 c,out float4 e);
float4 MDShade(float2 q,float3 c,float4 e);
SV Vert(uint vid:SV_VertexID)
{
    SV o; uint id=vid/6u, k=vid%6u; float2 q=float2((k==1||k==2||k==4)?1:-1,(k==2||k==4||k==5)?1:-1); if(k==3) q=float2(-1,-1); if(k==0) q=float2(-1,-1); if(k==1) q=float2(1,-1); if(k==2) q=float2(1,1); if(k==4) q=float2(1,1); if(k==5) q=float2(-1,1);
    float3 P,c; float r; float4 e; MDSprite(id,P,r,c,e); float3 rel=GetCameraRelativePositionWS(P); float4 h=mul(UNITY_MATRIX_VP,float4(rel,1));
    float px=r*abs(UNITY_MATRIX_P._m11)*_ScreenSize.y*.5/max(h.w,1e-3); float want=clamp(px,MD_MINPX,MD_MAXPX); c*=min(1,(px*px)/(MD_MINPX*MD_MINPX));
    o.pos=h; o.pos.xy+=q*want*2*_ScreenSize.zw*h.w; if(h.w<.02||!any(c>1e-5)) o.pos=float4(2,2,2,1); o.q=q; o.c=c; o.e=e; return o;
}
float4 Frag(SV i):SV_Target0 { return float4(MDShade(i.q,i.c,i.e).rgb,0); }
#endif
