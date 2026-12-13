using System;
using System.Collections;
using System.Collections.Generic;
using P11;
using UnityEngine;

namespace FP
{
    /// <summary>
    /// Interaksi 5 (Final Project): mengaktifkan GameBot dari konsol aktivasi.
    /// Menghubungkan interaksi pengguna dengan SHADER GRAPH dan VFX:
    ///   - SG_EmissionPulse : pylon, cincin pedestal, layar konsol -> denyut makin cepat,
    ///                        pita energi mengalir (Band Strength), Emission Boost naik
    ///   - SG_HologramScan  : hologram GameBot muncul dengan efek "reveal" (dissolve) bawah -> atas
    ///   - VFX              : ledakan percikan + gelombang kejut + kilatan (burst), percikan
    ///                        busur listrik di puncak pylon makin rapat, partikel naik di hologram
    ///   - Lampu aksen      : point light cyan di pedestal & pylon (real-time)
    ///   - Audio prosedural : power-up / power-down / percikan
    /// </summary>
    public class GameBotActivator : Interactable
    {
        [Header("Konsol")]
        [SerializeField] Transform button;
        [SerializeField] float pressDepth = 0.012f;
        [SerializeField] Renderer[] consoleRenderers = new Renderer[0];
        [SerializeField] AudioSource audioSource;

        [Header("Shader Graph SG_EmissionPulse")]
        [SerializeField] Renderer[] pylonRenderers = new Renderer[0];
        [SerializeField] Renderer pedestalRing;
        [SerializeField, Range(1f, 6f)] float activeSpeedMultiplier = 3.5f;
        [SerializeField, Range(0f, 4f)] float activeBandStrength = 2.5f;
        [SerializeField, Range(1f, 8f)] float activeBoost = 2.2f;

        [Header("Shader Graph SG_HologramScan")]
        [SerializeField] GameObject hologram;
        [SerializeField] Renderer hologramRenderer;
        [SerializeField, Range(0.2f, 4f)] float revealDuration = 1.4f;

        [Header("GameBot")]
        [SerializeField] Renderer gameBotRenderer;
        [SerializeField, Range(1f, 6f)] float gameBotEmissionBoost = 2.5f;
        [Tooltip("Pengali emission GameBot saat standby (mata redup).")]
        [SerializeField, Range(0f, 1f)] float gameBotIdleEmission = 0.3f;

        [Header("VFX")]
        [SerializeField] ParticleSystem activationBurst;
        [SerializeField] ParticleSystem[] pylonArcs = new ParticleSystem[0];
        [SerializeField, Range(1f, 12f)] float arcRateActive = 6f;
        [SerializeField] ParticleSystem holoSparkle;

        [Header("Lampu aksen (Realtime)")]
        [SerializeField] Light pedestalLight;
        [SerializeField] float pedestalLightOn = 3f;
        [SerializeField] Light[] pylonLights = new Light[0];
        [SerializeField] float pylonLightIdle = 0.6f;
        [SerializeField] float pylonLightActive = 2.2f;

        [Header("Misi part (opsional)")]
        [Tooltip("Bila diisi, GameBot baru bisa diaktifkan setelah semua part terpasang & kalibrasi berhasil.")]
        [SerializeField] GameBotMission mission;

        static readonly int PulseSpeedId = Shader.PropertyToID("_PulseSpeed");
        static readonly int BandStrengthId = Shader.PropertyToID("_BandStrength");
        static readonly int BoostId = Shader.PropertyToID("_EmissionBoost");
        static readonly int RevealId = Shader.PropertyToID("_Reveal");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        class Pulse
        {
            public Material m;
            public float speed, band, boost;
        }

        readonly List<Pulse> energy = new List<Pulse>();     // pylon + cincin pedestal
        readonly List<Pulse> screens = new List<Pulse>();    // layar & tombol konsol
        readonly List<Material> holoMaterials = new List<Material>();
        Material gameBotMaterial;
        Color gameBotEmission;
        Vector3 buttonRest;
        float[] arcRates = new float[0];
        bool active, busy;

