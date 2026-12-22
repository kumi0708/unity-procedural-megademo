Shader "Hidden/Megademo/Beyond"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11
    #pragma vertex Vert
    #include "MDFullscreen.hlsl"
    #include "Space.hlsl"
    #include "Fractal.hlsl"
    float _Steps,_FracFade,_NebFade,_Gather; float3 _LightP,_GatherP;
    float3 nebula(float3 d)
    {
        float3 q=d*.42+float3(_DT*.0016,.3,0); float3 w=N3L(q*.7,1).xyz-.5; q+=w*.34; float a=N3L(q,0).x, b=N3L(q*2.1+.4,0).y, c=N3L(q*4.6+.2,0).z; float f=saturate(a*.62+b*.30+c*.14-.36)*2.2; float g=saturate(N3L(q*.8+.6,0).z*1.0-.32)*2; float3 col=lerp(float3(.030,.075,.20),float3(.34,.070,.13),smoothstep(.25,.75,a+w.y))*f*f*1.5; col+=float3(.04,.26,.34)*g*g*b*1.2; float dust=smoothstep(.45,.70,b*.55+c*.45); col*=1-.7*dust; col+=float3(1.0,.52,.26)*pow(f*(1-dust),4)*.30; return col*1.7+starField(d)*(.45+.4*(1-saturate(f)))*.65;
    }
    float4 FragBack(Varyings i):SV_Target { float2 uv=FxUV(i); float raw=FxRawDepth(uv); if(!FxIsSky(raw)) discard; float3 rd=FxRay(uv); return float4(nebula(rd)*_NebFade,1); }
    float3 nrm(float3 p,float e){ float3 t; float2 k=float2(1,-1); return normalize(k.xyy*fractalMap(p+k.xyy*e,e,t)+k.yyx*fractalMap(p+k.yyx*e,e,t)+k.yxy*fractalMap(p+k.yxy*e,e,t)+k.xxx*fractalMap(p+k.xxx*e,e,t)); }
    // rgb radiance, a = distance (0 = miss)
    float4 FragSdf(Varyings i):SV_Target
    {
        float2 uv=FxUV(i); float3 rd=FxRay(uv), ro=_WorldSpaceCameraPos; if(_FracFade<=0) return 0; float t=.05+.25*mdIGN(i.positionCS.xy), px=.9/_FxSize.y; float3 tr; bool hit=false; float glow=0; int n=0; const float far=170; float d=0;
        [loop] for(;n<(int)_Steps;n++){ float3 p=ro+rd*t; d=fractalMap(p,px*t*1.5,tr); glow+=exp(-tr.x*9)*min(d,1.)*exp(-t*.03); if(d<px*t){ hit=true; break; } t+=d; if(t>far) break; } if(!hit&&t<far&&d<px*t*8) hit=true;
        if(_MDGen<.75){ // generation view: how many times the distance field was evaluated, with depth contours
            float q=n/_Steps; float3 heat=saturate(float3(1.6*q,1.5*q*(1.4-q),.35+.5*q-1.1*q*q)); float c=smoothstep(.10,.0,abs(frac(t*.25)-.5)-.0)*exp(-t*.02); return float4(heat*.75*(hit?1:.5)+c*float3(.3,.8,1)*.5,hit?t:-1); }
        float3 fogc=float3(.030,.055,.095)+float3(1.0,.52,.24)*.35*pow(saturate(dot(rd,normalize(_LightP-ro))),7); float3 L=0; float3 gl=lerp(float3(.20,.60,1.0),float3(1.0,.46,.18),.5+.5*sin(t*.045+_FracT*.4))*min(glow*.010,.10)*_FracFade;
        if(hit)
        {
            float3 p=ro+rd*t; float3 nn=nrm(p,max(px*t,.0015)); float3 tq; fractalMap(p,px*t,tq); float3 l=_LightP-p; float ld=length(l); l/=ld; float ao=0, sc=1; for(int k=1;k<=5;k++){ float h=.07*k*k; float3 x; ao+=(h-fractalMap(p+nn*h,x)/.86)*sc; sc*=.62; } ao=saturate(1-ao*.85);
            float sh=1; float st=.06; for(int j=0;j<14;j++){ float3 x; float h=fractalMap(p+nn*.02+l*st,x); sh=min(sh,10*h/st); st+=clamp(h,.06,1.6); if(sh<.02||st>ld) break; } sh=saturate(sh);
            float hue=saturate(tq.y*.32); float3 al=lerp(float3(.055,.075,.11),lerp(float3(.52,.30,.13),float3(.62,.60,.56),frac(tq.z*.37+.2)),smoothstep(.15,.8,hue)); float metal=.75; float3 H=normalize(l-rd); float nl=saturate(dot(nn,l)); float at=60/(6+ld*ld*.055); float sp=pow(saturate(dot(nn,H)),70)*3.2+pow(saturate(dot(nn,H)),12)*.35; float3 key=float3(1.0,.72,.44)*at*sh; L=al*key*nl*.35+al*key*sp*.55*nl;
            float3 rim=float3(.16,.45,.80); float bk=saturate(dot(nn,normalize(float3(.4,.7,-.6)))); L+=al*(rim*.55*bk+float3(.10,.13,.20))*ao*1.5; float3 R=reflect(rd,nn); L+=lerp(.04,al,metal)*(rim*pow(saturate(R.y*.5+.5),3)*.8+float3(1,.55,.28)*pow(saturate(dot(R,l)),6)*at*.12)*ao; float ew=max(.045,px*t*.9); float edge=saturate(1.2-tq.x/ew)*saturate(.045/ew+.15); float run=pow(.5+.5*sin(p.z*.22-_DT*6.0),6); L+=lerp(float3(.22,.66,1.0),float3(1.0,.50,.20),frac(tq.z*.5+floor(p.z/CELL_Z+.5)*.38))*edge*(.9+5.5*run);
            float f=exp(-t*.0145); L=L*f+fogc*(1-f); L+=gl; return float4(L,t);
        }
        return float4(fogc+gl,-1);
    }
    struct FO { float4 c:SV_Target; float d:SV_Depth; };
    FO FragComp(Varyings i)
    {
        FO o; float2 uv=FxUV(i); // depth-aware: take the nearest valid distance around the low-res sample
        float4 s=FxSample(uv); float2 k=_FxTexScale.zw; float t=1e9; for(int x=-1;x<=1;x+=2) for(int y=-1;y<=1;y+=2){ float a=FxSample(uv+float2(x,y)*.5*k/_FxTexScale.xy).a; if(a>0) t=min(t,a); } float3 rd=FxRay(uv); float raw=t<1e8?FxRawFromPosition(rd*t):UNITY_RAW_FAR_CLIP_VALUE; o.d=raw; o.c=float4(s.rgb,_FracFade); return o;
    }
    float4 FragGather(Varyings i):SV_Target { float2 uv=FxUV(i); float3 rd=FxRay(uv); float3 v=normalize(_GatherP-_WorldSpaceCameraPos); float c=saturate(dot(rd,v)); float d=sqrt(max(2-2*c,0)); float g=_Gather; return float4(float3(1.0,.84,.62)*(exp(-d*d*lerp(4000,60,g))*(1+9*g)+.012*g/(d+.02)),1); }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" } ZWrite Off ZTest Always Cull Off
        Pass { HLSLPROGRAM
        #pragma fragment FragBack
        ENDHLSL }
        Pass { HLSLPROGRAM
        #pragma fragment FragSdf
        ENDHLSL }
        Pass { ZWrite On ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha, Zero One HLSLPROGRAM
        #pragma fragment FragComp
        ENDHLSL }
        Pass { Blend One One, Zero One HLSLPROGRAM
        #pragma fragment FragGather
        ENDHLSL }
    }
}
