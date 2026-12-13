using UnityEngine;
using UnityEngine.Rendering;

namespace P11
{
    /// <summary>
    /// Halo cahaya (quad additive) yang selalu menghadap kamera yang sedang merender. Dipakai di mulut
    /// kap lampu gantung agar lampu terbaca sebagai SUMBER cahaya dari sudut mana pun, termasuk dari atas
    /// (kamera overview) saat bohlam tertutup kap. Diorientasikan per kamera lewat
    /// RenderPipelineManager.beginCameraRendering sehingga benar untuk semua kamera showcase.
    /// </summary>
    public class CameraFacingGlow : MonoBehaviour
    {
        [Tooltip("Ukuran halo (meter).")]
        [SerializeField, Range(0.05f, 3f)] float size = 0.9f;

        void OnEnable() { RenderPipelineManager.beginCameraRendering += Face; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Face; }

        void Face(ScriptableRenderContext context, Camera cam)
        {
            if (cam == null) return;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position, cam.transform.up);
            Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(size / parentScale.x, size / parentScale.y, size / parentScale.z);
        }
    }
}
