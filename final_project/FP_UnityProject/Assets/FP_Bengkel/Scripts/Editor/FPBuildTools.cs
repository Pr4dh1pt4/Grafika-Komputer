// FPBuildTools.cs - Final Project: build Windows + pemeriksaan kesiapan pengumpulan.
//
//   Final Project > 6. Build Windows (Release)                 -> final_project/Build/GameBotLab/ + GameBotLab_Windows.zip
//   Final Project > 7. Build Windows (Development + Profiler)  -> final_project/Build/GameBotLab_Dev/ (untuk Profiler build)
//   Final Project > Cek Kesiapan Project                       -> daftar [OK]/[CEK] di Console + dialog
//
// Folder Build/ diabaikan git (.gitignore). File .zip diunggah ke Google Drive / GitHub Release,
// lalu tautannya ditulis di README.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using P11;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FP.EditorTools
{
    public static class FPBuildTools
    {
        public const string ExeName = "GameBotLab";
        static string FinalProjectDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
        static string BuildRoot => Path.Combine(FinalProjectDir, "Build");

        // ================================================================== build
        [MenuItem("Final Project/6. Build Windows (Release)", false, 80)]
        public static void BuildRelease() { Build(false); }

        [MenuItem("Final Project/7. Build Windows (Development + Profiler)", false, 81)]
        public static void BuildDevelopment() { Build(true); }

        static void Build(bool development)
        {
            if (!Validate(false) &&
                !EditorUtility.DisplayDialog("Build", "Masih ada item [CEK] (lihat Console). Tetap build?", "Tetap build", "Batal"))
                return;
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(FPSceneBuilder.ScenePath, true) };
            string folder = Path.Combine(BuildRoot, development ? ExeName + "_Dev" : ExeName);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { FPSceneBuilder.ScenePath },
                locationPathName = Path.Combine(folder, ExeName + ".exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = development ? BuildOptions.Development | BuildOptions.ConnectWithProfiler : BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            string msg = "Hasil: " + s.result + "\nWaktu: " + s.totalTime.TotalSeconds.ToString("0") + " detik\nUkuran: " +
                         (s.totalSize / (1024f * 1024f)).ToString("0.0") + " MB\nFolder: " + folder;
            if (s.result != BuildResult.Succeeded)
            {
                EditorUtility.DisplayDialog("Build gagal", msg + "\n\nLihat Console untuk detail error.", "OK");
                return;
            }
            if (!development)
            {
                string zip = Path.Combine(BuildRoot, ExeName + "_Windows.zip");
                ZipFolder(folder, zip, ExeName);
                msg += "\nZIP: " + zip + " (" + (new FileInfo(zip).Length / (1024f * 1024f)).ToString("0.0") + " MB)" +
                       "\n\nUnggah ZIP ke Google Drive (akses: siapa saja yang memiliki link) / GitHub Release, lalu tulis link-nya di README.";
            }
            else
            {
                msg += "\n\nJalankan " + ExeName + ".exe, buka Window > Analysis > Profiler di Editor -> pilih player sebagai target.";
            }
            Debug.Log("[FP] Build " + (development ? "Development" : "Release") + ": " + msg.Replace("\n", " | "));
            EditorUtility.DisplayDialog("Build selesai", msg, "OK");
            EditorUtility.RevealInFinder(options.locationPathName);
        }

        /// <summary>ZIP isi folder build (tanpa folder *_DoNotShip yang hanya berisi simbol debug).</summary>
        static void ZipFolder(string folder, string zipPath, string rootName)
        {
            if (File.Exists(zipPath)) File.Delete(zipPath);
            using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                foreach (var file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                {
                    string rel = file.Substring(folder.Length).TrimStart('\\', '/').Replace('\\', '/');
                    if (rel.Split('/').Any(part => IsDebugFolder(part))) continue;
                    archive.CreateEntryFromFile(file, rootName + "/" + rel, System.IO.Compression.CompressionLevel.Optimal);
                }
            }
        }

        /// <summary>Folder simbol debug yang tidak perlu dibagikan (Unity 6: *_BackUpThisFolder_ButDontShipItWithYourGame).</summary>
        public static bool IsDebugFolder(string name)
        {
            return name.EndsWith("_DoNotShip", StringComparison.OrdinalIgnoreCase) ||
                   name.IndexOf("DontShipItWithYourGame", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // ================================================================== validasi
        [MenuItem("Final Project/Cek Kesiapan Project", false, 100)]
        public static void ValidateMenu() { Validate(true); }

        public static bool Validate(bool showDialog)
        {
            var report = new List<string>();
            bool ok = true;
            void Check(bool cond, string good, string bad)
            {
                report.Add((cond ? "[OK]   " : "[CEK]  ") + (cond ? good : bad));
                ok &= cond;
            }
            void Info(string text) { report.Add("[INFO] " + text); }

            // --- project
            Check((QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline) is UniversalRenderPipelineAsset, "URP aktif (per quality level)", "URP belum aktif (Final Project > 1. Setup Project)");
            Check(PlayerSettings.colorSpace == ColorSpace.Linear, "Color space Linear", "Color space bukan Linear");
            var qualityNames = QualitySettings.names;
            Check(qualityNames.Contains(FPProjectSetup.BaselineQuality) && qualityNames.Contains(FPProjectSetup.OptimizedQuality),
                "Quality level '" + FPProjectSetup.BaselineQuality + "' (sebelum) dan '" + FPProjectSetup.OptimizedQuality + "' (sesudah) tersedia",
                "Quality level optimasi belum dibuat (Final Project > 1. Setup Project)");
            for (int i = 0; i < qualityNames.Length; i++)
            {
                if (qualityNames[i] != FPProjectSetup.BaselineQuality && qualityNames[i] != FPProjectSetup.OptimizedQuality) continue;
                var rp = QualitySettings.GetRenderPipelineAssetAt(i) as UniversalRenderPipelineAsset;
                if (rp == null) rp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
                if (rp != null)
                    Info("Quality '" + qualityNames[i] + "': " + rp.name + ", shadow distance " + rp.shadowDistance.ToString("0") +
                         " m, cascade " + rp.shadowCascadeCount + ", render scale " + rp.renderScale.ToString("0.00"));
            }
            Check(PlayerSettings.enableFrameTimingStats, "Frame Timing Stats aktif (CPU/GPU ms di overlay F)", "PlayerSettings.enableFrameTimingStats mati");

            // --- shader graph & material
            foreach (var sg in new[] { FPAssets.EmissionPulsePath, FPAssets.HologramPath })
            {
                var sh = AssetDatabase.LoadAssetAtPath<Shader>(sg);
                bool good = sh != null && !ShaderUtil.ShaderHasError(sh);
                int exposed = 0;
                if (sh != null)
                    for (int p = 0; p < sh.GetPropertyCount(); p++)
                        if ((sh.GetPropertyFlags(p) & ShaderPropertyFlags.HideInInspector) == 0) exposed++;
                Check(good, Path.GetFileName(sg) + " ter-compile (" + exposed + " properti exposed)",
                    Path.GetFileName(sg) + " tidak ditemukan / error (lihat docs/PANDUAN_SHADER_GRAPH.md)");
            }
            string[] fpMats = { "M_FP_PylonEnergy", "M_FP_ConsoleScreen", "M_FP_Button", "M_FP_PedestalRing", "M_FP_Neon", "M_FP_Hologram",
                                "M_FP_PanelMetal", "M_FP_HazardPaint", "M_FX_Spark", "M_FX_Dust" };
            var missing = fpMats.Where(m => AssetDatabase.LoadAssetAtPath<Material>(FPAssets.MatDir + "/" + m + ".mat") == null).ToArray();
            Check(missing.Length == 0, "Material Final Project lengkap (" + fpMats.Length + " dicek)", "Material belum ada: " + string.Join(", ", missing));
            foreach (var fbx in new[] { FPAssets.PylonFbx, FPAssets.ConsoleFbx })
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                Check(model != null, "Model Blender " + Path.GetFileName(fbx) + " ter-import" + (model != null && model.GetComponentInChildren<LODGroup>() != null ? " (LOD Group)" : ""),
                    "Model " + fbx + " tidak ditemukan");
            }
            foreach (var pf in new[] { "P_FP_ChargingPylon", "P_FP_ControlConsole", "P_VFX_ActivationBurst", "P_VFX_DustMotes", "P_VFX_PylonArcs" })
                Check(AssetDatabase.LoadAssetAtPath<GameObject>(FPAssets.PrefabDir + "/" + pf + ".prefab") != null, "Prefab " + pf, "Prefab " + pf + " belum ada");

            // --- scene
            Check(File.Exists(FPSceneBuilder.ScenePath), "Scene " + FPSceneBuilder.ScenePath + " ada", "Scene belum dibuat (Final Project > 3. Build Scene)");
            var enabledScenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Check(enabledScenes.Length == 1 && enabledScenes[0] == FPSceneBuilder.ScenePath,
                "Build Settings hanya berisi scene FP_Bengkel", "Build Settings berisi: " + string.Join(", ", enabledScenes));

            if (SceneManager.GetActiveScene().path == FPSceneBuilder.ScenePath)
            {
                var switcher = Object.FindAnyObjectByType<LightingScenarioSwitcher>(FindObjectsInactive.Include);
                Check(switcher != null && switcher.HasBakedData(0) && switcher.HasBakedData(1),
                    "Lightmap Day & Night sudah di-bake (Lighting Scenario)", "Lightmap Day/Night belum di-bake (Final Project > 4)");
                Check(FPLightingBaker.OcclusionDataBytes() > 0, "Data occlusion culling ada (" + FPLightingBaker.OcclusionDataBytes() + " byte)",
                    "Occlusion culling belum di-bake (Final Project > 5)");
                var interactables = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include);
                var kinds = interactables.Select(i => i.GetType().Name).Distinct().OrderBy(n => n).ToArray();
                Check(kinds.Length >= 3, kinds.Length + " jenis interaksi: " + string.Join(", ", kinds), "Interaksi kurang dari 3 jenis");
                var ps = Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include).Where(p => p.transform.parent == null || p.transform.parent.GetComponent<ParticleSystem>() == null).ToArray();
                Check(ps.Length >= 2, ps.Length + " particle system utama (ambient + burst)", "Particle system kurang dari 2");
                var vols = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include).Where(v => v.isGlobal).ToArray();
                Check(vols.Length >= 2, vols.Length + " Global Volume (Day, Night, DOF)", "Global Volume kurang");
                var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
                Info("Lampu: " + lights.Count(l => l.lightmapBakeType == LightmapBakeType.Realtime) + " Realtime, " +
                     lights.Count(l => l.lightmapBakeType == LightmapBakeType.Mixed) + " Mixed, " +
                     lights.Count(l => l.lightmapBakeType == LightmapBakeType.Baked) + " Baked");
                Check(Object.FindAnyObjectByType<OptimizationToggle>() != null && Object.FindAnyObjectByType<FPBenchmark>() != null,
                    "OptimizationToggle (O) & Benchmark (B) terpasang", "OptimizationToggle / FPBenchmark tidak ada di scene");
            }
            else
            {
                Info("Buka scene FP_Bengkel untuk pemeriksaan isi scene (Final Project > Buka Scene FP_Bengkel).");
            }

            // --- pengumpulan
            string readme = Path.Combine(FinalProjectDir, "README.md");
            Check(File.Exists(readme), "README.md ada di folder final_project", "README.md belum ada di " + FinalProjectDir);
            if (File.Exists(readme))
            {
                string text = File.ReadAllText(readme);
                Check(!text.Contains("(isi)"), "README tidak lagi berisi placeholder \"(isi)\"",
                    "README masih berisi placeholder \"(isi)\" (angka benchmark / link build / video)");
            }
            Check(File.Exists(Path.Combine(FinalProjectDir, ".gitignore")), ".gitignore final_project ada (Library/Temp/Logs diabaikan)", ".gitignore belum ada");

            string text2 = string.Join("\n", report);
            Debug.Log("[FP] Cek kesiapan:\n" + text2);
            if (showDialog) EditorUtility.DisplayDialog("Cek Kesiapan Final Project", text2, "OK");
            return ok;
        }
    }
}
