using UnityEngine;

namespace PirateLegends.World
{
    /// <summary>
    /// Apocalyptic Final-Boss Atmosphere, Localized Black Storm Sky & Red Lightning Controller
    /// exclusively for Isla de la Corona Negra (Darius Vhal):
    /// - Localized pitch-black storm sky dome overhead with crimson thunder-cloud flashes
    /// - Smoothly darkens sun & ambient lighting ONLY while inside Corona Negra's radius (restores when leaving!)
    /// - Camera-following burning ash, glowing embers & ominous crimson ground fog (strict TwoConstants -> 0 warnings)
    /// - Frequent multi-branch RED lightning bolts: both sky-to-spire strikes AND high cloud-to-cloud sky arcs!
    /// - Rotating Colossal Floating Black Crown & Swirling Blood-Eclipse Vortex above Darius Vhal's Citadel
    /// </summary>
    public sealed class CoronaNegraController : MonoBehaviour
    {
        [SerializeField] private Vector3 islandCenter;
        [SerializeField] private float activeRadius = 1350f;
        [SerializeField] private Transform floatingCrown;
        [SerializeField] private Transform eclipseVortex;
        [SerializeField] private Renderer skyDomeRenderer;
        [SerializeField] private Light thunderFlashLight;
        [SerializeField] private Light citadelBeaconLight;
        [SerializeField] private Vector3[] lightningTargets;
        [SerializeField] private Material emberMat;
        [SerializeField] private Material mistMat;

        private ParticleSystem ashPs;
        private ParticleSystem mistPs;
        private MaterialPropertyBlock domeMpb;
        private Light sunLight;
        private float defaultSunIntensity = 1.2f;
        private Color defaultSunColor = Color.white;
        private Color defaultAmbientColor;
        private Color defaultFogColor;
        private float defaultFogDensity;
        private bool capturedDefaults;
        private float blend;
        private float nextGroundBoltTimer = 1.4f;
        private float nextSkyArcTimer = 0.9f;
        private float flashIntensity;
        private float domeFlash;

        private static readonly int FlashId = Shader.PropertyToID("_Flash");

        public void Configure(
            Vector3 center, float radius,
            Transform crown, Transform vortex,
            Renderer skyDome,
            Light flashLight, Light beacon,
            Vector3[] targets, Material ember, Material mist)
        {
            islandCenter = center;
            activeRadius = radius;
            floatingCrown = crown;
            eclipseVortex = vortex;
            skyDomeRenderer = skyDome;
            thunderFlashLight = flashLight;
            citadelBeaconLight = beacon;
            lightningTargets = targets;
            emberMat = ember;
            mistMat = mist;
        }

        private void Start()
        {
            domeMpb = new MaterialPropertyBlock();
            defaultFogColor = RenderSettings.fogColor;
            defaultFogDensity = RenderSettings.fogDensity;
            defaultAmbientColor = RenderSettings.ambientLight;
            sunLight = RenderSettings.sun;
            if (!sunLight)
            {
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (l.type == LightType.Directional) { sunLight = l; break; }
                }
            }
            if (sunLight)
            {
                defaultSunIntensity = sunLight.intensity;
                defaultSunColor = sunLight.color;
            }
            capturedDefaults = true;
            BuildCameraAtmosphere();
        }

