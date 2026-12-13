using System.Collections;
using P11;
using UnityEngine;
using UnityEngine.Rendering;

namespace FP
{
    /// <summary>
    /// Dua kondisi pencahayaan pada lingkungan yang SAMA, diganti saat aplikasi berjalan
    /// (tombol N atau panel di dinding). Mengatur:
    ///   main light (Sun / Moon), skybox, ambient, fog, reflection intensity,
    ///   Global Volume Day / Night (bobot), lampu bengkel & neon (default per suasana),
    ///   berkas cahaya jendela, warna debu partikel, dan data bake lewat LightingScenarioSwitcher.
    ///
    /// Teknik per lampu (sesuai catatan tugas: lampu real-time tidak mengubah lightmap):
    ///   Sun / Moon         : Mixed (Baked Indirect) -> cahaya langsung real-time, pantulan dari
    ///                        lightmap skenario masing-masing (ditukar oleh switcher).
    ///   Lampu gantung, neon,
    ///   lampu aksen        : Realtime -> boleh dinyalakan/dimatikan/diubah warnanya kapan saja
    ///                        tanpa meninggalkan "sisa cahaya" di lightmap.
    ///   Area light gudang  : Baked -> paling ringan, tidak pernah berubah.
    /// </summary>
    public class DayNightController : MonoBehaviour
    {
        [Header("Main light")]
        [SerializeField] Light sun;
        [SerializeField] Light moon;

        [Header("Lingkungan")]
        [SerializeField] Material daySkybox;
        [SerializeField] Material nightSkybox;
        [SerializeField] float dayAmbientIntensity = 1.3f;
        // ambient malam dinaikkan: sudut ruangan yang tidak terkena lampu tetap terbaca (tidak hitam pekat)
        [SerializeField] Color nightAmbientSky = new Color(0.13f, 0.15f, 0.24f);
        [SerializeField] Color nightAmbientEquator = new Color(0.075f, 0.08f, 0.105f);
        [SerializeField] Color nightAmbientGround = new Color(0.03f, 0.03f, 0.035f);
        [SerializeField] float dayReflectionIntensity = 1.0f;
        [SerializeField] float nightReflectionIntensity = 0.45f;
        [SerializeField] Color nightFogColor = new Color(0.03f, 0.04f, 0.07f);
        [SerializeField] float nightFogDensity = 0.015f;
        [Tooltip("Kabut tipis siang: latar luar memudar ke horizon (aula 14 m hampir tidak terpengaruh).")]
        [SerializeField] Color dayFogColor = new Color(0.72f, 0.8f, 0.9f);
        [SerializeField, Range(0f, 0.05f)] float dayFogDensity = 0.004f;

        [Header("Post-processing (Global Volume)")]
        [SerializeField] Volume dayVolume;
        [SerializeField] Volume nightVolume;

        [Header("Objek yang mengikuti suasana")]
        [SerializeField] LightSwitch workshopLamps;
        [Tooltip("Saklar lain yang default-nya mengikuti suasana: mati di Siang, menyala di Malam (lampu plafon, gudang).")]
        [SerializeField] LightSwitch[] nightSwitches = new LightSwitch[0];
        [SerializeField] Light neonLight;
        [SerializeField] float neonDayIntensity = 1.2f;
        [SerializeField] float neonNightIntensity = 2.5f;
        [SerializeField] Renderer[] dayOnlyRenderers = new Renderer[0];     // berkas cahaya jendela
        [Tooltip("Lampu yang hanya aktif di Siang (skylight jendela, Baked). Diaktifkan saat bake Day saja.")]
        [SerializeField] Light[] dayOnlyLights = new Light[0];
        [Tooltip("Objek yang hanya aktif di Malam (lampu taman, halo).")]
        [SerializeField] GameObject[] nightOnlyObjects = new GameObject[0];
        [SerializeField] ParticleSystemRenderer[] dust = new ParticleSystemRenderer[0];
        [SerializeField, ColorUsage(true, true)] Color dustDayTint = new Color(1.0f, 0.92f, 0.78f, 0.55f);
        [SerializeField, ColorUsage(true, true)] Color dustNightTint = new Color(0.55f, 0.7f, 1.0f, 0.22f);

        [Header("Baked lighting")]
        [SerializeField] LightingScenarioSwitcher scenarios;
        [SerializeField] int dayScenario = 0;
        [SerializeField] int nightScenario = 1;

        [Header("Transisi")]
        [SerializeField] bool startAtNight = false;
        [SerializeField, Range(0f, 1f)] float fadeOut = 0.25f;
        [SerializeField, Range(0f, 1f)] float fadeIn = 0.35f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        bool isNight;
        bool busy;

