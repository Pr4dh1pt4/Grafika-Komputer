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
        [SerializeField] LayerMask interactMask = ~0;

        Interactable current;

        public Interactable Current => current;
        public float InteractDistance => interactDistance;

        public void Configure(Camera cam)
        {
            viewCamera = cam;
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
            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactMask, QueryTriggerInteraction.Ignore))
                current = hit.collider.GetComponentInParent<Interactable>();

            P11HUD.SetPrompt(current != null ? "[E]  " + current.Prompt : null);

            if (current != null && P11Input.Pressed(P11Key.Interact))
                current.Interact(this);
        }
    }
}
