using UnityEngine;

namespace FP
{
    /// <summary>
    /// Tombol F: panel statistik di kiri bawah (FPS, frame time, batches, SetPass, segitiga,
    /// shadow caster, memori tekstur, mode optimasi). Berguna untuk membandingkan sebelum-sesudah
    /// optimasi secara langsung saat menekan O.
    /// </summary>
    public class FPStatsOverlay : MonoBehaviour
    {
        [SerializeField] bool visible = false;
        [SerializeField] OptimizationToggle optimization;

        RenderStats stats;
        float smoothedMs = 16.7f;
        GUIStyle style;

        public bool Visible => visible;

        public void Configure(OptimizationToggle opt) { optimization = opt; }

        public void Toggle()
        {
            visible = !visible;
            if (visible && stats == null) stats = new RenderStats();
        }

        void OnEnable() { if (visible) stats = new RenderStats(); }

        void OnDisable()
        {
            stats?.Dispose();
            stats = null;
        }

        void Update()
        {
            smoothedMs = Mathf.Lerp(smoothedMs, Time.unscaledDeltaTime * 1000f, 0.05f);
        }

        void OnGUI()
        {
            if (!visible || stats == null || !P11.P11HUD.Visible) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 16, richText = true, wordWrap = true, padding = new RectOffset(12, 12, 10, 10) };
                style.normal.textColor = new Color(0.85f, 1f, 0.9f);
            }
            float s = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            string t =
                "<b>STATISTIK RENDERING</b>  (F)\n" +
                "FPS          : " + (1000f / Mathf.Max(0.01f, smoothedMs)).ToString("0") + "   (" + smoothedMs.ToString("0.00") + " ms)\n" +
                "Batches      : " + RenderStats.Format(stats.Value(0)) + "\n" +
                "SetPass      : " + RenderStats.Format(stats.Value(1)) + "\n" +
                "Draw calls   : " + RenderStats.Format(stats.Value(2)) + "\n" +
                "Segitiga     : " + RenderStats.Format(stats.Value(3)) + "\n" +
                "Shadow caster: " + RenderStats.Format(stats.Value(5)) + "\n" +
                "Memori tekstur: " + stats.TextureMemoryMB.ToString("0") + " MB\n" +
                "Resolusi     : " + Screen.width + " x " + Screen.height + "\n" +
                (optimization != null ? optimization.Describe() : "");
            GUI.Box(new Rect(20, 1080 - 300, 640, 280), t, style);
        }
    }
}
