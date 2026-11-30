using UnityEngine;

namespace P11
{
    /// <summary>
    /// Interaksi 2: membuka / menutup pintu gudang.
    /// Pintu berputar pada engsel (hinge) - pivot engsel ada di tepi pintu, bukan di
    /// tengah, sehingga pintu berayun dengan benar. Collider ikut bergerak sehingga
    /// pintu tertutup menghalangi player.
    /// </summary>
    public class DoorInteract : Interactable
    {
        [SerializeField] Transform hinge;
        [Tooltip("Sudut buka pintu (derajat). Negatif = membuka ke arah sebaliknya.")]
        [SerializeField, Range(-170f, 170f)] float openAngle = -100f;
        [Tooltip("Kecepatan putar pintu (derajat/detik).")]
        [SerializeField, Range(30f, 720f)] float rotateSpeed = 160f;
        [SerializeField] bool isOpen = false;

        float closedYaw;
        float currentOffset;

        public override string Prompt => isOpen ? "Tutup pintu " + displayName : "Buka pintu " + displayName;

        public void Configure(string label, Transform hingeTransform, float angle)
        {
            displayName = label;
            hinge = hingeTransform;
            openAngle = angle;
        }

        void Awake()
        {
            if (hinge == null) hinge = transform;
            closedYaw = hinge.localEulerAngles.y;
            currentOffset = isOpen ? openAngle : 0f;
            ApplyRotation();
        }

        public override void Interact(PlayerInteractor by)
        {
            isOpen = !isOpen;
            P11HUD.Message("Pintu " + displayName + (isOpen ? " dibuka" : " ditutup"));
        }

        void Update()
        {
            float target = isOpen ? openAngle : 0f;
            if (Mathf.Approximately(currentOffset, target)) return;
            currentOffset = Mathf.MoveTowards(currentOffset, target, rotateSpeed * Time.deltaTime);
            ApplyRotation();
        }

        void ApplyRotation()
        {
            Vector3 e = hinge.localEulerAngles;
            hinge.localRotation = Quaternion.Euler(e.x, closedYaw + currentOffset, e.z);
        }
    }
}
