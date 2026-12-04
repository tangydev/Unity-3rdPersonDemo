using UnityEngine;

namespace SwayingGrass
{
    /// <summary>Makes each child drift around its starting point. Used for fireflies.</summary>
    public class Fireflies : MonoBehaviour
    {
        public float wanderRadius = 1.2f;
        public float speed = 0.25f;

        Vector3[] homes;

        void Awake()
        {
            homes = new Vector3[transform.childCount];
            for (int i = 0; i < homes.Length; i++) homes[i] = transform.GetChild(i).localPosition;
        }

        void Update()
        {
            float t = Time.time * speed;
            for (int i = 0; i < homes.Length && i < transform.childCount; i++)
            {
                var offset = new Vector3(
                    Mathf.PerlinNoise(t, i * 7.3f) - 0.5f,
                    (Mathf.PerlinNoise(i * 3.1f, t) - 0.5f) * 0.5f,
                    Mathf.PerlinNoise(t + 40f, i * 5.7f) - 0.5f);
                transform.GetChild(i).localPosition = homes[i] + offset * (wanderRadius * 2f);
            }
        }
    }
}
