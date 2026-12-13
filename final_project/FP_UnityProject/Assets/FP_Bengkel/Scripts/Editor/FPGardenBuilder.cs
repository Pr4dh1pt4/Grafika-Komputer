// FPGardenBuilder.cs - Final Project: halaman belakang bengkel di sisi timur (sebelumnya taman kecil).
//
//   - pintu belakang di dinding timur (di antara dua jendela), DoorInteract seperti pintu gudang
//   - seluruh lantai paving block (tanpa rumput / tanaman), gerbang geser di tembok selatan, marka kuning area servis
//   - tembok bata keliling dengan pilar & kepala tembok beton (pengganti pagar kayu), ber-collider
//   - barang bekas di sisi & pojok: tumpukan ban, rongsokan logam, blok mesin, palet, peti & drum (Poly Haven CC0),
//     rak suku cadang GameBot bekas
//   - lampu halaman & lampu dinding: menyala hanya saat Malam (DayNightController.nightOnlyObjects)
//   - latar: tanah luas + deretan pohon di luar tembok (tanpa lightmap & tanpa bayangan agar ringan)
//   - menu Final Project > Tambahan > Ganti Taman jadi Halaman Belakang: mengganti versi lama di scene aktif
//
// Koordinat dalam meter. Dinding timur bagian luar ada di x = HallX + T = 7.25.

using System.Collections.Generic;
using P11;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using P11B = P11.EditorTools.P11SceneBuilder;

namespace FP.EditorTools
{
    public static class FPGardenBuilder
    {
        public class Result
        {
            public List<GameObject> nightOnly = new List<GameObject>();
        }

        const float WallOut = P11B.HallX + P11B.T;       // 7.25
        const float GardenEndX = 19.25f;                  // pagar timur
        const float GardenZ = 8f;                         // tembok utara/selatan: z = +-8
        const float GateX = 15f, GateW = 3.6f;            // gerbang geser di tembok selatan
        static readonly Vector3 PlazaPos = new Vector3(14.5f, 0f, 0f);

