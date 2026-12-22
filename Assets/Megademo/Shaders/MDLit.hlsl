#ifndef MD_LIT
#define MD_LIT
// Replaces HDRP's LitData.hlsl: procedural vertex + surface functions feeding every HDRP Lit pass
// (shadow, depth, GBuffer, motion vectors). The including shader provides MDVertex and MDSurface.
#include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/BuiltinUtilities.hlsl"
struct MDIn { float3 P; float3 V; float3 N; float4 T; float4 uv0; float4 uv1; float4 color; float dist; float2 px; };
struct MDOut { float3 albedo; float3 normal; float smoothness; float metallic; float ao; float3 emissive; float coat; float clip; };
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
void MDVertex(inout AttributesMesh v, float t);
void MDSurface(MDIn i, inout MDOut o);
#define HAVE_MESH_MODIFICATION
AttributesMesh ApplyMeshModification(AttributesMesh v, float3 timeParameters)
{
    // HDRP calls this twice in the motion vector pass: with _TimeParameters and _LastTimeParameters.
    MDVertex(v, timeParameters.x == _TimeParameters.x ? _DT : _DTP);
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
    i.uv0=input.texCoord0; i.uv1=input.texCoord1; i.color=input.color; i.dist=length(input.positionRWS); i.px=input.positionSS.xy;
#ifdef MD_DOUBLESIDED
    if(dot(i.N,V)<0) i.N=-i.N;
#endif
    MDOut o; o.albedo=.5; o.normal=i.N; o.smoothness=.4; o.metallic=0; o.ao=1; o.emissive=0; o.coat=0; o.clip=1;
    MDSurface(i,o);
#ifdef MD_CLIP
    clip(o.clip-.5);
#endif
    if(_MDDebug>0){ o.metallic=0; o.smoothness=0; float3 c=o.normal*.5+.5; if(_MDDebug==2) c=float3(frac(i.uv0.xy),0); if(_MDDebug==3) c=mdHue(i.uv1.x*.17+.05)*(.5+.5*saturate(dot(i.N,V))); if(_MDDebug==4) c=frac(i.dist*.1)*.3+exp(-i.dist*.03)*.7; o.albedo=0; o.emissive=c*.6; }
    ZERO_INITIALIZE(SurfaceData,s);
    s.materialFeatures=MATERIALFEATUREFLAGS_LIT_STANDARD; if(o.coat>0) s.materialFeatures|=MATERIALFEATUREFLAGS_LIT_CLEAR_COAT;
    s.baseColor=saturate(o.albedo); s.normalWS=o.normal; s.geomNormalWS=i.N; s.tangentWS=Orthonormalize(input.tangentToWorld[0].xyz+float3(1e-5,0,0),o.normal);
    s.perceptualSmoothness=saturate(o.smoothness); s.ambientOcclusion=saturate(o.ao); s.metallic=saturate(o.metallic); s.coatMask=saturate(o.coat);
    s.specularOcclusion=GetSpecularOcclusionFromAmbientOcclusion(ClampNdotV(dot(s.normalWS,V)),s.ambientOcclusion,PerceptualSmoothnessToRoughness(s.perceptualSmoothness));
    s.ior=1; s.atDistance=1; s.transmittanceColor=1;
    InitBuiltinData(posInput,1,s.normalWS,-s.normalWS,0,0,b);
    b.emissiveColor=max(o.emissive,0);
    PostInitBuiltinData(V,posInput,s,b);
}
#endif
