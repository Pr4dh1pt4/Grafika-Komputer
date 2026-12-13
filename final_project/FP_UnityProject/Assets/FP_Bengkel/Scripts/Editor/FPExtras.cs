// FPExtras.cs - Final Project: tambahan setelah versi pertama.
//
//  1. Profil grafis HIGH  : quality level "FP_High" (URP asset salinan setelan P11 + MSAA 4x, main light shadow 4096,
//                           shadow distance 50 m). Dipilih otomatis di GPU diskrit; GPU terintegrasi -> SESUDAH optimasi.
//  2. Senter genggam      : rak senter di dinding barat dekat pintu gudang (interaksi E "Ambil senter"),
//                           senter di tangan avatar, tombol L untuk ON/OFF. Lampu Realtime (tanpa bake ulang).
//
// Menu: Final Project > Tambahan > Pasang Profil Grafis HIGH & Senter (scene aktif)
// Build Semua / 3. Build Scene juga memanggil fungsi di sini, sehingga scene yang dibangun ulang tetap lengkap.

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
    public static class FPExtras
    {
        public const string HighQuality = "FP_High";
        public const string HighAssetPath = FPAssets.SettingsDir + "/FP_RPAsset_High.asset";

        const string RackName = "Rak_Senter";
        const string HeldName = "Senter_Genggam";
        const string LightName = "Senter_Genggam_Light";
        // dinding barat aula (sisi aula), di antara pintu gudang (z -0.6..0.6) dan saklar lampu gudang (z 1.0)
        static readonly Vector3 RackPos = new Vector3(-P11B.HallX + 0.02f, 1.15f, 1.75f);

        [MenuItem("Final Project/Tambahan/Pasang Profil Grafis HIGH & Senter (scene aktif)", false, 70)]
        public static void InstallMenu()
        {
            P11B.Guard(() =>
            {
                EnsureHighQualityLevel();
                var scene = EditorSceneManager.GetActiveScene();
                var roots = scene.GetRootGameObjects();
                var player = roots.FirstOrDefault(g => g.name == "Player");
                var props = roots.FirstOrDefault(g => g.name == "Props");
                var systems = roots.FirstOrDefault(g => g.name == "Systems");
                if (player == null || props == null || systems == null)
                {
                    EditorUtility.DisplayDialog("Final Project", "Buka scene " + FPSceneBuilder.ScenePath + " dulu, lalu jalankan menu ini lagi.", "OK");
                    return;
                }
                AddFlashlight(player.transform, props.transform, systems.GetComponent<OptimizationToggle>());
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                EditorUtility.DisplayDialog("Final Project",
                    "Selesai:\n- Quality level '" + HighQuality + "' (profil HIGH)\n- Rak senter di dinding barat dekat pintu gudang\n" +
                    "- Senter genggam (L = ON/OFF)\n\nTidak perlu bake ulang (semua lampu baru Realtime).\nTekan Play untuk mencoba.", "OK");
            });
        }

        // ================================================================== 1. profil HIGH
        public static void EnsureHighQualityLevel()
        {
            var baseline = FPProjectSetup.BaselineAsset();
            if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(HighAssetPath) == null)
            {
                P11B.EnsureFolder(FPAssets.SettingsDir);
                AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(baseline), HighAssetPath);
                AssetDatabase.Refresh();
            }
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(HighAssetPath);
            // renderer tetap milik setelan P11 (SSAO kualitas penuh)
            var so = new SerializedObject(asset);
            P11B.SetInt(so, "m_MSAA", 4);
            P11B.SetFloat(so, "m_ShadowDistance", 50f);
            P11B.SetInt(so, "m_ShadowCascadeCount", 4);
            P11B.SetInt(so, "m_MainLightShadowmapResolution", 4096);
            P11B.SetInt(so, "m_AdditionalLightsShadowmapResolution", 4096);
            P11B.SetInt(so, "m_SoftShadowQuality", 3);
            P11B.SetFloat(so, "m_RenderScale", 1f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            FPProjectSetup.EnsureQualityLevel(HighQuality, asset, 2f);
            AssetDatabase.SaveAssets();
            Debug.Log("[FP] Quality level " + HighQuality + " siap: " + string.Join(", ", QualitySettings.names));
        }

        // ================================================================== 2. senter
        public static void AddFlashlight(Transform player, Transform props, OptimizationToggle optimization)
        {
            // hapus versi lama (menu boleh dijalankan berulang)
            var old = props.GetComponentsInChildren<Transform>(true).Where(t => t.name == RackName).ToArray();
            foreach (var t in old) Object.DestroyImmediate(t.gameObject);
            foreach (var t in player.GetComponentsInChildren<Transform>(true).Where(t => t.name == HeldName || t.name == LightName || t.name == "Senter_Kepala").ToArray())   // senter kepala lama diganti senter genggam
                if (t != null) Object.DestroyImmediate(t.gameObject);
            var oldComp = player.GetComponent<PlayerFlashlight>();
            if (oldComp != null) Object.DestroyImmediate(oldComp);

            var body = P11B.LitMaterial("M_FP_Senter_Badan", new P11B.LitSpec { baseColor = new Color(0.08f, 0.08f, 0.09f), metallic = 0.6f, smoothness = 0.55f });
            var head = P11B.LitMaterial("M_FP_Senter_Kepala", new P11B.LitSpec { baseColor = new Color(0.95f, 0.75f, 0.1f), metallic = 0.2f, smoothness = 0.6f });
            var lens = P11B.LitMaterial("M_FP_Senter_Lensa", new P11B.LitSpec { baseColor = new Color(0.9f, 0.9f, 0.85f), smoothness = 0.9f, emission = new Color(0.4f, 0.38f, 0.32f) });
            var led = P11B.LitMaterial("M_FP_Senter_LED", new P11B.LitSpec { baseColor = new Color(0.2f, 1f, 0.3f), emission = new Color(0.2f, 2.5f, 0.4f) });

            // --- rak dinding + senter di rak
            var rack = P11B.Group(RackName, props);
            rack.position = RackPos;
            rack.rotation = Quaternion.Euler(0f, 90f, 0f);        // menghadap +X (ke dalam aula), sama seperti saklar
            P11B.Box("Pelat", rack, Vector3.zero, new Vector3(0.36f, 0.16f, 0.02f), P11B.Mat("M_Plastic_Dark"), false, false);
            P11B.Box("Kait_Kiri", rack, new Vector3(-0.09f, -0.035f, 0.04f), new Vector3(0.02f, 0.02f, 0.06f), P11B.Mat("M_Exp_Logam"), false, false);
            P11B.Box("Kait_Kanan", rack, new Vector3(0.09f, -0.035f, 0.04f), new Vector3(0.02f, 0.02f, 0.06f), P11B.Mat("M_Exp_Logam"), false, false);
            P11B.Box("LED_Penanda", rack, new Vector3(0.155f, 0.055f, 0.012f), new Vector3(0.02f, 0.02f, 0.01f), led, false, false);
            var onRack = FlashlightModel("Senter_Rak", rack, body, head, lens);
            onRack.transform.localPosition = new Vector3(0f, -0.01f, 0.05f);
            onRack.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);   // rebah sejajar dinding
            var col = rack.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0f, 0.06f);
            col.size = new Vector3(0.45f, 0.3f, 0.2f);
            foreach (var r in rack.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;

            // --- senter di tangan kanan avatar (muncul setelah diambil)
            var arm = player.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Lengan_Kanan");
            var held = FlashlightModel(HeldName, arm != null ? arm : player, body, head, lens);
            held.transform.localPosition = arm != null ? new Vector3(0f, -0.62f, 0.09f) : new Vector3(0.25f, 0.9f, 0.3f);
            held.transform.localRotation = Quaternion.identity;   // ujung senter menghadap depan (+Z)
            var heldLens = held.transform.Find("Lensa").GetComponent<Renderer>();
            foreach (var r in held.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            held.SetActive(false);

            // --- spot light (posisi & arah diatur PlayerFlashlight tiap frame)
            var lightGo = new GameObject(LightName);
            lightGo.transform.SetParent(player, false);
            lightGo.transform.localPosition = new Vector3(0.25f, 1.3f, 0.3f);
            var spot = lightGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.95f, 0.86f);
            spot.intensity = 6f;
            spot.range = 14f;
            spot.spotAngle = 48f;
            spot.innerSpotAngle = 22f;
            spot.shadows = LightShadows.Soft;
            spot.shadowStrength = 0.85f;
            spot.shadowNearPlane = 0.25f;
            spot.lightmapBakeType = LightmapBakeType.Realtime;
            spot.enabled = false;

            var cam = player.GetComponentsInChildren<Camera>(true).FirstOrDefault();
            var flashlight = player.gameObject.AddComponent<PlayerFlashlight>();
            flashlight.Configure(spot, held, heldLens, cam != null ? cam.transform : null, player.GetComponent<FirstPersonController>());

            var pickup = rack.gameObject.AddComponent<FlashlightPickup>();
            pickup.Configure("Senter", flashlight, onRack, null);

            // player di layer Ignore Raycast (sama seperti avatar)
            foreach (var t in held.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            lightGo.layer = 2;

            // profil SESUDAH optimasi: bayangan senter dimatikan (sama seperti point light monitor)
            if (optimization != null)
            {
                var oso = new SerializedObject(optimization);
                var arr = oso.FindProperty("expensiveShadowLights");
                if (arr != null)
                {
                    for (int i = arr.arraySize - 1; i >= 0; i--)
                        if (arr.GetArrayElementAtIndex(i).objectReferenceValue == null) arr.DeleteArrayElementAtIndex(i);
                    arr.arraySize++;
                    arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = spot;
                    oso.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        /// <summary>Senter low-poly dari primitive: badan, kepala, lensa (emission). Panjang searah +Z.</summary>
        static GameObject FlashlightModel(string name, Transform parent, Material body, Material head, Material lens)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            Cyl("Badan", root.transform, new Vector3(0f, 0f, 0f), new Vector3(0.042f, 0.085f, 0.042f), body);
            Cyl("Kepala", root.transform, new Vector3(0f, 0f, 0.1f), new Vector3(0.062f, 0.025f, 0.062f), head);
            Cyl("Lensa", root.transform, new Vector3(0f, 0f, 0.126f), new Vector3(0.052f, 0.003f, 0.052f), lens);
            Cyl("Tombol", root.transform, new Vector3(0f, 0.022f, 0.02f), new Vector3(0.012f, 0.006f, 0.012f), head);
            return root;
        }

        static void Cyl(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = name == "Tombol" ? Quaternion.identity : Quaternion.Euler(90f, 0f, 0f);   // sumbu silinder -> +Z
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }
}
