using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using P11;
using UnityEngine;

namespace FP
{
    /// <summary>
    /// Tombol B: benchmark terstandar untuk perbandingan sebelum-sesudah optimasi.
    /// Kondisi dibuat SAMA setiap kali:
    ///   - kamera "Shot Benchmark" (posisi & arah tetap), HUD disembunyikan
    ///   - suasana Malam (lampu terbanyak) dan GameBot aktif (hologram + VFX berjalan)
    ///   - pemanasan 2 detik, lalu pengukuran 10 detik
    /// Hasil: FPS rata-rata, frame time rata-rata, 1% low, frame time CPU/GPU (FrameTimingManager),
    /// batches, SetPass, draw call, segitiga, shadow caster, memori tekstur. Disimpan ke CSV dan
    /// screenshot (untuk membandingkan dampak visual).
    /// </summary>
    public class FPBenchmark : MonoBehaviour
    {
        [SerializeField] CameraShotDirector director;
        [SerializeField] int benchmarkShot = -1;
        [SerializeField] DayNightController dayNight;
        [SerializeField] GameBotActivator activator;
        [SerializeField] OptimizationToggle optimization;
        [SerializeField, Range(0f, 10f)] float warmupSeconds = 2f;
        [SerializeField, Range(3f, 60f)] float measureSeconds = 10f;
        [SerializeField] bool forceNight = true;
        [SerializeField] bool forceGameBotActive = true;

        bool running;
        string report;
        float reportUntil;
        GUIStyle style, runningStyle;

        public bool IsRunning => running;

        public void Configure(CameraShotDirector shotDirector, int shotIndex, DayNightController dn, GameBotActivator act, OptimizationToggle opt)
        {
            director = shotDirector; benchmarkShot = shotIndex; dayNight = dn; activator = act; optimization = opt;
        }

        void Update()
        {
            if (!running && FPInput.Pressed(FPKey.RunBenchmark)) StartCoroutine(Run());
        }

