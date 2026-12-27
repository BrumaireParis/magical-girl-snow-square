// Shadow of the fringe on the face: a thin card between hair and face that darkens what lies behind it. Material slot MG_HairShadow.
Shader "Magical Girl/Hair Shadow"
{
    Properties
    {
        [MainTexture][NoScaleOffset] _BaseMap ("Mask in alpha  (T_HairShadow_BC)", 2D) = "black" {}
        [MainColor] _BaseColor ("Colour of the shadow", Color) = (0.925, 0.8, 0.784, 1)
        _Strength ("Strength", Range(0, 1.5)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" "IgnoreProjector" = "True" }
        Pass
        {
            Name "HairShadow"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend DstColor Zero
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Strength;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vertex(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.uv = v.uv; return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // The exported mask peaks at 0.4. It lets go where the card turns edge-on, so it never shows beside the profile.
                float mask = saturate(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * 2.5 * _Strength);
                mask *= smoothstep(0.46, 0.72, dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.positionWS)));
                return half4(lerp(half3(1.0, 1.0, 1.0), _BaseColor.rgb, mask), 1.0);
            }
            ENDHLSL
        }
    }
}
