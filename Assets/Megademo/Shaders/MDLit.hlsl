#ifndef MD_LIT
#define MD_LIT
// Replaces HDRP's LitData.hlsl: procedural vertex + surface functions feeding every HDRP Lit pass
// (shadow, depth, GBuffer, motion vectors). The including shader provides MDVertex and MDSurface.
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/BuiltinUtilities.hlsl"
struct MDIn { float3 P; float3 V; float3 N; float4 T; float4 uv0; float4 uv1; float4 color; float dist; float2 px; };
struct MDOut { float3 albedo; float3 normal; float smoothness; float metallic; float ao; float3 emissive; float coat; float clip; float f0; };
int _InstanceBase;
#ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
void MDInstanceSetup(){}
#endif
uint MDInstance(){
#ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
    return unity_InstanceID + (uint)_InstanceBase;
#else
    return (uint)_InstanceBase;
#endif
}
// HDRP carries float2 texture coordinates only. The two float4 streams travel as uv0.xy/uv2 and uv1.xy/uv3.
struct MDVert { float3 positionOS; float3 normalOS; float4 tangentOS; float4 uv0; float4 uv1; float4 color; };
void MDVertex(inout MDVert v, float t);
void MDSurface(MDIn i, inout MDOut o);
#define HAVE_MESH_MODIFICATION
AttributesMesh ApplyMeshModification(AttributesMesh v, float3 timeParameters)
{
    // HDRP calls this twice in the motion vector pass: with _TimeParameters and _LastTimeParameters.
    MDVert m; m.positionOS=v.positionOS; m.normalOS=v.normalOS; m.tangentOS=v.tangentOS; m.uv0=float4(v.uv0,v.uv2); m.uv1=float4(v.uv1,v.uv3); m.color=v.color;
    MDVertex(m, timeParameters.x == _TimeParameters.x ? _DT : _DTP);
    v.positionOS=m.positionOS; v.normalOS=m.normalOS; v.tangentOS=m.tangentOS; v.uv0=m.uv0.xy; v.uv2=m.uv0.zw; v.uv1=m.uv1.xy; v.uv3=m.uv1.zw; v.color=m.color;
    return v;
}
// Perturb a normal by an analytic height difference (Mikkelsen, surface gradient in screen space).
float3 MDBump(float3 P, float3 N, float h, float k)
{
    float3 dx=ddx(P), dy=ddy(P); float3 r1=cross(dy,N), r2=cross(N,dx); float det=dot(dx,r1);
    float3 g=sign(det)*(ddx(h)*r1+ddy(h)*r2); return normalize(abs(det)*N-k*g+1e-12);
}
void GetSurfaceAndBuiltinData(FragInputs input, float3 V, inout PositionInputs posInput, out SurfaceData s, out BuiltinData b)
{
    MDIn i; i.P=GetAbsolutePositionWS(input.positionRWS); i.V=V; i.N=normalize(input.tangentToWorld[2]); i.T=float4(input.tangentToWorld[0],1);
    i.uv0=float4(input.texCoord0.xy,input.texCoord2.xy); i.uv1=float4(input.texCoord1.xy,input.texCoord3.xy); i.color=input.color; i.dist=length(input.positionRWS); i.px=input.positionSS.xy;
#ifdef MD_DOUBLESIDED
    if(dot(i.N,V)<0) i.N=-i.N;
#endif
    MDOut o; o.albedo=.5; o.normal=i.N; o.smoothness=.4; o.metallic=0; o.ao=1; o.emissive=0; o.coat=0; o.clip=1; o.f0=-1;
    MDSurface(i,o);
#ifdef MD_CLIP
#if !(defined(MD_PREPASS)&&SHADERPASS==SHADERPASS_GBUFFER)
    clip(o.clip-.5);
#endif
#endif
    if(_MDDebug>0){ o.metallic=0; o.smoothness=0; float3 c=o.normal*.5+.5; if(_MDDebug==2) c=float3(frac(i.uv0.xy),0); if(_MDDebug==3) c=mdHue(i.uv1.x*.17+.05)*(.5+.5*saturate(dot(i.N,V))); if(_MDDebug==4) c=frac(i.dist*.1)*.3+exp(-i.dist*.03)*.7; if(_MDDebug==5) c=lerp(float3(.25,.85,1),float3(1,.75,.35),frac(i.uv1.x*.37))*1.4; o.albedo=0; o.emissive=c*.6; }
    ZERO_INITIALIZE(SurfaceData,s);
    s.materialFeatures=MATERIALFEATUREFLAGS_LIT_STANDARD; if(o.coat>0) s.materialFeatures|=MATERIALFEATUREFLAGS_LIT_CLEAR_COAT;
    if(o.f0>=0){ s.materialFeatures|=MATERIALFEATUREFLAGS_LIT_SPECULAR_COLOR; s.specularColor=o.f0; }
    s.baseColor=saturate(o.albedo); s.normalWS=o.normal; s.geomNormalWS=i.N; s.tangentWS=Orthonormalize(input.tangentToWorld[0].xyz+float3(1e-5,0,0),o.normal);
    s.perceptualSmoothness=saturate(o.smoothness); s.ambientOcclusion=saturate(o.ao); s.metallic=saturate(o.metallic); s.coatMask=saturate(o.coat);
    s.specularOcclusion=GetSpecularOcclusionFromAmbientOcclusion(ClampNdotV(dot(s.normalWS,V)),s.ambientOcclusion,PerceptualSmoothnessToRoughness(s.perceptualSmoothness));
    if(o.f0==0) s.specularOcclusion=0; // HDRP keeps the grazing reflection of the sky even at F0=0
    s.ior=1; s.atDistance=1; s.transmittanceColor=1;
    InitBuiltinData(posInput,1,s.normalWS,-s.normalWS,0,0,b);
    b.emissiveColor=max(o.emissive,0);
    PostInitBuiltinData(V,posInput,s,b);
}
#endif