        private void BuildCameraAtmosphere()
        {
            // 1. Falling charred ash & rising glowing embers around the player
            var aGo = new GameObject("VFX_CoronaNegra_AshEmbers");
            aGo.transform.SetParent(transform, false);
            ashPs = aGo.AddComponent<ParticleSystem>();
            var am = ashPs.main;
            am.loop = true; am.playOnAwake = false; am.simulationSpace = ParticleSystemSimulationSpace.World;
            am.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 5.5f);
            am.startSpeed    = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
            am.startSize     = new ParticleSystem.MinMaxCurve(0.10f, 0.30f);
            am.startColor    = new ParticleSystem.MinMaxGradient(new Color(1f, 0.20f, 0.08f, 0.94f), new Color(0.95f, 0.55f, 0.16f, 0.85f));
            am.maxParticles  = 550;
            var aem = ashPs.emission; aem.rateOverTime = 125f;
            var ash = ashPs.shape; ash.shapeType = ParticleSystemShapeType.Box; ash.scale = new Vector3(52f, 14f, 52f);
            var avel = ashPs.velocityOverLifetime;
            avel.enabled = true;
            avel.x = new ParticleSystem.MinMaxCurve(-2.2f, 2.2f);
            avel.y = new ParticleSystem.MinMaxCurve(0.5f, 2.6f);
            avel.z = new ParticleSystem.MinMaxCurve(-2.2f, 2.2f);
            var an = ashPs.noise; an.enabled = true; an.strength = 1.6f; an.frequency = 0.55f;
            var aren = aGo.GetComponent<ParticleSystemRenderer>();
            if (emberMat) aren.sharedMaterial = emberMat;
            aren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ashPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // 2. Dark apocalyptic crimson-black ground mist
            var mGo = new GameObject("VFX_CoronaNegra_CrimsonMist");
            mGo.transform.SetParent(transform, false);
            mistPs = mGo.AddComponent<ParticleSystem>();
            var mm = mistPs.main;
            mm.loop = true; mm.playOnAwake = false; mm.simulationSpace = ParticleSystemSimulationSpace.World;
            mm.startLifetime = new ParticleSystem.MinMaxCurve(4.8f, 7.8f);
            mm.startSpeed    = new ParticleSystem.MinMaxCurve(0.4f, 1.3f);
            mm.startSize     = new ParticleSystem.MinMaxCurve(7.0f, 15.0f);
            mm.startColor    = new Color(0.28f, 0.04f, 0.06f, 0.28f);
            mm.maxParticles  = 90;
            var mem = mistPs.emission; mem.rateOverTime = 16f;
            var msh = mistPs.shape; msh.shapeType = ParticleSystemShapeType.Box; msh.scale = new Vector3(58f, 3.5f, 58f);
            var mcol = mistPs.colorOverLifetime; mcol.enabled = true;
            var mg = new Gradient();
            mg.SetKeys(
                new[] { new GradientColorKey(new Color(0.32f, 0.04f, 0.06f), 0f), new GradientColorKey(new Color(0.10f, 0.02f, 0.04f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.30f, 0.3f), new GradientAlphaKey(0f, 1f) });
            mcol.color = mg;
            var mren = mGo.GetComponent<ParticleSystemRenderer>();
            if (mistMat) mren.sharedMaterial = mistMat;
            mren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mistPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;

            if (floatingCrown)
            {
                floatingCrown.Rotate(0f, 15f * dt, 0f, Space.Self);
                Vector3 p = floatingCrown.localPosition;
                p.y += Mathf.Sin(t * 1.3f) * 0.035f;
                floatingCrown.localPosition = p;
            }
            if (eclipseVortex)
                eclipseVortex.Rotate(0f, 0f, 11f * dt, Space.Self);

            if (citadelBeaconLight)
                citadelBeaconLight.intensity = 38f + Mathf.Sin(t * 2.6f) * 10f;

            flashIntensity = Mathf.MoveTowards(flashIntensity, 0f, dt * 110f);
            domeFlash = Mathf.MoveTowards(domeFlash, 0f, dt * 4.5f);

            if (thunderFlashLight)
                thunderFlashLight.intensity = flashIntensity;

            if (skyDomeRenderer && domeMpb != null)
            {
                skyDomeRenderer.GetPropertyBlock(domeMpb);
                domeMpb.SetFloat(FlashId, domeFlash);
                skyDomeRenderer.SetPropertyBlock(domeMpb);
            }

            var cam = Camera.main;
            if (!cam) return;

            Vector3 cp = cam.transform.position;
            float flatDist = Vector2.Distance(new Vector2(cp.x, cp.z), new Vector2(islandCenter.x, islandCenter.z));
            float targetBlend = Mathf.Clamp01(1f - Mathf.InverseLerp(activeRadius * 0.70f, activeRadius, flatDist));
            float prevBlend = blend;
            blend = Mathf.MoveTowards(blend, targetBlend, dt * 0.85f);

            if (capturedDefaults && (blend > 0.005f || prevBlend > 0.005f))
            {
                RenderSettings.fog = true;
                RenderSettings.fogColor = Color.Lerp(defaultFogColor, new Color(0.06f, 0.018f, 0.028f), blend * 0.94f);
                RenderSettings.fogDensity = Mathf.Lerp(defaultFogDensity, 0.00185f, blend);
                RenderSettings.ambientLight = Color.Lerp(defaultAmbientColor, new Color(0.14f, 0.045f, 0.055f), blend * 0.88f);
                if (sunLight)
                {
                    // Dim the bright daytime sun into an ominous blood-eclipse darkness ONLY on Corona Negra!
                    sunLight.intensity = Mathf.Lerp(defaultSunIntensity, defaultSunIntensity * 0.24f, blend);
                    sunLight.color = Color.Lerp(defaultSunColor, new Color(0.82f, 0.34f, 0.32f), blend);
                }
            }

            bool inZone = blend > 0.12f;
            if (ashPs)
            {
                ashPs.transform.position = cp + Vector3.up * 6f + cam.transform.forward * 12f;
                if (inZone && !ashPs.isPlaying) ashPs.Play();
                else if (!inZone && ashPs.isPlaying) ashPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (mistPs)
            {
                mistPs.transform.position = new Vector3(cp.x, Mathf.Max(4f, cp.y - 1.5f), cp.z) + cam.transform.forward * 14f;
                if (inZone && !mistPs.isPlaying) mistPs.Play();
                else if (!inZone && mistPs.isPlaying) mistPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            // 1. Frequent dramatic RED SKY-TO-SPIRE lightning strikes!
            if (inZone && lightningTargets != null && lightningTargets.Length > 0)
            {
                nextGroundBoltTimer -= dt;
                if (nextGroundBoltTimer <= 0f)
                {
                    nextGroundBoltTimer = Random.Range(1.4f, 3.6f);
                    Vector3 strike = lightningTargets[Random.Range(0, lightningTargets.Length)];
                    SpawnCrimsonGroundBolt(strike);
                }
            }

            // 2. Frequent RED CLOUD-TO-CLOUD lightning arcs ripping across the black sky dome!
            if (inZone)
            {
                nextSkyArcTimer -= dt;
                if (nextSkyArcTimer <= 0f)
                {
                    nextSkyArcTimer = Random.Range(0.9f, 2.4f);
                    SpawnRedSkyCloudArc();
                }
            }
        }

        private void SpawnCrimsonGroundBolt(Vector3 strikePos)
        {
            flashIntensity = 58f;
            domeFlash = 1.25f;
            if (thunderFlashLight) thunderFlashLight.transform.position = strikePos + Vector3.up * 45f;

            Vector3 top = strikePos + new Vector3(Random.Range(-45f, 45f), Random.Range(260f, 360f), Random.Range(-45f, 45f));
            // Main trunk + secondary jagged fork
            CreateRedBoltLine(top, strikePos, 16, 2.6f, 0.7f, 11.5f, 0.34f);
            Vector3 mid = Vector3.Lerp(top, strikePos, Random.Range(0.35f, 0.6f)) + Random.insideUnitSphere * 12f;
            Vector3 branchEnd = strikePos + new Vector3(Random.Range(-55f, 55f), Random.Range(10f, 65f), Random.Range(-55f, 55f));
            CreateRedBoltLine(mid, branchEnd, 10, 1.1f, 0.22f, 14.0f, 0.26f);
        }

        private void SpawnRedSkyCloudArc()
        {
            domeFlash = Mathf.Max(domeFlash, 0.82f);
            float ang1 = Random.Range(0f, Mathf.PI * 2f);
            float ang2 = ang1 + Random.Range(0.45f, 1.35f);
            float r1 = Random.Range(180f, 680f);
            float r2 = Random.Range(180f, 680f);
            Vector3 p0 = islandCenter + new Vector3(Mathf.Cos(ang1) * r1, Random.Range(240f, 440f), Mathf.Sin(ang1) * r1);
            Vector3 p1 = islandCenter + new Vector3(Mathf.Cos(ang2) * r2, Random.Range(220f, 420f), Mathf.Sin(ang2) * r2);
            CreateRedBoltLine(p0, p1, 14, 2.2f, 1.2f, 22.0f, 0.30f);
        }

        private void CreateRedBoltLine(Vector3 a, Vector3 b, int pts, float w0, float w1, float jitter, float life)
        {
            var go = new GameObject("VFX_RedApocalypticBolt");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = pts;
            lr.startWidth = w0;
            lr.endWidth   = w1;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (emberMat) lr.sharedMaterial = emberMat;
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1.0f, 0.65f, 0.55f), 0f),
                    new GradientColorKey(new Color(1.0f, 0.06f, 0.06f), 0.35f),
                    new GradientColorKey(new Color(0.75f, 0.02f, 0.08f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.92f, 0.65f),
                    new GradientAlphaKey(0f, 1f)
                });
            lr.colorGradient = g;

            for (int i = 0; i < pts; i++)
            {
                float f = i / (float)(pts - 1);
                Vector3 p = Vector3.Lerp(a, b, f);
                if (i > 0 && i < pts - 1) p += Random.insideUnitSphere * jitter;
                lr.SetPosition(i, p);
            }
            Destroy(go, life);
        }
    }
}
