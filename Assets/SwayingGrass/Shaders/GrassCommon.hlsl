#ifndef SWAYINGGRASS_GRASS_COMMON_INCLUDED
#define SWAYINGGRASS_GRASS_COMMON_INCLUDED

// Vertex animation for grass: wind sway + bending under anything with a GrassInteractor.

// Wind globals, set by GrassSystem.cs
float4 _GrassWindDir;      // xy = direction on the XZ plane
float _GrassWindStrength;
float _GrassWindSpeed;
float _GrassGustScale;
float _GrassGustStrength;

// Trail map, painted by GrassTrail.shader
TEXTURE2D(_GrassTrailTex);
SAMPLER(sampler_GrassTrailTex);
float4 _GrassTrailParams;  // x,y = centre XZ, z = 1 / size, w = 1 when active

float GrassHash(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
}

float GrassNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(GrassHash(i), GrassHash(i + float2(1, 0)), f.x),
                lerp(GrassHash(i + float2(0, 1)), GrassHash(i + float2(1, 1)), f.x), f.y);
}

struct GrassVertex
{
    float3 positionWS;
    float gust;    // 0..1, used to brighten the waves of wind
    float trample; // 0..1, how flattened this blade is
};

// rootWS: where the blade meets the ground. positionWS: the vertex at rest.
// height01: 0 at the root, 1 at the tip. fade: shrinks distant blades.
GrassVertex DeformGrass(float3 rootWS, float3 positionWS, float height01, float random,
                        float bendStrength, float fadeStart, float fadeEnd)
{
    GrassVertex o;
    float3 rel = positionWS - rootWS;
    float weight = height01 * height01;      // tips move, roots stay planted
    float time = _Time.y * _GrassWindSpeed;
    float2 dir = _GrassWindDir.xy;
    float2 side = float2(-dir.y, dir.x);

    // Large slow gusts that roll across the field.
    float2 gustUV = rootWS.xz * _GrassGustScale - dir * time * 0.35;
    float gust = GrassNoise(gustUV) * 0.7 + GrassNoise(gustUV * 2.7) * 0.3;
    gust = smoothstep(0.35, 0.85, gust);

    // Small individual sway and flutter.
    float sway = sin(time * 2.0 + dot(rootWS.xz, dir) * 0.6 + random * 2.0);
    float flutter = sin(time * 5.3 + random * 6.2831) * 0.08;

    float2 bend = dir * (0.18 + sway * 0.12 + gust * _GrassGustStrength) + side * flutter;
    bend *= _GrassWindStrength;

    // Trampling.
    float trample = 0;
    if (_GrassTrailParams.w > 0.5)
    {
        float2 uv = (rootWS.xz - _GrassTrailParams.xy) * _GrassTrailParams.z + 0.5;
        if (all(uv > 0.0) && all(uv < 1.0))
        {
            float4 t = SAMPLE_TEXTURE2D_LOD(_GrassTrailTex, sampler_GrassTrailTex, uv, 0);
            trample = saturate(t.b);
            float2 push = t.rg / max(length(t.rg), 1e-4);
            bend = lerp(bend, push * bendStrength, trample);
        }
    }

    // Rotate the blade instead of shearing it, so it does not stretch.
    float2 lean = bend * lerp(weight, height01, trample);
    float amount = length(lean);
    if (amount > 0.95) { lean *= 0.95 / amount; amount = 0.95; }

    float h = max(rel.y, 0.0);
    rel.xz += lean * h;
    rel.y = h * sqrt(1.0 - amount * amount) * (1.0 - 0.45 * trample);

    float fade = 1.0 - smoothstep(fadeStart, fadeEnd, distance(rootWS, _WorldSpaceCameraPos));
    rel *= fade;

    o.positionWS = rootWS + rel;
    o.gust = gust;
    o.trample = trample;
    return o;
}

#endif
