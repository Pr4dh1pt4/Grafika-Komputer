// FPVfx.cs - Final Project: membuat prefab Particle System (VFX) lewat script.
//
//   Ambient / continuous:
//     P_VFX_DustMotes    debu melayang di seluruh aula (siang hangat, malam kebiruan)
//     P_VFX_DustBeam     debu lebih rapat di berkas cahaya jendela (hanya siang)
//     P_VFX_PylonArcs    percikan busur listrik di puncak pylon (makin rapat saat GameBot aktif)
//     P_VFX_HoloSparkle  partikel cahaya naik di kolom hologram (saat hologram menyala)
//   Event / burst:
//     P_VFX_ActivationBurst  ledakan percikan (memantul di lantai) + gelombang kejut + kilatan,
//                            diputar saat GameBot diaktifkan dari konsol.

using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FP.EditorTools
{
    public static class FPVfx
    {
        public static GameObject Prefab(string name) => FPAssets.Prefab(name);

        public static void CreateAllPrefabs()
        {
            Save(DustMotes());
            Save(DustBeam());
            Save(PylonArcs());
            Save(HoloSparkle());
            Save(ActivationBurst());
        }

        static void Save(GameObject go)
        {
            PrefabUtility.SaveAsPrefabAsset(go, FPAssets.PrefabDir + "/" + go.name + ".prefab");
            Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------------ helper
        static ParticleSystem Create(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return ps;
        }

        static Gradient Fade(Color a, Color b, float fadeIn, float fadeOut)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeIn), new GradientAlphaKey(1f, 1f - fadeOut), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        static void ColorOverLife(ParticleSystem ps, Gradient g)
        {
            var c = ps.colorOverLifetime;
            c.enabled = true;
            c.color = new ParticleSystem.MinMaxGradient(g);
        }

        static void SizeOverLife(ParticleSystem ps, float start, float end)
        {
            var s = ps.sizeOverLifetime;
            s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, start, 1f, end));
        }

        // ------------------------------------------------------------------ ambient
        static GameObject DustMotes()
        {
            var ps = Create("P_VFX_DustMotes");
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(14f, 20f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.022f);
            main.startColor = Color.white;
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            var em = ps.emission;
            em.rateOverTime = 30f;
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(13f, 3.8f, 9f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.05f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            ColorOverLife(ps, Fade(Color.white, Color.white, 0.15f, 0.2f));
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = FPAssets.Mat("M_FX_Dust");
            return ps.gameObject;
        }

        static GameObject DustBeam()
        {
            var ps = Create("P_VFX_DustBeam");
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 12f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.005f, 0.03f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.025f);
            main.maxParticles = 220;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 18f;
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(1.6f, 1.8f, 1.8f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.05f;
            noise.frequency = 0.3f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            ColorOverLife(ps, Fade(Color.white, Color.white, 0.2f, 0.25f));
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = FPAssets.Mat("M_FX_Dust");
            return ps.gameObject;
        }

        static GameObject PylonArcs()
        {
            var ps = Create("P_VFX_PylonArcs");
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            main.gravityModifier = -0.1f;
            main.maxParticles = 150;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            var em = ps.emission;
            em.rateOverTime = 10f;
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.14f;
            sh.radiusThickness = 0f;                          // dari permukaan orb
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 3f;                             // gerak zig-zag seperti busur listrik
            noise.quality = ParticleSystemNoiseQuality.Low;
            ColorOverLife(ps, Fade(Color.white, new Color(0.6f, 0.9f, 1f), 0.05f, 0.5f));
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.06f;
            r.lengthScale = 1.5f;
            r.sharedMaterial = FPAssets.Mat("M_FX_Arc");
            return ps.gameObject;
        }

        static GameObject HoloSparkle()
        {
            var ps = Create("P_VFX_HoloSparkle");
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;                          // dinyalakan GameBotActivator
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            main.maxParticles = 150;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 35f;
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 4f;
            sh.radius = 0.28f;
            sh.rotation = new Vector3(-90f, 0f, 0f);           // kerucut menghadap ke atas
            ColorOverLife(ps, Fade(Color.white, Color.white, 0.2f, 0.4f));
            SizeOverLife(ps, 1f, 0.4f);
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = FPAssets.Mat("M_FX_HoloSparkle");
            return ps.gameObject;
        }

        // ------------------------------------------------------------------ burst
        static GameObject ActivationBurst()
        {
            var sparks = Create("P_VFX_ActivationBurst");
            var main = sparks.main;
            main.loop = false;
            main.duration = 1.5f;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.04f);
            main.gravityModifier = 1.2f;
            main.maxParticles = 300;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = sparks.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 140), new ParticleSystem.Burst(0.12f, 60) });
            var sh = sparks.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 55f;
            sh.radius = 0.9f;
            sh.radiusThickness = 0.1f;                         // dari tepi cincin pedestal
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.6f, 0.2f), 0.35f), new GradientColorKey(new Color(0.3f, 0.8f, 1f), 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            ColorOverLife(sparks, g);
            SizeOverLife(sparks, 1f, 0.3f);
            // memantul di lantai (collision plane di y = 0 relatif lantai aula)
            var floor = new GameObject("FloorPlane");
            floor.transform.SetParent(sparks.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.18f, 0f);
            var col = sparks.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.Planes;
            col.SetPlane(0, floor.transform);
            col.bounce = 0.35f;
            col.dampen = 0.3f;
            col.lifetimeLoss = 0.2f;
            var r = sparks.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.04f;
            r.lengthScale = 1.2f;
            r.sharedMaterial = FPAssets.Mat("M_FX_Spark");

            // gelombang kejut melingkar di lantai
            var ring = Create("Shockwave", sparks.transform);
            var rm = ring.main;
            rm.loop = false;
            rm.duration = 1f;
            rm.playOnAwake = false;
            rm.startLifetime = 0.7f;
            rm.startSpeed = 0f;
            rm.startSize = 6f;
            rm.maxParticles = 2;
            rm.simulationSpace = ParticleSystemSimulationSpace.World;
            var rem = ring.emission;
            rem.rateOverTime = 0f;
            rem.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var rsh = ring.shape;
            rsh.enabled = false;
            SizeOverLife(ring, 0.08f, 1f);
            ColorOverLife(ring, Fade(Color.white, Color.white, 0.02f, 0.9f));
            var rr = ring.GetComponent<ParticleSystemRenderer>();
            rr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            rr.sharedMaterial = FPAssets.Mat("M_FX_Ring");
            ring.transform.localPosition = new Vector3(0f, -0.015f, 0f);   // tepat di atas permukaan pedestal (y 0.15)

            // kilatan cahaya singkat
            var flash = Create("Flash", sparks.transform);
            var fm = flash.main;
            fm.loop = false;
            fm.duration = 0.5f;
            fm.playOnAwake = false;
            fm.startLifetime = 0.35f;
            fm.startSpeed = 0f;
            fm.startSize = 3.5f;
            fm.maxParticles = 2;
            var fem = flash.emission;
            fem.rateOverTime = 0f;
            fem.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var fsh = flash.shape;
            fsh.enabled = false;
            ColorOverLife(flash, Fade(Color.white, Color.white, 0.05f, 0.9f));
            flash.GetComponent<ParticleSystemRenderer>().sharedMaterial = FPAssets.Mat("M_FX_Flash");
            flash.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            return sparks.gameObject;
        }
    }
}