        public bool IsNight => isNight;
        public bool IsBusy => busy;
        public string Label => isNight ? "Malam (Night)" : "Siang (Day)";
        public bool HasBakedData => scenarios != null && scenarios.HasBakedData(dayScenario) && scenarios.HasBakedData(nightScenario);

        public void Configure(Light sunLight, Light moonLight, Material daySky, Material nightSky, Volume dayVol, Volume nightVol,
                              LightSwitch lamps, Light neon, Renderer[] dayOnly, ParticleSystemRenderer[] dustRenderers,
                              LightingScenarioSwitcher switcher)
        {
            sun = sunLight; moon = moonLight; daySkybox = daySky; nightSkybox = nightSky;
            dayVolume = dayVol; nightVolume = nightVol; workshopLamps = lamps; neonLight = neon;
            dayOnlyRenderers = dayOnly; dust = dustRenderers; scenarios = switcher;
        }

        public void SetDayOnlyLights(Light[] lights)
        {
            dayOnlyLights = lights;
        }

        public void SetNightOnlyObjects(GameObject[] objects)
        {
            nightOnlyObjects = objects;
        }

        public void SetNightSwitches(LightSwitch[] switches)
        {
            nightSwitches = switches;
        }

        void Start()
        {
            ApplyState(startAtNight, true);
        }

        public void Toggle()
        {
            if (!busy) StartCoroutine(SwitchRoutine(!isNight));
        }

        public void SetNight(bool night)
        {
            if (!busy && night != isNight) StartCoroutine(SwitchRoutine(night));
        }

        IEnumerator SwitchRoutine(bool night)
        {
            busy = true;
            yield return ScreenFader.FadeTo(1f, fadeOut);
            ApplyState(night, true);
            yield return null;   // satu frame dengan data baru sebelum layar terang lagi
            yield return ScreenFader.FadeTo(0f, fadeIn);
            P11HUD.Message("Suasana: " + Label + (HasBakedData ? "" : "  (lightmap belum di-bake)"));
            busy = false;
        }

        /// <summary>
        /// Terapkan seluruh setelan suasana secara langsung. Juga dipakai editor tool sebelum bake
        /// (includeBakedData = false) agar setiap skenario di-bake dengan lampu & langit yang benar.
        /// </summary>
        public void ApplyState(bool night, bool includeBakedData)
        {
            isNight = night;
            if (sun != null) sun.enabled = !night;
            if (moon != null) moon.enabled = night;
            RenderSettings.sun = night ? moon : sun;
            RenderSettings.skybox = night ? nightSkybox : daySkybox;
            if (night)
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = nightAmbientSky;
                RenderSettings.ambientEquatorColor = nightAmbientEquator;
                RenderSettings.ambientGroundColor = nightAmbientGround;
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = nightFogColor;
                RenderSettings.fogDensity = nightFogDensity;
            }
            else
            {
                RenderSettings.ambientMode = AmbientMode.Skybox;
                RenderSettings.ambientIntensity = dayAmbientIntensity;
                RenderSettings.fog = dayFogDensity > 0f;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = dayFogColor;
                RenderSettings.fogDensity = dayFogDensity;
            }
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = night ? nightReflectionIntensity : dayReflectionIntensity;

            if (dayVolume != null) dayVolume.weight = night ? 0f : 1f;
            if (nightVolume != null) nightVolume.weight = night ? 1f : 0f;

            // lampu bengkel: default mati di siang hari, menyala di malam hari (tetap bisa diubah lewat saklar)
            if (workshopLamps != null && workshopLamps.IsOn != night) workshopLamps.Interact(null);
            if (nightSwitches != null)
                foreach (var s in nightSwitches)
                    if (s != null && s.IsOn != night) s.Interact(null);
            if (neonLight != null) neonLight.intensity = night ? neonNightIntensity : neonDayIntensity;
            foreach (var r in dayOnlyRenderers)
                if (r != null) r.enabled = !night;
            if (nightOnlyObjects != null)
                foreach (var g in nightOnlyObjects)
                    if (g != null) g.SetActive(night);
            if (dayOnlyLights != null)
                foreach (var l in dayOnlyLights)
                    if (l != null) l.enabled = !night;
            if (Application.isPlaying)
            {
                foreach (var d in dust)
                    if (d != null && d.material.HasProperty(BaseColorId))
                        d.material.SetColor(BaseColorId, night ? dustNightTint : dustDayTint);
            }

            bool baked = includeBakedData && scenarios != null && scenarios.Apply(night ? nightScenario : dayScenario);
            // belum di-bake: hitung ulang ambient dari skybox agar tetap masuk akal
            if (!baked && Application.isPlaying) DynamicGI.UpdateEnvironment();
        }
    }
}