        public static Result Build(Transform env, Transform props, Transform lighting)
        {
            var r = new Result();
            var garden = P11B.Group("Halaman_Belakang", props);
            var man = P11B.LoadManifest();
            P11B.SurfaceEntry S(string n)
            {
                foreach (var s in man.surfaces) if (s.name == n) return s;
                throw new System.Exception("Permukaan '" + n + "' tidak ada di manifest. Jalankan tools/fp_garden_assets.py (--prepare).");
            }

            // ---------- material
            var grass = P11B.SurfaceMaterial("M_FP_Rumput", S("grass_ground"), Color.white);
            var grassFar = P11B.SurfaceMaterial("M_FP_RumputLatar", S("grass_ground"), new Color(0.78f, 0.82f, 0.74f));
            var stone = P11B.SurfaceMaterial("M_FP_JalanBatu", S("stone_pathway"), Color.white);
            var plazaMat = P11B.SurfaceMaterial("M_FP_PlazaBatu", S("stone_pathway"), new Color(0.92f, 0.9f, 0.86f));
            plazaMat.SetTextureScale("_BaseMap", new Vector2(2.2f, 2.2f));   // UV cylinder 0..1 untuk diameter 4.4 m
            var fenceMat = P11B.SurfaceMaterial("M_FP_PagarKayu", S("wood_table_001"), new Color(0.95f, 0.92f, 0.86f));
            var bark = P11B.LitMaterial("M_FP_KulitPohon", new P11B.LitSpec { baseColor = new Color(0.3f, 0.2f, 0.13f), smoothness = 0.15f });
            var leaf1 = P11B.LitMaterial("M_FP_Daun1", new P11B.LitSpec { baseColor = new Color(0.2f, 0.45f, 0.17f), smoothness = 0.2f });
            var leaf2 = P11B.LitMaterial("M_FP_Daun2", new P11B.LitSpec { baseColor = new Color(0.32f, 0.52f, 0.16f), smoothness = 0.2f });
            var rim = P11B.LitMaterial("M_FP_PotBatu", new P11B.LitSpec { baseColor = new Color(0.55f, 0.53f, 0.5f), smoothness = 0.3f });
            var soil = P11B.LitMaterial("M_FP_Tanah", new P11B.LitSpec { baseColor = new Color(0.16f, 0.11f, 0.08f), smoothness = 0.1f });
            var lampGlass = P11B.LitMaterial("M_FP_KacaLampuTaman", new P11B.LitSpec { baseColor = new Color(0.95f, 0.93f, 0.88f), smoothness = 0.85f });
            var metal = P11B.Mat("M_Metal_Dark");
            var glowMat = FPAssets.UnlitAdditiveMat("M_FX_LampGlow", "SoftDot", new Color(2.4f, 1.7f, 1.0f, 0.85f));

            // ---------- lantai halaman belakang (beton, lightmap) + latar luas (tanpa lightmap, cukup probe)
            var ground = P11B.Group("Tanah", garden);
            var yardMat = P11B.SurfaceMaterial("M_FP_LantaiHalaman", S("garage_floor"), new Color(0.92f, 0.9f, 0.87f));
            var paving = P11B.SurfaceMaterial("M_FP_PavingBlok", S("stone_pathway"), new Color(0.72f, 0.72f, 0.74f));
            var yellow = P11B.LitMaterial("M_FP_CatKuning", new P11B.LitSpec { baseColor = new Color(0.95f, 0.72f, 0.08f), smoothness = 0.35f });
            var wallMat = P11B.SurfaceMaterial("M_FP_TembokHalaman", S("factory_brick"), new Color(0.92f, 0.9f, 0.86f));
            var pillarMat = P11B.Mat("M_Floor_Concrete");
            var lawn = P11B.Box("Lantai_PavingBlok", ground, new Vector3((WallOut + GardenEndX) / 2f, -0.05f, 0f),
                new Vector3(GardenEndX - WallOut, 0.1f, 2 * GardenZ), paving);
            SetLightmapScale(lawn, 0.3f);
            var far = P11B.Box("Rumput_Latar", ground, new Vector3(40f, -0.16f, 0f), new Vector3(150f, 0.1f, 150f), grassFar, true, false);
            NoGI(far, true);

            // marka area servis (cat kuning) di sisi utara halaman
            var zone = P11B.Group("Marka_AreaServis", ground);
            Vector3 zc = new Vector3(13.2f, 0.004f, 3.9f), zs = new Vector3(6.0f, 0f, 4.2f);
            P11B.Box("Garis", zone, zc + new Vector3(0f, 0f, zs.z / 2f), new Vector3(zs.x, 0.008f, 0.12f), yellow, false);
            P11B.Box("Garis", zone, zc - new Vector3(0f, 0f, zs.z / 2f), new Vector3(zs.x, 0.008f, 0.12f), yellow, false);
            P11B.Box("Garis", zone, zc + new Vector3(zs.x / 2f, 0f, 0f), new Vector3(0.12f, 0.008f, zs.z), yellow, false);
            P11B.Box("Garis", zone, zc - new Vector3(zs.x / 2f, 0f, 0f), new Vector3(0.12f, 0.008f, zs.z), yellow, false);

            // ---------- tembok bata keliling (pengganti pagar kayu) + gerbang geser di sisi selatan
            var walls = P11B.Group("Tembok", garden);
            WallLine(walls, new Vector3(GardenEndX - 0.1f, 0f, -GardenZ), new Vector3(GardenEndX - 0.1f, 0f, GardenZ), wallMat, pillarMat);
            WallLine(walls, new Vector3(WallOut, 0f, GardenZ - 0.1f), new Vector3(GardenEndX, 0f, GardenZ - 0.1f), wallMat, pillarMat);
            WallLine(walls, new Vector3(WallOut, 0f, -GardenZ + 0.1f), new Vector3(GateX - GateW / 2f, 0f, -GardenZ + 0.1f), wallMat, pillarMat);
            WallLine(walls, new Vector3(GateX + GateW / 2f, 0f, -GardenZ + 0.1f), new Vector3(GardenEndX, 0f, -GardenZ + 0.1f), wallMat, pillarMat);
            // pojok barat (arah gudang): celah antara sudut bangunan (z = +-5.25) dan tembok utara/selatan (z = +-8)
            const float BuildingZ = P11B.HallZ + P11B.T;      // 5.25
            WallLine(walls, new Vector3(WallOut + 0.1f, 0f, BuildingZ), new Vector3(WallOut + 0.1f, 0f, GardenZ), wallMat, pillarMat);
            WallLine(walls, new Vector3(WallOut + 0.1f, 0f, -GardenZ), new Vector3(WallOut + 0.1f, 0f, -BuildingZ), wallMat, pillarMat);
            Gate(walls, new Vector3(GateX, 0f, -GardenZ + 0.1f), GateW, metal);

            // ---------- barang & suku cadang bekas di sisi dan pojok halaman
            var scrap = P11B.Group("Barang_Bekas", garden);
            var rubber = FPAssets.Mat("M_FP_Rubber");
            var rust = P11B.LitMaterial("M_FP_LogamBerkarat", new P11B.LitSpec { baseColor = new Color(0.42f, 0.22f, 0.12f), metallic = 0.55f, smoothness = 0.25f });
            var wood = P11B.Mat("M_Wood_Workbench");
            var botRed = P11B.Mat("M_GameBot_PBR");
            var rnd = new System.Random(7);
            float Rand(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            // pojok timur laut: tumpukan ban bekas
            TireStack(scrap, new Vector3(18.4f, 0f, 7.0f), 4, rubber, metal);
            TireStack(scrap, new Vector3(17.4f, 0f, 7.1f), 3, rubber, metal);
            TireStack(scrap, new Vector3(18.3f, 0f, 6.0f), 2, rubber, metal);
            var lean = Tire(scrap, new Vector3(16.5f, 0.36f, 7.55f), rubber, metal);
            lean.transform.rotation = Quaternion.Euler(0f, 0f, 75f) * Quaternion.Euler(90f, 0f, 0f);
            // pojok tenggara: rongsokan logam + blok mesin di atas palet
            for (int i = 0; i < 12; i++)
            {
                var piece = Prim(PrimitiveType.Cube, "Rongsokan", scrap, new Vector3(Rand(17.2f, 18.7f), Rand(0.05f, 0.45f), Rand(-7.5f, -6.0f)),
                    new Vector3(Rand(0.3f, 1.2f), Rand(0.03f, 0.25f), Rand(0.2f, 0.9f)), i % 3 == 0 ? metal : rust, false);
                piece.transform.rotation = Quaternion.Euler(Rand(-25f, 25f), Rand(0f, 360f), Rand(-25f, 25f));
            }
            Pallet(scrap, new Vector3(15.6f, 0f, -6.9f), 0f, wood);
            var engine = P11B.Group("BlokMesin_Bekas", scrap);
            engine.position = new Vector3(15.6f, 0.16f, -6.9f);
            Prim(PrimitiveType.Cube, "Blok", engine, engine.position + new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.55f, 0.6f), rust, false);
            for (int c = 0; c < 4; c++)
                Prim(PrimitiveType.Cylinder, "Silinder", engine, engine.position + new Vector3(-0.3f + c * 0.2f, 0.66f, 0f), new Vector3(0.14f, 0.08f, 0.14f), metal, false);
            // sisi utara: palet bertumpuk, peti kayu, drum
            for (int i = 0; i < 3; i++) Pallet(scrap, new Vector3(10.2f, i * 0.15f, 7.0f), i * 4f, wood);
            var leanPallet = Pallet(scrap, new Vector3(11.6f, 0.55f, 7.6f), 0f, wood);
            leanPallet.rotation = Quaternion.Euler(-70f, 0f, 0f);
            P11B.Place("P_WoodenCrate", scrap, new Vector3(9.0f, 0f, 7.1f), 12f, "Peti_Halaman1");
            P11B.Place("P_WoodenCrate", scrap, new Vector3(9.05f, 0.35f, 7.05f), -6f, "Peti_Halaman2");
            // sisi selatan: drum oli & rak suku cadang GameBot bekas
            P11B.Place("P_Barrel", scrap, new Vector3(9.0f, 0f, -7.1f), 0f, "Drum_Halaman1");
            P11B.Place("P_Barrel", scrap, new Vector3(9.75f, 0f, -7.25f), 40f, "Drum_Halaman2");
            P11B.Place("P_Barrel", scrap, new Vector3(9.35f, 0f, -6.4f), 80f, "Drum_Halaman3");
            SpareRack(scrap, new Vector3(11.8f, 0f, -7.35f), metal, botRed, rubber);
            foreach (Transform t in scrap)
                if (!t.name.StartsWith("Peti_") && !t.name.StartsWith("Drum_")) NoGI(t.gameObject, true);
            AddScrapColliders(scrap);                          // player tidak bisa menembus barang bekas

            // ---------- latar: deretan pohon di luar tembok (ringan: tanpa bayangan & lightmap)
            var backdrop = P11B.Group("Latar_Pohon", garden);
            var rndTree = new System.Random(11);
            float RandT(float a, float b) => a + (float)rndTree.NextDouble() * (b - a);
            for (float z = -13f; z <= 13.01f; z += 2.6f)
                Tree(backdrop, "PohonLatar", new Vector3(RandT(21.5f, 26f), 0f, z + RandT(-0.6f, 0.6f)), RandT(4.5f, 7.5f), rndTree.Next(2) == 0 ? leaf1 : leaf2, bark, false);
            for (float x = 9f; x <= 20.01f; x += 2.8f)
                foreach (float side in new[] { -1f, 1f })
                    Tree(backdrop, "PohonLatar", new Vector3(x + RandT(-0.5f, 0.5f), 0f, side * RandT(10.5f, 13f)), RandT(4.5f, 7f), rndTree.Next(2) == 0 ? leaf1 : leaf2, bark, false);

            // ---------- lampu halaman (menyala saat Malam), dekat tembok
            foreach (var pos in new[] { new Vector3(13.0f, 0f, 7.35f), new Vector3(18.6f, 0f, 2.0f), new Vector3(18.6f, 0f, -3.0f), new Vector3(8.6f, 0f, -4.6f) })
                r.nightOnly.Add(LampPost(garden, pos, metal, lampGlass, glowMat));

            // ---------- pintu taman di dinding timur
            var hinge = new GameObject("Pintu_Taman (engsel)");
            hinge.transform.SetParent(env, false);
            hinge.transform.position = new Vector3(P11B.HallX + P11B.T / 2f, 0f, -P11B.DoorW / 2f);
            P11B.Box("Daun_Pintu", hinge.transform, new Vector3(0f, P11B.DoorH / 2f, P11B.DoorW / 2f),
                new Vector3(0.06f, P11B.DoorH - 0.02f, P11B.DoorW - 0.04f), P11B.Mat("M_Door_Metal"), true, false);
            foreach (float side in new[] { -1f, 1f })
                P11B.Box("Gagang", hinge.transform, new Vector3(side * 0.06f, 1.0f, P11B.DoorW - 0.15f), new Vector3(0.04f, 0.04f, 0.14f), P11B.Mat("M_Exp_Logam"), false, false);
            hinge.AddComponent<DoorInteract>().Configure("halaman belakang", hinge.transform, 100f);   // membuka ke luar (+X)

            // tanda "TAMAN" di atas pintu (sisi dalam) + lampu dinding di luar
            var sign = P11B.Group("Tanda_Taman", props);
            sign.position = new Vector3(P11B.HallX - 0.03f, P11B.DoorH + 0.35f, 0f);
            sign.rotation = Quaternion.Euler(0f, 90f, 0f);
            P11B.Box("Panel", sign, Vector3.zero, new Vector3(0.7f, 0.22f, 0.03f), P11B.Mat("M_Emission_Sign"), false);
            P11B.Text("Teks", sign, new Vector3(0f, 0f, -0.02f), Quaternion.identity, "HALAMAN", 0.02f, Color.black, new Vector2(0.58f, 0.15f));
            var wallLamp = P11B.Group("LampuDinding_Taman", garden);
            wallLamp.position = new Vector3(WallOut + 0.1f, P11B.DoorH + 0.45f, 0f);
            P11B.Box("Rumah_Lampu", wallLamp, Vector3.zero, new Vector3(0.2f, 0.14f, 0.3f), metal, false, false);
            P11B.Box("Kaca", wallLamp, new Vector3(0f, -0.09f, 0f), new Vector3(0.16f, 0.04f, 0.26f), lampGlass, false, false);
            var wallOn = P11B.Group("Nyala", wallLamp);
            P11B.PointLight(wallOn, "Cahaya", wallLamp.position + new Vector3(0.25f, -0.2f, 0f), new Color(1f, 0.8f, 0.55f), 2.5f, 6f, LightmapBakeType.Realtime, LightShadows.None);
            Halo(wallOn, wallLamp.position + new Vector3(0.05f, -0.12f, 0f), glowMat, 0.7f);
            r.nightOnly.Add(wallOn.gameObject);

            // papan nama taman + info (interaksi E)
            var board = P11B.Group("Papan_Taman", garden);
            board.position = new Vector3(WallOut + 1.3f, 0f, -1.35f);
            board.rotation = Quaternion.Euler(0f, 90f, 0f);                 // muka papan menghadap -X: terbaca saat keluar pintu
            P11B.Box("Tiang", board, new Vector3(0f, 0.55f, 0f), new Vector3(0.08f, 1.1f, 0.08f), fenceMat, true);
            P11B.Box("Papan", board, new Vector3(0f, 1.15f, 0f), new Vector3(0.9f, 0.4f, 0.05f), fenceMat, false);
            P11B.Text("Teks", board, new Vector3(0f, 1.15f, -0.03f), Quaternion.identity, "HALAMAN SERVIS", 0.02f, new Color(0.12f, 0.08f, 0.05f), new Vector2(0.8f, 0.2f));
            board.gameObject.AddComponent<InfoPoint>().Configure("Halaman Servis",
                "<b>Halaman belakang bengkel</b> di sisi timur, diakses lewat pintu belakang. Lantai paving block, gerbang geser di sisi selatan.\n" +
                "<b>Barang bekas:</b> tumpukan ban, rongsokan logam, blok mesin, palet, peti, drum oli, rak suku cadang GameBot.\n" +
                "<b>Aset Poly Haven (CC0):</b> peti kayu, drum, tekstur bata (factory_brick) & paving block (stone_pathway).\n" +
                "<b>Malam:</b> 4 lampu halaman + lampu dinding menyala (Realtime).");

            // light probe halaman (objek dinamis di luar: player, pintu)
            var lpg = new GameObject("LightProbeGroup_Taman").AddComponent<LightProbeGroup>();
            lpg.transform.SetParent(lighting, false);
            var pts = new List<Vector3>();
            foreach (var y in new[] { 0.6f, 2.4f })
                for (float x = 8f; x <= 18.01f; x += 2.5f)
                    for (float z = -7f; z <= 7.01f; z += 3.5f)
                        pts.Add(new Vector3(x, y, z));
            lpg.probePositions = pts.ToArray();

            foreach (var g in r.nightOnly) g.SetActive(false);    // suasana awal: Siang
            return r;
        }

