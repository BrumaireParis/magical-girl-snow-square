#ifndef MAGICAL_GIRL_TOON_PASSES
#define MAGICAL_GIRL_TOON_PASSES
#include "MagicalGirlToonInput.hlsl"

struct Varyings
{
    float4 positionCS  : SV_POSITION;
    float2 uv          : TEXCOORD0;
    float3 positionWS  : TEXCOORD1;
    half3  normalWS    : TEXCOORD2;
    half4  tangentWS   : TEXCOORD3;
    half4  control     : TEXCOORD4;
    half   fogFactor   : TEXCOORD5;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings ToonVertex(Attributes v)
{
    Varyings o = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
    VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
    o.positionCS = p.positionCS; o.positionWS = p.positionWS; o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
    o.normalWS = n.normalWS; o.tangentWS = half4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
    o.control = v.color; o.fogFactor = ComputeFogFactor(p.positionCS.z);
    return o;
}

half4 ToonFragment(Varyings i, bool front : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float side = front ? 1.0 : -1.0;
    float3 smoothNormal = normalize(i.normalWS) * side, tangent = i.tangentWS.xyz, bitangent = cross(i.normalWS, tangent) * i.tangentWS.w;
    float3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
    float4 pack = SAMPLE_TEXTURE2D(_PackMap, sampler_PackMap, i.uv), control = SAMPLE_TEXTURE2D(_ControlMap, sampler_ControlMap, i.uv), paint = SAMPLE_TEXTURE2D(_PaintMap, sampler_PaintMap, i.uv);

    MGToon s;
    s.base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
    s.shade = SAMPLE_TEXTURE2D(_ShadeMap, sampler_ShadeMap, i.uv).rgb * _BaseColor.rgb * _ShadeColor.rgb;
    s.smoothNormal = smoothNormal;
    s.normal = normalize(tangent * bump.x + bitangent * bump.y + smoothNormal * bump.z);
    s.view = GetWorldSpaceNormalizeViewDir(i.positionWS);
    s.up = float3(0.0, 1.0, 0.0);
    s.edge = control.r; s.soft = max(control.g * 0.5, 0.01); s.rim = control.b * _RimStrength; s.warm = control.a;
    s.metal = pack.r; s.spec = pack.g * _SpecStrength; s.smooth = pack.a;
    s.shift = paint.r * 2.0 - 1.0; s.closed = (1.0 - paint.g) * _FoldShade; s.kind = i.control.a;

    float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
    Light main = GetMainLight(shadowCoord, i.positionWS, half4(1.0, 1.0, 1.0, 1.0));
    s.light = main.direction; s.shadow = lerp(1.0, main.shadowAttenuation, _ShadowStrength);
    float lit = mg_step(0.02, 0.10, s.warm);

    float3 color = mg_toon(s);
    // A drawn character should not go black or take on the full tint of the lamp: colour and level of the light count by the two sliders.
    float level = max(main.color.r, max(main.color.g, main.color.b)); float3 tint = main.color / max(level, 0.001);
    color *= lerp(float3(1.0, 1.0, 1.0), tint, _LightColor) * lerp(level, 1.0, _LightLift);
    color += s.base * SampleSH(s.normal) * (_Ambient * lerp(1.0, pack.b, lit));

#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0; inputData.positionWS = i.positionWS; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
    uint pixelLightCount = GetAdditionalLightsCount(); float3 extra = float3(0.0, 0.0, 0.0);
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1.0, 1.0, 1.0, 1.0));
        extra += l.color * (l.distanceAttenuation * l.shadowAttenuation * mg_step(s.edge - s.soft, s.edge + s.soft, 0.5 * dot(s.normal, l.direction) + 0.5));
    LIGHT_LOOP_END
    color += s.base * extra * _ExtraLights;
#endif
    return half4(MixFog(color, i.fogFactor), 1.0);
}

// ---- ink: inverted hull, width painted in the vertex colour, never thinner than about a pixel --------------------------------
struct InkVaryings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    half4  control    : TEXCOORD1;
    half   fogFactor  : TEXCOORD2;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

