#ifndef MAGICAL_GIRL_TOON_CORE
#define MAGICAL_GIRL_TOON_CORE
// The light response of the Blender materials (node group MG_Toon), as one function without any engine dependency.
// The approach (wide coloured ramp, darker and more saturated shade, two hair highlights) goes back to etxp/endfield-rossi-toon (MIT licence).
// Colours are linear, vectors are world space and point away from the surface. The result is for a white main light of strength 1.

struct MGToon
{
    float3 base;        // _BaseMap
    float3 shade;       // _ShadeMap: the same surface in full shadow, already darker, more saturated and tinted
    float3 normal;      // with the normal map
    float3 smoothNormal;// without it
    float3 view;
    float3 light;
    float3 up;          // world up
    float  edge;        // _ControlMap.r  where light turns into shadow, on 0.5 * N.L + 0.5
    float  soft;        // _ControlMap.g  half width of that step
    float  rim;         // _ControlMap.b
    float  warm;        // _ControlMap.a  warm tint of the step; 0 marks unlit parts (eyes, drawn lines)
    float  metal;       // _PackMap.r
    float  spec;        // _PackMap.g     highlight strength; painted gloss on hair
    float  smooth;      // _PackMap.a
    float  shift;       // _PaintMap.r, -1..1: hand-painted push towards light or shadow
    float  closed;      // 1 - _PaintMap.g: folds, armpits, under the collar
    float  kind;        // vertex colour a: 0 hair, 0.5 nylon, 1 everything else
    float  shadow;      // cast shadow, 1 = none
};

float  mg_sq(float x) { return x * x; }
float  mg_step(float a, float b, float x) { x = saturate((x - a) / (b - a)); return x * x * (3.0 - 2.0 * x); }
float  mg_line(float a, float b, float va, float vb, float x) { return lerp(va, vb, saturate((x - a) / (b - a))); }

// Studio the metal parts reflect: dark floor, bright horizon, soft sky.
float mg_studio(float z)
{
    if (z < 0.36) return mg_line(0.00, 0.36, 0.30, 0.20, z);
    if (z < 0.47) return mg_line(0.36, 0.47, 0.20, 0.13, z);
    if (z < 0.53) return mg_line(0.47, 0.53, 0.13, 0.62, z);
    if (z < 0.68) return mg_line(0.53, 0.68, 0.62, 0.86, z);
    if (z < 0.84) return mg_line(0.68, 0.84, 0.86, 0.52, z);
    return mg_line(0.84, 1.00, 0.52, 0.72, z);
}

// Kajiya-Kay strand lobe around the direction t.
float mg_strand(float3 t, float3 h, float power) { return pow(max(1.0 - mg_sq(dot(normalize(t), h)), 0.0), power); }

