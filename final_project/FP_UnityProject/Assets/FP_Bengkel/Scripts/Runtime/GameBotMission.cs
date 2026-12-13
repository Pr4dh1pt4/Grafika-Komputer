using System.Collections;
using System.Text;
using P11;
using UnityEngine;

namespace FP
{
    /// <summary>
    /// Misi Final Project: GameBot belum lengkap. Dari 4 part, hanya Chip AI yang sudah terpasang; player harus menemukan
    /// 3 part lain (gudang yang gelap & halaman belakang), memasangnya lewat konsol, lalu menyelesaikan KALIBRASI
    /// (mini-game timing) sebelum GameBot bisa diaktifkan.
    ///
    /// Alur konsol:  part kurang  ->  "Pasang part"  ->  "Kalibrasi" (3x tepat di zona hijau)  ->  GameBotActivator.Activate
    /// F7 (demo / presentasi): semua part dianggap ditemukan. Benchmark memakai ForceComplete() agar tetap bisa mengukur.
    /// </summary>
    public class GameBotMission : MonoBehaviour
    {
        public enum State { Mencari, SiapPasang, Kalibrasi, Selesai }

        [SerializeField] string[] partNames = { "Chip AI", "Sel Baterai", "Modul Sensor", "Servo Aktuator" };
        [Tooltip("Visual part di badan GameBot (indeks sama dengan partNames). Indeks 0 sudah terpasang sejak awal.")]
        [SerializeField] GameObject[] installedVisuals = new GameObject[0];
        [SerializeField] RobotPartPickup[] pickups = new RobotPartPickup[0];
        [SerializeField] GameBotActivator activator;
        [SerializeField] ParticleSystem installBurst;
        [SerializeField] AudioSource audioSource;

        [Header("Kalibrasi")]
        [SerializeField, Range(1, 5)] int calibrationRounds = 3;
        [SerializeField] float[] zoneWidths = { 0.24f, 0.18f, 0.13f };
        [SerializeField] float[] needleSpeeds = { 0.55f, 0.75f, 0.95f };

        bool[] collected;
        State state = State.Mencari;
        bool calibrating, installing;
        int startFrame;
        int round;
        float needle, zoneCenter, zoneWidth, needleSpeed, flashUntil;
        Color flashColor;
        FirstPersonController controller;
        PlayerInteractor interactor;
        GUIStyle titleStyle, textStyle;
        Texture2D white;

        public State CurrentState => state;
        public bool IsComplete => state == State.Selesai;
        public bool IsCalibrating => calibrating;
        public int PartCount => partNames.Length;
        public int CollectedCount { get { int n = 0; foreach (var c in collected) if (c) n++; return n; } }

        public void Configure(GameObject[] visuals, RobotPartPickup[] parts, GameBotActivator act, ParticleSystem burst, AudioSource audio)
        {
            installedVisuals = visuals; pickups = parts; activator = act; installBurst = burst; audioSource = audio;
        }

        void Awake()
        {
            collected = new bool[partNames.Length];
            collected[0] = true;                                    // Chip AI sudah terpasang
            for (int i = 0; i < installedVisuals.Length; i++)
                if (installedVisuals[i] != null) installedVisuals[i].SetActive(i == 0);
            controller = FindAnyObjectByType<FirstPersonController>();
            interactor = FindAnyObjectByType<PlayerInteractor>();
        }

        // ------------------------------------------------------------------ part
        /// <summary>Dipanggil RobotPartPickup saat player mengambil part.</summary>
        public void Collect(int index)
        {
            if (index <= 0 || index >= collected.Length || collected[index]) return;
            collected[index] = true;
            int n = CollectedCount;
            P11HUD.Message(partNames[index] + " ditemukan!  (" + n + "/" + PartCount + ")" +
                           (n == PartCount ? "  Kembali ke konsol untuk memasang part." : ""));
            if (n == PartCount && state == State.Mencari) state = State.SiapPasang;
        }

        public bool IsCollected(int index) => collected != null && index >= 0 && index < collected.Length && collected[index];

