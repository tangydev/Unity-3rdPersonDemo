using UnityEngine;

namespace SwayingGrass
{
    /// <summary>Orbit camera that follows a target and avoids clipping into walls.</summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 targetOffset = new Vector3(0, 1.4f, 0);
        public float distance = 7f;
        public float minDistance = 2.5f;
        public float maxDistance = 16f;
        public float sensitivity = 2f;
        public float minPitch = -15f;
        public float maxPitch = 70f;

        float yaw;
        float pitch = 18f;
        readonly RaycastHit[] hits = new RaycastHit[16];

        void Start()
        {
            yaw = transform.eulerAngles.y;
        }

        void LateUpdate()
        {
            if (target == null) return;

            if (GameInput.Click) Cursor.lockState = CursorLockMode.Locked;
            if (GameInput.Cancel) Cursor.lockState = CursorLockMode.None;

            // Looking around (mouse or gamepad) starts after a click in the Game view.
            Vector2 look = Cursor.lockState == CursorLockMode.Locked ? GameInput.Look : Vector2.zero;
            yaw += look.x * sensitivity;
            pitch = Mathf.Clamp(pitch - look.y * sensitivity, minPitch, maxPitch);
            distance = Mathf.Clamp(distance - GameInput.Zoom, minDistance, maxDistance);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 pivot = target.position + targetOffset;
            Vector3 back = rotation * Vector3.back;

            float length = distance;
            int count = Physics.SphereCastNonAlloc(pivot, 0.25f, back, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].transform.IsChildOf(target) || hits[i].distance <= 0f) continue;
                length = Mathf.Min(length, hits[i].distance);
            }

            transform.SetPositionAndRotation(pivot + back * length, rotation);
        }
    }
}