        public bool IsActive => active;
        public bool IsBusy => busy;

        public override string Prompt => busy ? "Memproses..." : (active ? "Matikan GameBot" :
            (mission != null && !mission.IsComplete ? mission.ConsolePrompt : "Aktifkan GameBot"));

        public void SetMission(GameBotMission m) { mission = m; }

        /// <summary>Dipanggil GameBotMission setelah kalibrasi berhasil.</summary>
        public void ActivateNow()
        {
            if (!busy && !active) StartCoroutine(Activate());
        }

        /// <summary>Benchmark / screenshot otomatis: lewati misi lalu aktifkan.</summary>
        public void ForceActivate()
        {
            if (mission != null) mission.ForceComplete();
            ActivateNow();
        }

        public void Configure(Transform buttonTransform, Renderer[] console, AudioSource audio, Renderer[] pylons, Renderer ring,
                              GameObject holo, Renderer holoRenderer, Renderer gameBot, ParticleSystem burst,
                              ParticleSystem[] arcs, ParticleSystem sparkle, Light pedLight, Light[] pyLights)
        {
            displayName = "Konsol aktivasi";
            button = buttonTransform; consoleRenderers = console; audioSource = audio; pylonRenderers = pylons;
            pedestalRing = ring; hologram = holo; hologramRenderer = holoRenderer; gameBotRenderer = gameBot;
            activationBurst = burst; pylonArcs = arcs; holoSparkle = sparkle; pedestalLight = pedLight; pylonLights = pyLights;
        }

        void Awake()
        {
            foreach (var r in pylonRenderers) Collect(r, energy);
            Collect(pedestalRing, energy);
            foreach (var r in consoleRenderers) Collect(r, screens);
            if (hologramRenderer != null)
                foreach (var m in hologramRenderer.materials)
                    if (m.HasProperty(RevealId)) holoMaterials.Add(m);
            if (gameBotRenderer != null)
            {
                gameBotMaterial = gameBotRenderer.material;
                if (gameBotMaterial.HasProperty(EmissionColorId)) gameBotEmission = gameBotMaterial.GetColor(EmissionColorId);
                if (gameBotEmission.maxColorComponent <= 0f) gameBotEmission = new Color(2f, 2f, 2f, 1f);
                gameBotMaterial.EnableKeyword("_EMISSION");   // varian disiapkan FPAssets (M_GameBot_PBR)
                SetGameBotGlow(0f);
            }
            if (button != null) buttonRest = button.localPosition;
            arcRates = new float[pylonArcs.Length];
            for (int i = 0; i < pylonArcs.Length; i++)
                if (pylonArcs[i] != null) arcRates[i] = pylonArcs[i].emission.rateOverTimeMultiplier;
            SetEnergy(0f);
            SetReveal(0f);
            if (hologram != null) hologram.SetActive(false);
            if (pedestalLight != null) pedestalLight.intensity = 0f;
        }

        static void Collect(Renderer r, List<Pulse> into)
        {
            if (r == null) return;
            foreach (var m in r.materials)   // salinan material per renderer (nilai aset tidak berubah)
            {
                if (!m.HasProperty(PulseSpeedId)) continue;
                into.Add(new Pulse
                {
                    m = m,
                    speed = m.GetFloat(PulseSpeedId),
                    band = m.HasProperty(BandStrengthId) ? m.GetFloat(BandStrengthId) : 0f,
                    boost = m.HasProperty(BoostId) ? m.GetFloat(BoostId) : 1f,
                });
            }
        }

        public override void Interact(PlayerInteractor by)
        {
            if (busy) return;
            if (!active && mission != null && !mission.IsComplete) { mission.HandleConsole(); return; }
            StartCoroutine(active ? Deactivate() : Activate());
        }