        /// <summary>Daftar part yang belum ditemukan (dipakai HUD & pemindai).</summary>
        public string MissingList()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < partNames.Length; i++)
                if (!collected[i]) sb.Append(sb.Length > 0 ? ", " : "").Append(partNames[i]);
            return sb.ToString();
        }

        public string StatusLabel
        {
            get
            {
                switch (state)
                {
                    case State.Mencari: return "Part " + CollectedCount + "/" + PartCount + "  (cari: " + MissingList() + ")";
                    case State.SiapPasang: return "Semua part ditemukan - pasang di konsol";
                    case State.Kalibrasi: return installing ? "Memasang part..." : "Part terpasang - kalibrasi di konsol";
                    default: return "GameBot siap";
                }
            }
        }

        // ------------------------------------------------------------------ konsol
        public string ConsolePrompt
        {
            get
            {
                switch (state)
                {
                    case State.Mencari: return "GameBot belum lengkap (part " + CollectedCount + "/" + PartCount + ")";
                    case State.SiapPasang: return installing ? "Memasang part..." : "Pasang 3 part ke GameBot";
                    case State.Kalibrasi: return calibrating ? "Kalibrasi berjalan..." : "Kalibrasi GameBot";
                    default: return "Aktifkan GameBot";
                }
            }
        }

        /// <summary>Dipanggil GameBotActivator selama misi belum selesai.</summary>
        public void HandleConsole()
        {
            if (calibrating || installing) return;
            switch (state)
            {
                case State.Mencari:
                    Play(FPAudio.Zap, 0.4f);
                    P11HUD.Message("GameBot belum lengkap. Cari: " + MissingList() + ".  Pemindai ada di meja kerja.");
                    break;
                case State.SiapPasang:
                    StartCoroutine(Install());
                    break;
                case State.Kalibrasi:
                    StartCalibration();
                    break;
            }
        }

        IEnumerator Install()
        {
            installing = true;            // cegah dipanggil dua kali
            P11HUD.Message("Memasang part ke GameBot...");
            for (int i = 1; i < installedVisuals.Length; i++)
            {
                yield return new WaitForSeconds(0.45f);
                if (installedVisuals[i] != null)
                {
                    installedVisuals[i].SetActive(true);
                    if (installBurst != null)
                    {
                        installBurst.transform.position = installedVisuals[i].transform.position;
                        installBurst.Play(true);
                    }
                }
                Play(FPAudio.Click, 0.9f);
                P11HUD.Message(partNames[i] + " terpasang");
            }
            yield return new WaitForSeconds(0.4f);
            installing = false;
            state = State.Kalibrasi;
            P11HUD.Message("Semua part terpasang. Tekan E di konsol untuk KALIBRASI.");
        }

        // ------------------------------------------------------------------ kalibrasi (mini-game timing)
        void StartCalibration()
        {
            calibrating = true;
            startFrame = Time.frameCount;
            round = 0;
            NextRound();
            if (controller != null) controller.SetControlEnabled(false);
            if (interactor != null) interactor.enabled = false;       // tombol E hanya untuk mini-game
            Play(FPAudio.Click, 0.8f);
        }

        void NextRound()
        {
            int r = Mathf.Min(round, zoneWidths.Length - 1);
            zoneWidth = zoneWidths[r];
            needleSpeed = needleSpeeds[Mathf.Min(round, needleSpeeds.Length - 1)];
            zoneCenter = Random.Range(0.2f, 0.8f);
            needle = Random.value < 0.5f ? 0f : 1f;
        }

        void EndCalibration(bool success)
        {
            calibrating = false;
            if (controller != null) controller.SetControlEnabled(true);
            if (interactor != null) interactor.enabled = true;
            if (success)
            {
                state = State.Selesai;
                P11HUD.Message("Kalibrasi BERHASIL - GameBot menyala!");
                if (activator != null) activator.ActivateNow();
            }
            else P11HUD.Message("Kalibrasi dibatalkan. Tekan E di konsol untuk mencoba lagi.");
        }

        void Update()
        {
            if (FPInput.Pressed(FPKey.DemoAllParts) && state == State.Mencari) DemoCollectAll();
            if (!calibrating) return;

            // jarum bergerak bolak-balik (ping-pong) di bar 0..1
            needle = Mathf.PingPong(Time.time * needleSpeed * 2f, 1f);
            if (P11Input.Pressed(P11Key.ReleaseCursor)) { EndCalibration(false); return; }
            if (Time.frameCount == startFrame || !P11Input.Pressed(P11Key.Interact)) return;   // E yang memulai tidak dihitung

            if (Mathf.Abs(needle - zoneCenter) <= zoneWidth / 2f)
            {
                round++;
                Flash(new Color(0.2f, 1f, 0.4f));
                Play(FPAudio.Click, 1f);
                if (round >= calibrationRounds) { EndCalibration(true); return; }
                NextRound();
            }
            else
            {
                round = Mathf.Max(0, round - 1);
                Flash(new Color(1f, 0.25f, 0.15f));
                Play(FPAudio.Zap, 0.8f);
                if (installBurst != null && activator != null)
                {
                    installBurst.transform.position = activator.transform.position + Vector3.up * 1.1f;
                    installBurst.Play(true);
                }
                P11HUD.Message("Meleset! Percikan listrik - progres kalibrasi turun.");
                NextRound();
            }
        }

        void Flash(Color c) { flashColor = c; flashUntil = Time.time + 0.25f; }

        void OnGUI()
        {
            if (!calibrating) return;
            if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                titleStyle.normal.textColor = new Color(0.6f, 1f, 1f);
                textStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, richText = true };
                textStyle.normal.textColor = Color.white;
            }
            float s = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            float w = Screen.width / s;
            float cx = w / 2f, top = 640f;
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(cx - 460, top - 110, 920, 260), white);
            GUI.color = old;
            GUI.Label(new Rect(cx - 460, top - 100, 920, 44), "KALIBRASI GAMEBOT  " + round + " / " + calibrationRounds, titleStyle);
            // bar
            Rect bar = new Rect(cx - 400, top, 800, 44);
            GUI.color = new Color(0.15f, 0.18f, 0.22f, 1f); GUI.DrawTexture(bar, white);
            GUI.color = new Color(0.15f, 0.85f, 0.35f, 0.9f);
            GUI.DrawTexture(new Rect(bar.x + (zoneCenter - zoneWidth / 2f) * bar.width, bar.y, zoneWidth * bar.width, bar.height), white);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(bar.x + needle * bar.width - 3, bar.y - 10, 6, bar.height + 20), white);
            if (Time.time < flashUntil) { GUI.color = new Color(flashColor.r, flashColor.g, flashColor.b, 0.35f); GUI.DrawTexture(bar, white); }
            GUI.color = old;
            GUI.Label(new Rect(cx - 460, top + 60, 920, 70),
                "Tekan <b>E</b> saat jarum berada di <color=#4f4>zona hijau</color>.  Meleset = percikan listrik.\n<size=16>Esc = batal</size>", textStyle);
        }

        // ------------------------------------------------------------------ demo & benchmark
        /// <summary>F7: semua part dianggap ditemukan (untuk presentasi / video).</summary>
        public void DemoCollectAll()
        {
            for (int i = 0; i < collected.Length; i++) collected[i] = true;
            foreach (var p in pickups) if (p != null) p.Hide();
            state = State.SiapPasang;
            P11HUD.Message("[Demo] Semua part ditemukan. Pasang di konsol.");
        }

        /// <summary>Selesaikan misi tanpa interaksi (benchmark / screenshot otomatis).</summary>
        public void ForceComplete()
        {
            if (calibrating) EndCalibration(false);
            for (int i = 0; i < collected.Length; i++) collected[i] = true;
            foreach (var p in pickups) if (p != null) p.Hide();
            foreach (var v in installedVisuals) if (v != null) v.SetActive(true);
            state = State.Selesai;
        }

        /// <summary>Posisi part yang belum ditemukan (untuk pemindai).</summary>
        public bool NearestMissing(Vector3 from, out Vector3 pos, out float distance)
        {
            pos = Vector3.zero; distance = float.MaxValue;
            bool any = false;
            foreach (var p in pickups)
            {
                if (p == null || IsCollected(p.Index) || !p.gameObject.activeInHierarchy) continue;
                float d = Vector3.Distance(from, p.transform.position);
                if (d < distance) { distance = d; pos = p.transform.position; any = true; }
            }
            return any;
        }

        void Play(AudioClip clip, float volume)
        {
            if (clip == null) return;
            if (audioSource != null) audioSource.PlayOneShot(clip, volume);
            else AudioSource.PlayClipAtPoint(clip, transform.position, volume);
        }
    }
}
