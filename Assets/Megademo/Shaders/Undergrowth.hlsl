// Grass and ferns on a grid that follows the camera. A plant belongs to a world cell, so it never slides when the camera moves.
TEXTURE2D(_HeightTex); TEXTURE2D(_NormalTex); float3 _GrassCam,_TreeSun; float _GrassStep; int _GrassN;
void MDVertex(inout MDVert v,float t)
{
    uint id=MDInstance(); int2 k=int2(id%(uint)_GrassN,id/(uint)_GrassN)-_GrassN/2; int2 cell=(int2)floor(_GrassCam.xz/_GrassStep)+k; uint h0=(uint)(cell.x*73856093)^(uint)(cell.y*19349663); float3 h=mdH3(h0), q=mdH3(h0+77u);
    float2 p=(float2(cell)+h.xy)*_GrassStep, uv=p/4096+.5; float y=SAMPLE_TEXTURE2D_LOD(_HeightTex,s_linear_clamp_sampler,uv,0).r; float2 nx=SAMPLE_TEXTURE2D_LOD(_NormalTex,s_linear_clamp_sampler,uv,0).xy*2-1; float ny=sqrt(saturate(1-dot(nx,nx)));
    float clump=N2L(p*.021,0).x*.6+N2L(p*.09+.3,0).y*.4, fern=v.uv1.x; float range=_GrassStep*_GrassN*.5; float s=saturate((range-distance(p,_GrassCam.xz))/(range*.35))*smoothstep(.80,.90,ny)*smoothstep(6,9,y)*smoothstep(380,300,y);
    if(fern>1.5&&fern<2.5)
    {   // boulders, half buried, a few large ones
        float big=pow(h.z,5); s=s<=0?0:step(.60,clump+.45*(q.x-.5))*(.10+.30*q.x+1.5*big)*saturate(s*3); float sn2,cs2; sincos(q.y*6.283,sn2,cs2); float3 r=v.positionOS*s*float3(1+.4*q.z,.65+.6*h.x,1); r.xz=mul(float2x2(cs2,sn2,-sn2,cs2),r.xz); v.normalOS.xz=mul(float2x2(cs2,sn2,-sn2,cs2),v.normalOS.xz); v.normalOS=normalize(v.normalOS);
        v.uv0.zw=float2(v.positionOS.y,s); v.positionOS=s<.02?float3(p.x,y-9,p.y):float3(p.x,y-.10*s,p.y)+r; v.tangentOS=float4(1,0,0,1); v.uv1=float4(2,clump,h.z,q.z); return;
    }
    if(fern>2.5) s*=step(.50,clump)*step(.62,N2L(p*.013+.7,0).y+.25*(q.x-.5))*(.75+.6*q.x);
    else s*=fern>.5?step(.52,clump)*step(h.z,.75)*(.55+.75*q.x):smoothstep(.22,.48,clump+.25*(q.y-.5))*(.55+.9*q.x*clump+.25*q.z);
    float sn,cs; sincos(q.y*6.283,sn,cs); float3 o=v.positionOS*s; o.xz=mul(float2x2(cs,sn,-sn,cs),o.xz); v.normalOS.xz=mul(float2x2(cs,sn,-sn,cs),v.normalOS.xz);
    float w=v.uv0.y; o.xz+=(float2(.8,.45)*(sin(t*1.5+dot(p,float2(.21,.17)))*.6+sin(t*3.1+h.x*20)*.3)+.25)*w*w*.13*s*(fern>.5?.4:1);
    if(s<.02) o=float3(0,-3,0); float3 g=normalize(float3(nx.x,ny,nx.y)); v.positionOS=float3(p.x,y-.04,p.y)+o; v.normalOS=normalize(g*1.1+v.normalOS*.55); v.tangentOS=float4(1,0,0,1); v.uv1=float4(fern+(fern>2.5?v.uv1.y*.4:0),clump,h.z,q.z);
}
void MDSurface(MDIn i,inout MDOut o)
{
    if(i.uv1.x>1.5&&i.uv1.x<2.5)
    {
        float3 P=i.P*1.0; float3 bw=pow(abs(i.N),4); bw/=bw.x+bw.y+bw.z; float4 n=N2G(P.zy*.35)*bw.x+N2G(P.xz*.35)*bw.y+N2G(P.xy*.35)*bw.z, f=N2G(P.zy*1.7)*bw.x+N2G(P.xz*1.7)*bw.y+N2G(P.xy*1.7)*bw.z; float3 c=lerp(float3(.105,.100,.092),float3(.26,.245,.225),n.x*.6+f.y*.4)*(.6+.8*f.x); float moss=smoothstep(.50,.74,i.N.y*.55+n.w*.45+f.w*.22); c=lerp(c,lerp(float3(.022,.040,.008),float3(.075,.105,.022),f.x),moss); float lich=smoothstep(.66,.74,f.z)*(1-moss); c=lerp(c,float3(.34,.36,.28),lich*.6);
        o.albedo=c; o.normal=MDBump(i.P,i.N,(n.x*.05+f.x*.014+moss*.02)*saturate(1.4-i.dist/30),1); float ao=smoothstep(-.35,.35,i.uv0.z); o.ao=lerp(.45,1,ao)*(.7+.4*f.x); o.smoothness=lerp(.30,.12,moss); o.emissive=c*lerp(float3(.16,.16,.11),float3(.40,.46,.58),o.normal.y*.5+.5)*2.6*o.ao; o.clip=1; return;
    }
    float w=i.uv0.y, fern=i.uv1.x; float3 a=lerp(float3(.030,.055,.014),float3(.085,.115,.030),i.uv1.z*.7+.3*i.uv1.y), b=lerp(float3(.032,.074,.022),float3(.060,.125,.030),i.uv1.z); float3 al=fern>.5?b:lerp(a,float3(.20,.165,.070),smoothstep(.80,.97,i.uv1.w)); al*=1-.25*abs(i.uv0.x);
    float ao=lerp(.30,1,saturate(w*1.25)); o.albedo=al*(.45+.75*w); o.ao=ao; o.smoothness=.24; o.f0=0; o.normal=i.N; float back=pow(saturate(dot(-i.V,_TreeSun)),3)*.5; if(fern>3.2){ float k=frac(i.uv1.z*5.7); al=k<.45?float3(.62,.60,.56):k<.75?float3(.60,.42,.05):float3(.30,.16,.52); al=lerp(float3(.65,.42,.04),al,smoothstep(.0,.4,i.uv0.x)); o.albedo=al; } o.emissive=al*float3(1.25,1.1,.45)*back*w*.5+o.albedo*float3(.46,.50,.50)*ao*3.6; o.clip=1;
}
