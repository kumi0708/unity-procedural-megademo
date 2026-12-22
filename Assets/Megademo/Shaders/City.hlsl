#include "CityCommon.hlsl"
// uv1.x part: 1 facade 2 roof 3 road 4 crossing 5 plaza 6 kerb 7 sidewalk 8 structure 9 metal 10 lobby glass 11 lamp 12 blade sign 13 media wall 14 awning 15 elevated deck
// Generation view: 0 road graph, 1 blocks, 2 massing, 3 windows and traffic, 4 lighting. 9 = the film.
int cityStage(){ return _MDGen>=1?9:(int)floor(_MDGen*5); }
bool cityGround(float part){ return part>2.5&&part<7.5; }
void MDVertex(inout MDVert v,float t)
{
    int st=cityStage(); if(st>2) return; float part=v.uv1.x; bool ground=cityGround(part); if(st==0&&part>4.5&&ground) v.positionOS.y-=3; if(ground) return;
    if(st<2) v.positionOS.y=-40-.01*v.positionOS.y; else v.positionOS.y*=smoothstep(0,.6,frac(_MDGen*5));
}
void cityGenSurface(MDIn i,int st,inout MDOut o)
{
    float part=i.uv1.x; o.albedo=0; o.smoothness=.1; o.metallic=0; float3 P=i.P; float lit=.35+.65*saturate(dot(i.N,normalize(float3(.45,.8,-.35))));
    if(part<4.5&&part>2.5){ float2 u=i.uv0.xy; float w=fwidth(u.x)+.02; float mid=part<3.5?smoothstep(.35+w,.35,abs(u.x)):1; o.emissive=float3(.05,.30,.42)*(st==0?.8:.35)+float3(.35,.95,1)*mid*(st==0?1.3:.4); return; }
    if(part<7.5&&part>4.5){ float h=hash12(floor(P.xz/90)); o.emissive=(st==1?mdHue(.45+h*.35)*.55:float3(.05,.09,.12))*(.75+.25*step(.5,frac((P.x+P.z)*.08))); return; }
    float2 g=abs(frac(P.xz*.5+P.y*0)-.5); float fl=smoothstep(.06+fwidth(P.y)*.3,.0,abs(frac(P.y/3.7)-.5)*3.7)*saturate(1-fwidth(P.y)*.5); o.emissive=lerp(float3(.20,.27,.34),float3(.46,.50,.52),hash11(i.uv0.w*91+2))*lit+float3(.15,.55,.70)*fl*.5*step(abs(i.N.y),.5);
}
float3 roomColor(float h){ return h<.62?lerp(float3(1.0,.62,.30),float3(1.0,.78,.52),frac(h*7.7)):h<.93?float3(.78,.90,1.0):h<.97?float3(.35,.75,1.0):float3(1.0,.42,.55); }
void facade(MDIn i,inout MDOut o,bool lobby)
{
    float2 cs=float2(max(i.uv1.z,.5),max(i.uv1.y,1)); float2 g=i.uv0.xy/cs; float2 cell=floor(g), f=g-cell; float2 fw=fwidth(g); float lod=smoothstep(.45,1.3,max(fw.x*.6,fw.y)); int look=(int)(i.uv0.z+.5); float seed=i.uv0.w;
    float4 r=look==0?float4(.035,.965,.10,.97):look==1?float4(.20,.80,.22,.80):float4(-.5,1.5,.34,.90); if(lobby) r=float4(.02,.98,.04,.90); bool shop=i.uv0.y<cs.y*1.0&&!lobby; if(shop) r=float4(.06,.94,.06,.80);
    float2 a=smoothstep(r.xz-fw,r.xz+fw,f)*(1-smoothstep(r.yw-fw,r.yw+fw,f)); float win=a.x*a.y; float cover=saturate(r.y-r.x)*saturate(r.w-r.z); win=lerp(win,cover,lod);
    float h=hash13(float3(cell,seed*97+3)), h2=hash13(float3(cell.yx,seed*51+9)); float zone=hash13(float3(floor(cell/float2(5,3)),seed*33)); float litP=saturate(i.uv1.w*(.35+1.3*zone)); if(shop) litP=.93; if(lobby) litP=1;
    float on=step(h,litP)*cityWave(i.P,h2)*_Power; float onAvg=litP*cityWave(i.P,.5)*_Power; float3 rc=roomColor(shop?frac(h2*3.1)*.99:h2);
    float3 T=normalize(cross(float3(0,1,0),i.N)); float3 d=float3(dot(-i.V,T),-i.V.y,max(-dot(-i.V,i.N),.04)); float3 room=float3(cs.x*(look==1?1:2),cs.y,shop?7:5); float cx=look==1||shop?0:frac(cell.x*.5)*2*.5; float3 p=float3((f.x+(look==1||shop?0:cx*2*.5*2*.5))*cs.x,f.y*cs.y,0); if(!(look==1||shop)) p.x=(f.x+frac(cell.x*.5)*2)*cs.x; else room.x=cs.x;
    float3 tt=float3(((d.x>0?room.x:0)-p.x)/(abs(d.x)<1e-4?1e-4:d.x),((d.y>0?room.y:0)-p.y)/(abs(d.y)<1e-4?1e-4:d.y),room.z/d.z); float tm=min(tt.x,min(tt.y,tt.z)); float3 q=p+d*tm; float3 rl=rc;
    float shade; if(tm==tt.y) shade=d.y>0?.75+2.4*step(.35,frac(q.x/1.4))*step(frac(q.x/1.4),.65)*step(.3,frac(q.z/2.2))*step(frac(q.z/2.2),.8):.32; else { shade=.62+.25*saturate(q.y/room.y); float fur=hash12(floor(float2(tm==tt.z?q.x*1.3:q.z*1.1+7,0))+h*70); shade*=q.y<room.y*(.25+.45*fur)?.30+.35*fur:1; } shade*=1-.55*saturate(q.z/room.z)*.6;
    float blind=frac(h*17.3); float bl=blind>.55&&!shop&&!lobby?step((1-(blind-.55)*1.6),f.y):0; float3 inside=rl*lerp(shade,.62*(.85+.15*sin(f.y*cs.y*70)),bl); if(shop){ float gl=N2(float2(cell.x*.37+f.x*.23,f.y*.31+seed)).x; inside*=.7+1.5*gl; }
    float br=(.45+.95*frac(h2*5.3))*(shop?1.5:1); float3 em=inside*on*br*.80; float3 far=rc*.55*(.6+.5*frac(h2*5.3)); em=lerp(em*win,far*(lerp(on,onAvg,saturate(lod*1.0)))*cover,lod);
    float fr=.04+.96*pow(1-saturate(dot(i.V,o.normal)),5); float3 wall=i.color.rgb; float mull=1-win; float n=N3(i.P*.11).x*.6+N3(i.P*.63).y*.4; float streak=N2(float2((i.P.x+i.P.z)*.21,i.P.y*.012)).x; wall*=.72+.35*n+.25*(streak-.5); if(look==1){ float2 bk=float2(i.uv0.x/.9+.5*frac(floor(i.uv0.y/.45)*.5)*2,i.uv0.y/.45); float2 bf=abs(frac(bk)-.5); wall*=1-.28*(1-smoothstep(0,.06,.5-max(bf.x,bf.y)))*(1-saturate(fwidth(bk.y)*2)); }
    o.albedo=lerp(wall,float3(.012,.014,.017),win); o.smoothness=lerp(look==1?.28:.52,.93,win); o.metallic=lerp(look==1?0:.35,0,win); float relief=win*-.10; if(lod<.5) o.normal=normalize(MDBump(i.P,o.normal,relief,.5*(1-lod*2)));
    float3 R=reflect(-i.V,o.normal); float up=saturate(1-i.P.y/26); float3 street=float3(1.0,.60,.34)*(.060*exp(-max(i.P.y,0)/11)+.016*exp(-max(i.P.y,0)/45))*_Power; o.emissive=em+cityEnv(R)*fr*win*1.4+street*wall*14*(1-win)+cityEnv(i.N)*wall*.55; o.ao=lerp(1,.75,win);
}
// Box-projected mirror of the street front: shop band, windows and signs, evaluated analytically where the reflected ray meets the facade plane.
float3 streetMirror(MDIn i,float3 R,float2 u,float X)
{
    float3 dx=ddx(i.P),dy=ddy(i.P); float3 N=float3(0,1,0); float3 A=cross(dy,N)*ddx(u.x)+cross(N,dx)*ddy(u.x), S=cross(dy,N)*ddx(u.y)+cross(N,dx)*ddy(u.y); float sg=dot(dx,cross(dy,N))<0?-1:1; A=normalize(A*sg+1e-9); S=normalize(S*sg+1e-9);
    float ra=dot(R,A), rs=dot(R,S), ry=max(R.y,.003); float d=((ra>0?X:-X)-u.x)/(abs(ra)<.004?(ra>0?.004:-.004):ra); float h=ry*d, s=u.y+rs*d+(ra>0?371:0); float lod=saturate(fwidth(s)*.22), lh=saturate(fwidth(h)*.25);
    float c1=floor(s/3.3), h1=hash11(c1+.5); float3 shop=roomColor(frac(h1*3.1)*.99)*lerp(.55+.9*h1,1,lod)*smoothstep(.0,.7,h)*smoothstep(5.2,3.4,h)*lerp(smoothstep(.02,.10,abs(frac(s/3.3)-.0)),.9,lod);
    float2 w=floor(float2(s/2.7,h/3.7)); float hw=hash12(w+17); float3 win=roomColor(frac(hw*7.3))*lerp(step(.62,hw)*smoothstep(.5,.40,abs(frac(s/2.7)-.5))*smoothstep(.45,.30,abs(frac(h/3.7)-.5)),.20,max(lod,lh))*step(5,h)*.62;
    float k=floor(s/23), hk=hash11(k+3.7); float sign=smoothstep(.07,.04,abs(frac(s/23)-.3-.4*hk))*smoothstep(5,6,h)*smoothstep(17,14,h)*step(.35,hk); float3 neon=lerp(mdHue(hk*5.3),1,.12)*sign*1.9;
    return (shop+win+neon)*exp(-d*.0045)*_Power*cityWave(i.P,.4);
}
float dash(float x,float p,float d,float w){ return smoothstep(-w,w,d*.5-abs(frac(x/p)-.5)*p); }
float stripe(float x,float c,float hw,float w){ return smoothstep(hw+w,hw-w,abs(x-c)); }
void wetness(MDIn i,float porous,float3 base,inout MDOut o)
{
    float2 p=i.P.xz; float n=N2G(p*.021).x*.6+N2G(p*.083+.3).y*.4; float puddle=smoothstep(.50,.60,n)*_Wet; float fine=N2G(p*.9).z; float w=_Wet*(.75+.25*n);
    o.albedo=base*lerp(1,.50,w*porous); o.smoothness=lerp(.26+.18*fine,lerp(.80,.965,puddle),w); float2 gr=0;
    #define RING(S,O) { float2 c=floor(p*S+O); float2 h=hash22(c); float tm=frac(_DT*1.1+h.x*7); float2 q=frac(p*S+O)-.3-.4*h; float r=length(q); float k=sin((r-tm*.42)*62)*smoothstep(.10,.0,abs(r-tm*.42))*(1-tm); gr+=q/(r+.001)*k; }
    float near=saturate(1-i.dist/38); if(near>0&&_RainAmount>.01){ RING(1.7,0) RING(2.3,.37) RING(3.1,.71) gr*=_RainAmount*near*.10*(.35+.65*puddle); } float2 mic=(N2G(p*1.7).xy-.5)*lerp(.10,.020,puddle)*saturate(1-i.dist/70);
    o.normal=normalize(o.normal+float3(gr.x+mic.x,0,gr.y+mic.y)); float3 R=reflect(-i.V,o.normal); float f=.02+.98*pow(1-saturate(dot(i.V,o.normal)),5); o.emissive+=cityEnv(R)*f*w*.9; o.ao=1;
}
void MDSurface(MDIn i,inout MDOut o)
{
    float part=i.uv1.x; int st=cityStage(); if(st<3){ cityGenSurface(i,st,o); return; } if(part<1.5){ facade(i,o,false); return; } if(part>9.5&&part<10.5){ facade(i,o,true); return; }
    float3 P=i.P; float fine=N3(P*.9).x; float mott=N3(P*.13).y; float3 lampC=float3(1.0,.66,.36);
    if(part<2.5){ float3 c=i.color.rgb*.55*(.6+.7*mott); float2 g=abs(frac(P.xz/2.4)-.5); c*=1-.25*(1-smoothstep(0,.03,.5-max(g.x,g.y)))*saturate(1-fwidth(P.x)*.6); wetness(i,.7,c,o); o.emissive+=c*cityEnv(float3(0,1,0))*1.2; return; }
    if(part<4.5||part>14.5)
    {
        float2 u=i.uv0.xy; bool deck=part>14.5; float half=i.uv1.y; float fw=max(fwidth(u.x),fwidth(u.y))+.004; float3 c=float3(.060,.060,.064)*(.75+.5*fine)*(.8+.4*mott); float crack=smoothstep(.012,.0,abs(N2G(P.xz*.035).x-.5))*.4; c*=1-crack; float paint=0; float3 pc=float3(.62,.62,.58);
        if(part<3.5||deck){ float len=deck?1e6:i.uv1.z, lanes=deck?2:i.uv1.w, lw=half/lanes; float x=abs(u.x), s=u.y; float ends=deck?1:step(5.5,s)*step(5.5,len-s); paint+=stripe(x,half-.35,.07,fw)*ends; if(deck) paint+=stripe(x,.25,.07,fw); else paint+=stripe(x,.17,.06,fw)*ends; [loop] for(int k=1;k<(int)lanes;k++) paint+=stripe(x,lw*k,.06,fw)*dash(s,9,3.6,fw)*ends; if(!deck){ float cw=step(1.1,min(s,len-s))*step(min(s,len-s),4.1); paint+=cw*smoothstep(-fw,fw,.25-abs(frac(u.x/1.05)-.5))*step(x,half-.4); paint+=stripe(min(s,len-s),4.9,.18,fw)*step(x,half-.4)*step(0,(s<len*.5?1:-1)*u.x*-1); } }
        paint=saturate(paint)*(.55+.45*smoothstep(.35,.6,fine))*(1-saturate(fw*1.2)); c=lerp(c,pc*.55,paint); wetness(i,1,c,o); if(paint>.5) o.smoothness*=.92; { float3 rr=reflect(-i.V,o.normal); float fz=.02+.98*pow(1-saturate(dot(i.V,o.normal)),5); if(part<3.5) o.emissive+=streetMirror(i,rr,u,half+5)*fz*_Wet*.62; }
        // unlit distance fill: pools below the street lamps beyond the realtime light range
        float far=smoothstep(70,115,i.dist); float len=max(i.uv1.z,1); if(part<3.5){ float s=frac(u.y/len*3)-.5; float pool=exp(-s*s*9)*.75+.25; o.emissive+=c*lampC*pool*far*_Power*cityWave(P,.2)*3.2; o.emissive+=lampC*pool*far*_Power*cityWave(P,.2)*.020; } else o.emissive+=(c*2+.014)*lampC*far*_Power*cityWave(P,.2); return;
    }
    if(part<5.5)
    { // plaza paving: concentric rings with inlaid light lines
        float2 q=P.xz-float2(0,480); float r=length(q), a=atan2(q.x,q.y); float ring=floor(r/3.2); float seg=floor(8+ring*4); float2 t=float2(frac(r/3.2),frac((a/MD_TAU+ring*.137)*seg)); float w=fwidth(r)/3.2+.002; float joint=1-smoothstep(.012,.012+w*2,min(t.x,1-t.x)); float arc=min(t.y,1-t.y)*MD_TAU*r/seg/3.2; joint=max(joint,1-smoothstep(.010,.010+w*2,arc)); float tone=hash12(float2(ring,floor((a/MD_TAU+ring*.137)*seg))+3); float3 c=lerp(float3(.070,.070,.074),float3(.135,.130,.125),tone)*(.8+.4*fine); c*=1-.65*joint; wetness(i,.9,c,o); float ln=smoothstep(.10+w*3,.10,abs(r-40.))+smoothstep(.07+w*3,.07,abs(r-62.)); float ray=step(26,r)*step(r,40)*smoothstep(.09,.03,abs(frac(a/MD_TAU*12+.5)-.5)*MD_TAU*r/12); o.emissive+=(ln*1.6+ray*.9)*float3(.45,.80,1.0)*_Power*(.75+.25*sin(_DT*MD_TAU*1.6-r*.3))*saturate(1.2-i.dist/260); return;
    }
    if(part<7.5){ float2 g=abs(frac(P.xz/float2(1.2,.6))-.5); float jw=1-smoothstep(.0,.025,.5-max(g.x,g.y)); float3 c=float3(.095,.093,.09)*(.7+.6*fine)*(.75+.4*mott); if(part<6.5) c=float3(.14,.14,.14)*(.7+.5*fine); else c*=1-.4*jw*saturate(1-fwidth(P.x)*3); wetness(i,.85,c,o); o.smoothness=min(o.smoothness,lerp(.55,.95,smoothstep(.5,.6,N2G(P.xz*.021).x))); float far=smoothstep(70,115,i.dist); o.emissive+=c*lampC*far*_Power*cityWave(P,.2)*1.3; return; }
    if(part<8.5){ float3 c=i.color.rgb*(.65+.6*mott)*(.8+.4*fine); if(i.uv1.y>.5) c=float3(.20,.21,.22); o.albedo=c; o.metallic=i.uv1.y>.5?.7:.15; o.smoothness=.42+.2*_Wet; o.emissive=c*cityEnv(i.N)*1.0+c*float3(1,.6,.32)*.35*exp(-max(P.y,0)/9)*_Power*.6; return; }
    if(part<9.5){ o.albedo=float3(.09,.095,.10)*(.7+.6*fine); o.metallic=.6; o.smoothness=.45; o.emissive=o.albedo*cityEnv(i.N)*1.2; return; }
    if(part<11.5){ float k=i.uv1.y; float3 c=lampC*5; if(k>.5&&k<1.5) c=float3(1,.06,.03)*7*(.25+.75*smoothstep(-.2,.6,sin(_DT*2.4))); else if(k>1.5&&k<2.5) c=float3(.45,.8,1)*3.4; else if(k>2.5&&k<3.5) c=float3(.08,1,.42)*4; else if(k>3.5) c=float3(.30,.68,1.0)*1.5; o.albedo=0; o.emissive=c*_Power*cityWave(P,.1); return; }
    float2 u=i.uv0.xy; float h=i.uv1.y, kind=i.uv1.z; float3 c1=mdHue(h*.55+.50), c2=mdHue(h*.55+.95); float on=_Power*cityWave(P,.3); o.albedo=.02; o.smoothness=.75; 
    if(part<12.5){ float2 g=float2(frac(u.x/1.7*1.0),u.y/1.5); float2 c=floor(g*float2(1,1)); float2 q=(g-c)-.5; q.x=(u.x/1.7-.5)*1.15; float hh=hash12(c+h*91); float a=hh<.34?abs(length(q)-.27):hh<.67?abs(max(abs(q.x),abs(q.y))-.27):abs(max(abs(q.x)*.87+q.y*.5,-q.y)-.17); float w=fwidth(g.y)*1.2; float gl=smoothstep(.045+w,.035,a)+.22*exp(-a*13); float bd=smoothstep(.50,.47,abs(u.x/1.7-.5))*0+smoothstep(.07,.03,min(u.x,1.7-u.x)); o.emissive=(lerp(c1,c2,step(.5,kind*.25+hh*.3))*gl*2.6+c2*bd*1.6)*on*step(.6,i.uv0.y>-1?1:0); return; }
    if(part<13.5){ float2 g=u*3.2; float2 c=floor(g), q=frac(g)-.5; float2 s=c/3.2; float v; if(kind<1) v=pow(saturate(N2(s*.045+float2(_DT*.03,_DT*.05)).x*1.8-.5),2); else if(kind<2) v=pow(.5+.5*sin(length(s-float2(6,5))*1.6-_DT*3),4); else if(kind<3) v=step(.55,N2(float2(s.x*.05,floor(s.y*.8)*.13+floor(_DT*1.6)*.37)).x)*.8; else v=pow(.5+.5*sin(s.x*.9+sin(s.y*.7+_DT*1.3)*2),6); float px=lerp(smoothstep(.45,.30,max(abs(q.x),abs(q.y))),.45,saturate(fwidth(g.x)*1.2)); o.emissive=lerp(c1,c2,saturate(s.y/12))*(v*2.3+.05)*px*on*1.6; return; }
    o.albedo=lerp(c1,.2,.5)*.25; o.emissive=lerp(c1,1,.55)*.30*on*(i.N.y<-.5?4:.3);
}
