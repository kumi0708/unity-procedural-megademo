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
float3 roomColor(float h){ return h<.62?lerp(float3(1.0,.66,.36),float3(1.0,.80,.56),frac(h*7.7)):h<.95?float3(.80,.91,1.0):h<.98?float3(.45,.78,1.0):float3(1.0,.55,.55); }
// ---- rooms behind the glass. Rays start at the pane (z=0) and travel inwards; everything is evaluated analytically. ----------
float3 shelfWall(float2 u,float h)
{   // shelves of goods, each board lit from below the one above
    float2 g=float2(u.x/1.05+h*7,u.y/.40), c=floor(g), f=g-c; float k=f.x*7; float it=floor(k), fx=k-it; float a=hash13(float3(c,it+h*50)), b=hash13(float3(c.yx+3,floor(it*.5)+h*91)); float top=.38+.50*b; float hu=hash12(float2(floor(g.x*.5),c.y)+h*17); float3 col=lerp(mdHue(hu*.55+.86+a*.05),float3(.80,.74,.66),.30+.55*frac(a*7.3))*(.30+.70*a);
    float3 w=float3(.16,.14,.12)*(.6+.8*f.y); if(f.y<top&&fx>.10&&fx<.92&&a>.10) w=col*(.65+.35*smoothstep(0,.3,fx)); w*=.45+.85*smoothstep(0,1,f.y); if(f.y<.07) w=float3(.62,.56,.48); if(f.x<.035) w=float3(.30,.26,.22); return u.y>2.35?float3(.46,.42,.37):w;
}
float3 roomWall(int kind,float2 u,float len,float H,float h,bool back)
{
    if(kind==2) return shelfWall(u,h); float3 w=kind==1?lerp(float3(.58,.50,.40),float3(.50,.52,.50),h):float3(.56,.56,.55); w*=.92+.08*step(.02,abs(frac(u.x/1.2)-.5)); w=lerp(w,w*.55,step(u.y,.10));
    float n=floor(u.x/1.5), f=frac(u.x/1.5), a=hash12(float2(n,h*77)); if(kind==1){ if(a<.45&&u.y>1.15&&u.y<1.95&&f>.22&&f<.78) w=(u.y<1.20||u.y>1.90||f<.25||f>.75)?float3(.10,.07,.05):lerp(mdHue(a*4+.1),float3(.6,.55,.45),.55)*(.4+.5*N2(u*.21+a*9).x); else if(a>.70&&u.y<1.9&&f>.08&&f<.92) w=shelfWall(u*float2(1,1.05)+a*31,a)*.8; }
    else { if(a<.40&&u.y>.95&&u.y<2.1&&f>.06&&f<.94) w=lerp(.80,float3(.25,.36,.52),step(.62,N2(u*float2(.35,.9)+a*7).x)*.8); else if(a>.62&&u.y<2.05){ w=shelfWall(u*float2(1.2,1)+a*13,a)*float3(.8,.85,.95); } }
    return w;
}
float person(float2 q,float x,float s){ q.x-=x; q.y/=s; float b=max(abs(q.x)-(q.y<.80?.095+.02*step(.02,abs(q.x)):q.y<1.42?.19-.05*abs(q.y-1.15):.19*saturate((1.50-q.y)*9)),q.y-1.5); float hd=length((q-float2(0,1.62))*float2(1.15,1))-.105; return min(b,hd); }
float3 interior(int kind,float3 p,float3 d,float3 room,float h,float h2,float3 lamp,float lod)
{
    float3 id=1/float3(abs(d.x)<1e-4?1e-4:d.x,abs(d.y)<1e-4?1e-4:d.y,d.z); float3 tt=float3(((d.x>0?room.x:0)-p.x)*id.x,((d.y>0?room.y:0)-p.y)*id.y,room.z*id.z); float tm=min(tt.x,min(tt.y,tt.z)); float3 q=p+d*tm, c; float H=room.y; float3 light;
    float glow=.42+.50*exp(-(H-q.y)*.55); light=lamp*glow*(1-.35*saturate(q.z/room.z-.3));
    if(tm==tt.y){ if(d.y>0){ float2 g=kind==1?(q.xz-room.xz*.5):float2(frac(q.x/1.5)-.5,frac(q.z/(kind==2?1.6:2.3))-.5); float on=kind==1?smoothstep(.30,.27,length(g)):kind==2?smoothstep(.10,.07,length(g*float2(1.5,1.6)*.62)):step(abs(g.x),.34)*step(abs(g.y),.13); return lamp*(.40+.10*exp(-length(g)*3)+on*4.2); } c=kind==1?float3(.24,.14,.075)*(.8+.4*step(.5,frac(q.x*3.1))):kind==2?float3(.34,.32,.29):float3(.15,.16,.18); c*=light*(.75+.5*exp(-abs(q.z-1.2))); }
    else if(tm==tt.z) c=roomWall(kind,float2(q.x,q.y),room.x,H,h,true)*light; else c=roomWall(kind,float2(q.z+17*step(d.x,0),q.y),room.z,H,h2,false)*light*.80;
    if(lod<.75) for(int k=0;k<2;k++)
    {   // furniture and people stand on two planes inside the room
        float z=room.z*(k?.28:.60); float t=z*id.z; if(t>tm||t<0) continue; float3 m=p+d*t; float a=frac(h*13.7+k*.37+.11), b=frac(h2*9.1+k*.53); float3 cl=lamp*(.35+.30*(k?1:.8));
        if(kind==0){ float x=frac(m.x/1.7+a)*1.7; if(m.y<.76&&m.y>.70&&x<1.5) c=float3(.42,.36,.28)*cl*1.6; else if(m.y<.70&&(x<.05||x>1.45&&x<1.5)) c=.10*cl; else if(m.y>.80&&m.y<1.16&&x>.45&&x<1.05){ float n=floor(m.x/1.7+a); c=(m.x>.0&&d.z>0&&hash11(n+a*9)>.4)?float3(.02,.02,.025):float3(.45,.65,.90)*(.35+.5*N2(m.xy*.9).x)*1.3; } }
        else if(kind==1){ float x=m.x-room.x*(.25+.4*a); if(k&&m.y<.42+.36*step(abs(abs(x)-.75),.12)&&abs(x)<.88) c=lerp(mdHue(b)*.35,.30,.5)*cl; else if(!k){ float l=length((m.xy-float2(room.x*(.15+.7*b),1.5))*float2(1,1.3)); if(l<.20) c=float3(1,.72,.42)*2.4; else if(abs(m.x-room.x*(.15+.7*b))<.012&&m.y<1.5) c=.05; c+=float3(1,.6,.3)*.22*exp(-l*2.6); } }
        else { float x=m.x-room.x*(.2+.6*b); if(k&&m.y<1.02&&abs(x)<.85) c=(m.y>.97?.75:.30+.12*step(.5,frac(x*3)))*cl*float3(1,.93,.85); else if(k&&m.y<1.25&&abs(x)<.55&&frac(m.x*3.3)<.7) c=mdHue(floor(m.x*3.3)*.17+a)*.55*cl; }
        float pr=kind==2?.85:kind==0?.55:.35; if(b<pr){ float s=.94+.12*a; float e=person(m.xy,room.x*frac(a*3.7+b*5.1)*.8+room.x*.1,s); if(e<0){ float3 co=lerp(mdHue(a*3+b),float3(.10,.11,.14),.72)*.75; c=(m.y>1.52*s?(m.y>1.66*s?float3(.05,.035,.03):float3(.46,.30,.22)):m.y<.82?float3(.05,.05,.07):co)*cl*(1+.8*smoothstep(-.03,0,e)); } }
    }
    return c;
}
void facade(MDIn i,inout MDOut o,bool lobby)
{
    float2 cs=float2(max(i.uv1.z,.5),max(i.uv1.y,1)), g=i.uv0.xy/cs, cell=floor(g), f=g-cell, fw=fwidth(g); float lod=max(smoothstep(.45,1.3,max(fw.x*.6,fw.y)),smoothstep(.16,.06,_Power)); int look=(int)(i.uv0.z+.5); float seed=i.uv0.w, y=i.uv0.y;
    float4 r=look==0?float4(.05,.95,.10,.95):look==1?float4(.20,.80,.22,.80):float4(-.5,1.5,.30,.90); if(lobby) r=float4(.02,.98,.04,.90); bool shop=y<cs.y&&!lobby; if(shop) r=float4(.03,.97,.05,.76);
    float2 a=smoothstep(r.xz-fw,r.xz+fw,f)*(1-smoothstep(r.yw-fw,r.yw+fw,f)); float win=a.x*a.y, cover=saturate(r.y-r.x)*saturate(r.w-r.z);
    float rn=shop?3:look==1?1:2; float2 rid=float2(floor(cell.x/rn),cell.y); float h=hash13(float3(rid,seed*97+3)), h2=hash13(float3(rid.yx,seed*51+9)), zone=hash13(float3(floor(rid/float2(4,3)),seed*33)); float litP=saturate(i.uv1.w*(.35+1.3*zone)); bool hero=dot(i.P.xz-float2(0,480),i.P.xz-float2(0,480))<2500; if(hero) litP=.42+.5*zone; if(shop) litP=.94; if(lobby) litP=1;
    float on=step(h,litP)*cityWave(i.P,h2)*_Power, onAvg=litP*cityWave(i.P,.5)*_Power, br=(.75+.95*frac(h2*5.3))*(shop?1.9:1); float3 rc=roomColor(shop?frac(h2*3.1)*.93:h2);
    float3 wall=i.color.rgb; float n=N3(i.P*.11).x*.6+N3(i.P*.63).y*.4, streak=N2(float2((i.P.x+i.P.z)*.21,i.P.y*.012)).x, fine=N3(i.P*2.7).z; wall*=.62+.40*n+.30*(streak-.5)+.20*fine; float hgt=0;
    if(look==1){ float2 bk=float2(i.uv0.x/.9+.5*frac(floor(y/.45)*.5)*2,y/.45), bf=abs(frac(bk)-.5); float jt=(1-smoothstep(0,.06,.5-max(bf.x,bf.y)))*(1-saturate(fwidth(bk.y)*2)); wall*=1-.30*jt; wall*=.88+.24*hash12(floor(bk)+seed*9); hgt-=jt*.012; }
    else { float2 bf=min(f,1-f)*cs; float jt=smoothstep(.028,.010,min(bf.x,bf.y))*(1-saturate(max(fw.x*cs.x,fw.y*cs.y)*9)); wall*=(1-.55*jt)*(.90+.20*hash12(cell+seed*31)); hgt-=jt*.015; }
    wall*=1-.35*smoothstep(r.z,r.z-.22,f.y)*smoothstep(.45,.75,N2(float2(i.uv0.x*.35+seed,cell.y*.37)).y)*step(f.y,r.z); // dirt washed down below the sills
    float3 T=normalize(cross(float3(0,1,0),i.N)); float3 d=float3(dot(-i.V,T),-i.V.y,max(-dot(-i.V,i.N),.05)); float dR=lobby?.10:shop?.38:look==1?.30:.17;
    float2 m=f*cs+d.xy/d.z*dR; float4 rm=r*cs.xxyy; float ox=max(rm.x-m.x,m.x-rm.y), oy=max(rm.z-m.y,m.y-rm.w); float rev=smoothstep(-.004,.004,max(ox,oy))*(1-lod); float glass=win*(1-rev);
    float e=min(min(m.x-rm.x,rm.y-m.x),min(m.y-rm.z,rm.w-m.y)), W=rm.y-rm.x; float cnt=max(1,round(W/1.5)); float mv=look==2&&!shop&&!lobby?min(frac(m.x/cs.x),1-frac(m.x/cs.x))*cs.x:(cnt>1||shop?(.5-abs(frac((m.x-rm.x)/W*cnt)-.5))*W/cnt:1); if(cnt>1) { float ed=min(m.x-rm.x,rm.y-m.x); mv=min(mv,ed); } float tr=look==1||shop?abs(m.y-lerp(rm.z,rm.w,shop?.80:.70)):1; float th=shop?.040:.030; float frame=saturate(max(smoothstep(th+.03,th,e),max(smoothstep(th,th*.6,mv),smoothstep(th,th*.6,tr))))*glass*(1-lod);
    float3 room=float3(cs.x*rn,cs.y*.93,shop?6.5:look==1?4.2:6); float3 p=float3((cell.x-rid.x*rn)*cs.x+m.x,clamp(m.y,.02,room.y-.02),0); p.x=clamp(p.x,.01,room.x-.01); int kind=shop||lobby?2:look==1?1:0; if(lobby) kind=0;
    float3 em=0; float bright=on*br; if(glass>.01&&lod<.98&&bright>.001)
    {
        float3 in3=interior(kind,p,d,room,h,h2,rc,lod); if(kind==1){ float cw=(.10+.30*frac(h*31.7))*W, cx=min(m.x-rm.x,rm.y-m.x); if(cx<cw){ float fo=.5+.5*sin(m.x*42+sin(m.y*2)); in3=lerp(float3(.70,.60,.46),mdHue(h2*3)*.6,.35)*rc*(.38+.30*fo); } }
        else if(kind==0&&!lobby&&frac(h*17.3)>.5){ float bl=rm.w-(rm.w-rm.z)*(.15+.75*frac(h2*23.1)); if(m.y>bl){ float s=frac(m.y/.075); in3=rc*(.30+.32*smoothstep(.15,.75,s))*(1-.75*smoothstep(.0,.16,.16-s)); } }
        em=in3*bright*1.05;
    }
    float3 far=rc*lerp(.42,.80,smoothstep(250,900,i.dist))*br; em=lerp(em*glass*(1-frame),far*lerp(on,onAvg,saturate(lod))*cover,lod); win=lerp(win,cover,lod); glass=lerp(glass*(1-frame),cover,lod);
    if(shop)
    {   // fascia above the shop window: a lit panel with made-up glyphs
        float2 s=float2(p.x,f.y*cs.y-cs.y*.80), z=float2(room.x,cs.y*.17); if(s.y>0&&s.y<z.y&&s.x>.15&&s.x<z.x-.15){ float u=hash13(float3(rid.x,seed*77,5)); float3 c=lerp(mdHue(u*3.3),float3(1,.85,.65),.35*frac(u*9)); float2 gs=float2(z.y*.78,z.y), gc=floor(s/gs), gf=s-gc*gs; float2 px=floor((gf-gs*float2(.12,.18))/(gs.x*.76/5)); bool in5=all(px>=0)&&px.x<5&&px.y<6; float mid=step(abs(s.x-z.x*.5),z.x*(.18+.22*frac(u*5))); float gl=in5?step(.46,hash13(float3(px+gc.x*11,u*91)))*mid:0; bool lit=frac(u*13)<.6; float3 q=lit?lerp(c*.75,float3(1.6,1.5,1.4),gl):lerp(float3(.012,.013,.016),c*2.2,gl); em+=q*(1-lod*.4)*_Power*cityWave(i.P,.2)*.62; wall*=.3; }
    }
    float fr=.04+.96*pow(1-saturate(dot(i.V,i.N)),5); o.albedo=lerp(wall,float3(.010,.012,.015),glass); o.smoothness=lerp(look==1?.24:.48,.95,glass); o.metallic=lerp(look==1?0:.25,0,glass); o.ao=1; float3 Nn=i.N;
    if(rev>0&&win>0){ float dp=saturate(max(ox,oy)/dR); float3 rn3=ox>oy?T*(m.x<rm.x?1:-1):float3(0,m.y<rm.z?1:-1,0); Nn=normalize(lerp(i.N,rn3,rev*win*.9)); o.albedo=lerp(o.albedo,wall*(oy>ox&&m.y<rm.z?1.15:.65),rev*win); o.ao=lerp(1,.55+.45*dp,rev*win); em+=wall*rc*bright*.55*(1-dp*.6)*rev*win; }
    if(frame>0){ o.albedo=lerp(o.albedo,look==1?float3(.16,.15,.14):float3(.045,.047,.05),frame); o.metallic=lerp(o.metallic,.6,frame); o.smoothness=lerp(o.smoothness,.5,frame); em+=rc*bright*.035*frame; }
    o.normal=lod<.5?normalize(MDBump(i.P,Nn,(1-win)*(hgt+fine*.004),.8*(1-lod*2))):Nn; o.ao*=lerp(1,smoothstep(-.02,.22,min(1-f.y,1)+.12),(1-win)*(1-lod)*.5);
    // light from the street, from the crown and from the podium
    float solid=1-glass; float H=i.color.a*400, u7=hash11(seed*71+2); float3 wash=lerp(lerp(float3(1,.72,.44),float3(.62,.80,1),step(.5,frac(u7*7))),mdHue(u7*4),step(.82,frac(u7*13))); float crown=step(u7,.55)*step(38,H)*exp(-max(H-y,0)/6.5)*2.6+step(.62,frac(u7*3.7))*step(38,H)*exp(-max(y-cs.y*2,0)/5)*step(cs.y*2,y)*1.7;
    float3 street=float3(1.0,.64,.38)*(.070*exp(-max(i.P.y,0)/9)+.012*exp(-max(i.P.y,0)/45))*_Power, R=reflect(-i.V,i.N); float2 rq=float2(dot(R,T),R.y)*9+seed*40; float rg=step(.80,hash12(floor(rq*float2(1,1.6))))*step(max(abs(frac(rq.x)-.5),abs(frac(rq.y*1.6)-.5)),.32);
    if(hero&&!lobby){ float bandY=frac(y/46); em+=float3(.42,.78,1)*(smoothstep(.030,.012,abs(bandY-.5))*1.5+exp(-abs(bandY-.5)*46*.35)*.10+exp(-max(H-y,0)/16)*.9*glass)*(.7+.3*sin(_DT*1.3-y*.05))*_Power*cityWave(i.P,.4); } o.emissive=em+(cityEnv(R)*1.5+float3(1,.74,.46)*.22*rg*_Power*step(.02,R.y+.3))*fr*glass+(street*14+cityEnv(Nn)*float3(.55,.66,.84)*1.7+wash*crown*.55*cityWave(i.P,.6)*_Power)*wall*solid*o.ao;
}
// Box-projected mirror of the street front: shop band, windows and signs, evaluated analytically where the reflected ray meets the facade plane.
float3 streetMirror(MDIn i,float3 R,float2 u,float X,float bl)
{
    float3 dx=ddx(i.P),dy=ddy(i.P); float3 N=float3(0,1,0); float3 A=cross(dy,N)*ddx(u.x)+cross(N,dx)*ddy(u.x), S=cross(dy,N)*ddx(u.y)+cross(N,dx)*ddy(u.y); float sg=dot(dx,cross(dy,N))<0?-1:1; A=normalize(A*sg+1e-9); S=normalize(S*sg+1e-9);
    float ra=dot(R,A), rs=dot(R,S), ry=max(R.y,.003); float d=((ra>0?X:-X)-u.x)/(abs(ra)<.004?(ra>0?.004:-.004):ra); float h=ry*d, s=u.y+rs*d+(ra>0?371:0); float lod=max(saturate(fwidth(s)*.22),bl), lh=max(saturate(fwidth(h)*.25),bl);
    float c1=floor(s/3.3), h1=hash11(c1+.5); float st=N2(float2(s*.043,h*.021)).x; float3 shop=lerp(roomColor(frac(h1*3.1)*.93),float3(1,.82,.60),.45+.55*lod)*lerp(.35+.9*h1,.55+.7*st,lod)*smoothstep(.0,.5,h)*smoothstep(4.0,2.7,h)*lerp(smoothstep(.02,.10,abs(frac(s/3.3)-.0)),.9,lod); { float u2=floor(s/8.4), hu=hash11(u2+9.1); shop+=lerp(mdHue(hu*3.3),1,.25)*smoothstep(2.9,3.2,h)*smoothstep(4.0,3.6,h)*step(hu,.7)*1.1*lerp(1,.6,lod); }
    float2 w=floor(float2(s/2.7,h/3.7)); float hw=hash12(w+17); float3 win=roomColor(frac(hw*7.3))*lerp(step(.62,hw)*smoothstep(.5,.40,abs(frac(s/2.7)-.5))*smoothstep(.45,.30,abs(frac(h/3.7)-.5)),.20,max(lod,lh))*step(5,h)*.62;
    float k=floor(s/23), hk=hash11(k+3.7); float sign=smoothstep(.07+.07*bl,.04*(1-bl),abs(frac(s/23)-.3-.4*hk))*smoothstep(5,6,h)*smoothstep(17,14,h)*step(.35,hk); float3 neon=lerp(mdHue(hk*5.3),1,.12)*sign*1.9;
    shop*=lerp(1,.42,saturate(bl*1.2))*lerp(.6,1.1,N2(float2(s*.11,h*.2)).y); return (shop+win+neon)*exp(-d*.012)*_Power*cityWave(i.P,.4);
}
float dash(float x,float p,float d,float w){ return smoothstep(-w,w,d*.5-abs(frac(x/p)-.5)*p); }
float stripe(float x,float c,float hw,float w){ return smoothstep(hw+w,hw-w,abs(x-c)); }
float wetness(MDIn i,float porous,float3 base,inout MDOut o)
{
    float2 p=i.P.xz; float n=N2G(p*.021).x*.6+N2G(p*.083+.3).y*.4; float puddle=smoothstep(.50,.60,n)*_Wet; float fine=N2G(p*.9).z; float w=_Wet*(.75+.25*n);
    o.albedo=base*lerp(1,.50,w*porous); o.smoothness=lerp(.26+.18*fine,lerp(.72,.965,puddle),w); float2 gr=0;
    #define RING(S,O) { float2 c=floor(p*S+O); float2 h=hash22(c); float tm=frac(_DT*1.1+h.x*7); float2 q=frac(p*S+O)-.3-.4*h; float r=length(q); float k=sin((r-tm*.42)*62)*smoothstep(.10,.0,abs(r-tm*.42))*(1-tm); gr+=q/(r+.001)*k; }
    float near=saturate(1-i.dist/38); if(near>0&&_RainAmount>.01){ RING(1.7,0) RING(2.3,.37) RING(3.1,.71) gr*=_RainAmount*near*.055*(.35+.65*puddle); } float2 mic=(N2G(p*1.7).xy-.5)*lerp(.10,.020,puddle)*saturate(1-i.dist/70);
    o.normal=normalize(o.normal+float3(gr.x+mic.x,0,gr.y+mic.y)); float3 R=reflect(-i.V,o.normal); float f=.02+.98*pow(1-saturate(dot(i.V,o.normal)),5); o.emissive+=cityEnv(R)*f*w*.9; o.ao=1; return puddle;
}
void MDSurface(MDIn i,inout MDOut o)
{
    float part=i.uv1.x; int st=cityStage(); if(st<3){ cityGenSurface(i,st,o); return; } if(part<1.5){ facade(i,o,false); return; } if(part>9.5&&part<10.5){ facade(i,o,true); return; }
    float3 P=i.P; float fine=N3(P*.9).x; float mott=N3(P*.13).y; float3 lampC=float3(1.0,.66,.36);
    if(part<2.5){ float3 c=i.color.rgb*.55*(.6+.7*mott); float2 g=abs(frac(P.xz/2.4)-.5); c*=1-.25*(1-smoothstep(0,.03,.5-max(g.x,g.y)))*saturate(1-fwidth(P.x)*.6); wetness(i,.7,c,o); o.emissive+=c*cityEnv(float3(0,1,0))*2.6; { float2 rl=P.xz/9; float rh=hash12(floor(rl)); float2 rf=frac(rl)-.5; o.emissive+=float3(1,.72,.45)*step(.90,rh)*(exp(-dot(rf,rf)*60)*1.6+exp(-dot(rf,rf)*9)*.10)*_Power*cityWave(P,.5); } return; }
    if(part<4.5||part>14.5)
    {
        float2 u=i.uv0.xy; bool deck=part>14.5; float half=i.uv1.y; float fw=max(fwidth(u.x),fwidth(u.y))+.004; float3 c=float3(.060,.060,.064)*(.75+.5*fine)*(.8+.4*mott); float crack=smoothstep(.012,.0,abs(N2G(P.xz*.035).x-.5))*.4; c*=1-crack; float paint=0; float3 pc=float3(.62,.62,.58);
        if(part<3.5||deck){ float len=deck?1e6:i.uv1.z, lanes=deck?2:i.uv1.w, lw=half/lanes; float x=abs(u.x), s=u.y; float ends=deck?1:step(5.5,s)*step(5.5,len-s); paint+=stripe(x,half-.35,.07,fw)*ends; if(deck) paint+=stripe(x,.25,.07,fw); else paint+=stripe(x,.17,.06,fw)*ends; [loop] for(int k=1;k<(int)lanes;k++) paint+=stripe(x,lw*k,.06,fw)*dash(s,9,3.6,fw)*ends; if(!deck){ float cw=step(1.1,min(s,len-s))*step(min(s,len-s),4.1); paint+=cw*smoothstep(-fw,fw,.25-abs(frac(u.x/1.05)-.5))*step(x,half-.4); paint+=stripe(min(s,len-s),4.9,.18,fw)*step(x,half-.4)*step(0,(s<len*.5?1:-1)*u.x*-1); } }
        paint=saturate(paint)*(.55+.45*smoothstep(.35,.6,fine))*(1-saturate(fw*1.2)); c=lerp(c,pc*.55,paint); float pud=wetness(i,1,c,o); if(paint>.5) o.smoothness*=.92; { float3 rr=reflect(-i.V,o.normal); float fz=.02+.98*pow(1-saturate(dot(i.V,o.normal)),5); if(part<3.5) o.emissive+=streetMirror(i,rr,u,half+5,lerp(1,.12,pud))*fz*_Wet*lerp(.16,.80,pud)*lerp(.55,1,smoothstep(.35,.62,N2G(P.xz*.047).y)); }
        // unlit distance fill: pools below the street lamps beyond the realtime light range
        float far=smoothstep(70,115,i.dist); float len=max(i.uv1.z,1); if(part<3.5){ float s=frac(u.y/len*3)-.5; float pool=exp(-s*s*9)*.75+.25; o.emissive+=c*lampC*pool*far*_Power*cityWave(P,.2)*3.2; o.emissive+=lampC*pool*far*_Power*cityWave(P,.2)*lerp(.020,.17,smoothstep(150,700,i.dist)); } else o.emissive+=(c*2+.014)*lampC*far*_Power*cityWave(P,.2); return;
    }
    if(part<5.5)
    { // plaza paving: concentric rings with inlaid light lines
        float2 q=P.xz-float2(0,480); float r=length(q), a=atan2(q.x,q.y); float ring=floor(r/3.2); float seg=floor(8+ring*4); float2 t=float2(frac(r/3.2),frac((a/MD_TAU+ring*.137)*seg)); float w=fwidth(r)/3.2+.002; float joint=1-smoothstep(.012,.012+w*2,min(t.x,1-t.x)); float arc=min(t.y,1-t.y)*MD_TAU*r/seg/3.2; joint=max(joint,1-smoothstep(.010,.010+w*2,arc)); float tone=hash12(float2(ring,floor((a/MD_TAU+ring*.137)*seg))+3); float3 c=lerp(float3(.070,.070,.074),float3(.135,.130,.125),tone)*(.8+.4*fine); c*=1-.65*joint; wetness(i,.9,c,o); float ln=smoothstep(.10+w*3,.10,abs(r-40.))+smoothstep(.07+w*3,.07,abs(r-62.)); float ray=step(26,r)*step(r,40)*smoothstep(.09,.03,abs(frac(a/MD_TAU*12+.5)-.5)*MD_TAU*r/12); o.emissive+=(ln*1.6+ray*.9)*float3(.45,.80,1.0)*_Power*(.75+.25*sin(_DT*MD_TAU*1.6-r*.3))*saturate(1.2-i.dist/260); return;
    }
    if(part<7.5){ float2 g=abs(frac(P.xz/float2(1.2,.6))-.5); float jw=1-smoothstep(.0,.025,.5-max(g.x,g.y)); float3 c=float3(.095,.093,.09)*(.7+.6*fine)*(.75+.4*mott); if(part<6.5) c=float3(.14,.14,.14)*(.7+.5*fine); else c*=1-.4*jw*saturate(1-fwidth(P.x)*3); wetness(i,.85,c,o); o.smoothness=min(o.smoothness,lerp(.55,.95,smoothstep(.5,.6,N2G(P.xz*.021).x))); float far=smoothstep(70,115,i.dist); o.emissive+=c*(lampC*far*1.3+float3(1,.80,.58)*lerp(.45,.10,smoothstep(120,420,i.dist)))*_Power*cityWave(P,.2); return; }
    if(part<8.5){ float3 c=i.color.rgb*(.65+.6*mott)*(.8+.4*fine); if(i.uv1.y>.5) c=float3(.20,.21,.22); o.albedo=c; o.metallic=i.uv1.y>.5?.7:.15; o.smoothness=.42+.2*_Wet; o.emissive=c*cityEnv(i.N)*1.0+c*float3(1,.6,.32)*.35*exp(-max(P.y,0)/9)*_Power*.6; return; }
    if(part<9.5){ o.albedo=float3(.09,.095,.10)*(.7+.6*fine); o.metallic=.6; o.smoothness=.45; o.emissive=o.albedo*cityEnv(i.N)*1.2; return; }
    if(part<11.5){ float k=i.uv1.y; float3 c=lampC*5; if(k>.5&&k<1.5) c=float3(1,.06,.03)*7*(.25+.75*smoothstep(-.2,.6,sin(_DT*2.4))); else if(k>1.5&&k<2.5) c=float3(.45,.8,1)*3.4; else if(k>2.5&&k<3.5) c=float3(.08,1,.42)*4; else if(k>3.5) c=float3(.30,.68,1.0)*1.5; o.albedo=0; o.emissive=c*_Power*cityWave(P,.1); return; }
    float2 u=i.uv0.xy; float h=i.uv1.y, kind=i.uv1.z; float3 c1=mdHue(h*.55+.50), c2=mdHue(h*.55+.95); float on=_Power*cityWave(P,.3); o.albedo=.02; o.smoothness=.75; 
    if(part<12.5){ float2 g=float2(frac(u.x/1.7*1.0),u.y/1.5); float2 c=floor(g*float2(1,1)); float2 q=(g-c)-.5; q.x=(u.x/1.7-.5)*1.15; float hh=hash12(c+h*91); float a=hh<.34?abs(length(q)-.27):hh<.67?abs(max(abs(q.x),abs(q.y))-.27):abs(max(abs(q.x)*.87+q.y*.5,-q.y)-.17); float w=fwidth(g.y)*1.2; float gl=smoothstep(.045+w,.035,a)+.22*exp(-a*13); float bd=smoothstep(.50,.47,abs(u.x/1.7-.5))*0+smoothstep(.07,.03,min(u.x,1.7-u.x)); o.emissive=(lerp(c1,c2,step(.5,kind*.25+hh*.3))*gl*2.6+c2*bd*1.6)*on*step(.6,i.uv0.y>-1?1:0); return; }
    if(part<13.5){ float2 g=u*3.2; float2 c=floor(g), q=frac(g)-.5; float2 s=c/3.2; float v; if(kind<1) v=pow(saturate(N2(s*.045+float2(_DT*.03,_DT*.05)).x*1.8-.5),2); else if(kind<2) v=pow(.5+.5*sin(length(s-float2(6,5))*1.6-_DT*3),4); else if(kind<3) v=step(.55,N2(float2(s.x*.05,floor(s.y*.8)*.13+floor(_DT*1.6)*.37)).x)*.8; else v=pow(.5+.5*sin(s.x*.9+sin(s.y*.7+_DT*1.3)*2),6); float px=lerp(smoothstep(.45,.30,max(abs(q.x),abs(q.y))),.45,saturate(fwidth(g.x)*1.2)); o.emissive=lerp(c1,c2,saturate(s.y/12))*(v*2.3+.05)*px*on*1.6; return; }
    o.albedo=lerp(c1,.2,.5)*.25; o.emissive=lerp(c1,1,.55)*.30*on*(i.N.y<-.5?4:.3);
}
