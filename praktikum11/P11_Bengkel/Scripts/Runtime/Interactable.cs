using UnityEngine;

namespace P11
{
    /// <summary>
    /// Dasar semua objek yang bisa diinteraksi dengan tombol E.
    /// Objek wajib punya Collider (pada dirinya atau anaknya) agar terkena raycast.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        [SerializeField] protected string displayName = "Objek";

        public string DisplayName => displayName;

        /// <summary>Teks petunjuk, contoh "Nyalakan lampu".</summary>
        public virtual string Prompt => "Interaksi " + displayName;

        public abstract void Interact(PlayerInteractor by);

        public void SetDisplayName(string value)
        {
            displayName = value;
        }
    }
}
