#ifndef CITY_COMMON
#define CITY_COMMON
float _CityOn,_Wet,_Power,_RainAmount; float3 _CityAnchor;
// Cheap analytic stand-in for the night environment: used where SSR has no information.
float3 cityEnv(float3 d){ float y=d.y; float3 c=lerp(float3(.030,.026,.030),float3(.006,.010,.022),smoothstep(-.05,.6,y)); float hz=exp(-abs(y-.05)*7); return (c+hz*float3(.085,.055,.040))*1.6*(.25+.75*_Power); }
// Lights switch on in a wave that spreads from the centre.
float cityWave(float3 P,float h){ float d=length(P.xz-float2(0,120))/1250.; return smoothstep(0,.10,_CityOn*1.45-d-h*.30); }
#endif
