using System.Collections.Generic;
using UnityEngine;

namespace P11
{
    /// <summary>
    /// Interaksi 4: mengganti warna papan neon "GAMEBOT LAB".
    /// Feedback: warna emission (ikut Bloom) dan warna Point Light di dekat papan berubah.
    /// Catatan: pantulan neon yang sudah di-bake ke lightmap dinding tidak ikut berubah.
    /// </summary>
    public class NeonColorChanger : Interactable
    {
        [SerializeField] Renderer[] neonRenderers;
        [SerializeField] Light neonLight;
        [Tooltip("Daftar warna neon (LDR). Intensitas diatur terpisah.")]
        [SerializeField] Color[] palette =
        {
            new Color(0.10f, 0.85f, 1.00f),   // cyan (warna mata GameBot)
            new Color(1.00f, 0.25f, 0.80f),   // magenta
            new Color(1.00f, 0.55f, 0.10f),   // oranye (indikator dada GameBot)
            new Color(0.35f, 1.00f, 0.30f),   // hijau
        };
        [Tooltip("Kekuatan emission (HDR). >1 memicu Bloom. Eksperimen: 2 vs 6.")]
        [SerializeField, Range(0f, 10f)] float emissionIntensity = 4f;

        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        readonly List<Material> materials = new List<Material>();
        int index;
        int pressCount;

        public override string Prompt => "Ganti warna neon";

        public void Configure(string label, Renderer[] renderers, Light light, float intensity)
        {
            displayName = label;
            neonRenderers = renderers;
            neonLight = light;
            emissionIntensity = intensity;
        }

        void Awake()
        {
            if (neonRenderers != null)
                foreach (var r in neonRenderers)
                    if (r != null) materials.Add(r.material);
            Apply(palette.Length > 0 ? palette[0] : Color.cyan);
        }

        void OnValidate()
        {
            // agar slider intensitas di Inspector langsung terlihat saat Play Mode
            if (Application.isPlaying && materials.Count > 0) Apply(CurrentColor());
        }

        public override void Interact(PlayerInteractor by)
        {
            pressCount++;
            Color next = NextNeonColor(pressCount);
            Apply(next);
            P11HUD.Message("Warna neon diganti");
        }

        Color CurrentColor()
        {
            return palette.Length > 0 ? palette[Mathf.Clamp(index, 0, palette.Length - 1)] : Color.cyan;
        }

        /// <summary>
        /// Menentukan warna neon berikutnya (warna LDR 0..1; intensitas HDR diberikan di Apply).
        /// step = berapa kali player sudah menekan E pada panel neon (1, 2, 3, ...).
        /// </summary>
        Color NextNeonColor(int step)
        {
            // Palette kosong (mis. dikosongkan di Inspector): tetap cyan agar tidak error.
            if (palette == null || palette.Length == 0) return Color.cyan;

            // Maju satu warna dan kembali ke awal setelah warna terakhir:
            // cyan -> magenta -> oranye -> hijau -> cyan -> ...
            // 'index' disimpan supaya OnValidate (slider intensitas) memakai warna yang sedang tampil.
            index = (index + 1) % palette.Length;
            return palette[index];
        }

        void Apply(Color ldr)
        {
            Color hdr = ldr * emissionIntensity;
            foreach (var m in materials) m.SetColor(EmissionColorId, hdr);
            if (neonLight != null) neonLight.color = ldr;
        }
    }
}
