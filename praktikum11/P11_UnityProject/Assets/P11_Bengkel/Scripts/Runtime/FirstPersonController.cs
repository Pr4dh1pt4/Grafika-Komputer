using UnityEngine;

namespace P11
{
    /// <summary>
    /// Kontrol player first-person: WASD + mouse, Shift lari, Space lompat.
    /// Memakai CharacterController, sehingga player tidak menembus collider
    /// lantai, dinding, pintu, dan properti.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Gerak (eksperimen Inspector)")]
        [Tooltip("Kecepatan jalan (m/detik). Eksperimen: 3 vs 6.")]
        [SerializeField, Range(1f, 10f)] float walkSpeed = 4f;
        [Tooltip("Kecepatan saat menahan Shift (m/detik).")]
        [SerializeField, Range(1f, 15f)] float sprintSpeed = 7f;
        [Tooltip("Tinggi lompatan (meter).")]
        [SerializeField, Range(0f, 3f)] float jumpHeight = 1.0f;
        [Tooltip("Gravitasi (m/detik^2). Lebih negatif = jatuh lebih cepat.")]
        [SerializeField, Range(-40f, -1f)] float gravity = -19.6f;

        [Header("Kamera / Mouse")]
        [SerializeField] Transform cameraPivot;
        [Tooltip("Sensitivitas mouse. Eksperimen: 1 vs 3.")]
        [SerializeField, Range(0.1f, 10f)] float mouseSensitivity = 2f;
        [SerializeField] bool invertY = false;
        [SerializeField, Range(-89f, 0f)] float minPitch = -80f;
        [SerializeField, Range(0f, 89f)] float maxPitch = 80f;

        CharacterController controller;
        float pitch;
        float verticalVelocity;
        bool controlEnabled = true;

        public float WalkSpeed => walkSpeed;
        public bool IsGrounded => controller != null && controller.isGrounded;

        /// <summary>Dipakai editor builder.</summary>
        public void Configure(Transform pivot)
        {
            cameraPivot = pivot;
        }

        /// <summary>Dimatikan saat kamera beralih ke shot showcase.</summary>
        public void SetControlEnabled(bool enabledState)
        {
            controlEnabled = enabledState;
        }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraPivot == null && Camera.main != null) cameraPivot = Camera.main.transform;
            if (cameraPivot != null) pitch = NormalizeAngle(cameraPivot.localEulerAngles.x);
        }

        void Update()
        {
            if (!controlEnabled) return;
            if (Cursor.lockState == CursorLockMode.Locked) Look();
            Move();
        }

        void Look()
        {
            Vector2 d = P11Input.LookDelta() * mouseSensitivity;
            transform.Rotate(0f, d.x, 0f, Space.Self);
            pitch += invertY ? d.y : -d.y;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Move()
        {
            Vector2 input = P11Input.Move();
            float speed = P11Input.SprintHeld() ? sprintSpeed : walkSpeed;
            Vector3 horizontal = (transform.right * input.x + transform.forward * input.y) * speed;

            if (controller.isGrounded)
            {
                if (verticalVelocity < 0f) verticalVelocity = -2f;   // tetap menempel di lantai
                if (P11Input.JumpPressed() && jumpHeight > 0f)
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);   // v = sqrt(2gh)
            }
            verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = horizontal + Vector3.up * verticalVelocity;
            controller.Move(velocity * Time.deltaTime);
        }

        static float NormalizeAngle(float a)
        {
            return a > 180f ? a - 360f : a;
        }
    }
}