        // ================================================================== ganti taman -> halaman belakang (scene aktif)
        [MenuItem("Final Project/Tambahan/Ganti Taman jadi Halaman Belakang (scene aktif)", false, 72)]
        public static void ReplaceGardenMenu()
        {
            P11B.Guard(() =>
            {
                var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
                var roots = scene.GetRootGameObjects();
                GameObject Root(string n) => System.Array.Find(roots, g => g.name == n);
                var env = Root("Environment"); var props = Root("Props"); var lighting = Root("Lighting"); var systems = Root("Systems");
                if (env == null || props == null || lighting == null || systems == null)
                {
                    EditorUtility.DisplayDialog("Final Project", "Buka scene FP_Bengkel dulu, lalu jalankan menu ini lagi.", "OK");
                    return;
                }
                // hapus taman / halaman lama beserta pintu, tanda, dan light probe-nya
                var old = new List<GameObject>();
                foreach (var root in new[] { env, props, lighting })
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                        if (t.name == "Taman_Luar" || t.name == "Halaman_Belakang" || t.name == "Pintu_Taman (engsel)" ||
                            t.name == "Tanda_Taman" || t.name == "LightProbeGroup_Taman")
                            old.Add(t.gameObject);
                foreach (var g in old) if (g != null) Object.DestroyImmediate(g);

                var result = Build(env.transform, props.transform, lighting.transform);
                var dayNight = systems.GetComponent<DayNightController>();
                if (dayNight != null)
                {
                    var so = new SerializedObject(dayNight);
                    var arr = so.FindProperty("nightOnlyObjects");
                    for (int i = arr.arraySize - 1; i >= 0; i--)
                        if (arr.GetArrayElementAtIndex(i).objectReferenceValue == null) arr.DeleteArrayElementAtIndex(i);
                    foreach (var g in result.nightOnly)
                    {
                        arr.arraySize++;
                        arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = g;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                EditorUtility.DisplayDialog("Final Project",
                    "Taman sudah diganti menjadi halaman belakang (lantai paving block, tembok bata, gerbang, barang bekas; rumput & tanaman dihapus).\n\n" +
                    "Karena lantai & tembok masuk lightmap, jalankan lagi:\n4. Bake Day & Night\n5. Bake Occlusion Culling", "OK");
            });
        }

        // ================================================================== collider barang bekas
        /// <summary>
        /// Barang bekas dibuat dari primitive tanpa collider -> player bisa menembus. Setiap renderer di grup yang belum
        /// punya collider diberi BoxCollider (ukuran otomatis = bounds mesh). Prefab yang sudah ber-collider (peti, drum) dilewati.
        /// </summary>
        public static int AddScrapColliders(Transform scrap)
        {
            int added = 0;
            foreach (Transform item in scrap)
            {
                if (item.GetComponentInChildren<Collider>(true) != null) continue;
                foreach (var mr in item.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr.GetComponent<Collider>() != null) continue;
                    mr.gameObject.AddComponent<BoxCollider>();
                    added++;
                }
            }
            return added;
        }

        [MenuItem("Final Project/Tambahan/Perbaiki Collider Barang Bekas (scene aktif)", false, 73)]
        public static void FixScrapCollidersMenu()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            int added = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Barang_Bekas") added += AddScrapColliders(t);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            EditorUtility.DisplayDialog("Final Project", added + " collider ditambahkan pada barang bekas di halaman belakang.\nTidak perlu bake ulang.", "OK");
        }