        // ------------------------------------------------------------------ mode otomatis (argumen .exe)
        //   GameBotLab.exe -fpautobench [n]  : n x SEBELUM, n x SESUDAH optimasi, lalu n x HIGH (default 3), lalu keluar
        //   GameBotLab.exe -fpshots <folder> : screenshot semua shot kamera Siang & Malam, lalu keluar
        // Hasil benchmark masuk FP_benchmark.csv di samping .exe (sama seperti tombol B).
        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-fpautobench");
            if (i >= 0)
            {
                int n = 3;
                if (i + 1 < args.Length) int.TryParse(args[i + 1], out n);
                StartCoroutine(AutoBenchmark(Mathf.Clamp(n, 1, 10)));
                return;
            }
            i = Array.IndexOf(args, "-fpshots");
            if (i >= 0)
            {
                string dir = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1]
                    : Path.GetFullPath(Path.Combine(Application.dataPath, "..", "screenshots"));
                StartCoroutine(AutoScreenshots(dir));
                return;
            }
            i = Array.IndexOf(args, "-fpfeatures");
            if (i >= 0)
            {
                string dir = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1]
                    : Path.GetFullPath(Path.Combine(Application.dataPath, "..", "screenshots"));
                StartCoroutine(AutoFeatureShots(dir));
            }
        }

        // ------------------------------------------------------------------ screenshot fitur (dokumentasi laporan)
        //   GameBotLab.exe -fpfeatures <folder> : menjalankan alur fitur secara otomatis lalu memotretnya:
        //   pemindai di halaman, gudang gelap vs senter, part terpasang, mini-game kalibrasi, GameBot melambai,
        //   dan latar sekeliling dari udara (Siang & Malam). Dijalankan terpisah dari -fpshots karena misi
        //   harus dimulai dari kondisi awal (belum selesai).
        IEnumerator AutoFeatureShots(string dir)
        {
            Directory.CreateDirectory(dir);
            P11HUD.SetVisible(false);
            yield return new WaitForSecondsRealtime(3f);
            if (optimization != null) optimization.Apply(false);
            var mission = FindAnyObjectByType<GameBotMission>();

            // 1. Siang - pemindai dipegang, part berdenyut di pojok halaman belakang
            var scannerPickup = FindAnyObjectByType<ScannerPickup>();
            if (scannerPickup != null) scannerPickup.Interact(null);
            director.Select(-1);
            yield return PoseAndShoot(dir, new Vector3(14.6f, 0f, -3.6f), 134f, "fitur_pemindai_halaman");

            // 2. Malam - gudang dengan lampu gudang dimatikan: tanpa senter lalu dengan senter
            if (dayNight != null && !dayNight.IsNight)
            {
                dayNight.SetNight(true);
                while (dayNight.IsBusy) yield return null;
            }
            var storeSwitch = FindSwitch("Lampu gudang");
            if (storeSwitch != null && storeSwitch.IsOn) storeSwitch.Interact(null);
            director.Select(-1);
            yield return PoseAndShoot(dir, new Vector3(-8.2f, 0f, -0.2f), -63f, "fitur_gudang_gelap");
            var flashPickup = FindAnyObjectByType<FlashlightPickup>();
            if (flashPickup != null) flashPickup.Interact(null);
            yield return new WaitForSecondsRealtime(0.5f);                  // kedip awal senter selesai
            yield return PoseAndShoot(dir, new Vector3(-8.2f, 0f, -0.2f), -63f, "fitur_senter_gudang");
            var flashlight = FindAnyObjectByType<PlayerFlashlight>();
            if (flashlight != null) flashlight.SetOn(false);
            if (storeSwitch != null && !storeSwitch.IsOn) storeSwitch.Interact(null);

            // 3. Pasang part (F7 demo: semua part ditemukan) lalu mini-game kalibrasi
            if (mission != null && activator != null)
            {
                mission.DemoCollectAll();
                activator.Interact(null);                                   // konsol: pasang part
                float timeout = Time.realtimeSinceStartup + 10f;
                while (mission.CurrentState != GameBotMission.State.Kalibrasi && Time.realtimeSinceStartup < timeout) yield return null;
                director.Select(1);                                         // close-up GameBot
                yield return new WaitForSecondsRealtime(1.5f);
                Shoot(dir, "fitur_part_terpasang");
                yield return null;
                director.Select(-1);
                yield return Pose(new Vector3(-2.5f, 0f, -1.15f), -10f);
                activator.Interact(null);                                   // konsol: mulai kalibrasi
                yield return new WaitForSecondsRealtime(1.2f);
                Shoot(dir, "fitur_kalibrasi");
                yield return null;
                yield return null;

                // 4. kalibrasi berhasil -> GameBot menyala & melambai
                mission.ForceComplete();
                activator.ActivateNow();
                while (activator.IsBusy) yield return null;
                director.Select(1);
                yield return new WaitForSecondsRealtime(1.4f);
                Shoot(dir, "fitur_gamebot_lambai");
                yield return null;
            }

            // 5. latar sekeliling (kawasan industri) dari udara, Malam lalu Siang
            foreach (bool night in new[] { true, false })
            {
                if (dayNight != null && dayNight.IsNight != night)
                {
                    dayNight.SetNight(night);
                    while (dayNight.IsBusy) yield return null;
                }
                director.Select(0);
                var cam = director.ActiveCamera;
                if (cam == null) continue;
                var oldPos = cam.transform.position;
                var oldRot = cam.transform.rotation;
                float oldFar = cam.farClipPlane, oldFov = cam.fieldOfView;
                cam.transform.position = new Vector3(-30f, 24f, -34f);
                cam.transform.LookAt(new Vector3(3f, 0f, 2f));
                cam.farClipPlane = 600f;
                cam.fieldOfView = 55f;
                yield return new WaitForSecondsRealtime(1.5f);
                Shoot(dir, "fitur_latar_udara_" + (night ? "malam" : "siang"));
                yield return null;
                yield return null;
                cam.transform.SetPositionAndRotation(oldPos, oldRot);
                cam.farClipPlane = oldFar;
                cam.fieldOfView = oldFov;
            }
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        static LightSwitch FindSwitch(string label)
        {
            foreach (var s in FindObjectsByType<LightSwitch>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (s.DisplayName == label) return s;
            return null;
        }

        IEnumerator Pose(Vector3 pos, float yaw)
        {
            var p = director != null ? director.PlayerTransform : null;
            if (p != null)
            {
                var cc = p.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                p.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
                if (cc != null) cc.enabled = true;
            }
            yield return new WaitForSecondsRealtime(1.5f);
        }

        IEnumerator PoseAndShoot(string dir, Vector3 pos, float yaw, string name)
        {
            yield return Pose(pos, yaw);
            Shoot(dir, name);
            yield return null;
            yield return null;
        }

        static void Shoot(string dir, string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "auto_" + name + ".png"));
        }

        IEnumerator AutoBenchmark(int repeats)
        {
            yield return new WaitForSecondsRealtime(3f);         // tunggu shader & tekstur termuat
            foreach (var profile in new[] { GraphicsProfile.Sebelum, GraphicsProfile.Optimized, GraphicsProfile.High })
            {
                if (optimization != null) optimization.Apply(profile);
                yield return new WaitForSecondsRealtime(1f);
                for (int r = 0; r < repeats; r++) yield return Run();
            }
            Application.Quit();
        }

        IEnumerator AutoScreenshots(string dir)
        {
            Directory.CreateDirectory(dir);
            P11HUD.SetVisible(false);
            yield return new WaitForSecondsRealtime(3f);
            if (optimization != null) optimization.Apply(false);   // kualitas penuh untuk dokumentasi
            int count = director != null ? director.Count : 0;
            foreach (bool night in new[] { false, true })
            {
                if (dayNight != null && dayNight.IsNight != night)
                {
                    dayNight.SetNight(night);
                    while (dayNight.IsBusy) yield return null;
                }
                // GameBot diaktifkan hanya di Malam agar Siang memperlihatkan kondisi awal
                if (night && activator != null && !activator.IsActive && !activator.IsBusy)
                {
                    activator.ForceActivate();
                    while (activator.IsBusy) yield return null;
                }
                // tampilan player third-person (avatar terlihat) dari titik spawn dan dekat GameBot
                director.Select(-1);
                foreach (var pose in new[] { (new Vector3(0f, 0f, -3.2f), 0f, "player_spawn"), (new Vector3(-1.4f, 0f, -0.4f), 35f, "player_gamebot"), (new Vector3(10.2f, 0f, -0.6f), 75f, "player_taman"), (new Vector3(-10.4f, 0f, -1.6f), 40f, "player_gudang") })
                {
                    var p = director.PlayerTransform;
                    if (p != null)
                    {
                        var cc = p.GetComponent<CharacterController>();
                        if (cc != null) cc.enabled = false;
                        p.SetPositionAndRotation(pose.Item1, Quaternion.Euler(0f, pose.Item2, 0f));
                        if (cc != null) cc.enabled = true;
                    }
                    yield return new WaitForSecondsRealtime(1.5f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, "auto_" + (night ? "night" : "day") + "_" + pose.Item3 + ".png"));
                    yield return null;
                    yield return null;
                }
                for (int s = 0; s < count; s++)
                {
                    director.Select(s);
                    yield return new WaitForSecondsRealtime(1.5f);   // TAA / bloom / partikel stabil
                    string name = "auto_" + (night ? "night" : "day") + "_shot" + (s + 1) + ".png";
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, name));
                    yield return null;
                    yield return null;
                }
            }
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        IEnumerator Run()
        {
            running = true;
            report = null;
            P11HUD.Message("Benchmark: menyiapkan kondisi standar...");
            if (forceNight && dayNight != null && !dayNight.IsNight)
            {
                dayNight.SetNight(true);
                while (dayNight.IsBusy) yield return null;
            }
            if (forceGameBotActive && activator != null && !activator.IsActive && !activator.IsBusy)
            {
                activator.ForceActivate();
                while (activator.IsBusy) yield return null;
            }
            int previousShot = director != null ? director.CurrentIndex : -1;
            if (director != null) director.Select(benchmarkShot);
            bool hud = P11HUD.Visible;
            P11HUD.SetVisible(false);
            int vSync = QualitySettings.vSyncCount;
            int target = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;          // tanpa batas FPS saat mengukur
            Application.targetFrameRate = -1;

            yield return new WaitForSecondsRealtime(warmupSeconds);

            var stats = new RenderStats();
            var frameMs = new List<float>(4096);
            var sums = new double[RenderStats.CounterNames.Length];
            var timings = new FrameTiming[1];
            double cpuSum = 0, gpuSum = 0;
            int cpuN = 0, gpuN = 0, samples = 0;
            float texMB = 0f;
            float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < measureSeconds)
            {
                yield return null;
                frameMs.Add(Time.unscaledDeltaTime * 1000f);
                for (int i = 0; i < sums.Length; i++) sums[i] += Math.Max(0, stats.Value(i));
                texMB += stats.TextureMemoryMB;
                samples++;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
                {
                    if (timings[0].cpuMainThreadFrameTime > 0) { cpuSum += timings[0].cpuMainThreadFrameTime; cpuN++; }
                    if (timings[0].gpuFrameTime > 0) { gpuSum += timings[0].gpuFrameTime; gpuN++; }
                }
            }
            float elapsed = Time.realtimeSinceStartup - start;
            bool[] valid = new bool[sums.Length];
            for (int i = 0; i < valid.Length; i++) valid[i] = stats.IsValid(i);
            stats.Dispose();

            // ---- statistik frame
            var sorted = new List<float>(frameMs);
            sorted.Sort();
            float avgMs = elapsed * 1000f / Mathf.Max(1, frameMs.Count);
            float avgFps = frameMs.Count / Mathf.Max(0.001f, elapsed);
            float p99 = sorted.Count > 0 ? sorted[Mathf.Clamp(Mathf.CeilToInt(sorted.Count * 0.99f) - 1, 0, sorted.Count - 1)] : 0f;
            float low1 = p99 > 0 ? 1000f / p99 : 0f;
            float minMs = sorted.Count > 0 ? sorted[0] : 0f, maxMs = sorted.Count > 0 ? sorted[sorted.Count - 1] : 0f;
            string cpu = cpuN > 0 ? (cpuSum / cpuN).ToString("0.00", CultureInfo.InvariantCulture) : "n/a";
            string gpu = gpuN > 0 ? (gpuSum / gpuN).ToString("0.00", CultureInfo.InvariantCulture) : "n/a";
            var avg = new long[sums.Length];
            for (int i = 0; i < sums.Length; i++) avg[i] = valid[i] && samples > 0 ? (long)Math.Round(sums[i] / samples) : -1;

            string mode = optimization != null ? optimization.ProfileTag : "-";
            string quality = QualitySettings.names[QualitySettings.GetQualityLevel()];
            string res = Screen.width + "x" + Screen.height;
            string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            string shotName = "FP_benchmark_" + mode + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".png";

            // ---- CSV
            string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
            var header = "timestamp,mode,quality_level,scenario,gamebot_active,resolution,duration_s,frames,avg_fps,avg_ms,low1_fps,p99_ms,min_ms,max_ms,cpu_main_ms,gpu_ms," +
                         string.Join(",", RenderStats.ShortNames) + ",texture_mem_mb,device_gpu,unity";
            var line = string.Join(",", new[]
            {
                stamp, mode, quality, dayNight != null && dayNight.IsNight ? "Night" : "Day",
                activator != null && activator.IsActive ? "1" : "0", res, F(elapsed), frameMs.Count.ToString(),
                F(avgFps), F(avgMs), F(low1), F(p99), F(minMs), F(maxMs), cpu, gpu,
                avg[0].ToString(), avg[1].ToString(), avg[2].ToString(), avg[3].ToString(), avg[4].ToString(), avg[5].ToString(),
                F(texMB / Mathf.Max(1, samples)), "\"" + SystemInfo.graphicsDeviceName + "\"", Application.unityVersion,
            });
            string csvPath = WriteCsv(header, line);
            string shotPath = Path.Combine(Path.GetDirectoryName(csvPath) ?? Application.persistentDataPath, shotName);
            ScreenCapture.CaptureScreenshot(shotPath);
            yield return null;
            yield return null;

            // ---- kembalikan tampilan
            QualitySettings.vSyncCount = vSync;
            Application.targetFrameRate = target;
            P11HUD.SetVisible(hud);
            if (director != null) director.Select(previousShot);

            var sb = new StringBuilder();
            sb.AppendLine("<b>HASIL BENCHMARK (profil " + mode + ")</b>");
            sb.AppendLine("Quality level : " + quality + "   Resolusi: " + res);
            sb.AppendLine("FPS rata-rata : " + F(avgFps) + "   (" + F(avgMs) + " ms/frame)");
            sb.AppendLine("1% low        : " + F(low1) + " FPS   (p99 " + F(p99) + " ms)");
            sb.AppendLine("CPU main / GPU: " + cpu + " / " + gpu + " ms");
            sb.AppendLine("Batches " + RenderStats.Format(avg[0]) + "   SetPass " + RenderStats.Format(avg[1]) + "   Draw calls " + RenderStats.Format(avg[2]));
            sb.AppendLine("Segitiga " + RenderStats.Format(avg[3]) + "   Shadow caster " + RenderStats.Format(avg[5]));
            sb.AppendLine("CSV: " + csvPath);
            sb.Append("<i>Tekan O untuk mode lain, lalu B lagi.</i>");
            report = sb.ToString();
            reportUntil = Time.unscaledTime + 25f;
            Debug.Log("[FP] Benchmark\n" + header + "\n" + line);
            running = false;
        }

        static string WriteCsv(string header, string line)
        {
            // utama: folder di samping .exe (build) / folder project (Editor); cadangan: persistentDataPath
            string[] candidates =
            {
                Path.GetFullPath(Path.Combine(Application.dataPath, "..", "FP_benchmark.csv")),
                Path.Combine(Application.persistentDataPath, "FP_benchmark.csv"),
            };
            foreach (var path in candidates)
            {
                try
                {
                    bool exists = File.Exists(path);
                    using (var w = new StreamWriter(path, true, new UTF8Encoding(false)))
                    {
                        if (!exists) w.WriteLine(header);
                        w.WriteLine(line);
                    }
                    return path;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[FP] Tidak bisa menulis " + path + ": " + e.Message);
                }
            }
            return "(gagal menulis CSV, lihat Console)";
        }

        void OnGUI()
        {
            if (running)
            {
                // indikator kecil agar jelas benchmark sedang berjalan (tidak memengaruhi angka secara berarti)
                if (runningStyle == null) runningStyle = new GUIStyle(GUI.skin.label) { richText = true };
                GUI.Label(new Rect(10, 10, 300, 24), "<color=#7fffd4>benchmark...</color>", runningStyle);
                return;
            }
            if (string.IsNullOrEmpty(report) || Time.unscaledTime > reportUntil) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 18, richText = true, wordWrap = true, padding = new RectOffset(16, 16, 12, 12) };
                style.normal.textColor = Color.white;
            }
            float s = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            float w = Screen.width / s;
            GUI.Box(new Rect(w / 2 - 380, 1080 * 0.18f, 760, 300), report, style);
        }
    }
}
