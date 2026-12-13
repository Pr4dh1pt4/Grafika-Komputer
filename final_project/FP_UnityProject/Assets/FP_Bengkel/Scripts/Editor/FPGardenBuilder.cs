// FPGardenBuilder.cs - Final Project: latar luar + taman kecil di sisi timur bengkel.
//
//   - pintu taman di dinding timur (di antara dua jendela), DoorInteract seperti pintu gudang
//   - halaman rumput berpagar kayu, jalan setapak batu, plaza bundar dengan pohon di pot batu & dua bangku
//   - aset Poly Haven (CC0): bangku, kotak tanaman, pot tanaman, batu besar, kurcaci taman
//   - pohon stilasi buatan sendiri (batang + kanopi low-poly), serasi dengan GameBot yang juga dari primitive
//   - lampu taman & lampu dinding: menyala hanya saat Malam (DayNightController.nightOnlyObjects)
//   - latar: tanah luas + deretan pohon di luar pagar (tanpa lightmap & tanpa bayangan agar ringan)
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
        const float GardenZ = 8f;                         // pagar utara/selatan: z = +-8
        static readonly Vector3 PlazaPos = new Vector3(14.5f, 0f, 0f);

        public static Result Build(Transform env, Transform props, Transform lighting)
        {
            var r = new Result();
            var garden = P11B.Group("Taman_Luar", props);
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

            // ---------- tanah: halaman (lightmap) + latar luas (tanpa lightmap, cukup probe)
            var ground = P11B.Group("Tanah", garden);
            var lawn = P11B.Box("Rumput_Halaman", ground, new Vector3((WallOut + GardenEndX) / 2f, -0.05f, 0f),
                new Vector3(GardenEndX - WallOut, 0.1f, 2 * GardenZ), grass);
            SetLightmapScale(lawn, 0.3f);
            var far = P11B.Box("Rumput_Latar", ground, new Vector3(40f, -0.16f, 0f), new Vector3(150f, 0.1f, 150f), grassFar, true, false);
            NoGI(far, true);

            // ---------- jalan setapak & plaza
            float pathLen = PlazaPos.x - 2.1f - WallOut;
            P11B.Box("JalanSetapak", ground, new Vector3(WallOut + pathLen / 2f, 0.006f, 0f), new Vector3(pathLen, 0.012f, 1.4f), stone, false);
            var plaza = Prim(PrimitiveType.Cylinder, "Plaza", ground, PlazaPos + new Vector3(0f, 0.006f, 0f), new Vector3(4.4f, 0.006f, 4.4f), plazaMat, false);
            P11B.SetStaticRecursive(plaza, true);

            // pot batu di tengah plaza + pohon
            var pot = Prim(PrimitiveType.Cylinder, "PotBatu_Tengah", garden, PlazaPos + new Vector3(0f, 0.2f, 0f), new Vector3(1.3f, 0.2f, 1.3f), rim, true);
            P11B.SetStaticRecursive(pot, true);
            Prim(PrimitiveType.Cylinder, "Tanah_Pot", pot.transform.parent, PlazaPos + new Vector3(0f, 0.405f, 0f), new Vector3(1.15f, 0.005f, 1.15f), soil, false);
            Tree(garden, "Pohon_Tengah", PlazaPos + new Vector3(0f, 0.4f, 0f), 3.0f, leaf1, bark, true);

            // ---------- aset Poly Haven (CC0)
            P11B.Place("P_TamanBangku", garden, PlazaPos + new Vector3(0f, 0.012f, 2.75f), 180f, "Bangku_Utara");
            P11B.Place("P_TamanBangku", garden, PlazaPos + new Vector3(0f, 0.012f, -2.75f), 0f, "Bangku_Selatan");
            P11B.Place("P_TamanKotakTanaman2", garden, new Vector3(WallOut + 0.5f, 0f, -2.5f), 90f, "KotakTanaman_JendelaSelatan");
            P11B.Place("P_TamanKotakTanaman1", garden, new Vector3(WallOut + 0.5f, 0f, 2.5f), 90f, "KotakTanaman_JendelaUtara");
            P11B.Place("P_TamanKotakTanaman3", garden, new Vector3(18.0f, 0f, -6.8f), 0f, "KotakTanaman_SudutTenggara");
            P11B.Place("P_TamanKotakTanaman3", garden, new Vector3(10.0f, 0f, 6.9f), 180f, "KotakTanaman_Utara");
            foreach (var z in new[] { -0.95f, 0.95f })
            {
                var p = P11B.Place("P_TamanPotTanaman", garden, new Vector3(WallOut + 0.35f, 0f, z), 0f, "PotTanaman_Pintu");
                p.transform.localScale = Vector3.one * 2f;
            }
            P11B.Place("P_TamanBatu", garden, new Vector3(17.6f, 0f, 6.0f), 35f, "BatuBesar");
            P11B.Place("P_TamanKurcaci", garden, PlazaPos + new Vector3(1.6f, 0.012f, -2.1f), -120f, "KurcaciTaman");

            // ---------- pohon taman (buatan sendiri)
            Tree(garden, "Pohon_BaratDaya", new Vector3(9.6f, 0f, -6.3f), 3.6f, leaf2, bark, true);
            Tree(garden, "Pohon_Timur", new Vector3(18.3f, 0f, -1.0f), 4.2f, leaf1, bark, true);   // tepi kanan bingkai Shot 8, tidak menutup taman
            Tree(garden, "Pohon_TimurLaut", new Vector3(18.0f, 0f, 3.2f), 3.8f, leaf2, bark, true);
            Tree(garden, "Pohon_Utara", new Vector3(12.8f, 0f, 6.6f), 3.4f, leaf1, bark, true);

            // ---------- pagar kayu + collider tak terlihat (player tidak keluar halaman)
            var fence = P11B.Group("Pagar", garden);
            FenceLine(fence, new Vector3(GardenEndX - 0.05f, 0f, -GardenZ), new Vector3(GardenEndX - 0.05f, 0f, GardenZ), fenceMat);
            FenceLine(fence, new Vector3(WallOut, 0f, GardenZ - 0.05f), new Vector3(GardenEndX, 0f, GardenZ - 0.05f), fenceMat);
            FenceLine(fence, new Vector3(WallOut, 0f, -GardenZ + 0.05f), new Vector3(GardenEndX, 0f, -GardenZ + 0.05f), fenceMat);
            // pojok barat (arah gudang): celah antara sudut bangunan (z = +-5.25) dan pagar utara/selatan (z = +-8)
            const float BuildingZ = P11B.HallZ + P11B.T;      // 5.25
            FenceLine(fence, new Vector3(WallOut + 0.05f, 0f, BuildingZ), new Vector3(WallOut + 0.05f, 0f, GardenZ), fenceMat);
            FenceLine(fence, new Vector3(WallOut + 0.05f, 0f, -GardenZ), new Vector3(WallOut + 0.05f, 0f, -BuildingZ), fenceMat);

            // ---------- latar: deretan pohon di luar pagar (ringan: tanpa bayangan & lightmap)
            var backdrop = P11B.Group("Latar_Pohon", garden);
            var rnd = new System.Random(11);
            float Rand(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            for (float z = -13f; z <= 13.01f; z += 2.6f)
                Tree(backdrop, "PohonLatar", new Vector3(Rand(21.5f, 26f), 0f, z + Rand(-0.6f, 0.6f)), Rand(4.5f, 7.5f), rnd.Next(2) == 0 ? leaf1 : leaf2, bark, false);
            for (float x = 9f; x <= 20.01f; x += 2.8f)
                foreach (float side in new[] { -1f, 1f })
                    Tree(backdrop, "PohonLatar", new Vector3(x + Rand(-0.5f, 0.5f), 0f, side * Rand(10.5f, 13f)), Rand(4.5f, 7f), rnd.Next(2) == 0 ? leaf1 : leaf2, bark, false);

            // ---------- lampu taman (menyala saat Malam)
            foreach (var pos in new[] { new Vector3(9.0f, 0f, 1.1f), new Vector3(11.6f, 0f, -1.1f), new Vector3(16.7f, 0f, 1.7f), new Vector3(16.7f, 0f, -1.7f) })
                r.nightOnly.Add(LampPost(garden, pos, metal, lampGlass, glowMat));

            // ---------- pintu taman di dinding timur
            var hinge = new GameObject("Pintu_Taman (engsel)");
            hinge.transform.SetParent(env, false);
            hinge.transform.position = new Vector3(P11B.HallX + P11B.T / 2f, 0f, -P11B.DoorW / 2f);
            P11B.Box("Daun_Pintu", hinge.transform, new Vector3(0f, P11B.DoorH / 2f, P11B.DoorW / 2f),
                new Vector3(0.06f, P11B.DoorH - 0.02f, P11B.DoorW - 0.04f), P11B.Mat("M_Door_Metal"), true, false);
            foreach (float side in new[] { -1f, 1f })
                P11B.Box("Gagang", hinge.transform, new Vector3(side * 0.06f, 1.0f, P11B.DoorW - 0.15f), new Vector3(0.04f, 0.04f, 0.14f), P11B.Mat("M_Exp_Logam"), false, false);
            hinge.AddComponent<DoorInteract>().Configure("taman", hinge.transform, 100f);   // membuka ke luar (+X)

            // tanda "TAMAN" di atas pintu (sisi dalam) + lampu dinding di luar
            var sign = P11B.Group("Tanda_Taman", props);
            sign.position = new Vector3(P11B.HallX - 0.03f, P11B.DoorH + 0.35f, 0f);
            sign.rotation = Quaternion.Euler(0f, 90f, 0f);
            P11B.Box("Panel", sign, Vector3.zero, new Vector3(0.7f, 0.22f, 0.03f), P11B.Mat("M_Emission_Sign"), false);
            P11B.Text("Teks", sign, new Vector3(0f, 0f, -0.02f), Quaternion.identity, "TAMAN", 0.02f, Color.black, new Vector2(0.58f, 0.15f));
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
            P11B.Text("Teks", board, new Vector3(0f, 1.15f, -0.03f), Quaternion.identity, "TAMAN GAMEBOT", 0.02f, new Color(0.12f, 0.08f, 0.05f), new Vector2(0.8f, 0.2f));
            board.gameObject.AddComponent<InfoPoint>().Configure("Taman GameBot",
                "<b>Latar luar & taman kecil</b> di sisi timur bengkel, diakses lewat pintu taman.\n" +
                "<b>Aset Poly Haven (CC0):</b> bangku kayu, 3 kotak tanaman, pot tanaman, batu besar, kurcaci taman, " +
                "tekstur rumput (grass_ground) & jalan batu (stone_pathway).\n" +
                "<b>Buatan kelompok:</b> pohon stilasi, pagar, lampu taman, plaza.\n" +
                "<b>Malam:</b> 4 lampu taman + lampu dinding menyala (Realtime).");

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
