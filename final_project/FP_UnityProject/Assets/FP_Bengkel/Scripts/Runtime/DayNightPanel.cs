using P11;
using UnityEngine;

namespace FP
{
    /// <summary>
    /// Interaksi: panel kontrol waktu di dinding. Menekan E mengganti suasana Siang <-> Malam
    /// (sama dengan tombol N). Layar panel menampilkan suasana yang aktif.
    /// </summary>
    public class DayNightPanel : Interactable
    {
        [SerializeField] DayNightController controller;
        [SerializeField] TextMesh label;
        [SerializeField] Renderer indicator;
        [SerializeField, ColorUsage(false, true)] Color dayColor = new Color(2.0f, 1.4f, 0.3f);
        [SerializeField, ColorUsage(false, true)] Color nightColor = new Color(0.3f, 0.6f, 2.0f);

        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        Material indicatorMaterial;
        bool shownNight;
        bool initialised;

        public override string Prompt =>
            controller != null && controller.IsNight ? "Ganti suasana ke SIANG" : "Ganti suasana ke MALAM";

        public void Configure(DayNightController target, TextMesh text, Renderer light)
        {
            displayName = "Panel waktu";
            controller = target;
            label = text;
            indicator = light;
        }

        void Awake()
        {
            if (indicator != null) indicatorMaterial = indicator.material;
        }

        public override void Interact(PlayerInteractor by)
        {
            if (controller != null) controller.Toggle();
        }

        void Update()
        {
            if (controller == null) return;
            bool night = controller.IsNight;
            if (initialised && night == shownNight) return;
            initialised = true;
            shownNight = night;
            if (label != null) label.text = night ? "MALAM" : "SIANG";
            if (indicatorMaterial != null)
            {
                Color c = night ? nightColor : dayColor;
                indicatorMaterial.SetColor(EmissionColorId, c);
                if (indicatorMaterial.HasProperty(BaseColorId))
                    indicatorMaterial.SetColor(BaseColorId, c / Mathf.Max(1f, c.maxColorComponent));
            }
        }
    }
}
