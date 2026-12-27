// Brows that show through the fringe: a copy of the brow strokes, pulled towards the camera just far enough to pass the hair. Material slot MG_BrowOver.
Shader "Magical Girl/Brow Over Hair"
{
    Properties
    {
        [MainTexture][NoScaleOffset] _BaseMap ("Colour  (T_Face_BC)", 2D) = "white" {}
        _Alpha ("Opacity", Range(0, 1)) = 0.65
        _Pull ("Pulled towards the camera, metres", Range(0, 0.1)) = 0.045
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" "IgnoreProjector" = "True" }
        Pass
        {
            Name "BrowOver"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Alpha;
                float _Pull;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vertex(Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.uv = v.uv;
                // Straight towards the eye, so the stroke stays where it is on the screen and only its depth changes.
                float3 positionVS = TransformWorldToView(o.positionWS); positionVS *= 1.0 - _Pull / max(length(positionVS), 2.0 * _Pull);
                o.positionCS = TransformWViewToHClip(positionVS); return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float facing = abs(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.positionWS)));
                // From above the strokes would lie on the hair like two scratches: they let go between 15 and 27 degrees.
                float above = 1.0 - smoothstep(0.26, 0.46, GetWorldSpaceNormalizeViewDir(i.positionWS).y);
                return half4(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb, _Alpha * smoothstep(0.22, 0.62, facing) * above);
            }
            ENDHLSL
        }
    }
}
