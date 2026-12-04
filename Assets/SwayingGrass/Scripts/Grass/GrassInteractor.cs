using System.Collections.Generic;
using UnityEngine;

namespace SwayingGrass
{
    /// <summary>
    /// Add this to anything that should bend grass: player, enemy, boulder, cart.
    /// Put the object's pivot at its base, or move "offset" down to the base.
    /// </summary>
    public class GrassInteractor : MonoBehaviour
    {
        [Tooltip("How wide a patch of grass gets pushed over, in metres.")]
        public float radius = 0.9f;
        [Range(0, 1)] public float strength = 1f;
        [Tooltip("Local position of the contact point (feet).")]
        public Vector3 offset;
        [Tooltip("Higher than this above the ground (jumping, flying) = no bending.")]
        public float maxHeightAboveGround = 0.7f;

        public static readonly List<GrassInteractor> All = new List<GrassInteractor>();
        static readonly RaycastHit[] hits = new RaycastHit[16];

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public Vector3 ContactPoint => transform.TransformPoint(offset);

        /// <summary>Strength after accounting for height above the ground.</summary>
        public float CurrentStrength()
        {
            const float lift = 0.5f;
            Vector3 origin = ContactPoint + Vector3.up * lift;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits,
                lift + maxHeightAboveGround, ~0, QueryTriggerInteraction.Ignore);

            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].transform.IsChildOf(transform)) continue;
                nearest = Mathf.Min(nearest, hits[i].distance);
            }
            if (nearest == float.MaxValue) return 0f;

            float height = Mathf.Max(0f, nearest - lift);
            return strength * (1f - Mathf.Clamp01(height / maxHeightAboveGround));
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(ContactPoint, radius);
        }
    }
}
