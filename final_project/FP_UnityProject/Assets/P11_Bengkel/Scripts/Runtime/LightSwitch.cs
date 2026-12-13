using System.Collections.Generic;
using UnityEngine;

namespace P11
{
    /// <summary>
    /// Interaksi 1: saklar lampu bengkel.
    /// Feedback: Light ON/OFF, bohlam (emission) padam/menyala, tuas saklar berputar,
    /// indikator hijau/merah, dan pesan di layar.
    /// Catatan: lampu bertipe Mixed/Realtime ikut padam secara langsung, tetapi cahaya
    /// pantul (indirect) yang sudah di-bake ke lightmap TIDAK ikut berubah.
    /// </summary>
    public class LightSwitch : Interactable
    {
        [SerializeField] Light[] lights;
        [Tooltip("Renderer yang emission-nya ikut padam (bohlam lampu gantung).")]
        [SerializeField] Renderer[] emissiveRenderers;
        [SerializeField] bool isOn = true;
        [Tooltip("Objek yang hanya aktif saat lampu menyala (halo bohlam).")]
        [SerializeField] GameObject[] onlyWhenOn = new GameObject[0];

        [Header("Feedback saklar")]
        [SerializeField] Transform lever;
        [SerializeField] Renderer indicator;
        [SerializeField, ColorUsage(false, true)] Color indicatorOn = new Color(0.1f, 2.0f, 0.3f);
        [SerializeField, ColorUsage(false, true)] Color indicatorOff = new Color(2.0f, 0.1f, 0.05f);

        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        readonly List<Material> emissiveMaterials = new List<Material>();
        readonly List<Color> originalEmission = new List<Color>();
        Material indicatorMaterial;

        public bool IsOn => isOn;

        string LowerLabel => string.IsNullOrEmpty(displayName) ? "lampu" : char.ToLowerInvariant(displayName[0]) + displayName.Substring(1);
        public override string Prompt => (isOn ? "Matikan " : "Nyalakan ") + LowerLabel;

        public void Configure(string label, Light[] targetLights, Renderer[] emissive, bool startOn, Transform leverTransform, Renderer indicatorRenderer)
        {
            displayName = label;
            lights = targetLights;
            emissiveRenderers = emissive;
            isOn = startOn;
            lever = leverTransform;
            indicator = indicatorRenderer;
        }

        public void ConfigureGlow(GameObject[] glows)
        {
            onlyWhenOn = glows;
        }

        void Awake()
        {
            if (emissiveRenderers != null)
            {
                foreach (var r in emissiveRenderers)
                {
                    if (r == null) continue;
                    foreach (var m in r.materials)   // salinan material per renderer
                    {
                        if (!m.HasProperty(EmissionColorId)) continue;
                        emissiveMaterials.Add(m);
                        originalEmission.Add(m.GetColor(EmissionColorId));
                    }
                }
            }
            if (indicator != null) indicatorMaterial = indicator.material;
            Apply();
        }

        public override void Interact(PlayerInteractor by)
        {
            isOn = !isOn;
            Apply();
            P11HUD.Message(displayName + ": " + (isOn ? "ON" : "OFF"));
        }

        void Apply()
        {
            if (lights != null)
                foreach (var l in lights)
                    if (l != null) l.enabled = isOn;

            if (onlyWhenOn != null)
                foreach (var g in onlyWhenOn)
                    if (g != null) g.SetActive(isOn);

            for (int i = 0; i < emissiveMaterials.Count; i++)
                emissiveMaterials[i].SetColor(EmissionColorId, isOn ? originalEmission[i] : Color.black);

            if (lever != null) lever.localRotation = Quaternion.Euler(isOn ? -30f : 30f, 0f, 0f);

            if (indicatorMaterial != null)
            {
                Color c = isOn ? indicatorOn : indicatorOff;
                indicatorMaterial.SetColor(EmissionColorId, c);
                if (indicatorMaterial.HasProperty("_BaseColor"))
                    indicatorMaterial.SetColor("_BaseColor", c / Mathf.Max(1f, c.maxColorComponent));   // warna LDR
            }
        }
    }
}
