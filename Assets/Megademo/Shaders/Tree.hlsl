// Filtered noise: reading the full-resolution mip while minified thrashes the texture cache (100 ms in the shadow maps).
#define N2T(p) SAMPLE_TEXTURE2D_BIAS(_Noise2D,s_trilinear_repeat_sampler,(p),-.7)
struct TreeData { float3 p; float scale; float yaw,seed,species,tint; }; StructuredBuffer<TreeData> _Trees; StructuredBuffer<int> _TreeIndex; float3 _TreeSun; TEXTURE2D_ARRAY(_LeafCards); float _PrevA;
void MDVertex(inout MDVert v,float t)
{
    TreeData d=_Trees[_TreeIndex[MDInstance()]]; d.scale*=exp2(_PrevA*.65); float s,c; sincos(d.yaw,s,c); float3 p=v.positionOS*d.scale; p.xz=mul(float2x2(c,s,-s,c),p.xz); v.normalOS.xz=mul(float2x2(c,s,-s,c),v.normalOS.xz);
    float w=v.uv1.y; float gust=sin(t*1.1+dot(d.p.xz,float2(.031,.022)))*.6+sin(t*2.3+d.seed*20)*.4; p.xz+=float2(.8,.45)*gust*w*w*.30*d.scale; if(v.uv1.x>.5) p+=float3(sin(t*4.1+p.x*3+d.seed*9),sin(t*3.3+p.z*4),cos(t*3.7+p.y*3))*.028*w;
    v.uv1=float4(v.uv1.x+d.species*2,d.tint,v.uv1.z,v.uv1.w); v.positionOS=d.p+p; v.tangentOS=float4(1,0,0,1);
}
void MDSurface(MDIn i,inout MDOut o)
{
    float sp=floor(i.uv1.x*.5+.01), leaf=i.uv1.x-sp*2, tint=i.uv1.y, ao=i.uv1.z; float2 q=i.uv0.xy; float shape=i.uv0.z, seed=i.uv0.w; o.clip=1;
    if(leaf<.5)
    {
        float2 b=float2(i.uv0.y*6.28,i.uv0.z); float n=N2G(float2(i.uv0.y*1.0,i.P.y*.13)).x, f=N2G(float2(i.uv0.y*3.0,i.P.y*.35)).w; float3 bark=lerp(float3(.070,.050,.036),float3(.17,.135,.105),n*.6+f*.5); if(sp>2.5&&sp<3.5){ bark=lerp(float3(.52,.50,.46),float3(.05,.045,.04),smoothstep(.60,.68,N2G(float2(i.uv0.y*.7,i.P.y*.55)).x)); } if(sp>4.5) bark=float3(.24,.22,.20)*(.6+.7*n);
        o.albedo=bark; o.normal=MDBump(i.P,i.N,f*.05,1); o.smoothness=.15; o.ao=.8; o.emissive=bark*lerp(float3(.16,.15,.12),float3(.34,.40,.54),i.N.y*.5+.5)*.55; return;
    }
    if(shape>.5&&shape<1.5){ float u=q.y*11+seed*7+(N2T(float2(q.x*.3+seed*5,q.y*.7)).x-.5)*2.2, k=abs(frac(u+abs(q.x)*2.6)-.5)*2; float w=1-.93*q.y; float edge=.60+.40*k; float fine=N2T(float2(q.x*1.9+seed*3,q.y*4.3)).w; float open=lerp(1.45,.62,saturate(1.3-i.dist/38)); o.clip=(abs(q.x)<edge*sqrt(saturate(w*1.35))&&q.y<.995&&(1-k)*.8+.42*fine<open+.10*smoothstep(.12,0,abs(q.x))*4)?1:0; ao*=.55+.45*k; }
    else if(shape<2.5){ float best=SAMPLE_TEXTURE2D_ARRAY(_LeafCards,s_trilinear_clamp_sampler,q*.5+.5,floor(seed*7.99)).x*2-1; o.clip=best>0?1:0; ao*=.8+.2*saturate(best*2); }
    else if(shape<3.5){ float y=q.y; float saw=abs(frac(y*13+seed*.37)-.5)*2; float w=(1-y)*(.72+.42*saw)*1.02+.012; float n=N2T(float2(q.x*.21+seed*.3,y*.55)).w, f=N2T(float2(q.x*.55+seed,y*1.6)).w; o.clip=(abs(q.x)<w*(.60+.62*n)&&f+.35*n>.42)?1:0; ao*=.55+.45*saturate(abs(q.x)/max(w,.05)); }
    else { float n=N2T(q*.19+seed*.31).x*.75+N2T(q*.8+seed).w*.35; float f=N2T(q*1.7+seed*3).w, b=N2T(q*.42+seed).z; float r=length(q); o.clip=(r<.30+.75*n+.22*(f-.5)&&f+b*.5>.50+.20*r)?1:0; ao*=.55+.75*b*(.5+f); if(q.y<-.55) o.clip=0; ao*=.6+.4*saturate(q.y*.5+.6); }
    float3 a=float3(.022,.050,.018),b=float3(.050,.088,.030); if(sp>.5&&sp<1.5){ a=float3(.036,.064,.028); b=float3(.075,.105,.042);} else if(sp<2.5&&sp>1.5){ a=float3(.044,.078,.018); b=float3(.085,.125,.034);} else if(sp<3.5&&sp>2.5){ a=float3(.085,.110,.022); b=float3(.150,.165,.045);} else if(sp>3.5){ a=float3(.058,.082,.024); b=float3(.13,.15,.05);} 
    float3 al=lerp(a,b,saturate(tint*.7+seed*.35)); al=lerp(al,al*float3(1.9,.95,.45),.7*smoothstep(.90,.99,tint)*step(1.5,sp)); o.albedo=al*(.35+.80*ao)*lerp(1,.72,smoothstep(.75,.1,i.uv1.w)); o.ao=ao*lerp(1,.45,smoothstep(.70,.15,i.uv1.w)); ao=o.ao; o.smoothness=.22; float3 N=i.N; o.normal=N; 
    if(i.dist<2.3+.8*seed) o.clip=0; float back=(pow(saturate(dot(-i.V,_TreeSun)),3)*.55+.10*saturate(dot(-N,_TreeSun)))*smoothstep(.25,.95,ao); o.emissive=al*float3(1.25,1.1,.45)*back*ao*(shape>2.5?.7:1.5)+o.albedo*lerp(float3(.18,.20,.13),float3(.40,.47,.62),N.y*.5+.5)*.55*(.35+.65*ao); // light transmitted through foliage
}
