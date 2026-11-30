using UnityEngine;

namespace P11
{
    /// <summary>
    /// HUD sederhana (IMGUI, tanpa paket tambahan): crosshair, petunjuk kontrol,
    /// status scene, petunjuk interaksi, pesan singkat, dan panel info objek.
    /// </summary>
    public class P11HUD : MonoBehaviour
    {
        [SerializeField] bool showHelp = true;
        [SerializeField] bool showStatus = true;
        [SerializeField] Transform player;
        [Tooltip("Panel info tertutup otomatis jika player menjauh lebih dari jarak ini (meter).")]
        [SerializeField, Range(2f, 20f)] float infoAutoCloseDistance = 5f;
        [SerializeField, Range(0.5f, 8f)] float messageDuration = 2.5f;

        static P11HUD instance;

        string prompt;
        string message;
        float messageUntil;
        Object infoSource;
        string infoTitle, infoBody;
        System.Func<string> statusProvider;

        GUIStyle box, title, text, center, small;

        const string HelpText =
            "<b>KONTROL</b>\n" +
            "W A S D   : bergerak\n" +
            "Mouse     : arah pandang\n" +
            "Shift     : lari      Space : lompat\n" +
            "E         : interaksi (lihat petunjuk)\n" +
            "C         : ganti sudut kamera\n" +
            "P         : post-processing ON/OFF\n" +
            "N         : ganti suasana Day / Night\n" +
            "H         : sembunyikan / tampilkan HUD\n" +
            "Esc       : lepas kursor  (klik = kunci lagi)";

        public void Configure(Transform playerTransform)
        {
            player = playerTransform;
        }

        void Awake() { instance = this; }
        void OnDestroy() { if (instance == this) instance = null; }

        // ---------- API statis yang dipanggil script lain ----------
        public static void SetPrompt(string value) { if (instance != null) instance.prompt = value; }

        public static void Message(string value)
        {
            if (instance == null) return;
            instance.message = value;
            instance.messageUntil = Time.unscaledTime + instance.messageDuration;
        }

        public static void SetStatusProvider(System.Func<string> provider)
        {
            if (instance != null) instance.statusProvider = provider;
        }

        public static bool IsShowingInfo(Object source) { return instance != null && instance.infoSource == source; }

        public static void ToggleInfo(Object source, string infoTitle, string infoBody)
        {
            if (instance == null) return;
            if (instance.infoSource == source) { instance.infoSource = null; return; }
            instance.infoSource = source;
            instance.infoTitle = infoTitle;
            instance.infoBody = infoBody;
        }

        public static void ToggleHelp()
        {
            if (instance == null) return;
            bool v = !(instance.showHelp || instance.showStatus);
            instance.showHelp = v;
            instance.showStatus = v;
        }

        void Update()
        {
            if (infoSource is Component c && player != null &&
                Vector3.Distance(player.position, c.transform.position) > infoAutoCloseDistance)
                infoSource = null;
        }

        void BuildStyles()
        {
            if (box != null) return;
            var bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(0.02f, 0.03f, 0.05f, 0.72f));
            bg.Apply();
            box = new GUIStyle(GUI.skin.box) { padding = new RectOffset(16, 16, 12, 12) };
            box.normal.background = bg;
            text = new GUIStyle(GUI.skin.label) { fontSize = 18, richText = true, wordWrap = true };
            text.normal.textColor = new Color(0.92f, 0.95f, 1f);
            small = new GUIStyle(text) { fontSize = 16 };
            title = new GUIStyle(text) { fontSize = 24, fontStyle = FontStyle.Bold };
            title.normal.textColor = new Color(0.45f, 0.9f, 1f);
            center = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold };
        }

        void OnGUI()
        {
            BuildStyles();
            // skala UI mengikuti tinggi layar (acuan 1080p)
            float s = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            float w = Screen.width / s, h = 1080f;

            // crosshair
            GUI.Label(new Rect(w / 2 - 10, h / 2 - 14, 20, 28), "+", center);

            if (showHelp)
            {
                GUILayout.BeginArea(new Rect(20, 20, 470, 330), box);
                GUILayout.Label(HelpText, small);
                GUILayout.EndArea();
            }

            if (showStatus && statusProvider != null)
            {
                GUILayout.BeginArea(new Rect(w - 440, 20, 420, 130), box);
                GUILayout.Label(statusProvider(), small);
                GUILayout.EndArea();
            }

            if (!string.IsNullOrEmpty(prompt))
            {
                var r = new Rect(w / 2 - 300, h * 0.72f, 600, 50);
                GUI.Box(r, GUIContent.none, box);
                GUI.Label(r, prompt, center);
            }

            if (!string.IsNullOrEmpty(message) && Time.unscaledTime < messageUntil)
            {
                var r = new Rect(w / 2 - 300, h * 0.64f, 600, 46);
                GUI.Box(r, GUIContent.none, box);
                GUI.Label(r, message, center);
            }

            if (infoSource != null)
            {
                GUILayout.BeginArea(new Rect(w - 560, h * 0.28f, 540, 480), box);
                GUILayout.Label(infoTitle, title);
                GUILayout.Space(6);
                GUILayout.Label(infoBody, text);
                GUILayout.Space(6);
                GUILayout.Label("<i>[E] tutup   |   menjauh = tutup otomatis</i>", small);
                GUILayout.EndArea();
            }
        }
    }
}
