using P11;
using UnityEngine;

namespace FP
{
    /// <summary>
    /// Senter genggam player. Setelah diambil (FlashlightPickup), tombol L menyalakan / mematikan senter.
    /// Spot light selalu mengarah ke arah pandang kamera, baik orang ketiga (dari tangan avatar) maupun
    /// orang pertama (sedikit di kanan-bawah kamera), sehingga gudang yang gelap bisa diterangi.
    /// Lampu bertipe Realtime: tidak memengaruhi lightmap (sesuai catatan tugas).
    /// Saat benchmark berjalan senter dimatikan sementara agar kondisi pengukuran tetap sama.
    /// </summary>
    public class PlayerFlashlight : MonoBehaviour
    {
        [SerializeField] Light spot;
        [Tooltip("Model senter di tangan avatar (disembunyikan sebelum diambil).")]
        [SerializeField] GameObject handModel;
        [Tooltip("Renderer lensa: emission menyala saat senter ON.")]
        [SerializeField] Renderer lens;
        [SerializeField] Transform viewCamera;
        [SerializeField] FirstPersonController controller;
        [SerializeField] bool hasFlashlight;
        [SerializeField] bool isOn;
        [SerializeField, ColorUsage(false, true)] Color lensOnColor = new Color(4f, 3.8f, 3.2f);

        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        Material lensMaterial;
        FPBenchmark benchmark;
        float baseIntensity;
        float flickerUntil;

        public bool HasFlashlight => hasFlashlight;
        public bool IsOn => isOn;
        public string StatusLabel => !hasFlashlight ? "belum diambil (rak dekat pintu gudang)" : isOn ? "ON  (L)" : "OFF  (L)";

        public void Configure(Light light, GameObject held, Renderer lensRenderer, Transform cam, FirstPersonController fpc)
        {
            spot = light; handModel = held; lens = lensRenderer; viewCamera = cam; controller = fpc;
        }

        void Awake()
        {
            if (viewCamera == null && Camera.main != null) viewCamera = Camera.main.transform;
            if (controller == null) controller = GetComponent<FirstPersonController>();
            if (lens != null) lensMaterial = lens.material;          // salinan per renderer
            benchmark = FindAnyObjectByType<FPBenchmark>();
            if (spot != null) baseIntensity = spot.intensity;
            Apply();
        }

        /// <summary>Dipanggil FlashlightPickup saat player mengambil senter.</summary>
        public void Give()
        {
            hasFlashlight = true;
            SetOn(true);
        }

        public void SetOn(bool on)
        {
            isOn = on && hasFlashlight;
            flickerUntil = isOn ? Time.time + 0.25f : 0f;
            Apply();
            if (FPAudio.Click != null) AudioSource.PlayClipAtPoint(FPAudio.Click, transform.position + Vector3.up * 1.4f, 0.6f);
        }

        void Update()
        {
            if (hasFlashlight && FPInput.Pressed(FPKey.ToggleFlashlight) && (benchmark == null || !benchmark.IsRunning))
            {
                SetOn(!isOn);
                P11HUD.Message("Senter: " + (isOn ? "ON" : "OFF"));
            }
            if (spot == null) return;
            bool lit = isOn && (benchmark == null || !benchmark.IsRunning);
            spot.enabled = lit;
            // kedip singkat saat dinyalakan (umpan balik visual)
            if (lit) spot.intensity = Time.time < flickerUntil ? baseIntensity * (Mathf.PerlinNoise(Time.time * 40f, 0f) > 0.45f ? 1f : 0.15f) : baseIntensity;
        }

        void LateUpdate()
        {
            if (spot == null || viewCamera == null) return;
            Vector3 origin;
            bool thirdPerson = controller != null && controller.IsThirdPerson;
            if (thirdPerson && handModel != null) origin = handModel.transform.position + handModel.transform.forward * 0.12f;
            else origin = viewCamera.position + viewCamera.right * 0.18f - viewCamera.up * 0.15f;
            // arahkan ke titik yang dilihat kamera (agar berkas cahaya jatuh di tengah layar)
            Vector3 aim = viewCamera.position + viewCamera.forward * 12f;
            if (Physics.Raycast(viewCamera.position, viewCamera.forward, out RaycastHit hit, 12f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                aim = hit.point;
            Vector3 dir = aim - origin;
            if (dir.sqrMagnitude < 0.01f) dir = viewCamera.forward;
            spot.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(dir.normalized, Vector3.up));
        }

        void Apply()
        {
            if (handModel != null) handModel.SetActive(hasFlashlight);
            if (spot != null) spot.enabled = isOn;
            if (lensMaterial != null)
            {
                lensMaterial.EnableKeyword("_EMISSION");
                lensMaterial.SetColor(EmissionColorId, isOn ? lensOnColor : Color.black);
            }
        }
    }
}
