using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace P11
{
    /// <summary>
    /// Kontrol tingkat scene:
    ///  P   = post-processing ON/OFF pada semua kamera (perbandingan dari sudut yang sama)
    ///  N   = pindah ke scene suasana lain (Day <-> Night). Scene dimuat ulang sehingga
    ///        lightmap hasil bake milik scene tersebut ikut terpakai.
    ///  H   = sembunyikan/tampilkan HUD (untuk screenshot bersih)
    ///  Esc = lepas kursor, klik kiri = kunci kursor lagi
    /// </summary>
    public class SceneControls : MonoBehaviour
    {
        [SerializeField] string lightingLabel = "Day";
        [SerializeField] string otherSceneName = "P11_Bengkel_Night";
        [SerializeField] Camera[] cameras = new Camera[0];
        [SerializeField] bool postProcessingOn = true;
        [SerializeField] CameraShotDirector director;

        public void Configure(string label, string otherScene, Camera[] allCameras, CameraShotDirector shotDirector)
        {
            lightingLabel = label;
            otherSceneName = otherScene;
            cameras = allCameras;
            director = shotDirector;
        }

        void Start()
        {
            LockCursor(true);
            ApplyPostProcessing();
            P11HUD.SetStatusProvider(Status);
        }

        void Update()
        {
            if (P11Input.Pressed(P11Key.ReleaseCursor)) LockCursor(false);
            else if (Cursor.lockState != CursorLockMode.Locked && P11Input.MouseLeftPressed()) LockCursor(true);

            if (P11Input.Pressed(P11Key.TogglePostProcess))
            {
                postProcessingOn = !postProcessingOn;
                ApplyPostProcessing();
                P11HUD.Message("Post-processing " + (postProcessingOn ? "ON" : "OFF"));
            }

            if (P11Input.Pressed(P11Key.ToggleHelp)) P11HUD.ToggleHelp();

            if (P11Input.Pressed(P11Key.SwitchLighting))
            {
                if (Application.CanStreamedLevelBeLoaded(otherSceneName)) SceneManager.LoadScene(otherSceneName);
                else P11HUD.Message("Scene '" + otherSceneName + "' belum ada di Build Profiles / Build Settings");
            }
        }

        void ApplyPostProcessing()
        {
            foreach (var cam in cameras)
            {
                if (cam == null) continue;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = postProcessingOn;
            }
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        string Status()
        {
            string shot = director != null ? director.CurrentLabel : "-";
            return "<b>Suasana:</b> " + lightingLabel +
                   "\n<b>Post-processing:</b> " + (postProcessingOn ? "ON" : "OFF") +
                   "\n<b>Kamera:</b> " + shot +
                   "\n<b>FPS:</b> " + Mathf.RoundToInt(1f / Mathf.Max(0.0001f, Time.smoothDeltaTime));
        }
    }
}