        IEnumerator Activate()
        {
            busy = true;
            active = true;
            Play(FPAudio.Click, 0.8f);
            StartCoroutine(PressButton());
            Play(FPAudio.PowerUp, 1f);
            P11HUD.Message("Mengaktifkan GameBot...");
            yield return Ramp(1.0f, SetEnergy);

            // puncak: burst VFX + kilatan cahaya + GameBot menyala
            if (activationBurst != null) activationBurst.Play(true);
            Play(FPAudio.Zap, 1f);
            StartCoroutine(FlashPedestalLight());
            SetGameBotGlow(1f);
            if (hologram != null) hologram.SetActive(true);
            if (holoSparkle != null) holoSparkle.Play(true);
            yield return Ramp(revealDuration, SetReveal);
            P11HUD.Message("GameBot AKTIF - hologram menyala");
            busy = false;
        }

        IEnumerator Deactivate()
        {
            busy = true;
            active = false;
            Play(FPAudio.Click, 0.8f);
            StartCoroutine(PressButton());
            Play(FPAudio.PowerDown, 1f);
            if (holoSparkle != null) holoSparkle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            yield return Ramp(0.8f, t => SetReveal(1f - t));
            if (hologram != null) hologram.SetActive(false);
            SetGameBotGlow(0f);
            if (pedestalLight != null) pedestalLight.intensity = 0f;
            yield return Ramp(0.8f, t => SetEnergy(1f - t));
            P11HUD.Message("GameBot standby");
            busy = false;
        }

        // ------------------------------------------------------------------ efek
        void SetEnergy(float t)
        {
            foreach (var p in energy) Blend(p, t, activeSpeedMultiplier, activeBandStrength, activeBoost);
            foreach (var p in screens) Blend(p, t, 2f, p.band, 1.8f);
            for (int i = 0; i < pylonArcs.Length; i++)
            {
                if (pylonArcs[i] == null) continue;
                var em = pylonArcs[i].emission;
                em.rateOverTimeMultiplier = arcRates[i] * Mathf.Lerp(1f, arcRateActive, t);
            }
            foreach (var l in pylonLights)
                if (l != null) l.intensity = Mathf.Lerp(pylonLightIdle, pylonLightActive, t);
        }

        static void Blend(Pulse p, float t, float speedMul, float band, float boost)
        {
            p.m.SetFloat(PulseSpeedId, Mathf.Lerp(p.speed, p.speed * speedMul, t));
            if (p.m.HasProperty(BandStrengthId)) p.m.SetFloat(BandStrengthId, Mathf.Lerp(p.band, band, t));
            if (p.m.HasProperty(BoostId)) p.m.SetFloat(BoostId, Mathf.Lerp(p.boost, boost, t));
        }

        void SetReveal(float t)
        {
            foreach (var m in holoMaterials) m.SetFloat(RevealId, Mathf.SmoothStep(0f, 1f, t));
        }

        void SetGameBotGlow(float t)
        {
            if (gameBotMaterial == null) return;
            gameBotMaterial.SetColor(EmissionColorId, gameBotEmission * Mathf.Lerp(gameBotIdleEmission, gameBotEmissionBoost, t));
        }

        IEnumerator FlashPedestalLight()
        {
            if (pedestalLight == null) yield break;
            yield return Ramp(0.12f, t => pedestalLight.intensity = Mathf.Lerp(0f, pedestalLightOn * 2.5f, t));
            yield return Ramp(0.6f, t => pedestalLight.intensity = Mathf.Lerp(pedestalLightOn * 2.5f, pedestalLightOn, t));
        }

        IEnumerator PressButton()
        {
            if (button == null) yield break;
            Vector3 down = buttonRest + button.localRotation * Vector3.down * pressDepth;
            yield return Ramp(0.08f, t => button.localPosition = Vector3.Lerp(buttonRest, down, t));
            yield return Ramp(0.18f, t => button.localPosition = Vector3.Lerp(down, buttonRest, t));
        }

        static IEnumerator Ramp(float duration, Action<float> apply)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                apply(t / duration);
                yield return null;
            }
            apply(1f);
        }

        void Play(AudioClip clip, float volume)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip, volume);
        }
    }
}
