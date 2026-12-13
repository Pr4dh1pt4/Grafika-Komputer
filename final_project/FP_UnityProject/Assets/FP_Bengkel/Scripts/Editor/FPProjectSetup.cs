// FPProjectSetup.cs - Final Project: pengaturan project.
//
//  - menjalankan setup URP Praktikum 11 (HDR, shadow, SSAO, Linear) -> setelan "SEBELUM optimasi"
//  - membuat URP asset + renderer "FP_*_Optimized" dan Quality Level "FP_Optimized" -> "SESUDAH optimasi"
//  - Player Settings untuk build & profiling (nama aplikasi, resolusi, Frame Timing Stats)

using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using P11B = P11.EditorTools.P11SceneBuilder;

namespace FP.EditorTools
{
    public static class FPProjectSetup
    {
        public const string BaselineQuality = "PC";
        public const string OptimizedQuality = "FP_Optimized";
        public const string OptimizedAssetPath = FPAssets.SettingsDir + "/FP_RPAsset_Optimized.asset";
        public const string OptimizedRendererPath = FPAssets.SettingsDir + "/FP_Renderer_Optimized.asset";

        // nilai "sesudah optimasi"
        const float OptShadowDistance = 20f;
        const int OptCascades = 2;
        const int OptAdditionalShadowRes = 1024;
        const int OptSoftShadowQuality = 2;   // 1 Low, 2 Medium, 3 High
        const float OptLodBias = 1f;

        public static void Setup()
        {
            P11B.SetupProject();          // URP baseline (setelan P11) untuk semua URP asset yang terdaftar
            P11B.EnsureFolder(FPAssets.SettingsDir);
            var baseline = BaselineAsset();
            var optimized = CreateOptimizedAsset(baseline);
            EnsureQualityLevel(OptimizedQuality, optimized, OptLodBias);
            FPExtras.EnsureHighQualityLevel();       // profil HIGH untuk GPU diskrit

            PlayerSettings.productName = "GameBot Lab - Final Project";
            PlayerSettings.companyName = "Kelompok Murid Bapak";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.enableFrameTimingStats = true;   // CPU/GPU frame time untuk benchmark
            AssetDatabase.SaveAssets();
            Debug.Log("[FP] Setup project selesai. Quality level: " + string.Join(", ", QualitySettings.names));
        }

        internal static UniversalRenderPipelineAsset BaselineAsset()
        {
            int idx = Array.IndexOf(QualitySettings.names, BaselineQuality);
            RenderPipelineAsset a = idx >= 0 ? QualitySettings.GetRenderPipelineAssetAt(idx) : null;
            if (a == null) a = GraphicsSettings.defaultRenderPipeline;
            var urp = a as UniversalRenderPipelineAsset;
            if (urp == null) throw new Exception("URP asset untuk quality level '" + BaselineQuality + "' tidak ditemukan.");
            return urp;
        }

        static UniversalRenderPipelineAsset CreateOptimizedAsset(UniversalRenderPipelineAsset baseline)
        {
            var baseRenderer = P11B.RendererDatas(baseline).FirstOrDefault();
            if (baseRenderer == null) throw new Exception("Renderer URP baseline tidak ditemukan.");
            if (AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(OptimizedRendererPath) == null)
                AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(baseRenderer), OptimizedRendererPath);
            if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(OptimizedAssetPath) == null)
                AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(baseline), OptimizedAssetPath);
            AssetDatabase.Refresh();
            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(OptimizedRendererPath);
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(OptimizedAssetPath);

            // --- URP asset: renderer sendiri + shadow budget
            var so = new SerializedObject(asset);
            var list = so.FindProperty("m_RendererDataList");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            P11B.SetInt(so, "m_DefaultRendererIndex", 0);
            P11B.SetFloat(so, "m_ShadowDistance", OptShadowDistance);
            P11B.SetInt(so, "m_ShadowCascadeCount", OptCascades);
            P11B.SetFloat(so, "m_Cascade2Split", 0.3f);
            P11B.SetInt(so, "m_MainLightShadowmapResolution", 2048);
            P11B.SetInt(so, "m_AdditionalLightsShadowmapResolution", OptAdditionalShadowRes);
            P11B.SetInt(so, "m_SoftShadowQuality", OptSoftShadowQuality);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);

            // --- renderer: SSAO lebih murah
            bool found = false;
            foreach (var f in renderer.rendererFeatures)
            {
                if (f == null || f.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                var fso = new SerializedObject(f);
                SetBoolRel(fso, "m_Settings.Downsample", true);      // setengah resolusi
                SetIntRel(fso, "m_Settings.Source", 0);              // Depth (tanpa prepass DepthNormals)
                SetIntRel(fso, "m_Settings.Samples", 2);             // Low (4 sampel)
                SetIntRel(fso, "m_Settings.BlurQuality", 1);         // Medium (Gaussian)
                fso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(f);
                found = true;
            }
            if (!found) Debug.LogWarning("[FP] SSAO tidak ditemukan di renderer optimasi (tambahkan manual bila perlu).");
            EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssets();
            return asset;
        }

        static void SetBoolRel(SerializedObject so, string path, bool v) { var p = so.FindProperty(path); if (p != null) p.boolValue = v; else Debug.LogWarning("[FP] properti " + path + " tidak ada"); }
        static void SetIntRel(SerializedObject so, string path, int v) { var p = so.FindProperty(path); if (p != null) p.intValue = v; else Debug.LogWarning("[FP] properti " + path + " tidak ada"); }

        /// <summary>Tambah / perbarui quality level dengan URP asset tertentu (ProjectSettings/QualitySettings.asset).</summary>
        internal static void EnsureQualityLevel(string name, RenderPipelineAsset rp, float lodBias)
        {
            var qs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset").FirstOrDefault();
            if (qs == null) throw new Exception("QualitySettings.asset tidak bisa dibaca.");
            var so = new SerializedObject(qs);
            var arr = so.FindProperty("m_QualitySettings");
            int found = -1, baseline = -1;
            for (int i = 0; i < arr.arraySize; i++)
            {
                string n = arr.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue;
                if (n == name) found = i;
                if (n == BaselineQuality) baseline = i;
            }
            if (found < 0)
            {
                arr.arraySize++;                        // elemen baru = salinan elemen terakhir
                found = arr.arraySize - 1;
            }
            var el = arr.GetArrayElementAtIndex(found);
            el.FindPropertyRelative("name").stringValue = name;
            var crp = el.FindPropertyRelative("customRenderPipeline");
            if (crp != null) crp.objectReferenceValue = rp;
            var lb = el.FindPropertyRelative("lodBias");
            if (lb != null) lb.floatValue = lodBias;
            var vs = el.FindPropertyRelative("vSyncCount");
            if (vs != null) vs.intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            if (baseline < 0) Debug.LogWarning("[FP] Quality level '" + BaselineQuality + "' tidak ditemukan; mode SEBELUM memakai quality level saat ini.");
        }
    }
}
