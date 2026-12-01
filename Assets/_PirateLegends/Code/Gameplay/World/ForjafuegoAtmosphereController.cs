using UnityEngine;

namespace PirateLegends.World
{
    /// <summary>
    /// AAA Volcanic Forge Atmosphere & Live Eruption Controller for Isla Forjafuego:
    /// - Smooth warm amber-ash atmospheric fog & subtle sunset-forge ambient lighting when on Forjafuego (restores on exit!)
    /// - Camera-following HDR glowing embers, falling charred volcanic ash & 4x4 volumetric heat-steam (strict TwoConstants -> 0 warnings)
    /// - Periodic COLOSSAL VOLCANO CALDERA ERUPTIONS (4x4 Voronoi fire plumes, towering 4x4 volcanic smoke, arcing lava bombs & magma sky flash!)
    /// - Periodic LAVA VENT MAGMA GEYSERS with Screen-Space Heat Distortion waves across the island
    /// - Natural thermal flicker on forge & lava beacon lights
    /// </summary>
    public sealed class ForjafuegoAtmosphereController : MonoBehaviour
    {
        [SerializeField] private Vector3 islandCenter;
        [SerializeField] private float activeRadius = 920f;
        [SerializeField] private Vector3 volcanoCraterPos;
        [SerializeField] private Vector3[] lavaVentPositions;
        [SerializeField] private Light volcanoFlashLight;
        [SerializeField] private Light[] flickeringForgeLights;

        private Material proFireFlipMat;
        private Material proSmokeFlipMat;
        private Material proHeatDistortMat;
        private Mesh cachedQuadMesh;

        private ParticleSystem emberPs;
        private ParticleSystem ashMistPs;

        private Color defaultFogColor;
        private float defaultFogDensity;
        private Color defaultAmbientColor;
        private bool capturedDefaults;
        private float blend;

        private float nextEruptionTimer = 1.5f;
        private float nextGeyserTimer = 2.0f;
        private float eruptionFlash;
        private float[] baseLightIntensities;

        public void Configure(
            Vector3 center, float radius,
            Vector3 craterPos, Vector3[] vents,
            Light craterFlash, Light[] forgeLights)
        {
            islandCenter = center;
            activeRadius = radius;
            volcanoCraterPos = craterPos;
            lavaVentPositions = vents;
            volcanoFlashLight = craterFlash;
            flickeringForgeLights = forgeLights;
        }

        private void Start()
        {
            proFireFlipMat    = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_FireFlipbook");
            proSmokeFlipMat   = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_SmokeFlipbook");
            proHeatDistortMat = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_HeatDistortion");

            defaultFogColor = RenderSettings.fogColor;
            defaultFogDensity = RenderSettings.fogDensity;
            defaultAmbientColor = RenderSettings.ambientLight;
            capturedDefaults = true;

            if (flickeringForgeLights != null && flickeringForgeLights.Length > 0)
            {
                baseLightIntensities = new float[flickeringForgeLights.Length];
                for (int i = 0; i < flickeringForgeLights.Length; i++)
                    baseLightIntensities[i] = flickeringForgeLights[i] ? flickeringForgeLights[i].intensity : 16f;
            }

            BuildCameraVolcanicAtmosphere();
        }

        private static void EnableFlipbook4x4(ParticleSystem ps)
        {
            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.mode = ParticleSystemAnimationMode.Grid;
            tsa.numTilesX = 4;
            tsa.numTilesY = 4;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
            tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 1f);
            tsa.cycleCount = 1;
        }

