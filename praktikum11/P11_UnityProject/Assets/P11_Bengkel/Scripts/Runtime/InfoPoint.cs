using UnityEngine;

namespace P11
{
    /// <summary>
    /// Interaksi 3: menampilkan panel informasi objek (nama, asal aset, material).
    /// Panel tertutup jika E ditekan lagi atau player menjauh.
    /// </summary>
    public class InfoPoint : Interactable
    {
        [SerializeField] string title = "Objek";
        [SerializeField, TextArea(3, 10)] string body = "";

        public override string Prompt => P11HUD.IsShowingInfo(this) ? "Tutup info " + title : "Lihat info " + title;

        public void Configure(string infoTitle, string infoBody)
        {
            title = infoTitle;
            displayName = infoTitle;
            body = infoBody;
        }

        public override void Interact(PlayerInteractor by)
        {
            P11HUD.ToggleInfo(this, title, body);
        }
    }
}
