// FPMission.cs - Final Project: misi part GameBot + pemindai + kalibrasi + lengan melambai.
//
//  - Mesh GameBot (satu mesh dari Blender) dipecah otomatis: badan + lengan kiri + lengan kanan (pivot di bahu),
//    lightmap UV (uv2) tetap sama sehingga badan tidak perlu di-bake ulang. Lengan kanan melambai saat GameBot aktif.
//  - 4 part: Chip AI (sudah terpasang), Sel Baterai (gudang gelap), Modul Sensor (rongsokan halaman),
//    Servo Aktuator (tumpukan ban halaman). Part berdenyut dengan Shader Graph SG_EmissionPulse.
//  - Pemindai part di meja kerja A (E ambil, G jatuhkan), bunyi bip makin cepat saat dekat part.
//  - Konsol: pasang part -> kalibrasi (mini-game) -> GameBot menyala.
//
// Menu: Final Project > Tambahan > Pasang Misi Part GameBot (scene aktif). Tidak perlu bake ulang.

using System.Collections.Generic;
using System.Linq;
using P11;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using P11B = P11.EditorTools.P11SceneBuilder;

namespace FP.EditorTools
{
    public static class FPMission
    {
        static readonly string[] PartNames = { "Chip AI", "Sel Baterai", "Modul Sensor", "Servo Aktuator" };
        // lokasi part yang harus dicari (indeks 1..3)
        static readonly Vector3[] PartPositions =
        {
            Vector3.zero,
            new Vector3(-11.45f, 0f, 1.45f),    // gudang (x -12..-7, z -3..3): pojok belakang, di samping tumpukan peti (gelap -> perlu senter)
            new Vector3(16.85f, 0f, -5.75f),    // halaman belakang, tepi tumpukan rongsokan (pojok tenggara)
            new Vector3(17.55f, 0f, 6.15f),     // halaman belakang, di antara tumpukan ban (pojok timur laut)
        };
        static readonly Vector3 ScannerPos = new Vector3(-3.35f, 0.955f, 4.15f);   // meja kerja A (meja perkakas)

        static Material glowCyan, glowOrange, pcb, batteryMat, darkMat, scannerBody, scannerScreen;

        [MenuItem("Final Project/Tambahan/Pasang Misi Part GameBot (scene aktif)", false, 74)]
        public static void InstallMenu()
        {
            P11B.Guard(() =>
            {
                var scene = EditorSceneManager.GetActiveScene();
                var roots = scene.GetRootGameObjects();
                var props = roots.FirstOrDefault(g => g.name == "Props");
                var player = roots.FirstOrDefault(g => g.name == "Player");
                var activator = Object.FindAnyObjectByType<GameBotActivator>();
                var gameBot = props != null ? props.transform.Find("Area_GameBot/GameBot") : null;
                if (props == null || player == null || activator == null || gameBot == null)
                {
                    EditorUtility.DisplayDialog("Final Project", "Buka scene " + FPSceneBuilder.ScenePath + " dulu (Props, Player, konsol, GameBot harus ada).", "OK");
                    return;
                }
                Build(props.transform, player.transform, activator, gameBot);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                EditorUtility.DisplayDialog("Final Project",
                    "Misi part GameBot terpasang:\n- 3 part tersembunyi (gudang & halaman belakang)\n- pemindai part di meja kerja (G = jatuhkan)\n" +
                    "- konsol: pasang part -> kalibrasi -> GameBot menyala & melambai\n- F7 = [demo] semua part ditemukan\n\nTidak perlu bake ulang.", "OK");
            });
        }

