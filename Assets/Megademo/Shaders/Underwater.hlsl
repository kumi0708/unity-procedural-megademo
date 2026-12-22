#ifndef MD_UNDERWATER
#define MD_UNDERWATER
// Water body shared by the end of Genesis and the whole Life chapter.
float3 _WaterSun; float _WaterSurf; float _WaterLight; TEXTURE2D(_Caustics); float _CausticScale;
static const float3 kAbsorb=float3(.062,.026,.021);
float caust(float2 p){ return SAMPLE_TEXTURE2D_LOD(_Caustics,s_linear_repeat_sampler,p*_CausticScale,0).r; }
float caustL(float2 p,float l){ return SAMPLE_TEXTURE2D_LOD(_Caustics,s_linear_repeat_sampler,p*_CausticScale,l).r; }
float3 waterColor(float3 d)
{
    float u=d.y*.5+.5, mu=saturate(dot(d,_WaterSun));
    float3 c=lerp(float3(.0010,.0065,.021),float3(.0030,.060,.118),smoothstep(.12,.80,u)); c=lerp(c,float3(.032,.30,.40),pow(smoothstep(.52,1,u),2.2)*.85);
    return (c+float3(.18,.60,.62)*(pow(mu,6)*.34+pow(mu,40)*.75))*_WaterLight;
}
float3 waterTrans(float l){ return exp(-l*kAbsorb); }
float3 waterFog(float3 c,float3 rel){ float l=length(rel); float3 f=waterTrans(l); return c*f+waterColor(rel/max(l,1e-4))*(1-f); }
#endif
