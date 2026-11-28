using System.Collections.Generic;
using UnityEngine;

namespace PirateLegends.World
{
    /// <summary>
    /// Controls dynamic storm ambiance on Isla Tormentaria:
    /// - Sweeping volumetric lighthouse beam
    /// - Animated rotating storm windmill rotors with wind-gust variations
    /// - Rotating brass armillary compass rings & summit storm vortex ring
    /// - Smooth moody storm fog atmosphere transition when inside the island
    /// - Periodic jagged procedural lightning bolts striking coils/pylons/spire with thunder flash light
    /// - Player-following local storm rain & wind streaks
    /// </summary>
    public sealed class TormentariaStormController : MonoBehaviour
    {
        [SerializeField] private Vector3 islandCenter = new Vector3(3400f, 0f, 2600f);
        [SerializeField] private float activeRadius = 1050f;
        [SerializeField] private Transform lighthouseBeamPivot;
        [SerializeField] private float beamRotateSpeed = 24f;
        [SerializeField] private Transform vortexRing;
        [SerializeField] private float vortexRotateSpeed = 16f;
        [SerializeField] private Transform[] windmillRotors;
        [SerializeField] private Transform compassRings;
        [SerializeField] private Light thunderFlashLight;
        [SerializeField] private Vector3[] lightningTargets;
        [SerializeField] private ParticleSystem localRainSystem;

        private readonly List<ActiveBolt> bolts = new List<ActiveBolt>();
        private Material boltMat;
        private float nextStrikeTimer = 1.0f;
        private float flashIntensity;
        private Color baseFogColor;
        private float baseFogDensity;
        private float stormBlend;
        private bool fogCaptured;

        private sealed class ActiveBolt
        {
            public LineRenderer line;
            public float life;
            public float maxLife;
            public float baseWidth;
        }

        public void Configure(
            Vector3 center,
            Transform beamPivot,
            Transform vortex,
            Transform[] rotors,
            Transform rings,
            Light flashLight,
            Vector3[] targets,
            ParticleSystem rainPs)
        {
            islandCenter = center;
            lighthouseBeamPivot = beamPivot;
            vortexRing = vortex;
            windmillRotors = rotors;
            compassRings = rings;
            thunderFlashLight = flashLight;
            lightningTargets = targets;
            localRainSystem = rainPs;
        }

        private void Awake()
        {
            baseFogColor = RenderSettings.fogColor;
            baseFogDensity = RenderSettings.fogDensity;
            fogCaptured = true;

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            boltMat = new Material(shader);
            boltMat.SetColor("_BaseColor", new Color(0.70f, 0.95f, 1f, 1f));
            boltMat.SetColor("_Color", new Color(0.70f, 0.95f, 1f, 1f));
            if (boltMat.HasProperty("_Surface")) boltMat.SetFloat("_Surface", 1f);
            if (boltMat.HasProperty("_Blend")) boltMat.SetFloat("_Blend", 2f);
            boltMat.renderQueue = 3100;

            for (int i = 0; i < 5; i++)
            {
                var go = new GameObject("DynamicLightningBolt_" + i);
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.sharedMaterial = boltMat;
                lr.useWorldSpace = true;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.positionCount = 0;
                lr.enabled = false;
                bolts.Add(new ActiveBolt { line = lr });
            }
        }