        // ================================================================== bagian
        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Pohon stilasi: batang silinder + tiga kanopi bola. Collider hanya pada batang.</summary>
        static void Tree(Transform parent, string name, Vector3 basePos, float h, Material leaf, Material bark, bool gardenTree)
        {
            var root = P11B.Group(name, parent);
            root.position = basePos;
            var trunk = Prim(PrimitiveType.Cylinder, "Batang", root, basePos + new Vector3(0f, h * 0.3f, 0f), new Vector3(0.12f + h * 0.03f, h * 0.3f, 0.12f + h * 0.03f), bark, true);
            Prim(PrimitiveType.Sphere, "Kanopi", root, basePos + new Vector3(0f, h * 0.72f, 0f), new Vector3(h * 0.55f, h * 0.45f, h * 0.55f), leaf, false);
            Prim(PrimitiveType.Sphere, "Kanopi_Kiri", root, basePos + new Vector3(-h * 0.17f, h * 0.62f, h * 0.06f), Vector3.one * h * 0.36f, leaf, false);
            Prim(PrimitiveType.Sphere, "Kanopi_Kanan", root, basePos + new Vector3(h * 0.16f, h * 0.66f, -h * 0.07f), Vector3.one * h * 0.33f, leaf, false);
            if (gardenTree) P11B.SetStaticRecursive(root.gameObject, true);
            else
            {
                NoGI(root.gameObject, false);
                Object.DestroyImmediate(trunk.GetComponent<Collider>());     // di luar pagar, tidak terjangkau player
            }
        }

