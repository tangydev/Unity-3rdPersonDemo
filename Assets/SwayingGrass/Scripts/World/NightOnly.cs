using UnityEngine;

namespace SwayingGrass
{
    /// <summary>
    /// Switches things on after dark: lights, objects and glowing materials.
    /// Also the template to copy when you want something to react to time of day.
    /// </summary>
    public class NightOnly : MonoBehaviour
    {
        public Light[] lights;
        public GameObject[] objects;
        public Renderer[] glowing;
        [ColorUsage(false, true)] public Color glowColor = new Color(2.4f, 1.6f, 0.7f);

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        DayNightCycle cycle;

        void Start()
        {
            cycle = DayNightCycle.Instance;
            if (cycle == null) return;
            cycle.NightChanged += Set;
            Set(cycle.IsNight);
        }

        void OnDestroy()
        {
            if (cycle != null) cycle.NightChanged -= Set;
        }

        void Set(bool night)
        {
            if (lights != null)
                foreach (var l in lights) if (l != null) l.enabled = night;
            if (objects != null)
                foreach (var o in objects) if (o != null) o.SetActive(night);
            if (glowing == null) return;

            block ??= new MaterialPropertyBlock();
            foreach (var r in glowing)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(EmissionId, night ? glowColor : Color.black);
                r.SetPropertyBlock(block);
            }
        }
    }
}
