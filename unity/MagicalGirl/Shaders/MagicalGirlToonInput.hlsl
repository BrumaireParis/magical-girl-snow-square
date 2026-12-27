#ifndef MAGICAL_GIRL_TOON_INPUT
#define MAGICAL_GIRL_TOON_INPUT
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "MagicalGirlToonCore.hlsl"

// One block for all passes, so the SRP Batcher can keep the material.
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4  _BaseColor;
    half4  _ShadeColor;
    float  _BumpScale;
    float  _SpecStrength;
    float  _RimStrength;
    float  _FoldShade;
    float  _LightColor;
    float  _LightLift;
    float  _Ambient;
    float  _ExtraLights;
    float  _ShadowStrength;
    float  _OutlineWidth;
    float  _OutlinePixels;
    float  _OutlinePush;
CBUFFER_END

TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
TEXTURE2D(_ShadeMap);   SAMPLER(sampler_ShadeMap);
TEXTURE2D(_ControlMap); SAMPLER(sampler_ControlMap);
TEXTURE2D(_PackMap);    SAMPLER(sampler_PackMap);
TEXTURE2D(_BumpMap);    SAMPLER(sampler_BumpMap);
TEXTURE2D(_PaintMap);   SAMPLER(sampler_PaintMap);

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 tangentOS  : TANGENT;
    float4 color      : COLOR;          // ToonCtrl: r shade push, g ink width, b openness, a kind
    float2 uv         : TEXCOORD0;
    float2 inkNormal  : TEXCOORD1;      // normal averaged over hard edges, tangent space x and y
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
#endif
