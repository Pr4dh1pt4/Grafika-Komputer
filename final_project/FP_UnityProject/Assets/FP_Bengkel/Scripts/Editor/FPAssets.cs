// FPAssets.cs - Final Project Grafika Komputer (Kelompok Murid Bapak)
//
// Menyiapkan semua aset Final Project di Unity:
//   - import tekstur buatan kelompok (PBR tileable + atlas layar + tekstur partikel)
//   - import model Blender (ChargingPylon, ControlConsole) + remap material + atur LOD Group
//   - material URP Lit dan material Shader Graph (SG_EmissionPulse, SG_HologramScan)
//   - material partikel (URP Particles/Unlit, Additive) dan prefab VFX
//   - prefab properti (pylon, konsol + hologram)
// Material hanya DIBUAT bila belum ada (hasil eksperimen Inspector tidak tertimpa),
// kecuali menu "Reset Material Final Project" dipakai.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using P11;
using P11.EditorTools;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using P11B = P11.EditorTools.P11SceneBuilder;

namespace FP.EditorTools
{
    public static class FPAssets
    {
        public const string Root = "Assets/FP_Bengkel";
        public const string ModelDir = Root + "/Art/Models";
        public const string TexDir = Root + "/Art/Textures";
        public const string VfxTexDir = Root + "/Art/VFX";
        public const string ShaderDir = Root + "/Shaders";
        public const string MatDir = Root + "/Materials";
        public const string PrefabDir = Root + "/Prefabs";
        public const string SettingsDir = Root + "/Settings";
        public const string GeneratedDir = Root + "/Generated";
        public const string EmissionPulsePath = ShaderDir + "/SG_EmissionPulse.shadergraph";
        public const string HologramPath = ShaderDir + "/SG_HologramScan.shadergraph";
        public const string PylonFbx = ModelDir + "/ChargingPylon.fbx";
        public const string ConsoleFbx = ModelDir + "/ControlConsole.fbx";
        public const string GameBotFbx = "Assets/P11_Bengkel/Art/Models/GameBot.fbx";

        public static bool forceReset;

        // ================================================================== entry
        public static void ImportAll()
        {
            foreach (var d in new[] { MatDir, PrefabDir, SettingsDir, GeneratedDir }) P11B.EnsureFolder(d);
            P11B.Progress("Final Project: tekstur", 0.1f);
            ImportTextures();
            P11B.Progress("Final Project: material", 0.3f);
            CreateMaterials();
            EnsureGameBotEmission();
            P11B.Progress("Final Project: model Blender", 0.5f);
            var pylonModel = ImportModel(PylonFbx);
            var consoleModel = ImportModel(ConsoleFbx);
            P11B.Progress("Final Project: prefab VFX", 0.7f);
            FPVfx.CreateAllPrefabs();
            P11B.Progress("Final Project: prefab properti", 0.85f);
            MakePylonPrefab(pylonModel);
            MakeConsolePrefab(consoleModel);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FP] Import aset Final Project selesai.");
        }

        // ================================================================== tekstur
        public enum Kind { Color, Data, Normal, Particle }

