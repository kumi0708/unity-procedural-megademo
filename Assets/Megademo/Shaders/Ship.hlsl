struct ShipData { float4 a; float4 b; }; // a: formation offset xyz, scale   b: seeds
StructuredBuffer<ShipData> _Ships; float _ShipZ,_ShipZP,_ShipFade; float3 _KeyDir;
// Formation flight is closed form: slot + slow weaving, bank follows lateral acceleration.
float3 shipPos(ShipData s,float t,float z){ float k=s.b.x*MD_TAU; float3 p=s.a.xyz; p.x+=sin(t*.33+k)*4*(.4+s.b.y); p.y+=cos(t*.27+k*1.7)*2.6*(.4+s.b.z); p.z+=z+sin(t*.21+k*.7)*7+(s.b.w-.35)*(t-145)*5.5; return p; }
void MDVertex(inout MDVert v,float t)
{
    v.color=float4(v.positionOS,1); ShipData s=_Ships[MDInstance()]; float z=t==_DT?_ShipZ:_ShipZP; float3 p=shipPos(s,t,z), d=shipPos(s,t+.2,z)-shipPos(s,t-.2,z); float bank=-clamp(d.x*1.4,-.55,.55)+.05*sin(t+s.b.x*9), yaw=clamp(d.x*.45,-.3,.3), pit=-clamp(d.y*.5,-.3,.3);
    float3 q=v.positionOS*s.a.w, n=v.normalOS; q.xy=mul(mdR(bank),q.xy); n.xy=mul(mdR(bank),n.xy); q.yz=mul(mdR(pit),q.yz); n.yz=mul(mdR(pit),n.yz); q.xz=mul(mdR(-yaw),q.xz); n.xz=mul(mdR(-yaw),n.xz); v.uv1=float4(v.uv1.x,v.uv1.y,s.b.x,s.a.w); v.positionOS=p+q; v.normalOS=n; v.tangentOS=float4(1,0,0,1);
}
float3 spaceEnv(float3 d){ float3 c=lerp(float3(.014,.012,.030),float3(.030,.055,.085),saturate(d.y*.5+.5)); c+=float3(.50,.20,.30)*pow(saturate(dot(d,normalize(float3(-.75,.15,.55)))),3)*.5; c+=float3(.10,.42,.60)*pow(saturate(dot(d,normalize(float3(.85,.25,.2)))),4)*.55; return c; }
void MDSurface(MDIn i,inout MDOut o)
{
    if(_MDGen<.25){ // cross-sections of the loft
        float z=i.color.z*2.2, w=fwidth(z); o.clip=abs(frac(z)-.5)<max(.07,w*.6)?1:0; o.albedo=0; o.emissive=float3(.35,.95,1)*1.6*_ShipFade; return; }
    float part=i.uv1.x, sd=i.uv1.z; float2 u=i.uv0.zw; float3 R=reflect(-i.V,o.normal); float fr=.04+.96*pow(1-saturate(dot(i.V,o.normal)),5); float lod=saturate(1.4-fwidth(u.x)*1.6);
    if(part<1.5)
    { // hull: three nested panel scales, hatches, light rows
        float2 a=u/float2(3.2,1.7); a.x+=.37*floor(a.y); float2 c1=floor(a), f1=abs(frac(a)-.5); float h1=hash12(c1+sd*31); float2 b=a*float2(3,2)+(h1>.5?.0:.5); float2 c2=floor(b), f2=abs(frac(b)-.5); float h2=hash12(c2+7); float w1=fwidth(a.x)+fwidth(a.y), w2=fwidth(b.x)+fwidth(b.y); float l1=smoothstep(.030+w1,.012,.5-max(f1.x,f1.y)), l2=smoothstep(.045+w2,.015,.5-max(f2.x,f2.y))*step(.35,h1);
        float3 base=lerp(float3(.17,.18,.20),float3(.34,.35,.37),h1*.6+h2*.4*lod); base=lerp(base,float3(.40,.17,.075),step(.93,h1)*.8); o.albedo=base*(1-.65*l1*lod)*(1-.45*l2*lod)*(.85+.3*N2(u*.05).x); o.metallic=.62; o.smoothness=lerp(.42,.68,h2); o.normal=normalize(MDBump(i.P,o.normal,-(l1*.05+l2*.02)*lod+h2*.02*lod,.8));
        float row=step(.82,hash12(float2(floor(a.y*2),sd*17)))*step(.45,hash12(floor(u*float2(1.6,2.2))))*smoothstep(.30,.18,max(abs(frac(u.x*1.6)-.5),abs(frac(u.y*2.2)-.5))); o.emissive=lerp(float3(1,.74,.42),float3(.55,.85,1),step(.5,hash12(c1)))*row*2.0*lod+lerp(0,float3(1,.7,.4)*.05,1-lod);
    }
    else if(part<2.5){ float r=i.uv0.x; float3 hot=lerp(float3(.25,.62,1.0),float3(1,1,1),smoothstep(.55,.0,r)); o.albedo=0; o.emissive=hot*(1.4+7*exp(-r*r*5))*(.9+.1*sin(_DT*31+sd*50)); }
    else if(part<3.5){ o.albedo=float3(.05,.055,.065); o.metallic=.8; o.smoothness=.55; float s=step(.6,frac(u.x*.8)); o.albedo*=.7+.6*s; }
    else { o.albedo=0; o.emissive=float3(.35,.80,1)*3.2; }
    o.emissive+=spaceEnv(R)*lerp(fr,1,o.metallic)*o.albedo*2.4*(part<4?1:0)+spaceEnv(R)*fr*.6; o.emissive*=_ShipFade; o.albedo*=_ShipFade;
}
