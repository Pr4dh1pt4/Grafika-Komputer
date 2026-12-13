using System.Collections;
using UnityEngine;

namespace FP
{
    /// <summary>
    /// Layar hitam transparan untuk transisi Day/Night. Pertukaran lightmap terjadi saat
    /// layar gelap, sehingga perubahan cahaya tidak terlihat "meloncat".
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        static ScreenFader instance;
        float alpha;

        public static float Alpha => instance != null ? instance.alpha : 0f;

        void Awake() { instance = this; }
        void OnDestroy() { if (instance == this) instance = null; }

        public static IEnumerator FadeTo(float target, float duration)
        {
            if (instance == null) yield break;
            float start = instance.alpha;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                instance.alpha = Mathf.Lerp(start, target, t / duration);
                yield return null;
            }
            instance.alpha = target;
        }

        void OnGUI()
        {
            if (alpha <= 0.001f) return;
            GUI.depth = -1000;   // digambar di atas HUD
            Color c = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = c;
        }
    }
}
