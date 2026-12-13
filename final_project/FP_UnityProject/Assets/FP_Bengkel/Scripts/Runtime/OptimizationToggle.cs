using System;
using System.Collections.Generic;
using P11;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FP
{
    /// <summary>
    /// Tombol O: berpindah antara setelan grafis SEBELUM optimasi (setelan Praktikum 11)
    /// dan SESUDAH optimasi, pada perangkat, resolusi, posisi kamera, dan kondisi scene yang sama.
    ///
    /// Tindakan optimasi (lihat README bagian Optimasi):
    ///  1. Shadow budget     : Quality level "FP_Optimized" -> URP asset dengan shadow distance 40->20 m,
    ///                         cascade 4->2, atlas shadow lampu tambahan 2048->1024, soft shadow High->Medium;
    ///                         + properti kecil tidak memberi bayangan, point light monitor tanpa shadow (6 sisi cubemap).
    ///  2. SSAO              : renderer optimasi -> Downsample (setengah resolusi), sumber Depth (tanpa
    ///                         prepass DepthNormals), sampel Medium->Low, blur High->Medium.
    ///  3. LOD               : pylon & konsol punya LOD0/1/2 buatan sendiri, properti kecil di-cull saat jauh;
    ///                         LOD Bias quality level 2 -> 1.
    ///  4. Occlusion culling : data occlusion di-bake, kamera memakai useOcclusionCulling.
    ///  5. Post-processing   : Bloom High Quality Filtering OFF, downscale Half -> Quarter.
    ///  6. Partikel          : batas partikel debu ambient dikurangi.
    /// </summary>
    public class OptimizationToggle : MonoBehaviour
    {
        [SerializeField] string baselineQualityLevel = "PC";
        [SerializeField] string optimizedQualityLevel = "FP_Optimized";
        [SerializeField] bool startOptimized = true;

        [Header("Tindakan per scene")]
        [SerializeField] Camera[] cameras = new Camera[0];
        [SerializeField] Renderer[] smallShadowCasters = new Renderer[0];
        [SerializeField] Light[] expensiveShadowLights = new Light[0];
        [SerializeField] Volume[] volumes = new Volume[0];
        [SerializeField] ParticleSystem[] budgetedParticles = new ParticleSystem[0];
        [SerializeField, Range(0.1f, 1f)] float particleBudget = 0.4f;

        bool optimized;
        bool cached;
        int editorQualityAtStart = -1;
        readonly List<ShadowCastingMode> casterModes = new List<ShadowCastingMode>();
        readonly List<LightShadows> lightShadows = new List<LightShadows>();
        readonly List<Bloom> blooms = new List<Bloom>();
        readonly List<bool> bloomHq = new List<bool>();
        readonly List<BloomDownscaleMode> bloomDownscale = new List<BloomDownscaleMode>();
        readonly List<int> particleMax = new List<int>();

        public bool IsOptimized => optimized;
        public string Label => optimized ? "SESUDAH optimasi" : "SEBELUM optimasi (setelan P11)";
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
            Apply(startOptimized);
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

        public void Toggle()
        {
            Apply(!optimized);
            P11HUD.Message("Grafis: " + Label + "  [" + QualityName + "]");
        }

        public void Apply(bool on)
        {
            Cache();
            optimized = on;

            // 1-3. quality level: URP asset (shadow + SSAO renderer) dan LOD bias
            int idx = Array.IndexOf(QualitySettings.names, on ? optimizedQualityLevel : baselineQualityLevel);
            if (idx >= 0 && QualitySettings.GetQualityLevel() != idx) QualitySettings.SetQualityLevel(idx, true);
            else if (idx < 0) Debug.LogWarning("[FP] Quality level tidak ditemukan. Jalankan menu Final Project > 1. Setup Project.");

            // 1. bayangan per objek / lampu
            for (int i = 0; i < smallShadowCasters.Length; i++)
                if (smallShadowCasters[i] != null)
                    smallShadowCasters[i].shadowCastingMode = on ? ShadowCastingMode.Off : casterModes[i];
            for (int i = 0; i < expensiveShadowLights.Length; i++)
                if (expensiveShadowLights[i] != null)
                    expensiveShadowLights[i].shadows = on ? LightShadows.None : lightShadows[i];

            // 4. occlusion culling
            foreach (var c in cameras)
                if (c != null) c.useOcclusionCulling = on;

            // 5. bloom
            for (int i = 0; i < blooms.Count; i++)
            {
                blooms[i].highQualityFiltering.Override(on ? false : bloomHq[i]);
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
                ? "shadow " + urp.shadowDistance.ToString("0") + " m, cascade " + urp.shadowCascadeCount
                : "shadow -";
            return Label + " | " + QualityName + " | " + shadow + " | LOD bias " + QualitySettings.lodBias.ToString("0.0") +
                   " | occlusion " + (optimized ? "ON" : "OFF");
        }
    }
}
