using UnityEngine;

namespace SwayingGrass
{
    /// <summary>
    /// Walk, run and jump, relative to the camera. The object's pivot is at the feet,
    /// so you can swap the rectangle for a real model by replacing the child object.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Transform cameraTransform;
        public float walkSpeed = 4.5f;
        public float runSpeed = 8f;
        public float jumpHeight = 1.4f;
        public float gravity = -20f;
        public float turnSpeed = 12f;

        CharacterController controller;
        float verticalSpeed;
        Vector3 spawnPoint;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            spawnPoint = transform.position;
        }

        void Update()
        {
            Vector2 input = GameInput.Move;
            float yaw = cameraTransform != null ? cameraTransform.eulerAngles.y : 0f;
            Vector3 direction = Quaternion.Euler(0, yaw, 0) * new Vector3(input.x, 0, input.y);

            if (direction.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.deltaTime);
            }

            if (controller.isGrounded)
            {
                verticalSpeed = -2f; // keeps us stuck to slopes
                if (GameInput.Jump) verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            verticalSpeed += gravity * Time.deltaTime;

            Vector3 velocity = direction * (GameInput.Sprint ? runSpeed : walkSpeed);
            velocity.y = verticalSpeed;
            controller.Move(velocity * Time.deltaTime);

            // Fell off the world.
            if (transform.position.y < -30f)
            {
                controller.enabled = false;
                transform.position = spawnPoint;
                controller.enabled = true;
                verticalSpeed = 0;
            }
        }
    }
}
