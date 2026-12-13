// FPSceneBuilder.cs - Final Project Grafika Komputer (Kelompok Murid Bapak)
//
// Menu "Final Project" untuk menyusun scene final "Bengkel GameBot":
//   Final Project > Build Semua                      (langkah 1 - 3 sekaligus)
//   Final Project > 1. Setup Project                 (URP, quality level optimasi, player settings)
//   Final Project > 2. Import Aset Final Project     (tekstur, model Blender, material, Shader Graph, VFX)
//   Final Project > 3. Build Scene FP_Bengkel        (satu scene, Day & Night runtime)
//   Final Project > 4. Bake Day & Night              (FPLightingBaker)
//   Final Project > 5. Bake Occlusion Culling        (FPLightingBaker)
//   Final Project > 6/7. Build Windows               (FPBuildTools)
//   Final Project > Cek Kesiapan Project             (FPBuildTools)
//
// Ruangan & properti lama dibangun ulang memakai fungsi P11SceneBuilder (Praktikum 11),
// lalu ditambah: pylon & konsol (model Blender baru), hologram, Shader Graph, VFX, lampu
// Sun + Moon dalam satu scene, panel Siang/Malam, kamera showcase tambahan, sistem optimasi
// dan benchmark.

using System;
using System.Collections.Generic;
using System.Linq;
using P11;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using P11B = P11.EditorTools.P11SceneBuilder;

namespace FP.EditorTools
{
    public static class FPSceneBuilder
    {
        public const string SceneName = "FP_Bengkel";
        public const string SceneDir = FPAssets.Root + "/Scenes";
        public static string ScenePath => SceneDir + "/" + SceneName + ".unity";
        public const string LightingSettingsPath = FPAssets.SettingsDir + "/LS_FP_BakedIndirect.lighting";

        // ------------------------------------------------------------------ tata letak (meter)
        static readonly Vector3 PylonLeft = new Vector3(-1.95f, 0f, 2.55f);
        static readonly Vector3 PylonRight = new Vector3(1.95f, 0f, 2.55f);
        static readonly Vector3 ConsolePos = new Vector3(-2.75f, 0f, 0.15f);
        const float ConsoleYaw = 180f;     // depan konsol (Blender -Y = Unity +Z) diputar menghadap -Z (arah spawn)
        static readonly Vector3 DayNightPanelPos = new Vector3(-P11B.HallX + 0.02f, 1.35f, -2.45f);
        static readonly Vector3 PedestalLightPos = new Vector3(0f, 0.55f, 2.0f);
        static readonly Vector3 BenchmarkCamPos = new Vector3(6.2f, 2.7f, -4.3f);
        static readonly Vector3 BenchmarkCamTarget = new Vector3(-1.5f, 1.0f, 1.8f);

