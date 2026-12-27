// Toon shading of the MagicalGirl model for the Universal Render Pipeline (2022.3 LTS and Unity 6).
Shader "Magical Girl/Toon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Colour  (T_*_BC)", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _ShadeMap ("Colour in shadow  (T_*_SC)", 2D) = "gray" {}
        _ShadeColor ("Shadow tint", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _ControlMap ("Light edge, softness, rim, warmth  (T_*_CT, not sRGB)", 2D) = "gray" {}
        [NoScaleOffset] _PackMap ("Metal, highlight, occlusion, smoothness  (T_*_P, not sRGB)", 2D) = "black" {}
        [NoScaleOffset] _PaintMap ("Painted shade, openness  (T_*_SH, not sRGB)", 2D) = "gray" {}
        [NoScaleOffset][Normal] _BumpMap ("Normal  (T_*_N)", 2D) = "bump" {}
        _BumpScale ("Normal strength", Range(0, 2)) = 1

        [Header(Response)]
        _SpecStrength ("Highlights", Range(0, 2)) = 1
        _RimStrength ("Rim light", Range(0, 2)) = 1
        _FoldShade ("Painted fold shadow (face 0.35, rest 1)", Range(0, 1)) = 1
        _ShadowStrength ("Received shadow", Range(0, 1)) = 0.8

        [Header(Scene light)]
        _LightColor ("Take on the light's colour", Range(0, 1)) = 0.5
        _LightLift ("Ignore the light's brightness", Range(0, 1)) = 0.35
        _Ambient ("Ambient light added", Range(0, 1)) = 0.05
        _ExtraLights ("Point and spot lights", Range(0, 1)) = 0.5

        [Header(Ink)]
        _OutlineWidth ("Width in metres where the paint says 1", Range(0, 0.005)) = 0.001376
        _OutlinePixels ("Never thinner than (pixels)", Range(0, 3)) = 0.9
        _OutlinePush ("Pushed behind the surface, metres", Range(0, 0.01)) = 0.0025
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Toon"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ToonVertex
            #pragma fragment ToonFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "MagicalGirlToonPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Ink"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex InkVertex
            #pragma fragment InkFragment
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "MagicalGirlToonPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "MagicalGirlToonPasses.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing
            #include "MagicalGirlToonPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormalsOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #include "MagicalGirlToonPasses.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