        const float WallH = 2.6f;

        /// <summary>Tembok bata halaman: dinding (collider, masuk lightmap) + pilar beton tiap ±3 m + kepala tembok.</summary>
        static void WallLine(Transform parent, Vector3 a, Vector3 b, Material wall, Material pillar)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.05f) return;
            var line = P11B.Group("Tembok_" + parent.childCount, parent);
            line.position = (a + b) / 2f;
            line.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);   // sumbu Z lokal = sepanjang tembok
            P11B.Box("Dinding", line, new Vector3(0f, WallH / 2f, 0f), new Vector3(0.2f, WallH, len), wall, true);
            P11B.Box("Kepala_Tembok", line, new Vector3(0f, WallH + 0.05f, 0f), new Vector3(0.3f, 0.1f, len + 0.1f), pillar, false);
            int pillars = Mathf.Max(2, Mathf.RoundToInt(len / 3f) + 1);
            for (int i = 0; i < pillars; i++)
            {
                float t = -len / 2f + len * i / (pillars - 1);
                P11B.Box("Pilar", line, new Vector3(0f, (WallH + 0.2f) / 2f, t), new Vector3(0.38f, WallH + 0.2f, 0.38f), pillar, false);
            }
        }

        /// <summary>Gerbang geser logam di celah tembok (tertutup, ber-collider).</summary>
        static void Gate(Transform parent, Vector3 center, float width, Material metal)
        {
            var g = P11B.Group("Gerbang_Geser", parent);
            g.position = center;
            P11B.Box("Daun_Gerbang", g, new Vector3(0f, 1.15f, 0f), new Vector3(width - 0.3f, 2.1f, 0.06f), P11B.Mat("M_Door_Metal"), true);
            P11B.Box("Rel", g, new Vector3(0f, 0.02f, 0f), new Vector3(width + 1.5f, 0.04f, 0.1f), metal, false);
            for (float x = -width / 2f + 0.35f; x <= width / 2f - 0.3f; x += 0.3f)
                P11B.Box("Jeruji", g, new Vector3(x, 1.15f, 0.05f), new Vector3(0.04f, 2.0f, 0.04f), metal, false);
            P11B.Box("Palang_Atas", g, new Vector3(0f, 2.15f, 0.05f), new Vector3(width - 0.3f, 0.08f, 0.06f), metal, false);
        }

        static GameObject Tire(Transform parent, Vector3 pos, Material rubber, Material metal)
        {
            var t = P11B.Group("Ban_Bekas", parent);
            t.position = pos;
            Prim(PrimitiveType.Cylinder, "Karet", t, pos, new Vector3(0.72f, 0.11f, 0.72f), rubber, false);
            Prim(PrimitiveType.Cylinder, "Velg", t, pos, new Vector3(0.36f, 0.115f, 0.36f), metal, false);
            return t.gameObject;
        }

        static void TireStack(Transform parent, Vector3 basePos, int count, Material rubber, Material metal)
        {
            for (int i = 0; i < count; i++)
            {
                var t = Tire(parent, basePos + new Vector3(0.03f * (i % 2 == 0 ? 1 : -1), 0.11f + i * 0.22f, 0.02f * i), rubber, metal);
                t.transform.rotation = Quaternion.Euler(0f, i * 23f, 0f);
            }
        }

        /// <summary>Palet kayu 1.2 x 0.8 m (3 balok bawah + 5 papan atas).</summary>
        static Transform Pallet(Transform parent, Vector3 pos, float yaw, Material wood)
        {
            var p = P11B.Group("Palet", parent);
            p.position = pos;
            foreach (float z in new[] { -0.35f, 0f, 0.35f })
                Prim(PrimitiveType.Cube, "Balok", p, pos + new Vector3(0f, 0.05f, z), new Vector3(1.2f, 0.1f, 0.1f), wood, false);
            for (int i = 0; i < 5; i++)
                Prim(PrimitiveType.Cube, "Papan", p, pos + new Vector3(-0.5f + i * 0.25f, 0.112f, 0f), new Vector3(0.14f, 0.025f, 0.8f), wood, false);
            p.rotation = Quaternion.Euler(0f, yaw, 0f);
            return p;
        }

        /// <summary>Rak logam berisi suku cadang GameBot bekas (kepala, lengan, roda).</summary>
        static void SpareRack(Transform parent, Vector3 pos, Material metal, Material bot, Material rubber)
        {
            var r = P11B.Group("Rak_SukuCadang_GameBot", parent);
            r.position = pos;
            foreach (float x in new[] { -0.72f, 0.72f })
                foreach (float z in new[] { -0.2f, 0.2f })
                    Prim(PrimitiveType.Cube, "Kaki", r, pos + new Vector3(x, 0.6f, z), new Vector3(0.05f, 1.2f, 0.05f), metal, false);
            foreach (float y in new[] { 0.4f, 0.9f })
                Prim(PrimitiveType.Cube, "Papan_Rak", r, pos + new Vector3(0f, y, 0f), new Vector3(1.5f, 0.04f, 0.45f), metal, false);
            var black = FPAssets.Mat("M_FP_MetalDark");
            foreach (float x in new[] { -0.4f, 0.35f })
            {
                Prim(PrimitiveType.Cube, "Kepala_Robot", r, pos + new Vector3(x, 0.58f, 0f), new Vector3(0.34f, 0.3f, 0.3f), bot, false);
                Prim(PrimitiveType.Cube, "Visor", r, pos + new Vector3(x, 0.6f, 0.155f), new Vector3(0.26f, 0.08f, 0.01f), black, false);
            }
            for (int i = 0; i < 3; i++)
            {
                var arm = Prim(PrimitiveType.Cylinder, "Lengan_Robot", r, pos + new Vector3(-0.45f + i * 0.4f, 0.98f, 0f), new Vector3(0.09f, 0.22f, 0.09f), bot, false);
                arm.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            }
            var wheel = Prim(PrimitiveType.Cylinder, "Roda_Robot", r, pos + new Vector3(0.55f, 1.07f, 0f), new Vector3(0.3f, 0.05f, 0.3f), rubber, false);
            wheel.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        static void FenceLine(Transform parent, Vector3 a, Vector3 b, Material mat)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            var line = P11B.Group("Pagar_" + parent.childCount, parent);
            line.position = (a + b) / 2f;
            line.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);   // sumbu Z lokal = sepanjang pagar
            int posts = Mathf.Max(2, Mathf.RoundToInt(len / 2f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float t = -len / 2f + len * i / (posts - 1);
                P11B.Box("Tiang", line, new Vector3(0f, 0.5f, t), new Vector3(0.1f, 1.0f, 0.1f), mat, false);
            }
            P11B.Box("Palang_Bawah", line, new Vector3(0f, 0.45f, 0f), new Vector3(0.04f, 0.08f, len), mat, false);
            P11B.Box("Palang_Atas", line, new Vector3(0f, 0.85f, 0f), new Vector3(0.04f, 0.08f, len), mat, false);
            var wall = new GameObject("Collider_Batas");
            wall.transform.SetParent(line, false);
            wall.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            wall.AddComponent<BoxCollider>().size = new Vector3(0.3f, 2.5f, len);
        }

        static GameObject LampPost(Transform parent, Vector3 pos, Material metal, Material glass, Material glow)
        {
            var root = P11B.Group("LampuTaman", parent);
            root.position = pos;
            P11B.Box("Alas", root, new Vector3(0f, 0.05f, 0f), new Vector3(0.25f, 0.1f, 0.25f), metal, false);
            var pole = Prim(PrimitiveType.Cylinder, "Tiang", root, pos + new Vector3(0f, 1.3f, 0f), new Vector3(0.08f, 1.3f, 0.08f), metal, true);
            Prim(PrimitiveType.Sphere, "Kap_Kaca", root, pos + new Vector3(0f, 2.72f, 0f), Vector3.one * 0.3f, glass, false);
            Prim(PrimitiveType.Cylinder, "Tutup", root, pos + new Vector3(0f, 2.9f, 0f), new Vector3(0.36f, 0.025f, 0.36f), metal, false);
            P11B.SetStaticRecursive(root.gameObject, true);
            var on = P11B.Group("Nyala", root);
            P11B.PointLight(on, "Cahaya", pos + new Vector3(0f, 2.6f, 0f), new Color(1f, 0.8f, 0.55f), 3.5f, 7f, LightmapBakeType.Realtime, LightShadows.None);
            Halo(on, pos + new Vector3(0f, 2.72f, 0f), glow, 1.1f);
            return on.gameObject;
        }

        static void Halo(Transform parent, Vector3 pos, Material glow, float size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Halo";
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.position = pos;
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = glow;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var cfg = q.AddComponent<CameraFacingGlow>();
            var so = new SerializedObject(cfg);
            var p = so.FindProperty("size");
            if (p != null) { p.floatValue = size; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        /// <summary>Statis untuk batching/occlusion, tetapi TIDAK masuk lightmap (diterangi probe).</summary>
        static void NoGI(GameObject go, bool castShadows)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
                var mr = t.GetComponent<MeshRenderer>();
                if (mr != null && !castShadows) mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static void SetLightmapScale(GameObject go, float scale)
        {
            var mr = go.GetComponent<MeshRenderer>();
            if (mr == null) return;
            var so = new SerializedObject(mr);
            var p = so.FindProperty("m_ScaleInLightmap");
            if (p != null) { p.floatValue = scale; so.ApplyModifiedPropertiesWithoutUndo(); }
        }
    }
}
