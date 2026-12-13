using P11;
using UnityEngine;

namespace FP
{
    /// <summary>
    /// Interaksi: ambil senter dari rak dinding (dekat pintu gudang) dengan tombol E.
    /// Feedback: senter di rak hilang dan muncul di tangan avatar, senter langsung menyala (kedip singkat),
    /// bunyi klik, pesan di layar, dan status "Senter" di HUD. Setelah itu L menyalakan / mematikan senter.
    /// </summary>
    public class FlashlightPickup : Interactable
    {
        [SerializeField] PlayerFlashlight target;
        [Tooltip("Model senter di rak (disembunyikan setelah diambil).")]
        [SerializeField] GameObject rackModel;
        [Tooltip("Lampu kecil penanda di rak agar senter mudah ditemukan dalam gelap.")]
        [SerializeField] Light markerLight;

        bool taken;

        public override string Prompt => "Ambil senter";

        public void Configure(string label, PlayerFlashlight player, GameObject model, Light marker)
        {
            displayName = label; target = player; rackModel = model; markerLight = marker;
        }

        void Awake()
        {
            if (target == null) target = FindAnyObjectByType<PlayerFlashlight>();
        }

        public override void Interact(PlayerInteractor by)
        {
            if (taken || target == null) return;
            taken = true;
            target.Give();
            if (rackModel != null) rackModel.SetActive(false);
            if (markerLight != null) markerLight.enabled = false;
            // collider ikut dimatikan agar prompt "Ambil senter" tidak muncul lagi
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            P11HUD.Message("Senter diambil. Tekan L untuk menyalakan / mematikan.");
        }
    }
}
