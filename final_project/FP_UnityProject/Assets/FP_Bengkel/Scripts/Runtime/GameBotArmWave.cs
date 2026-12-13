using UnityEngine;

namespace FP
{
    /// <summary>
    /// Lengan GameBot (dipisah dari mesh FBX oleh editor FPMission): saat GameBot AKTIF, lengan kanan terangkat dan
    /// melambai beberapa kali lalu istirahat; lengan kiri berayun pelan. Saat standby kedua lengan turun.
    /// Lengan bukan objek statis, jadi lightmap badan disalin tiap frame agar pencahayaannya sama dengan badan.
    /// </summary>
    public class GameBotArmWave : MonoBehaviour
    {
        [SerializeField] Transform waveArm;      // lengan kanan robot
        [SerializeField] Transform otherArm;
        [SerializeField] float waveSign = 1f;    // arah rotasi (sumbu Z lokal) agar lengan terangkat ke luar
        [SerializeField] Renderer body;
        [SerializeField] Renderer[] armRenderers = new Renderer[0];
        [SerializeField] GameBotActivator activator;

        [SerializeField] float raiseAngle = 135f, waveAmplitude = 22f, waveSpeed = 7f;
        [SerializeField] float waveDuration = 3.2f, restDuration = 3.5f;

        float raise, cycleStart;
        bool wasActive;

        public void Configure(Transform wave, Transform other, float sign, Renderer bodyRenderer, Renderer[] arms, GameBotActivator act)
        {
            waveArm = wave; otherArm = other; waveSign = sign; body = bodyRenderer; armRenderers = arms; activator = act;
        }

        void Start()
        {
            // material instance badan (emission diatur GameBotActivator) dipakai juga oleh lengan
            if (body != null)
                foreach (var r in armRenderers)
                    if (r != null) r.sharedMaterials = body.sharedMaterials;
        }

        void LateUpdate()
        {
            bool active = activator != null && activator.IsActive && !activator.IsBusy;
            if (active && !wasActive) cycleStart = Time.time;
            wasActive = active;

            float t = Time.time - cycleStart;
            float cycle = waveDuration + restDuration;
            bool waving = active && (t % cycle) < waveDuration;
            raise = Mathf.MoveTowards(raise, waving ? 1f : 0f, Time.deltaTime * 1.8f);
            float eased = Mathf.SmoothStep(0f, 1f, raise);

            if (waveArm != null)
            {
                float angle = eased * raiseAngle + eased * Mathf.Sin(Time.time * waveSpeed) * waveAmplitude;
                waveArm.localRotation = Quaternion.Euler(0f, 0f, waveSign * angle);
            }
            if (otherArm != null)
            {
                float idle = active ? Mathf.Sin(Time.time * 1.6f) * 6f : 0f;
                otherArm.localRotation = Quaternion.Euler(idle, 0f, -waveSign * (active ? 8f : 0f));
            }

            // lightmap & probe sama dengan badan
            if (body != null)
                foreach (var r in armRenderers)
                {
                    if (r == null) continue;
                    r.lightmapIndex = body.lightmapIndex;
                    r.lightmapScaleOffset = body.lightmapScaleOffset;
                }
        }
    }
}
