#include "WhaleSwim.hlsl"
#include "Underwater.hlsl"
float _WhaleGlow;
void MDVertex(inout AttributesMesh v,float t)
{
    float3 P,N,T; whaleFrame(v.positionOS,v.normalOS,v.uv1.x,t,P,N,T); v.positionOS=P; v.normalOS=N; v.tangentOS=float4(T,1);
}
float skinCells(float3 p){ return N3(p).y; }
void MDSurface(MDIn i,inout MDOut o)
{
    float part=round(i.uv1.x), s=i.uv0.x; float3 R=i.uv1.yzw; float th=i.uv0.y*MD_TAU; float fw=saturate(1.6-i.dist*.03);
    float4 n1=N3(R*.055+.13), n2=N3(R*.21), n3=N3(R*.83); float4 n4=N3(R*3.1);
    float3 dark=lerp(float3(.017,.023,.031),float3(.052,.066,.080),smoothstep(.30,.72,n2.x+.25*(n3.x-.5)));
    dark*=.75+.5*n3.x; float3 pale=lerp(float3(.40,.44,.44),float3(.60,.62,.60),n3.x); pale*=.80+.35*n2.y;
    float white=0, h=0, smooth0=.50;
    // scratches and rake marks: thin iso-lines of stretched noise
    float scr=N3(float3(R.x*.35,R.y*1.1,R.z*1.1)+7.3).x; scr=smoothstep(.018,.0,abs(scr-.52))*smoothstep(.52,.68,n1.y); 
    float bark=0;
    if(part<.5)
    {
        float c=cos(th), sn=sin(th); float side=c>=0?asin(clamp(sn,-1,1)):asin(clamp(sn,-1,1)); float phi=side+PI/2;
        float B=max(.1,1.45*sin(saturate(s*1.15+.12)*PI)); float yy=R.y/B;
        float edge=yy+.62+(n1.x-.5)*1.7+(n2.x-.5)*.65; white=1-smoothstep(-.10,.16,edge); white*=smoothstep(.78,.55,s);
        float reach=lerp(1.38,.55,smoothstep(.18,.54,s)); float mask=mdWindow(.012,.05,.40,.55,s)*(1-smoothstep(reach-.22,reach,phi));
        float pl=pow(abs(cos(phi*31)),5); h+=-pl*mask*.030*fw; o.ao*=1-.60*pl*mask; white*=1-.35*pl*mask; dark*=1-.35*pl*mask;
        // mouth line, blowholes, eye socket
        float m=lerp(.30,.20,smoothstep(0,.08,s))-.50*smoothstep(.10,.19,s); float mw=mdWindow(.004,.02,.185,.215,s); float ml=exp(-pow((side-m-.015)/.022,2))*mw; dark*=1-.85*ml; white*=1-ml; o.ao*=1-.7*ml;
        float2 bh=float2((s-.176)*14,abs(R.z)-.075); float slit=smoothstep(.035,.012,abs(bh.y-bh.x*.12))*smoothstep(.20,.12,abs(bh.x))*step(0,sn); dark*=1-.9*slit; h-=slit*.05;
        float2 ey=float2((s-.203)*14,R.y-(.12*sin(.609)+.02)); float el=length(ey*float2(1,1.25)); h-=.02*exp(-pow((el-.17)/.025,2)); dark*=lerp(.45,1,smoothstep(.09,.2,el));
        // barnacle clusters on chin, jaw and rostrum
        bark=smoothstep(.60,.80,n2.z+.55*smoothstep(.14,.02,s)-.16)*smoothstep(.55,.72,n4.y);
    }
    else if(part<1.5){ float under=smoothstep(.15,-.35,o.normal.y*0+dot(i.N,mul((float3x3)_WhaleM,float3(0,1,0)))); float ed=min(i.uv0.w,1-i.uv0.w)*2; white=under*smoothstep(.10,.32,ed+(n2.x-.5)*.7)*smoothstep(.98,.80,i.uv0.z+(n3.x-.5)*.25); h+=.010*sin(i.uv0.z*60+n2.x*9)*fw*.3; bark=smoothstep(.75,.95,i.uv0.w)*smoothstep(.62,.72,n4.y)*.6; }
    else if(part<3.5){ float under=smoothstep(.25,-.25,dot(i.N,mul((float3x3)_WhaleM,float3(0,1,0)))); float top=smoothstep(.50,.75,n1.x*.5+n2.x*.6+.25*i.uv0.z-.05); white=saturate(max(under*.96,top*.85)*smoothstep(.02,.16,i.uv0.z)); white*=.75+.25*smoothstep(.35,.6,n3.x); bark=smoothstep(.12,.02,i.uv0.w)*smoothstep(.52,.68,n4.y); smooth0=.46; }
    else if(part>4.5){ o.albedo=float3(.008,.008,.010); o.smoothness=.93; o.normal=i.N; float3 R2=reflect(-i.V,i.N); o.emissive=waterColor(R2)*.35+pow(saturate(dot(R2,_WaterSun)),60)*2.0; return; }
    float3 al=lerp(dark,pale,saturate(white)); al=lerp(al,float3(.26,.28,.28),scr*.45*(1-white*.7)); al=lerp(al,float3(.36,.34,.28)*(.7+.6*n4.x),bark*.85);
    // skin relief: pores, folds, barnacles
    h+=(n3.x-.5)*.030*fw+(n4.x-.5)*.008*fw+bark*.022*fw-scr*.004*fw;
    o.normal=normalize(lerp(i.N,MDBump(i.P,i.N,h,1.0),fw));
    o.albedo=al; o.smoothness=smooth0+.10*(n3.x-.5)-.25*bark; o.ao*=saturate(.62+.8*n3.x);
    float fr=pow(1-saturate(dot(o.normal,i.V)),3.2);
    float3 up=waterColor(normalize(reflect(-i.V,o.normal)));
    o.emissive=up*fr*.42+al*waterColor(o.normal)*1.5;           // in-scattered radiance from every direction
    // light running along the body at the end of the chapter
    if(_WhaleGlow>0)
    {
        float d=-R.x; float wave=pow(.5+.5*sin(d*.75-_DT*2.6),12); float lines=pow(.5+.5*sin(d*2.4+sin(R.z*2+R.y*3)*1.3),22); float vein=smoothstep(.03,.0,abs(n2.x-.5))+.6*smoothstep(.02,.0,abs(n3.x-.5));
        o.emissive+=_WhaleGlow*(lerp(float3(.03,.55,.95),float3(1.0,.62,.22),smoothstep(.45,.9,wave*n1.y*1.6))*(vein*(.10+1.9*wave)+lines*.35*wave));
    }
}
