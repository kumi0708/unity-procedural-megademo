// Grass and ferns on a grid that follows the camera. A plant belongs to a world cell, so it never slides when the camera moves.
TEXTURE2D(_HeightTex); TEXTURE2D(_NormalTex); float3 _GrassCam,_TreeSun; float _GrassStep; int _GrassN;
void MDVertex(inout MDVert v,float t)
{
    uint id=MDInstance(); int2 k=int2(id%(uint)_GrassN,id/(uint)_GrassN)-_GrassN/2; int2 cell=(int2)floor(_GrassCam.xz/_GrassStep)+k; uint h0=(uint)(cell.x*73856093)^(uint)(cell.y*19349663); float3 h=mdH3(h0), q=mdH3(h0+77u);
    float2 p=(float2(cell)+h.xy)*_GrassStep, uv=p/4096+.5; float y=SAMPLE_TEXTURE2D_LOD(_HeightTex,s_linear_clamp_sampler,uv,0).r; float2 nx=SAMPLE_TEXTURE2D_LOD(_NormalTex,s_linear_clamp_sampler,uv,0).xy*2-1; float ny=sqrt(saturate(1-dot(nx,nx)));
    float clump=N2L(p*.021,0).x*.6+N2L(p*.09+.3,0).y*.4, fern=v.uv1.x; float range=_GrassStep*_GrassN*.5; float s=saturate((range-distance(p,_GrassCam.xz))/(range*.35))*smoothstep(.80,.90,ny)*smoothstep(6,9,y)*smoothstep(380,300,y);
    s*=fern>.5?step(.52,clump)*step(h.z,.75)*(.55+.75*q.x):smoothstep(.22,.48,clump+.25*(q.y-.5))*(.55+.9*q.x*clump+.25*q.z);
    float sn,cs; sincos(q.y*6.283,sn,cs); float3 o=v.positionOS*s; o.xz=mul(float2x2(cs,sn,-sn,cs),o.xz); v.normalOS.xz=mul(float2x2(cs,sn,-sn,cs),v.normalOS.xz);
    float w=v.uv0.y; o.xz+=(float2(.8,.45)*(sin(t*1.5+dot(p,float2(.21,.17)))*.6+sin(t*3.1+h.x*20)*.3)+.25)*w*w*.13*s*(fern>.5?.4:1);
    if(s<.02) o=float3(0,-3,0); float3 g=normalize(float3(nx.x,ny,nx.y)); v.positionOS=float3(p.x,y-.04,p.y)+o; v.normalOS=normalize(g*1.1+v.normalOS*.55); v.tangentOS=float4(1,0,0,1); v.uv1=float4(fern,clump,h.z,q.z);
}
void MDSurface(MDIn i,inout MDOut o)
{
    float w=i.uv0.y, fern=i.uv1.x; float3 a=lerp(float3(.030,.055,.014),float3(.085,.115,.030),i.uv1.z*.7+.3*i.uv1.y), b=lerp(float3(.032,.074,.022),float3(.060,.125,.030),i.uv1.z); float3 al=fern>.5?b:lerp(a,float3(.20,.165,.070),smoothstep(.80,.97,i.uv1.w)); al*=1-.25*abs(i.uv0.x);
    float ao=lerp(.30,1,saturate(w*1.25)); o.albedo=al*(.45+.75*w); o.ao=ao; o.smoothness=.24; o.normal=i.N; float back=pow(saturate(dot(-i.V,_TreeSun)),3)*.5; o.emissive=al*float3(1.25,1.1,.45)*back*w*.5+o.albedo*float3(.46,.50,.50)*ao*2.7; o.clip=1;
}
