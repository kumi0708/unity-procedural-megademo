Shader "Megademo/GalaxyStars"
{
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "ForwardOnly" Tags { "LightMode"="ForwardOnly" } Blend One One ZWrite Off ZTest LEqual Cull Off ColorMask RGB 0 ColorMask 0 1 ColorMask 0 2 ColorMask 0 3
            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11
            #pragma vertex Vert
            #pragma fragment Frag
            #include "GalaxyStars.hlsl"
            ENDHLSL
        }
    }
}
