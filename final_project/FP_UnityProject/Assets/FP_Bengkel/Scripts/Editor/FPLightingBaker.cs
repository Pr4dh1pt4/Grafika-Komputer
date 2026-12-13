// FPLightingBaker.cs - Final Project: bake dua kondisi pencahayaan (Day & Night) untuk SATU scene.
//
// Masalah yang diselesaikan:
//   Lightmap hanya menyimpan satu hasil bake per scene. Bila suasana diganti saat runtime
//   (matahari -> bulan), cahaya pantul hasil bake tidak ikut berubah. Solusinya: bake dua kali,
//   simpan salinan hasil tiap bake ("Lighting Scenario"), lalu tukar saat aplikasi berjalan
//   lewat LightingScenarioSwitcher (dipanggil DayNightController).
//
// Urutan: Night di-bake lebih dulu, Day terakhir -> data lighting bawaan scene = Day,
// sehingga scene sudah benar sejak frame pertama walau script belum berjalan.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using P11B = P11.EditorTools.P11SceneBuilder;
using Scenario = FP.LightingScenarioSwitcher.Scenario;

namespace FP.EditorTools
{
    public static class FPLightingBaker
    {
        public const string LightingDir = FPAssets.Root + "/Lighting";
        const int DayIndex = 0, NightIndex = 1;

        // ================================================================== menu
        [MenuItem("Final Project/4. Bake Day & Night (Lighting Scenario)", false, 40)]
        public static void BakeMenu()
        {
            if (!EditorUtility.DisplayDialog("Bake Day & Night",
                    "Scene FP_Bengkel akan di-bake DUA kali (Night lalu Day).\n" +
                    "Hasil disalin ke " + LightingDir + "/Day dan /Night.\n\n" +
                    "Selalu gunakan menu ini (bukan tombol Generate Lighting) agar kedua suasana tetap sinkron.",
                    "Bake", "Batal"))
                return;
            P11B.Guard(BakeScenarios);
        }

        [MenuItem("Final Project/5. Bake Occlusion Culling", false, 41)]
        public static void OcclusionMenu() { P11B.Guard(BakeOcclusion); }

        [MenuItem("Final Project/Bake Semua (Day & Night + Occlusion)", false, 42)]
        public static void BakeEverythingMenu()
        {
            P11B.Guard(() =>
            {
                BakeScenarios();
                BakeOcclusion();
            });
        }

        [MenuItem("Final Project/Buka Scene FP_Bengkel", false, 60)]
        public static void OpenSceneMenu() { OpenScene(); }

        // ================================================================== bake
        public static void BakeScenarios()
        {
            var scene = OpenScene();
            var dayNight = Object.FindAnyObjectByType<DayNightController>(FindObjectsInactive.Include);
            var switcher = Object.FindAnyObjectByType<LightingScenarioSwitcher>(FindObjectsInactive.Include);
            if (dayNight == null || switcher == null)
                throw new Exception("DayNightController / LightingScenarioSwitcher tidak ditemukan. Jalankan Final Project > 3. Build Scene dulu.");

            FPSceneBuilder.ApplyLightingSettings();
            var probes = switcher.ReflectionProbes.Where(p => p != null).ToArray();
            if (probes.Length == 0) probes = Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include);
            foreach (var p in probes)
            {
                p.mode = ReflectionProbeMode.Baked;     // dikembalikan ke Baked agar ikut di-bake ulang
                p.customBakedTexture = null;
            }

            var data = new Scenario[2];
            Renderer[] renderers = null;
            var order = new[] { (night: true, index: NightIndex, name: "Night"), (night: false, index: DayIndex, name: "Day") };
            var timer = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < order.Length; i++)
            {
                var o = order[i];
                dayNight.ApplyState(o.night, false);        // lampu, langit, ambient sesuai suasana
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                P11B.Progress("Bake " + o.name + " (" + (i + 1) + "/2) - harap tunggu", 0.2f + 0.35f * i);
                if (!Lightmapping.Bake())
                    throw new Exception("Bake " + o.name + " gagal atau dibatalkan. Lihat Console / jendela Lighting.");
                if (renderers == null) renderers = LightmappedRenderers();
                data[o.index] = Capture(o.name, renderers, probes);
            }