        private void OnDestroy()
        {
            if (boltMat) Destroy(boltMat);
            if (fogCaptured && stormBlend > 0.001f)
            {
                RenderSettings.fogColor = baseFogColor;
                RenderSettings.fogDensity = baseFogDensity;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;

            if (lighthouseBeamPivot)
                lighthouseBeamPivot.Rotate(0f, beamRotateSpeed * dt, 0f, Space.Self);

            if (vortexRing)
                vortexRing.Rotate(0f, vortexRotateSpeed * dt, 0f, Space.Self);

            if (compassRings)
                compassRings.Rotate(11f * dt, 22f * dt, 7f * dt, Space.Self);

            // Spin all storm windmills smoothly with realistic wind gust variations
            if (windmillRotors != null)
            {
                float windGust = 1.0f + 0.32f * Mathf.Sin(t * 0.75f) + 0.16f * Mathf.Sin(t * 1.9f);
                for (int i = 0; i < windmillRotors.Length; i++)
                {
                    var rotor = windmillRotors[i];
                    if (!rotor) continue;
                    float speed = (46f + (i % 3) * 8f) * windGust;
                    rotor.Rotate(0f, 0f, -speed * dt, Space.Self);
                }
            }

            // Check if camera is within Isla Tormentaria range
            var cam = Camera.main;
            bool inIsland = false;
            Vector3 camPos = Vector3.zero;
            if (cam)
            {
                camPos = cam.transform.position;
                float dist2D = Vector2.Distance(new Vector2(camPos.x, camPos.z), new Vector2(islandCenter.x, islandCenter.z));
                inIsland = dist2D < activeRadius;
            }

            // Smooth moody storm fog transition when entering/exiting Isla Tormentaria
            float targetBlend = inIsland ? 1f : 0f;
            if (!Mathf.Approximately(stormBlend, targetBlend))
            {
                stormBlend = Mathf.MoveTowards(stormBlend, targetBlend, dt * 0.85f);
                Color stormFog = new Color(0.24f, 0.34f, 0.44f);
                RenderSettings.fogColor = Color.Lerp(baseFogColor, stormFog, stormBlend);
                RenderSettings.fogDensity = Mathf.Lerp(baseFogDensity, 0.0024f, stormBlend);
            }

            // Follow camera with local dense storm rain when on Isla Tormentaria
            if (localRainSystem)
            {
                if (inIsland)
                {
                    localRainSystem.transform.position = camPos + new Vector3(0f, 34f, 0f);
                    if (!localRainSystem.isPlaying) localRainSystem.Play();
                }
                else if (localRainSystem.isPlaying)
                {
                    localRainSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }

            // Decay thunder flash light
            if (thunderFlashLight)
            {
                if (flashIntensity > 0.01f)
                {
                    flashIntensity = Mathf.MoveTowards(flashIntensity, 0f, dt * 110f);
                    thunderFlashLight.intensity = flashIntensity;
                    thunderFlashLight.enabled = flashIntensity > 0.1f;
                }
                else
                {
                    thunderFlashLight.enabled = false;
                }
            }

            // Update active lightning bolts
            for (int i = 0; i < bolts.Count; i++)
            {
                var b = bolts[i];
                if (!b.line || !b.line.enabled) continue;
                b.life -= dt;
                if (b.life <= 0f)
                {
                    b.line.enabled = false;
                    continue;
                }
                float frac = Mathf.Clamp01(b.life / b.maxLife);
                float flicker = 0.65f + 0.35f * Mathf.Sin(t * 75f + i * 2.1f);
                b.line.startWidth = b.baseWidth * frac * flicker;
                b.line.endWidth = b.baseWidth * 0.25f * frac * flicker;
            }

            // Spawn new lightning strike periodically when player is on/near the island
            if (inIsland && lightningTargets != null && lightningTargets.Length > 0)
            {
                nextStrikeTimer -= dt;
                if (nextStrikeTimer <= 0f)
                {
                    nextStrikeTimer = Random.Range(1.1f, 3.2f);
                    TriggerStrike();
                }
            }
        }

        private void TriggerStrike()
        {
            ActiveBolt slot = null;
            for (int i = 0; i < bolts.Count; i++)
            {
                if (bolts[i].line && !bolts[i].line.enabled) { slot = bolts[i]; break; }
            }
            if (slot == null) slot = bolts[0];

            Vector3 target = lightningTargets[Random.Range(0, lightningTargets.Length)];
            Vector3 start = target + new Vector3(Random.Range(-28f, 28f), Random.Range(130f, 185f), Random.Range(-28f, 28f));

            const int segments = 14;
            slot.line.positionCount = segments + 1;
            for (int s = 0; s <= segments; s++)
            {
                float frac = s / (float)segments;
                Vector3 p = Vector3.Lerp(start, target, frac);
                if (s > 0 && s < segments)
                {
                    float jitter = (1f - Mathf.Abs(frac - 0.5f) * 1.4f) * 9.5f;
                    p += new Vector3(Random.Range(-jitter, jitter), Random.Range(-jitter * 0.25f, jitter * 0.25f), Random.Range(-jitter, jitter));
                }
                slot.line.SetPosition(s, p);
            }

            slot.baseWidth = Random.Range(1.2f, 2.5f);
            slot.maxLife = Random.Range(0.18f, 0.36f);
            slot.life = slot.maxLife;
            slot.line.startWidth = slot.baseWidth;
            slot.line.endWidth = slot.baseWidth * 0.25f;
            slot.line.enabled = true;

            if (thunderFlashLight)
            {
                thunderFlashLight.transform.position = target + Vector3.up * 26f;
                flashIntensity = Random.Range(45f, 72f);
                thunderFlashLight.intensity = flashIntensity;
                thunderFlashLight.enabled = true;
            }
        }
    }
}
