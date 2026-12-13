using UnityEngine;

namespace P11
{
    /// <summary>
    /// Membuat TextMesh pas di dalam kotak panelnya dan memakai shader teks ber-depth-test.
    ///  - Skala diatur agar teks memenuhi kotak (maxSize, meter, sumbu X/Y lokal) tanpa meluber,
    ///    dihitung ulang setiap kali teks berubah (mis. SIANG -> MALAM).
    ///  - Material diganti ke "P11/Text3D" (ZTest LEqual) sehingga teks tidak menembus objek di depannya.
    /// </summary>
    [RequireComponent(typeof(TextMesh))]
    public class TextMeshFit : MonoBehaviour
    {
        [Tooltip("Ukuran maksimum teks (lebar, tinggi) dalam meter pada ruang lokal parent.")]
        [SerializeField] Vector2 maxSize = new Vector2(0.5f, 0.15f);
        [SerializeField] Material textMaterial;
        [Tooltip("Kecerahan teks. >1 membuat teks ikut Bloom.")]
        [SerializeField, Range(0f, 4f)] float intensity = 1f;

        TextMesh textMesh;
        MeshRenderer meshRenderer;
        Material instance;
        Vector3 baseScale;
        string fittedText;
        int pendingFrames;

        public void Configure(Vector2 size, Material material, float brightness)
        {
            maxSize = size;
            textMaterial = material;
            intensity = brightness;
        }

        void Awake()
        {
            textMesh = GetComponent<TextMesh>();
            meshRenderer = GetComponent<MeshRenderer>();
            baseScale = transform.localScale;
            if (textMaterial != null && textMesh.font != null)
            {
                instance = new Material(textMaterial) { name = textMaterial.name + " (" + name + ")" };
                instance.mainTexture = textMesh.font.material.mainTexture;
                instance.SetFloat("_Intensity", intensity);
                meshRenderer.sharedMaterial = instance;
                Font.textureRebuilt += OnFontRebuilt;
            }
        }

        void OnDestroy()
        {
            Font.textureRebuilt -= OnFontRebuilt;
            if (instance != null) Destroy(instance);
        }

        // font dinamis bisa membuat ulang teksturnya saat ada karakter baru
        void OnFontRebuilt(Font font)
        {
            if (instance != null && textMesh != null && font == textMesh.font)
                instance.mainTexture = font.material.mainTexture;
        }

        void LateUpdate()
        {
            if (textMesh.text != fittedText)
            {
                fittedText = textMesh.text;
                pendingFrames = 3;          // mesh teks dibuat ulang Unity setelah teks berubah
            }
            if (pendingFrames > 0 && Fit()) pendingFrames = 0;
            else if (pendingFrames > 0) pendingFrames--;
        }

        bool Fit()
        {
            // localBounds = ukuran mesh teks tanpa skala transform
            if (maxSize.x <= 0f || maxSize.y <= 0f) return true;   // hanya ganti shader, ukuran tetap
            Vector3 size = meshRenderer.localBounds.size;
            if (size.x <= 1e-5f || size.y <= 1e-5f) return false;
            float k = Mathf.Min(maxSize.x / size.x, maxSize.y / size.y);
            transform.localScale = new Vector3(k, k, baseScale.z);
            return true;
        }
    }
}
