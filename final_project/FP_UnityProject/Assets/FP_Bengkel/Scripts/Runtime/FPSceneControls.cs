using P11;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace FP
{
    /// <summary>
    /// Kontrol tingkat scene Final Project (pengganti SceneControls P11):
    ///  N = Siang/Malam runtime (lightmap ditukar, scene TIDAK dimuat ulang)
    ///  O = profil grafis SEBELUM/SESUDAH/HIGH  B = benchmark 10 detik
    ///  L = senter (setelah diambil dari rak dekat pintu gudang)
    ///  F = statistik rendering                  P = post-processing ON/OFF
    ///  H = HUD                                  Esc / klik = lepas / kunci kursor
    /// </summary>
    public class FPSceneControls : MonoBehaviour
    {
        [SerializeField] Camera[] cameras = new Camera[0];
        [SerializeField] bool postProcessingOn = true;
        [SerializeField] CameraShotDirector director;
        [SerializeField] DayNightController dayNight;
        [SerializeField] OptimizationToggle optimization;
        [SerializeField] FPBenchmark benchmark;
        [SerializeField] FPStatsOverlay stats;
        [SerializeField] GameBotActivator activator;
        PlayerFlashlight flashlight;
        GameBotMission mission;
        PartScanner scanner;

        public const string HelpText =
            "<b>KONTROL</b>\n" +
            "W A S D : bergerak      Shift : lari      Space : lompat\n" +
            "Mouse   : arah pandang\n" +
            "V       : kamera orang ketiga / pertama\n" +
            "E       : interaksi (petunjuk muncul di tengah layar)\n" +
            "L       : senter ON / OFF (ambil dulu di rak dekat pintu gudang)\n" +
            "G       : jatuhkan pemindai part (ambil di meja kerja)\n" +
            "F7      : [demo] semua part GameBot ditemukan\n" +
            "N       : ganti suasana Siang / Malam\n" +
            "C       : ganti sudut kamera (showcase)\n" +
            "P       : post-processing ON / OFF\n" +
            "O       : profil grafis SEBELUM / SESUDAH / HIGH\n" +
            "B       : benchmark 10 detik (hasil ke CSV)\n" +
            "F       : statistik rendering\n" +
            "H       : sembunyikan / tampilkan HUD\n" +
            "Esc     : lepas kursor  (klik = kunci lagi)";

        public void Configure(Camera[] allCameras, CameraShotDirector shotDirector, DayNightController dn, OptimizationToggle opt,
                              FPBenchmark bench, FPStatsOverlay overlay, GameBotActivator act)
        {
            cameras = allCameras; director = shotDirector; dayNight = dn; optimization = opt;
            benchmark = bench; stats = overlay; activator = act;
        }

        void Start()
        {
            LockCursor(true);
            ApplyPostProcessing();
            P11HUD.SetHelpText(HelpText);
            P11HUD.SetStatusProvider(Status);
            flashlight = FindAnyObjectByType<PlayerFlashlight>();
            mission = FindAnyObjectByType<GameBotMission>();
            scanner = FindAnyObjectByType<PartScanner>();
        }

        void Update()
        {
            if (P11Input.Pressed(P11Key.ReleaseCursor)) LockCursor(false);
            else if (Cursor.lockState != CursorLockMode.Locked && P11Input.MouseLeftPressed()) LockCursor(true);
            if (benchmark != null && benchmark.IsRunning) return;   // jangan ubah kondisi saat mengukur

            if (P11Input.Pressed(P11Key.TogglePostProcess))
            {
                postProcessingOn = !postProcessingOn;
                ApplyPostProcessing();
                P11HUD.Message("Post-processing " + (postProcessingOn ? "ON" : "OFF"));
            }
            if (P11Input.Pressed(P11Key.ToggleHelp)) P11HUD.ToggleHelp();
            if (P11Input.Pressed(P11Key.SwitchLighting) && dayNight != null) dayNight.Toggle();
            if (FPInput.Pressed(FPKey.ToggleOptimization) && optimization != null) optimization.Toggle();
            if (FPInput.Pressed(FPKey.ToggleStats) && stats != null) stats.Toggle();
        }

        void ApplyPostProcessing()
        {
            foreach (var cam in cameras)
            {
                if (cam == null) continue;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = postProcessingOn;
            }
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        string Status()
        {
            return "<b>Suasana:</b> " + (dayNight != null ? dayNight.Label : "-") +
                   "\n<b>Grafis:</b> " + (optimization != null ? optimization.Label : "-") +
                   (mission != null ? "\n<b>Misi:</b> " + mission.StatusLabel : "") +
                   (scanner != null && scanner.StatusLabel != null ? "\n<b>Pemindai:</b> " + scanner.StatusLabel : "") +
                   (flashlight != null ? "\n<b>Senter:</b> " + flashlight.StatusLabel : "") +
                   "\n<b>GameBot:</b> " + (activator != null && activator.IsActive ? "AKTIF" : "standby") +
                   "\n<b>Post-processing:</b> " + (postProcessingOn ? "ON" : "OFF") +
                   "\n<b>Kamera:</b> " + (director != null ? director.CurrentLabel : "-") +
                   "\n<b>FPS:</b> " + Mathf.RoundToInt(1f / Mathf.Max(0.0001f, Time.smoothDeltaTime));
        }
    }
}
