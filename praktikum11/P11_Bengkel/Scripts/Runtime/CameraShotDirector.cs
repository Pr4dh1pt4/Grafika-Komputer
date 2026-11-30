using System;
using UnityEngine;

namespace P11
{
    /// <summary>
    /// Beberapa sudut kamera untuk memperlihatkan komposisi scene.
    /// Tekan C untuk berpindah: Player -> Shot 1 -> Shot 2 -> ... -> Player.
    /// Setiap shot bisa mengaktifkan objek tambahan, misalnya Volume Depth of Field
    /// yang hanya dipakai pada shot close-up GameBot.
    /// </summary>
    public class CameraShotDirector : MonoBehaviour
    {
        [Serializable]
        public class Shot
        {
            public string label;
            public Camera camera;
            [Tooltip("Aktif hanya saat shot ini dipakai (mis. Volume DOF).")]
            public GameObject enableWhileActive;
        }

        [SerializeField] Camera playerCamera;
        [SerializeField] FirstPersonController player;
        [SerializeField] PlayerInteractor interactor;
        [SerializeField] Shot[] shots = new Shot[0];

        int current = -1;   // -1 = kamera player

        public string CurrentLabel => current < 0 ? "Player (first-person)" : shots[current].label;
        public Camera ActiveCamera => current < 0 ? playerCamera : shots[current].camera;

        public void Configure(Camera playerCam, FirstPersonController fpc, PlayerInteractor inter, Shot[] shotList)
        {
            playerCamera = playerCam;
            player = fpc;
            interactor = inter;
            shots = shotList;
        }

        void Start() { Apply(); }

        void Update()
        {
            if (P11Input.Pressed(P11Key.NextCamera))
            {
                current++;
                if (current >= shots.Length) current = -1;
                Apply();
                P11HUD.Message("Kamera: " + CurrentLabel);
            }
        }

        void Apply()
        {
            bool playerView = current < 0;
            if (playerCamera != null) playerCamera.enabled = playerView;
            if (player != null) player.SetControlEnabled(playerView);
            if (interactor != null) interactor.enabled = playerView;
            for (int i = 0; i < shots.Length; i++)
            {
                bool on = i == current;
                if (shots[i].camera != null) shots[i].camera.enabled = on;
                if (shots[i].enableWhileActive != null) shots[i].enableWhileActive.SetActive(on);
            }
        }
    }
}
