using UnityEngine;

namespace FP
{
    /// <summary>Hologram berputar perlahan dan sedikit naik-turun (melayang).</summary>
    public class HologramMotion : MonoBehaviour
    {
        [SerializeField, Range(0f, 120f)] float spinDegreesPerSecond = 25f;
        [SerializeField, Range(0f, 0.2f)] float bobAmplitude = 0.025f;
        [SerializeField, Range(0f, 3f)] float bobFrequency = 0.5f;

        Vector3 basePosition;

        void Awake() { basePosition = transform.localPosition; }

        void Update()
        {
            transform.Rotate(0f, spinDegreesPerSecond * Time.deltaTime, 0f, Space.Self);
            float y = Mathf.Sin(Time.time * bobFrequency * 2f * Mathf.PI) * bobAmplitude;
            transform.localPosition = basePosition + new Vector3(0f, y, 0f);
        }
    }
}
