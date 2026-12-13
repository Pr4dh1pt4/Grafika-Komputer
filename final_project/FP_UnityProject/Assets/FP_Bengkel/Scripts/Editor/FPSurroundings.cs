// FPSurroundings.cs - Final Project: latar sekeliling bengkel (kawasan industri kecil).
//
// Sebelumnya hanya sisi timur (taman) yang berisi; sisi utara, selatan, dan barat (di balik gudang) kosong.
// Builder ini menambah:
//   - halaman beton di sekeliling bengkel, jalan aspal di barat & selatan (marka, trotoar)
//   - 7 bangunan tetangga (gudang, bengkel las, toko suku cadang) dengan jendela, rolling door, papan nama
//   - tumpukan kontainer di halaman utara, tiang listrik + kabel, lampu jalan
//   - deretan pohon latar & perbukitan di cakrawala (memudar oleh fog)
// Malam: sebagian jendela bangunan & lampu jalan menyala (emission + halo, TANPA Light -> murah).
//
// Optimasi: semua objek latar tidak masuk lightmap (tidak perlu bake ulang), tidak memberi bayangan
// (kecuali kontainer yang dekat), Batching Static + Occludee Static, sedikit material yang dipakai bersama.
// Player tidak bisa mencapai area ini (dinding bengkel & pagar taman), jadi tidak ada collider.
//
// Menu: Final Project > Tambahan > Pasang Latar Sekeliling (scene aktif)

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
    public static class FPSurroundings
    {
        const string RootName = "Latar_Sekeliling";
        const float BuildingX0 = P11B.StoreX - P11B.T;     // -12.25 (sisi barat gudang)
        const float BuildingX1 = P11B.HallX + P11B.T;      //   7.25 (sisi timur aula)
        const float BuildingZ = P11B.HallZ + P11B.T;       //   5.25
        const float WestRoadX = -19f, SouthRoadZ = -19f, RoadW = 7f;

        static Material asphalt, paint, darkGlass, windowLit, hill, lampHead, concrete, brick, metalPlate, roof, paintA, paintB, door, sign, pole, wire, leaf1, leaf2, bark, glow;
        static Material[] containerMats;
        static List<GameObject> nightOnly;
        static System.Random rnd;

        [MenuItem("Final Project/Tambahan/Pasang Latar Sekeliling (scene aktif)", false, 71)]
        public static void InstallMenu()
        {
            P11B.Guard(() =>
            {
                var scene = EditorSceneManager.GetActiveScene();
                var roots = scene.GetRootGameObjects();
                var env = roots.FirstOrDefault(g => g.name == "Environment");
                var systems = roots.FirstOrDefault(g => g.name == "Systems");
                if (env == null || systems == null)
                {
                    EditorUtility.DisplayDialog("Final Project", "Buka scene " + FPSceneBuilder.ScenePath + " dulu, lalu jalankan menu ini lagi.", "OK");
                    return;
                }
                Build(env.transform, systems.GetComponent<DayNightController>());
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                EditorUtility.DisplayDialog("Final Project",
                    "Latar sekeliling sudah dipasang (jalan, bangunan, kontainer, tiang listrik, pohon, bukit).\n\n" +
                    "Tidak perlu bake lightmap ulang. Disarankan menjalankan lagi:\nFinal Project > 5. Bake Occlusion Culling", "OK");
            });
        }

        public static void Build(Transform env, DayNightController dayNight)
        {
            // hapus versi lama (menu boleh dijalankan berulang)
            foreach (var t in env.GetComponentsInChildren<Transform>(true).Where(t => t.name == RootName).ToArray())
                Object.DestroyImmediate(t.gameObject);

            P11B.Progress("Latar sekeliling", 0.85f);
            nightOnly = new List<GameObject>();
            rnd = new System.Random(2026);
            CreateMaterials();
            var root = P11B.Group(RootName, env);

            Ground(P11B.Group("Tanah_Jalan", root));
            Buildings(P11B.Group("Bangunan_Tetangga", root));
            Containers(P11B.Group("Kontainer", root));
            Utilities(P11B.Group("Tiang_Listrik_Lampu_Jalan", root));
            Trees(P11B.Group("Pohon_Latar", root));
            Hills(P11B.Group("Perbukitan", root));

            // statis untuk batching & occlusion, tetapi TIDAK masuk lightmap; bayangan hanya untuk badan kontainer
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
                var mr = t.GetComponent<MeshRenderer>();
                if (mr == null) continue;
                bool isHalo = t.GetComponent<CameraFacingGlow>() != null;
                if (isHalo) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);       // halo berputar menghadap kamera
                mr.shadowCastingMode = t.name == "Badan" && t.IsChildOf(root.Find("Kontainer")) ? ShadowCastingMode.On : ShadowCastingMode.Off;
                if (isHalo) mr.receiveShadows = false;
            }

            // objek khusus Malam -> DayNightController
            foreach (var g in nightOnly) g.SetActive(false);
            if (dayNight != null)
            {
                var so = new SerializedObject(dayNight);
                var arr = so.FindProperty("nightOnlyObjects");
                if (arr != null)
                {
                    for (int i = arr.arraySize - 1; i >= 0; i--)
                        if (arr.GetArrayElementAtIndex(i).objectReferenceValue == null) arr.DeleteArrayElementAtIndex(i);
                    foreach (var g in nightOnly)
                    {
                        arr.arraySize++;
                        arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = g;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                else Debug.LogWarning("[FP] nightOnlyObjects tidak ditemukan di DayNightController; jendela/lampu jalan malam tidak terhubung.");
            }
            int count = root.GetComponentsInChildren<MeshRenderer>(true).Length;
            Debug.Log("[FP] Latar sekeliling dibuat: " + count + " renderer, " + nightOnly.Count + " grup khusus Malam.");
        }

        // ================================================================== material
        static void CreateMaterials()
        {
            Material Lit(string n, Color c, float smooth, float metal = 0f, Color emission = default) =>
                P11B.LitMaterial(n, new P11B.LitSpec { baseColor = c, smoothness = smooth, metallic = metal, emission = emission });
            asphalt = Lit("M_FP_Latar_Aspal", new Color(0.13f, 0.13f, 0.14f), 0.25f);
            paint = Lit("M_FP_Latar_Marka", new Color(0.92f, 0.9f, 0.82f), 0.3f);
            darkGlass = Lit("M_FP_Latar_KacaGelap", new Color(0.07f, 0.09f, 0.11f), 0.9f, 0.3f);
            windowLit = Lit("M_FP_Latar_JendelaNyala", new Color(1f, 0.86f, 0.6f), 0.5f, 0f, new Color(2.6f, 1.9f, 1.05f));
            hill = Lit("M_FP_Latar_Bukit", new Color(0.2f, 0.3f, 0.22f), 0.05f);
            lampHead = Lit("M_FP_Latar_KepalaLampu", new Color(0.95f, 0.92f, 0.85f), 0.6f, 0f, new Color(0.6f, 0.5f, 0.35f));
            paintA = Lit("M_FP_Latar_DindingKrem", new Color(0.68f, 0.64f, 0.56f), 0.2f);
            paintB = Lit("M_FP_Latar_DindingBiru", new Color(0.36f, 0.45f, 0.53f), 0.25f);
            containerMats = new[]
            {
                Lit("M_FP_Latar_KontainerMerah", new Color(0.55f, 0.12f, 0.08f), 0.35f, 0.4f),
                Lit("M_FP_Latar_KontainerBiru", new Color(0.1f, 0.24f, 0.48f), 0.35f, 0.4f),
                Lit("M_FP_Latar_KontainerHijau", new Color(0.16f, 0.36f, 0.2f), 0.35f, 0.4f),
                Lit("M_FP_Latar_KontainerOranye", new Color(0.8f, 0.42f, 0.08f), 0.35f, 0.4f),
            };
            concrete = P11B.Mat("M_Floor_Concrete");
            brick = P11B.Mat("M_Wall_Brick");
            metalPlate = P11B.Mat("M_Metal_Plate");
            roof = P11B.Mat("M_Ceiling_Metal");
            door = P11B.Mat("M_Door_Metal");
            sign = P11B.Mat("M_Emission_Sign");
            wire = P11B.Mat("M_Metal_Dark");
            leaf1 = P11B.Mat("M_FP_Daun1");
            leaf2 = P11B.Mat("M_FP_Daun2");
            bark = P11B.Mat("M_FP_KulitPohon");
            pole = bark;
            glow = FPAssets.UnlitAdditiveMat("M_FX_LampGlow", "SoftDot", new Color(2.4f, 1.7f, 1.0f, 0.85f));
        }

        // ================================================================== tanah & jalan
        static void Ground(Transform g)
        {
            // tanah sangat luas di bawah semuanya (menutup tepi tanah latar taman)
            P11B.Box("Tanah_Luas", g, new Vector3(0f, -0.32f, 0f), new Vector3(420f, 0.1f, 420f), P11B.Mat("M_FP_RumputLatar"), false, false);
            // halaman beton bengkel (utara, selatan, barat)
            float x0 = WestRoadX + RoadW / 2f + 1.5f, x1 = BuildingX1 - 0.05f, z = 10.5f;
            P11B.Box("Halaman_Beton", g, new Vector3((x0 + x1) / 2f, -0.06f, 0f), new Vector3(x1 - x0, 0.1f, 2f * z), concrete, false, false);

            // jalan barat (utara-selatan) & jalan selatan (barat-timur), tidak saling tumpang tindih
            P11B.Box("Jalan_Barat", g, new Vector3(WestRoadX, -0.07f, 0f), new Vector3(RoadW, 0.1f, 300f), asphalt, false, false);
            float sx0 = WestRoadX + RoadW / 2f, sx1 = 150f;
            P11B.Box("Jalan_Selatan", g, new Vector3((sx0 + sx1) / 2f, -0.07f, SouthRoadZ), new Vector3(sx1 - sx0, 0.1f, RoadW), asphalt, false, false);
            for (float zz = -140f; zz <= 140f; zz += 6f)
                if (Mathf.Abs(zz - SouthRoadZ) > RoadW) Cube("Marka", g, new Vector3(WestRoadX, -0.015f, zz), new Vector3(0.18f, 0.01f, 3f), paint);
            for (float xx = sx0 + 4f; xx <= 140f; xx += 6f)
                Cube("Marka", g, new Vector3(xx, -0.015f, SouthRoadZ), new Vector3(3f, 0.01f, 0.18f), paint);

            // trotoar (sedikit lebih tinggi dari jalan)
            foreach (float side in new[] { -1f, 1f })
                P11B.Box("Trotoar_Barat", g, new Vector3(WestRoadX + side * (RoadW / 2f + 0.75f), 0.0f, 0f), new Vector3(1.5f, 0.14f, 300f), concrete, false, false);
            P11B.Box("Trotoar_Selatan", g, new Vector3((sx0 + 1.5f + sx1) / 2f, 0.0f, SouthRoadZ + RoadW / 2f + 0.75f), new Vector3(sx1 - sx0 - 1.5f, 0.14f, 1.5f), concrete, false, false);
            P11B.Box("Trotoar_Selatan2", g, new Vector3((sx0 + 1.5f + sx1) / 2f, 0.0f, SouthRoadZ - RoadW / 2f - 0.75f), new Vector3(sx1 - sx0 - 1.5f, 0.14f, 1.5f), concrete, false, false);
        }

        // ================================================================== bangunan tetangga
        static void Buildings(Transform g)
        {
            // posisi (x, z), ukuran (lebar X, tinggi, dalam Z), material dinding, arah muka (ke bengkel), papan nama
            Building(g, "Gudang_Utara", new Vector3(-3f, 0f, 18f), new Vector3(17f, 7f, 9f), metalPlate, Vector3.back, "GUDANG 02");
            Building(g, "Bengkel_Las", new Vector3(13.5f, 0f, 20.5f), new Vector3(11f, 5.5f, 8f), brick, Vector3.back, "BENGKEL LAS");
            Building(g, "Toko_SukuCadang", new Vector3(-31f, 0f, -4f), new Vector3(11f, 8.5f, 20f), paintA, Vector3.right, "SUKU CADANG");
            Building(g, "Gudang_Barat", new Vector3(-30f, 0f, 20f), new Vector3(10f, 6f, 12f), brick, Vector3.right, null);
            Building(g, "Pabrik_Selatan", new Vector3(-3f, 0f, -31f), new Vector3(20f, 9f, 11f), paintB, Vector3.forward, "ROBOTIKA NUSANTARA");
            Building(g, "Gudang_Tenggara", new Vector3(19f, 0f, -30f), new Vector3(14f, 6.5f, 9f), metalPlate, Vector3.forward, null);
            Building(g, "Kantor_BaratDaya", new Vector3(-30f, 0f, -30f), new Vector3(10f, 11f, 10f), paintA, Vector3.forward, "KANTOR");
        }

        static void Building(Transform parent, string name, Vector3 pos, Vector3 size, Material wall, Vector3 facing, string label)
        {
            var b = P11B.Group(name, parent);
            b.position = pos;
            P11B.Box("Badan", b, new Vector3(0f, size.y / 2f, 0f), size, wall, false, false);
            P11B.Box("Atap", b, new Vector3(0f, size.y + 0.15f, 0f), new Vector3(size.x + 0.6f, 0.3f, size.z + 0.6f), roof, false, false);
            // unit AC / ventilasi di atap
            Cube("Ventilasi", b, pos + new Vector3(size.x * 0.25f, size.y + 0.7f, size.z * 0.15f), new Vector3(1.4f, 0.8f, 1.2f), wire);
            Cube("Ventilasi", b, pos + new Vector3(-size.x * 0.2f, size.y + 0.55f, -size.z * 0.2f), new Vector3(1.0f, 0.5f, 1.0f), wire);

            // muka bangunan (menghadap bengkel): sumbu X lokal sepanjang muka, +Z lokal keluar dari muka
            bool alongX = Mathf.Abs(facing.z) > 0.5f;
            float faceW = alongX ? size.x : size.z;
            float halfDepth = alongX ? size.z / 2f : size.x / 2f;
            var face = P11B.Group("Muka", b);
            face.position = pos + facing * halfDepth;
            face.rotation = Quaternion.LookRotation(facing, Vector3.up);
            var lit = P11B.Group("Jendela_Nyala (Malam)", face);
            nightOnly.Add(lit.gameObject);

            // rolling door di sisi kiri
            float doorX = -faceW / 2f + 3.2f;
            LocalCube("RollingDoor", face, new Vector3(doorX, 2.0f, 0.04f), new Vector3(4.0f, 4.0f, 0.08f), door);
            LocalCube("RollingDoor_Kotak", face, new Vector3(doorX, 4.15f, 0.12f), new Vector3(4.3f, 0.35f, 0.25f), wire);

            // jendela: baris bawah (di kanan pintu) + baris atas (penuh)
            for (float y = 2.0f; y < size.y - 1.3f; y += 2.6f)
            {
                for (float x = -faceW / 2f + 1.4f; x <= faceW / 2f - 1.4f; x += 2.3f)
                {
                    if (y < 4.5f && x < doorX + 3.0f) continue;
                    LocalCube("Jendela", face, new Vector3(x, y, 0.03f), new Vector3(1.4f, 1.1f, 0.06f), darkGlass);
                    if (rnd.NextDouble() < 0.5) LocalCube("Jendela_Nyala", lit, new Vector3(x, y, 0.07f), new Vector3(1.3f, 1.0f, 0.02f), windowLit);
                }
            }

            // papan nama
            if (!string.IsNullOrEmpty(label))
            {
                float w = Mathf.Min(faceW * 0.6f, 0.62f * label.Length + 1.2f);
                LocalCube("PapanNama", face, new Vector3(faceW * 0.12f, size.y - 0.9f, 0.08f), new Vector3(w, 1.1f, 0.12f), sign);
                // TextMesh terbaca dari sisi -Z lokalnya -> diputar 180 derajat agar terbaca dari depan muka
                P11B.Text("Teks", face, new Vector3(faceW * 0.12f, size.y - 0.9f, 0.16f), Quaternion.Euler(0f, 180f, 0f), label, 0.05f,
                          new Color(0.08f, 0.08f, 0.1f), new Vector2(w - 0.4f, 0.8f));
            }
        }

        // ================================================================== kontainer
        static void Containers(Transform g)
        {
            // halaman utara bengkel, sejajar dinding (kontainer 20 ft: 6.06 x 2.59 x 2.44 m)
            var size = new Vector3(6.06f, 2.59f, 2.44f);
            void C(Vector3 p, float yaw, int mat)
            {
                var c = P11B.Group("Kontainer", g);
                c.position = p;
                c.rotation = Quaternion.Euler(0f, yaw, 0f);
                LocalCube("Badan", c, new Vector3(0f, size.y / 2f, 0f), size, containerMats[mat]);
                LocalCube("Pintu", c, new Vector3(size.x / 2f + 0.01f, size.y / 2f, 0f), new Vector3(0.04f, size.y - 0.15f, size.z - 0.15f), wire);
                for (float x = -size.x / 2f + 0.5f; x < size.x / 2f - 0.3f; x += 0.6f)     // rusuk dinding
                    foreach (float side in new[] { -1f, 1f })
                        LocalCube("Rusuk", c, new Vector3(x, size.y / 2f, side * (size.z / 2f + 0.02f)), new Vector3(0.08f, size.y - 0.2f, 0.04f), containerMats[mat]);
            }
            C(new Vector3(-9.0f, 0f, 7.6f), 0f, 0);
            C(new Vector3(-9.0f, 2.62f, 7.7f), 3f, 1);
            C(new Vector3(-2.6f, 0f, 7.8f), 0f, 2);
            C(new Vector3(-8.5f, 0f, -8.2f), 0f, 3);
        }

        // ================================================================== tiang listrik & lampu jalan
        static void Utilities(Transform g)
        {
            // tiang listrik di sisi timur jalan barat + kabel
            float px = WestRoadX + RoadW / 2f + 1.2f;
            Vector3? prev = null;
            for (float z = -60f; z <= 60.01f; z += 12f)
            {
                var top = new Vector3(px, 8.2f, z);
                Cube("TiangListrik", g, new Vector3(px, 4.2f, z), new Vector3(0.28f, 8.4f, 0.28f), pole);
                Cube("Palang", g, new Vector3(px, 7.9f, z), new Vector3(1.8f, 0.14f, 0.14f), pole);
                if (prev.HasValue)
                    foreach (float dx in new[] { -0.75f, 0f, 0.75f })
                        Wire(g, prev.Value + new Vector3(dx, -0.2f, 0f), top + new Vector3(dx, -0.2f, 0f));
                prev = top;
            }
            // lampu jalan di sisi utara jalan selatan & sisi timur jalan barat
            for (float x = -10f; x <= 70f; x += 13f) StreetLamp(g, new Vector3(x, 0f, SouthRoadZ + RoadW / 2f + 0.9f), Vector3.back);
            for (float z = -50f; z <= 50f; z += 13f) StreetLamp(g, new Vector3(WestRoadX - RoadW / 2f - 0.9f, 0f, z), Vector3.right);
        }

        static void Wire(Transform g, Vector3 a, Vector3 b)
        {
            var mid = (a + b) / 2f + Vector3.down * 0.35f;      // sedikit melendut: dua ruas
            foreach (var (p, q) in new[] { (a, mid), (mid, b) })
            {
                var w = Cube("Kabel", g, (p + q) / 2f, new Vector3(0.03f, 0.03f, Vector3.Distance(p, q)), wire);
                w.transform.rotation = Quaternion.LookRotation(q - p, Vector3.up);
            }
        }

        static void StreetLamp(Transform g, Vector3 pos, Vector3 arm)
        {
            var l = P11B.Group("LampuJalan", g);
            l.position = pos;
            Cube("Tiang", l, pos + new Vector3(0f, 3.0f, 0f), new Vector3(0.14f, 6.0f, 0.14f), wire);
            Cube("Lengan", l, pos + new Vector3(0f, 5.95f, 0f) + arm * 0.7f, arm.x != 0f ? new Vector3(1.4f, 0.1f, 0.1f) : new Vector3(0.1f, 0.1f, 1.4f), wire);
            Cube("Kepala", l, pos + new Vector3(0f, 5.85f, 0f) + arm * 1.3f, new Vector3(0.45f, 0.12f, 0.45f), lampHead);
            var on = P11B.Group("Nyala (Malam)", l);
            nightOnly.Add(on.gameObject);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Halo";
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(on, false);
            q.transform.position = pos + new Vector3(0f, 5.7f, 0f) + arm * 1.3f;
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = glow;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var cfg = q.AddComponent<CameraFacingGlow>();
            var so = new SerializedObject(cfg);
            var p = so.FindProperty("size");
            if (p != null) { p.floatValue = 1.6f; so.ApplyModifiedPropertiesWithoutUndo(); }
            // genangan cahaya di jalan (decal sederhana: quad additive datar)
            var pool = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pool.name = "Genangan_Cahaya";
            Object.DestroyImmediate(pool.GetComponent<Collider>());
            pool.transform.SetParent(on, false);
            pool.transform.position = pos + new Vector3(0f, 0.02f, 0f) + arm * 1.6f;
            pool.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            pool.transform.localScale = Vector3.one * 5f;
            var pr = pool.GetComponent<MeshRenderer>();
            pr.sharedMaterial = glow;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
            pr.lightProbeUsage = LightProbeUsage.Off;
        }

        // ================================================================== pohon & bukit
        static void Trees(Transform g)
        {
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            void T(Vector3 p, float h)
            {
                var t = P11B.Group("PohonLatar", g);
                t.position = p;
                var leaf = rnd.Next(2) == 0 ? leaf1 : leaf2;
                Cube("Batang", t, p + new Vector3(0f, h * 0.3f, 0f), new Vector3(0.2f + h * 0.03f, h * 0.6f, 0.2f + h * 0.03f), bark);
                Sphere("Kanopi", t, p + new Vector3(0f, h * 0.72f, 0f), new Vector3(h * 0.55f, h * 0.45f, h * 0.55f), leaf);
                Sphere("Kanopi2", t, p + new Vector3(h * 0.15f, h * 0.62f, -h * 0.08f), Vector3.one * h * 0.34f, leaf);
            }
            // di belakang bangunan utara & selatan, dan di balik bangunan barat
            for (float x = -40f; x <= 34f; x += R(4.5f, 6.5f)) T(new Vector3(x, 0f, R(27f, 33f)), R(6f, 9f));
            for (float x = -40f; x <= 40f; x += R(4.5f, 6.5f)) T(new Vector3(x, 0f, R(-42f, -38f)), R(6f, 9f));
            for (float z = -36f; z <= 30f; z += R(4.5f, 6.5f)) T(new Vector3(R(-44f, -40f), 0f, z), R(6f, 9f));
            // beberapa pohon di halaman antar bangunan
            foreach (var p in new[] { new Vector3(-24.5f, 0f, 9f), new Vector3(-24.5f, 0f, -16f), new Vector3(-13.5f, 0f, 14f), new Vector3(9f, 0f, -25f), new Vector3(-13.5f, 0f, 25f) })
                T(p, R(4.5f, 6.5f));
        }

        static void Hills(Transform g)
        {
            // perbukitan rendah di cakrawala (fog membuatnya memudar ke langit)
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f + (float)rnd.NextDouble() * 0.3f;
                float d = 150f + (float)rnd.NextDouble() * 40f;
                var p = new Vector3(Mathf.Cos(a) * d, -2f, Mathf.Sin(a) * d);
                Sphere("Bukit", g, p, new Vector3(70f + (float)rnd.NextDouble() * 50f, 22f + (float)rnd.NextDouble() * 22f, 50f + (float)rnd.NextDouble() * 30f), hill)
                    .transform.rotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
            }
        }

        // ================================================================== helper primitive (tanpa collider)
        static GameObject Cube(string name, Transform parent, Vector3 worldPos, Vector3 scale, Material mat) =>
            Prim(PrimitiveType.Cube, name, parent, worldPos, scale, mat, true);

        static GameObject Sphere(string name, Transform parent, Vector3 worldPos, Vector3 scale, Material mat) =>
            Prim(PrimitiveType.Sphere, name, parent, worldPos, scale, mat, true);

        static GameObject LocalCube(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat) =>
            Prim(PrimitiveType.Cube, name, parent, localPos, scale, mat, false);

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool world)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            if (world) go.transform.position = pos; else go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
