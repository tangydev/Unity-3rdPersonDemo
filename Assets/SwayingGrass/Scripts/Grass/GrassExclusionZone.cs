using System.Collections.Generic;
using UnityEngine;

namespace SwayingGrass
{
    /// <summary>
    /// Keeps grass from growing in a circle: camp sites, paths, building footprints.
    /// After moving one, press "Regenerate" on the GrassField.
    /// </summary>
    [ExecuteAlways]
    public class GrassExclusionZone : MonoBehaviour
    {
        public float radius = 2f;

        public static readonly List<GrassExclusionZone> All = new List<GrassExclusionZone>();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public static bool Contains(Vector3 point)
        {
            foreach (var zone in All)
            {
                Vector3 delta = point - zone.transform.position;
                delta.y = 0;
                if (delta.sqrMagnitude < zone.radius * zone.radius) return true;
            }
            return false;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.2f);
            Vector3 previous = transform.position + new Vector3(radius, 0, 0);
            for (int i = 1; i <= 32; i++)
            {
                float a = i / 32f * Mathf.PI * 2f;
                Vector3 point = transform.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius;
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
        }
    }
}
