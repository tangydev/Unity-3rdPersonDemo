// Gradient sky with sun, moon and stars. All values come from DayNightCycle.cs.
Shader "SwayingGrass/Sky"
{
    Properties
    {
        _SunSize ("Sun size (radians)", Range(0.01,0.2)) = 0.045
        _MoonSize ("Moon size (radians)", Range(0.01,0.2)) = 0.035
        _SunIntensity ("Sun glow intensity", Range(0,20)) = 8
        _MoonIntensity ("Moon glow intensity", Range(0,10)) = 2.2
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _SunSize;
                float _MoonSize;
                float _SunIntensity;
                float _MoonIntensity;
            CBUFFER_END

            float4 _SkyTop, _SkyHorizon, _SkyBottom, _SkySunColor;
            float4 _SunDirection, _MoonDirection;
            float _NightFactor;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.dir = positionOS.xyz;
                return o;
            }

            float Hash3(float3 p)
            {
                return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453);
            }

            float Disc(float3 dir, float3 target, float size)
            {
                float angle = acos(clamp(dot(dir, target), -1.0, 1.0));
                return 1.0 - smoothstep(size * 0.9, size, angle);
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 sunDir = normalize(_SunDirection.xyz + float3(0, 1e-5, 0));
                float3 moonDir = normalize(_MoonDirection.xyz - float3(0, 1e-5, 0));

                float3 color = d.y > 0
                    ? lerp(_SkyHorizon.rgb, _SkyTop.rgb, pow(saturate(d.y), 0.55))
                    : lerp(_SkyHorizon.rgb, _SkyBottom.rgb, saturate(-d.y * 4.0));

                float aboveHorizon = smoothstep(-0.02, 0.03, d.y);

                // Sun: HDR values above 1 are what make bloom pick it up.
                float halo = pow(saturate(dot(d, sunDir)), 64.0) * 0.35;
                color += _SkySunColor.rgb * (Disc(d, sunDir, _SunSize) * _SunIntensity + halo) * aboveHorizon;

                // Crescent moon: one disc minus a slightly offset one.
                float3 bite = normalize(moonDir + float3(0.018, 0.012, 0));
                float moon = saturate(Disc(d, moonDir, _MoonSize) - Disc(d, bite, _MoonSize * 0.92));
                color += float3(0.75, 0.85, 1.0) * moon * _MoonIntensity * aboveHorizon * _NightFactor;

                // Stars
                float3 p = d * 130.0;
                float3 cell = floor(p);
                float star = step(0.985, Hash3(cell)) * (1.0 - smoothstep(0.1, 0.3, length(frac(p) - 0.5)));
                float twinkle = 0.7 + 0.3 * sin(_Time.y * 2.0 + Hash3(cell + 7.0) * 6.28);
                color += star * twinkle * 2.0 * _NightFactor * saturate(d.y * 4.0);

                return float4(color, 1);
            }
            ENDHLSL
        }
    }
}
