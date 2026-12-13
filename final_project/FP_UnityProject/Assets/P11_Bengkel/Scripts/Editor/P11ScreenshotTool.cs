using System;
using System.IO;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace P11.EditorTools
{
    /// <summary>
    /// Alat bantu laporan: menyimpan screenshot langsung ke folder praktikum11/screenshots/.
    /// Nama file diambil dari screenshots/_next_name.txt (tanpa .png); bila kosong dipakai timestamp.
    ///   F9  = Game view saja (ScreenCapture, resolusi Game view)
    ///   F10 = seluruh jendela Unity Editor (Inspector, Hierarchy, dll.)
    /// </summary>
    public static class P11ScreenshotTool
    {
        static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "screenshots"));
        static string NameFile => Path.Combine(Folder, "_next_name.txt");
        static string LogFile => Path.Combine(Folder, "_last_shot.txt");

        static string NextPath()
        {
            Directory.CreateDirectory(Folder);
            string name = File.Exists(NameFile) ? File.ReadAllText(NameFile).Trim() : "";
            if (string.IsNullOrEmpty(name)) name = "shot_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
            if (!name.EndsWith(".png")) name += ".png";
            return Path.Combine(Folder, name);
        }

        [MenuItem("P11/Screenshot/Game View _F9", false, 80)]
        static void CaptureGame()
        {
            string path = NextPath();
            ScreenCapture.CaptureScreenshot(path);
            File.WriteAllText(LogFile, "game " + path + " " + DateTime.Now.ToString("HH:mm:ss"));
            Debug.Log("[P11] Screenshot Game view -> " + path);
        }

        [MenuItem("P11/Screenshot/Seluruh Editor _F10", false, 81)]
        static void CaptureEditor()
        {
            string path = NextPath();
            double at = EditorApplication.timeSinceStartup + 0.5; // tunggu menu tertutup & repaint
            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (EditorApplication.timeSinceStartup < at) return;
                EditorApplication.update -= tick;
                try
                {
                    // Seluruh monitor utama (koordinat piksel layar). Taskbar dipotong saat diproses.
                    int w = Screen.currentResolution.width, h = Screen.currentResolution.height;
                    Color[] px = InternalEditorUtility.ReadScreenPixel(Vector2.zero, w, h);
                    var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                    tex.SetPixels(px);
                    tex.Apply();
                    File.WriteAllBytes(path, tex.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(tex);
                    File.WriteAllText(LogFile, "editor " + path + " " + DateTime.Now.ToString("HH:mm:ss"));
                    Debug.Log("[P11] Screenshot Editor -> " + path);
                }
                catch (Exception e) { Debug.LogError("[P11] Screenshot gagal: " + e.Message); }
            };
            EditorApplication.update += tick;
        }
            /// <summary>
        /// Menaruh player (Play Mode) sesuai screenshots/_pose.txt: "x y z yaw pitch".
        /// pitch positif = menunduk. Dipakai agar sudut screenshot bisa diulang persis.
        /// </summary>
        [MenuItem("P11/Screenshot/Terapkan Pose Player _F8", false, 82)]
        static void ApplyPose()
        {
            string poseFile = Path.Combine(Folder, "_pose.txt");
            if (!Application.isPlaying || !File.Exists(poseFile)) { Debug.LogWarning("[P11] Pose: perlu Play Mode dan " + poseFile); return; }
            string[] v = File.ReadAllText(poseFile).Trim().Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            float x = float.Parse(v[0], inv), y = float.Parse(v[1], inv), z = float.Parse(v[2], inv);
            float yaw = float.Parse(v[3], inv), pitch = float.Parse(v[4], inv);

            var fpc = UnityEngine.Object.FindAnyObjectByType<P11.FirstPersonController>();
            if (fpc == null) { Debug.LogWarning("[P11] Pose: FirstPersonController tidak ditemukan"); return; }
            var cc = fpc.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            fpc.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f));
            if (cc != null) cc.enabled = true;

            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(P11.FirstPersonController).GetField("pitch", flags)?.SetValue(fpc, pitch);
            var pivot = typeof(P11.FirstPersonController).GetField("cameraPivot", flags)?.GetValue(fpc) as Transform;
            if (pivot != null) pivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            Debug.Log($"[P11] Pose diterapkan: ({x}, {y}, {z}) yaw {yaw} pitch {pitch}");
        }
    }
}
