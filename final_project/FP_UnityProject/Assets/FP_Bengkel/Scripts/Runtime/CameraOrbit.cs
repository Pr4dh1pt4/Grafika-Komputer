using UnityEngine;

namespace FP
{
    /// <summary>
    /// Kamera sinematik yang mengorbit sebuah titik (GameBot) selama kamera ini aktif.
    /// Dipakai sebagai salah satu sudut kamera showcase (tombol C) dan untuk video demo.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraOrbit : MonoBehaviour
    {
        [SerializeField] Vector3 target = new Vector3(0f, 0f, 2f);
        [SerializeField, Range(1f, 12f)] float radius = 4.2f;
        [SerializeField, Range(0f, 6f)] float height = 2.1f;
        [SerializeField, Range(0f, 3f)] float lookHeight = 1.25f;
        [SerializeField, Range(-60f, 60f)] float degreesPerSecond = 12f;
        [SerializeField] float angle = 200f;

        Camera cam;

        public void Configure(Vector3 orbitTarget, float orbitRadius, float orbitHeight, float lookAtHeight, float speed, float startAngle)
        {
            target = orbitTarget; radius = orbitRadius; height = orbitHeight;
            lookHeight = lookAtHeight; degreesPerSecond = speed; angle = startAngle;
            Place();
        }

        void Awake() { cam = GetComponent<Camera>(); }

        void LateUpdate()
        {
            if (cam == null || !cam.enabled) return;
            angle += degreesPerSecond * Time.deltaTime;
            Place();
        }

        void Place()
        {
            float a = angle * Mathf.Deg2Rad;
            transform.position = target + new Vector3(Mathf.Sin(a) * radius, height, Mathf.Cos(a) * radius);
            transform.rotation = Quaternion.LookRotation(target + Vector3.up * lookHeight - transform.position, Vector3.up);
        }
    }
}
