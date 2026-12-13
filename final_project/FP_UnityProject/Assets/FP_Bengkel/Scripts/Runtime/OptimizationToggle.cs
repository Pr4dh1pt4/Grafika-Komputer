using System;
using System.Collections.Generic;
using P11;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FP
{
    /// <summary>Profil grafis yang bisa dipilih dengan tombol O.</summary>
    public enum GraphicsProfile
    {
        /// <summary>Setelan Praktikum 11 (titik awal sebelum optimasi).</summary>
        Sebelum,
        /// <summary>Sesudah optimasi: target 60 FPS di GPU terintegrasi (Intel Iris Xe).</summary>
        Optimized,
        /// <summary>Kualitas tinggi untuk GPU diskrit: MSAA 4x, bayangan 4096, jarak bayangan 50 m.</summary>
        High,
    }

    /// <summary>
    /// Tombol O: berpindah antar profil grafis SEBELUM optimasi (setelan Praktikum 11), SESUDAH optimasi,
    /// dan HIGH, pada perangkat, resolusi, posisi kamera, dan kondisi scene yang sama.
    /// Saat aplikasi dibuka, profil dipilih otomatis dari GPU: GPU terintegrasi (Intel Iris Xe / UHD,
    /// AMD Radeon Graphics APU, VRAM &lt; 2 GB) -> SESUDAH optimasi; GPU diskrit -> HIGH.
    ///
    /// Tindakan optimasi (lihat README bagian Optimasi):
    ///  1. Shadow budget     : Quality level "FP_Optimized" -> URP asset dengan shadow distance 40->20 m,
    ///                         cascade 4->2, atlas shadow lampu tambahan 2048->1024, soft shadow High->Medium;
    ///                         + properti kecil tidak memberi bayangan, point light monitor & senter tanpa shadow.
    ///  2. SSAO              : renderer optimasi -> Downsample (setengah resolusi), sumber Depth (tanpa
    ///                         prepass DepthNormals), sampel Medium->Low, blur High->Medium.
    ///  3. LOD               : pylon & konsol punya LOD0/1/2 buatan sendiri, properti kecil di-cull saat jauh;
    ///                         LOD Bias quality level 2 -> 1.
    ///  4. Occlusion culling : data occlusion di-bake, kamera memakai useOcclusionCulling.
    ///  5. Post-processing   : Bloom High Quality Filtering OFF, downscale Half -> Quarter.
    ///  6. Partikel          : batas partikel debu ambient dikurangi.
    /// Profil HIGH memakai quality level "FP_High" (URP asset dengan MSAA 4x, main light shadow 4096,
    /// shadow distance 50 m) dan tetap memakai occlusion culling (tanpa dampak visual).
    /// </summary>
    public class OptimizationToggle : MonoBehaviour
    {
        public enum StartMode { Otomatis, Sebelum, Optimized, High }

        [SerializeField] string baselineQualityLevel = "PC";
        [SerializeField] string optimizedQualityLevel = "FP_Optimized";
        [SerializeField] string highQualityLevel = "FP_High";
        [Tooltip("Otomatis = pilih dari GPU (terintegrasi -> SESUDAH optimasi, diskrit -> HIGH).")]
        [SerializeField] StartMode startMode = StartMode.Otomatis;

        [Header("Tindakan per scene")]
        [SerializeField] Camera[] cameras = new Camera[0];
        [SerializeField] Renderer[] smallShadowCasters = new Renderer[0];
        [SerializeField] Light[] expensiveShadowLights = new Light[0];
        [SerializeField] Volume[] volumes = new Volume[0];
        [SerializeField] ParticleSystem[] budgetedParticles = new ParticleSystem[0];
        [SerializeField, Range(0.1f, 1f)] float particleBudget = 0.4f;

        GraphicsProfile profile = GraphicsProfile.Sebelum;
        bool cached;
        int editorQualityAtStart = -1;
        readonly List<ShadowCastingMode> casterModes = new List<ShadowCastingMode>();
        readonly List<LightShadows> lightShadows = new List<LightShadows>();
        readonly List<Bloom> blooms = new List<Bloom>();
        readonly List<bool> bloomHq = new List<bool>();
        readonly List<BloomDownscaleMode> bloomDownscale = new List<BloomDownscaleMode>();
        readonly List<int> particleMax = new List<int>();

        public GraphicsProfile Profile => profile;
        public bool IsOptimized => profile == GraphicsProfile.Optimized;

        /// <summary>Label singkat untuk CSV benchmark dan nama screenshot.</summary>
        public string ProfileTag => profile == GraphicsProfile.Optimized ? "SESUDAH" : profile == GraphicsProfile.High ? "HIGH" : "SEBELUM";

        public string Label
        {
            get
            {
                switch (profile)
                {
                    case GraphicsProfile.Optimized: return "SESUDAH optimasi (target iGPU 60 FPS)";
                    case GraphicsProfile.High: return "HIGH (GPU diskrit)";
                    default: return "SEBELUM optimasi (setelan P11)";
                }
            }
        }

        public string QualityName => QualitySettings.names[QualitySettings.GetQualityLevel()];

        public void Configure(Camera[] cams, Renderer[] smallCasters, Light[] shadowLights, Volume[] vols, ParticleSystem[] particles)
        {
            cameras = cams; smallShadowCasters = smallCasters; expensiveShadowLights = shadowLights;
            volumes = vols; budgetedParticles = particles;
        }

        void Start()
        {
            editorQualityAtStart = QualitySettings.GetQualityLevel();
            Cache();
            Apply(StartProfile());
            Debug.Log("[FP] GPU: " + SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsMemorySize + " MB, " +
                      (IsIntegratedGpu() ? "terintegrasi" : "diskrit") + ") -> profil " + Label);
        }

        GraphicsProfile StartProfile()
        {
            switch (startMode)
            {
                case StartMode.Sebelum: return GraphicsProfile.Sebelum;
                case StartMode.Optimized: return GraphicsProfile.Optimized;
                case StartMode.High: return GraphicsProfile.High;
                default: return IsIntegratedGpu() ? GraphicsProfile.Optimized : GraphicsProfile.High;
            }
        }

        /// <summary>Deteksi sederhana GPU terintegrasi (Intel Iris Xe / UHD, AMD Radeon Graphics APU).</summary>
        public static bool IsIntegratedGpu()
        {
            string n = SystemInfo.graphicsDeviceName.ToLowerInvariant();
            if (n.Contains("intel") && !n.Contains("arc(tm) a")) return true;          // Intel Arc A-series = diskrit
            if (n.Contains("radeon(tm) graphics") || n.Contains("vega")) return true;   // APU AMD
            int vram = SystemInfo.graphicsMemorySize;
            return vram > 0 && vram < 2048;
        }

        void OnDestroy()
        {
            // Di Editor, kembalikan quality level semula agar setelan project tidak ikut berubah.
            if (Application.isEditor && editorQualityAtStart >= 0 && QualitySettings.GetQualityLevel() != editorQualityAtStart)
                QualitySettings.SetQualityLevel(editorQualityAtStart, true);
        }

        void Cache()
        {
            if (cached) return;
            cached = true;
            foreach (var r in smallShadowCasters) casterModes.Add(r != null ? r.shadowCastingMode : ShadowCastingMode.On);
            foreach (var l in expensiveShadowLights) lightShadows.Add(l != null ? l.shadows : LightShadows.None);
            foreach (var v in volumes)
            {
                if (v == null || v.sharedProfile == null) continue;
                // v.profile membuat salinan profil saat runtime -> aset profil asli tidak berubah
                if (v.profile.TryGet(out Bloom b))
                {
                    blooms.Add(b);
                    bloomHq.Add(b.highQualityFiltering.value);
                    bloomDownscale.Add(b.downscale.value);
                }
            }
            foreach (var p in budgetedParticles) particleMax.Add(p != null ? p.main.maxParticles : 0);
        }

        /// <summary>O: SEBELUM -> SESUDAH -> HIGH -> SEBELUM.</summary>
        public void Toggle()
        {
            Apply((GraphicsProfile)(((int)profile + 1) % 3));
            P11HUD.Message("Grafis: " + Label + "  [" + QualityName + "]");
        }

        /// <summary>Kompatibel dengan kode lama: true = SESUDAH optimasi, false = SEBELUM optimasi.</summary>
        public void Apply(bool on)
        {
            Apply(on ? GraphicsProfile.Optimized : GraphicsProfile.Sebelum);
        }

        public void Apply(GraphicsProfile target)
        {
            Cache();
            profile = target;
            bool on = target == GraphicsProfile.Optimized;

            // 1-3. quality level: URP asset (shadow, MSAA, SSAO renderer) dan LOD bias
            string level = target == GraphicsProfile.Optimized ? optimizedQualityLevel
                         : target == GraphicsProfile.High ? highQualityLevel : baselineQualityLevel;
            int idx = Array.IndexOf(QualitySettings.names, level);
            if (idx < 0 && target == GraphicsProfile.High)
            {
                Debug.LogWarning("[FP] Quality level '" + highQualityLevel + "' belum ada (jalankan Final Project > Tambahan > Pasang Profil Grafis & Senter). HIGH memakai setelan SEBELUM.");
                idx = Array.IndexOf(QualitySettings.names, baselineQualityLevel);
            }
            if (idx >= 0 && QualitySettings.GetQualityLevel() != idx) QualitySettings.SetQualityLevel(idx, true);
            else if (idx < 0) Debug.LogWarning("[FP] Quality level tidak ditemukan. Jalankan menu Final Project > 1. Setup Project.");

            // 1. bayangan per objek / lampu
            for (int i = 0; i < smallShadowCasters.Length; i++)
                if (smallShadowCasters[i] != null)
                    smallShadowCasters[i].shadowCastingMode = on ? ShadowCastingMode.Off : casterModes[i];
            for (int i = 0; i < expensiveShadowLights.Length; i++)
                if (expensiveShadowLights[i] != null)
                    expensiveShadowLights[i].shadows = on ? LightShadows.None : lightShadows[i];

            // 4. occlusion culling (HIGH tetap memakainya: tidak mengubah tampilan)
            foreach (var c in cameras)
                if (c != null) c.useOcclusionCulling = target != GraphicsProfile.Sebelum;

            // 5. bloom
            for (int i = 0; i < blooms.Count; i++)
            {
                blooms[i].highQualityFiltering.Override(on ? false : target == GraphicsProfile.High || bloomHq[i]);
                blooms[i].downscale.Override(on ? BloomDownscaleMode.Quarter : bloomDownscale[i]);
            }

            // 6. batas partikel ambient
            for (int i = 0; i < budgetedParticles.Length; i++)
            {
                if (budgetedParticles[i] == null) continue;
                var main = budgetedParticles[i].main;
                main.maxParticles = on ? Mathf.Max(1, Mathf.RoundToInt(particleMax[i] * particleBudget)) : particleMax[i];
            }
        }

        /// <summary>Ringkasan setelan aktif (dipakai HUD statistik dan laporan benchmark).</summary>
        public string Describe()
        {
            var urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            string shadow = urp != null
                ? "shadow " + urp.shadowDistance.ToString("0") + " m, cascade " + urp.shadowCascadeCount + ", MSAA " + urp.msaaSampleCount + "x"
                : "shadow -";
            return Label + " | " + QualityName + " | " + shadow + " | LOD bias " + QualitySettings.lodBias.ToString("0.0") +
                   " | occlusion " + (profile != GraphicsProfile.Sebelum ? "ON" : "OFF") +
                   "\nGPU: " + SystemInfo.graphicsDeviceName + " (" + (IsIntegratedGpu() ? "terintegrasi" : "diskrit") + ")";
        }
    }
}
