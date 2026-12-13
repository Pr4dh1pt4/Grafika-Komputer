using UnityEngine;

namespace P11
{
    /// <summary>
    /// Raycast dari tengah layar. Jika mengenai Interactable dalam jarak
    /// interactDistance, tampilkan petunjuk "[E] ..." dan jalankan interaksi saat E ditekan.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] Camera viewCamera;
        [Tooltip("Jarak maksimum interaksi (meter). Eksperimen: 2 vs 4.")]
        [SerializeField, Range(0.5f, 8f)] float interactDistance = 3f;
        [SerializeField] LayerMask interactMask = ~(1 << 2);   // tanpa layer Ignore Raycast (player & avatar)
        [Tooltip("Kepala player. Di third-person jarak kamera ke kepala ditambahkan ke jarak interaksi.")]
        [SerializeField] Transform reachOrigin;

        Interactable current;

        public Interactable Current => current;
        public float InteractDistance => interactDistance;

        public void Configure(Camera cam)
        {
            viewCamera = cam;
        }

        public void ConfigureReach(Transform head)
        {
            reachOrigin = head;
        }

        void Awake()
        {
            if (viewCamera == null) viewCamera = Camera.main;
        }

        void OnDisable()
        {
            current = null;
            P11HUD.SetPrompt(null);
        }

        void Update()
        {
            if (viewCamera == null) return;
            current = null;
            Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            float reach = interactDistance + (reachOrigin != null ? Vector3.Distance(ray.origin, reachOrigin.position) : 0f);
            if (Physics.Raycast(ray, out RaycastHit hit, reach, interactMask, QueryTriggerInteraction.Ignore))
                current = hit.collider.GetComponentInParent<Interactable>();

            P11HUD.SetPrompt(current != null ? "[E]  " + current.Prompt : null);

            if (current != null && P11Input.Pressed(P11Key.Interact))
                current.Interact(this);
        }
    }
}
