using UnityEngine;
using UnityEngine.Rendering;

namespace P11
{
    /// <summary>
    /// Kontrol player: WASD + mouse, Shift lari, Space lompat, V ganti kamera.
    ///  - Third-person (default): kamera di belakang bahu, avatar terlihat. Kamera maju otomatis bila
    ///    terhalang dinding (spherecast) sehingga tidak menembus geometri.
    ///  - First-person: kamera di mata, tubuh avatar tetap memberi bayangan (Shadows Only).
    /// Memakai CharacterController sehingga player tidak menembus collider lantai, dinding, dan properti.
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

        [Header("Third-person (tombol V)")]
        [SerializeField] bool thirdPerson = true;
        [SerializeField, Range(1f, 6f)] float cameraDistance = 3.0f;
        [Tooltip("Titik yang diikuti kamera: tinggi kepala dan geser ke kanan (bahu).")]
        [SerializeField] Vector3 followOffset = new Vector3(0.45f, 1.6f, 0f);
        [SerializeField, Range(0.05f, 0.5f)] float cameraRadius = 0.2f;
        [SerializeField] LayerMask cameraCollision = ~(1 << 2);   // semua kecuali Ignore Raycast (player)
        [SerializeField] Vector3 eyePosition = new Vector3(0f, 1.65f, 0f);
        [Tooltip("Renderer tubuh avatar: terlihat di third-person, hanya bayangan di first-person.")]
        [SerializeField] Renderer[] bodyRenderers = new Renderer[0];

        CharacterController controller;
        float pitch;
        float verticalVelocity;
        float currentDistance;
        bool controlEnabled = true;

        public float WalkSpeed => walkSpeed;
        public bool IsGrounded => controller != null && controller.isGrounded;
        public bool IsThirdPerson => thirdPerson;
        /// <summary>Kecepatan horizontal (m/detik), dipakai animasi avatar.</summary>
        public float HorizontalSpeed { get; private set; }

        /// <summary>Dipakai editor builder.</summary>
        public void Configure(Transform pivot)
        {
            cameraPivot = pivot;
        }

        public void ConfigureAvatar(Renderer[] body, bool startThirdPerson)
        {
            bodyRenderers = body;
            thirdPerson = startThirdPerson;
        }

        /// <summary>Dimatikan saat kamera beralih ke shot showcase.</summary>
        public void SetControlEnabled(bool enabledState)
        {
            controlEnabled = enabledState;
            if (!enabledState) HorizontalSpeed = 0f;
        }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraPivot == null && Camera.main != null) cameraPivot = Camera.main.transform;
            if (cameraPivot != null) pitch = NormalizeAngle(cameraPivot.localEulerAngles.x);
            currentDistance = cameraDistance;
            ApplyViewMode();
        }

        void Update()
        {
            if (!controlEnabled) return;
            if (P11Input.Pressed(P11Key.ToggleView))
            {
                thirdPerson = !thirdPerson;
                ApplyViewMode();
                P11HUD.Message("Kamera: " + (thirdPerson ? "orang ketiga" : "orang pertama"));
            }
            if (Cursor.lockState == CursorLockMode.Locked) Look();
            Move();
        }

        void LateUpdate()
        {
            if (cameraPivot == null) return;
            var rot = transform.rotation * Quaternion.Euler(pitch, 0f, 0f);
            if (!thirdPerson)
            {
                cameraPivot.localPosition = eyePosition;
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                return;
            }
            // kamera di belakang bahu; maju bila ada dinding di antara kepala dan kamera
            Vector3 target = transform.TransformPoint(followOffset);
            Vector3 back = rot * Vector3.back;
            float wanted = cameraDistance;
            if (Physics.SphereCast(target, cameraRadius, back, out RaycastHit hit, cameraDistance, cameraCollision, QueryTriggerInteraction.Ignore))
                wanted = Mathf.Max(0.3f, hit.distance - 0.05f);
            // mendekat seketika (tidak menembus), menjauh perlahan (tidak tersentak)
            currentDistance = wanted < currentDistance ? wanted : Mathf.MoveTowards(currentDistance, wanted, 4f * Time.deltaTime);
            cameraPivot.SetPositionAndRotation(target + back * currentDistance, rot);
        }

        void ApplyViewMode()
        {
            if (bodyRenderers == null) return;
            foreach (var r in bodyRenderers)
                if (r != null) r.shadowCastingMode = thirdPerson ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
        }

        void Look()
        {
            Vector2 d = P11Input.LookDelta() * mouseSensitivity;
            transform.Rotate(0f, d.x, 0f, Space.Self);
            pitch += invertY ? d.y : -d.y;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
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
            Vector3 v = controller.velocity;
            HorizontalSpeed = new Vector2(v.x, v.z).magnitude;
        }

        static float NormalizeAngle(float a)
        {
            return a > 180f ? a - 360f : a;
        }
    }
}
