Shader "Hidden/Megademo/Return"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11
    #pragma vertex Vert
    #include "MDFullscreen.hlsl"
    #include "Space.hlsl"
    float _StarBg,_Core,_Ring;
    float4 Frag(Varyings i):SV_Target
    {
        float3 rd=FxRay(FxUV(i)); float3 o=-_WorldSpaceCameraPos; float tc=max(dot(o,rd),.01); float d=length(o-rd*tc)/tc; float3 c=starField(rd)*_StarBg; float pu=.86+.14*sin(_DT*MD_TAU*1.6);
        c+=float3(1.,.86,.66)*(exp(-d*d*90000)*30+.00042/(d*d+.00006)*pu+.010/(d+.03)*pu*.35)*_Core; { float3 fw=normalize(o), rt=normalize(cross(float3(0,1,0),fw)); float x=dot(rd,rt), y=rd.y-fw.y; c+=float3(1,.80,.58)*_Core*pu*(exp(-abs(y)*900)*exp(-abs(x)*9)*.55+exp(-abs(x)*900)*exp(-abs(y)*26)*.30); } if(_Ring>0){ float R=_Ring*.75; c+=lerp(float3(1,.86,.66),float3(.55,.78,1),_Ring)*(exp(-pow((d-R)/(.0016+.006*_Ring),2))*.55+exp(-abs(d-R)*lerp(90,24,_Ring))*step(d,R)*.10)*pow(1-_Ring,1.6); } return float4(c,1);
    }
    ENDHLSL
    SubShader { Tags { "RenderPipeline"="HDRenderPipeline" } ZWrite Off ZTest Always Cull Off Pass { HLSLPROGRAM
    #pragma fragment Frag
    ENDHLSL } }
}