        public static void Build(Transform props, Transform player, GameBotActivator activator, Transform gameBot)
        {
            Cleanup(props, player, gameBot);
            CreateMaterials();

            // --- 1. pecah mesh GameBot -> lengan bisa bergerak
            var body = gameBot.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault();
            if (body == null) throw new System.Exception("Renderer GameBot tidak ditemukan.");
            var arms = SplitArms(body, out Transform armR, out Transform armL, out Vector3 bounds);
            float k = bounds.y / 2.5f;          // skala relatif (model asli setinggi 2.5 m)

            // --- 2. part yang terpasang di badan GameBot (indeks 0 = Chip AI sudah ada)
            var installed = new GameObject("Part_Terpasang").transform;
            installed.SetParent(body.transform, false);
            var visuals = new GameObject[4];
            visuals[0] = PartModel(0, installed, new Vector3(0f, 1.18f * k, 0.345f * k), Quaternion.identity);
            visuals[1] = PartModel(1, installed, new Vector3(0f, 1.15f * k, -0.38f * k), Quaternion.identity);
            visuals[2] = PartModel(2, installed, new Vector3(0.43f * k, 1.95f * k, 0.04f * k), Quaternion.Euler(0f, 90f, 0f));
            visuals[3] = PartModel(3, armL != null ? armL : installed, armL != null ? new Vector3(0f, 0.07f * k, 0f) : new Vector3(-0.58f * k, 1.53f * k, 0f), Quaternion.identity);

            // --- 3. VFX pasang part (dipindah ke posisi part saat dipasang)
            var installBurst = Burst("VFX_PasangPart", gameBot, gameBot.position + Vector3.up * 1.2f, FPAssets.Mat("M_FX_Spark"), 45, 2.5f);

            // --- 4. misi
            var mission = gameBot.gameObject.AddComponent<GameBotMission>();
            var group = P11B.Group("Misi_Part", props);
            var pickups = new RobotPartPickup[3];
            for (int i = 1; i <= 3; i++)
            {
                var root = new GameObject("Part_" + PartNames[i].Replace(' ', '_'));
                root.transform.SetParent(group, false);
                root.transform.position = PartPositions[i];
                root.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
                var model = PartModel(i, root.transform, new Vector3(0f, PartHalfHeight(i) * 1.25f, 0f), i == 1 ? Quaternion.identity : Quaternion.Euler(0f, 0f, 0f));
                model.transform.localScale = Vector3.one * 1.25f;
                var col = root.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.25f, 0f);
                col.size = new Vector3(0.55f, 0.5f, 0.55f);
                var burst = Burst("VFX_AmbilPart", root.transform, root.transform.position + Vector3.up * 0.25f, FPAssets.Mat("M_FX_HoloSparkle"), 35, 1.8f);
                var pick = root.AddComponent<RobotPartPickup>();
                pick.Configure(i, PartNames[i], mission, burst, model);
                pickups[i - 1] = pick;
            }
            mission.Configure(visuals, pickups, activator, installBurst, null);
            var aso = new SerializedObject(activator);
            var mp = aso.FindProperty("mission");
            if (mp != null) { mp.objectReferenceValue = mission; aso.ApplyModifiedPropertiesWithoutUndo(); }
            else activator.SetMission(mission);

            // --- 5. lengan melambai
            if (armR != null)
                gameBot.gameObject.AddComponent<GameBotArmWave>().Configure(armR, armL, 1f, body, arms, activator);

            // --- 6. pemindai part: di meja kerja + versi genggam (tangan kiri avatar)
            var scanRoot = new GameObject("Pemindai_Part");
            scanRoot.transform.SetParent(props, false);
            scanRoot.transform.position = ScannerPos;
            scanRoot.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
            var worldModel = ScannerModel(scanRoot.transform, out _);
            var sc = scanRoot.AddComponent<BoxCollider>();
            sc.center = new Vector3(0f, 0.06f, 0f);
            sc.size = new Vector3(0.3f, 0.16f, 0.32f);
            var pickup = scanRoot.AddComponent<ScannerPickup>();

