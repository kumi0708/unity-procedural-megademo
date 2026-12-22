#ifndef MD_SKY
#define MD_SKY
// Analytic dawn sky shared by the terrain, clouds, ocean and aerial perspective.
float3 _SkySun; float _SkyWarm; float _CloudCover;
float3 skyBase(float3 d)
{
    float mu=saturate(dot(d,_SkySun)*.5+.5), m=saturate(dot(d,_SkySun)); float h=max(d.y,0); float az=saturate(dot(normalize(d.xz+1e-5),normalize(_SkySun.xz))*.5+.5);
    float3 zen=lerp(float3(.060,.150,.34),float3(.045,.095,.24),_SkyWarm); float3 hor=lerp(float3(.42,.55,.70),lerp(float3(.30,.30,.44),float3(1.15,.52,.24),pow(az,2.5)),_SkyWarm);
    float3 mid=lerp(float3(.20,.36,.58),lerp(float3(.15,.20,.38),float3(.62,.38,.34),pow(az,2)),_SkyWarm);
    float3 c=lerp(hor,mid,smoothstep(0,.16,h)); c=lerp(c,zen,smoothstep(.06,.62,h));
    c+=lerp(float3(.9,.8,.6),float3(1.3,.55,.20),_SkyWarm)*(pow(m,8)*.20+pow(m,64)*.45+pow(m,700)*1.6)*(1-.4*h);
    return c;
}
float3 skySun(float3 d){ float m=dot(d,_SkySun); return float3(1.,.78,.50)*smoothstep(.99982,.99993,m)*60; }
float fogDensity(float y){ return .00016*exp(-max(y,0)*.0016)+.00085*exp(-max(y,0)*.020); }
// Optical depth through two exponential layers.
float fogOD(float ya,float yb,float l){ float2 k=float2(.0016,.020), a=float2(.00016,.00085); float dy=yb-ya; float2 r; ya=max(ya,-20); yb=max(yb,-20); float2 ea=exp(-ya*k),eb=exp(-yb*k); r=abs(dy)>.5?(ea-eb)/(k*(yb-ya+sign(dy)*1e-3)):ea; return l*dot(a,abs(r)); }
float3 fogColor(float3 d){ float3 q=normalize(float3(d.x,max(d.y,.015)+.02,d.z)); return skyBase(q)*.82; }
#endif