        // ================================================================== menu
        [MenuItem("Final Project/Build Semua (Setup + Aset + Scene)", false, 0)]
        public static void BuildAll()
        {
            if (!EditorUtility.DisplayDialog("Final Project - Build Semua",
                    "Langkah ini akan:\n1. Mengatur URP + quality level SEBELUM/SESUDAH optimasi\n2. Import tekstur, model Blender, " +
                    "material, Shader Graph, VFX\n3. MEMBANGUN ULANG scene FP_Bengkel\n\nLanjutkan?", "Lanjut", "Batal"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                FPProjectSetup.Setup();
                P11B.ImportAssets();
                FPAssets.ImportAll();
                BuildScene();
                EditorUtility.DisplayDialog("Final Project selesai",
                    "Scene " + ScenePath + " sudah dibuat dan terbuka.\n\nLangkah berikutnya:\n" +
                    "4. Final Project > 4. Bake Day & Night  (± 10 detik)\n" +
                    "5. Final Project > 5. Bake Occlusion Culling\n" +
                    "Lalu tekan Play. Kontrol ada di kiri atas layar.", "OK");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Final Project gagal", e.Message, "OK");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem("Final Project/1. Setup Project (URP + Quality Level Optimasi)", false, 20)]
        public static void SetupMenu() { P11B.Guard(FPProjectSetup.Setup); }

        [MenuItem("Final Project/2. Import Aset Final Project", false, 21)]
        public static void ImportMenu()
        {
            P11B.Guard(() =>
            {
                if (AssetDatabase.LoadAssetAtPath<Material>(P11B.MatDir + "/M_Floor_Concrete.mat") == null) P11B.ImportAssets();
                FPAssets.ImportAll();
            });
        }

        [MenuItem("Final Project/3. Build Scene FP_Bengkel", false, 22)]
        public static void BuildSceneMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) P11B.Guard(BuildScene);
        }

        [MenuItem("Final Project/Reset Material Final Project ke Nilai Awal", false, 62)]
        public static void ResetMaterials()
        {
            if (!EditorUtility.DisplayDialog("Reset", "Semua material FP_* dikembalikan ke nilai awal builder. Lanjutkan?", "Reset", "Batal")) return;
            FPAssets.forceReset = true;
            try { P11B.Guard(FPAssets.ImportAll); }
            finally { FPAssets.forceReset = false; }
        }

        // ================================================================== scene
        public static void BuildScene()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(P11B.MatDir + "/M_Floor_Concrete.mat") == null) P11B.ImportAssets();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FPAssets.PrefabDir + "/P_FP_ChargingPylon.prefab") == null) FPAssets.ImportAll();
            P11B.EnsureFolder(SceneDir);
            P11B.Progress("Membangun scene " + SceneName, 0.2f);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var env = P11B.Group("Environment");
            var props = P11B.Group("Props");
            var lighting = P11B.Group("Lighting");
            var vfx = P11B.Group("VFX_Atmosfer");
            var camsRoot = P11B.Group("Cameras");
            var post = P11B.Group("PostProcessing");
            var systems = P11B.Group("Systems");

            // --- ruangan & properti Praktikum 11 (dipakai ulang)
            P11B.BuildRoom(env, true);                // + pintu taman di dinding timur
            var refs = P11B.BuildProps(props, false);
            // display sampel material (warisan P11) tidak dipakai di Final Project
            var display = props.Find("Display_Sampel_Material");
            if (display != null) UnityEngine.Object.DestroyImmediate(display.gameObject);
            var gameBot = props.Find("Area_GameBot/GameBot");
            var pedestalRing = props.Find("Area_GameBot/Pedestal_LED");
            if (pedestalRing != null) pedestalRing.GetComponent<Renderer>().sharedMaterial = FPAssets.Mat("M_FP_PedestalRing");
            foreach (var t in refs.neonTubes) t.sharedMaterial = FPAssets.Mat("M_FP_Neon");   // neon kini Shader Graph (denyut halus)

            // --- properti Final Project (model Blender buatan kelompok)
            var fp = P11B.Group("Area_FinalProject", props);
            var pylonL = Place(FPAssets.Prefab("P_FP_ChargingPylon"), fp, PylonLeft, 180f, "PylonPengisiDaya_Kiri");
            var pylonR = Place(FPAssets.Prefab("P_FP_ChargingPylon"), fp, PylonRight, 0f, "PylonPengisiDaya_Kanan");
            var console = Place(FPAssets.Prefab("P_FP_ControlConsole"), fp, ConsolePos, ConsoleYaw, "KonsolAktivasi");
            var dayNightPanel = BuildDayNightPanel(fp);

            // --- lampu & probe
            var L = BuildLights(lighting, refs);
            var garden = FPGardenBuilder.Build(env, props, lighting);     // latar luar + taman kecil

            // --- atmosfer & VFX
            var dustAula = Place(FPAssets.Prefab("P_VFX_DustMotes"), vfx, new Vector3(0f, 2.1f, 0f), 0f, "VFX_Debu_Aula");
            var shafts = new List<Renderer>(L.skylightPanels);     // objek khusus Siang (berkas cahaya + panel atap kaca)
            var dust = new List<ParticleSystemRenderer> { dustAula.GetComponent<ParticleSystemRenderer>() };
            Vector3 sunDir = L.sun.transform.forward;
            int w = 0;
            foreach (float z in new[] { -2.5f, 2.5f })
            {
                w++;
                var go = new GameObject("BerkasCahaya_Jendela" + w);
                go.transform.SetParent(vfx, false);
                go.transform.position = new Vector3(P11B.HallX + P11B.T * 0.5f, 2.1f, z);
                go.AddComponent<MeshFilter>().sharedMesh = FPAssets.LightShaftMesh("LightShaft_Jendela" + w, 2.0f, 2.2f, sunDir, 4.6f);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = FPAssets.Mat("M_FX_LightShaft");
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                shafts.Add(mr);
                var beam = Place(FPAssets.Prefab("P_VFX_DustBeam"), vfx, go.transform.position + sunDir * 2.2f, 0f, "VFX_Debu_Berkas" + w);
                var br = beam.GetComponent<ParticleSystemRenderer>();
                shafts.Add(br);
                dust.Add(br);
            }
            var burst = Place(FPAssets.Prefab("P_VFX_ActivationBurst"), vfx, P11B.GameBotPos + new Vector3(0f, 0.03f, 0f), 0f, "VFX_BurstAktivasi");

            // --- player (sama seperti P11)
            var player = new GameObject("Player");
            player.transform.position = P11B.SpawnPos;
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.35f; cc.slopeLimit = 45f; cc.skinWidth = 0.04f;
            var camGo = new GameObject("PlayerCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.65f, 0);
            var playerCam = P11B.SetupCamera(camGo.AddComponent<Camera>(), 70f);
            camGo.AddComponent<AudioListener>();
            var fpc = player.AddComponent<FirstPersonController>();
            fpc.Configure(camGo.transform);
            var interactor = player.AddComponent<PlayerInteractor>();
            interactor.Configure(playerCam);
            var head = BuildAvatar(player.transform, fpc);
            interactor.ConfigureReach(head);
            // player di layer Ignore Raycast: raycast interaksi & kamera tidak mengenai tubuh sendiri
            foreach (var t in player.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;

            // --- post-processing: dua Global Volume (bobot diatur DayNightController) + DOF shot 2
            var dayVol = GlobalVolume(post, "Global Volume - Day", "PP_Day", 0, 1f);
            var nightVol = GlobalVolume(post, "Global Volume - Night", "PP_Night", 0, 0f);
            var dofGo = new GameObject("Volume_DOF_Shot2");
            dofGo.transform.SetParent(post, false);
            var dv = dofGo.AddComponent<Volume>();
            dv.isGlobal = true;
            dv.priority = 10;
            dv.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(P11B.SettingsDir + "/PP_DOF_Shot.asset");
            dofGo.SetActive(false);

            // --- kamera showcase (P11 shot 1-4 + Final Project shot 5-8)
            Vector3 face = P11B.GameBotPos + new Vector3(0f, 1.8f, -0.4f);
            var shots = new List<CameraShotDirector.Shot>
            {
                P11B.Shot(camsRoot, "Shot 1 - Overview Bengkel", new Vector3(6.3f, 3.6f, -4.5f), new Vector3(-0.5f, 1.0f, 1.5f), 60f, null),
                P11B.Shot(camsRoot, "Shot 2 - GameBot Close-up (DOF)", new Vector3(0.9f, 1.9f, -0.25f), face, 32f, dofGo),
                P11B.Shot(camsRoot, "Shot 3 - Meja Kerja & Tool Chest", new Vector3(-1.8f, 1.7f, 2.3f), new Vector3(-4.4f, 1.1f, 4.3f), 50f, null),
                P11B.Shot(camsRoot, "Shot 4 - Pintu Gudang", new Vector3(-2.0f, 1.7f, -2.6f), new Vector3(-7f, 1.2f, 0f), 55f, null),
                P11B.Shot(camsRoot, "Shot 5 - Konsol & Hologram", new Vector3(-0.7f, 1.75f, -1.9f), new Vector3(-2.45f, 1.15f, 0.25f), 52f, null),
                P11B.Shot(camsRoot, "Shot 6 - Pylon Pengisi Daya", new Vector3(3.5f, 0.6f, 0.8f), new Vector3(1.95f, 1.45f, 2.55f), 45f, null),
                P11B.Shot(camsRoot, "Shot 7 - Orbit GameBot (sinematik)", new Vector3(0f, 2f, -2.5f), P11B.GameBotPos, 50f, null),
                P11B.Shot(camsRoot, "Shot 8 - Taman & Fasad Bengkel", new Vector3(19.0f, 2.3f, -7.3f), new Vector3(10.0f, 1.3f, 0.8f), 58f, null),
                P11B.Shot(camsRoot, "Shot 9 - Benchmark (posisi tetap)", BenchmarkCamPos, BenchmarkCamTarget, 60f, null),
            };
            shots[6].camera.gameObject.AddComponent<CameraOrbit>().Configure(P11B.GameBotPos, 4.6f, 2.0f, 1.3f, 10f, 200f);
            int benchmarkShot = shots.Count - 1;
            var allCams = new List<Camera> { playerCam };
            allCams.AddRange(shots.Select(s => s.camera));

            // --- sistem
            var hud = systems.gameObject.AddComponent<P11HUD>();
            hud.Configure(player.transform);
            systems.gameObject.AddComponent<ScreenFader>();
            var director = systems.gameObject.AddComponent<CameraShotDirector>();
            director.Configure(playerCam, fpc, interactor, shots.ToArray());

            var switcher = systems.gameObject.AddComponent<LightingScenarioSwitcher>();
            switcher.SetReflectionProbes(L.reflectionProbes);
            var dayNight = systems.gameObject.AddComponent<DayNightController>();
            dayNight.Configure(L.sun, L.moon,
                AssetDatabase.LoadAssetAtPath<Material>(P11B.MatDir + "/M_Sky_Day.mat"),
                AssetDatabase.LoadAssetAtPath<Material>(P11B.MatDir + "/M_Sky_Night.mat"),
                dayVol, nightVol, L.lampSwitch, L.neonLight, shafts.ToArray(), dust.ToArray(), switcher);
            dayNight.SetDayOnlyLights(L.windowSkylights);
            dayNight.SetNightOnlyObjects(garden.nightOnly.ToArray());
            dayNight.SetNightSwitches(L.nightSwitches);
            // siang sedikit lebih terang (exposure) agar detail interior terbaca
            var ppDay = AssetDatabase.LoadAssetAtPath<VolumeProfile>(P11B.SettingsDir + "/PP_Day.asset");
            if (ppDay != null && ppDay.TryGet(out ColorAdjustments dayColor))
            {
                dayColor.postExposure.Override(0.5f);
                EditorUtility.SetDirty(ppDay);
            }
            var panelStatus = dayNightPanel.transform.Find("Status");
            var panelIndicator = dayNightPanel.transform.Find("Indikator");
            dayNightPanel.Configure(dayNight, panelStatus != null ? panelStatus.GetComponent<TextMesh>() : null,
                                    panelIndicator != null ? panelIndicator.GetComponent<Renderer>() : null);

            // --- konsol aktivasi: hubungkan Shader Graph, VFX, lampu, GameBot
            var activator = console.AddComponent<GameBotActivator>();
            var consoleModel = console.transform.GetChild(0);
            var button = FPAssets.FindDeep(consoleModel, "ActivateButton");
            var hologram = console.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Hologram_GameBot");
            var sparkle = console.GetComponentsInChildren<ParticleSystem>(true).FirstOrDefault(p => p.name.StartsWith("P_VFX_HoloSparkle", StringComparison.Ordinal));
            var pylonRenderers = pylonL.GetComponentsInChildren<Renderer>(true).Concat(pylonR.GetComponentsInChildren<Renderer>(true))
                                       .Where(r => !(r is ParticleSystemRenderer)).ToArray();
            var arcs = pylonL.GetComponentsInChildren<ParticleSystem>(true).Concat(pylonR.GetComponentsInChildren<ParticleSystem>(true)).ToArray();
            var pylonLights = pylonL.GetComponentsInChildren<Light>(true).Concat(pylonR.GetComponentsInChildren<Light>(true)).ToArray();
            var consoleRenderers = consoleModel.GetComponentsInChildren<Renderer>(true)
                                               .Where(r => r.transform != hologram && !(r is ParticleSystemRenderer)).ToArray();
            activator.Configure(button, consoleRenderers, console.GetComponent<AudioSource>(), pylonRenderers,
                pedestalRing != null ? pedestalRing.GetComponent<Renderer>() : null,
                hologram != null ? hologram.gameObject : null, hologram != null ? hologram.GetComponent<Renderer>() : null,
                gameBot != null ? gameBot.GetComponentsInChildren<Renderer>().FirstOrDefault() : null,
                burst.GetComponent<ParticleSystem>(), arcs, sparkle, L.pedestalLight, pylonLights);

            // --- optimasi & benchmark
            var optimization = systems.gameObject.AddComponent<OptimizationToggle>();
            optimization.Configure(allCams.ToArray(), SmallShadowCasters(props), new[] { L.monitorLight },
                new[] { dayVol, nightVol }, new[] { dustAula.GetComponent<ParticleSystem>() });
            var stats = systems.gameObject.AddComponent<FPStatsOverlay>();
            stats.Configure(optimization);
            var bench = systems.gameObject.AddComponent<FPBenchmark>();
            bench.Configure(director, benchmarkShot, dayNight, activator, optimization);
            var controls = systems.gameObject.AddComponent<FPSceneControls>();
            controls.Configure(allCams.ToArray(), director, dayNight, optimization, bench, stats, activator);

            // --- kaca jendela bukan penghalang (occluder) untuk Occlusion Culling: tanah luar tetap terlihat
            foreach (var t in env.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Kaca"))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(t.gameObject) & ~StaticEditorFlags.OccluderStatic);

            // --- suasana awal = Day (editor), setelan bake
            dayNight.ApplyState(false, false);
            ApplyLightingSettings();
            foreach (var c in allCams) c.useOcclusionCulling = true;

            P11B.Progress("Menyimpan scene", 0.9f);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[FP] Scene dibuat: " + ScenePath + ". Lanjutkan: Final Project > 4. Bake Day & Night.");
        }

        // ================================================================== bagian scene
        static GameObject Place(GameObject prefab, Transform parent, Vector3 pos, float yaw, string name)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.name = name;
            return go;
        }

        static Volume GlobalVolume(Transform parent, string name, string profile, int priority, float weight)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = priority;
            v.weight = weight;
            v.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(P11B.SettingsDir + "/" + profile + ".asset");
            return v;
        }

        static DayNightPanel BuildDayNightPanel(Transform parent)
        {
            var root = P11B.Group("Panel_SiangMalam", parent);
            root.position = DayNightPanelPos;
            root.rotation = Quaternion.Euler(0f, 90f, 0f);       // menghadap +X (ke dalam aula)
            P11B.Box("Pelat", root, Vector3.zero, new Vector3(0.5f, 0.62f, 0.03f), P11B.Mat("M_Plastic_Dark"), false);
            P11B.Box("Layar", root, new Vector3(0f, 0.09f, 0.017f), new Vector3(0.42f, 0.2f, 0.005f), P11B.Mat("M_Metal_Dark"), false);
            // TextMeshFit menskalakan teks agar pas di kotaknya (SIANG/MALAM ikut disesuaikan saat berganti)
            P11B.Text("Judul", root, new Vector3(0f, 0.25f, 0.022f), Quaternion.identity, "WAKTU", 0.006f, new Color(0.6f, 0.9f, 1f), new Vector2(0.34f, 0.085f), 1.2f);
            P11B.Text("Status", root, new Vector3(0f, 0.09f, 0.022f), Quaternion.identity, "SIANG", 0.008f, Color.white, new Vector2(0.36f, 0.13f), 1.2f);
            var ind = P11B.Box("Indikator", root, new Vector3(0f, -0.17f, 0.02f), new Vector3(0.16f, 0.08f, 0.012f), P11B.Mat("M_Indicator"), false, false);
            ind.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.6f, 0.75f, 0.15f);
            // teks dunia dibaca dari depan panel: TextMesh menghadap -Z lokal -> diputar 180
            foreach (var tm in root.GetComponentsInChildren<TextMesh>()) tm.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            return root.gameObject.AddComponent<DayNightPanel>();
        }

        /// <summary>
        /// Avatar player dari primitive (teknisi bengkel: baju kerja, rompi reflektif, helm proyek dengan
        /// senter kepala). Terlihat di third-person, beranimasi jalan (PlayerAvatar), dan memberi bayangan.
        /// Mengembalikan transform kepala (titik jangkauan interaksi).
        /// </summary>
        static Transform BuildAvatar(Transform player, FirstPersonController fpc)
        {
            var suit = P11B.LitMaterial("M_FP_Avatar_Baju", new P11B.LitSpec { baseColor = new Color(0.16f, 0.24f, 0.36f), smoothness = 0.3f });
            var dark = P11B.LitMaterial("M_FP_Avatar_Sepatu", new P11B.LitSpec { baseColor = new Color(0.05f, 0.05f, 0.055f), smoothness = 0.45f });
            var skin = P11B.LitMaterial("M_FP_Avatar_Kulit", new P11B.LitSpec { baseColor = new Color(0.78f, 0.58f, 0.45f), smoothness = 0.35f });
            var helmet = P11B.LitMaterial("M_FP_Avatar_Helm", new P11B.LitSpec { baseColor = new Color(1f, 0.55f, 0.08f), smoothness = 0.7f });
            var stripe = P11B.LitMaterial("M_FP_Avatar_Reflektif", new P11B.LitSpec
            {
                baseColor = new Color(1f, 0.6f, 0.1f), smoothness = 0.6f, emission = new Color(1f, 0.55f, 0.1f) * 0.7f,
            });

            var renderers = new List<Renderer>();
            var root = P11B.Group("Avatar", player);
            GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
            {
                var go = GameObject.CreatePrimitive(type);
                go.name = name;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(parent, false);
                go.transform.localPosition = pos;
                go.transform.localScale = scale;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                renderers.Add(r);
                return go;
            }
            Transform Pivot(string name, Transform parent, Vector3 pos)
            {
                var t = P11B.Group(name, parent);
                t.localPosition = pos;
                return t;
            }

            // kaki (pivot di pinggul)
            var legL = Pivot("Kaki_Kiri", root, new Vector3(-0.11f, 0.9f, 0f));
            var legR = Pivot("Kaki_Kanan", root, new Vector3(0.11f, 0.9f, 0f));
            foreach (var leg in new[] { legL, legR })
            {
                Part(PrimitiveType.Capsule, "Paha_Betis", leg, new Vector3(0f, -0.44f, 0f), new Vector3(0.16f, 0.44f, 0.16f), suit);
                Part(PrimitiveType.Cube, "Sepatu", leg, new Vector3(0f, -0.86f, 0.04f), new Vector3(0.15f, 0.09f, 0.26f), dark);
            }
            // tubuh (naik-turun saat berjalan)
            var body = Pivot("Tubuh", root, Vector3.zero);
            Part(PrimitiveType.Cube, "Pinggul", body, new Vector3(0f, 0.96f, 0f), new Vector3(0.34f, 0.16f, 0.22f), suit);
            Part(PrimitiveType.Capsule, "Badan", body, new Vector3(0f, 1.26f, 0f), new Vector3(0.4f, 0.3f, 0.26f), suit);
            foreach (var y in new[] { 1.17f, 1.33f })
            {
                Part(PrimitiveType.Cube, "Strip_Depan", body, new Vector3(0f, y, 0.125f), new Vector3(0.36f, 0.045f, 0.03f), stripe);
                Part(PrimitiveType.Cube, "Strip_Belakang", body, new Vector3(0f, y, -0.125f), new Vector3(0.36f, 0.045f, 0.03f), stripe);
            }
            Part(PrimitiveType.Cylinder, "Leher", body, new Vector3(0f, 1.58f, 0f), new Vector3(0.1f, 0.04f, 0.1f), skin);
            var headGo = Part(PrimitiveType.Sphere, "Kepala", body, new Vector3(0f, 1.7f, 0f), Vector3.one * 0.24f, skin);
            Part(PrimitiveType.Sphere, "Helm", body, new Vector3(0f, 1.755f, 0f), new Vector3(0.27f, 0.2f, 0.27f), helmet);
            Part(PrimitiveType.Cylinder, "Helm_Pinggir", body, new Vector3(0f, 1.74f, 0.02f), new Vector3(0.31f, 0.008f, 0.31f), helmet);
            // lengan (pivot di bahu)
            var armL = Pivot("Lengan_Kiri", body, new Vector3(-0.25f, 1.5f, 0f));
            var armR = Pivot("Lengan_Kanan", body, new Vector3(0.25f, 1.5f, 0f));
            foreach (var arm in new[] { armL, armR })
            {
                Part(PrimitiveType.Capsule, "Lengan", arm, new Vector3(0f, -0.3f, 0f), new Vector3(0.11f, 0.3f, 0.11f), suit);
                Part(PrimitiveType.Sphere, "Tangan", arm, new Vector3(0f, -0.63f, 0f), Vector3.one * 0.1f, skin);
            }
            foreach (var r in renderers) r.shadowCastingMode = ShadowCastingMode.On;

            // senter kepala (menerangi arah pandang saat malam) + rim light lembut agar tubuh terbaca dalam gelap
            var lampGo = new GameObject("Senter_Kepala");
            lampGo.transform.SetParent(body, false);
            lampGo.transform.localPosition = new Vector3(0f, 1.79f, 0.15f);
            lampGo.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            var headlamp = lampGo.AddComponent<Light>();
            headlamp.type = LightType.Spot;
            headlamp.color = new Color(1f, 0.95f, 0.85f);
            headlamp.intensity = 2.5f;
            headlamp.range = 8f;
            headlamp.spotAngle = 55f;
            headlamp.innerSpotAngle = 30f;
            headlamp.shadows = LightShadows.None;
            headlamp.lightmapBakeType = LightmapBakeType.Realtime;
            var rim = P11B.PointLight(root, "RimLight_Avatar", player.position + new Vector3(0f, 2.3f, -0.9f),
                new Color(0.75f, 0.85f, 1f), 0.7f, 3f, LightmapBakeType.Realtime, LightShadows.None);
            rim.transform.localPosition = new Vector3(0f, 2.3f, -0.9f);

            root.gameObject.AddComponent<PlayerAvatar>().Configure(fpc, body, legL, legR, armL, armR);
            fpc.ConfigureAvatar(renderers.ToArray(), true);
            return headGo.transform;
        }

        class LightRefs
        {
            public Light sun, moon, neonLight, monitorLight, pedestalLight;
            public Light[] windowSkylights;
            public Renderer[] skylightPanels;
            public LightSwitch lampSwitch;
            public LightSwitch[] nightSwitches;
            public ReflectionProbe[] reflectionProbes;
        }

        /// <summary>Lampu gantung industri: spot (bayangan Soft) + cahaya dalam kap + halo menghadap kamera.</summary>
        static void HangingLamp(Transform root, Vector3 pos, string name, float intensity, float angle, float inner, float range,
                                Material glowMat, List<Light> lights, List<Renderer> renderers, List<GameObject> glows)
        {
            var lamp = P11B.Place("P_HangingLamp", root, pos, 0f, name);
            renderers.AddRange(lamp.GetComponentsInChildren<Renderer>(true));
            foreach (var spot in lamp.GetComponentsInChildren<Light>(true).Where(l => l.type == LightType.Spot))
            {
                spot.intensity = intensity;
                spot.spotAngle = angle;
                spot.innerSpotAngle = inner;
                spot.range = range;
                spot.shadows = LightShadows.Soft;
                spot.shadowNormalBias = 0.6f;
            }
            // cahaya di dalam kap: kap & badan lampu terlihat menyala dari sumbernya
            P11B.PointLight(lamp.transform, "Cahaya_DalamKap", lamp.transform.position + new Vector3(0f, 0.14f, 0f),
                new Color(1f, 0.8f, 0.55f), 1.6f, 0.9f, LightmapBakeType.Realtime, LightShadows.None);
            // halo di mulut kap, selalu menghadap kamera (terlihat juga dari atas)
            var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glow.name = "Halo_Bohlam";
            Object.DestroyImmediate(glow.GetComponent<Collider>());
            glow.transform.SetParent(lamp.transform, false);
            glow.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            var gr = glow.GetComponent<MeshRenderer>();
            gr.sharedMaterial = glowMat;
            gr.shadowCastingMode = ShadowCastingMode.Off;
            gr.receiveShadows = false;
            gr.lightProbeUsage = LightProbeUsage.Off;
            gr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            glow.AddComponent<CameraFacingGlow>();
            glows.Add(glow);
            foreach (var l in lamp.GetComponentsInChildren<Light>(true)) { l.lightmapBakeType = LightmapBakeType.Realtime; lights.Add(l); }
        }

        /// <summary>
        /// Lampu plafon TL di empat penjuru aula (di luar jangkauan lampu gantung yang terpusat ke GameBot).
        /// Spot lebar tanpa bayangan (murah): fungsinya cahaya umum malam, bukan pembentuk bayangan.
        /// </summary>
        static LightSwitch CeilingLights(Transform lighting, Transform props)
        {
            var root = P11B.Group("Lampu_Plafon_TL (Realtime)", lighting);
            var tubeMat = P11B.LitMaterial("M_FP_LampuTL", new P11B.LitSpec
            {
                baseColor = new Color(0.95f, 0.97f, 1f), smoothness = 0.6f, emission = new Color(0.9f, 0.95f, 1f) * 3f,
            });
            var lights = new List<Light>();
            var tubes = new List<Renderer>();
            foreach (var p in new[] { new Vector2(-5f, -2.8f), new Vector2(-5f, 3.2f), new Vector2(5f, -2.8f), new Vector2(5f, 3.2f) })
            {
                var unit = P11B.Group("LampuTL", root);
                unit.position = new Vector3(p.x, P11B.H, p.y);
                P11B.Box("Rumah", unit, new Vector3(0f, -0.03f, 0f), new Vector3(0.24f, 0.06f, 1.3f), P11B.Mat("M_Metal_Dark"), false, false);
                var tube = P11B.Box("Tabung", unit, new Vector3(0f, -0.07f, 0f), new Vector3(0.12f, 0.03f, 1.2f), tubeMat, false, false);
                var tr = tube.GetComponent<MeshRenderer>();
                tr.shadowCastingMode = ShadowCastingMode.Off;
                tubes.Add(tr);
                var go = new GameObject("Cahaya_TL");
                go.transform.SetParent(unit, false);
                go.transform.position = unit.position + new Vector3(0f, -0.12f, 0f);
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);       // memancar ke bawah
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.spotAngle = 150f;                 // lebar: ikut menerangi dinding, bukan hanya lantai
                l.innerSpotAngle = 90f;
                l.range = 10f;
                l.intensity = 20f;                  // dipasang di plafon 4.5 m: perlu intensitas tinggi (falloff 1/d^2)
                l.color = new Color(0.92f, 0.96f, 1f);
                l.shadows = LightShadows.None;
                l.lightmapBakeType = LightmapBakeType.Realtime;
                l.enabled = false;
                lights.Add(l);
            }
            // saklar di dinding barat, di sebelah saklar lampu bengkel
            return WallSwitch(props, "Saklar_Lampu_Plafon", new Vector3(-P11B.HallX + 0.02f, 1.3f, -1.75f), 90f,
                              "Lampu plafon", lights.ToArray(), tubes.ToArray(), new GameObject[0]);
        }

        /// <summary>Gudang: lampu gantung (Realtime, bayangan Soft) + saklar di samping pintu gudang (sisi aula).</summary>
        static LightSwitch StoreLights(Transform lighting, Transform props, Material glowMat)
        {
            var root = P11B.Group("Lampu_Gudang (Realtime)", lighting);
            var lights = new List<Light>();
            var renderers = new List<Renderer>();
            var glows = new List<GameObject>();
            HangingLamp(root, new Vector3((P11B.StoreX - P11B.HallX) / 2f, P11B.H - 1.355f, 0f), "LampuGantung_Gudang",
                        12f, 120f, 65f, 7f, glowMat, lights, renderers, glows);
            foreach (var l in lights) l.enabled = false;
            foreach (var g in glows) g.SetActive(false);
            return WallSwitch(props, "Saklar_Lampu_Gudang", new Vector3(-P11B.HallX + 0.02f, 1.3f, 1.0f), 90f,
                              "Lampu gudang", lights.ToArray(), renderers.ToArray(), glows.ToArray());
        }

        /// <summary>Saklar dinding (pelat, tuas, indikator) - bentuk sama dengan saklar lampu bengkel P11.</summary>
        static LightSwitch WallSwitch(Transform parent, string name, Vector3 pos, float yaw, string label,
                                      Light[] lights, Renderer[] emissive, GameObject[] glows)
        {
            var sw = P11B.Group(name, parent);
            sw.position = pos;
            sw.rotation = Quaternion.Euler(0f, yaw, 0f);
            P11B.Box("Pelat", sw, Vector3.zero, new Vector3(0.14f, 0.22f, 0.02f), P11B.Mat("M_Plastic_Dark"), false);
            var lever = P11B.Group("Tuas", sw);
            lever.localPosition = new Vector3(0f, 0f, 0.015f);
            P11B.Box("Tuas_Mesh", lever, new Vector3(0f, 0.03f, 0f), new Vector3(0.03f, 0.07f, 0.03f), P11B.Mat("M_Exp_Logam"), false, false);
            var ind = P11B.Box("Indikator", sw, new Vector3(0f, 0.085f, 0.012f), new Vector3(0.025f, 0.025f, 0.01f), P11B.Mat("M_Indicator"), false, false);
            sw.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.3f, 0.4f, 0.15f);
            var s = sw.gameObject.AddComponent<LightSwitch>();
            s.Configure(label, lights, emissive, false, lever, ind.GetComponent<Renderer>());
            s.ConfigureGlow(glows);
            return s;
        }

        /// <summary>
        /// Hierarki pencahayaan:
        ///   main    : Sun (Day) / Moon (Night)  -> Mixed, Baked Indirect
        ///   pendukung: ambient/skybox (baked), lampu gantung (Realtime, saklar), monitor (Mixed), area gudang (Baked)
        ///   aksen   : neon (Realtime), pedestal & pylon (Realtime, cyan), emission + Bloom, berkas cahaya jendela
        /// </summary>
        static LightRefs BuildLights(Transform lighting, P11B.PropRefs props)
        {
            var refs = new LightRefs();
            refs.sun = Directional(lighting, "Sun Light (Directional, Mixed)", Quaternion.Euler(32f, -115f, 0f),
                new Color(1.0f, 0.95f, 0.87f), 2.8f, 0.95f);
            refs.moon = Directional(lighting, "Moon Light (Directional, Mixed)", Quaternion.Euler(28f, -100f, 0f),
                new Color(0.55f, 0.67f, 1.0f), 0.35f, 0.8f);
            refs.moon.enabled = false;

            // lampu gantung: REALTIME agar saklar mematikan cahayanya sepenuhnya (tidak ada sisa di lightmap)
            var lampRoot = P11B.Group("Lampu_Gantung (Realtime)", lighting);
            float lampY = P11B.H - 1.355f;
            // Hierarki: lampu tengah = KEY (tepat di depan-atas GameBot, sorot sempit & terang),
            // kiri/kanan = FILL simetris terhadap GameBot (sorot lebar, lebih redup). Fokus visual = GameBot.
            var lamps = new[]
            {
                (pos: new Vector3(-3.4f, lampY, P11B.GameBotPos.z - 0.4f), intensity: 7f, angle: 100f, inner: 55f, name: "LampuGantung_1 (Fill Kiri)"),
                (pos: new Vector3(0f, lampY, P11B.GameBotPos.z - 0.8f), intensity: 18f, angle: 70f, inner: 35f, name: "LampuGantung_2 (Key, GameBot)"),
                (pos: new Vector3(3.4f, lampY, P11B.GameBotPos.z - 0.4f), intensity: 7f, angle: 100f, inner: 55f, name: "LampuGantung_3 (Fill Kanan)"),
            };
            // bohlam lebih terang (konversi P11 membatasi emission x3)
            var bulbMat = P11B.Mat("M_hanging_industrial_lamp");
            bulbMat.SetColor("_EmissionColor", Color.white * 6f);
            EditorUtility.SetDirty(bulbMat);
            // layar monitor bergaya terminal: latar biru gelap agar teks cyan terbaca (sebelumnya layar putih + Bloom menelan teks)
            var screenMat = P11B.Mat("M_Emission_Screen");
            screenMat.SetColor("_EmissionColor", new Color(0.02f, 0.14f, 0.26f) * 1.4f);
            EditorUtility.SetDirty(screenMat);
            // langit malam: Skybox/Procedural menghitung atmosfer dari arah "matahari" (= bulan saat malam),
            // jadi exposure diturunkan dan atmosfer ditipiskan agar jendela tidak tampak seperti siang
            var nightSky = P11B.Mat("M_Sky_Night");
            nightSky.SetFloat("_Exposure", 0.035f);
            nightSky.SetFloat("_AtmosphereThickness", 0.3f);
            nightSky.SetColor("_SkyTint", new Color(0.18f, 0.22f, 0.4f));
            EditorUtility.SetDirty(nightSky);
            var glowMat = FPAssets.UnlitAdditiveMat("M_FX_LampGlow", "SoftDot", new Color(2.4f, 1.7f, 1.0f, 0.85f));
            var lampLights = new List<Light>();
            var lampRenderers = new List<Renderer>();
            var glows = new List<GameObject>();
            foreach (var d in lamps)
                HangingLamp(lampRoot, d.pos, d.name, d.intensity, d.angle, d.inner, 9f, glowMat, lampLights, lampRenderers, glows);
            foreach (var l in lampLights) l.enabled = false;      // suasana awal Day: lampu mati
            foreach (var g in glows) g.SetActive(false);
            refs.lampSwitch = props.switchRoot.gameObject.AddComponent<LightSwitch>();
            refs.lampSwitch.Configure("Lampu bengkel", lampLights.ToArray(), lampRenderers.ToArray(), false, props.switchLever, props.switchIndicator);
            refs.lampSwitch.ConfigureGlow(glows.ToArray());

            // --- lampu malam tambahan (Realtime, masing-masing punya saklar; menyala otomatis saat Malam)
            var propsRoot = props.switchRoot.parent;
            refs.nightSwitches = new[]
            {
                CeilingLights(lighting, propsRoot),
                StoreLights(lighting, propsRoot, glowMat),
            };

            refs.neonLight = P11B.PointLight(lighting, "Neon_PointLight (Realtime)", props.neonSign.position + new Vector3(0, 0, -0.5f),
                new Color(0.1f, 0.85f, 1f), 1.2f, 4f, LightmapBakeType.Realtime, LightShadows.None);
            props.neonSign.gameObject.AddComponent<NeonColorChanger>().Configure("Papan neon", props.neonTubes, refs.neonLight, 4f);
            refs.monitorLight = P11B.PointLight(lighting, "Monitor_PointLight (Mixed)", props.monitorPos, new Color(0.3f, 0.7f, 1f), 1.2f, 2.5f,
                LightmapBakeType.Mixed, LightShadows.Soft);
            refs.pedestalLight = P11B.PointLight(lighting, "Pedestal_PointLight (Realtime, aktivasi)", PedestalLightPos,
                new Color(0.2f, 0.85f, 1f), 0f, 4.5f, LightmapBakeType.Realtime, LightShadows.None);

            var areaGo = new GameObject("Gudang_AreaLight (Baked)");
            areaGo.transform.SetParent(lighting, false);
            areaGo.transform.position = new Vector3((P11B.StoreX + -P11B.HallX) / 2, P11B.H - 0.05f, 0f);
            areaGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var area = areaGo.AddComponent<Light>();
            area.type = LightType.Rectangle;
            area.areaSize = new Vector2(1.4f, 0.6f);
            area.color = new Color(1f, 0.88f, 0.72f);
            area.intensity = 5f;
            area.lightmapBakeType = LightmapBakeType.Baked;

            // skylight jendela (Siang saja, Baked): cahaya langit yang masuk lewat seluruh bukaan jendela,
            // bukan hanya petak sinar matahari langsung. Ikut di-bake ke lightmap Day -> tanpa biaya runtime.
            var skylights = new List<Light>();
            foreach (float z in new[] { -2.5f, 2.5f })
            {
                var go = new GameObject("Skylight_Jendela (Baked, Siang)");
                go.transform.SetParent(lighting, false);
                go.transform.position = new Vector3(P11B.HallX - 0.08f, 2.1f, z);
                go.transform.rotation = Quaternion.Euler(0f, -90f, 0f);     // memancar ke -X (ke dalam aula)
                var l = go.AddComponent<Light>();
                l.type = LightType.Rectangle;
                l.areaSize = new Vector2(2.0f, 2.2f);
                l.color = new Color(0.82f, 0.9f, 1.0f);
                l.intensity = 8f;
                l.lightmapBakeType = LightmapBakeType.Baked;
                skylights.Add(l);
            }
            // jendela atap kaca di bagian depan aula (area terjauh dari jendela timur): panel kaca bercahaya
            // terlihat di plafon + Area Light Baked ke bawah. Keduanya hanya aktif di Siang.
            var roofMat = P11B.LitMaterial("M_FP_AtapKaca", new P11B.LitSpec
            {
                baseColor = new Color(0.85f, 0.92f, 1f), smoothness = 0.9f, emission = new Color(0.8f, 0.9f, 1f) * 2.2f,
            });
            var panels = new List<Renderer>();
            foreach (float x in new[] { -2.8f, 2.8f })
            {
                var panel = P11B.Box("AtapKaca_Panel (Siang)", lighting, new Vector3(x, P11B.H - 0.01f, -1.2f), new Vector3(2.4f, 0.02f, 1.6f), roofMat, false, false);
                var pr = panel.GetComponent<MeshRenderer>();
                pr.shadowCastingMode = ShadowCastingMode.Off;
                panels.Add(pr);
                var go = new GameObject("AtapKaca_AreaLight (Baked, Siang)");
                go.transform.SetParent(lighting, false);
                go.transform.position = new Vector3(x, P11B.H - 0.04f, -1.2f);
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);       // memancar ke bawah
                var l = go.AddComponent<Light>();
                l.type = LightType.Rectangle;
                l.areaSize = new Vector2(2.4f, 1.6f);
                l.color = new Color(0.9f, 0.95f, 1.0f);
                l.intensity = 9f;
                l.lightmapBakeType = LightmapBakeType.Baked;
                skylights.Add(l);
            }
            refs.windowSkylights = skylights.ToArray();
            refs.skylightPanels = panels.ToArray();

            var probes = P11B.Group("Probes", lighting);
            P11B.ReflectionProbeAt(probes, "ReflectionProbe_Aula", new Vector3(0, P11B.H / 2, 0), new Vector3(2 * P11B.HallX, P11B.H, 2 * P11B.HallZ));
            P11B.ReflectionProbeAt(probes, "ReflectionProbe_Gudang", new Vector3((P11B.StoreX + -P11B.HallX) / 2, P11B.H / 2, 0),
                new Vector3(-P11B.HallX - P11B.StoreX, P11B.H, 2 * P11B.StoreZ));
            refs.reflectionProbes = probes.GetComponentsInChildren<ReflectionProbe>();
            var lpg = new GameObject("LightProbeGroup").AddComponent<LightProbeGroup>();
            lpg.transform.SetParent(probes, false);
            var pts = new List<Vector3>();
            foreach (var y in new[] { 0.5f, 2.0f, 3.8f })
            {
                for (float x = -6f; x <= 6.01f; x += 2f) for (float z = -4f; z <= 4.01f; z += 2f) pts.Add(new Vector3(x, y, z));
                for (float x = -11f; x <= -8f; x += 1.5f) for (float z = -2f; z <= 2.01f; z += 2f) pts.Add(new Vector3(x, y, z));
            }
            lpg.probePositions = pts.ToArray();
            return refs;
        }

        static Light Directional(Transform parent, string name, Quaternion rot, Color c, float intensity, float shadowStrength)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.rotation = rot;
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = c;
            l.intensity = intensity;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = shadowStrength;
            l.lightmapBakeType = LightmapBakeType.Mixed;
            return l;
        }

        /// <summary>Properti kecil yang bayangannya dimatikan pada mode SESUDAH optimasi.</summary>
        static Renderer[] SmallShadowCasters(Transform props)
        {
            string[] prefixes = { "Peti_", "Drum_", "KursiLogam_", "Sampel_", "MetalToolChest", "Monitor_Diagnostik", "Saklar_Lampu", "Tanda_Gudang", "Panel_SiangMalam" };
            return props.GetComponentsInChildren<Transform>(true)
                        .Where(t => prefixes.Any(p => t.name.StartsWith(p, StringComparison.Ordinal)))
                        .SelectMany(t => t.GetComponentsInChildren<Renderer>(true))
                        .Where(r => !(r is ParticleSystemRenderer) && r.shadowCastingMode != ShadowCastingMode.Off)
                        .Distinct().ToArray();
        }

        public static LightingSettings ApplyLightingSettings()
        {
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingSettingsPath);
            if (ls == null)
            {
                ls = new LightingSettings { name = "LS_FP_BakedIndirect" };
                ls.bakedGI = true;
                ls.realtimeGI = false;
                ls.mixedBakeMode = MixedLightingMode.IndirectOnly;   // Baked Indirect: bayangan langsung tetap real-time
                ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
                ls.lightmapResolution = 16f;
                ls.lightmapMaxSize = 1024;
                ls.lightmapPadding = 2;
                ls.ao = true;
                ls.aoMaxDistance = 1f;
                ls.directionalityMode = LightmapsMode.CombinedDirectional;
                AssetDatabase.CreateAsset(ls, LightingSettingsPath);
            }
            Lightmapping.lightingSettings = ls;
            return ls;
        }
    }
}