            var leftArm = player.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Lengan_Kiri");
            var heldRoot = new GameObject("Pemindai_Genggam");
            heldRoot.transform.SetParent(leftArm != null ? leftArm : player, false);
            heldRoot.transform.localPosition = leftArm != null ? new Vector3(0f, -0.6f, 0.1f) : new Vector3(-0.25f, 0.9f, 0.3f);
            heldRoot.transform.localRotation = Quaternion.Euler(-60f, 0f, 0f);    // layar menghadap ke atas-belakang (terlihat dari kamera)
            ScannerModel(heldRoot.transform, out Renderer heldLed);
            foreach (var t in heldRoot.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            foreach (var r in heldRoot.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            heldRoot.SetActive(false);

            var scanner = player.gameObject.AddComponent<PartScanner>();
            scanner.Configure(heldRoot, heldLed, pickup, mission);
            pickup.Configure("Pemindai part", scanner, worldModel);

            Debug.Log("[FP] Misi part GameBot dipasang: lengan " + (armR != null ? "terpisah" : "TIDAK terpisah") +
                      ", 3 part tersembunyi, pemindai di meja kerja.");
        }

        // ================================================================== bersihkan versi lama
        static void Cleanup(Transform props, Transform player, Transform gameBot)
        {
            var kill = new List<GameObject>();
            foreach (var t in gameBot.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Lengan_Gerak") || t.name == "Part_Terpasang" || t.name == "VFX_PasangPart") kill.Add(t.gameObject);
            foreach (var t in props.GetComponentsInChildren<Transform>(true))
                if (t.name == "Misi_Part" || t.name == "Pemindai_Part") kill.Add(t.gameObject);
            foreach (var t in player.GetComponentsInChildren<Transform>(true))
                if (t.name == "Pemindai_Genggam") kill.Add(t.gameObject);
            foreach (var g in kill) if (g != null) Object.DestroyImmediate(g);
            foreach (var c in gameBot.GetComponents<GameBotMission>()) Object.DestroyImmediate(c);
            foreach (var c in gameBot.GetComponents<GameBotArmWave>()) Object.DestroyImmediate(c);
            foreach (var c in player.GetComponents<PartScanner>()) Object.DestroyImmediate(c);
            foreach (var mf in gameBot.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && mf.sharedMesh.name == "GameBot_Body")
                {
                    var original = FPAssets.GameBotMesh();
                    if (original != null) mf.sharedMesh = original;
                }
        }

        // ================================================================== pecah mesh GameBot
        /// <summary>
        /// Segitiga dengan titik tengah |x| &gt; 60 % lebar setengah model = lengan (badan GameBot hanya ±0.40 m, lengan 0.45-0.72 m).
        /// Semua atribut vertex (termasuk uv2 lightmap) disalin, hanya daftar segitiga yang dibagi.
        /// </summary>
        static Renderer[] SplitArms(MeshRenderer body, out Transform armR, out Transform armL, out Vector3 size)
        {
            armR = armL = null;
            var mf = body.GetComponent<MeshFilter>();
            var src = FPAssets.GameBotMesh() ?? mf.sharedMesh;
            size = src.bounds.size;
            var v = src.vertices;
            float cx = src.bounds.center.x, thr = src.bounds.extents.x * 0.6f;
            int subs = src.subMeshCount;
            var bodyTris = new List<int>[subs];
            var rTris = new List<int>[subs];
            var lTris = new List<int>[subs];
            for (int s = 0; s < subs; s++)
            {
                bodyTris[s] = new List<int>(); rTris[s] = new List<int>(); lTris[s] = new List<int>();
                var tris = src.GetTriangles(s);
                for (int i = 0; i < tris.Length; i += 3)
                {
                    float x = (v[tris[i]].x + v[tris[i + 1]].x + v[tris[i + 2]].x) / 3f - cx;
                    var into = x > thr ? rTris[s] : x < -thr ? lTris[s] : bodyTris[s];
                    into.Add(tris[i]); into.Add(tris[i + 1]); into.Add(tris[i + 2]);
                }
            }
            if (rTris.Sum(t => t.Count) == 0 || lTris.Sum(t => t.Count) == 0)
            {
                Debug.LogWarning("[FP] Lengan GameBot tidak terdeteksi - mesh tidak dipecah (GameBot tetap menyala tanpa melambai).");
                return new Renderer[0];
            }

            P11B.EnsureFolder(FPAssets.GeneratedDir);
            var bodyMesh = Object.Instantiate(src);
            bodyMesh.name = "GameBot_Body";
            for (int s = 0; s < subs; s++) bodyMesh.SetTriangles(bodyTris[s], s);
            bodyMesh.RecalculateBounds();
            mf.sharedMesh = SaveMesh(bodyMesh, "GameBot_Body");

            var result = new List<Renderer>();
            armR = MakeArm(body, src, rTris, "Lengan_Gerak_R", result);
            armL = MakeArm(body, src, lTris, "Lengan_Gerak_L", result);
            return result.ToArray();
        }

        static Transform MakeArm(MeshRenderer body, Mesh src, List<int>[] tris, string name, List<Renderer> renderers)
        {
            var v = src.vertices;
            var used = tris.SelectMany(t => t).Distinct().ToArray();
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = -min;
            foreach (int i in used) { min = Vector3.Min(min, v[i]); max = Vector3.Max(max, v[i]); }
            // pivot di bahu: tengah lengan (x, z), sedikit di bawah puncak lengan
            var pivot = new Vector3((min.x + max.x) / 2f, max.y - 0.07f * (max.y - min.y) / 0.9f, (min.z + max.z) / 2f);

            var mesh = Object.Instantiate(src);
            mesh.name = "GameBot_" + name;
            var moved = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) moved[i] = v[i] - pivot;
            mesh.vertices = moved;
            for (int s = 0; s < tris.Length; s++) mesh.SetTriangles(tris[s], s);
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.layer = body.gameObject.layer;
            go.transform.SetParent(body.transform, false);
            go.transform.localPosition = pivot;
            go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh, "GameBot_" + name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = body.sharedMaterials;
            mr.shadowCastingMode = body.shadowCastingMode;
            mr.lightProbeUsage = LightProbeUsage.BlendProbes;
            GameObjectUtility.SetStaticEditorFlags(go, 0);      // bergerak -> tidak statis
            renderers.Add(mr);
            return go.transform;
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = FPAssets.GeneratedDir + "/" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return AssetDatabase.LoadAssetAtPath<Mesh>(path);
        }

        // ================================================================== model part (primitive)
        static void CreateMaterials()
        {
            var pulse = FPAssets.Mat("M_FP_Button");       // material Shader Graph SG_EmissionPulse
            glowCyan = PulseCopy(pulse, "M_FP_PartGlow_Cyan", new Color(0.05f, 0.25f, 0.3f), new Color(0.4f, 2.2f, 2.8f), 1.1f);
            glowOrange = PulseCopy(pulse, "M_FP_PartGlow_Oranye", new Color(0.3f, 0.12f, 0.02f), new Color(2.8f, 1.2f, 0.25f), 1.4f);
            pcb = P11B.LitMaterial("M_FP_Part_PCB", new P11B.LitSpec { baseColor = new Color(0.05f, 0.3f, 0.12f), smoothness = 0.55f });
            batteryMat = P11B.LitMaterial("M_FP_Part_Baterai", new P11B.LitSpec { baseColor = new Color(0.95f, 0.75f, 0.1f), metallic = 0.3f, smoothness = 0.6f });
            darkMat = FPAssets.Mat("M_FP_MetalDark");
            scannerBody = P11B.LitMaterial("M_FP_Pemindai_Badan", new P11B.LitSpec { baseColor = new Color(0.9f, 0.55f, 0.08f), smoothness = 0.5f });
            scannerScreen = P11B.LitMaterial("M_FP_Pemindai_Layar", new P11B.LitSpec { baseColor = new Color(0.05f, 0.2f, 0.08f), smoothness = 0.9f, emission = new Color(0.1f, 0.8f, 0.3f) });
        }

        static Material PulseCopy(Material src, string name, Color baseColor, Color emission, float speed)
        {
            string path = FPAssets.MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(src) { name = name }; AssetDatabase.CreateAsset(m, path); }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseColor);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
            if (m.HasProperty("_PulseSpeed")) m.SetFloat("_PulseSpeed", speed);
            if (m.HasProperty("_PulseMin")) m.SetFloat("_PulseMin", 0.2f);
            if (m.HasProperty("_PulseMax")) m.SetFloat("_PulseMax", 1.1f);
            if (m.HasProperty("_BandStrength")) m.SetFloat("_BandStrength", 0f);
            if (m.HasProperty("_EmissionBoost")) m.SetFloat("_EmissionBoost", 1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static float PartHalfHeight(int i) => i == 1 ? 0.18f : i == 2 ? 0.07f : 0.07f;

        static GameObject PartModel(int index, Transform parent, Vector3 localPos, Quaternion localRot)
        {
            var root = new GameObject("Model_" + PartNames[index].Replace(' ', '_'));
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = localRot;
            switch (index)
            {
                case 0:   // Chip AI: papan PCB + strip cyan berdenyut
                    Prim(PrimitiveType.Cube, "PCB", root.transform, Vector3.zero, new Vector3(0.24f, 0.17f, 0.025f), pcb);
                    Prim(PrimitiveType.Cube, "Inti", root.transform, new Vector3(0f, 0f, 0.016f), new Vector3(0.09f, 0.09f, 0.012f), darkMat);
                    Prim(PrimitiveType.Cube, "Strip", root.transform, new Vector3(0f, -0.065f, 0.016f), new Vector3(0.2f, 0.018f, 0.01f), glowCyan);
                    break;
                case 1:   // Sel Baterai: tabung kuning, pita hitam, kutub berdenyut
                    Prim(PrimitiveType.Cylinder, "Tabung", root.transform, Vector3.zero, new Vector3(0.17f, 0.18f, 0.17f), batteryMat);
                    Prim(PrimitiveType.Cylinder, "Pita", root.transform, new Vector3(0f, -0.08f, 0f), new Vector3(0.175f, 0.03f, 0.175f), darkMat);
                    Prim(PrimitiveType.Cylinder, "Kutub", root.transform, new Vector3(0f, 0.19f, 0f), new Vector3(0.08f, 0.02f, 0.08f), glowCyan);
                    break;
                case 2:   // Modul Sensor: kotak gelap + lensa oranye berdenyut
                    Prim(PrimitiveType.Cube, "Rumah", root.transform, Vector3.zero, new Vector3(0.14f, 0.12f, 0.12f), darkMat);
                    Prim(PrimitiveType.Sphere, "Lensa", root.transform, new Vector3(0f, 0f, 0.06f), new Vector3(0.085f, 0.085f, 0.05f), glowOrange);
                    Prim(PrimitiveType.Cube, "Antena", root.transform, new Vector3(0.04f, 0.09f, -0.02f), new Vector3(0.012f, 0.07f, 0.012f), darkMat);
                    break;
                default:  // Servo Aktuator: rumah servo + hub berdenyut
                    Prim(PrimitiveType.Cube, "Rumah", root.transform, Vector3.zero, new Vector3(0.2f, 0.12f, 0.16f), darkMat);
                    var hub = Prim(PrimitiveType.Cylinder, "Hub", root.transform, new Vector3(0.11f, 0f, 0f), new Vector3(0.09f, 0.02f, 0.09f), glowOrange);
                    hub.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Prim(PrimitiveType.Cube, "Tuas", root.transform, new Vector3(0.13f, 0.04f, 0f), new Vector3(0.015f, 0.1f, 0.025f), batteryMat);
                    break;
            }
            return root;
        }

        static GameObject ScannerModel(Transform parent, out Renderer screen)
        {
            var root = new GameObject("Model_Pemindai");
            root.transform.SetParent(parent, false);
            Prim(PrimitiveType.Cube, "Badan", root.transform, new Vector3(0f, 0.025f, 0f), new Vector3(0.09f, 0.045f, 0.17f), scannerBody);
            Prim(PrimitiveType.Cube, "Pegangan", root.transform, new Vector3(0f, 0.02f, -0.1f), new Vector3(0.05f, 0.035f, 0.08f), darkMat);
            screen = Prim(PrimitiveType.Cube, "Layar", root.transform, new Vector3(0f, 0.049f, 0.02f), new Vector3(0.07f, 0.004f, 0.08f), scannerScreen).GetComponent<Renderer>();
            Prim(PrimitiveType.Cylinder, "Antena", root.transform, new Vector3(0.03f, 0.08f, 0.075f), new Vector3(0.01f, 0.04f, 0.01f), darkMat);
            return root;
        }

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            go.layer = parent.gameObject.layer;
            return go;
        }

        // ================================================================== partikel burst
        static ParticleSystem Burst(string name, Transform parent, Vector3 worldPos, Material mat, int count, float speed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.6f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.07f);
            main.gravityModifier = 0.6f;
            main.maxParticles = count * 2;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.08f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }
    }
}
