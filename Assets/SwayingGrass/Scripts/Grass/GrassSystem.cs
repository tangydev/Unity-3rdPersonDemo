using UnityEngine;

namespace SwayingGrass
{
    /// <summary>
    /// One per scene. Controls the wind for all grass and keeps the trail map
    /// (the memory of where things have walked) up to date.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(100)] // run after things have moved this frame
    public class GrassSystem : MonoBehaviour
    {
        [Header("Wind")]
        [Range(0, 360)] public float windAngle = 35f;
        [Range(0, 3)] public float windStrength = 1f;
        [Range(0, 5)] public float windSpeed = 1.3f;
        [Tooltip("Smaller values make bigger gust waves.")]
        [Range(0.01f, 0.5f)] public float gustScale = 0.09f;
        [Range(0, 1)] public float gustStrength = 0.45f;

        [Header("Trampling")]
        public Shader trailShader;
        [Tooltip("The trail map is centred on this, normally the player.")]
        public Transform follow;
        [Tooltip("Width of the area that remembers footsteps, in metres.")]
        public float areaSize = 48f;
        public int resolution = 512;
        [Tooltip("Seconds for flattened grass to stand back up.")]
        public float recoverySeconds = 4f;

        const int MaxStamps = 32;
        static readonly int TrailTexId = Shader.PropertyToID("_GrassTrailTex");
        static readonly int TrailParamsId = Shader.PropertyToID("_GrassTrailParams");

        readonly Vector4[] stamps = new Vector4[MaxStamps];
        RenderTexture current, next;
        Material trailMaterial;
        Vector2 centre;
        float pendingDecay;

        void Reset()
        {
            trailShader = Shader.Find("Hidden/SwayingGrass/GrassTrail");
        }

        void OnEnable()
        {
            ApplyWind();
            Shader.SetGlobalVector(TrailParamsId, Vector4.zero);
            Shader.SetGlobalTexture(TrailTexId, Texture2D.blackTexture);

            if (!Application.isPlaying) return;
            if (trailShader == null) trailShader = Shader.Find("Hidden/SwayingGrass/GrassTrail");
            if (trailShader == null)
            {
                Debug.LogError("GrassSystem: assign the GrassTrail shader to get trampling.", this);
                return;
            }

            trailMaterial = new Material(trailShader);
            current = CreateMap();
            next = CreateMap();
            centre = SnappedCentre();
        }

        void OnDisable()
        {
            Shader.SetGlobalVector(TrailParamsId, Vector4.zero);
            Shader.SetGlobalTexture(TrailTexId, Texture2D.blackTexture);
            Release(ref current);
            Release(ref next);
            if (trailMaterial != null) Destroy(trailMaterial);
            trailMaterial = null;
        }

        void LateUpdate()
        {
            ApplyWind();
            if (Application.isPlaying && trailMaterial != null) UpdateTrail();
        }

        void ApplyWind()
        {
            float a = windAngle * Mathf.Deg2Rad;
            Shader.SetGlobalVector("_GrassWindDir", new Vector4(Mathf.Cos(a), Mathf.Sin(a), 0, 0));
            Shader.SetGlobalFloat("_GrassWindStrength", windStrength);
            Shader.SetGlobalFloat("_GrassWindSpeed", windSpeed);
            Shader.SetGlobalFloat("_GrassGustScale", gustScale);
            Shader.SetGlobalFloat("_GrassGustStrength", gustStrength);
        }

        void UpdateTrail()
        {
            Vector2 newCentre = SnappedCentre();
            Vector2 scroll = (newCentre - centre) / areaSize;
            centre = newCentre;

            // Apply decay in steps large enough for the texture's precision.
            pendingDecay += Time.deltaTime / Mathf.Max(0.1f, recoverySeconds);
            float decay = 0f;
            if (pendingDecay > 0.002f)
            {
                decay = pendingDecay;
                pendingDecay = 0f;
            }

            int count = 0;
            float reach = areaSize * 0.5f;
            foreach (var interactor in GrassInteractor.All)
            {
                if (count >= MaxStamps) break;
                Vector3 p = interactor.ContactPoint;
                if (Mathf.Abs(p.x - centre.x) > reach || Mathf.Abs(p.z - centre.y) > reach) continue;
                float strength = interactor.CurrentStrength();
                if (strength <= 0f) continue;
                stamps[count++] = new Vector4(p.x, strength, p.z, interactor.radius);
            }

            trailMaterial.SetVector("_Area", new Vector4(centre.x, centre.y, areaSize, 0));
            trailMaterial.SetVector("_ScrollOffset", new Vector4(scroll.x, scroll.y, 0, 0));
            trailMaterial.SetFloat("_Decay", decay);
            trailMaterial.SetInt("_StampCount", count);
            trailMaterial.SetVectorArray("_Stamps", stamps);

            Graphics.Blit(current, next, trailMaterial);
            (current, next) = (next, current);

            Shader.SetGlobalTexture(TrailTexId, current);
            Shader.SetGlobalVector(TrailParamsId, new Vector4(centre.x, centre.y, 1f / areaSize, 1));
        }

        // Moving in whole texels stops the trail from shimmering.
        Vector2 SnappedCentre()
        {
            Transform t = follow;
            if (t == null && Camera.main != null) t = Camera.main.transform;
            Vector3 p = t != null ? t.position : transform.position;
            float texel = areaSize / resolution;
            return new Vector2(Mathf.Round(p.x / texel) * texel, Mathf.Round(p.z / texel) * texel);
        }

        RenderTexture CreateMap()
        {
            var map = new RenderTexture(resolution, resolution, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
            {
                name = "GrassTrail",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            map.Create();
            var previous = RenderTexture.active;
            RenderTexture.active = map;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = previous;
            return map;
        }

        static void Release(ref RenderTexture map)
        {
            if (map == null) return;
            map.Release();
            Destroy(map);
            map = null;
        }
    }
}
