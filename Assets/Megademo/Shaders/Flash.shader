Shader "Hidden/Megademo/Flash"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11
    #include "MDFullscreen.hlsl"
    float4 _Color; float _Amount;
    float4 Frag(Varyings i):SV_Target { return float4(_Color.rgb,_Amount); }
    ENDHLSL
    SubShader { Tags { "RenderPipeline"="HDRenderPipeline" } Pass { ZWrite Off ZTest Always Cull Off Blend SrcAlpha OneMinusSrcAlpha HLSLPROGRAM
    #pragma vertex Vert
    #pragma fragment Frag
    ENDHLSL } }
}
