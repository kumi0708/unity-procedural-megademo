#ifndef MD_TREE_SURFACE
#define MD_TREE_SURFACE
// Bark and foliage shared by the live trees and by the pass that bakes their distant impostors.
TEXTURE2D_ARRAY(_LeafCards);
struct TreeShade { float3 albedo; float height; float ao; float clip; float2 tilt; float smoothness; float leaf; };
float3 leafColor(float sp,float k)
{
    float3 a=float3(.016,.038,.016),b=float3(.044,.080,.030); if(sp>.5&&sp<1.5){ a=float3(.028,.052,.024); b=float3(.070,.098,.040); } else if(sp<2.5&&sp>1.5){ a=float3(.032,.062,.014); b=float3(.085,.128,.032); } else if(sp<3.5&&sp>2.5){ a=float3(.060,.086,.017); b=float3(.145,.165,.042); } else if(sp>3.5){ a=float3(.045,.068,.020); b=float3(.125,.145,.048); }
    return lerp(a,b,saturate(k));
}
float3 leafTint(float sp,float tint){ float t=step(1.5,sp)*step(sp,3.5); return lerp(lerp(.72,1.25,tint).xxx*lerp(float3(.92,1,1.05),float3(1.12,1,.85),frac(tint*7.3)),float3(2.3,1.02,.35),.85*smoothstep(.93,.99,tint)*t); }
TreeShade treeBark(float sp,float a,float3 P,float h01)
{
    TreeShade o; float4 n=N2G(float2(a*2,P.y*.11)), f=N2G(float2(a*6,P.y*.55)); float crack=smoothstep(.0,.11,abs(N2G(float2(a*2+(n.y-.5)*.35+(f.z-.5)*.05,P.y*.27+n.w*.3)).x-.5+(f.y-.5)*.12)); float3 c=lerp(float3(.070,.054,.042),lerp(float3(.135,.104,.079),float3(.255,.212,.170),n.z),crack)*(.65+.7*f.x); o.height=crack*.020+f.x*.010;
    if(sp>.5&&sp<1.5) c*=lerp(1,float3(1.45,.95,.62),smoothstep(.25,.6,h01)); // pines turn orange towards the top
    if(sp>2.5&&sp<3.5){ float4 l=N2G(float2(a,P.y*1.9)), m=N2G(float2(a*2,P.y*.33)); float dash=smoothstep(.60,.68,l.y)*smoothstep(.40,.60,f.z+.15), scar=smoothstep(.69,.75,m.x); float foot=smoothstep(.10,.015,h01+(n.x-.5)*.07); float3 w=lerp(float3(.40,.36,.31),float3(.60,.57,.52),f.x*.6+n.w*.4); w=lerp(w,float3(.50,.36,.27),smoothstep(.6,.75,m.z)*.35); w=lerp(w,float3(.055,.047,.042),max(dash*.85,scar)); c=lerp(w,c*.55,foot); o.height=lerp((1-dash)*.004-scar*.012+f.x*.003,o.height,foot); }
    if(sp>4.5) c=lerp(float3(.10,.095,.088),float3(.30,.28,.255),n.x*.5+f.x*.5)*(.55+.45*crack);
    float moss=smoothstep(.52,.68,n.w*.55+f.w*.3+.42*saturate(1-h01*7)); c=lerp(c,float3(.040,.066,.015)*(.6+.8*f.x),moss*.8*step(sp,4.5));
    o.albedo=c; o.ao=.55+.45*crack; o.clip=1; o.tilt=0; o.smoothness=.14+.1*f.x; o.leaf=0; return o;
}
// shape 1: conifer frond (x across, y along), shape 2: leaf cluster
TreeShade treeLeaf(float sp,float shape,float2 q,float seed,float ao)
{
    TreeShade o; bool fr=shape<1.5; float4 t=SAMPLE_TEXTURE2D_ARRAY(_LeafCards,s_trilinear_clamp_sampler,float2(q.x*.5+.5,fr?q.y:q.y*.5+.5),fr?8+floor(seed*3.99):floor(seed*7.99)); float wood=smoothstep(.13,.05,t.g);
    o.albedo=lerp(leafColor(sp,t.g*.9+seed*.25-.05)*(.55+.85*t.g),float3(.060,.044,.032),wood); o.clip=t.r>.5?1:0; o.tilt=t.ba*2-1; o.ao=ao*lerp(.55,1,smoothstep(.15,.75,t.g)); o.height=0; o.smoothness=fr?.20:.26; o.leaf=1-wood; return o;
}
#endif
