using P11;
using UnityEngine;

namespace FP
{
    /// <summary>
    /// Pemindai part (dipegang tangan kiri avatar). Setelah diambil dari meja kerja, pemindai berbunyi "bip" makin cepat dan
    /// makin tinggi saat player mendekati part GameBot yang belum ditemukan (hot / cold), LED berubah hijau -> merah, dan HUD
    /// menampilkan kekuatan sinyal. G = jatuhkan pemindai di depan player (bisa diambil lagi dengan E).
    /// </summary>
    public class PartScanner : MonoBehaviour
    {
        [SerializeField] GameObject heldModel;
        [SerializeField] Renderer led;
        [SerializeField] ScannerPickup worldPickup;
        [SerializeField] GameBotMission mission;
        [SerializeField] float range = 14f;
        [SerializeField] AudioSource audioSource;

        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        bool held;
        float nextBeep, ledPulse, lastDistance = -1f;
        Material ledMaterial;
        AudioClip beep;
        FPBenchmark benchmark;

        public bool IsHeld => held;

        public string StatusLabel
        {
            get
            {
                if (!held) return null;
                if (mission == null || lastDistance < 0f) return "tidak ada sinyal (semua part ditemukan?)  [G = jatuhkan]";
                if (lastDistance > range) return "sinyal lemah  [G = jatuhkan]";
                int bars = Mathf.Clamp(5 - Mathf.FloorToInt(lastDistance / range * 5f), 1, 5);
                return new string('|', bars * 2) + new string('.', (5 - bars) * 2) + "  ~" + lastDistance.ToString("0.0") + " m  [G = jatuhkan]";
            }
        }

        public void Configure(GameObject held, Renderer ledRenderer, ScannerPickup pickup, GameBotMission owner)
        {
            heldModel = held; led = ledRenderer; worldPickup = pickup; mission = owner;
        }

        void Awake()
        {
            if (mission == null) mission = FindAnyObjectByType<GameBotMission>();
            if (led != null) ledMaterial = led.material;
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;            // bunyi alat di tangan player
            }
            beep = MakeBeep();
            benchmark = FindAnyObjectByType<FPBenchmark>();
            if (heldModel != null) heldModel.SetActive(false);
        }

        public void PickUp()
        {
            held = true;
            if (heldModel != null) heldModel.SetActive(true);
            nextBeep = Time.time + 0.3f;
            P11HUD.Message("Pemindai diambil. Ikuti bunyi bip: makin cepat = makin dekat dengan part.  G = jatuhkan.");
        }

        void Drop()
        {
            held = false;
            if (heldModel != null) heldModel.SetActive(false);
            if (worldPickup != null)
            {
                Vector3 p = transform.position + transform.forward * 0.8f + Vector3.up * 1.2f;
                if (Physics.Raycast(p, Vector3.down, out RaycastHit hit, 3f, ~(1 << 2), QueryTriggerInteraction.Ignore)) p = hit.point;
                else p.y = transform.position.y;
                worldPickup.DropAt(p, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            }
            P11HUD.Message("Pemindai dijatuhkan.");
        }

        void Update()
        {
            if (!held) return;
            if (FPInput.Pressed(FPKey.DropScanner)) { Drop(); return; }

            Vector3 origin = transform.position + Vector3.up;
            lastDistance = mission != null && mission.NearestMissing(origin, out _, out float d) ? d : -1f;
            bool muted = benchmark != null && benchmark.IsRunning;

            float closeness = lastDistance >= 0f ? Mathf.Clamp01(1f - lastDistance / range) : 0f;
            if (!muted && lastDistance >= 0f && lastDistance <= range && Time.time >= nextBeep)
            {
                audioSource.pitch = Mathf.Lerp(0.8f, 1.8f, closeness);
                audioSource.PlayOneShot(beep, 0.35f);
                nextBeep = Time.time + Mathf.Lerp(1.3f, 0.09f, closeness * closeness);
                ledPulse = 1f;
            }
            ledPulse = Mathf.MoveTowards(ledPulse, 0f, Time.deltaTime * 6f);
            if (ledMaterial != null)
            {
                Color c = Color.Lerp(new Color(0.1f, 1f, 0.3f), new Color(1f, 0.15f, 0.1f), closeness);
                ledMaterial.EnableKeyword("_EMISSION");
                ledMaterial.SetColor(EmissionColorId, c * (0.4f + ledPulse * 3.5f));
            }
        }

        static AudioClip MakeBeep()
        {
            const int rate = 44100;
            int n = (int)(rate * 0.07f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Min(1f, i / 200f) * Mathf.Clamp01((n - i) / 600f);
                data[i] = Mathf.Sin(2f * Mathf.PI * 1500f * t) * 0.6f * env;
            }
            var clip = AudioClip.Create("FP_ScannerBeep", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
