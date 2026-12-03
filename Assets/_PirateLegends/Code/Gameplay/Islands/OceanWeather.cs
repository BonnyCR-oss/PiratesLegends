using PirateLegends.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace PirateLegends.World
{
    public enum IslandWeatherPreset { DayClear, DayCloudy, NightClear, NightCloudy, DayRain, NightRain }
    public enum IslandWeatherKind { Clear, Cloudy, Rain }

    [ExecuteAlways, DefaultExecutionOrder(-175)]
    public sealed class OceanWeather : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Terrain island;
        [SerializeField] private Terrain[] islands;
        [SerializeField] private Vector4 archipelagoBounds = new Vector4(-6000f, -2000f, 12000f, 12000f);
        [SerializeField] private Renderer ocean;
        [SerializeField] private Light sun;
        [SerializeField] private Transform dockRamp;
        [SerializeField] private IslandLightRig localLighting;
        [SerializeField] private ParticleSystem rain;
        [SerializeField] private Transform player;
        [SerializeField] private IslandWeatherPreset initialPreset = IslandWeatherPreset.NightClear;
        [SerializeField, Range(0,24)] private float hour = 22;
        [SerializeField, Min(300)] private float dayLengthSeconds = 1800;
        [SerializeField] private bool advanceClock = true;
        [SerializeField, Range(0,.2f)] private float rainChance = .06f;
        [SerializeField] private IslandWeatherKind weatherKind;
        [SerializeField, HideInInspector] private float cloudCoverage = .05f;

        private static readonly int SeaState = Shader.PropertyToID("_SeaState");
        private static readonly int ArchipelagoBoundsId = Shader.PropertyToID("_ArchipelagoBounds");
        private static readonly int LightningStateId = Shader.PropertyToID("_LightningState");

        private Vector3 rampStart, rampEnd;
        private float rampThickness, waveHeight = .46f, storm, weatherElapsed, weatherDuration, probeElapsed;
        private bool initialized, rainSheltered;
        private Material originalSky, runtimeSky, lightningMat;
        private float originalSun, originalFog, originalShadowStrength;
        private Color originalSunColor, originalFogColor, originalAmbientSky, originalAmbientEquator, originalAmbientGround;
        private Quaternion originalSunRotation;
        private readonly RaycastHit[] roofHits = new RaycastHit[12];

        // Realistic 3D Branched Lightning & Storm Flash state (Close + Distant Horizon Bolts)
        private Transform lightningRoot;
        private LineRenderer mainBolt, mainBoltGlow;
        private LineRenderer[] branchBolts, branchBoltGlows;
        private LineRenderer distantBolt, distantBoltGlow;
        private LineRenderer[] distantBranches, distantBranchGlows;
        private Light lightningLight;
        private ParticleSystem rainMist, rainSplashes;
        private Material lightningGlowMat;
        private Vector3 activeBoltDirection = new Vector3(.35f, .45f, .82f);
        private float lightningFlash, distantFlash;
        private float boltTimer, boltDuration, nextLightningTimer = 3.5f;
        private float distantBoltTimer, distantBoltDuration, nextDistantTimer = 1.8f;
        private int multiStrokeRemaining;
        private float nextStrokeDelay;

        public float SeaLevel { get; private set; }
        public bool StormIncoming => weatherKind == IslandWeatherKind.Rain;
        public float Storm => RainAmount;
        public float RainAmount => Application.isPlaying ? storm : weatherKind == IslandWeatherKind.Rain ? .75f : 0;
        public float NightAmount => 1 - DaylightAt(hour);
        public float CloudAmount => cloudCoverage;
        public float Hour => hour;
        public float LightningFlash => lightningFlash;
        public IslandWeatherPreset InitialPreset => initialPreset;
        public int WeatherKindInt => (int)weatherKind;
        public bool NetworkControlled { get; set; }

        public void ApplyNetworkWeather(float netHour, int netKind, float netStorm, float netCloud)
        {
            hour = netHour;
            weatherKind = (IslandWeatherKind)Mathf.Clamp(netKind, 0, 2);
            storm = Mathf.Lerp(storm, netStorm, Mathf.Clamp01(Time.deltaTime * 4f));
            cloudCoverage = Mathf.Lerp(cloudCoverage, netCloud, Mathf.Clamp01(Time.deltaTime * 4f));
        }

        public void BindPlayer(PlayerInputReader selectedInput, Transform selectedPlayer)
        { input = selectedInput; player = selectedPlayer; }

        public string WeatherLabel => (NightAmount > .5f ? "Noche " : "Día ") + (weatherKind == IslandWeatherKind.Rain ? "de tormenta eléctrica" : weatherKind == IslandWeatherKind.Cloudy ? (NightAmount > .5f ? "nublada con relámpagos" : "nublado con relámpagos") : (NightAmount > .5f ? "despejada" : "despejado"));

        static float DaylightAt(float value)
        {
            return Mathf.SmoothStep(0,1,Mathf.InverseLerp(5.5f,7.1f,value)) * (1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(17.3f,19.2f,value)));
        }

        void OnEnable()
        {
            if (!Application.isPlaying) { ApplyGlobals(); return; }
            originalSky = RenderSettings.skybox;
            originalFog = RenderSettings.fogDensity; originalFogColor = RenderSettings.fogColor;
            originalAmbientSky = RenderSettings.ambientSkyColor; originalAmbientEquator = RenderSettings.ambientEquatorColor; originalAmbientGround = RenderSettings.ambientGroundColor;
            if (sun) { originalSun = sun.intensity; originalSunColor = sun.color; originalSunRotation = sun.transform.rotation; originalShadowStrength = sun.shadowStrength; }
            if (originalSky) { runtimeSky = new Material(originalSky); runtimeSky.name = "IslandSky_Runtime"; RenderSettings.skybox = runtimeSky; }
            if (ocean) waveHeight = ocean.sharedMaterial.GetFloat("_WaveHeight");
            if (dockRamp)
            {
                rampStart = dockRamp.TransformPoint(new Vector3(0,.5f,-.5f)); rampEnd = dockRamp.TransformPoint(new Vector3(0,.5f,.5f)); rampThickness = dockRamp.localScale.y;
            }
            EnsureStormEffects();
            UpgradeRainRealism();
            initialized = true;
            SetPreset(initialPreset, true);
        }

        private void EnsureStormEffects()
        {
            if (lightningRoot) return;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            lightningMat = new Material(shader) { name = "MAT_RuntimeLightningCore" };
            ConfigureAdditiveMaterial(lightningMat, new Color(4.5f, 5.2f, 7.5f, 1f));

            lightningGlowMat = new Material(shader) { name = "MAT_RuntimeLightningHalo" };
            ConfigureAdditiveMaterial(lightningGlowMat, new Color(.95f, 1.75f, 3.8f, .42f));

            var go = new GameObject("Tormenta_Rayos_Runtime");
            go.hideFlags = HideFlags.DontSave;
            lightningRoot = go.transform;

            // Dual-layer imposing bolt: ultra-bright white-hot plasma core + wide electric blue halo
            mainBolt = CreateBoltRenderer("Rayo_Principal_Nucleo", 36, 5.5f, 1.2f, lightningMat);
            mainBoltGlow = CreateBoltRenderer("Rayo_Principal_Halo", 36, 18.0f, 4.5f, lightningGlowMat);
            branchBolts = new LineRenderer[7];
            branchBoltGlows = new LineRenderer[7];
            for (int i = 0; i < branchBolts.Length; i++)
            {
                branchBolts[i] = CreateBoltRenderer("Rama_Rayo_Nucleo_" + i, 14, 2.4f, .25f, lightningMat);
                branchBoltGlows[i] = CreateBoltRenderer("Rama_Rayo_Halo_" + i, 14, 7.5f, .85f, lightningGlowMat);
            }

            // Secondary distant horizon bolt system so lightning strikes across distant islands and open sea too
            distantBolt = CreateBoltRenderer("Rayo_Lejano_Nucleo", 28, 9.5f, 2.2f, lightningMat);
            distantBoltGlow = CreateBoltRenderer("Rayo_Lejano_Halo", 28, 32.0f, 8.5f, lightningGlowMat);
            distantBranches = new LineRenderer[4];
            distantBranchGlows = new LineRenderer[4];
            for (int i = 0; i < distantBranches.Length; i++)
            {
                distantBranches[i] = CreateBoltRenderer("Rama_Lejana_Nucleo_" + i, 12, 4.2f, .45f, lightningMat);
                distantBranchGlows[i] = CreateBoltRenderer("Rama_Lejana_Halo_" + i, 12, 14.0f, 1.8f, lightningGlowMat);
            }

            var lightGo = new GameObject("Luz_Relampago");
            lightGo.hideFlags = HideFlags.DontSave;
            lightGo.transform.SetParent(lightningRoot, false);
            lightningLight = lightGo.AddComponent<Light>();
            lightningLight.type = LightType.Directional;
            lightningLight.color = new Color(.74f, .88f, 1f);
            lightningLight.intensity = 0f;
            lightningLight.shadows = LightShadows.Soft;
            lightningLight.shadowStrength = .75f;
            lightningLight.enabled = false;
        }

        private static void ConfigureAdditiveMaterial(Material m, Color hdrColor)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f); // Additive
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3050;
            m.SetColor("_BaseColor", hdrColor);
            m.SetColor("_Color", hdrColor);
        }

        private LineRenderer CreateBoltRenderer(string name, int segments, float startWidth, float endWidth, Material mat)
        {
            var go = new GameObject(name);
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(lightningRoot, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.positionCount = segments;
            lr.startWidth = startWidth;
            lr.endWidth = endWidth;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCapVertices = 3;
            lr.numCornerVertices = 3;
            lr.textureMode = LineTextureMode.Stretch;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(.68f, .86f, 1f), .7f), new GradientColorKey(new Color(.42f, .68f, 1f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.95f, .82f), new GradientAlphaKey(0f, 1f) }
            );
            lr.colorGradient = grad;
            lr.enabled = false;
            return lr;
        }

        private void UpgradeRainRealism()
        {
            if (!rain) return;
            var main = rain.main;
            main.maxParticles = 3200;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.75f, 1.15f);
            // Distinct, crisp individual raindrop thickness
            main.startSize = new ParticleSystem.MinMaxCurve(.042f, .085f);
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            // Disable particle world collision on rain so masts, sails, or fast camera motion never kill all drops at once
            var col = rain.collision;
            col.enabled = false;

            var shape = rain.shape;
            shape.scale = new Vector3(44f, .5f, 44f);

            var renderer = rain.GetComponent<ParticleSystemRenderer>();
            if (renderer)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 7.8f;
                renderer.velocityScale = .072f;
                if (renderer.sharedMaterial)
                {
                    renderer.sharedMaterial.SetColor("_BaseColor", new Color(.72f, .86f, 1f, .78f));
                }
            }
            if (!rain.isPlaying) rain.Play();

            // Secondary fine rain mist volume around player
            if (!rainMist)
            {
                var mistGo = new GameObject("Bruma_y_Salpicadura_Lluvia");
                mistGo.hideFlags = HideFlags.DontSave;
                mistGo.transform.SetParent(rain.transform, false);
                mistGo.transform.localPosition = new Vector3(0f, -13.5f, 0f);
                rainMist = mistGo.AddComponent<ParticleSystem>();
                rainMist.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var mm = rainMist.main;
                mm.loop = true;
                mm.playOnAwake = true;
                mm.maxParticles = 140;
                mm.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.6f);
                mm.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
                mm.startSize = new ParticleSystem.MinMaxCurve(2.4f, 5.2f);
                mm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                mm.simulationSpace = ParticleSystemSimulationSpace.World;
                var ms = rainMist.shape;
                ms.shapeType = ParticleSystemShapeType.Box;
                ms.scale = new Vector3(34f, 2.2f, 34f);
                var me = rainMist.emission;
                me.rateOverTime = 0f;
                var mc = rainMist.colorOverLifetime;
                mc.enabled = true;
                var mg = new Gradient();
                mg.SetKeys(
                    new[] { new GradientColorKey(new Color(.76f, .86f, .96f), 0f), new GradientColorKey(new Color(.56f, .68f, .82f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(.24f, .28f), new GradientAlphaKey(0f, 1f) }
                );
                mc.color = mg;
                var proMistMat = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_SmokeFlipbook");
                if (proMistMat)
                {
                    var tsa = rainMist.textureSheetAnimation;
                    tsa.enabled = true;
                    tsa.mode = ParticleSystemAnimationMode.Grid;
                    tsa.numTilesX = 4; tsa.numTilesY = 4;
                    tsa.animation = ParticleSystemAnimationType.WholeSheet;
                    tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 1f);
                }
                var mr = mistGo.GetComponent<ParticleSystemRenderer>();
                mr.sharedMaterial = proMistMat ? proMistMat : (renderer ? renderer.sharedMaterial : null);
                mr.renderMode = ParticleSystemRenderMode.Billboard;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                rainMist.Play();
            }

            // Crisp raindrop impact splashes on deck, ground, and water surface around the player
            if (!rainSplashes)
            {
                var splashGo = new GameObject("Salpicaduras_Gotas_Suelo");
                splashGo.hideFlags = HideFlags.DontSave;
                splashGo.transform.SetParent(rain.transform, false);
                splashGo.transform.localPosition = new Vector3(0f, -15.85f, 0f);
                rainSplashes = splashGo.AddComponent<ParticleSystem>();
                rainSplashes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var sm = rainSplashes.main;
                sm.loop = true;
                sm.playOnAwake = true;
                sm.maxParticles = 600;
                sm.startLifetime = new ParticleSystem.MinMaxCurve(.10f, .22f);
                sm.startSpeed = new ParticleSystem.MinMaxCurve(.8f, 2.4f);
                sm.startSize = new ParticleSystem.MinMaxCurve(.06f, .14f);
                sm.gravityModifier = .65f;
                sm.simulationSpace = ParticleSystemSimulationSpace.World;
                var ss = rainSplashes.shape;
                ss.shapeType = ParticleSystemShapeType.Box;
                ss.scale = new Vector3(20f, .35f, 20f);
                var se = rainSplashes.emission;
                se.rateOverTime = 0f;
                var sc = rainSplashes.colorOverLifetime;
                sc.enabled = true;
                var sg = new Gradient();
                sg.SetKeys(
                    new[] { new GradientColorKey(new Color(.90f, .96f, 1f), 0f), new GradientColorKey(new Color(.75f, .88f, 1f), 1f) },
                    new[] { new GradientAlphaKey(.85f, 0f), new GradientAlphaKey(.55f, .45f), new GradientAlphaKey(0f, 1f) }
                );
                sc.color = sg;
                var sr = splashGo.GetComponent<ParticleSystemRenderer>();
                if (renderer) sr.sharedMaterial = renderer.sharedMaterial;
                sr.renderMode = ParticleSystemRenderMode.Stretch;
                sr.lengthScale = 1.8f;
                sr.velocityScale = .04f;
                sr.shadowCastingMode = ShadowCastingMode.Off;
                sr.receiveShadows = false;
                rainSplashes.Play();
            }
        }

        public void SetPreset(IslandWeatherPreset preset, bool instant = false)
        {
            initialPreset = preset;
            bool night = preset == IslandWeatherPreset.NightClear || preset == IslandWeatherPreset.NightCloudy || preset == IslandWeatherPreset.NightRain;
            hour = night ? 22 : 11;
            weatherKind = preset == IslandWeatherPreset.DayRain || preset == IslandWeatherPreset.NightRain ? IslandWeatherKind.Rain :
                preset == IslandWeatherPreset.DayCloudy || preset == IslandWeatherPreset.NightCloudy ? IslandWeatherKind.Cloudy : IslandWeatherKind.Clear;
            weatherElapsed = 0; weatherDuration = weatherKind == IslandWeatherKind.Rain ? 85 : Random.Range(300f,600f);
            if (instant || !Application.isPlaying) { cloudCoverage = TargetClouds(); storm = weatherKind == IslandWeatherKind.Rain ? .75f : 0; }
            if (Application.isPlaying && (weatherKind == IslandWeatherKind.Cloudy || weatherKind == IslandWeatherKind.Rain))
            {
                nextLightningTimer = .6f;
            }
            else
            {
                lightningFlash = 0f;
                SetBoltRenderersEnabled(false);
            }
            ApplyVisuals(); ApplyGlobals();
            if (localLighting) localLighting.RefreshForCamera(player ? player.position : transform.position);
            if (Application.isPlaying && instant) DynamicGI.UpdateEnvironment();
        }

        float TargetClouds() => weatherKind == IslandWeatherKind.Clear ? .08f : weatherKind == IslandWeatherKind.Cloudy ? .85f : .99f;

        void Update()
        {
            if (!Application.isPlaying) { ApplyGlobals(); return; }
            if (!initialized) return;
            if (input && input.ToggleWeatherPressed) SetPreset((IslandWeatherPreset)(((int)initialPreset + 1) % 6), true);
            if (advanceClock) hour = Mathf.Repeat(hour + Time.deltaTime * 24 / Mathf.Max(300,dayLengthSeconds),24);
            // Only auto-roll random weather if the user hasn't explicitly selected Rain/Cloudy, or keep long 10-minute cycles so rain never cuts off abruptly
            weatherElapsed += Time.deltaTime;
            if (weatherElapsed >= weatherDuration)
            {
                weatherElapsed = 0;
                weatherDuration = Random.Range(420f, 720f);
            }
            cloudCoverage = Mathf.MoveTowards(cloudCoverage,TargetClouds(),Time.deltaTime / 6f);
            storm = Mathf.MoveTowards(storm,weatherKind == IslandWeatherKind.Rain ? .85f : 0,Time.deltaTime / 5f);
            // Sea level & storm surge respond to both cloud pressure and rain intensity
            SeaLevel = .14f * Mathf.Sin(Time.time * .028f) + .22f * cloudCoverage + .68f * storm * .62f;

            UpdateLightning(Time.deltaTime);
            ApplyVisuals(); ApplyGlobals(); UpdateRain();
            probeElapsed += Time.deltaTime;
            if (probeElapsed > 45) { probeElapsed = 0; DynamicGI.UpdateEnvironment(); }
            if (dockRamp)
            {
                var end = rampEnd + Vector3.up * SeaLevel; var span = end-rampStart; var rotation = Quaternion.LookRotation(span);
                dockRamp.SetPositionAndRotation((rampStart+end)*.5f-rotation*Vector3.up*(rampThickness*.5f),rotation);
                var scale = dockRamp.localScale; scale.z = span.magnitude; dockRamp.localScale = scale;
            }
        }

        private void UpdateLightning(float dt)
        {
            bool canStrike = cloudCoverage > .55f || storm > .15f;
            if (!canStrike)
            {
                lightningFlash = Mathf.MoveTowards(lightningFlash, 0f, dt * 6f);
                distantFlash = Mathf.MoveTowards(distantFlash, 0f, dt * 6f);
                SetBoltRenderersEnabled(false);
                SetDistantBoltRenderersEnabled(false);
                if (lightningLight) lightningLight.enabled = false;
                return;
            }

            if (boltTimer > 0f)
            {
                boltTimer -= dt;
                float norm = Mathf.Clamp01(boltTimer / Mathf.Max(.05f, boltDuration));
                float flicker = .75f + .35f * Mathf.Sin(Time.time * 95f) * Mathf.Cos(Time.time * 63f);
                lightningFlash = norm * flicker * (weatherKind == IslandWeatherKind.Rain ? 1.55f : 1.15f);
                if (boltTimer <= 0f)
                {
                    SetBoltRenderersEnabled(false);
                }
            }
            else
            {
                lightningFlash = Mathf.MoveTowards(lightningFlash, 0f, dt * 4.5f);
            }

            // Distant horizon lightning update (independent timer so distant storms flash across the archipelago)
            if (distantBoltTimer > 0f)
            {
                distantBoltTimer -= dt;
                float dNorm = Mathf.Clamp01(distantBoltTimer / Mathf.Max(.05f, distantBoltDuration));
                float dFlicker = .7f + .35f * Mathf.Cos(Time.time * 82f);
                distantFlash = dNorm * dFlicker * .85f;
                if (distantBoltTimer <= 0f)
                {
                    SetDistantBoltRenderersEnabled(false);
                }
            }
            else
            {
                distantFlash = Mathf.MoveTowards(distantFlash, 0f, dt * 3.8f);
                nextDistantTimer -= dt;
                if (nextDistantTimer <= 0f)
                {
                    TriggerDistantLightningStrike();
                    nextDistantTimer = weatherKind == IslandWeatherKind.Rain
                        ? Random.Range(1.4f, 3.8f)
                        : Random.Range(3.2f, 7.5f);
                }
            }

            if (multiStrokeRemaining > 0)
            {
                nextStrokeDelay -= dt;
                if (nextStrokeDelay <= 0f)
                {
                    multiStrokeRemaining--;
                    boltDuration = Random.Range(.09f, .18f);
                    boltTimer = boltDuration;
                    nextStrokeDelay = Random.Range(.08f, .16f);
                    SetBoltRenderersEnabled(true);
                }
            }
            else
            {
                nextLightningTimer -= dt;
                if (nextLightningTimer <= 0f)
                {
                    TriggerLightningStrike();
                    nextLightningTimer = weatherKind == IslandWeatherKind.Rain
                        ? Random.Range(2.2f, 5.5f)
                        : Random.Range(4.5f, 9.5f);
                }
            }

            float totalFlash = Mathf.Max(lightningFlash, distantFlash * .65f);
            if (lightningLight)
            {
                lightningLight.enabled = totalFlash > .02f;
                if (lightningLight.enabled)
                {
                    lightningLight.transform.rotation = Quaternion.LookRotation(-activeBoltDirection);
                    lightningLight.intensity = totalFlash * Mathf.Lerp(4.2f, 2.4f, 1f - NightAmount);
                }
            }
        }

        private void TriggerLightningStrike()
        {
            EnsureStormEffects();
            Transform cam = Camera.main ? Camera.main.transform : (player ? player : transform);
            Vector3 forward = cam.forward; forward.y = 0f;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            forward.Normalize();

            // Place the imposing bolt within the player's forward view across the horizon and sea
            float yawOffset = Random.Range(-48f, 48f);
            Vector3 strikeDir = Quaternion.Euler(0f, yawOffset, 0f) * forward;
            float distance = Random.Range(240f, 680f);
            Vector3 strikeBase = cam.position + strikeDir * distance;
            strikeBase.y = SeaLevel;
            Vector3 cloudTop = strikeBase + new Vector3(Random.Range(-85f, 85f), Random.Range(340f, 480f), Random.Range(-85f, 85f));

            activeBoltDirection = (cloudTop - cam.position).normalized;

            // Build jagged imposing main trunk (core + halo)
            int count = mainBolt.positionCount;
            Vector3[] trunkPts = new Vector3[count];
            Vector3 sideA = Vector3.Cross(Vector3.up, strikeDir).normalized;
            Vector3 sideB = strikeDir;
            Vector3 displacement = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                Vector3 linear = Vector3.Lerp(cloudTop, strikeBase, t);
                float envelope = Mathf.Sin(t * Mathf.PI);
                Vector3 stepJitter = (sideA * Random.Range(-32f, 32f) + sideB * Random.Range(-18f, 18f)) * .45f;
                displacement = Vector3.Lerp(displacement,
                    (sideA * Random.Range(-64f, 64f) + sideB * Random.Range(-38f, 38f)), .52f);
                trunkPts[i] = linear + (displacement + stepJitter) * envelope;
            }
            mainBolt.SetPositions(trunkPts);
            mainBolt.enabled = true;
            if (mainBoltGlow)
            {
                mainBoltGlow.SetPositions(trunkPts);
                mainBoltGlow.enabled = true;
            }

            // Build 7 wide forked branches off the main trunk (core + halo)
            for (int b = 0; b < branchBolts.Length; b++)
            {
                var br = branchBolts[b];
                var brGlow = branchBoltGlows[b];
                int startIdx = Mathf.Clamp(2 + b * 4 + Random.Range(0, 3), 1, count - 4);
                Vector3 branchStart = trunkPts[startIdx];
                float sideSign = (b % 2 == 0 ? 1f : -1f) * Random.Range(.45f, 1.05f);
                Vector3 branchDir = (strikeBase - branchStart).normalized
                    + sideA * sideSign
                    + sideB * Random.Range(-.4f, .4f)
                    + Vector3.down * .28f;
                branchDir.Normalize();
                float branchLen = Random.Range(110f, 230f);
                int bCount = br.positionCount;
                Vector3[] bPts = new Vector3[bCount];
                for (int j = 0; j < bCount; j++)
                {
                    float bt = j / (float)(bCount - 1);
                    Vector3 jitter = (sideA * Random.Range(-20f, 20f) + Vector3.up * Random.Range(-12f, 12f)) * Mathf.Sin(bt * Mathf.PI);
                    bPts[j] = branchStart + branchDir * (branchLen * bt) + jitter;
                }
                br.SetPositions(bPts);
                br.enabled = true;
                if (brGlow)
                {
                    brGlow.SetPositions(bPts);
                    brGlow.enabled = true;
                }
            }

            boltDuration = Random.Range(.18f, .30f);
            boltTimer = boltDuration;
            multiStrokeRemaining = Random.Range(2, 4); // 2 to 3 intense re-strikes along the ionized channel
            nextStrokeDelay = boltDuration + Random.Range(.04f, .10f);
            lightningFlash = 1.75f;
        }

        private void SetBoltRenderersEnabled(bool state)
        {
            if (mainBolt) mainBolt.enabled = state;
            if (mainBoltGlow) mainBoltGlow.enabled = state;
            if (branchBolts != null)
                for (int i = 0; i < branchBolts.Length; i++)
                    if (branchBolts[i]) branchBolts[i].enabled = state;
            if (branchBoltGlows != null)
                for (int i = 0; i < branchBoltGlows.Length; i++)
                    if (branchBoltGlows[i]) branchBoltGlows[i].enabled = state;
        }

        private void TriggerDistantLightningStrike()
        {
            EnsureStormEffects();
            Transform cam = Camera.main ? Camera.main.transform : (player ? player : transform);
            Vector3 forward = cam.forward; forward.y = 0f;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            forward.Normalize();

            // Distant horizon bolts strike 1100m to 2800m away across a wide 240-degree arc over distant islands and open ocean
            float yawOffset = Random.Range(-120f, 120f);
            Vector3 strikeDir = Quaternion.Euler(0f, yawOffset, 0f) * forward;
            float distance = Random.Range(1100f, 2800f);
            Vector3 strikeBase = cam.position + strikeDir * distance;
            strikeBase.y = SeaLevel;
            Vector3 cloudTop = strikeBase + new Vector3(Random.Range(-160f, 160f), Random.Range(580f, 880f), Random.Range(-160f, 160f));

            if (lightningFlash < .15f)
                activeBoltDirection = (cloudTop - cam.position).normalized;

            int count = distantBolt.positionCount;
            Vector3[] trunkPts = new Vector3[count];
            Vector3 sideA = Vector3.Cross(Vector3.up, strikeDir).normalized;
            Vector3 sideB = strikeDir;
            Vector3 displacement = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                Vector3 linear = Vector3.Lerp(cloudTop, strikeBase, t);
                float envelope = Mathf.Sin(t * Mathf.PI);
                displacement = Vector3.Lerp(displacement,
                    (sideA * Random.Range(-110f, 110f) + sideB * Random.Range(-65f, 65f)), .55f);
                trunkPts[i] = linear + displacement * envelope;
            }
            distantBolt.SetPositions(trunkPts);
            distantBolt.enabled = true;
            if (distantBoltGlow)
            {
                distantBoltGlow.SetPositions(trunkPts);
                distantBoltGlow.enabled = true;
            }

            for (int b = 0; b < distantBranches.Length; b++)
            {
                var br = distantBranches[b];
                var brGlow = distantBranchGlows[b];
                int startIdx = Mathf.Clamp(3 + b * 5, 1, count - 4);
                Vector3 branchStart = trunkPts[startIdx];
                float sideSign = (b % 2 == 0 ? 1f : -1f) * Random.Range(.5f, 1.15f);
                Vector3 branchDir = ((strikeBase - branchStart).normalized + sideA * sideSign + Vector3.down * .25f).normalized;
                float branchLen = Random.Range(220f, 440f);
                int bCount = br.positionCount;
                Vector3[] bPts = new Vector3[bCount];
                for (int j = 0; j < bCount; j++)
                {
                    float bt = j / (float)(bCount - 1);
                    Vector3 jitter = (sideA * Random.Range(-35f, 35f) + Vector3.up * Random.Range(-20f, 20f)) * Mathf.Sin(bt * Mathf.PI);
                    bPts[j] = branchStart + branchDir * (branchLen * bt) + jitter;
                }
                br.SetPositions(bPts);
                br.enabled = true;
                if (brGlow)
                {
                    brGlow.SetPositions(bPts);
                    brGlow.enabled = true;
                }
            }

            distantBoltDuration = Random.Range(.20f, .36f);
            distantBoltTimer = distantBoltDuration;
            distantFlash = 1.15f;
        }

        private void SetDistantBoltRenderersEnabled(bool state)
        {
            if (distantBolt) distantBolt.enabled = state;
            if (distantBoltGlow) distantBoltGlow.enabled = state;
            if (distantBranches != null)
                for (int i = 0; i < distantBranches.Length; i++)
                    if (distantBranches[i]) distantBranches[i].enabled = state;
            if (distantBranchGlows != null)
                for (int i = 0; i < distantBranchGlows.Length; i++)
                    if (distantBranchGlows[i]) distantBranchGlows[i].enabled = state;
        }

        void ApplyGlobals()
        {
            float effectiveStorm = Mathf.Clamp01(RainAmount * .72f + cloudCoverage * .22f);
            float combinedFlash = Mathf.Max(lightningFlash, distantFlash * .75f);
            Shader.SetGlobalVector(SeaState, new Vector4(SeaLevel, effectiveStorm, Application.isPlaying ? Time.time : 0, Application.isPlaying ? 1 : 0));
            Shader.SetGlobalVector(ArchipelagoBoundsId, archipelagoBounds);
            Shader.SetGlobalVector(LightningStateId, new Vector4(activeBoltDirection.x, activeBoltDirection.y, activeBoltDirection.z, combinedFlash));
            Shader.SetGlobalFloat("_NightAmount", NightAmount);
            Shader.SetGlobalFloat("_CloudAmount", cloudCoverage);
            Shader.SetGlobalFloat("_RainAmount", RainAmount);
        }

        void ApplyVisuals()
        {
            float day = 1 - NightAmount, clouds = cloudCoverage, wet = RainAmount;
            float flashBoost = lightningFlash * .42f;
            if (sun)
            {
                var dayRotation = Quaternion.Euler(Mathf.Lerp(12,62,Mathf.Sin(Mathf.Clamp01((hour-6)/12)*Mathf.PI)),-35+(hour-12)*8,0);
                sun.transform.rotation = Quaternion.Slerp(Quaternion.Euler(38,-28,0),dayRotation,day);
                sun.color = Color.Lerp(new Color(.50f,.64f,1),Color.Lerp(new Color(1,.91f,.77f),new Color(.72f,.80f,.92f),clouds),day);
                sun.intensity = Mathf.Lerp(Mathf.Lerp(.23f,.11f,clouds),Mathf.Lerp(1.5f,.68f,clouds),day) * Mathf.Lerp(1,.62f,wet);
                sun.shadowStrength = Mathf.Lerp(.9f,.22f,saturate(clouds + wet * .3f));
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            float cloudDimming = Mathf.Lerp(1,.68f,clouds) * Mathf.Lerp(1,.74f,wet);
            Color flashColor = new Color(.45f, .62f, .92f) * flashBoost;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(.065f,.085f,.145f),new Color(.55f,.70f,.81f),day)*cloudDimming + flashColor;
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.035f,.048f,.075f),new Color(.45f,.52f,.49f),day)*cloudDimming + flashColor * .65f;
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(.016f,.021f,.030f),new Color(.27f,.29f,.24f),day)*cloudDimming + flashColor * .3f;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            Color baseFog = Color.Lerp(new Color(.025f,.044f,.074f),Color.Lerp(new Color(.58f,.73f,.79f),new Color(.34f,.41f,.48f),clouds),day);
            RenderSettings.fogColor = baseFog + flashColor * .45f;
            RenderSettings.fogDensity = Mathf.Lerp(.00022f,.00011f,day)+clouds*.00015f+wet*.00038f;
            var sky = RenderSettings.skybox;
            if (sky && sky.HasProperty("_Daylight"))
            {
                sky.SetFloat("_Daylight",day); sky.SetFloat("_CloudCover",clouds); sky.SetFloat("_Rain",wet);
                if (sun) sky.SetVector("_LightDirection",-sun.transform.forward);
            }
        }

        static float saturate(float v) => Mathf.Clamp01(v);

        void UpdateRain()
        {
            if (!rain) return;
            Transform anchor = Camera.main ? Camera.main.transform : player;
            if (!anchor) return;

            // Follow the active camera/player position smoothly and compensate emitter offset for wind so rain always falls directly around the camera
            float gustX = -3.8f - 2.4f * Mathf.Sin(Time.time * .43f) - 1.2f * Mathf.Cos(Time.time * 1.15f);
            float gustZ = 1.9f + 1.6f * Mathf.Cos(Time.time * .37f);
            float windScale = Mathf.Lerp(.4f, 1.35f, storm);
            Vector3 windOffset = new Vector3(-gustX * windScale * .65f, 16f, -gustZ * windScale * .65f);
            rain.transform.position = anchor.position + windOffset;

            // Only count solid building roofs as shelter (ignore ship masts, sails, rigging, and trees)
            bool sheltered = false;
            if (player)
            {
                int count = Physics.RaycastNonAlloc(player.position + Vector3.up * 1.5f, Vector3.up, roofHits, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    var col = roofHits[i].collider;
                    if (!col || col.transform.IsChildOf(player)) continue;
                    // Ignore the pirate ship's masts/sails/rigging on open deck; only shelter inside real building roofs
                    string hitName = col.name;
                    if (hitName.Contains("Techo") || hitName.Contains("Refugio") || hitName.Contains("Tienda") || hitName.Contains("Trono"))
                    {
                        sheltered = true;
                        break;
                    }
                }
            }

            if (!rain.isPlaying) rain.Play();

            // Dynamic wind gusts tilt the rain streaks realistically during storms
            var vel = rain.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = gustX * windScale;
            vel.y = -24f;
            vel.z = gustZ * windScale;

            float combinedFlash = Mathf.Max(lightningFlash, distantFlash * .65f);
            var emission = rain.emission;
            emission.rateOverTime = sheltered ? 0f : 1450f * storm;
            var main = rain.main;
            Color rainTint = Color.Lerp(new Color(.62f, .76f, .94f, .82f), new Color(.90f, .96f, 1f, .90f), 1f - NightAmount);
            rainTint += new Color(.45f, .65f, 1f, .15f) * combinedFlash;
            main.startColor = rainTint;

            if (rainMist)
            {
                rainMist.transform.position = anchor.position + Vector3.up * 2.2f;
                var me = rainMist.emission;
                me.rateOverTime = sheltered ? 0f : 90f * storm;
            }
            if (rainSplashes)
            {
                Vector3 splashCenter = player ? player.position : anchor.position;
                rainSplashes.transform.position = splashCenter + Vector3.up * .25f;
                var se = rainSplashes.emission;
                se.rateOverTime = sheltered ? 0f : 320f * storm;
            }
            if (sheltered && !rainSheltered)
            {
                rain.Clear();
                if (rainMist) rainMist.Clear();
                if (rainSplashes) rainSplashes.Clear();
            }
            rainSheltered = sheltered;
        }

        public void RefreshLocalLights(Vector3 cameraPosition) { if (localLighting) localLighting.RefreshForCamera(cameraPosition); }

        public bool TryGetSurface(Vector3 position, out float height)
        {
            height = 0; if (!ocean || !ocean.enabled || !ocean.gameObject.activeInHierarchy) return false;
            var bounds = ocean.bounds; if (position.x < bounds.min.x || position.x > bounds.max.x || position.z < bounds.min.z || position.z > bounds.max.z) return false;
            height = HeightAt(position); return true;
        }

        public float SampleSeabed(Vector3 position)
        {
            if (islands != null && islands.Length > 0)
            {
                for (int i = 0; i < islands.Length; i++)
                {
                    var t = islands[i];
                    if (!t || !t.terrainData) continue;
                    Vector3 tp = t.transform.position;
                    Vector3 ts = t.terrainData.size;
                    if (position.x >= tp.x && position.x <= tp.x + ts.x && position.z >= tp.z && position.z <= tp.z + ts.z)
                        return t.SampleHeight(position) + tp.y;
                }
            }
            if (island && island.terrainData)
            {
                Vector3 tp = island.transform.position;
                Vector3 ts = island.terrainData.size;
                if (position.x >= tp.x && position.x <= tp.x + ts.x && position.z >= tp.z && position.z <= tp.z + ts.z)
                    return island.SampleHeight(position) + tp.y;
            }
            return -12f;
        }

        public float HeightAt(Vector3 position)
        {
            float time = Time.time;
            float swell = Mathf.Sin(position.x * .109f + position.z * .057f - time * .79f);
            float crossing = .48f * Mathf.Sin(position.x * -.097f + position.z * .176f - time * 1.18f);
            float chop = .23f * Mathf.Sin(position.x * .264f + position.z * -.157f - time * 1.62f);
            float seabed = SampleSeabed(position);
            float coast = Mathf.Lerp(.32f, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, 5.5f, SeaLevel - seabed)));
            // Match PrototypeOcean.shader wave amplitude across clear, cloudy, and storm weather
            float effectiveStorm = Mathf.Clamp01(RainAmount * .72f + cloudCoverage * .22f);
            float weatherSwell = Mathf.Lerp(1f, 3.8f, effectiveStorm) * Mathf.Lerp(1f, 1.45f, cloudCoverage);
            return SeaLevel + (swell + crossing + chop) * waveHeight * weatherSwell * coast;
        }

        void OnDisable()
        {
            if (lightningRoot)
            {
                if (Application.isPlaying) Destroy(lightningRoot.gameObject);
                else DestroyImmediate(lightningRoot.gameObject);
                lightningRoot = null;
            }
            if (lightningMat)
            {
                if (Application.isPlaying) Destroy(lightningMat);
                else DestroyImmediate(lightningMat);
                lightningMat = null;
            }
            if (lightningGlowMat)
            {
                if (Application.isPlaying) Destroy(lightningGlowMat);
                else DestroyImmediate(lightningGlowMat);
                lightningGlowMat = null;
            }
            if (!initialized) return;
            Shader.SetGlobalVector(SeaState, Vector4.zero);
            Shader.SetGlobalVector(LightningStateId, Vector4.zero);
            Shader.SetGlobalFloat("_NightAmount", 0);
            Shader.SetGlobalFloat("_RainAmount", 0);
            Shader.SetGlobalFloat("_CloudAmount", 0);
            if (sun) { sun.intensity = originalSun; sun.color = originalSunColor; sun.transform.rotation = originalSunRotation; sun.shadowStrength = originalShadowStrength; }
            RenderSettings.fogDensity = originalFog; RenderSettings.fogColor = originalFogColor;
            RenderSettings.ambientSkyColor = originalAmbientSky; RenderSettings.ambientEquatorColor = originalAmbientEquator; RenderSettings.ambientGroundColor = originalAmbientGround;
            if (runtimeSky) { RenderSettings.skybox = originalSky; if (Application.isPlaying) Destroy(runtimeSky); else DestroyImmediate(runtimeSky); }
            initialized = false;
        }
    }
}
