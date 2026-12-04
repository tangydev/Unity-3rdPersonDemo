using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace SwayingGrass
{
    /// <summary>
    /// Moves the sun and moon and recolours sky, light, shadows and fog.
    /// Drag "timeOfDay" in the Inspector to preview any hour without pressing Play.
    /// Other scripts can react through the NightChanged event.
    /// </summary>
    [ExecuteAlways]
    public class DayNightCycle : MonoBehaviour
    {
        [Serializable]
        public struct Mood
        {
            [Tooltip("Hour (0-24) at which the world looks exactly like this.")]
            public float hour;
            public Color lightColor;
            public float lightIntensity;
            public Color skyTop;
            public Color horizon;
            public Color ambientSky;
            public Color ambientGround;
        }

        public Light sunLight;
        [Range(0, 24)] public float timeOfDay = 9f;
        [Tooltip("Real seconds for one full day.")]
        public float dayLengthSeconds = 180f;
        public float fastForwardMultiplier = 15f;
        [Tooltip("Tilts the sun's path so shadows are never straight down.")]
        [Range(0, 1)] public float tilt = 0.45f;

        [Header("Look through the day (keep sorted by hour)")]
        public Mood[] moods = DefaultMoods();

        public static DayNightCycle Instance { get; private set; }
        public event Action<bool> NightChanged;
        public bool IsNight { get; private set; }
        public string ClockText => $"{(int)timeOfDay:00}:{(int)(timeOfDay % 1f * 60f):00}";

        bool announced;

        void OnEnable()
        {
            Instance = this;
            announced = false;
            Apply();
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            Shader.SetGlobalFloat("_ToonAmbientEnabled", 0);
        }

        void Update()
        {
            if (Application.isPlaying)
            {
                float speed = GameInput.FastForwardTime ? fastForwardMultiplier : 1f;
                timeOfDay = Mathf.Repeat(timeOfDay + Time.deltaTime * speed * 24f / Mathf.Max(1f, dayLengthSeconds), 24f);
            }
            Apply();
        }

        public void Apply()
        {
            if (moods == null || moods.Length == 0) return;
            Mood mood = Evaluate(timeOfDay);

            // 6:00 sunrise, 12:00 highest, 18:00 sunset.
            float angle = (timeOfDay - 6f) / 24f * Mathf.PI * 2f;
            float up = Mathf.Sin(angle);
            Vector3 sunDir = new Vector3(Mathf.Cos(angle), up, -tilt).normalized;
            Vector3 moonDir = new Vector3(-Mathf.Cos(angle), -up, -tilt).normalized;

            if (sunLight != null)
            {
                // One directional light plays both sun and moon. It fades to zero at the
                // horizon, so the switch is invisible.
                Vector3 source = up >= 0f ? sunDir : moonDir;
                source.y = Mathf.Max(source.y, 0.15f);
                sunLight.transform.rotation = Quaternion.LookRotation(-source.normalized);
                sunLight.color = mood.lightColor;
                sunLight.intensity = mood.lightIntensity * Mathf.SmoothStep(0f, 1f, Mathf.Abs(up) / 0.2f);
                RenderSettings.sun = sunLight;
            }

            float night = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.2f, 0.15f, up));

            Shader.SetGlobalVector("_SunDirection", sunDir);
            Shader.SetGlobalVector("_MoonDirection", moonDir);
            Shader.SetGlobalColor("_SkyTop", mood.skyTop);
            Shader.SetGlobalColor("_SkyHorizon", mood.horizon);
            Shader.SetGlobalColor("_SkyBottom", mood.horizon * 0.5f);
            Shader.SetGlobalColor("_SkySunColor", up > -0.1f ? mood.lightColor : Color.black);
            Shader.SetGlobalFloat("_NightFactor", night);
            Shader.SetGlobalColor("_ToonAmbientSky", mood.ambientSky);
            Shader.SetGlobalColor("_ToonAmbientGround", mood.ambientGround);
            Shader.SetGlobalFloat("_ToonAmbientEnabled", 1);

            // For materials that use Unity's own shaders.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = mood.ambientSky;
            RenderSettings.ambientEquatorColor = Color.Lerp(mood.ambientSky, mood.ambientGround, 0.5f);
            RenderSettings.ambientGroundColor = mood.ambientGround;
            RenderSettings.fogColor = mood.horizon;

            bool isNight = night > 0.5f;
            if (!announced || isNight != IsNight)
            {
                IsNight = isNight;
                announced = true;
                NightChanged?.Invoke(isNight);
            }
        }

        Mood Evaluate(float hour)
        {
            int next = 0;
            while (next < moods.Length && moods[next].hour <= hour) next++;
            Mood a = moods[(next - 1 + moods.Length) % moods.Length];
            Mood b = moods[next % moods.Length];

            float span = Mathf.Repeat(b.hour - a.hour, 24f);
            float t = span > 0f ? Mathf.Repeat(hour - a.hour, 24f) / span : 0f;

            return new Mood
            {
                hour = hour,
                lightColor = Color.Lerp(a.lightColor, b.lightColor, t),
                lightIntensity = Mathf.Lerp(a.lightIntensity, b.lightIntensity, t),
                skyTop = Color.Lerp(a.skyTop, b.skyTop, t),
                horizon = Color.Lerp(a.horizon, b.horizon, t),
                ambientSky = Color.Lerp(a.ambientSky, b.ambientSky, t),
                ambientGround = Color.Lerp(a.ambientGround, b.ambientGround, t)
            };
        }

        static Mood Make(float hour, Color light, float intensity, Color top, Color horizon, Color ambientSky, Color ambientGround)
        {
            return new Mood
            {
                hour = hour, lightColor = light, lightIntensity = intensity, skyTop = top,
                horizon = horizon, ambientSky = ambientSky, ambientGround = ambientGround
            };
        }

        static Mood[] DefaultMoods()
        {
            Color C(float r, float g, float b) => new Color(r, g, b, 1);
            return new[]
            {
                // night
                Make(0f,    C(0.45f, 0.58f, 1f),   0.45f, C(0.01f, 0.02f, 0.08f), C(0.06f, 0.10f, 0.22f), C(0.16f, 0.22f, 0.42f), C(0.06f, 0.08f, 0.14f)),
                Make(4.5f,  C(0.45f, 0.58f, 1f),   0.45f, C(0.03f, 0.04f, 0.13f), C(0.12f, 0.13f, 0.28f), C(0.17f, 0.22f, 0.40f), C(0.07f, 0.08f, 0.13f)),
                // sunrise
                Make(6.5f,  C(1f, 0.62f, 0.38f),   1.1f,  C(0.22f, 0.36f, 0.66f), C(0.98f, 0.60f, 0.42f), C(0.42f, 0.40f, 0.55f), C(0.18f, 0.15f, 0.14f)),
                // day
                Make(9f,    C(1f, 0.95f, 0.82f),   1.35f, C(0.16f, 0.44f, 0.86f), C(0.62f, 0.82f, 0.95f), C(0.40f, 0.52f, 0.72f), C(0.22f, 0.24f, 0.18f)),
                Make(16f,   C(1f, 0.93f, 0.78f),   1.35f, C(0.16f, 0.42f, 0.82f), C(0.68f, 0.82f, 0.92f), C(0.40f, 0.50f, 0.70f), C(0.22f, 0.23f, 0.17f)),
                // sunset
                Make(17.8f, C(1f, 0.50f, 0.24f),   1.2f,  C(0.20f, 0.24f, 0.54f), C(1f, 0.46f, 0.26f),    C(0.40f, 0.32f, 0.50f), C(0.17f, 0.12f, 0.12f)),
                // dusk
                Make(19.5f, C(0.45f, 0.58f, 1f),   0.45f, C(0.03f, 0.05f, 0.16f), C(0.18f, 0.14f, 0.32f), C(0.19f, 0.23f, 0.44f), C(0.07f, 0.08f, 0.14f))
            };
        }
    }
}