            bool identical = SameLayout(data[DayIndex], data[NightIndex]);
            switcher.SetData(renderers, probes, data, identical);

            // reflection probe disetel Custom dengan cubemap Day: saat runtime cukup menukar teksturnya
            for (int i = 0; i < probes.Length; i++)
            {
                probes[i].mode = ReflectionProbeMode.Custom;
                probes[i].customBakedTexture = i < data[DayIndex].reflectionCubemaps.Length ? data[DayIndex].reflectionCubemaps[i] : null;
            }

            dayNight.ApplyState(false, false);
            EditorUtility.SetDirty(switcher);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            EditorUtility.ClearProgressBar();

            string summary = "Bake selesai dalam " + timer.Elapsed.TotalSeconds.ToString("0") + " detik.\n" +
                             Describe(data[DayIndex]) + "\n" + Describe(data[NightIndex]) + "\n" +
                             "Renderer ber-lightmap: " + renderers.Length + ", susunan atlas identik: " + (identical ? "ya" : "tidak (indeks per renderer ikut ditukar)");
            Debug.Log("[FP] " + summary.Replace("\n", " | "));
            if (!Application.isBatchMode) EditorUtility.DisplayDialog("Bake Day & Night", summary + "\n\nTekan Play lalu N untuk berganti suasana.", "OK");
        }

        public static void BakeOcclusion()
        {
            var scene = OpenScene();
            StaticOcclusionCulling.smallestOccluder = 0.5f;
            StaticOcclusionCulling.smallestHole = 0.1f;
            StaticOcclusionCulling.backfaceThreshold = 100f;
            P11B.Progress("Bake Occlusion Culling", 0.5f);
            if (!StaticOcclusionCulling.Compute()) throw new Exception("Bake occlusion culling gagal.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorUtility.ClearProgressBar();
            Debug.Log("[FP] Occlusion culling selesai. Ukuran data: " + OcclusionDataBytes() + " byte.");
        }

        // ================================================================== bantuan
        /// <summary>
        /// Ukuran file OcclusionCullingData.asset scene. StaticOcclusionCulling.umbraDataSize tidak
        /// diperbarui setelah Compute() di sesi yang sama (selalu 0), jadi ukuran file yang dipakai.
        /// </summary>
        public static long OcclusionDataBytes()
        {
            string path = Path.Combine(Path.GetDirectoryName(FPSceneBuilder.ScenePath) ?? "", FPSceneBuilder.SceneName, "OcclusionCullingData.asset");
            return File.Exists(path) ? new FileInfo(path).Length : 0;
        }

        public static Scene OpenScene()
        {
            var active = SceneManager.GetActiveScene();
            if (active.path == FPSceneBuilder.ScenePath) return active;
            if (!File.Exists(FPSceneBuilder.ScenePath))
                throw new Exception("Scene " + FPSceneBuilder.ScenePath + " belum ada. Jalankan Final Project > Build Semua.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) throw new OperationCanceledException("Dibatalkan.");
            return EditorSceneManager.OpenScene(FPSceneBuilder.ScenePath, OpenSceneMode.Single);
        }

        static Renderer[] LightmappedRenderers()
        {
            return Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include)
                         .Where(r => r.lightmapIndex >= 0 && r.lightmapIndex < 0xFFFE)
                         .Cast<Renderer>()
                         .ToArray();
        }

        static Scenario Capture(string name, Renderer[] renderers, ReflectionProbe[] probes)
        {
            string dir = LightingDir + "/" + name;
            if (AssetDatabase.IsValidFolder(dir)) AssetDatabase.DeleteAsset(dir);    // hasil lama dibuang
            P11B.EnsureFolder(dir);

            var s = new Scenario { name = name };
            var maps = LightmapSettings.lightmaps;
            s.lightmapColor = new Texture2D[maps.Length];
            s.lightmapDir = new Texture2D[maps.Length];
            s.shadowMask = new Texture2D[maps.Length];
            for (int i = 0; i < maps.Length; i++)
            {
                s.lightmapColor[i] = CopyTexture(maps[i].lightmapColor, dir, TextureImporterType.Lightmap);
                s.lightmapDir[i] = CopyTexture(maps[i].lightmapDir, dir, TextureImporterType.DirectionalLightmap);
                s.shadowMask[i] = CopyTexture(maps[i].shadowMask, dir, TextureImporterType.Shadowmask);
            }

            var lp = LightmapSettings.lightProbes;
            s.probeCoefficients = lp != null ? LightingScenarioSwitcher.Pack(lp.bakedProbes) : new float[0];
            s.ambientProbe = LightingScenarioSwitcher.Pack(RenderSettings.ambientProbe);
            s.reflectionCubemaps = probes.Select(p => (Texture)CopyAsset(p.bakedTexture, dir)).ToArray();
            s.lightmapIndices = renderers.Select(r => r.lightmapIndex).ToArray();
            s.lightmapScaleOffsets = renderers.Select(r => r.lightmapScaleOffset).ToArray();
            s.lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include)
                             .Where(l => l.lightmapBakeType != LightmapBakeType.Realtime)
                             .Select(l => new LightingScenarioSwitcher.LightBake
                             {
                                 light = l,
                                 isBaked = l.bakingOutput.isBaked,
                                 bakeType = l.bakingOutput.lightmapBakeType,
                                 mixedMode = l.bakingOutput.mixedLightingMode,
                                 occlusionMaskChannel = l.bakingOutput.occlusionMaskChannel,
                                 probeOcclusionLightIndex = l.bakingOutput.probeOcclusionLightIndex,
                             }).ToArray();
            return s;
        }

        static Texture2D CopyTexture(Texture2D src, string dir, TextureImporterType type)
        {
            var copy = CopyAsset(src, dir) as Texture2D;
            if (copy == null) return null;
            var imp = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(copy)) as TextureImporter;
            if (imp != null && imp.textureType != type)
            {
                imp.textureType = type;
                imp.SaveAndReimport();
                copy = AssetDatabase.LoadAssetAtPath<Texture2D>(imp.assetPath);
            }
            return copy;
        }

        static Object CopyAsset(Object src, string dir)
        {
            if (src == null) return null;
            string from = AssetDatabase.GetAssetPath(src);
            if (string.IsNullOrEmpty(from))
            {
                Debug.LogWarning("[FP] " + src.name + " bukan file aset, tidak disalin.");
                return null;
            }
            string to = dir + "/" + Path.GetFileName(from);
            if (!AssetDatabase.CopyAsset(from, to)) throw new Exception("Gagal menyalin " + from + " ke " + to);
            AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadMainAssetAtPath(to);
        }

        static bool SameLayout(Scenario a, Scenario b)
        {
            if (a.lightmapColor.Length != b.lightmapColor.Length) return false;
            if (!a.lightmapIndices.SequenceEqual(b.lightmapIndices)) return false;
            for (int i = 0; i < a.lightmapScaleOffsets.Length; i++)
                if ((a.lightmapScaleOffsets[i] - b.lightmapScaleOffsets[i]).sqrMagnitude > 1e-10f) return false;
            return true;
        }

        static string Describe(Scenario s)
        {
            long bytes = s.lightmapColor.Concat(s.lightmapDir).Concat(s.shadowMask).Where(t => t != null)
                          .Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t));
            return s.name + ": " + s.lightmapColor.Length + " lightmap (" + (bytes / (1024f * 1024f)).ToString("0.0") + " MB), " +
                   (s.probeCoefficients.Length / 27) + " light probe, " + s.reflectionCubemaps.Count(t => t != null) + " cubemap";
        }
    }
}
