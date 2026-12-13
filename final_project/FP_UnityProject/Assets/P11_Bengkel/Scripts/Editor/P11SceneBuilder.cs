// P11SceneBuilder.cs - Praktikum 11 (Pekan 13) - Kelompok Murid Bapak
//
// Menu Unity "P11" untuk menyusun scene Bengkel GameBot secara otomatis:
//   P11 > Build Semua                     (langkah 1 - 3 sekaligus)
//   P11 > 1. Setup Project URP            (HDR, shadow, SSAO, Linear)
//   P11 > 2. Import Aset                  (tekstur, material URP Lit, model, prefab)
//   P11 > 3a / 3b. Build Scene Day / Night
//   P11 > 4. Bake Lighting Scene Aktif
//   P11 > Cek Kesiapan Project
//   P11 > Reset Material & Profile ke Nilai Awal
//
// Material dan Volume Profile hanya DIBUAT jika belum ada, sehingga hasil eksperimen
// Inspector tidak tertimpa saat builder dijalankan ulang. Scene SELALU dibangun ulang.
//
// FINAL PROJECT: file ini disalin dari Praktikum 11. Satu-satunya perubahan: fungsi dan
// konstanta pembantu dibuka (private -> internal) agar dipakai ulang oleh FPSceneBuilder
// (ruangan, properti, material, prefab). Menu "P11" lama tetap ada tetapi scene final
// dibangun lewat menu "Final Project".

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace P11.EditorTools
{
    public static class P11SceneBuilder
    {
        // ------------------------------------------------------------------ paths
        internal const string Root = "Assets/P11_Bengkel";
        internal const string ManifestPath = Root + "/P11_AssetManifest.json";
        internal const string MatDir = Root + "/Materials";
        internal const string PrefabDir = Root + "/Prefabs";
        internal const string SceneDir = Root + "/Scenes";
        internal const string SettingsDir = Root + "/Settings";
        internal const string MeshDir = Root + "/Generated/Meshes";
        public const string DayScene = "P11_Bengkel_Day";
        public const string NightScene = "P11_Bengkel_Night";

        // ------------------------------------------------------------------ layout (meter)
        internal const float H = 4.5f;          // tinggi ruangan
        internal const float T = 0.25f;         // tebal dinding
        internal const float HallX = 7f;        // aula: x -7..7
        internal const float HallZ = 5f;        //       z -5..5
        internal const float StoreX = -12f;     // gudang: x -12..-7
        internal const float StoreZ = 3f;       //         z -3..3
        internal const float DoorW = 1.2f, DoorH = 2.2f;
        internal static readonly Vector3 GameBotPos = new Vector3(0f, 0.15f, 2.0f);
        internal static readonly Vector3 SpawnPos = new Vector3(0f, 0f, -3.5f);

        internal static bool forceReset;

        // ================================================================== manifest
        [Serializable] internal class MatEntry
        {
            public string name, baseMap, msMap, occlusionMap, normalMap, emissionMap;
            public float[] baseColor, emissionColor;
            public float emissionIntensity, metallic, smoothness, alpha;
            public bool transparent;
        }
        [Serializable] internal class ModelEntry
        {
            public string name, fbx, origin, source, author, license;
            public float[] size;
            public string[] warnings;
            public MatEntry[] materials;
        }
        [Serializable] internal class SurfaceEntry
        {
            public string name, description, source, license, baseMap, msMap, occlusionMap, normalMap;
            public float textureSizeMeters, avgRoughness, avgMetallic;
        }
        [Serializable] internal class Manifest
        {
            public int version;
            public ModelEntry[] models;
            public SurfaceEntry[] surfaces;
        }

        internal static Manifest LoadManifest()
        {
            if (!File.Exists(ManifestPath))
                throw new Exception("Manifest tidak ditemukan: " + ManifestPath +
                                    "\nPastikan folder P11_Bengkel disalin utuh ke dalam folder Assets.");
            return JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
        }

        // ================================================================== menu
        [MenuItem("P11/Build Semua (Setup + Aset + Scene Day & Night)", false, 0)]
        public static void BuildAll()
        {
            if (!EditorUtility.DisplayDialog("P11 Build Semua",
                    "Langkah ini akan:\n1. Mengatur URP (HDR, shadow, SSAO)\n2. Import tekstur, material, model, prefab\n" +
                    "3. MEMBANGUN ULANG scene Day dan Night\n\nScene P11 lama akan ditimpa. Lanjutkan?", "Lanjut", "Batal"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                SetupProject();
                ImportAssets();
                BuildScene(false);
                BuildScene(true);
                EditorSceneManager.OpenScene(ScenePath(DayScene));
                EditorUtility.DisplayDialog("P11 selesai",
                    "Scene Day dan Night sudah dibuat di " + SceneDir + ".\n\nLangkah berikutnya:\n" +
                    "- Tekan Play untuk mencoba (WASD + mouse, E interaksi).\n" +
                    "- Untuk percobaan baked/mixed lighting: buka masing-masing scene lalu P11 > 4. Bake Lighting.",
                    "OK");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog("P11 gagal", e.Message, "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("P11/1. Setup Project URP", false, 20)]
        public static void SetupProjectMenu() { Guard(SetupProject); }

        [MenuItem("P11/2. Import Aset (Tekstur, Material, Prefab)", false, 21)]
        public static void ImportAssetsMenu() { Guard(ImportAssets); }

        [MenuItem("P11/3a. Build Scene Day", false, 22)]
        public static void BuildDayMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Guard(() => BuildScene(false));
        }

        [MenuItem("P11/3b. Build Scene Night", false, 23)]
        public static void BuildNightMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Guard(() => BuildScene(true));
        }

        [MenuItem("P11/4. Bake Lighting Scene Aktif", false, 40)]
        public static void BakeMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (Lightmapping.BakeAsync())
                Debug.Log("[P11] Bake dimulai. Progres terlihat di pojok kanan bawah Editor / jendela Lighting.");
            else
                Debug.LogWarning("[P11] Bake gagal dimulai. Buka Window > Rendering > Lighting.");
        }

        [MenuItem("P11/Cek Kesiapan Project", false, 60)]
        public static void ValidateMenu() { Guard(() => Validate(true)); }

        [MenuItem("P11/Reset Material & Profile ke Nilai Awal", false, 61)]
        public static void ResetMenu()
        {
            if (!EditorUtility.DisplayDialog("Reset", "Semua material P11 dan Volume Profile dikembalikan ke nilai awal builder. " +
                                                      "Nilai eksperimen Inspector akan hilang. Lanjutkan?", "Reset", "Batal"))
                return;
            forceReset = true;
            try { Guard(ImportAssets); }
            finally { forceReset = false; }
        }

        internal static void Guard(Action a)
        {
            try { a(); }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog("P11 gagal", e.Message, "OK");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        internal static void Progress(string info, float t)
        {
            EditorUtility.DisplayProgressBar("P11 Bengkel GameBot", info, t);
        }

        // ================================================================== 1. setup
        internal static UniversalRenderPipelineAsset ActiveUrp()
        {
            var a = (QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            if (a == null)
                throw new Exception("Project ini tidak memakai URP. Buat project baru dengan template 'Universal 3D' (URP).");
            return a;
        }

        public static void SetupProject()
        {
            Progress("Setup URP", 0.05f);
            ActiveUrp();
            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;

            var assets = new HashSet<UniversalRenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset d) assets.Add(d);
            for (int i = 0; i < QualitySettings.names.Length; i++)
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset q) assets.Add(q);

            foreach (var urp in assets)
            {
                var so = new SerializedObject(urp);
                SetBool(so, "m_SupportsHDR", true);
                SetBool(so, "m_MainLightShadowsSupported", true);
                SetInt(so, "m_MainLightShadowmapResolution", 2048);
                SetBool(so, "m_AdditionalLightShadowsSupported", true);
                SetInt(so, "m_AdditionalLightsShadowmapResolution", 4096);   // 6 peta bayangan spot muat tanpa diturunkan
                SetInt(so, "m_SoftShadowQuality", 3);                          // High
                SetBool(so, "m_SoftShadowsSupported", true);
                SetFloat(so, "m_ShadowDistance", 40f);
                SetBool(so, "m_MixedLightingSupported", true);
                so.ApplyModifiedPropertiesWithoutUndo();
                EnsureSsao(urp);
                Debug.Log("[P11] URP asset diatur: " + urp.name);
            }
            AssetDatabase.SaveAssets();
        }

        internal static void SetBool(SerializedObject so, string prop, bool v) { var p = so.FindProperty(prop); if (p != null) p.boolValue = v; }
        internal static void SetInt(SerializedObject so, string prop, int v) { var p = so.FindProperty(prop); if (p != null) p.intValue = v; }
        internal static void SetFloat(SerializedObject so, string prop, float v) { var p = so.FindProperty(prop); if (p != null) p.floatValue = v; }

        internal static IEnumerable<ScriptableRendererData> RendererDatas(UniversalRenderPipelineAsset urp)
        {
            var list = new SerializedObject(urp).FindProperty("m_RendererDataList");
            if (list == null) yield break;
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue is ScriptableRendererData rd) yield return rd;
        }

        internal static bool HasSsao(ScriptableRendererData rd)
        {
            return rd.rendererFeatures.Any(f => f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion");
        }

        /// <summary>Ambient Occlusion di URP adalah Renderer Feature (bukan Volume override).</summary>
        internal static void EnsureSsao(UniversalRenderPipelineAsset urp)
        {
            foreach (var rd in RendererDatas(urp))
            {
                if (HasSsao(rd)) continue;
                try
                {
                    var type = typeof(ScriptableRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
                    var feature = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type);
                    feature.name = "ScreenSpaceAmbientOcclusion";
                    AssetDatabase.AddObjectToAsset(feature, rd);
                    rd.rendererFeatures.Add(feature);
                    var so = new SerializedObject(rd);
                    var map = so.FindProperty("m_RendererFeatureMap");
                    if (map != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long id))
                    {
                        map.arraySize++;
                        map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                    rd.SetDirty();
                    EditorUtility.SetDirty(rd);
                    Debug.Log("[P11] SSAO ditambahkan ke renderer " + rd.name);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[P11] SSAO tidak bisa ditambahkan otomatis ke '" + rd.name + "' (" + e.Message +
                                     "). Tambahkan manual: pilih asset renderer > Add Renderer Feature > Screen Space Ambient Occlusion.");
                }
            }
        }

        // ================================================================== 2. aset
        internal enum TexKind { Color, Data, Normal }

        internal static Texture2D Tex(string relPath, TexKind kind, int maxSize = 1024)
        {
            if (string.IsNullOrEmpty(relPath)) return null;
            string path = Root + "/" + relPath;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null)
            {
                Debug.LogWarning("[P11] Tekstur tidak ditemukan: " + path);
                return null;
            }
            bool changed = false;
            var type = kind == TexKind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            bool srgb = kind == TexKind.Color;
            if (imp.textureType != type) { imp.textureType = type; changed = true; }
            if (kind != TexKind.Normal && imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; changed = true; }
            if (kind == TexKind.Data && imp.alphaSource != TextureImporterAlphaSource.FromInput) { imp.alphaSource = TextureImporterAlphaSource.FromInput; changed = true; }
            if (kind == TexKind.Data && imp.alphaIsTransparency) { imp.alphaIsTransparency = false; changed = true; }
            if (imp.maxTextureSize != maxSize) { imp.maxTextureSize = maxSize; changed = true; }
            if (imp.anisoLevel < 4) { imp.anisoLevel = 4; changed = true; }
            if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; changed = true; }
            if (changed) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        internal class LitSpec
        {
            public Texture2D baseMap, msMap, occMap, normalMap, emissionMap;
            public Color baseColor = Color.white;
            public float metallic = 0f, smoothness = 0.5f, normalScale = 1f, occStrength = 1f, alpha = 1f;
            public Color emission = Color.black;          // HDR (sudah dikali intensitas)
            public bool bakedEmissive;
            public bool transparent;
            public Vector2 tiling = Vector2.one;
        }

        internal static Shader LitShader()
        {
            var s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) throw new Exception("Shader 'Universal Render Pipeline/Lit' tidak ditemukan. Pastikan project memakai URP.");
            return s;
        }

        internal static Material GetOrCreateMat(string name, out bool configure)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            configure = m == null || forceReset;
            if (m == null)
            {
                m = new Material(LitShader()) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            return m;
        }

        internal static Material LitMaterial(string name, LitSpec s)
        {
            var m = GetOrCreateMat(name, out bool configure);
            if (configure) ConfigureLit(m, s);
            else if (s.emissionMap != null || s.emission.maxColorComponent > 0f) EnsureEmissionFlags(m, s.bakedEmissive);
            return m;
        }

        /// <summary>
        /// URP (BaseShaderGUI / MaterialPostprocessor) menyalakan keyword _EMISSION HANYA bila
        /// globalIlluminationFlags memuat AnyEmissive. Flag None membuat emission padam begitu material
        /// divalidasi ulang (mis. project dibuka di Editor) - jadi material lama diperbaiki di sini.
        /// </summary>
        internal static void EnsureEmissionFlags(Material m, bool baked)
        {
            var want = baked ? MaterialGlobalIlluminationFlags.BakedEmissive : MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (m.IsKeywordEnabled("_EMISSION") && (m.globalIlluminationFlags & ~MaterialGlobalIlluminationFlags.EmissiveIsBlack) == want) return;
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = want;
            EditorUtility.SetDirty(m);
        }

        internal static void ConfigureLit(Material m, LitSpec s)
        {
            m.shader = LitShader();
            m.SetFloat("_WorkflowMode", 1f);   // Metallic workflow
            Color bc = s.baseColor;
            bc.a = s.transparent ? s.alpha : 1f;
            m.SetColor("_BaseColor", bc);
            m.SetTexture("_BaseMap", s.baseMap);
            m.SetTextureScale("_BaseMap", s.tiling);

            m.SetFloat("_SmoothnessTextureChannel", 0f);   // smoothness dari alpha map Metallic
            if (s.msMap != null)
            {
                m.SetTexture("_MetallicGlossMap", s.msMap);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_Metallic", 1f);
                m.SetFloat("_Smoothness", s.smoothness);  // menjadi pengali alpha map
            }
            else
            {
                m.SetTexture("_MetallicGlossMap", null);
                m.DisableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_Metallic", s.metallic);
                m.SetFloat("_Smoothness", s.smoothness);
            }

            m.SetTexture("_BumpMap", s.normalMap);
            m.SetFloat("_BumpScale", s.normalScale);
            if (s.normalMap != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");

            m.SetTexture("_OcclusionMap", s.occMap);
            m.SetFloat("_OcclusionStrength", s.occStrength);
            if (s.occMap != null) m.EnableKeyword("_OCCLUSIONMAP"); else m.DisableKeyword("_OCCLUSIONMAP");

            bool emissive = s.emissionMap != null || s.emission.maxColorComponent > 0f;
            m.SetTexture("_EmissionMap", s.emissionMap);
            m.SetColor("_EmissionColor", emissive ? s.emission : Color.black);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                // RealtimeEmissive (bukan None): tanpa flag AnyEmissive URP mematikan _EMISSION saat validasi ulang
                m.globalIlluminationFlags = s.bakedEmissive ? MaterialGlobalIlluminationFlags.BakedEmissive
                                                            : MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            if (s.transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetShaderPassEnabled("DepthOnly", false);
                m.SetShaderPassEnabled("ShadowCaster", false);
            }
            else
            {
                m.SetFloat("_Surface", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
                m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.Zero);
                m.SetFloat("_ZWrite", 1f);
                m.SetOverrideTag("RenderType", "Opaque");
                m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = -1;
                m.SetShaderPassEnabled("DepthOnly", true);
                m.SetShaderPassEnabled("ShadowCaster", true);
            }
            EditorUtility.SetDirty(m);
        }

        internal static Color ToColor(float[] a, float fallback = 1f)
        {
            if (a == null || a.Length < 3) return new Color(fallback, fallback, fallback, 1f);
            return new Color(a[0], a[1], a[2], a.Length > 3 ? a[3] : 1f);
        }

        // intensitas emission maksimum agar Bloom tidak berlebihan
        internal const float MaxModelEmission = 3f;

        internal static LitSpec SpecFromEntry(MatEntry e, string modelName)
        {
            // glTF menyimpan faktor warna dalam ruang linear -> ubah ke gamma untuk Material.SetColor
            Color baseLinear = ToColor(e.baseColor);
            var s = new LitSpec
            {
                baseMap = Tex(e.baseMap, TexKind.Color),
                msMap = Tex(e.msMap, TexKind.Data),
                occMap = Tex(e.occlusionMap, TexKind.Data),
                normalMap = Tex(e.normalMap, TexKind.Normal),
                emissionMap = Tex(e.emissionMap, TexKind.Color),
                baseColor = new Color(baseLinear.r, baseLinear.g, baseLinear.b).gamma,
                metallic = e.metallic,
                smoothness = Mathf.Clamp01(e.smoothness),
                transparent = e.transparent,
                alpha = e.alpha,
            };
            if (s.emissionMap != null || e.emissionIntensity > 0f)
            {
                float k = Mathf.Min(e.emissionIntensity, MaxModelEmission);
                s.emission = ToColor(e.emissionColor, 0f) * k;
                s.emission.a = 1f;
            }
            s.bakedEmissive = false;   // GameBot & bohlam bisa berubah saat runtime
            return s;
        }

        internal static float SurfaceTiling(SurfaceEntry s) { return 1f / Mathf.Max(0.05f, s.textureSizeMeters); }

        internal static Material SurfaceMaterial(string matName, SurfaceEntry s, Color tint, float smoothnessMul = 1f)
        {
            float t = SurfaceTiling(s);
            return LitMaterial(matName, new LitSpec
            {
                baseMap = Tex(s.baseMap, TexKind.Color, 2048),
                msMap = Tex(s.msMap, TexKind.Data, 2048),
                occMap = Tex(s.occlusionMap, TexKind.Data, 2048),
                normalMap = Tex(s.normalMap, TexKind.Normal, 2048),
                baseColor = tint,
                smoothness = smoothnessMul,
                tiling = new Vector2(t, t),
            });
        }

        internal static Material EmissionMaterial(string name, Color ldr, float intensity, bool baked, Color baseColor)
        {
            return LitMaterial(name, new LitSpec
            {
                baseColor = baseColor,
                smoothness = 0.6f,
                emission = ldr * intensity,
                bakedEmissive = baked,
            });
        }

        public static void ImportAssets()
        {
            var man = LoadManifest();
            foreach (var dir in new[] { MatDir, PrefabDir, SceneDir, SettingsDir, MeshDir }) EnsureFolder(dir);

            // ---------- material permukaan (min. 3 karakter berbeda: batu, kayu, logam)
            Progress("Material permukaan", 0.1f);
            SurfaceEntry S(string n) => man.surfaces.First(x => x.name == n);
            SurfaceMaterial("M_Floor_Concrete", S("garage_floor"), Color.white);
            SurfaceMaterial("M_Wall_Brick", S("factory_brick"), Color.white);
            SurfaceMaterial("M_Wood_Workbench", S("wood_table_001"), Color.white);
            SurfaceMaterial("M_Metal_Plate", S("metal_plate"), Color.white);
            SurfaceMaterial("M_Ceiling_Metal", S("metal_plate"), new Color(0.45f, 0.46f, 0.48f), 0.8f);
            SurfaceMaterial("M_Door_Metal", S("metal_plate"), new Color(0.42f, 0.62f, 0.55f));

            // ---------- material tanpa tekstur (untuk eksperimen Metallic / Smoothness)
            LitMaterial("M_Exp_Logam", new LitSpec { baseColor = new Color(0.78f, 0.79f, 0.82f), metallic = 1f, smoothness = 0.8f });
            LitMaterial("M_Pedestal", new LitSpec { baseColor = new Color(0.09f, 0.09f, 0.1f), metallic = 0.8f, smoothness = 0.55f });
            LitMaterial("M_Metal_Dark", new LitSpec { baseColor = new Color(0.18f, 0.18f, 0.2f), metallic = 0.9f, smoothness = 0.45f });
            LitMaterial("M_Plastic_Dark", new LitSpec { baseColor = new Color(0.03f, 0.03f, 0.035f), metallic = 0f, smoothness = 0.55f });
            LitMaterial("M_Window_Glass", new LitSpec
            {
                baseColor = new Color(0.75f, 0.85f, 0.92f), smoothness = 0.95f, transparent = true, alpha = 0.15f,
            });

            // ---------- material emission
            EmissionMaterial("M_Emission_Neon", new Color(0.10f, 0.85f, 1.00f), 4f, true, Color.black);
            EmissionMaterial("M_Emission_Screen", new Color(0.20f, 0.75f, 1.00f), 1.6f, true, Color.black);
            EmissionMaterial("M_Emission_Sign", new Color(0.20f, 1.00f, 0.40f), 2.5f, true, Color.black);
            EmissionMaterial("M_Emission_Accent", new Color(0.10f, 0.85f, 1.00f), 1.5f, true, Color.black);
            EmissionMaterial("M_Indicator", new Color(0.1f, 1f, 0.3f), 2f, false, Color.black);
            SkyMaterials();

            // ---------- model + material dari manifest
            var prefabs = new Dictionary<string, GameObject>();
            int i = 0;
            foreach (var model in man.models)
            {
                Progress("Model " + model.name, 0.3f + 0.5f * i++ / man.models.Length);
                var mats = new Dictionary<string, Material>();
                foreach (var e in model.materials)
                {
                    var spec = SpecFromEntry(e, model.name);
                    mats[e.name] = LitMaterial("M_" + e.name, spec);
                }
                var asset = ImportModel(model, mats);
                if (asset != null) prefabs[model.name] = MakeModelPrefab(model, asset);
            }

            Progress("Prefab meja kerja", 0.9f);
            MakeWorkbenchPrefab();
            VolumeProfiles();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[P11] Import aset selesai: " + prefabs.Count + " model, prefab di " + PrefabDir);
        }

        internal static GameObject ImportModel(ModelEntry e, Dictionary<string, Material> mats)
        {
            string path = Root + "/" + e.fbx;
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null)
            {
                Debug.LogWarning("[P11] Model tidak ditemukan: " + path);
                return null;
            }
            imp.globalScale = 1f;
            imp.useFileScale = true;             // FBX dari Blender: 1 unit = 1 meter
            imp.importCameras = false;
            imp.importLights = false;
            imp.importAnimation = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.importNormals = ModelImporterNormals.Import;
            imp.importTangents = ModelImporterTangents.CalculateMikk;
            imp.generateSecondaryUV = true;      // UV2 untuk lightmap (baked lighting)
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.addCollider = false;
            imp.SaveAndReimport();

            // remap material FBX -> material URP buatan builder (cocokkan berdasarkan nama)
            var embedded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().Select(m => m.name).Distinct().ToList();
            foreach (var src in embedded)
            {
                Material target = null;
                if (mats.TryGetValue(src, out var exact)) target = exact;
                else
                {
                    var key = mats.Keys.Where(k => src.StartsWith(k, StringComparison.Ordinal)).OrderByDescending(k => k.Length).FirstOrDefault();
                    if (key != null) target = mats[key];
                    else if (mats.Count == 1) target = mats.Values.First();
                }
                if (target != null) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), src), target);
                else Debug.LogWarning("[P11] Material '" + src + "' di " + e.fbx + " tidak punya pasangan di manifest.");
            }
            imp.SaveAndReimport();
            if (e.warnings != null) foreach (var w in e.warnings) Debug.LogWarning("[P11] " + e.name + ": " + w);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        internal static string Fmt(float v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }

        internal static GameObject MakeModelPrefab(ModelEntry e, GameObject model)
        {
            var root = new GameObject("P_" + e.name);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.transform.SetParent(root.transform, false);
            AddBoundsCollider(root);
            string size = e.size != null && e.size.Length == 3 ? Fmt(e.size[0]) + " x " + Fmt(e.size[1]) + " x " + Fmt(e.size[2]) + " m" : "-";

            if (e.name == "GameBot")
            {
                root.AddComponent<InfoPoint>().Configure("GameBot Red Edition",
                    "<b>Asal:</b> model buatan Kelompok Murid Bapak (Blender, Praktikum 9-10)\n" +
                    "<b>Ukuran:</b> " + size + " (lebar x tinggi x tebal)\n" +
                    "<b>Geometri:</b> 2.170 vertex, 20 primitive digabung, 82 UV island\n" +
                    "<b>Material:</b> URP Lit, 1 material\n" +
                    " - Base Color (sRGB)\n - Metallic + Smoothness (dikemas dari Roughness, Non-Color)\n" +
                    " - Normal Map (OpenGL)\n - Emission: mata cyan & indikator oranye");
            }
            else if (e.name == "MetalToolChest")
            {
                root.AddComponent<InfoPoint>().Configure("Metal Tool Chest",
                    "<b>Asal:</b> aset eksternal Poly Haven (CC0)\n<b>Pembuat:</b> " + e.author + "\n" +
                    "<b>Ukuran:</b> " + size + "\n" +
                    "<b>Material:</b> peta ARM (AO/Rough/Metal) dikemas ulang menjadi\n" +
                    " - Metallic (R) + Smoothness (A)\n - Occlusion (G)\n - Normal Map OpenGL");
            }
            else if (e.name == "HangingLamp")
            {
                // Spot Light di bawah kap lampu (pivot model = dasar lampu)
                var lgo = new GameObject("SpotLight");
                lgo.transform.SetParent(root.transform, false);
                lgo.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                lgo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Spot;
                l.color = new Color(1f, 0.82f, 0.6f);
                l.intensity = 12f;
                l.range = 9f;
                l.spotAngle = 110f;
                l.innerSpotAngle = 60f;
                l.shadows = LightShadows.Soft;
                l.lightmapBakeType = LightmapBakeType.Mixed;
            }
            SetStaticRecursive(root, e.name != "HangingLamp");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/P_" + e.name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        internal static void MakeWorkbenchPrefab()
        {
            var wood = Mat("M_Wood_Workbench");
            var metal = Mat("M_Metal_Dark");
            var root = new GameObject("P_Workbench");
            const float w = 2.4f, d = 0.9f, top = 0.95f;
            Box("Top_Kayu", root.transform, new Vector3(0, top - 0.03f, 0), new Vector3(w, 0.06f, d), wood, false);
            Box("Rak_Bawah", root.transform, new Vector3(0, 0.25f, 0), new Vector3(w - 0.1f, 0.03f, d - 0.1f), wood, false);
            foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                Box("Kaki", root.transform, new Vector3(sx * (w / 2 - 0.06f), (top - 0.06f) / 2, sz * (d / 2 - 0.06f)),
                    new Vector3(0.06f, top - 0.06f, 0.06f), metal, false);
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, top / 2, 0);
            col.size = new Vector3(w, top, d);
            SetStaticRecursive(root, true);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/P_Workbench.prefab");
            Object.DestroyImmediate(root);
        }

        internal static void SkyMaterials()
        {
            var shader = Shader.Find("Skybox/Procedural");
            if (shader == null) return;
            foreach (var night in new[] { false, true })
            {
                string path = MatDir + "/" + (night ? "M_Sky_Night" : "M_Sky_Day") + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                bool configure = m == null || forceReset;
                if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                if (!configure) continue;
                m.shader = shader;
                m.SetFloat("_SunSize", night ? 0.03f : 0.045f);
                m.SetFloat("_AtmosphereThickness", night ? 0.45f : 1.0f);
                m.SetColor("_SkyTint", night ? new Color(0.25f, 0.3f, 0.5f) : new Color(0.5f, 0.55f, 0.6f));
                m.SetColor("_GroundColor", night ? new Color(0.05f, 0.05f, 0.06f) : new Color(0.37f, 0.35f, 0.34f));
                m.SetFloat("_Exposure", night ? 0.12f : 1.25f);
                EditorUtility.SetDirty(m);
            }
        }

        // ---------- Volume Profile (post-processing)
        internal static VolumeProfile GetOrCreateProfile(string name, out bool configure)
        {
            string path = SettingsDir + "/" + name + ".asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            configure = p == null || forceReset;
            if (p != null && forceReset)
            {
                foreach (var c in p.components.ToList()) { p.Remove(c.GetType()); Object.DestroyImmediate(c, true); }
            }
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(p, path);
            }
            return p;
        }

        internal static T AddOverride<T>(VolumeProfile p) where T : VolumeComponent
        {
            if (p.TryGet(out T existing)) return existing;
            var c = p.Add<T>(true);
            c.name = typeof(T).Name;
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, p);
            return c;
        }

        internal static void VolumeProfiles()
        {
            foreach (var night in new[] { false, true })
            {
                var p = GetOrCreateProfile(night ? "PP_Night" : "PP_Day", out bool cfg);
                if (!cfg) continue;
                var tone = AddOverride<Tonemapping>(p);
                tone.mode.Override(TonemappingMode.ACES);

                var ca = AddOverride<ColorAdjustments>(p);
                ca.postExposure.Override(night ? 0.4f : 0.0f);
                ca.contrast.Override(night ? 15f : 10f);
                ca.saturation.Override(night ? -5f : 8f);
                ca.colorFilter.Override(night ? new Color(0.92f, 0.96f, 1.0f) : new Color(1.0f, 0.98f, 0.95f));

                var bloom = AddOverride<Bloom>(p);
                bloom.threshold.Override(1.0f);
                bloom.intensity.Override(night ? 0.8f : 0.35f);
                bloom.scatter.Override(0.65f);

                var vig = AddOverride<Vignette>(p);
                vig.intensity.Override(night ? 0.3f : 0.18f);
                vig.smoothness.Override(0.4f);
                EditorUtility.SetDirty(p);
            }

            var dof = GetOrCreateProfile("PP_DOF_Shot", out bool dcfg);
            if (dcfg)
            {
                var d = AddOverride<DepthOfField>(dof);
                d.mode.Override(DepthOfFieldMode.Bokeh);
                d.focusDistance.Override(2.06f);   // = jarak kamera Shot 2 ke wajah GameBot
                d.focalLength.Override(85f);
                d.aperture.Override(2.8f);
                EditorUtility.SetDirty(dof);
            }
        }

        // ================================================================== 3. scene
        internal static string ScenePath(string name) { return SceneDir + "/" + name + ".unity"; }

        internal static Material Mat(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + name + ".mat");
            if (m == null) throw new Exception("Material " + name + " belum ada. Jalankan P11 > 2. Import Aset dulu.");
            return m;
        }

        internal static GameObject Prefab(string name)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + name + ".prefab");
            if (p == null) throw new Exception("Prefab " + name + " belum ada. Jalankan P11 > 2. Import Aset dulu.");
            return p;
        }

        internal static GameObject Place(string prefab, Transform parent, Vector3 pos, float yaw, string name = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(prefab), parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (name != null) go.name = name;
            return go;
        }

        internal static Transform Group(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go.transform;
        }

        public static void BuildScene(bool night)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Floor_Concrete.mat") == null) ImportAssets();
            string sceneName = night ? NightScene : DayScene;
            Progress("Membangun scene " + sceneName, 0.2f);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var env = Group("Environment");
            var props = Group("Props");
            var lighting = Group("Lighting");
            var camsRoot = Group("Cameras");
            var post = Group("PostProcessing");
            var systems = Group("Systems");

            BuildRoom(env);
            var refs = BuildProps(props, night);
            var lamps = BuildLights(lighting, night, refs);

            // ---------- player
            var player = new GameObject("Player");
            player.transform.position = SpawnPos;
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.35f; cc.slopeLimit = 45f; cc.skinWidth = 0.04f;
            var camGo = new GameObject("PlayerCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.65f, 0);
            var playerCam = SetupCamera(camGo.AddComponent<Camera>(), 70f);
            camGo.AddComponent<AudioListener>();
            var fpc = player.AddComponent<FirstPersonController>();
            fpc.Configure(camGo.transform);
            var interactor = player.AddComponent<PlayerInteractor>();
            interactor.Configure(playerCam);

            // ---------- post-processing
            var global = new GameObject("Global Volume");
            global.transform.SetParent(post, false);
            var gv = global.AddComponent<Volume>();
            gv.isGlobal = true;
            gv.priority = 0;
            gv.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SettingsDir + "/" + (night ? "PP_Night" : "PP_Day") + ".asset");
            var dofGo = new GameObject("Volume_DOF_Shot2");
            dofGo.transform.SetParent(post, false);
            var dv = dofGo.AddComponent<Volume>();
            dv.isGlobal = true;
            dv.priority = 10;
            dv.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SettingsDir + "/PP_DOF_Shot.asset");
            dofGo.SetActive(false);

            // ---------- kamera showcase
            Vector3 face = GameBotPos + new Vector3(0f, 1.8f, -0.4f);
            var shots = new List<CameraShotDirector.Shot>
            {
                Shot(camsRoot, "Shot 1 - Overview Bengkel", new Vector3(6.3f, 3.6f, -4.5f), new Vector3(-0.5f, 1.0f, 1.5f), 60f, null),
                Shot(camsRoot, "Shot 2 - GameBot Close-up (DOF)", new Vector3(0.9f, 1.9f, -0.25f), face, 32f, dofGo),
                Shot(camsRoot, "Shot 3 - Meja Kerja & Tool Chest", new Vector3(-1.8f, 1.7f, 2.3f), new Vector3(-4.4f, 1.1f, 4.3f), 50f, null),
                Shot(camsRoot, "Shot 4 - Pintu Gudang", new Vector3(-2.0f, 1.7f, -2.6f), new Vector3(-7f, 1.2f, 0f), 55f, null),
            };
            Debug.Log("[P11] Jarak fokus DOF shot 2 (kamera -> wajah GameBot): " +
                      Vector3.Distance(shots[1].camera.transform.position, face).ToString("0.00", CultureInfo.InvariantCulture) + " m");

            // ---------- sistem
            var hud = systems.gameObject.AddComponent<P11HUD>();
            hud.Configure(player.transform);
            var director = systems.gameObject.AddComponent<CameraShotDirector>();
            director.Configure(playerCam, fpc, interactor, shots.ToArray());
            var controls = systems.gameObject.AddComponent<SceneControls>();
            var allCams = new List<Camera> { playerCam };
            allCams.AddRange(shots.Select(s => s.camera));
            controls.Configure(night ? "Night (malam)" : "Day (siang)", night ? DayScene : NightScene, allCams.ToArray(), director);

            ApplyEnvironmentLighting(night, lamps.sun);
            ApplyLightingSettings(night);

            Progress("Menyimpan scene", 0.9f);
            EditorSceneManager.SaveScene(scene, ScenePath(sceneName));
            AddScenesToBuild();
            AssetDatabase.SaveAssets();
            Debug.Log("[P11] Scene dibuat: " + ScenePath(sceneName));
        }

        internal static Camera SetupCamera(Camera cam, float fov)
        {
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 300f;
            cam.allowHDR = true;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.renderShadows = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            return cam;
        }

        internal static CameraShotDirector.Shot Shot(Transform parent, string label, Vector3 pos, Vector3 target, float fov, GameObject extra)
        {
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(target - pos, Vector3.up);
            var cam = SetupCamera(go.AddComponent<Camera>(), fov);
            cam.enabled = false;
            return new CameraShotDirector.Shot { label = label, camera = cam, enableWhileActive = extra };
        }

        // ---------- ruangan
        /// <param name="eastDoor">Final Project: pintu keluar ke taman di dinding timur (di antara dua jendela).
        /// Tanah luar beton lama tidak dibuat karena diganti taman.</param>
        internal static void BuildRoom(Transform env, bool eastDoor = false)
        {
            var floor = Mat("M_Floor_Concrete");
            var brick = Mat("M_Wall_Brick");
            var ceil = Mat("M_Ceiling_Metal");
            var glass = Mat("M_Window_Glass");
            var frame = Mat("M_Metal_Dark");

            var floors = Group("Lantai", env);
            Box("Lantai_Aula", floors, new Vector3(0, -0.1f, 0), new Vector3(2 * HallX + 2 * T, 0.2f, 2 * HallZ + 2 * T), floor);
            Box("Lantai_Gudang", floors, new Vector3((StoreX + -HallX) / 2 - T / 2, -0.1f, 0), new Vector3(-HallX - StoreX + T, 0.2f, 2 * StoreZ + 2 * T), floor);
            if (!eastDoor) Box("Tanah_Luar", floors, new Vector3(HallX + 13f, -0.15f, 0), new Vector3(26f, 0.1f, 40f), floor);

            var ceilings = Group("Atap", env);
            Box("Atap_Aula", ceilings, new Vector3(0, H + 0.1f, 0), new Vector3(2 * HallX + 2 * T, 0.2f, 2 * HallZ + 2 * T), ceil);
            Box("Atap_Gudang", ceilings, new Vector3((StoreX + -HallX) / 2 - T / 2, H + 0.1f, 0), new Vector3(-HallX - StoreX + T, 0.2f, 2 * StoreZ + 2 * T), ceil);

            var walls = Group("Dinding", env);
            float lenX = 2 * HallX + 2 * T;
            Box("Dinding_Utara", walls, new Vector3(0, H / 2, HallZ + T / 2), new Vector3(lenX, H, T), brick);
            Box("Dinding_Selatan", walls, new Vector3(0, H / 2, -HallZ - T / 2), new Vector3(lenX, H, T), brick);
            // dinding timur dengan 2 jendela (cahaya matahari / bulan masuk dari sini)
            var windows = new[] { new Opening(-2.5f, 2.0f, 1.0f, 3.2f), new Opening(2.5f, 2.0f, 1.0f, 3.2f) };
            var eastOpenings = eastDoor ? windows.Concat(new[] { new Opening(0f, DoorW, 0f, DoorH) }).ToArray() : windows;
            WallAlongZ("Dinding_Timur", walls, HallX + T / 2, -HallZ, HallZ, eastOpenings, brick);
            // dinding barat dengan pintu ke gudang
            WallAlongZ("Dinding_Barat", walls, -HallX - T / 2, -HallZ, HallZ, new[] { new Opening(0f, DoorW, 0f, DoorH) }, brick);
            // gudang
            float sLen = -HallX - StoreX + T;
            float sCx = (StoreX + -HallX) / 2 - T / 2;
            Box("Gudang_Utara", walls, new Vector3(sCx, H / 2, StoreZ + T / 2), new Vector3(sLen, H, T), brick);
            Box("Gudang_Selatan", walls, new Vector3(sCx, H / 2, -StoreZ - T / 2), new Vector3(sLen, H, T), brick);
            Box("Gudang_Barat", walls, new Vector3(StoreX - T / 2, H / 2, 0), new Vector3(T, H, 2 * StoreZ + 2 * T), brick);

            var win = Group("Jendela", env);
            foreach (var o in windows)
            {
                float x = HallX + T / 2, yc = (o.y0 + o.y1) / 2, hgt = o.y1 - o.y0;
                var g = Box("Kaca", win, new Vector3(x, yc, o.center), new Vector3(0.03f, hgt, o.width), glass, true, false);
                g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                Box("Kusen_Atas", win, new Vector3(x - T / 2 - 0.02f, o.y1 - 0.03f, o.center), new Vector3(0.06f, 0.06f, o.width), frame, false);
                Box("Kusen_Bawah", win, new Vector3(x - T / 2 - 0.02f, o.y0 + 0.03f, o.center), new Vector3(0.12f, 0.06f, o.width), frame, false);
                Box("Kusen_Tengah", win, new Vector3(x - T / 2 - 0.02f, yc, o.center), new Vector3(0.05f, hgt, 0.05f), frame, false);
            }

            // pintu gudang: pivot di ENGSEL (tepi pintu), bukan di tengah pintu
            var hinge = new GameObject("Pintu_Gudang (engsel)");
            hinge.transform.SetParent(env, false);
            hinge.transform.position = new Vector3(-HallX - T / 2, 0f, -DoorW / 2);
            Box("Daun_Pintu", hinge.transform, new Vector3(0, DoorH / 2, DoorW / 2), new Vector3(0.06f, DoorH - 0.02f, DoorW - 0.04f), Mat("M_Door_Metal"), true, false);
            var handle = Box("Gagang", hinge.transform, new Vector3(0.06f, 1.0f, DoorW - 0.15f), new Vector3(0.04f, 0.04f, 0.14f), Mat("M_Exp_Logam"), false, false);
            handle.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            hinge.AddComponent<DoorInteract>().Configure("gudang", hinge.transform, -100f);
        }

        internal struct Opening
        {
            public float center, width, y0, y1;
            public Opening(float c, float w, float a, float b) { center = c; width = w; y0 = a; y1 = b; }
        }

        /// <summary>Dinding sejajar sumbu Z dengan lubang (jendela/pintu).</summary>
        internal static void WallAlongZ(string name, Transform parent, float x, float zMin, float zMax, Opening[] openings, Material mat)
        {
            var g = Group(name, parent);
            float cursor = zMin - T;
            int n = 0;
            foreach (var o in openings.OrderBy(o => o.center))
            {
                float a = o.center - o.width / 2, b = o.center + o.width / 2;
                if (a - cursor > 0.001f)
                    Box("Seg" + n++, g, new Vector3(x, H / 2, (cursor + a) / 2), new Vector3(T, H, a - cursor), mat);
                if (o.y0 > 0.001f)
                    Box("Bawah" + n++, g, new Vector3(x, o.y0 / 2, o.center), new Vector3(T, o.y0, o.width), mat);
                if (H - o.y1 > 0.001f)
                    Box("Atas" + n++, g, new Vector3(x, (o.y1 + H) / 2, o.center), new Vector3(T, H - o.y1, o.width), mat);
                cursor = b;
            }
            float end = zMax + T;
            if (end - cursor > 0.001f)
                Box("Seg" + n, g, new Vector3(x, H / 2, (cursor + end) / 2), new Vector3(T, H, end - cursor), mat);
        }

        // ---------- properti
        internal class PropRefs
        {
            public Renderer[] neonTubes;
            public Transform neonSign;
            public Vector3 monitorPos;
            public Transform switchRoot, switchLever;
            public Renderer switchIndicator;
        }

        internal static PropRefs BuildProps(Transform props, bool night)
        {
            var r = new PropRefs();

            // --- area GameBot (fokus utama)
            var hero = Group("Area_GameBot", props);
            var ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ped.name = "Pedestal";
            ped.transform.SetParent(hero, false);
            ped.transform.position = new Vector3(GameBotPos.x, 0.075f, GameBotPos.z);
            ped.transform.localScale = new Vector3(2.2f, 0.075f, 2.2f);
            Object.DestroyImmediate(ped.GetComponent<Collider>());
            ped.AddComponent<MeshCollider>().convex = true;
            ped.GetComponent<MeshRenderer>().sharedMaterial = Mat("M_Pedestal");
            SetStaticRecursive(ped, true);
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Pedestal_LED";
            ring.transform.SetParent(hero, false);
            ring.transform.position = new Vector3(GameBotPos.x, 0.005f, GameBotPos.z);
            ring.transform.localScale = new Vector3(2.32f, 0.005f, 2.32f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.GetComponent<MeshRenderer>().sharedMaterial = Mat("M_Emission_Accent");
            SetStaticRecursive(ring, true);
            // GameBot menghadap +Z di Unity -> diputar 180 agar menghadap player di spawn
            Place("P_GameBot", hero, GameBotPos, 180f, "GameBot");

            // --- meja kerja (prefab dipakai 2x)
            var bench = Group("Area_MejaKerja", props);
            Place("P_Workbench", bench, new Vector3(-4f, 0, HallZ - 0.7f), 0f, "MejaKerja_A");
            Place("P_Workbench", bench, new Vector3(3.8f, 0, HallZ - 0.7f), 0f, "MejaKerja_B");
            Place("P_MetalToolChest", bench, new Vector3(-4.6f, 0.95f, HallZ - 0.7f), 180f, "MetalToolChest");
            Place("P_MetalStool", bench, new Vector3(-3.4f, 0, HallZ - 1.6f), 25f, "KursiLogam_A");
            Place("P_MetalStool", bench, new Vector3(3.2f, 0, HallZ - 1.6f), -15f, "KursiLogam_B");

            // monitor diagnostik (emission layar)
            var mon = Group("Monitor_Diagnostik", bench);
            mon.position = new Vector3(3.8f, 0.95f, HallZ - 0.55f);
            Box("Kaki", mon, new Vector3(0, 0.15f, 0.05f), new Vector3(0.08f, 0.3f, 0.08f), Mat("M_Metal_Dark"), false);
            Box("Bodi", mon, new Vector3(0, 0.55f, 0), new Vector3(0.95f, 0.58f, 0.05f), Mat("M_Plastic_Dark"), true);
            Box("Layar", mon, new Vector3(0, 0.55f, -0.03f), new Vector3(0.88f, 0.5f, 0.01f), Mat("M_Emission_Screen"), false);
            Text("Teks_Layar", mon, new Vector3(0, 0.55f, -0.04f), Quaternion.identity, "GAMEBOT DIAG\nSTATUS: OK", 0.012f, new Color(0.45f, 1f, 0.95f), new Vector2(0.74f, 0.36f), 1.8f);
            mon.gameObject.AddComponent<InfoPoint>().Configure("Terminal Diagnostik",
                "<b>Fungsi:</b> sumber cahaya lokal berwarna biru di meja kerja.\n" +
                "<b>Material layar:</b> M_Emission_Screen (Emission HDR 1.6, Baked Emissive)\n" +
                "<b>Lampu pendukung:</b> Point Light biru kecil (range 2.5 m),\n" +
                "karena emission saja tidak menerangi objek di sekitarnya secara real-time.");
            r.monitorPos = mon.position + new Vector3(0, 0.55f, -0.35f);

            // --- papan neon "GAMEBOT LAB"
            var sign = Group("Papan_Neon", props);
            sign.position = new Vector3(0f, 3.3f, HallZ - 0.06f);
            Box("Papan", sign, Vector3.zero, new Vector3(3.4f, 0.8f, 0.06f), Mat("M_Plastic_Dark"), true);
            var neon = Mat("M_Emission_Neon");
            var tubes = new List<Renderer>
            {
                Box("Neon_Atas", sign, new Vector3(0, 0.36f, -0.05f), new Vector3(3.3f, 0.035f, 0.035f), neon, false).GetComponent<Renderer>(),
                Box("Neon_Bawah", sign, new Vector3(0, -0.36f, -0.05f), new Vector3(3.3f, 0.035f, 0.035f), neon, false).GetComponent<Renderer>(),
                Box("Neon_Kiri", sign, new Vector3(-1.63f, 0, -0.05f), new Vector3(0.035f, 0.72f, 0.035f), neon, false).GetComponent<Renderer>(),
                Box("Neon_Kanan", sign, new Vector3(1.63f, 0, -0.05f), new Vector3(0.035f, 0.72f, 0.035f), neon, false).GetComponent<Renderer>(),
            };
            Text("Teks", sign, new Vector3(0, 0, -0.04f), Quaternion.identity, "GAMEBOT  LAB", 0.035f, new Color(0.85f, 0.97f, 1f), new Vector2(2.9f, 0.5f), 1.3f);
            r.neonTubes = tubes.ToArray();
            r.neonSign = sign;

            // --- display sampel material (kayu, batu, logam)
            var disp = Group("Display_Sampel_Material", props);
            disp.position = new Vector3(HallX - 0.55f, 0, 0f);
            Box("Alas", disp, new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.9f, 2.4f), Mat("M_Metal_Dark"), true);
            Sphere("Sampel_Kayu", disp, new Vector3(0, 1.12f, -0.75f), 0.4f, Mat("M_Wood_Workbench"));
            Sphere("Sampel_Batu", disp, new Vector3(0, 1.12f, 0f), 0.4f, Mat("M_Floor_Concrete"));
            Sphere("Sampel_Logam", disp, new Vector3(0, 1.12f, 0.75f), 0.4f, Mat("M_Exp_Logam"));
            disp.gameObject.AddComponent<InfoPoint>().Configure("Sampel Material URP",
                "<b>Kayu</b> (M_Wood_Workbench): Metallic 0, smoothness dari map (rata-rata ~0.75)\n" +
                "<b>Batu/beton</b> (M_Floor_Concrete): Metallic 0, kasar (smoothness ~0.36)\n" +
                "<b>Logam</b> (M_Exp_Logam): Metallic 1, Smoothness 0.8 - tanpa tekstur,\n" +
                "dipakai untuk eksperimen Metallic & Smoothness di Inspector.\n" +
                "Tiling tekstur = 1 / ukuran nyata tekstur (meter).");

            // --- prop pendukung (prefab dipakai berulang)
            var misc = Group("Prop_Pendukung", props);
            Place("P_Barrel", misc, new Vector3(6.2f, 0, -4.2f), 0f, "Drum_1");
            Place("P_Barrel", misc, new Vector3(5.4f, 0, -4.3f), 40f, "Drum_2");
            Place("P_Barrel", misc, new Vector3(6.25f, 0, -3.4f), 75f, "Drum_3");
            Place("P_WoodenCrate", misc, new Vector3(-6.0f, 0, -4.4f), 10f, "Peti_1");
            Place("P_WoodenCrate", misc, new Vector3(-5.0f, 0, -4.4f), -4f, "Peti_2");
            Place("P_WoodenCrate", misc, new Vector3(-5.5f, 0.35f, -4.4f), 3f, "Peti_3");

            var store = Group("Isi_Gudang", props);
            Place("P_WoodenCrate", store, new Vector3(-11.2f, 0, 2.4f), 90f, "Peti_G1");
            Place("P_WoodenCrate", store, new Vector3(-11.2f, 0.35f, 2.4f), 85f, "Peti_G2");
            Place("P_WoodenCrate", store, new Vector3(-10.3f, 0, 2.5f), 0f, "Peti_G3");
            Place("P_WoodenCrate", store, new Vector3(-11.2f, 0, -2.3f), 90f, "Peti_G4");
            Place("P_WoodenCrate", store, new Vector3(-10.3f, 0, -2.5f), 5f, "Peti_G5");
            Place("P_Barrel", store, new Vector3(-8.0f, 0, 2.5f), 0f, "Drum_G1");
            Place("P_Barrel", store, new Vector3(-8.1f, 0, -2.4f), 30f, "Drum_G2");

            // tanda "GUDANG" (emission hijau) di atas pintu, sisi aula
            var gsign = Group("Tanda_Gudang", props);
            gsign.position = new Vector3(-HallX + 0.03f, DoorH + 0.35f, 0f);
            gsign.rotation = Quaternion.Euler(0f, -90f, 0f);
            Box("Panel", gsign, Vector3.zero, new Vector3(0.7f, 0.22f, 0.03f), Mat("M_Emission_Sign"), false);
            Text("Teks", gsign, new Vector3(0, 0, -0.02f), Quaternion.identity, "GUDANG", 0.02f, Color.black, new Vector2(0.58f, 0.15f));

            // --- saklar lampu di dinding barat, dekat pintu
            var sw = Group("Saklar_Lampu", props);
            sw.position = new Vector3(-HallX + 0.02f, 1.3f, -1.4f);
            sw.rotation = Quaternion.Euler(0f, 90f, 0f);     // menghadap +X (ke dalam aula)
            Box("Pelat", sw, Vector3.zero, new Vector3(0.14f, 0.22f, 0.02f), Mat("M_Plastic_Dark"), false);
            var lever = Group("Tuas", sw);
            lever.localPosition = new Vector3(0, 0, 0.015f);
            Box("Tuas_Mesh", lever, new Vector3(0, 0.03f, 0), new Vector3(0.03f, 0.07f, 0.03f), Mat("M_Exp_Logam"), false, false);
            var ind = Box("Indikator", sw, new Vector3(0, 0.085f, 0.012f), new Vector3(0.025f, 0.025f, 0.01f), Mat("M_Indicator"), false, false);
            var swCol = sw.gameObject.AddComponent<BoxCollider>();
            swCol.size = new Vector3(0.3f, 0.4f, 0.15f);
            r.switchRoot = sw;
            r.switchLever = lever;
            r.switchIndicator = ind.GetComponent<Renderer>();
            return r;
        }

        // ---------- lampu
        internal class LampRefs { public Light sun; }

        internal static LampRefs BuildLights(Transform lighting, bool night, PropRefs props)
        {
            var refs = new LampRefs();

            // main light: matahari (Day) / bulan (Night), masuk lewat jendela timur
            var sunGo = new GameObject(night ? "Moon Light (Directional)" : "Sun Light (Directional)");
            sunGo.transform.SetParent(lighting, false);
            sunGo.transform.rotation = night ? Quaternion.Euler(28f, -100f, 0f) : Quaternion.Euler(32f, -115f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = night ? new Color(0.55f, 0.67f, 1.0f) : new Color(1.0f, 0.95f, 0.87f);
            sun.intensity = night ? 0.35f : 2.2f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = night ? 0.8f : 0.95f;
            sun.lightmapBakeType = LightmapBakeType.Mixed;
            refs.sun = sun;

            // lampu gantung (prefab dipakai 3x) - pencahayaan lokal, dikendalikan saklar
            var lampRoot = Group("Lampu_Gantung", lighting);
            float lampY = H - 1.355f;
            var lampPositions = new[] { new Vector3(-3.6f, lampY, 0.5f), new Vector3(0f, lampY, GameBotPos.z - 0.6f), new Vector3(3.6f, lampY, 0.5f) };
            var lampLights = new List<Light>();
            var lampRenderers = new List<Renderer>();
            for (int i = 0; i < lampPositions.Length; i++)
            {
                var lamp = Place("P_HangingLamp", lampRoot, lampPositions[i], 0f, "LampuGantung_" + (i + 1));
                lampLights.AddRange(lamp.GetComponentsInChildren<Light>(true));
                lampRenderers.AddRange(lamp.GetComponentsInChildren<Renderer>(true));
            }
            bool lampsOn = night;   // Day: lampu mati (cahaya dari jendela), Night: lampu menyala
            foreach (var l in lampLights) l.enabled = lampsOn;
            props.switchRoot.gameObject.AddComponent<LightSwitch>().Configure("Lampu bengkel", lampLights.ToArray(),
                lampRenderers.ToArray(), lampsOn, props.switchLever, props.switchIndicator);

            // neon: emission + point light (warna berubah saat interaksi -> Realtime)
            var neonLight = PointLight(lighting, "Neon_PointLight", props.neonSign.position + new Vector3(0, 0, -0.5f),
                new Color(0.1f, 0.85f, 1f), night ? 2.5f : 1.2f, 4f, LightmapBakeType.Realtime, LightShadows.None);
            props.neonSign.gameObject.AddComponent<NeonColorChanger>().Configure("Papan neon", props.neonTubes, neonLight, 4f);

            // cahaya layar monitor
            PointLight(lighting, "Monitor_PointLight", props.monitorPos, new Color(0.3f, 0.7f, 1f), 1.2f, 2.5f,
                LightmapBakeType.Mixed, LightShadows.Soft);

            // gudang: Area Light (HANYA baked) - tidak terlihat sebelum lighting di-bake
            var areaGo = new GameObject("Gudang_AreaLight (Baked)");
            areaGo.transform.SetParent(lighting, false);
            areaGo.transform.position = new Vector3((StoreX + -HallX) / 2, H - 0.05f, 0f);
            areaGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var area = areaGo.AddComponent<Light>();
#if UNITY_2023_1_OR_NEWER
            area.type = LightType.Rectangle;
#else
            area.type = LightType.Area;
#endif
            area.areaSize = new Vector2(1.4f, 0.6f);
            area.color = new Color(1f, 0.88f, 0.72f);
            area.intensity = night ? 6f : 4f;
            area.lightmapBakeType = LightmapBakeType.Baked;

            // probe: reflection (pantulan logam) + light probe (objek dinamis seperti pintu)
            var probes = Group("Probes", lighting);
            ReflectionProbeAt(probes, "ReflectionProbe_Aula", new Vector3(0, H / 2, 0), new Vector3(2 * HallX, H, 2 * HallZ));
            ReflectionProbeAt(probes, "ReflectionProbe_Gudang", new Vector3((StoreX + -HallX) / 2, H / 2, 0), new Vector3(-HallX - StoreX, H, 2 * StoreZ));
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

        internal static Light PointLight(Transform parent, string name, Vector3 pos, Color c, float intensity, float range, LightmapBakeType mode, LightShadows shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows;
            l.lightmapBakeType = mode;
            return l;
        }

        internal static void ReflectionProbeAt(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var p = go.AddComponent<ReflectionProbe>();
            p.mode = ReflectionProbeMode.Baked;
            p.size = size;
            p.boxProjection = true;
            p.resolution = 256;
        }

        internal static void ApplyEnvironmentLighting(bool night, Light sun)
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + (night ? "M_Sky_Night" : "M_Sky_Day") + ".mat");
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            if (night)
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.07f, 0.09f, 0.16f);
                RenderSettings.ambientEquatorColor = new Color(0.035f, 0.04f, 0.06f);
                RenderSettings.ambientGroundColor = new Color(0.012f, 0.012f, 0.015f);
                RenderSettings.reflectionIntensity = 0.45f;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.03f, 0.04f, 0.07f);
                RenderSettings.fogDensity = 0.015f;
            }
            else
            {
                RenderSettings.ambientMode = AmbientMode.Skybox;
                RenderSettings.ambientIntensity = 1.0f;
                RenderSettings.reflectionIntensity = 1.0f;
                RenderSettings.fog = false;
            }
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        }

        internal static void ApplyLightingSettings(bool night)
        {
            string path = SettingsDir + "/LS_" + (night ? "Night" : "Day") + ".lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (ls == null)
            {
                ls = new LightingSettings { name = "LS_" + (night ? "Night" : "Day") };
                ls.bakedGI = true;
                ls.realtimeGI = false;
                ls.mixedBakeMode = MixedLightingMode.Shadowmask;
                ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
                ls.lightmapResolution = 16f;
                ls.lightmapMaxSize = 1024;
                ls.ao = true;
                ls.aoMaxDistance = 1f;
                AssetDatabase.CreateAsset(ls, path);
            }
            Lightmapping.lightingSettings = ls;
        }

        // ================================================================== geometri
        internal static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat, bool collider = true, bool isStatic = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<BoxCollider>().size = size;
            if (isStatic) SetStaticRecursive(go, true);
            return go;
        }

        internal static void Sphere(string name, Transform parent, Vector3 localPos, float diameter, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * diameter;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            SetStaticRecursive(go, true);
        }

        /// <summary>Material teks ber-depth-test (shader P11/Text3D), dibuat sekali di folder material.</summary>
        static Material TextMaterial()
        {
            string path = MatDir + "/M_Text3D.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            var shader = Shader.Find("P11/Text3D");
            if (shader == null) { Debug.LogWarning("[P11] Shader P11/Text3D tidak ditemukan, teks memakai shader bawaan."); return null; }
            m = new Material(shader) { name = "M_Text3D" };
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <param name="fitBox">Ukuran maksimum teks (meter, lebar x tinggi). Teks diskalakan agar pas. Kosong = ukuran tetap.</param>
        internal static void Text(string name, Transform parent, Vector3 localPos, Quaternion rot, string text, float charSize, Color color,
                                  Vector2 fitBox = default, float intensity = 1f)
        {
            var go = TextCore(name, parent, localPos, rot, text, charSize, color);
            go.AddComponent<TextMeshFit>().Configure(fitBox, TextMaterial(), intensity);
        }

        static GameObject TextCore(string name, Transform parent, Vector3 localPos, Quaternion rot, string text, float charSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            var tm = go.AddComponent<TextMesh>();
            Font font = null;
            try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { /* versi lama */ }
            if (font == null) { try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
            tm.text = text;
            tm.font = font;
            tm.fontSize = 120;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            if (font != null) go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        /// <summary>
        /// Box dengan UV dalam METER: 1 unit UV = 1 meter. Dengan tiling material = 1/ukuran
        /// tekstur nyata, pola tekstur selalu berukuran sama di dinding sepanjang apa pun.
        /// UV2 (lightmap) dibuat otomatis.
        /// </summary>
        internal static Mesh BoxMesh(Vector3 size)
        {
            string key = "Box_" + string.Join("x", new[] { size.x, size.y, size.z }
                .Select(v => v.ToString("0.###", CultureInfo.InvariantCulture).Replace('.', '_')));
            string path = MeshDir + "/" + key + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;

            mesh = new Mesh { name = key };
            var v = new List<Vector3>();
            var nrm = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            Vector3 h = size * 0.5f;
            var faces = new[]
            {
                (n: Vector3.right, up: Vector3.up), (n: Vector3.left, up: Vector3.up),
                (n: Vector3.forward, up: Vector3.up), (n: Vector3.back, up: Vector3.up),
                (n: Vector3.up, up: Vector3.forward), (n: Vector3.down, up: Vector3.forward),
            };
            foreach (var f in faces)
            {
                Vector3 right = Vector3.Cross(f.up, -f.n);   // kanan menurut pengamat di luar sisi
                float hw = Mathf.Abs(Vector3.Dot(h, right));
                float hh = Mathf.Abs(Vector3.Dot(h, f.up));
                Vector3 c = Vector3.Scale(f.n, h);
                int b = v.Count;
                var corners = new[]
                {
                    c - right * hw - f.up * hh, c - right * hw + f.up * hh,
                    c + right * hw + f.up * hh, c + right * hw - f.up * hh,
                };
                foreach (var p in corners)
                {
                    v.Add(p);
                    nrm.Add(f.n);
                    uv.Add(new Vector2(Vector3.Dot(p + h, right), Vector3.Dot(p + h, f.up)));
                }
                tri.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });   // searah jarum jam = sisi depan
            }
            mesh.SetVertices(v);
            mesh.SetNormals(nrm);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            Unwrapping.GenerateSecondaryUVSet(mesh);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        internal static void AddBoundsCollider(GameObject root)
        {
            var rs = root.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var col = root.AddComponent<BoxCollider>();
            col.center = b.center - root.transform.position;
            col.size = b.size;
        }

        internal static void SetStaticRecursive(GameObject go, bool isStatic)
        {
            var flags = isStatic
                ? StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic |
                  StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic
                : (StaticEditorFlags)0;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        internal static void AddScenesToBuild()
        {
            var list = EditorBuildSettings.scenes.ToList();
            foreach (var n in new[] { DayScene, NightScene })
            {
                string p = ScenePath(n);
                if (!File.Exists(p)) continue;
                if (list.All(s => s.path != p)) list.Add(new EditorBuildSettingsScene(p, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ================================================================== validasi
        internal static bool Validate(bool showDialog)
        {
            var report = new List<string>();
            bool ok = true;
            void Check(bool cond, string good, string bad) { report.Add((cond ? "[OK]   " : "[CEK]  ") + (cond ? good : bad)); ok &= cond; }

            var urp = (QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            Check(urp != null, "URP aktif", "URP belum aktif (pakai template Universal 3D)");
            Check(PlayerSettings.colorSpace == ColorSpace.Linear, "Color space Linear", "Color space bukan Linear");
#if ENABLE_INPUT_SYSTEM
            report.Add("[OK]   Input System Package terdeteksi");
#else
            report.Add("[OK]   Input Manager (lama) dipakai");
#endif
            if (urp != null)
            {
                bool ssao = RendererDatas(urp).Any(HasSsao);
                Check(ssao, "SSAO (Ambient Occlusion) ada di renderer", "SSAO belum ada: jalankan P11 > 1. Setup Project URP");
                Check(urp.supportsHDR, "HDR aktif (perlu untuk Bloom)", "HDR mati di URP asset");
            }
            Check(File.Exists(ManifestPath), "Manifest aset ditemukan", "Manifest tidak ada: folder P11_Bengkel belum lengkap");
            Check(File.Exists(ScenePath(DayScene)), "Scene Day ada", "Scene Day belum dibuat (P11 > 3a)");
            Check(File.Exists(ScenePath(NightScene)), "Scene Night ada", "Scene Night belum dibuat (P11 > 3b)");
            Check(EditorBuildSettings.scenes.Any(s => s.path == ScenePath(DayScene)) &&
                  EditorBuildSettings.scenes.Any(s => s.path == ScenePath(NightScene)),
                "Scene Day & Night terdaftar di Build Settings (tombol N)", "Scene belum terdaftar di Build Settings");
            string text = string.Join("\n", report);
            Debug.Log("[P11] Hasil cek:\n" + text);
            if (showDialog) EditorUtility.DisplayDialog("P11 Cek Kesiapan", text, "OK");
            return ok;
        }
    }
}