InkVaryings InkVertex(Attributes v)
{
    InkVaryings o = (InkVaryings)0;
    UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 positionWS = TransformObjectToWorld(v.positionOS.xyz), meshNormal = TransformObjectToWorldNormal(v.normalOS), tangentWS = TransformObjectToWorldDir(v.tangentOS.xyz);
    float3 normalWS = normalize(tangentWS * v.inkNormal.x + cross(meshNormal, tangentWS) * (v.tangentOS.w * GetOddNegativeScale() * v.inkNormal.y) + meshNormal * sqrt(saturate(1.0 - dot(v.inkNormal, v.inkNormal))));
    float4 clip = TransformWorldToHClip(positionWS);
    float pixel = 2.0 * abs(clip.w) / (_ScreenParams.y * abs(UNITY_MATRIX_P[1][1]));                  // size of one pixel at this depth, in metres
    float thin = _OutlineWidth * v.color.g, width = min(max(thin, _OutlinePixels * pixel * saturate(v.color.g * 2.0)), 6.0 * _OutlineWidth);
    positionWS += normalWS * width;
    // Drawn where it is, but with the depth of a point a little farther away: in finger joints and tight folds the hull would otherwise poke through as dark ticks.
    o.positionCS = TransformWorldToHClip(positionWS); float4 behind = TransformWorldToHClip(positionWS - GetWorldSpaceNormalizeViewDir(positionWS) * (_OutlinePush * lerp(0.1, 1.0, saturate(v.color.a * 2.0))));      // hair keeps the lines between its locks
    o.positionCS.z = behind.z / behind.w * o.positionCS.w; o.uv = TRANSFORM_TEX(v.uv, _BaseMap); o.control = half4(v.color.r, v.color.g, thin / max(width, 1e-6), v.color.a); o.fogFactor = ComputeFogFactor(o.positionCS.z);
    return o;
}

half4 InkFragment(InkVaryings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    clip(i.control.g - 0.02);
    float3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb; float warm = SAMPLE_TEXTURE2D(_ControlMap, sampler_ControlMap, i.uv).a;
    Light main = GetMainLight(); float level = max(main.color.r, max(main.color.g, main.color.b));
    return half4(MixFog(mg_ink_far(base, mg_ink(base, warm, i.control.a), i.control.b) * lerp(level, 1.0, _LightLift), i.fogFactor), 1.0);
}

// ---- depth, normals, shadow ----------------------------------------------------------------------------------------------
struct DepthVaryings
{
    float4 positionCS : SV_POSITION;
    half3  normalWS   : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

DepthVaryings DepthVertex(Attributes v)
{
    DepthVaryings o = (DepthVaryings)0;
    UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(v.normalOS);
    return o;
}

half DepthFragment(DepthVaryings i) : SV_Target { return i.positionCS.z; }

half4 DepthNormalsFragment(DepthVaryings i, bool front : SV_IsFrontFace) : SV_Target
{
    return half4(NormalizeNormalPerPixel(i.normalWS) * (front ? 1.0 : -1.0), 0.0);
}

float3 _LightDirection;
float3 _LightPosition;

DepthVaryings ShadowVertex(Attributes v)
{
    DepthVaryings o = (DepthVaryings)0;
    UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
    float3 positionWS = TransformObjectToWorld(v.positionOS.xyz), normalWS = TransformObjectToWorldNormal(v.normalOS);
#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 direction = normalize(_LightPosition - positionWS);
#else
    float3 direction = _LightDirection;
#endif
    float4 clip = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, direction));
#if UNITY_REVERSED_Z
    clip.z = min(clip.z, UNITY_NEAR_CLIP_VALUE);
#else
    clip.z = max(clip.z, UNITY_NEAR_CLIP_VALUE);
#endif
    o.positionCS = clip; o.normalWS = normalWS; return o;
}

half4 ShadowFragment(DepthVaryings i) : SV_Target { return 0; }
#endif
