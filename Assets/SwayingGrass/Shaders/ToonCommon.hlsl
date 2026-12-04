#ifndef SWAYINGGRASS_TOON_COMMON_INCLUDED
#define SWAYINGGRASS_TOON_COMMON_INCLUDED

// Shared "Breath of the Wild style" lighting used by Toon.shader and Grass.shader.
// Change the look here and both shaders update.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Set every frame by DayNightCycle.cs
float4 _ToonAmbientSky;
float4 _ToonAmbientGround;
float _ToonAmbientEnabled;

// Soft colour from the sky above and the ground below.
float3 ToonAmbient(float3 normalWS)
{
    if (_ToonAmbientEnabled < 0.5)
        return SampleSH(normalWS); // fallback when the scene has no DayNightCycle
    return lerp(_ToonAmbientGround.rgb, _ToonAmbientSky.rgb, saturate(normalWS.y * 0.5 + 0.5));
}

// A hard-edged step with a small soft border.
float ToonStep(float edge, float softness, float value)
{
    return smoothstep(edge - softness, edge + softness + 1e-4, value);
}

Light ToonMainLight(float3 positionWS)
{
    float4 shadowCoord = TransformWorldToShadowCoord(positionWS);
    return GetMainLight(shadowCoord, positionWS, half4(1, 1, 1, 1));
}

// Lanterns, torches, spells: every point/spot light, drawn as two flat bands.
float3 ToonAdditionalLights(float3 albedo, float3 normalWS, float3 positionWS, float4 positionCS, float wrap)
{
    float3 result = 0;
#if defined(_ADDITIONAL_LIGHTS)
    // The light loop macros require a variable called "inputData".
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);

    uint lightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(lightCount)
        Light light = GetAdditionalLight(lightIndex, positionWS, half4(1, 1, 1, 1));
        float ndl = saturate((dot(normalWS, light.direction) + wrap) / (1.0 + wrap));
        float amount = light.distanceAttenuation * light.shadowAttenuation * ndl;
        float band = ToonStep(0.04, 0.03, amount) * 0.35 + ToonStep(0.2, 0.04, amount) * 0.65;
        result += albedo * light.color * band * 0.25;
    LIGHT_LOOP_END
#endif
    return result;
}

#endif