        private void BuildCameraVolcanicAtmosphere()
        {
            // 1. Rising HDR Glowing Forge Embers & Floating Volcanic Cinders around player
            var eGo = new GameObject("VFX_Forjafuego_ProEmbers");
            eGo.transform.SetParent(transform, false);
            emberPs = eGo.AddComponent<ParticleSystem>();
            var em = emberPs.main;
            em.loop = true; em.playOnAwake = false; em.simulationSpace = ParticleSystemSimulationSpace.World;
            em.startLifetime = new ParticleSystem.MinMaxCurve(2.8f, 5.2f);
            em.startSpeed    = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
            em.startSize     = new ParticleSystem.MinMaxCurve(0.14f, 0.36f);
            em.startColor    = new ParticleSystem.MinMaxGradient(new Color(1f, 0.72f, 0.22f, 0.96f), new Color(1f, 0.28f, 0.05f, 0.92f));
            em.maxParticles  = 420;
            var eem = emberPs.emission; eem.rateOverTime = 95f;
            var esh = emberPs.shape; esh.shapeType = ParticleSystemShapeType.Box; esh.scale = new Vector3(48f, 12f, 48f);
            var evel = emberPs.velocityOverLifetime;
            evel.enabled = true;
            evel.x = new ParticleSystem.MinMaxCurve(-1.6f, 1.6f);
            evel.y = new ParticleSystem.MinMaxCurve(0.9f, 2.8f);
            evel.z = new ParticleSystem.MinMaxCurve(-1.6f, 1.6f);
            var en = emberPs.noise; en.enabled = true; en.strength = 1.5f; en.frequency = 0.45f;
            if (proFireFlipMat) EnableFlipbook4x4(emberPs);
            var eren = eGo.GetComponent<ParticleSystemRenderer>();
            if (proFireFlipMat) eren.sharedMaterial = proFireFlipMat;
            eren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            emberPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // 2. Volumetric 4x4 Warm Volcanic Ash Haze & Sulfur Steam Drifts (Soft Particles)
            var mGo = new GameObject("VFX_Forjafuego_ProAshHaze");
            mGo.transform.SetParent(transform, false);
            ashMistPs = mGo.AddComponent<ParticleSystem>();
            var mm = ashMistPs.main;
            mm.loop = true; mm.playOnAwake = false; mm.simulationSpace = ParticleSystemSimulationSpace.World;
            mm.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.8f);
            mm.startSpeed    = new ParticleSystem.MinMaxCurve(0.5f, 1.6f);
            mm.startSize     = new ParticleSystem.MinMaxCurve(5.5f, 12.5f);
            mm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            mm.startColor    = new Color(0.42f, 0.22f, 0.14f, 0.22f);
            mm.maxParticles  = 70;
            var mem = ashMistPs.emission; mem.rateOverTime = 12f;
            var msh = ashMistPs.shape; msh.shapeType = ParticleSystemShapeType.Box; msh.scale = new Vector3(56f, 4f, 56f);
            var mcol = ashMistPs.colorOverLifetime; mcol.enabled = true;
            var mg = new Gradient();
            mg.SetKeys(
                new[] { new GradientColorKey(new Color(0.48f, 0.24f, 0.14f), 0f), new GradientColorKey(new Color(0.18f, 0.12f, 0.10f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.24f, 0.3f), new GradientAlphaKey(0f, 1f) });
            mcol.color = mg;
            if (proSmokeFlipMat) EnableFlipbook4x4(ashMistPs);
            var mren = mGo.GetComponent<ParticleSystemRenderer>();
            if (proSmokeFlipMat) mren.sharedMaterial = proSmokeFlipMat;
            mren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ashMistPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;

            // Organic thermal flicker on all forge & lava beacon lights
            if (flickeringForgeLights != null && baseLightIntensities != null)
            {
                for (int i = 0; i < flickeringForgeLights.Length; i++)
                {
                    if (!flickeringForgeLights[i]) continue;
                    float wave = Mathf.Sin(t * (5.2f + (i % 5) * 1.1f) + i * 1.7f) * 0.14f
                               + Mathf.Sin(t * 13.7f + i * 3.1f) * 0.06f;
                    flickeringForgeLights[i].intensity = baseLightIntensities[i] * (1f + wave);
                }
            }

            if (volcanoFlashLight)
            {
                eruptionFlash = Mathf.MoveTowards(eruptionFlash, 0f, dt * 36f);
                volcanoFlashLight.intensity = 28f + Mathf.Sin(t * 2.4f) * 6f + eruptionFlash;
            }

            var cam = Camera.main;
            if (!cam) return;

            Vector3 cp = cam.transform.position;
            float flatDist = Vector2.Distance(new Vector2(cp.x, cp.z), new Vector2(islandCenter.x, islandCenter.z));
            float targetBlend = Mathf.Clamp01(1f - Mathf.InverseLerp(activeRadius * 0.65f, activeRadius, flatDist));
            float prevBlend = blend;
            blend = Mathf.MoveTowards(blend, targetBlend, dt * 0.75f);

            // Keep natural crisp island lighting & fog so the volcano never gets tinted red in Play Mode!

            bool inZone = blend > 0.12f;
            if (emberPs)
            {
                emberPs.transform.position = cp + Vector3.up * 5f + cam.transform.forward * 12f;
                if (inZone && !emberPs.isPlaying) emberPs.Play();
                else if (!inZone && emberPs.isPlaying) emberPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (ashMistPs)
            {
                ashMistPs.transform.position = new Vector3(cp.x, Mathf.Max(3f, cp.y - 1.5f), cp.z) + cam.transform.forward * 15f;
                if (inZone && !ashMistPs.isPlaying) ashMistPs.Play();
                else if (!inZone && ashMistPs.isPlaying) ashMistPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (!inZone) return;

            // Periodic COLOSSAL VOLCANO CALDERA ERUPTION!
            nextEruptionTimer -= dt;
            if (nextEruptionTimer <= 0f)
            {
                nextEruptionTimer = Random.Range(5.0f, 8.5f);
                SpawnVolcanoEruption(volcanoCraterPos);
            }

            // Periodic LAVA VENT MAGMA GEYSERS with Screen-Space Heat Distortion!
            if (lavaVentPositions != null && lavaVentPositions.Length > 0)
            {
                nextGeyserTimer -= dt;
                if (nextGeyserTimer <= 0f)
                {
                    nextGeyserTimer = Random.Range(2.4f, 4.8f);
                    Vector3 vent = lavaVentPositions[Random.Range(0, lavaVentPositions.Length)];
                    SpawnMagmaVentGeyser(vent);
                }
            }
        }

        private void SpawnVolcanoEruption(Vector3 crater)
        {
            eruptionFlash = 145f;

            // Subtle distant volcanic tremor rumble on camera while on Forjafuego!
            var cam = Camera.main;
            if (cam)
            {
                var orbit = cam.GetComponent<PirateLegends.CameraSystem.ThirdPersonOrbitCamera>();
                if (orbit) orbit.AddImpulse(0.08f, 0.55f);
            }

            // 1. COLOSSAL Roaring Multi-Wave Incandescent Magma Fountain blasting 160m straight out of the summit crater!
            var fGo = new GameObject("VFX_Volcano_EruptionFire");
            fGo.transform.position = crater;
            var fps = fGo.AddComponent<ParticleSystem>();
            var fm = fps.main;
            fm.loop = false; fm.simulationSpace = ParticleSystemSimulationSpace.World;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
            fm.startSpeed    = new ParticleSystem.MinMaxCurve(65f, 135f);
            fm.startSize     = new ParticleSystem.MinMaxCurve(34f, 68f);
            fm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            fm.gravityModifier = 0.45f;
            fm.startColor    = new ParticleSystem.MinMaxGradient(new Color(1f, 0.94f, 0.62f, 1f), new Color(1f, 0.36f, 0.05f, 1f));
            var fem = fps.emission; fem.rateOverTime = 0f;
            fem.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.0f, 45),
                new ParticleSystem.Burst(0.32f, 38),
                new ParticleSystem.Burst(0.68f, 32),
                new ParticleSystem.Burst(1.05f, 26)
            });
            var fsh = fps.shape; fsh.shapeType = ParticleSystemShapeType.Cone; fsh.angle = 20f; fsh.radius = 18f; fsh.rotation = new Vector3(-90f, 0f, 0f);
            var fcol = fps.colorOverLifetime; fcol.enabled = true;
            var fg = new Gradient();
            fg.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.96f, 0.68f), 0f), new GradientColorKey(new Color(1f, 0.34f, 0.03f), 0.45f), new GradientColorKey(new Color(0.42f, 0.04f, 0.01f), 1f) },
                new[] { new GradientAlphaKey(0.98f, 0f), new GradientAlphaKey(0.92f, 0.55f), new GradientAlphaKey(0f, 1f) });
            fcol.color = fg;
            if (proFireFlipMat) EnableFlipbook4x4(fps);
            var fren = fGo.GetComponent<ParticleSystemRenderer>();
            if (proFireFlipMat) fren.sharedMaterial = proFireFlipMat;
            fren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Destroy(fGo, 5.2f);

            // 2. 16 HUGE 3D BALLISTIC VOLCANIC LAVA BOMBS arcing 150m+ across the sky with blazing trails!
            var bombMat = proFireFlipMat;
            for (int b = 0; b < 16; b++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float horizSpeed = Random.Range(35f, 95f);
                float upSpeed = Random.Range(75f, 135f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * horizSpeed, upSpeed, Mathf.Sin(ang) * horizSpeed);
                Vector3 spawn = crater + new Vector3(Mathf.Cos(ang) * 10f, 8f, Mathf.Sin(ang) * 10f);
                SpawnVolcanicLavaBomb3D(spawn, vel, bombMat);
            }

            // 3. VOLCANIC ASH-COLUMN LIGHTNING! 3 huge orange-red volcanic lightning bolts crackling inside the ash column!
            for (int l = 0; l < 3; l++)
            {
                Vector3 a = crater + new Vector3(Random.Range(-45f, 45f), Random.Range(60f, 160f), Random.Range(-45f, 45f));
                Vector3 b = crater + new Vector3(Random.Range(-60f, 60f), Random.Range(15f, 95f), Random.Range(-60f, 60f));
                SpawnVolcanicLightning(a, b);
            }

            // 4. MASSIVE Towering Pyroclastic Ash & Smoke Mushroom Plume rising 260m above the summit!
            if (proSmokeFlipMat)
            {
                var sGo = new GameObject("VFX_Volcano_EruptionSmoke");
                sGo.transform.position = crater + Vector3.up * 26f;
                var sps = sGo.AddComponent<ParticleSystem>();
                var sm = sps.main;
                sm.loop = false; sm.simulationSpace = ParticleSystemSimulationSpace.World;
                sm.startLifetime = new ParticleSystem.MinMaxCurve(7.5f, 12.5f);
                sm.startSpeed    = new ParticleSystem.MinMaxCurve(28f, 58f);
                sm.startSize     = new ParticleSystem.MinMaxCurve(55f, 115f);
                sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                sm.startColor    = new Color(0.18f, 0.12f, 0.11f, 0.86f);
                var sem = sps.emission; sem.rateOverTime = 0f;
                sem.SetBursts(new[]
                {
                    new ParticleSystem.Burst(0.10f, 26),
                    new ParticleSystem.Burst(0.75f, 22)
                });
                var ssh = sps.shape; ssh.shapeType = ParticleSystemShapeType.Cone; ssh.angle = 30f; ssh.radius = 24f; ssh.rotation = new Vector3(-90f, 0f, 0f);
                var scol = sps.colorOverLifetime; scol.enabled = true;
                var sg = new Gradient();
                sg.SetKeys(
                    new[] { new GradientColorKey(new Color(0.58f, 0.20f, 0.06f), 0f), new GradientColorKey(new Color(0.16f, 0.11f, 0.10f), 0.35f), new GradientColorKey(new Color(0.07f, 0.07f, 0.08f), 1f) },
                    new[] { new GradientAlphaKey(0.86f, 0f), new GradientAlphaKey(0.78f, 0.45f), new GradientAlphaKey(0f, 1f) });
                scol.color = sg;
                EnableFlipbook4x4(sps);
                var sren = sGo.GetComponent<ParticleSystemRenderer>();
                sren.sharedMaterial = proSmokeFlipMat;
                sren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Destroy(sGo, 13.5f);
            }
        }

        private void SpawnVolcanicLavaBomb3D(Vector3 pos, Vector3 velocity, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "VFX_VolcanicLavaBomb3D";
            var col = go.GetComponent<Collider>(); if (col) Destroy(col);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * Random.Range(5.5f, 9.5f);
            var mr = go.GetComponent<MeshRenderer>();
            if (mat) mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 1.65f;
            tr.startWidth = 7.2f;
            tr.endWidth = 0.6f;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            if (mat) tr.sharedMaterial = mat;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(2.8f, 1.8f, 0.45f), 0f), new GradientColorKey(new Color(1.8f, 0.35f, 0.04f), 0.45f), new GradientColorKey(new Color(0.16f, 0.10f, 0.08f), 1f) },
                new[] { new GradientAlphaKey(0.96f, 0f), new GradientAlphaKey(0.70f, 0.5f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;

            go.AddComponent<VolcanicLavaBomb>().Init(velocity, Random.Range(3.2f, 4.8f));
        }

        private void SpawnVolcanicLightning(Vector3 a, Vector3 b)
        {
            var go = new GameObject("VFX_VolcanicAshLightning");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 10;
            lr.startWidth = 1.6f;
            lr.endWidth = 0.35f;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (proFireFlipMat) lr.sharedMaterial = proFireFlipMat;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(3.5f, 2.2f, 1.2f), 0f), new GradientColorKey(new Color(2.8f, 0.42f, 0.10f), 0.5f), new GradientColorKey(new Color(1.5f, 0.12f, 0.04f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.7f), new GradientAlphaKey(0f, 1f) });
            lr.colorGradient = g;
            for (int i = 0; i < 10; i++)
            {
                float f = i / 9f;
                Vector3 p = Vector3.Lerp(a, b, f);
                if (i > 0 && i < 9) p += Random.insideUnitSphere * 7.5f;
                lr.SetPosition(i, p);
            }
            Destroy(go, 0.28f);
        }

        private void SpawnMagmaVentGeyser(Vector3 pos)
        {
            var go = new GameObject("VFX_Forjafuego_MagmaGeyser");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var m = ps.main;
            m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
            m.startSpeed    = new ParticleSystem.MinMaxCurve(7.5f, 16.5f);
            m.startSize     = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.gravityModifier = 0.65f;
            m.startColor    = Color.white;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 14f; sh.radius = 0.9f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.42f, 0.08f), 0.55f), new GradientColorKey(new Color(0.45f, 0.05f, 0.02f), 1f) },
                new[] { new GradientAlphaKey(0.96f, 0f), new GradientAlphaKey(0.75f, 0.45f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            if (proFireFlipMat) EnableFlipbook4x4(ps);
            var ren = go.GetComponent<ParticleSystemRenderer>();
            if (proFireFlipMat) ren.sharedMaterial = proFireFlipMat;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.34f, 0.06f); l.intensity = 24f; l.range = 18f; l.shadows = LightShadows.None;
            SpawnHeatShimmerBurst(pos + Vector3.up * 2.2f, 1.5f, 7.5f, 0.75f);
            Destroy(go, 1.8f);
        }

        private void SpawnHeatShimmerBurst(Vector3 pos, float s0, float s1, float dur)
        {
            if (!proHeatDistortMat) return;
            if (!cachedQuadMesh)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Quad);
                cachedQuadMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(tmp);
            }
            var go = new GameObject("VFX_Forjafuego_HeatWave");
            go.transform.position = pos;
            go.AddComponent<MeshFilter>().sharedMesh = cachedQuadMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = proHeatDistortMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.AddComponent<VolcanicHeatBillboard>().Init(s0, s1, dur);
        }
    }

    internal sealed class VolcanicHeatBillboard : MonoBehaviour
    {
        private float s0, s1, dur, age;
        public void Init(float a, float b, float life) { s0 = a; s1 = b; dur = Mathf.Max(0.1f, life); transform.localScale = Vector3.one * s0; }
        private void LateUpdate()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / dur);
            transform.localScale = Vector3.one * Mathf.Lerp(s0, s1, 1f - Mathf.Pow(1f - t, 2f));
            var cam = Camera.main;
            if (cam) transform.forward = cam.transform.forward;
            if (age >= dur) Destroy(gameObject);
        }
    }

    /// <summary>
    /// Persistent ambient screen-space heat shimmer billboard hovering over lava canals, braziers & caldera!
    /// </summary>
    public sealed class PersistentHeatShimmer : MonoBehaviour
    {
        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam) transform.forward = cam.transform.forward;
        }
    }

    internal sealed class VolcanicLavaBomb : MonoBehaviour
    {
        private Vector3 vel;
        private float life;
        public void Init(Vector3 initialVel, float maxLife) { vel = initialVel; life = maxLife; }
        private void Update()
        {
            float dt = Time.deltaTime;
            vel.y -= 28f * dt;
            transform.position += vel * dt;
            transform.Rotate(240f * dt, 180f * dt, 90f * dt, Space.Self);
            life -= dt;
            if (life <= 0f) Destroy(gameObject);
        }
    }
}
