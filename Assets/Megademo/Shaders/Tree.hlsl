#include "TreeSurface.hlsl"
struct TreeData { float3 p; float scale; float yaw,seed,species,tint; }; StructuredBuffer<TreeData> _Trees; StructuredBuffer<int> _TreeIndex; float3 _TreeSun; float _PrevA; float _TreeNight;
TEXTURE2D(_ImpA); TEXTURE2D(_ImpB); float4 _ImpExt[6]; float2 _ImpFade; // half width, half height, centre height; cross-fade distances
#define IMP_AZ 8.0
#define IMP_EL 3.0
static const float impEl[3]={0,.4363,.9599};
void MDVertex(inout MDVert v,float t)
{
    TreeData d=_Trees[_TreeIndex[MDInstance()]]; d.scale*=exp2(_PrevA*.65); float s,c; sincos(d.yaw,s,c);
    if(v.uv0.z>4.5&&v.uv1.x>.5)
    {   // distant trees: one camera facing card showing the nearest of 24 pictures taken of the real model
        int sp=(int)(d.species+.5); float4 e=_ImpExt[sp]; float3 o=d.p+float3(0,e.z*d.scale,0); float3 V=normalize(_WorldSpaceCameraPos-o); float3 l=float3(c*V.x-s*V.z,V.y,s*V.x+c*V.z); float az=atan2(l.x,l.z)/MD_TAU*IMP_AZ+(d.seed-.5)*.35; float el=asin(clamp(V.y,-1,1)); int k=(int)(floor(az+.5)+16)%8, r=el<.2181?0:el<.698?1:2; float2 q=v.uv0.xy;
        float3 R=normalize(cross(float3(0,1,0),V)), U=cross(V,R); v.positionOS=o+(R*q.x*e.x+U*q.y*e.y)*d.scale; v.normalOS=V; v.tangentOS=float4(R,1);
        v.uv0=float4((k+.5+.5*q.x)/IMP_AZ,(sp*IMP_EL+r+.5+.5*q.y)/(6*IMP_EL),5,d.seed); v.uv1=float4(1+d.species*2,d.tint,d.yaw,.5); return;
    }
    float3 p=v.positionOS*d.scale; p.xz=mul(float2x2(c,s,-s,c),p.xz); v.normalOS.xz=mul(float2x2(c,s,-s,c),v.normalOS.xz);
    float w=v.uv1.y; float gust=sin(t*1.1+dot(d.p.xz,float2(.031,.022)))*.6+sin(t*2.3+d.seed*20)*.4; p.xz+=float2(.8,.45)*gust*w*w*.30*d.scale; if(v.uv1.x>.5) p+=float3(sin(t*4.1+p.x*3+d.seed*9),sin(t*3.3+p.z*4),cos(t*3.7+p.y*3))*.028*w;
    v.uv1=float4(v.uv1.x+d.species*2,d.tint,v.uv1.z,v.uv1.w); v.positionOS=d.p+p; v.tangentOS=float4(1,0,0,1);
}
float3 foliageLight(float3 al,float3 N,float3 V,float ao,float leaf)
{
    float mu=saturate(dot(-V,_TreeSun)); float back=(mu*mu*mu*.50+.12*saturate(dot(-N,_TreeSun)))*smoothstep(.30,.95,ao)*leaf; float3 amb=lerp(float3(.22,.24,.15),float3(.46,.54,.66),N.y*.5+.5)*.62*(.10+.90*ao*ao);
    return al*(float3(1.30,1.10,.42)*back*1.5+amb)*(1-_TreeNight)+al*float3(1.0,.62,.34)*(.30+1.55*pow(ao,3))*_TreeNight;
}
void MDSurface(MDIn i,inout MDOut o)
{
    float sp=floor(i.uv1.x*.5+.01), leaf=i.uv1.x-sp*2, tint=i.uv1.y, ao=i.uv1.z, shape=i.uv0.z, seed=i.uv0.w; float fade=saturate((i.dist-_ImpFade.x)/max(_ImpFade.y-_ImpFade.x,1)), dith=mdIGN(i.px+5.588238*(_TaaFrameInfo.z%8));
    if(shape>4.5&&leaf>.5)
    {
        float lod=min(CALCULATE_TEXTURE2D_LOD(_ImpA,s_trilinear_clamp_sampler,i.uv0.xy)-.4,3.0); float4 a=SAMPLE_TEXTURE2D_LOD(_ImpA,s_trilinear_clamp_sampler,i.uv0.xy,lod); float4 b=SAMPLE_TEXTURE2D_LOD(_ImpB,s_trilinear_clamp_sampler,i.uv0.xy,lod); o.clip=(a.a>lerp(.50,.30,saturate(lod*.4))+.16*(dith-.5)&&dith<=fade)?1:0; float k=1/max(a.a,.02); a.rgb*=k; b*=k; a.rgb*=a.rgb; float3 l=normalize(b.xyz*2-1+1e-4); float s,c; sincos(i.uv1.z,s,c); float3 N=float3(c*l.x+s*l.z,l.y,-s*l.x+c*l.z);
        float3 al=a.rgb*leafTint(sp,tint); o.albedo=al*(.20+.52*b.a); o.ao=b.a*b.a; o.smoothness=.2; o.f0=0; o.normal=N; o.emissive=foliageLight(al,N,i.V,b.a,1); return;
    }
    if(leaf<.5)
    {
        TreeShade b=treeBark(sp,i.uv0.y,i.P,i.uv1.w); o.albedo=b.albedo; o.normal=MDBump(i.P,i.N,b.height*saturate(1.6-i.dist/45),1); o.smoothness=b.smoothness; o.ao=b.ao*lerp(.55,1,smoothstep(0,.04,i.uv1.w)); o.emissive=b.albedo*lerp(float3(.14,.13,.10),float3(.34,.40,.54),o.normal.y*.5+.5)*1.7*o.ao*(1-_TreeNight)+b.albedo*float3(1,.62,.34)*.5*_TreeNight; if(_TreeNight>0){ float2 g=float2(i.uv0.y*3+floor(i.uv0.z/.17)*.37,i.uv0.z/.17); float lm=smoothstep(.34,.10,length((frac(g)-.5)*float2(1,1.2))); float l2=smoothstep(14,34,i.dist); o.emissive+=float3(1,.70,.36)*lerp(lm*9*step(.25,hash12(floor(g))),1.3,l2)*_TreeNight; } o.clip=dith>=fade?1:0; return;
    }
    TreeShade f=treeLeaf(sp,shape,i.uv0.xy,seed,ao); float3 al=f.albedo*lerp(1,leafTint(sp,tint),f.leaf)*lerp(1,.72,smoothstep(.75,.1,i.uv1.w)); o.clip=f.clip>.5&&dith>=fade&&i.dist>2.0+.8*seed?1:0;
    { float3 gn=cross(ddx(i.P),ddy(i.P)); float gz=abs(dot(gn,i.V))*rsqrt(max(dot(gn,gn),1e-30)); if(gz<.13+.12*seed) o.clip=0; } float3 N=i.N; if(i.dist<70){ float3 dx=ddx(i.P),dy=ddy(i.P); float2 ux=ddx(i.uv0.xy),uy=ddy(i.uv0.xy); float3 T=dx*uy.y-dy*ux.y,B=dy*ux.x-dx*uy.x; float g=max(dot(T,T),dot(B,B)); float sg=ux.x*uy.y-ux.y*uy.x<0?-1:1; if(g>1e-20) N=normalize(N+(T*f.tilt.x+B*f.tilt.y)*sg*rsqrt(g)*.75*saturate(2-i.dist/35)); }
    o.albedo=al*(.28+.78*f.ao); o.ao=f.ao*f.ao*lerp(1,.35,smoothstep(.80,.20,i.uv1.w)); o.smoothness=f.smoothness; o.f0=0; o.normal=N; o.emissive=foliageLight(al,N,i.V,o.ao,f.leaf);
}
