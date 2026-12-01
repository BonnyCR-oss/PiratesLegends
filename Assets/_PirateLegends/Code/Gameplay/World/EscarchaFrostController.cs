using UnityEngine;

namespace PirateLegends.World
{
    /// <summary>
    /// Runtime arctic atmosphere & VFX controller for Isla Escarcha (1600x1600m):
    /// - Smooth icy-blue arctic twilight fog transition when entering the island's zone
    /// - Camera-following falling blizzard snowflakes + drifting ground frost mist
    /// - Shimmering animated Aurora Borealis curtains high in the sky above the Glacial Citadel
    /// - Pulsing aurora crystal summit beacon
    /// </summary>
    public sealed class EscarchaFrostController : MonoBehaviour
    {
        [SerializeField] private Vector3 islandCenter;
        [SerializeField] private float activeRadius = 1120f;
        [SerializeField] private Material snowflakeMat;
        [SerializeField] private Material frostMistMat;
        [SerializeField] private Material auroraMat;
        [SerializeField] private Transform[] auroraCurtains;
        [SerializeField] private Light citadelBeaconLight;

        private ParticleSystem snowPs;
        private ParticleSystem mistPs;
        private Color defaultFogColor;
        private float defaultFogDensity;
        private bool capturedFog;
        private float blend;

        public void Configure(Vector3 center, float radius, Material snowMat, Material mistMat, Material aurMat, Transform[] curtains, Light beacon)
        {
            islandCenter = center;
            activeRadius = radius;
            snowflakeMat = snowMat;
            frostMistMat = mistMat;
            auroraMat = aurMat;
            auroraCurtains = curtains;
            citadelBeaconLight = beacon;
        }

        private void Start()
        {
            defaultFogColor = RenderSettings.fogColor;
            defaultFogDensity = RenderSettings.fogDensity;
            capturedFog = true;

            BuildCameraBlizzard();
        }

        private void BuildCameraBlizzard()
        {
            // 1. Falling arctic snowflakes following the player camera
            var sGo = new GameObject("VFX_Escarcha_BlizzardSnow");
            sGo.transform.SetParent(transform, false);
            snowPs = sGo.AddComponent<ParticleSystem>();
            var sm = snowPs.main;
            sm.loop = true;
            sm.playOnAwake = false;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
            sm.startSpeed    = new ParticleSystem.MinMaxCurve(1.0f, 2.5f);
            sm.startSize     = new ParticleSystem.MinMaxCurve(0.14f, 0.36f);
            sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            sm.startColor    = new ParticleSystem.MinMaxGradient(new Color(0.92f, 0.98f, 1f, 0.90f), new Color(0.68f, 0.88f, 1f, 0.78f));
            sm.maxParticles  = 750;
            var sem = snowPs.emission; sem.rateOverTime = 180f;
            var ssh = snowPs.shape; ssh.shapeType = ParticleSystemShapeType.Box; ssh.scale = new Vector3(48f, 6f, 48f);
            var svel = snowPs.velocityOverLifetime;
            svel.enabled = true;
            svel.x = new ParticleSystem.MinMaxCurve(-4.2f, -1.4f);
            svel.y = new ParticleSystem.MinMaxCurve(-5.2f, -2.6f);
            svel.z = new ParticleSystem.MinMaxCurve(-1.8f,  0.8f);
            var snoise = snowPs.noise;
            snoise.enabled = true;
            snoise.strength = 1.6f;
            snoise.frequency = 0.45f;
            var sren = sGo.GetComponent<ParticleSystemRenderer>();
            if (snowflakeMat) sren.sharedMaterial = snowflakeMat;
            sren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            snowPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // 2. Drifting glacial frost mist
            var mGo = new GameObject("VFX_Escarcha_FrostMist");
            mGo.transform.SetParent(transform, false);
            mistPs = mGo.AddComponent<ParticleSystem>();
            var mm = mistPs.main;
            mm.loop = true;
            mm.playOnAwake = false;
            mm.simulationSpace = ParticleSystemSimulationSpace.World;
            mm.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            mm.startSpeed    = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            mm.startSize     = new ParticleSystem.MinMaxCurve(4.5f, 9.5f);
            mm.startColor    = new Color(0.72f, 0.90f, 1f, 0.22f);
            mm.maxParticles  = 80;
            var mem = mistPs.emission; mem.rateOverTime = 14f;
            var msh = mistPs.shape; msh.shapeType = ParticleSystemShapeType.Box; msh.scale = new Vector3(48f, 3f, 48f);
            var mcol = mistPs.colorOverLifetime; mcol.enabled = true;
            var mg = new Gradient();
            mg.SetKeys(
                new[] { new GradientColorKey(new Color(0.78f, 0.94f, 1f), 0f), new GradientColorKey(new Color(0.55f, 0.80f, 0.98f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.24f, 0.3f), new GradientAlphaKey(0f, 1f) });
            mcol.color = mg;
            var mren = mGo.GetComponent<ParticleSystemRenderer>();
            if (frostMistMat) mren.sharedMaterial = frostMistMat;
            mren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mistPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Update()
        {
            float t = Time.time;

            // Animate shimmering Aurora Borealis curtains in the arctic sky
            if (auroraCurtains != null)
            {
                for (int i = 0; i < auroraCurtains.Length; i++)
                {
                    var c = auroraCurtains[i];
                    if (!c) continue;
                    c.Rotate(0f, Mathf.Sin(t * 0.18f + i * 1.4f) * 3.5f * Time.deltaTime, 0f, Space.Self);
                    Vector3 lp = c.localPosition;
                    lp.y += Mathf.Sin(t * 0.55f + i * 1.7f) * 0.04f;
                    c.localPosition = lp;
                }
            }

            if (citadelBeaconLight)
                citadelBeaconLight.intensity = 24f + Mathf.Sin(t * 2.4f) * 6f;

            var cam = Camera.main;
            if (!cam) return;

            Vector3 cp = cam.transform.position;
            float flatDist = Vector2.Distance(new Vector2(cp.x, cp.z), new Vector2(islandCenter.x, islandCenter.z));
            float targetBlend = Mathf.Clamp01(1f - Mathf.InverseLerp(activeRadius * 0.70f, activeRadius, flatDist));
            blend = Mathf.MoveTowards(blend, targetBlend, Time.deltaTime * 0.8f);

            if (capturedFog && blend > 0.01f)
            {
                RenderSettings.fog = true;
                RenderSettings.fogColor = Color.Lerp(defaultFogColor, new Color(0.52f, 0.68f, 0.84f), blend * 0.82f);
                RenderSettings.fogDensity = Mathf.Lerp(defaultFogDensity, 0.00145f, blend);
            }

            bool inZone = blend > 0.12f;
            if (snowPs)
            {
                snowPs.transform.position = cp + Vector3.up * 16f + cam.transform.forward * 10f;
                if (inZone && !snowPs.isPlaying) snowPs.Play();
                else if (!inZone && snowPs.isPlaying) snowPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (mistPs)
            {
                mistPs.transform.position = new Vector3(cp.x, Mathf.Max(4f, cp.y - 1.5f), cp.z) + cam.transform.forward * 12f;
                if (inZone && !mistPs.isPlaying) mistPs.Play();
                else if (!inZone && mistPs.isPlaying) mistPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
