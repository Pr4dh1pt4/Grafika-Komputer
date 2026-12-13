using P11;
using UnityEngine;

namespace FP
{
    /// <summary>Pemindai part di dunia (awalnya di meja kerja). E = ambil; setelah dijatuhkan (G) bisa diambil lagi.</summary>
    public class ScannerPickup : Interactable
    {
        [SerializeField] PartScanner scanner;
        [SerializeField] GameObject model;

        public override string Prompt => "Ambil pemindai part";

        public void Configure(string label, PartScanner owner, GameObject visual)
        {
            displayName = label; scanner = owner; model = visual;
        }

        void Awake()
        {
            if (scanner == null) scanner = FindAnyObjectByType<PartScanner>();
        }

        public override void Interact(PlayerInteractor by)
        {
            if (scanner == null || scanner.IsHeld) return;
            SetVisible(false);
            if (FPAudio.Click != null) AudioSource.PlayClipAtPoint(FPAudio.Click, transform.position, 0.8f);
            scanner.PickUp();
        }

        public void DropAt(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            SetVisible(true);
        }

        void SetVisible(bool on)
        {
            if (model != null) model.SetActive(on);
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = on;
        }
    }
}
