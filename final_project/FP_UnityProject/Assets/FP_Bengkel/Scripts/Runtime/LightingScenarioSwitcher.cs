using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace FP
{
    /// <summary>
    /// Lighting Scenario: menyimpan hasil BAKE beberapa kondisi pencahayaan (Day, Night)
    /// untuk lingkungan (scene) yang SAMA, lalu menukarnya saat aplikasi berjalan.
    ///
    /// Yang ditukar per skenario:
    ///   - lightmap (cahaya tidak langsung hasil bake)          -> LightmapSettings.lightmaps
    ///   - koefisien light probe (untuk objek dinamis)           -> LightProbes.bakedProbes
    ///   - ambient probe lingkungan                              -> RenderSettings.ambientProbe
    ///   - cubemap reflection probe (pantulan logam)             -> ReflectionProbe.customBakedTexture
    ///   - status bake tiap lampu (Mixed/Baked)                  -> Light.bakingOutput
    ///
    /// Mengapa perlu? Mengubah lampu secara real-time TIDAK memperbarui cahaya yang sudah
    /// tersimpan di lightmap. Dengan menyimpan lightmap Day dan Night secara terpisah
    /// (FP > 4. Bake Day & Night), setiap suasana memakai cahaya pantul yang benar.
    /// Data diisi otomatis oleh editor tool FPLightingBaker.
    /// </summary>
    public class LightingScenarioSwitcher : MonoBehaviour
    {
        [Serializable]
        public class LightBake
        {
            public Light light;
            public bool isBaked;
            public LightmapBakeType bakeType;
            public MixedLightingMode mixedMode;
            public int occlusionMaskChannel = -1;
            public int probeOcclusionLightIndex = -1;
        }

        [Serializable]
        public class Scenario
        {
            public string name = "Scenario";
            public Texture2D[] lightmapColor = new Texture2D[0];
            public Texture2D[] lightmapDir = new Texture2D[0];
            public Texture2D[] shadowMask = new Texture2D[0];
            [HideInInspector] public float[] probeCoefficients = new float[0];   // 27 nilai per probe (SH L2, RGB)
            [HideInInspector] public float[] ambientProbe = new float[0];        // 27 nilai
            public Texture[] reflectionCubemaps = new Texture[0];               // urutan = reflectionProbes
            [HideInInspector] public int[] lightmapIndices = new int[0];         // urutan = renderers
            [HideInInspector] public Vector4[] lightmapScaleOffsets = new Vector4[0];
            public LightBake[] lights = new LightBake[0];

            public bool IsBaked => lightmapColor != null && lightmapColor.Length > 0 && lightmapColor[0] != null;
        }

        [SerializeField] Renderer[] renderers = new Renderer[0];
        [SerializeField] ReflectionProbe[] reflectionProbes = new ReflectionProbe[0];
        [SerializeField] Scenario[] scenarios = new Scenario[0];
        [Tooltip("True bila susunan atlas lightmap semua skenario identik (cukup menukar tekstur).")]
        [SerializeField] bool layoutsIdentical = true;

        int current = -1;
        bool probesCloned;

        public int Count => scenarios.Length;
        public int Current => current;
        public bool HasBakedData(int index) => index >= 0 && index < scenarios.Length && scenarios[index].IsBaked;
        public Scenario[] Scenarios => scenarios;
        public ReflectionProbe[] ReflectionProbes => reflectionProbes;

        /// <summary>Dipanggil editor tool setelah bake.</summary>
        public void SetData(Renderer[] lightmappedRenderers, ReflectionProbe[] probes, Scenario[] data, bool identicalLayout)
        {
            renderers = lightmappedRenderers;
            reflectionProbes = probes;
            scenarios = data;
            layoutsIdentical = identicalLayout;
        }

        public void SetReflectionProbes(ReflectionProbe[] probes) { reflectionProbes = probes; }

        /// <summary>Terapkan skenario (0 = Day, 1 = Night). False bila belum di-bake.</summary>
        public bool Apply(int index)
        {
            if (index < 0 || index >= scenarios.Length) return false;
            current = index;
            var s = scenarios[index];
            if (!s.IsBaked) return false;

            // 1. lightmap
            var maps = new LightmapData[s.lightmapColor.Length];
            for (int i = 0; i < maps.Length; i++)
            {
                maps[i] = new LightmapData
                {
                    lightmapColor = s.lightmapColor[i],
                    lightmapDir = At(s.lightmapDir, i),
                    shadowMask = At(s.shadowMask, i),
                };
            }
            LightmapSettings.lightmaps = maps;

            if (!layoutsIdentical && s.lightmapIndices.Length == renderers.Length)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null) continue;
                    renderers[i].lightmapIndex = s.lightmapIndices[i];
                    renderers[i].lightmapScaleOffset = s.lightmapScaleOffsets[i];
                }
            }

            // 2. light probe (salinan, agar aset LightingData di Editor tidak ikut berubah)
            var probes = LightmapSettings.lightProbes;
            if (probes != null && Application.isPlaying && !probesCloned)
            {
                probes = Instantiate(probes);
                LightmapSettings.lightProbes = probes;
                probesCloned = true;
            }
            if (probes != null && s.probeCoefficients.Length == probes.count * 27)
            {
                var sh = probes.bakedProbes;
                for (int p = 0; p < sh.Length; p++) sh[p] = Unpack(s.probeCoefficients, p * 27);
                probes.bakedProbes = sh;
            }

            // 3. ambient probe lingkungan (objek tanpa lightmap/light probe)
            if (s.ambientProbe.Length == 27) RenderSettings.ambientProbe = Unpack(s.ambientProbe, 0);

            // 4. reflection probe -> cubemap hasil bake skenario ini
            for (int i = 0; i < reflectionProbes.Length && i < s.reflectionCubemaps.Length; i++)
            {
                var rp = reflectionProbes[i];
                if (rp == null || s.reflectionCubemaps[i] == null) continue;
                rp.mode = ReflectionProbeMode.Custom;
                rp.customBakedTexture = s.reflectionCubemaps[i];
            }

            // 5. status bake lampu (Sun/Moon Mixed, Area Light Baked)
            foreach (var lb in s.lights)
            {
                if (lb == null || lb.light == null) continue;
                lb.light.bakingOutput = new LightBakingOutput
                {
                    isBaked = lb.isBaked,
                    lightmapBakeType = lb.bakeType,
                    mixedLightingMode = lb.mixedMode,
                    occlusionMaskChannel = lb.occlusionMaskChannel,
                    probeOcclusionLightIndex = lb.probeOcclusionLightIndex,
                };
            }
            return true;
        }

        static Texture2D At(Texture2D[] arr, int i) => arr != null && i < arr.Length ? arr[i] : null;

        // ------------------------------------------------------------ SH <-> float[]
        public static float[] Pack(SphericalHarmonicsL2[] sh)
        {
            var f = new float[sh.Length * 27];
            for (int p = 0; p < sh.Length; p++) PackInto(sh[p], f, p * 27);
            return f;
        }

        public static float[] Pack(SphericalHarmonicsL2 sh)
        {
            var f = new float[27];
            PackInto(sh, f, 0);
            return f;
        }

        static void PackInto(SphericalHarmonicsL2 sh, float[] f, int offset)
        {
            for (int c = 0; c < 3; c++)
                for (int k = 0; k < 9; k++)
                    f[offset + c * 9 + k] = sh[c, k];
        }

        static SphericalHarmonicsL2 Unpack(float[] f, int offset)
        {
            var sh = new SphericalHarmonicsL2();
            for (int c = 0; c < 3; c++)
                for (int k = 0; k < 9; k++)
                    sh[c, k] = f[offset + c * 9 + k];
            return sh;
        }
    }
}