        public static Texture2D Tex(string path, Kind kind, bool clamp = false, int maxSize = 1024)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null)
            {
                Debug.LogWarning("[FP] Tekstur tidak ditemukan: " + path);
                return null;
            }
            bool changed = false;
            var type = kind == Kind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != type) { imp.textureType = type; changed = true; }
            bool srgb = kind == Kind.Color || kind == Kind.Particle;
            if (kind != Kind.Normal && imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; changed = true; }
            if (kind == Kind.Data && imp.alphaSource != TextureImporterAlphaSource.FromInput) { imp.alphaSource = TextureImporterAlphaSource.FromInput; changed = true; }
            bool alphaTransparency = kind == Kind.Particle;
            if (imp.alphaIsTransparency != alphaTransparency) { imp.alphaIsTransparency = alphaTransparency; changed = true; }
            var wrap = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            if (imp.wrapMode != wrap) { imp.wrapMode = wrap; changed = true; }
            if (imp.maxTextureSize != maxSize) { imp.maxTextureSize = maxSize; changed = true; }
            if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; changed = true; }
            if (kind != Kind.Particle && imp.anisoLevel < 4) { imp.anisoLevel = 4; changed = true; }
            if (imp.textureCompression != TextureImporterCompression.Compressed) { imp.textureCompression = TextureImporterCompression.Compressed; changed = true; }
            if (changed) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void ImportTextures()
        {
            foreach (var set in new[] { "HazardPaint", "PanelMetal" })
            {
                Tex(TexDir + "/T_FP_" + set + "_BaseColor.png", Kind.Color);
                Tex(TexDir + "/T_FP_" + set + "_MS.png", Kind.Data);
                Tex(TexDir + "/T_FP_" + set + "_Normal.png", Kind.Normal);
            }
            Tex(TexDir + "/T_FP_ScreenAtlas.png", Kind.Color, true);
            foreach (var n in new[] { "SoftDot", "Spark", "Ring", "Smoke", "LightShaft" })
                Tex(VfxTexDir + "/T_VFX_" + n + ".png", Kind.Particle, true, 256);
        }

        // ================================================================== shader graph
        public static Shader ShaderGraph(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (s == null)
                throw new Exception("Shader Graph tidak ditemukan / gagal diimport: " + path +
                                    "\nBuka file tersebut di Project window, lihat pesan error di Console, " +
                                    "atau buat ulang mengikuti docs/PANDUAN_SHADER_GRAPH.md.");
            if (ShaderUtil.ShaderHasError(s))
                Debug.LogError("[FP] Shader Graph '" + path + "' punya error kompilasi. Buka di Shader Graph editor dan periksa Console.");
            return s;
        }

        // ================================================================== material
        public static Material Mat(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + name + ".mat");
            if (m == null) throw new Exception("Material " + name + " belum ada. Jalankan Final Project > 2. Import Aset dulu.");
            return m;
        }

        static Material GetOrCreate(string name, Shader shader, out bool configure)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            configure = m == null || forceReset;
            if (m == null)
            {
                m = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            if (configure && m.shader != shader) m.shader = shader;
            return m;
        }

        static Material Lit(string name, P11B.LitSpec spec)
        {
            var m = GetOrCreate(name, P11B.LitShader(), out bool cfg);
            if (cfg) P11B.ConfigureLit(m, spec);
            return m;
        }

        static Material Pulse(string name, Color baseColor, float metallic, float smooth, Color emissionHdr, float speed, float min, float max,
                              float band = 0f, float bandFreq = 3f, float bandSpeed = 1.2f, Texture2D baseMap = null, Texture2D emissionMap = null, float phase = 0f)
        {
            var m = GetOrCreate(name, ShaderGraph(EmissionPulsePath), out bool cfg);
            if (!cfg) return m;
            if (baseMap != null) m.SetTexture("_BaseMap", baseMap);
            if (emissionMap != null) m.SetTexture("_EmissionMap", emissionMap);
            m.SetColor("_BaseColor", baseColor);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smooth);
            m.SetColor("_EmissionColor", emissionHdr);
            m.SetFloat("_PulseSpeed", speed);
            m.SetFloat("_PulseMin", min);
            m.SetFloat("_PulseMax", max);
            m.SetFloat("_PulsePhase", phase);
            m.SetFloat("_BandStrength", band);
            m.SetFloat("_BandFrequency", bandFreq);
            m.SetFloat("_BandSpeed", bandSpeed);
            m.SetFloat("_BandSharpness", 6f);
            m.SetFloat("_EmissionBoost", 1f);
            // emission dianimasikan saat runtime -> tidak ikut di-bake ke lightmap
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material ParticleMat(string name, string texture, Color baseColor, bool cullOff = false)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) throw new Exception("Shader 'Universal Render Pipeline/Particles/Unlit' tidak ditemukan.");
            var m = GetOrCreate(name, shader, out bool cfg);
            if (!cfg) return m;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(VfxTexDir + "/T_VFX_" + texture + ".png"));
            // nilai > 1 (HDR) sengaja dipakai agar partikel terang memicu Bloom
            m.SetColor("_BaseColor", baseColor);
            m.SetFloat("_Surface", 1f);                 // Transparent
            m.SetFloat("_Blend", 2f);                   // Additive
            m.SetFloat("_Cull", cullOff ? 0f : 2f);     // 0 = Off (dua sisi), 2 = Back
            m.SetFloat("_ColorMode", 0f);               // warna partikel x material
            m.SetFloat("_SoftParticlesEnabled", 0f);
            BaseShaderGUI.SetMaterialKeywords(m);
            ParticleGUI.SetMaterialKeywords(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Material URP Unlit transparan additive untuk mesh biasa (mis. halo lampu). Berbeda dengan ParticleMat,
        /// warnanya tidak bergantung pada warna vertex, sehingga aman dipakai di quad.
        /// </summary>
        public static Material UnlitAdditiveMat(string name, string texture, Color hdrColor)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) throw new Exception("Shader 'Universal Render Pipeline/Unlit' tidak ditemukan.");
            var m = GetOrCreate(name, shader, out bool cfg);
            if (!cfg) return m;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(VfxTexDir + "/T_VFX_" + texture + ".png"));
            m.SetColor("_BaseColor", hdrColor);
            m.SetFloat("_Surface", 1f);                 // Transparent
            m.SetFloat("_Blend", 2f);                   // Additive
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_ZWrite", 0f);
            BaseShaderGUI.SetMaterialKeywords(m);
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void CreateMaterials()
        {
            Texture2D T(string n, Kind k) => AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + n + ".png");
            // --- permukaan buatan sendiri (UV model dalam meter -> tiling 1)
            Lit("M_FP_PanelMetal", new P11B.LitSpec
            {
                baseMap = T("T_FP_PanelMetal_BaseColor", Kind.Color), msMap = T("T_FP_PanelMetal_MS", Kind.Data),
                normalMap = T("T_FP_PanelMetal_Normal", Kind.Normal), smoothness = 1f, normalScale = 1f,
            });
            Lit("M_FP_HazardPaint", new P11B.LitSpec
            {
                baseMap = T("T_FP_HazardPaint_BaseColor", Kind.Color), msMap = T("T_FP_HazardPaint_MS", Kind.Data),
                normalMap = T("T_FP_HazardPaint_Normal", Kind.Normal), smoothness = 1f, normalScale = 0.8f,
            });
            Lit("M_FP_MetalDark", new P11B.LitSpec { baseColor = new Color(0.06f, 0.06f, 0.07f), metallic = 0.9f, smoothness = 0.55f });
            Lit("M_FP_Rubber", new P11B.LitSpec { baseColor = new Color(0.02f, 0.02f, 0.022f), metallic = 0f, smoothness = 0.25f });

            // --- Shader Graph SG_EmissionPulse: satu shader, banyak variasi lewat parameter exposed
            Pulse("M_FP_PylonEnergy", new Color(0.02f, 0.05f, 0.06f), 0.2f, 0.75f, new Color(0.15f, 0.85f, 1f) * 2.2f,
                  speed: 0.8f, min: 0.45f, max: 1f, band: 0.6f, bandFreq: 3f, bandSpeed: 1.2f);
            Pulse("M_FP_ConsoleScreen", Color.black, 0f, 0.85f, new Color(0.35f, 0.8f, 1f) * 1.6f,
                  speed: 0.35f, min: 0.85f, max: 1f, band: 0.15f, bandFreq: 6f, bandSpeed: 0.4f,
                  emissionMap: T("T_FP_ScreenAtlas", Kind.Color));
            Pulse("M_FP_Button", new Color(0.25f, 0.02f, 0.02f), 0f, 0.6f, new Color(1f, 0.12f, 0.08f) * 1.6f,
                  speed: 1.2f, min: 0.4f, max: 1f);
            Pulse("M_FP_PedestalRing", Color.black, 0f, 0.6f, new Color(0.1f, 0.85f, 1f) * 1.5f,
                  speed: 0.5f, min: 0.55f, max: 1f);
            Pulse("M_FP_Neon", Color.black, 0f, 0.6f, new Color(0.1f, 0.85f, 1f) * 4f,
                  speed: 0.25f, min: 0.85f, max: 1f);

            // --- Shader Graph SG_HologramScan
            var holo = GetOrCreate("M_FP_Hologram", ShaderGraph(HologramPath), out bool hcfg);
            if (hcfg)
            {
                holo.SetColor("_HoloColor", new Color(0.25f, 1.35f, 1.8f));
                holo.SetColor("_EdgeColor", new Color(2.4f, 4f, 4f));
                holo.SetFloat("_FresnelPower", 2f);
                holo.SetFloat("_BaseOpacity", 0.18f);
                holo.SetFloat("_ScanlineDensity", 28f);
                holo.SetFloat("_ScanlineSpeed", 0.6f);
                holo.SetFloat("_ScanlineStrength", 0.55f);
                holo.SetFloat("_FlickerSpeed", 14f);
                holo.SetFloat("_FlickerStrength", 0.2f);
                holo.SetFloat("_Reveal", 1f);
                holo.SetFloat("_RevealMinY", 0f);
                var gb = GameBotMesh();
                holo.SetFloat("_RevealMaxY", gb != null ? gb.bounds.max.y : 2.5f);
                holo.SetFloat("_EdgeWidth", 0.06f);
                holo.SetFloat("_NoiseScale", 40f);
                holo.SetFloat("_Alpha", 1f);
                EditorUtility.SetDirty(holo);
            }

            // --- partikel & atmosfer (URP Particles/Unlit, Additive)
            ParticleMat("M_FX_Dust", "SoftDot", new Color(1f, 0.92f, 0.78f, 0.55f));
            ParticleMat("M_FX_Spark", "Spark", new Color(4f, 2.2f, 1f, 1f));
            ParticleMat("M_FX_Arc", "Spark", new Color(1.2f, 3.5f, 4.5f, 1f));
            ParticleMat("M_FX_Ring", "Ring", new Color(1f, 3f, 4f, 1f), true);
            ParticleMat("M_FX_Flash", "SoftDot", new Color(2f, 4f, 5f, 1f));
            ParticleMat("M_FX_HoloSparkle", "SoftDot", new Color(0.8f, 2.5f, 3.2f, 1f));
            ParticleMat("M_FX_LightShaft", "LightShaft", new Color(1f, 0.86f, 0.62f, 0.10f), true);
        }

        /// <summary>
        /// M_GameBot_PBR (Praktikum 11) punya emission map, tetapi keyword _EMISSION-nya mati.
        /// Keyword diaktifkan di ASET agar varian shader-nya ikut masuk build; intensitas diatur GameBotActivator
        /// (redup saat standby, terang saat diaktifkan).
        /// </summary>
        static void EnsureGameBotEmission()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(P11B.MatDir + "/M_GameBot_PBR.mat");
            if (m == null || !m.HasProperty("_EmissionColor") || m.IsKeywordEnabled("_EMISSION")) return;
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;   // dinamis, tidak di-bake
            if (m.GetColor("_EmissionColor").maxColorComponent <= 0f) m.SetColor("_EmissionColor", new Color(2f, 2f, 2f, 1f));
            EditorUtility.SetDirty(m);
            Debug.Log("[FP] Emission M_GameBot_PBR diaktifkan (dikendalikan GameBotActivator).");
        }

        public static Mesh GameBotMesh()
        {
            return AssetDatabase.LoadAllAssetsAtPath(GameBotFbx).OfType<Mesh>().OrderByDescending(m => m.vertexCount).FirstOrDefault();
        }

        // ================================================================== model Blender
        static readonly Dictionary<string, string> Remap = new Dictionary<string, string>
        {
            { "FP_PanelMetal", "M_FP_PanelMetal" }, { "FP_HazardPaint", "M_FP_HazardPaint" },
            { "FP_MetalDark", "M_FP_MetalDark" }, { "FP_Rubber", "M_FP_Rubber" },
            { "FP_Energy", "M_FP_PylonEnergy" }, { "FP_Screen", "M_FP_ConsoleScreen" }, { "FP_Button", "M_FP_Button" },
        };

        static GameObject ImportModel(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) throw new Exception("Model tidak ditemukan: " + path);
            imp.globalScale = 1f;
            imp.useFileScale = true;                 // FBX Blender (Apply Unit, FBX_SCALE_ALL): 1 unit = 1 m
            imp.importCameras = false;
            imp.importLights = false;
            imp.importAnimation = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.CalculateMikk;
            imp.generateSecondaryUV = true;          // UV2 lightmap
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.addCollider = false;
            imp.SaveAndReimport();
            var names = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().Select(m => m.name).Distinct().ToList();
            foreach (var n in names)
            {
                string key = Remap.Keys.FirstOrDefault(k => n.StartsWith(k, StringComparison.Ordinal));
                if (key == null) { Debug.LogWarning("[FP] Material FBX '" + n + "' tidak dikenal (" + path + ")"); continue; }
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), Mat(Remap[key]));
            }
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>
        /// LOD Group dibuat otomatis oleh Unity dari nama objek *_LOD0/1/2 (Blender).
        /// Di sini batas transisi diatur: LOD0 >= 45 % tinggi layar, LOD1 >= 18 %, LOD2 >= 4 %, lebih kecil di-cull.
        /// </summary>
        static void ConfigureLods(GameObject root)
        {
            var lg = root.GetComponentInChildren<LODGroup>();
            if (lg == null)
            {
                Debug.LogWarning("[FP] LOD Group tidak dibuat otomatis untuk " + root.name + ". Periksa nama objek _LOD0.._LOD2 di FBX.");
                return;
            }
            var levels = new List<LOD>();
            float[] heights = { 0.45f, 0.18f, 0.04f };
            for (int i = 0; i < 3; i++)
            {
                var rs = lg.GetComponentsInChildren<Renderer>(true).Where(r => r.name.EndsWith("_LOD" + i, StringComparison.Ordinal)).ToArray();
                if (rs.Length > 0) levels.Add(new LOD(heights[Mathf.Min(i, heights.Length - 1)], rs));
            }
            if (levels.Count > 0)
            {
                lg.SetLODs(levels.ToArray());
                lg.fadeMode = LODFadeMode.None;
                lg.RecalculateBounds();
            }
        }

        public static void MakePylonPrefab(GameObject model)
        {
            var root = new GameObject("P_FP_ChargingPylon");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.transform.SetParent(root.transform, false);
            ConfigureLods(inst);
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.15f, 0f);
            col.height = 2.3f;
            col.radius = 0.36f;
            root.AddComponent<InfoPoint>().Configure("Pylon Pengisi Daya",
                "<b>Asal:</b> model buatan kelompok (Blender, script fp_blender_props.py)\n" +
                "<b>LOD:</b> LOD0 7.044 / LOD1 1.966 / LOD2 656 segitiga (LOD Group otomatis dari nama _LOD0.._LOD2)\n" +
                "<b>UV:</b> dibuat manual dalam meter, tekstur tileable 1 m buatan sendiri\n" +
                "<b>Material:</b>\n - Pelat logam & cat garis peringatan: URP Lit + Base/Metallic-Smoothness/Normal buatan sendiri\n" +
                " - Koil & orb: Shader Graph <b>SG_EmissionPulse</b> (denyut + pita energi mengalir ke atas)\n" +
                "<b>Efek:</b> percikan listrik (Particle System) + point light cyan real-time");
            P11B.SetStaticRecursive(root, true);
            var light = new GameObject("PylonLight");
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = new Vector3(0f, 2.13f, 0f);
            var l = light.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.25f, 0.85f, 1f);
            l.intensity = 0.6f;
            l.range = 3f;
            l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            var arcs = (GameObject)PrefabUtility.InstantiatePrefab(FPVfx.Prefab("P_VFX_PylonArcs"));
            arcs.transform.SetParent(root.transform, false);
            arcs.transform.localPosition = new Vector3(0f, 2.13f, 0f);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/P_FP_ChargingPylon.prefab");
            Object.DestroyImmediate(root);
        }

        public static void MakeConsolePrefab(GameObject model)
        {
            var root = new GameObject("P_FP_ControlConsole");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.transform.SetParent(root.transform, false);
            ConfigureLods(inst);
            P11B.AddBoundsCollider(root);
            P11B.SetStaticRecursive(root, true);
            var button = FindDeep(inst.transform, "ActivateButton");   // anak ControlConsole_LOD0 di Blender
            if (button != null) GameObjectUtility.SetStaticEditorFlags(button.gameObject, 0);   // tombol bergerak (ditekan)
            else Debug.LogWarning("[FP] ActivateButton tidak ditemukan di ControlConsole.fbx");
            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.minDistance = 1.5f;
            audio.maxDistance = 18f;

            var anchor = FindDeep(inst.transform, "HoloAnchor");
            Transform parent = anchor != null ? anchor : root.transform;
            if (anchor == null) Debug.LogWarning("[FP] HoloAnchor tidak ditemukan; hologram ditaruh di root konsol.");
            var holo = new GameObject("Hologram_GameBot");
            holo.transform.SetParent(parent, false);
            holo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            holo.transform.localScale = Vector3.one * 0.36f;
            holo.AddComponent<MeshFilter>().sharedMesh = GameBotMesh();
            var hr = holo.AddComponent<MeshRenderer>();
            hr.sharedMaterial = Mat("M_FP_Hologram");
            hr.shadowCastingMode = ShadowCastingMode.Off;
            hr.receiveShadows = false;
            hr.lightProbeUsage = LightProbeUsage.Off;
            hr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            holo.AddComponent<HologramMotion>();
            var sparkle = (GameObject)PrefabUtility.InstantiatePrefab(FPVfx.Prefab("P_VFX_HoloSparkle"));
            sparkle.transform.SetParent(parent, false);
            sparkle.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/P_FP_ControlConsole.prefab");
            Object.DestroyImmediate(root);
        }

        /// <summary>Cari anak (rekursif) berdasarkan nama; hierarki FBX: ControlConsole/ControlConsole_LOD0/ActivateButton.</summary>
        public static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }

        public static GameObject Prefab(string name)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + name + ".prefab");
            if (p == null) throw new Exception("Prefab " + name + " belum ada. Jalankan Final Project > 2. Import Aset dulu.");
            return p;
        }

        // ================================================================== mesh berkas cahaya jendela
        /// <summary>
        /// Prisma terbuka dari bukaan jendela ke arah sinar matahari (dir). Empat sisi, dua muka (Cull Off),
        /// UV: u melintang (0..1), v = 1 di jendela -> 0 di ujung (tekstur memudar).
        /// </summary>
        public static Mesh LightShaftMesh(string name, float width, float height, Vector3 dir, float length)
        {
            string path = GeneratedDir + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool create = mesh == null;
            if (create) mesh = new Mesh { name = name };
            mesh.Clear();
            Vector3 hz = new Vector3(0f, 0f, width * 0.5f), hy = new Vector3(0f, height * 0.5f, 0f);
            Vector3[] win = { -hz - hy, hz - hy, hz + hy, -hz + hy };    // persegi jendela (lokal, bidang YZ)
            Vector3 off = dir.normalized * length;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            for (int e = 0; e < 4; e++)
            {
                Vector3 a = win[e], b = win[(e + 1) % 4];
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(b + off); v.Add(a + off);
                uv.Add(new Vector2(0f, 1f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(1f, 0f)); uv.Add(new Vector2(0f, 0f));
                tri.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (create) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
