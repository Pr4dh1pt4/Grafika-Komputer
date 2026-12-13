using P11;
using UnityEngine;

namespace FP
{
    /// <summary>
    /// Part GameBot yang tersembunyi (gudang, tumpukan ban, rongsokan). Material Shader Graph SG_EmissionPulse membuat part
    /// berdenyut pelan agar terlihat saat disorot senter. E = ambil -> burst partikel + bunyi, part dicatat di GameBotMission.
    /// </summary>
    public class RobotPartPickup : Interactable
    {
        [SerializeField] int index = 1;
        [SerializeField] GameBotMission mission;
        [SerializeField] ParticleSystem pickupBurst;
        [SerializeField] GameObject model;

        public int Index => index;
        public override string Prompt => "Ambil " + displayName;

        public void Configure(int partIndex, string label, GameBotMission owner, ParticleSystem burst, GameObject visual)
        {
            index = partIndex; displayName = label; mission = owner; pickupBurst = burst; model = visual;
        }

        void Awake()
        {
            if (mission == null) mission = FindAnyObjectByType<GameBotMission>();
        }

        public override void Interact(PlayerInteractor by)
        {
            if (mission == null) return;
            if (pickupBurst != null)
            {
                pickupBurst.transform.SetParent(null, true);    // tetap terlihat walau part disembunyikan
                pickupBurst.Play(true);
            }
            if (FPAudio.Click != null) AudioSource.PlayClipAtPoint(FPAudio.Click, transform.position, 0.9f);
            mission.Collect(index);
            Hide();
        }

        /// <summary>Sembunyikan part (sudah diambil, atau mode demo F7).</summary>
        public void Hide()
        {
            if (model != null) model.SetActive(false);
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            enabled = false;
        }
    }
}
