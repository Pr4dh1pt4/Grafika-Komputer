using UnityEngine;

namespace P11
{
    /// <summary>
    /// Animasi jalan prosedural untuk avatar player (tanpa Animator / file animasi):
    /// kaki dan lengan berayun berlawanan, tubuh sedikit naik-turun. Amplitudo dan frekuensi
    /// mengikuti kecepatan horizontal dari FirstPersonController, sehingga lari terlihat lebih cepat.
    /// </summary>
    public class PlayerAvatar : MonoBehaviour
    {
        [SerializeField] FirstPersonController controller;
        [SerializeField] Transform body, leftLeg, rightLeg, leftArm, rightArm;
        [Tooltip("Ayunan maksimum kaki (derajat) saat berlari.")]
        [SerializeField, Range(0f, 60f)] float legSwing = 32f;
        [SerializeField, Range(0f, 60f)] float armSwing = 26f;
        [Tooltip("Langkah per meter (frekuensi ayunan mengikuti kecepatan).")]
        [SerializeField, Range(0.2f, 3f)] float stepsPerMeter = 1.1f;
        [SerializeField, Range(0f, 0.1f)] float bob = 0.035f;

        float phase;
        float weight;
        Vector3 bodyBase;

        public void Configure(FirstPersonController fpc, Transform bodyT, Transform legL, Transform legR, Transform armL, Transform armR)
        {
            controller = fpc; body = bodyT; leftLeg = legL; rightLeg = legR; leftArm = armL; rightArm = armR;
        }

        void Awake()
        {
            if (body != null) bodyBase = body.localPosition;
        }

        void Update()
        {
            float speed = controller != null ? controller.HorizontalSpeed : 0f;
            weight = Mathf.MoveTowards(weight, Mathf.Clamp01(speed / 4f), 4f * Time.deltaTime);   // halus saat mulai/berhenti
            phase += speed * stepsPerMeter * Mathf.PI * Time.deltaTime;
            float s = Mathf.Sin(phase) * weight;

            Swing(leftLeg, s * legSwing);
            Swing(rightLeg, -s * legSwing);
            Swing(leftArm, -s * armSwing);
            Swing(rightArm, s * armSwing);
            if (body != null) body.localPosition = bodyBase + Vector3.up * (Mathf.Abs(Mathf.Sin(phase)) * bob * weight);
        }

        static void Swing(Transform t, float angle)
        {
            if (t != null) t.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