float3 mg_toon(MGToon s)
{
    float3 white = float3(1.0, 1.0, 1.0);
    float isHair = saturate(1.0 - 2.0 * s.kind), isNylon = saturate(1.0 - abs(2.0 * s.kind - 1.0)), isLit = mg_step(0.02, 0.10, s.warm);
    float3 base = s.base, shade = s.shade;

    // Nylon: the yarn covers more where the leg turns away. The map holds the average (seen at 0.62); 0.6 is what one layer lets through.
    float ndv = max(dot(s.normal, s.view), 0.0);
    if (isNylon > 0.0)
    {
        float3 yarn = float3(0.973, 0.930, 0.973); float open = pow(0.6, 1.0 / max(ndv, 0.10) - 1.0 / 0.62);
        float3 now = lerp(base, yarn + (base - yarn) * min(open, 1.6), isNylon); shade = shade * (now / max(base, float3(0.02, 0.02, 0.02))); base = now;
    }

    float ndl = dot(s.normal, s.light), u = 0.5 * ndl + 0.5 + s.shift, occ = mg_step(0.06, 0.78, s.closed);
    float lit = mg_step(s.edge - s.soft, s.edge + s.soft, u) * (1.0 - 0.85 * occ) * s.shadow;
    float3 dark = shade * lerp(white, float3(0.62, 0.54, 0.62), 0.55 * occ), c = lerp(dark, base, lit);
    c = c * (white - float3(0.0, 0.20, 0.25) * (4.0 * lit * (1.0 - lit) * s.warm));
    c = c * lerp(1.0, 1.10, mg_step(0.55, 1.25, u));

    float3 h = normalize(s.light + s.view); float nh = max(dot(s.normal, h), 0.0);
    float a2 = max(mg_sq(mg_sq(1.0 - s.smooth)), 0.0006), lobe = min(mg_sq(a2 / (nh * nh * (a2 - 1.0) + 1.0)), 1.0);
    float3 r = reflect(s.view * -1.0, s.normal);
    float env = mg_studio(0.5 * dot(r, s.up) + 0.5) + 0.9 * mg_step(0.80, 0.94, 0.5 * dot(r, s.light) + 0.5);
    float3 metal = lerp(base * env * float3(1.75, 1.72, 1.66), c, 0.30) * (1.0 - 0.55 * occ);
    c = lerp(c, metal, s.metal);
    c = c + lerp(float3(1.0, 0.985, 0.96), base, s.metal) * (lobe * s.spec * (1.0 - isHair) * (0.25 + 0.75 * lit));

    float fresnel = mg_sq(mg_sq(1.0 - ndv));
    c = c + lerp(white, base, 0.45) * (fresnel * s.rim * (1.0 - occ) * (0.35 + 0.65 * mg_step(0.30, 0.75, u)));
    // Light from behind draws a bright edge round the figure; with the light in front this is zero.
    float behind = mg_step(0.15, 0.80, dot(s.light, s.view) * -1.0) * pow(1.0 - ndv, 2.6) * mg_step(-0.10, 0.45, ndl);
    c = c + lerp(float3(1.0, 0.97, 0.95), base, 0.40) * (behind * (1.0 - occ) * 0.55 * s.shadow);

    // Strand gloss of the hair and the long streak on nylon both follow the direction 'down along the surface'.
    float3 along = s.up - s.smoothNormal * dot(s.up, s.smoothNormal); along = along / max(length(along), 0.15);
    float open2 = 1.0 - mg_step(0.10, 0.62, s.closed), facing = mg_step(0.30, 0.72, 0.5 * dot(s.smoothNormal, s.light) + 0.5 + 0.5 * s.shift);
    if (isHair > 0.0)
    {
        float gate = pow(max(dot(s.smoothNormal, h), 0.0), 1.5) * open2 * facing * lerp(0.35, 1.0, s.shadow), broken = dot(s.normal, along) - dot(s.smoothNormal, along);
        float wide = mg_strand(along + s.normal * (-0.12 + broken), h, 22.0) * (0.35 + 0.65 * s.spec) * 0.150, fine = mg_strand(along + s.normal * (-0.20 + 2.0 * broken), h, 110.0) * pow(max(s.spec, 0.0), 1.3) * 0.080;
        c = c + (float3(1.0, 0.88, 0.90) * wide + float3(1.0, 0.95, 0.93) * fine) * (gate * isHair);
    }
    if (isNylon > 0.0)
    {
        float3 across = normalize(h - along * dot(along, h)); float st = max(dot(s.smoothNormal, across), 0.0);
        c = c + white * ((pow(st, 34.0) * 0.055 + pow(st, 7.0) * 0.045) * open2 * isNylon);
    }
    return lerp(base, c, isLit);
}

// Ink of the outline: the colour of the surface itself, darker and more saturated.
float3 mg_ink(float3 base, float warm, float kind)
{
    float isHair = saturate(1.0 - 2.0 * kind), isSkin = mg_step(0.50, 0.58, warm) * (1.0 - isHair), g = dot(base, float3(0.2126, 0.7152, 0.0722));
    float sat = lerp(1.50, 1.76, max(isHair, isSkin)), dark = lerp(0.13, 0.25, max(isHair, isSkin));
    return saturate(float3(g, g, g) + (base - float3(g, g, g)) * sat) * dark;
}

// From far away the line has to stay about one pixel wide to be drawn at all, wider than it really is. It gets paler by the same measure, so the figure does not look darker with distance.
// share: real width / drawn width.
float3 mg_ink_far(float3 base, float3 ink, float share) { return lerp(base * 0.70, ink, saturate(share)); }
#endif
