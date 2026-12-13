// FPBatch.cs - Final Project: entry point mode batch (tanpa dialog), untuk otomatisasi dari baris perintah.
//
//   Unity.exe -batchmode -quit -projectPath FP_UnityProject -executeMethod FP.EditorTools.FPBatch.All
//   (tersedia juga: Prepare, Bake, BuildRelease, BuildDevelopment)
//
// Memanggil fungsi yang sama dengan menu "Final Project". Exit code != 0 bila ada langkah gagal.

using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using P11B = P11.EditorTools.P11SceneBuilder;

namespace FP.EditorTools
{
    public static class FPBatch
    {
        static string FinalProjectDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        public static void Prepare() { Run(DoPrepare); }
        public static void Bake() { Run(DoBake); }
        public static void BuildRelease() { Run(() => DoBuild(false)); }
        public static void BuildDevelopment() { Run(() => DoBuild(true)); }

        public static void All()
        {
            Run(() =>
            {
                DoPrepare();
                DoBake();
                DoBuild(false);
            });
        }

        static void Run(Action a)
        {
            try
            {
                a();
                FPBuildTools.Validate(false);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[FP-BATCH] GAGAL: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        static void DoPrepare()
        {
            Step("Setup project");
            FPProjectSetup.Setup();
            Step("Import aset P11");
            P11B.ImportAssets();
            Step("Import aset Final Project");
            FPAssets.ImportAll();
            Step("Build scene");
            FPSceneBuilder.BuildScene();
        }

        static void DoBake()
        {
            Step("Bake Day & Night");
            FPLightingBaker.BakeScenarios();
            Step("Bake occlusion culling");
            FPLightingBaker.BakeOcclusion();
        }

        static void DoBuild(bool development)
        {
            Step("Build Windows " + (development ? "Development" : "Release"));
            string exe = FPBuildTools.ExeName;
            string buildRoot = Path.Combine(FinalProjectDir, "Build");
            string folder = Path.Combine(buildRoot, development ? exe + "_Dev" : exe);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(FPSceneBuilder.ScenePath, true) };
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { FPSceneBuilder.ScenePath },
                locationPathName = Path.Combine(folder, exe + ".exe"),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = development ? BuildOptions.Development | BuildOptions.ConnectWithProfiler : BuildOptions.None,
            });
            var s = report.summary;
            Debug.Log("[FP-BATCH] Build " + s.result + ", " + s.totalTime.TotalSeconds.ToString("0") + " s, " +
                      (s.totalSize / (1024f * 1024f)).ToString("0.0") + " MB, errors " + s.totalErrors + " -> " + folder);
            if (s.result != BuildResult.Succeeded) throw new Exception("Build gagal: " + s.result);
            if (development) return;

            string zip = Path.Combine(buildRoot, exe + "_Windows.zip");
            if (File.Exists(zip)) File.Delete(zip);
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                foreach (var file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                {
                    string rel = file.Substring(folder.Length).TrimStart('\\', '/').Replace('\\', '/');
                    if (rel.Split('/').Any(p => FPBuildTools.IsDebugFolder(p))) continue;
                    archive.CreateEntryFromFile(file, exe + "/" + rel, System.IO.Compression.CompressionLevel.Optimal);
                }
            }
            Debug.Log("[FP-BATCH] ZIP: " + zip + " (" + (new FileInfo(zip).Length / (1024f * 1024f)).ToString("0.0") + " MB)");
        }

        static void Step(string name)
        {
            Debug.Log("[FP-BATCH] === " + name + " ===");
        }
    }
}
