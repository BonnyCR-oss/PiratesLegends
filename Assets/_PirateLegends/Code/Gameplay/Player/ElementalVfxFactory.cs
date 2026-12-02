using UnityEngine;

namespace PirateLegends.Player
{
    /// <summary>
    /// Boss-tier, imposing, element-distinct VFX engine for Fire, Ice, Wind, and Lightning:
    /// 1. Persistent Character Elemental Aura (embers, frost mist, orbiting wind, crackling body lightning)
    /// 2. Supercharged Elemental Bullets (3D sculpted spinning projectiles + flames/mist/cyclone/live electric tail)
    /// 3. Imposing 3D Bullet Impacts (fire geyser, erupting 3D ice crystals, wind cyclone burst, sky thunderbolt strike!)
    /// 4. Signature Combo Slashes & Hit-3 Finishers (volcanic geyser line, 6 erupting 3D ice spikes, 3.8m spinning emerald tornado, 3 sky-to-ground thunderbolts!)
    /// All ParticleSystem velocity/orbital curves use strict TwoConstants mode (0 Unity warnings).
    /// </summary>
    public static class ElementalVfxFactory
    {
        private static Mesh cachedIceSpikeMesh;
        private static Mesh cachedRingMesh;
        private static Mesh cachedQuadMesh;

        private static Material proFireFlipMat;
        private static Material proSmokeFlipMat;
        private static Material proLightningFlipMat;
        private static Material proImpactRingFlipMat;
        private static Material proHeatDistortMat;
        private static Material proIceCrystalMat;
        private static Material proFrostWispMat;
        private static bool proMatsLoaded;
        public static bool SuppressNetworkBroadcast;

        private static void EnsureProMaterials()
        {
            if (proMatsLoaded) return;
            proMatsLoaded = true;
            proFireFlipMat       = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_FireFlipbook");
            proSmokeFlipMat      = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_SmokeFlipbook");
            proLightningFlipMat  = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_LightningFlipbook");
            proImpactRingFlipMat = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_ImpactRingFlipbook");
            proHeatDistortMat    = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_HeatDistortion");
            proIceCrystalMat     = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_IceCrystal");
            proFrostWispMat      = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_FrostWisp");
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

        /// <summary>
        /// Spawns a screen-space air/heat refraction wave (VFX_HeatDistortion) that physically warps the background!
        /// </summary>
        public static void SpawnHeatDistortionWave(Vector3 pos, float startScale, float endScale, float duration)
        {
            EnsureProMaterials();
            if (!proHeatDistortMat) return;
            if (!cachedQuadMesh)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Quad);
                cachedQuadMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(tmp);
            }

            var go = new GameObject("VFX_Pro_HeatDistortion");
            go.transform.position = pos;
            go.AddComponent<MeshFilter>().sharedMesh = cachedQuadMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = proHeatDistortMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.AddComponent<BillboardDistortionWave>().Init(startScale, endScale, duration);
        }

        /// <summary>
        /// Spawns an animated 4x4 Flipbook + Voronoi HDR Erosion burst tailored to the element!
        /// </summary>
        public static void SpawnFlipbookBurst(Vector3 pos, PirateElement elem, float scale = 1f, int count = 6)
        {
            EnsureProMaterials();
            GetPalette(elem, out Color core, out Color mid, out Color dark);

            Material flipMat = elem == PirateElement.Fire ? proFireFlipMat
                : elem == PirateElement.Lightning ? proLightningFlipMat
                : proImpactRingFlipMat;
            if (!flipMat) return;

            var go = new GameObject($"VFX_Pro_{elem}_FlipbookBurst");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.56f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(0.6f * scale, 2.8f * scale);
            main.startSize     = new ParticleSystem.MinMaxCurve(1.15f * scale, 2.45f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor    = elem == PirateElement.Fire
                ? new ParticleSystem.MinMaxGradient(Color.white, new Color(1f, 0.85f, 0.65f, 1f))
                : new ParticleSystem.MinMaxGradient(core, mid);
            main.maxParticles  = Mathf.Max(16, count * 2);

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.25f * scale;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(elem == PirateElement.Fire ? Color.white : mid, 0.55f), new GradientColorKey(dark, 1f) },
                new[] { new GradientAlphaKey(0.98f, 0f), new GradientAlphaKey(0.82f, 0.45f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.35f, 1.15f), new Keyframe(1f, 1.45f)));

            EnableFlipbook4x4(ps);

            var ren = go.GetComponent<ParticleSystemRenderer>();
            ren.sharedMaterial = flipMat;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.Destroy(go, 1.0f);

            // Volumetric 4x4 Smoke / Frost Mist secondary layer with Soft Particles!
            if (proSmokeFlipMat && (elem == PirateElement.Fire || elem == PirateElement.Ice || elem == PirateElement.Wind))
            {
                var smGo = new GameObject($"VFX_Pro_{elem}_VolSmoke");
                smGo.transform.position = pos;
                var sps = smGo.AddComponent<ParticleSystem>();
                var sm = sps.main;
                sm.loop = false;
                sm.simulationSpace = ParticleSystemSimulationSpace.World;
                sm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.10f);
                sm.startSpeed    = new ParticleSystem.MinMaxCurve(0.8f * scale, 2.6f * scale);
                sm.startSize     = new ParticleSystem.MinMaxCurve(1.25f * scale, 2.75f * scale);
                sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                sm.startColor    = elem == PirateElement.Fire
                    ? new Color(0.28f, 0.20f, 0.18f, 0.62f)
                    : elem == PirateElement.Ice
                        ? new Color(0.75f, 0.96f, 1.0f, 0.50f)
                        : new Color(0.45f, 0.98f, 0.72f, 0.42f);
                var sem = sps.emission; sem.rateOverTime = 0f; sem.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Max(4, count)) });
                var scol = sps.colorOverLifetime; scol.enabled = true;
                var sg = new Gradient();
                sg.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.gray, 1f) },
                    new[] { new GradientAlphaKey(0.65f, 0f), new GradientAlphaKey(0f, 1f) });
                scol.color = sg;
                EnableFlipbook4x4(sps);
                var sren = smGo.GetComponent<ParticleSystemRenderer>();
                sren.sharedMaterial = proSmokeFlipMat;
                sren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Object.Destroy(smGo, 1.4f);
            }
        }

        /// <summary>
        /// AAA Multi-Layered Ability Cast Burst (4x4 Flipbook Ring + Air Refraction Distortion + Elemental Plume + HDR Light).
        /// Call when casting any of the 12 elemental abilities!
        /// </summary>
        public static void SpawnAbilityCastBurst(Vector3 pos, PirateElement elem, float scale = 1.2f)
        {
            if (!SuppressNetworkBroadcast)
                PirateLegends.Multiplayer.PirateNetworkPlayer.BroadcastLocalAbilityCast(pos, elem, scale);
            EnsureProMaterials();
            GetPalette(elem, out Color core, out Color mid, out _);

            SpawnHeatDistortionWave(pos + Vector3.up * 0.8f, 0.6f * scale, 5.2f * scale, 0.42f);
            SpawnFlipbookBurst(pos + Vector3.up * 0.6f, elem, scale * 1.25f, 8);
            SpawnShockRing3D(pos + Vector3.up * 0.15f, null, core, mid, 0.5f * scale, 4.4f * scale, 0.45f, Quaternion.identity);

            var lGo = new GameObject($"VFX_Pro_{elem}_CastLight");
            lGo.transform.position = pos + Vector3.up * 1.2f;
            var l = lGo.AddComponent<Light>();
            l.type = LightType.Point; l.color = mid; l.intensity = 28f * scale; l.range = 14f * scale; l.shadows = LightShadows.None;
            lGo.AddComponent<FadePointLight>().Init(l, 0.36f);
            Object.Destroy(lGo, 0.5f);
        }

        /// <summary>
        /// Crisp, weighty AAA melee hit impact right on the struck enemy (directional sparks + 4x4 flipbook + air-refraction pop + HDR flash).
        /// </summary>
        public static void SpawnMeleeHitImpact(Vector3 hitPos, Vector3 hitDir, PirateElement elem, Material auraMat, Material sparkMat, bool isHeavy = false)
        {
            EnsureProMaterials();
            GetPalette(elem, out Color core, out Color mid, out Color dark);
            float sc = isHeavy ? 1.35f : 0.88f;
            Material sMat = sparkMat ? sparkMat : auraMat;

            SpawnFlipbookBurst(hitPos, elem, sc * 0.85f, isHeavy ? 7 : 4);
            SpawnHeatDistortionWave(hitPos, 0.25f * sc, (isHeavy ? 3.4f : 2.1f) * sc, 0.22f);
            SpawnShockRing3D(hitPos, null, core, mid, 0.20f * sc, (isHeavy ? 2.4f : 1.5f) * sc, 0.24f,
                Quaternion.LookRotation(hitDir.sqrMagnitude > 0.01f ? hitDir : Vector3.forward) * Quaternion.Euler(90f, 0f, 0f));

            var go = new GameObject($"VFX_{elem}_MeleeHit");
            go.transform.position = hitPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(5.5f * sc, 13.5f * sc);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.08f * sc, 0.22f * sc);
            main.startColor    = new ParticleSystem.MinMaxGradient(core, mid);
            main.gravityModifier = elem == PirateElement.Ice ? 0.85f : elem == PirateElement.Fire ? 0.35f : 0.05f;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, isHeavy ? 36 : 22) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.16f;
            var ren = go.GetComponent<ParticleSystemRenderer>();
            ren.renderMode = ParticleSystemRenderMode.Stretch;
            ren.lengthScale = 3.4f;
            ren.velocityScale = 0.09f;
            if (sMat) ren.sharedMaterial = sMat;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = mid; l.intensity = isHeavy ? 22f : 14f; l.range = isHeavy ? 10f : 6.5f; l.shadows = LightShadows.None;
            go.AddComponent<FadePointLight>().Init(l, 0.18f);

            if (elem == PirateElement.Lightning)
                SpawnLightningArcs(hitPos, hitPos + Random.onUnitSphere * (1.8f * sc), sMat, core, mid, 2, 0.28f, 0.16f, 0.09f);

            Object.Destroy(go, 0.65f);
        }

        /// <summary>
        /// SOVEREIGN OF ICE — 6-Layer Realistic Glacial Aura while Frostbound readies & draws his Royal Ice Greatbow:
        /// 1. Expanding HDR Ground Frost Ring + 6 Orbiting 3D Sculpted Glacial Crystals
        /// 2. Volumetric 4x4 Flipbook Freezing Cryo-Mist spreading across the ground (Soft Particles!)
        /// 3. High-velocity spiraling cryo-wind vortex ribbons ascending around the archer
        /// 4. Shimmering HDR Diamond-Dust Ice Crystals rising through the air
        /// 5. Pulsing Cold Air-Refraction Halo + Dual HDR Glacial Lights
        /// </summary>
        public static GameObject CreateRoyalIceBowAura(Transform archerRoot, Material glowMat, out Light mainAuraLight)
        {
            EnsureProMaterials();
            GetPalette(PirateElement.Ice, out Color core, out Color mid, out Color dark);

            var root = new GameObject("VFX_Frostbound_RoyalGlacialAura");
            root.transform.SetParent(archerRoot, false);
            root.transform.localPosition = Vector3.zero;

            // Instant cryo-pressure burst when summoning the Greatbow!
            SpawnHeatDistortionWave(archerRoot.position + Vector3.up * 1.1f, 0.45f, 4.2f, 0.36f);
            SpawnFlipbookBurst(archerRoot.position + Vector3.up * 0.4f, PirateElement.Ice, 1.15f, 6);

            // LAYER 1: Volumetric 4x4 Freezing Cryo-Mist billowing across the ground like liquid nitrogen!
            var mistGo = new GameObject("Layer1_CryoGroundMist");
            mistGo.transform.SetParent(root.transform, false);
            mistGo.transform.localPosition = Vector3.up * 0.18f;
            var mps = mistGo.AddComponent<ParticleSystem>();
            var mm = mps.main;
            mm.loop = true; mm.simulationSpace = ParticleSystemSimulationSpace.World;
            mm.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
            mm.startSpeed    = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
            mm.startSize     = new ParticleSystem.MinMaxCurve(1.15f, 2.35f);
            mm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            mm.startColor    = new Color(0.76f, 0.96f, 1.0f, 0.44f);
            mm.maxParticles  = 80;
            var mem = mps.emission; mem.rateOverTime = 28f;
            var msh = mps.shape; msh.shapeType = ParticleSystemShapeType.Circle; msh.radius = 1.25f; msh.rotation = new Vector3(-90f, 0f, 0f);
            var mcol = mps.colorOverLifetime; mcol.enabled = true;
            var mg = new Gradient();
            mg.SetKeys(
                new[] { new GradientColorKey(new Color(0.85f, 0.98f, 1f), 0f), new GradientColorKey(new Color(0.32f, 0.78f, 1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.46f, 0.25f), new GradientAlphaKey(0f, 1f) });
            mcol.color = mg;
            if (proSmokeFlipMat) EnableFlipbook4x4(mps);
            var mren = mistGo.GetComponent<ParticleSystemRenderer>();
            mren.sharedMaterial = proSmokeFlipMat ? proSmokeFlipMat : glowMat;
            mren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // LAYER 2: Delicate Feathered Cryo-Wind Ribbons (T_VFX_FrostWisps — ZERO solid squares!)
            var vortexGo = new GameObject("Layer2_CryoVortexRibbons");
            vortexGo.transform.SetParent(root.transform, false);
            vortexGo.transform.localPosition = Vector3.up * 0.12f;
            var vps = vortexGo.AddComponent<ParticleSystem>();
            var vm = vps.main;
            vm.loop = true; vm.simulationSpace = ParticleSystemSimulationSpace.Local;
            vm.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
            vm.startSpeed    = new ParticleSystem.MinMaxCurve(0.15f, 0.55f);
            vm.startSize     = new ParticleSystem.MinMaxCurve(0.32f, 0.72f);
            vm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            vm.startColor    = new ParticleSystem.MinMaxGradient(new Color(0.88f, 0.98f, 1f, 0.65f), new Color(0.45f, 0.88f, 1f, 0.55f));
            vm.maxParticles  = 110;
            var vem = vps.emission; vem.rateOverTime = 46f;
            var vsh = vps.shape; vsh.shapeType = ParticleSystemShapeType.Circle; vsh.radius = 1.35f; vsh.rotation = new Vector3(-90f, 0f, 0f);
            var vvel = vps.velocityOverLifetime;
            vvel.enabled  = true;
            vvel.x        = new ParticleSystem.MinMaxCurve(0f, 0f);
            vvel.y        = new ParticleSystem.MinMaxCurve(1.4f, 2.9f);
            vvel.z        = new ParticleSystem.MinMaxCurve(0f, 0f);
            vvel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vvel.orbitalY = new ParticleSystem.MinMaxCurve(6.0f, 10.5f);
            vvel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            var vcol = vps.colorOverLifetime; vcol.enabled = true;
            var vg = new Gradient();
            vg.SetKeys(
                new[] { new GradientColorKey(new Color(0.92f, 0.99f, 1f), 0f), new GradientColorKey(new Color(0.48f, 0.88f, 1f), 0.55f), new GradientColorKey(new Color(0.22f, 0.62f, 0.95f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.68f, 0.25f), new GradientAlphaKey(0f, 1f) });
            vcol.color = vg;
            var vren = vortexGo.GetComponent<ParticleSystemRenderer>();
            vren.renderMode = ParticleSystemRenderMode.Billboard;
            vren.sharedMaterial = proFrostWispMat ? proFrostWispMat : (proSmokeFlipMat ? proSmokeFlipMat : glowMat);
            vren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // LAYER 3: Realistic 6-Pointed Dendritic Ice Crystals & Glittering Snowflakes (T_VFX_IceCrystalFlake!)
            var dustGo = new GameObject("Layer3_IceCrystalFlakes");
            dustGo.transform.SetParent(root.transform, false);
            dustGo.transform.localPosition = Vector3.up * 1.0f;
            var dps = dustGo.AddComponent<ParticleSystem>();
            var dm = dps.main;
            dm.loop = true; dm.simulationSpace = ParticleSystemSimulationSpace.World;
            dm.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
            dm.startSpeed    = new ParticleSystem.MinMaxCurve(0.20f, 0.75f);
            dm.startSize     = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
            dm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            dm.startColor    = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.99f, 1f, 0.92f), new Color(0.55f, 0.90f, 1f, 0.82f));
            dm.maxParticles  = 100;
            var dem = dps.emission; dem.rateOverTime = 42f;
            var dsh = dps.shape; dsh.shapeType = ParticleSystemShapeType.Sphere; dsh.radius = 1.65f;
            var dvel = dps.velocityOverLifetime;
            dvel.enabled = true;
            dvel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            dvel.y = new ParticleSystem.MinMaxCurve(0.35f, 1.15f);
            dvel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            var drot = dps.rotationOverLifetime;
            drot.enabled = true;
            drot.z = new ParticleSystem.MinMaxCurve(-2.2f, 2.2f);
            var dcol = dps.colorOverLifetime; dcol.enabled = true;
            var dg = new Gradient();
            dg.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.65f, 0.92f, 1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.22f), new GradientAlphaKey(0f, 1f) });
            dcol.color = dg;
            var dren = dustGo.GetComponent<ParticleSystemRenderer>();
            dren.sharedMaterial = proIceCrystalMat ? proIceCrystalMat : (proFrostWispMat ? proFrostWispMat : glowMat);
            dren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // LAYER 4: Rotating Translucent Crystalline Frost Ring + 6 Orbiting 3D Sculpted Glacial Shards (EscarchaIce Fresnel Shader!)
            if (!cachedRingMesh) cachedRingMesh = BuildProceduralRingMesh();
            if (!cachedIceSpikeMesh) cachedIceSpikeMesh = BuildProceduralIceSpikeMesh();
            var iceCrystalShader = Shader.Find("PirateLegends/EscarchaIce");
            Material ringMat = CreateGlowMaterial(core, mid, 1.85f);
            Material crystalMat = iceCrystalShader ? new Material(iceCrystalShader) : CreateGlowMaterial(core, mid, 2.0f);

            var orbitRig = new GameObject("Layer4_OrbitingGlacialCrystals");
            orbitRig.transform.SetParent(root.transform, false);
            orbitRig.transform.localPosition = Vector3.up * 0.10f;

            var ringGo = new GameObject("GlacialGroundHalo");
            ringGo.transform.SetParent(orbitRig.transform, false);
            ringGo.transform.localScale = new Vector3(1.85f, 0.45f, 1.85f);
            ringGo.AddComponent<MeshFilter>().sharedMesh = cachedRingMesh;
            var rmr = ringGo.AddComponent<MeshRenderer>();
            rmr.sharedMaterial = ringMat;
            rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rmr.receiveShadows = false;

            var ringGo2 = new GameObject("GlacialInnerHalo");
            ringGo2.transform.SetParent(orbitRig.transform, false);
            ringGo2.transform.localPosition = Vector3.up * 0.06f;
            ringGo2.transform.localScale = new Vector3(1.22f, 0.35f, 1.22f);
            ringGo2.AddComponent<MeshFilter>().sharedMesh = cachedRingMesh;
            var rmr2 = ringGo2.AddComponent<MeshRenderer>();
            rmr2.sharedMaterial = ringMat;
            rmr2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rmr2.receiveShadows = false;

            var crystals = new Transform[6];
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 2f;
                var cGo = new GameObject("OrbitCrystal_" + i);
                cGo.transform.SetParent(orbitRig.transform, false);
                cGo.transform.localPosition = new Vector3(Mathf.Cos(a) * 1.48f, 0.65f + (i % 2) * 0.38f, Mathf.Sin(a) * 1.48f);
                cGo.transform.localRotation = Quaternion.Euler(14f, -a * Mathf.Rad2Deg, 0f);
                cGo.transform.localScale = new Vector3(0.18f, 0.58f + (i % 2) * 0.22f, 0.18f);
                cGo.AddComponent<MeshFilter>().sharedMesh = cachedIceSpikeMesh;
                var cmr = cGo.AddComponent<MeshRenderer>();
                cmr.sharedMaterial = crystalMat;
                cmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                cmr.receiveShadows = false;
                crystals[i] = cGo.transform;
            }
            orbitRig.AddComponent<GlacialAuraAnimator>().Init(ringGo.transform, ringGo2.transform, crystals, ringMat, crystalMat);

            // LAYER 5: Dual HDR Dynamic Glacial Lights (bright frost rim + cool ground glow)
            var lgo = new GameObject("Layer5_GlacialAuraLight");
            lgo.transform.SetParent(root.transform, false);
            lgo.transform.localPosition = Vector3.up * 1.35f;
            mainAuraLight = lgo.AddComponent<Light>();
            mainAuraLight.type = LightType.Point;
            mainAuraLight.color = new Color(0.32f, 0.88f, 1.0f);
            mainAuraLight.intensity = 16f;
            mainAuraLight.range = 11.5f;
            mainAuraLight.shadows = LightShadows.None;

            return root;
        }

        /// <summary>
        /// AAA Hold-to-Charge Ultimate Aura for Fire, Wind & Lightning while holding [3] to aim & charge!
        /// Spawns: Ground rotating HDR energy halo + growing elemental core orb in front of hands + swirling elemental 4x4 particles + dynamic HDR light!
        /// </summary>
        public static GameObject CreateElementalChargeAura(Transform casterRoot, PirateElement elem, Material fallbackMat, out Light chargeLight, out Transform coreOrb)
        {
            EnsureProMaterials();
            GetPalette(elem, out Color core, out Color mid, out Color dark);

            var root = new GameObject($"VFX_{elem}_Hold3ChargeAura");
            root.transform.SetParent(casterRoot, false);
            root.transform.localPosition = Vector3.zero;

            SpawnHeatDistortionWave(casterRoot.position + Vector3.up * 1.1f, 0.4f, 3.8f, 0.32f);
            SpawnFlipbookBurst(casterRoot.position + Vector3.up * 0.6f, elem, 1.0f, 5);

            // 1. Growing HDR Elemental Core Orb hovering in front of the caster's hands!
            var orbGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orbGo.name = "ChargeCoreOrb";
            var col = orbGo.GetComponent<Collider>(); if (col) Object.Destroy(col);
            orbGo.transform.SetParent(root.transform, false);
            orbGo.transform.localPosition = new Vector3(0f, 1.42f, 0.92f);
            orbGo.transform.localScale = Vector3.one * 0.22f;
            var orbMr = orbGo.GetComponent<MeshRenderer>();
            orbMr.sharedMaterial = CreateGlowMaterial(core, mid, 3.6f);
            orbMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            orbMr.receiveShadows = false;
            coreOrb = orbGo.transform;

            // 2. Rotating HDR Ground Halo Ring
            if (!cachedRingMesh) cachedRingMesh = BuildProceduralRingMesh();
            var ringGo = new GameObject("ChargeGroundRing");
            ringGo.transform.SetParent(root.transform, false);
            ringGo.transform.localPosition = Vector3.up * 0.12f;
            ringGo.transform.localScale = new Vector3(1.85f, 0.35f, 1.85f);
            ringGo.AddComponent<MeshFilter>().sharedMesh = cachedRingMesh;
            var rmr = ringGo.AddComponent<MeshRenderer>();
            rmr.sharedMaterial = CreateGlowMaterial(core, mid, 2.2f);
            rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rmr.receiveShadows = false;
            ringGo.AddComponent<SimpleSpinY>().Init(elem == PirateElement.Lightning ? -160f : 110f);

            // 3. Swirling Elemental 4x4 Vortex Particles rising around the charging caster!
            var psGo = new GameObject("ChargeVortexParticles");
            psGo.transform.SetParent(root.transform, false);
            psGo.transform.localPosition = Vector3.up * 0.15f;
            var ps = psGo.AddComponent<ParticleSystem>();
            var m = ps.main;
            m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            m.startSpeed    = new ParticleSystem.MinMaxCurve(0.2f, 0.7f);
            m.startSize     = new ParticleSystem.MinMaxCurve(0.35f, 0.80f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor    = elem == PirateElement.Fire
                ? new ParticleSystem.MinMaxGradient(new Color(1f, 0.94f, 0.65f, 0.95f), new Color(1f, 0.42f, 0.08f, 0.90f))
                : new ParticleSystem.MinMaxGradient(core, mid);
            m.maxParticles  = 120;
            var em = ps.emission; em.rateOverTime = 52f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1.35f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime;
            vel.enabled  = true;
            vel.x        = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y        = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            vel.z        = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(7.5f, 13.5f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            var pcol = ps.colorOverLifetime; pcol.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(core, 0f), new GradientColorKey(mid, 0.5f), new GradientColorKey(dark, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.88f, 0.25f), new GradientAlphaKey(0f, 1f) });
            pcol.color = g;
            var ren = psGo.GetComponent<ParticleSystemRenderer>();
            if (elem == PirateElement.Fire && proFireFlipMat) { EnableFlipbook4x4(ps); ren.sharedMaterial = proFireFlipMat; }
            else if (elem == PirateElement.Lightning && proLightningFlipMat) { EnableFlipbook4x4(ps); ren.sharedMaterial = proLightningFlipMat; }
            else if (proFrostWispMat) ren.sharedMaterial = proFrostWispMat;
            else if (fallbackMat) ren.sharedMaterial = fallbackMat;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            if (elem == PirateElement.Lightning)
                root.AddComponent<BodyLightningCrackle>().Init(casterRoot, fallbackMat, core * 3.0f, mid * 2.6f);

            // 4. Pulsing HDR Charge Point Light
            var lGo = new GameObject("ChargeLight");
            lGo.transform.SetParent(root.transform, false);
            lGo.transform.localPosition = new Vector3(0f, 1.45f, 0.85f);
            chargeLight = lGo.AddComponent<Light>();
            chargeLight.type = LightType.Point;
            chargeLight.color = mid;
            chargeLight.intensity = 14f;
            chargeLight.range = 12f;
            chargeLight.shadows = LightShadows.None;

            return root;
        }

        public static void GetPalette(PirateElement elem, out Color core, out Color mid, out Color dark)
        {
            switch (elem)
            {
                case PirateElement.Ice:
                    core = new Color(0.92f, 0.99f, 1.00f, 1f);
                    mid  = new Color(0.22f, 0.80f, 1.00f, 1f);
                    dark = new Color(0.04f, 0.26f, 0.78f, 1f);
                    break;
                case PirateElement.Wind:
                    core = new Color(0.90f, 1.00f, 0.94f, 1f);
                    mid  = new Color(0.16f, 0.98f, 0.56f, 1f);
                    dark = new Color(0.02f, 0.46f, 0.28f, 1f);
                    break;
                case PirateElement.Lightning:
                    core = new Color(0.97f, 0.99f, 1.00f, 1f);
                    mid  = new Color(0.28f, 0.88f, 1.00f, 1f);
                    dark = new Color(0.45f, 0.18f, 1.00f, 1f);
                    break;
                default: // Fire
                    core = new Color(1.00f, 0.96f, 0.58f, 1f);
                    mid  = new Color(1.00f, 0.36f, 0.03f, 1f);
                    dark = new Color(0.55f, 0.04f, 0.00f, 1f);
                    break;
            }
        }

        // =====================================================================
        // 1. PERSISTENT CHARACTER ELEMENTAL AURA (AAA Textured — ZERO Solid Squares!)
        // =====================================================================
        public static GameObject AttachCharacterElementalAura(Transform playerRoot, PirateElement elem, Material auraMat, Material sparkMat, Material smokeMat)
        {
            if (!playerRoot) return null;
            EnsureProMaterials();
            GetPalette(elem, out Color core, out Color mid, out Color dark);
            Material pMat = auraMat ? auraMat : sparkMat;
            Material sMat = sparkMat ? sparkMat : auraMat;

            var root = new GameObject($"VFX_{elem}_CharacterAura");
            root.transform.SetParent(playerRoot, false);
            root.transform.localPosition = Vector3.up * 0.95f;

            var ps = root.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 90;

            var em = ps.emission;
            var sh = ps.shape;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(core, 0f), new GradientColorKey(mid, 0.45f), new GradientColorKey(dark, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.78f, 0.22f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var ren = root.GetComponent<ParticleSystemRenderer>();
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            if (elem == PirateElement.Fire)
            {
                // Rising 4x4 Voronoi-eroded embers & flame wisps + subtle warm boot smoke
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.45f);
                main.startSpeed    = new ParticleSystem.MinMaxCurve(0.25f, 0.85f);
                main.startSize     = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor    = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.65f, 0.95f), new Color(1f, 0.42f, 0.08f, 0.88f));
                em.rateOverTime    = 18f;
                sh.shapeType       = ParticleSystemShapeType.Circle;
                sh.radius          = 0.62f;
                sh.rotation        = new Vector3(-90f, 0f, 0f);
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.x = new ParticleSystem.MinMaxCurve(-0.28f, 0.28f);
                vel.y = new ParticleSystem.MinMaxCurve(0.65f, 1.75f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.28f, 0.28f);
                if (proFireFlipMat) { EnableFlipbook4x4(ps); ren.sharedMaterial = proFireFlipMat; }
                else if (sMat) ren.sharedMaterial = sMat;

                if (proSmokeFlipMat)
                {
                    var ash = new GameObject("VFX_FireFeetAsh");
                    ash.transform.SetParent(root.transform, false);
                    ash.transform.localPosition = new Vector3(0f, -0.80f, 0f);
                    var aps = ash.AddComponent<ParticleSystem>();
                    var am = aps.main;
                    am.loop = true; am.simulationSpace = ParticleSystemSimulationSpace.World;
                    am.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.6f);
                    am.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
                    am.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
                    am.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    am.startColor = new Color(0.32f, 0.16f, 0.10f, 0.24f);
                    am.maxParticles = 32;
                    var aem = aps.emission; aem.rateOverTime = 8f;
                    var ashSh = aps.shape; ashSh.shapeType = ParticleSystemShapeType.Circle; ashSh.radius = 0.62f; ashSh.rotation = new Vector3(-90f, 0f, 0f);
                    EnableFlipbook4x4(aps);
                    var aren = ash.GetComponent<ParticleSystemRenderer>();
                    aren.sharedMaterial = proSmokeFlipMat;
                    aren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            else if (elem == PirateElement.Ice)
            {
                // Realistic rotating 6-pointed Ice Crystals + soft 4x4 Cryo-Mist at feet (ZERO solid squares!)
                main.startLifetime   = new ParticleSystem.MinMaxCurve(1.0f, 1.9f);
                main.startSpeed      = new ParticleSystem.MinMaxCurve(0.12f, 0.48f);
                main.startSize       = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
                main.startRotation   = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.gravityModifier = 0.05f;
                main.startColor      = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.99f, 1f, 0.92f), new Color(0.55f, 0.90f, 1f, 0.80f));
                em.rateOverTime      = 20f;
                sh.shapeType         = ParticleSystemShapeType.Sphere;
                sh.radius            = 0.78f;
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);
                ren.sharedMaterial = proIceCrystalMat ? proIceCrystalMat : (proFrostWispMat ? proFrostWispMat : sMat);

                // Volumetric 4x4 liquid-nitrogen frost mist at feet!
                var mist = new GameObject("VFX_IceFeetMist");
                mist.transform.SetParent(root.transform, false);
                mist.transform.localPosition = new Vector3(0f, -0.82f, 0f);
                var mps = mist.AddComponent<ParticleSystem>();
                var mm = mps.main;
                mm.loop = true; mm.simulationSpace = ParticleSystemSimulationSpace.World;
                mm.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.7f);
                mm.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.55f);
                mm.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
                mm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                mm.startColor = new Color(0.75f, 0.95f, 1.0f, 0.32f);
                mm.maxParticles = 40;
                var mem = mps.emission; mem.rateOverTime = 12f;
                var msh = mps.shape; msh.shapeType = ParticleSystemShapeType.Circle; msh.radius = 0.72f; msh.rotation = new Vector3(-90f, 0f, 0f);
                if (proSmokeFlipMat) EnableFlipbook4x4(mps);
                var mren = mist.GetComponent<ParticleSystemRenderer>();
                mren.sharedMaterial = proSmokeFlipMat ? proSmokeFlipMat : (proFrostWispMat ? proFrostWispMat : pMat);
                mren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else if (elem == PirateElement.Wind)
            {
                // AAA AERO-SOVEREIGN AURA:
                // Layer 1: Graceful feathered emerald breeze wisps spiraling upward
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.startLifetime   = new ParticleSystem.MinMaxCurve(0.75f, 1.35f);
                main.startSpeed      = new ParticleSystem.MinMaxCurve(0.12f, 0.42f);
                main.startSize       = new ParticleSystem.MinMaxCurve(0.32f, 0.68f);
                main.startRotation   = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor      = new ParticleSystem.MinMaxGradient(new Color(0.78f, 1.0f, 0.90f, 0.52f), new Color(0.14f, 0.96f, 0.56f, 0.44f));
                em.rateOverTime      = 24f;
                sh.shapeType         = ParticleSystemShapeType.Circle;
                sh.radius            = 0.85f;
                sh.rotation          = new Vector3(-90f, 0f, 0f);
                var vel = ps.velocityOverLifetime;
                vel.enabled  = true;
                vel.x        = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.y        = new ParticleSystem.MinMaxCurve(0.55f, 1.45f);
                vel.z        = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalY = new ParticleSystem.MinMaxCurve(6.2f, 10.8f);
                vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
                ren.renderMode = ParticleSystemRenderMode.Billboard;
                ren.sharedMaterial = proFrostWispMat ? proFrostWispMat : pMat;

                // Layer 2: Crisp orbiting emerald air-blade spark motes!
                var moteGo = new GameObject("VFX_WindAuraMotes");
                moteGo.transform.SetParent(root.transform, false);
                moteGo.transform.localPosition = new Vector3(0f, -0.45f, 0f);
                var mps = moteGo.AddComponent<ParticleSystem>();
                var mm = mps.main;
                mm.loop = true; mm.simulationSpace = ParticleSystemSimulationSpace.Local;
                mm.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.25f);
                mm.startSpeed    = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
                mm.startSize     = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
                mm.startColor    = new ParticleSystem.MinMaxGradient(new Color(0.90f, 1f, 0.94f, 0.95f), new Color(0.18f, 1f, 0.58f, 0.85f));
                mm.maxParticles  = 70;
                var mem = mps.emission; mem.rateOverTime = 28f;
                var msh = mps.shape; msh.shapeType = ParticleSystemShapeType.Circle; msh.radius = 0.72f; msh.rotation = new Vector3(-90f, 0f, 0f);
                var mvel = mps.velocityOverLifetime;
                mvel.enabled  = true;
                mvel.x        = new ParticleSystem.MinMaxCurve(0f, 0f);
                mvel.y        = new ParticleSystem.MinMaxCurve(0.75f, 1.85f);
                mvel.z        = new ParticleSystem.MinMaxCurve(0f, 0f);
                mvel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                mvel.orbitalY = new ParticleSystem.MinMaxCurve(-9.5f, -5.5f);
                mvel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
                var mren = moteGo.GetComponent<ParticleSystemRenderer>();
                mren.renderMode = ParticleSystemRenderMode.Stretch;
                mren.lengthScale = 3.2f;
                mren.velocityScale = 0.08f;
                mren.sharedMaterial = sMat ? sMat : pMat;
                mren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // Layer 3: Subtle rotating emerald wind-ring around feet!
                if (!cachedRingMesh) cachedRingMesh = BuildProceduralRingMesh();
                var rGo = new GameObject("VFX_WindAuraFootRing");
                rGo.transform.SetParent(root.transform, false);
                rGo.transform.localPosition = new Vector3(0f, -0.84f, 0f);
                rGo.transform.localScale = new Vector3(0.95f, 0.18f, 0.95f);
                rGo.AddComponent<MeshFilter>().sharedMesh = cachedRingMesh;
                var rmr = rGo.AddComponent<MeshRenderer>();
                rmr.sharedMaterial = CreateGlowMaterial(core, mid, 1.35f);
                rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rmr.receiveShadows = false;
                rGo.AddComponent<SimpleSpinY>().Init(135f);
            }
            else // Lightning
            {
                // AAA STORM-SOVEREIGN AURA:
                // Layer 1: Crisp 4x4 animated branching lightning flashes around the body
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
                main.startSpeed    = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
                main.startSize     = new ParticleSystem.MinMaxCurve(0.32f, 0.68f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor    = new ParticleSystem.MinMaxGradient(new Color(0.92f, 0.98f, 1f, 0.96f), new Color(0.28f, 0.85f, 1f, 0.90f));
                em.rateOverTime    = 22f;
                sh.shapeType       = ParticleSystemShapeType.Sphere;
                sh.radius          = 0.72f;
                if (proLightningFlipMat) { EnableFlipbook4x4(ps); ren.sharedMaterial = proLightningFlipMat; }
                else if (sMat) ren.sharedMaterial = sMat;

                // Layer 2: High-voltage stretched electric sparks snapping outward!
                var spGo = new GameObject("VFX_LightningAuraSparks");
                spGo.transform.SetParent(root.transform, false);
                var sps = spGo.AddComponent<ParticleSystem>();
                var sm = sps.main;
                sm.loop = true; sm.simulationSpace = ParticleSystemSimulationSpace.World;
                sm.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
                sm.startSpeed    = new ParticleSystem.MinMaxCurve(2.2f, 5.4f);
                sm.startSize     = new ParticleSystem.MinMaxCurve(0.04f, 0.10f);
                sm.startColor    = new ParticleSystem.MinMaxGradient(core, mid);
                sm.maxParticles  = 80;
                var sem = sps.emission; sem.rateOverTime = 34f;
                var ssh = sps.shape; ssh.shapeType = ParticleSystemShapeType.Sphere; ssh.radius = 0.62f;
                var sren = spGo.GetComponent<ParticleSystemRenderer>();
                sren.renderMode = ParticleSystemRenderMode.Stretch;
                sren.lengthScale = 4.2f;
                sren.velocityScale = 0.09f;
                if (sMat) sren.sharedMaterial = sMat;
                sren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                // Layer 3: Subtle pulsing electric ground halo + live HDR plasma arcs across body!
                if (!cachedRingMesh) cachedRingMesh = BuildProceduralRingMesh();
                var rGo = new GameObject("VFX_LightningAuraFootRing");
                rGo.transform.SetParent(root.transform, false);
                rGo.transform.localPosition = new Vector3(0f, -0.84f, 0f);
                rGo.transform.localScale = new Vector3(0.92f, 0.16f, 0.92f);
                rGo.AddComponent<MeshFilter>().sharedMesh = cachedRingMesh;
                var rmr = rGo.AddComponent<MeshRenderer>();
                rmr.sharedMaterial = CreateGlowMaterial(core, mid, 1.55f);
                rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rmr.receiveShadows = false;
                rGo.AddComponent<SimpleSpinY>().Init(-185f);

                root.AddComponent<BodyLightningCrackle>().Init(playerRoot, sMat, core * 2.8f, mid * 2.5f);
            }

            return root;
        }

        // =====================================================================
        // 2. SUPERCHARGED ELEMENTAL BULLETS (Muzzle + In-Flight + 3D Impact)
        // =====================================================================
        public static void AttachBulletVfx(GameObject bulletGo, PirateElement elem, Material auraMat, Material sparkMat, Material smokeMat)
        {
            if (!bulletGo) return;
            GetPalette(elem, out Color core, out Color mid, out Color dark);
            Material pMat = auraMat ? auraMat : sparkMat;
            Material sMat = sparkMat ? sparkMat : auraMat;

            var spinner = bulletGo.AddComponent<BulletSpinAndPulse>();
            float spinDeg = elem == PirateElement.Wind ? 1250f : elem == PirateElement.Ice ? 780f : elem == PirateElement.Lightning ? 1050f : 480f;
            spinner.Init(spinDeg, elem == PirateElement.Lightning ? 0.16f : 0.08f);

            var bodyGo = new GameObject($"VFX_{elem}_BulletBody");
            bodyGo.transform.SetParent(bulletGo.transform, false);
            var ps = bodyGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 180;

            var em = ps.emission;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.11f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(core, 0f), new GradientColorKey(mid, 0.42f), new GradientColorKey(dark, 1f) },
                new[] { new GradientAlphaKey(0.96f, 0f), new GradientAlphaKey(0.78f, 0.45f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;

            var ren = bodyGo.GetComponent<ParticleSystemRenderer>();
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            if (elem == PirateElement.Fire)
            {
                EnsureProMaterials();
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
                main.startSpeed    = new ParticleSystem.MinMaxCurve(0.6f, 2.0f);
                main.startSize     = new ParticleSystem.MinMaxCurve(0.32f, 0.64f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor    = proFireFlipMat
                    ? new ParticleSystem.MinMaxGradient(Color.white, new Color(1f, 0.85f, 0.65f, 1f))
                    : new ParticleSystem.MinMaxGradient(core, mid);
                em.rateOverTime    = 115f;
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
                vel.y = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.85f), new Keyframe(0.3f, 1.25f), new Keyframe(1f, 0.12f)));
                if (proFireFlipMat)
                {
                    EnableFlipbook4x4(ps);
                    ren.sharedMaterial = proFireFlipMat;
                }
                else if (pMat) ren.sharedMaterial = pMat;

                Material bulletSmoke = proSmokeFlipMat ? proSmokeFlipMat : smokeMat;
                if (bulletSmoke)
                {
                    var smGo = new GameObject("VFX_FireBulletSmoke");
                    smGo.transform.SetParent(bulletGo.transform, false);
                    var sps = smGo.AddComponent<ParticleSystem>();
                    var sm = sps.main;
                    sm.loop = true; sm.simulationSpace = ParticleSystemSimulationSpace.World;
                    sm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
                    sm.startSpeed    = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
                    sm.startSize     = new ParticleSystem.MinMaxCurve(0.32f, 0.68f);
                    sm.startColor    = new Color(0.24f, 0.16f, 0.14f, 0.52f);
                    sm.maxParticles  = 80;
                    var sem = sps.emission; sem.rateOverTime = 42f;
                    var scol = sps.colorOverLifetime; scol.enabled = true;
                    var sg = new Gradient();
                    sg.SetKeys(
                        new[] { new GradientColorKey(new Color(0.28f, 0.16f, 0.12f), 0f), new GradientColorKey(new Color(0.08f, 0.08f, 0.08f), 1f) },
                        new[] { new GradientAlphaKey(0.52f, 0f), new GradientAlphaKey(0f, 1f) });
                    scol.color = sg;
                    if (proSmokeFlipMat) EnableFlipbook4x4(sps);
                    var sren = smGo.GetComponent<ParticleSystemRenderer>();
                    sren.sharedMaterial = bulletSmoke;
                    sren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            else if (elem == PirateElement.Ice)
            {
                EnsureProMaterials();
                // Realistic rotating 6-pointed Ice Crystals + feathered cryo-mist trail (ZERO solid squares!)
                main.startLifetime   = new ParticleSystem.MinMaxCurve(0.32f, 0.62f);
                main.startSpeed      = new ParticleSystem.MinMaxCurve(0.4f, 1.6f);
                main.startSize       = new ParticleSystem.MinMaxCurve(0.22f, 0.44f);
                main.startRotation   = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.gravityModifier = 0.18f;
                main.startColor      = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.99f, 1f, 0.95f), new Color(0.55f, 0.90f, 1f, 0.85f));
                em.rateOverTime      = 85f;
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-3.0f, 3.0f);
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1.0f), new Keyframe(1f, 0.1f)));
                ren.sharedMaterial = proIceCrystalMat ? proIceCrystalMat : (proFrostWispMat ? proFrostWispMat : sMat);

                var mistGo = new GameObject("VFX_IceBulletMist");
                mistGo.transform.SetParent(bulletGo.transform, false);
                var mps = mistGo.AddComponent<ParticleSystem>();
                var mm = mps.main;
                mm.loop = true; mm.simulationSpace = ParticleSystemSimulationSpace.World;
                mm.startLifetime = new ParticleSystem.MinMaxCurve(0.38f, 0.72f);
                mm.startSpeed    = new ParticleSystem.MinMaxCurve(0.2f, 0.7f);
                mm.startSize     = new ParticleSystem.MinMaxCurve(0.48f, 0.98f);
                mm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                mm.startColor    = new Color(0.75f, 0.96f, 1.0f, 0.44f);
                mm.maxParticles  = 80;
                var mem = mps.emission; mem.rateOverTime = 46f;
                var mcol = mps.colorOverLifetime; mcol.enabled = true;
                var mg = new Gradient();
                mg.SetKeys(
                    new[] { new GradientColorKey(new Color(0.88f, 0.98f, 1f), 0f), new GradientColorKey(new Color(0.42f, 0.84f, 1f), 1f) },
                    new[] { new GradientAlphaKey(0.48f, 0f), new GradientAlphaKey(0f, 1f) });
                mcol.color = mg;
                if (proSmokeFlipMat) EnableFlipbook4x4(mps);
                var mren = mistGo.GetComponent<ParticleSystemRenderer>();
                mren.sharedMaterial = proFrostWispMat ? proFrostWispMat : (proSmokeFlipMat ? proSmokeFlipMat : (smokeMat ? smokeMat : pMat));
                mren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else if (elem == PirateElement.Wind)
            {
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.startLifetime   = new ParticleSystem.MinMaxCurve(0.20f, 0.36f);
                main.startSpeed      = new ParticleSystem.MinMaxCurve(0.2f, 0.9f);
                main.startSize       = new ParticleSystem.MinMaxCurve(0.14f, 0.32f);
                main.startColor      = new ParticleSystem.MinMaxGradient(core, mid);
                em.rateOverTime      = 125f;
                sh.shapeType         = ParticleSystemShapeType.Circle;
                sh.radius            = 0.28f;
                var vel = ps.velocityOverLifetime;
                vel.enabled  = true;
                vel.x        = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.y        = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.z        = new ParticleSystem.MinMaxCurve(-6f, -11f);
                vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalZ = new ParticleSystem.MinMaxCurve(18f, 28f);
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.4f, 1.1f), new Keyframe(1f, 0f)));
                ren.renderMode    = ParticleSystemRenderMode.Stretch;
                ren.lengthScale   = 3.0f;
                ren.velocityScale = 0.09f;
                if (sMat) ren.sharedMaterial = sMat;
            }
            else // Lightning
            {
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
                main.startSpeed    = new ParticleSystem.MinMaxCurve(2.8f, 7.5f);
                main.startSize     = new ParticleSystem.MinMaxCurve(0.08f, 0.20f);
                main.startColor    = new ParticleSystem.MinMaxGradient(core, mid);
                em.rateOverTime    = 140f;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1.1f), new Keyframe(1f, 0f)));
                ren.renderMode    = ParticleSystemRenderMode.Stretch;
                ren.lengthScale   = 4.0f;
                ren.velocityScale = 0.11f;
                if (sMat) ren.sharedMaterial = sMat;

                // DUAL crackling jagged electric arcs streaming behind the Lightning Spear!
                bulletGo.AddComponent<LiveElectricTrailArc>().Init(sMat, core, mid, 2.8f, 0.26f, 0.11f);
                var arc2 = new GameObject("SecondaryArc");
                arc2.transform.SetParent(bulletGo.transform, false);
                arc2.AddComponent<LiveElectricTrailArc>().Init(sMat, mid, dark, 2.2f, 0.36f, 0.065f);
            }

            // Secondary high-speed stretched sparks (or glittering ice crystals for Ice — ZERO solid squares!)
            EnsureProMaterials();
            var spGo = new GameObject($"VFX_{elem}_BulletSparks");
            spGo.transform.SetParent(bulletGo.transform, false);
            var sps2 = spGo.AddComponent<ParticleSystem>();
            var sm2 = sps2.main;
            sm2.loop = true; sm2.simulationSpace = ParticleSystemSimulationSpace.World;
            sm2.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
            sm2.startSpeed    = new ParticleSystem.MinMaxCurve(1.6f, 4.8f);
            sm2.startSize     = elem == PirateElement.Ice ? new ParticleSystem.MinMaxCurve(0.14f, 0.28f) : new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            sm2.startColor    = new ParticleSystem.MinMaxGradient(core, mid);
            sm2.maxParticles  = 100;
            var sem2 = sps2.emission; sem2.rateOverTime = elem == PirateElement.Ice ? 55f : 75f;
            var sren2 = spGo.GetComponent<ParticleSystemRenderer>();
            if (elem == PirateElement.Ice && proIceCrystalMat)
            {
                sren2.renderMode = ParticleSystemRenderMode.Billboard;
                sren2.sharedMaterial = proIceCrystalMat;
            }
            else
            {
                sren2.renderMode    = ParticleSystemRenderMode.Stretch;
                sren2.lengthScale   = 2.8f;
                sren2.velocityScale = 0.09f;
                if (sMat) sren2.sharedMaterial = sMat;
            }
            sren2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public static void SpawnMuzzleFlash(Vector3 pos, Vector3 dir, PirateElement elem, Material auraMat, Material sparkMat, Material smokeMat)
        {
            GetPalette(elem, out Color core, out Color mid, out Color dark);
            var go = new GameObject($"VFX_{elem}_MuzzleFlash");
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir.sqrMagnitude > 0.01f ? dir : Vector3.forward));

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.10f, 0.25f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(5.5f, 14.0f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.12f, 0.30f);
            main.startColor    = new ParticleSystem.MinMaxGradient(core, mid);
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 28f; sh.radius = 0.05f;
            EnsureProMaterials();
            var ren = go.GetComponent<ParticleSystemRenderer>();
            if (elem == PirateElement.Ice && proIceCrystalMat)
            {
                ren.renderMode = ParticleSystemRenderMode.Billboard;
                ren.sharedMaterial = proIceCrystalMat;
            }
            else
            {
                ren.renderMode = ParticleSystemRenderMode.Stretch;
                ren.lengthScale = 3.0f;
                ren.sharedMaterial = sparkMat ? sparkMat : auraMat;
            }
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = mid; l.intensity = 18f; l.range = 8f; l.shadows = LightShadows.None;
            go.AddComponent<FadePointLight>().Init(l, 0.16f);

            if (elem == PirateElement.Lightning)
                SpawnLightningArcs(pos, pos + dir.normalized * 1.8f, sparkMat ? sparkMat : auraMat, core, mid, 3, 0.22f, 0.12f, 0.09f);

            SpawnFlipbookBurst(pos + dir.normalized * 0.25f, elem, 0.55f, 3);
            SpawnHeatDistortionWave(pos + dir.normalized * 0.2f, 0.22f, 1.35f, 0.18f);

            Object.Destroy(go, 0.50f);
        }

        // =====================================================================
        // 3. IMPOSING ELEMENTAL IMPACT EXPLOSIONS (with 3D Spikes / Tornado / Thunderbolt!)
        // =====================================================================
        public static void SpawnImpactExplosion(Vector3 point, PirateElement elem, Material auraMat, Material sparkMat, Material smokeMat, bool isHeavy = false)
        {
            if (!SuppressNetworkBroadcast)
                PirateLegends.Multiplayer.PirateNetworkPlayer.BroadcastLocalImpact(point, elem, isHeavy);
            GetPalette(elem, out Color core, out Color mid, out Color dark);
            float scale = isHeavy ? 1.55f : 1.10f;
            Material pMat = auraMat ? auraMat : sparkMat;
            Material sMat = sparkMat ? sparkMat : auraMat;

            var root = new GameObject($"VFX_{elem}_ImpactExplosion");
            root.transform.position = point;

            // Layer 1: GOD-TIER Expanding 3D Energy Shock-Dome + DOUBLE Crossed Shockwave Rings + AAA Flipbook & Heat Distortion!
            SpawnShockDome3D(point, core, mid, 0.28f * scale, 1.85f * scale, 0.34f);
            SpawnShockRing3D(point, pMat, core, mid, 0.40f * scale, 3.10f * scale, 0.44f, Quaternion.identity);
            SpawnShockRing3D(point, pMat, mid, core, 0.30f * scale, 2.55f * scale, 0.38f, Quaternion.Euler(42f, Random.Range(0f, 360f), 18f));
            SpawnFlipbookBurst(point + Vector3.up * 0.35f, elem, scale * 1.15f, isHeavy ? 9 : 6);
            SpawnHeatDistortionWave(point + Vector3.up * 0.4f, 0.45f * scale, (isHeavy ? 5.6f : 3.6f) * scale, isHeavy ? 0.42f : 0.30f);

            // Layer 2: Stretched high-velocity sparks / crystal shards / wind blades
            var spGo = new GameObject("Sparks");
            spGo.transform.SetParent(root.transform, false);
            var ps = spGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(0.28f, 0.65f);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(5.0f * scale, 14.0f * scale);
            main.startSize       = new ParticleSystem.MinMaxCurve(0.11f * scale, 0.28f * scale);
            main.gravityModifier = elem == PirateElement.Ice ? 0.95f : elem == PirateElement.Fire ? 0.45f : 0.08f;
            main.startColor      = new ParticleSystem.MinMaxGradient(core, mid);
            var em = ps.emission; em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, isHeavy ? 55 : 36) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.25f * scale;
            var ren = spGo.GetComponent<ParticleSystemRenderer>();
            ren.renderMode    = ParticleSystemRenderMode.Stretch;
            ren.lengthScale   = elem == PirateElement.Lightning ? 4.2f : 2.8f;
            ren.velocityScale = 0.09f;
            if (sMat) ren.sharedMaterial = sMat;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Layer 3: Expanding core fireball / frost cloud / cyclone
            var coreGo = new GameObject("CoreCloud");
            coreGo.transform.SetParent(root.transform, false);
            var cps = coreGo.AddComponent<ParticleSystem>();
            var cm = cps.main;
            cm.loop = false;
            cm.startLifetime = new ParticleSystem.MinMaxCurve(0.30f, 0.58f);
            cm.startSpeed    = new ParticleSystem.MinMaxCurve(1.6f * scale, 5.2f * scale);
            cm.startSize     = new ParticleSystem.MinMaxCurve(0.65f * scale, 1.55f * scale);
            cm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            cm.startColor    = new ParticleSystem.MinMaxGradient(core, mid);
            var cem = cps.emission; cem.rateOverTime = 0f;
            cem.SetBursts(new[] { new ParticleSystem.Burst(0f, isHeavy ? 24 : 16) });
            var ccol = cps.colorOverLifetime; ccol.enabled = true;
            var cg = new Gradient();
            cg.SetKeys(
                new[] { new GradientColorKey(core, 0f), new GradientColorKey(mid, 0.45f), new GradientColorKey(dark, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.60f, 0.5f), new GradientAlphaKey(0f, 1f) });
            ccol.color = cg;
            if (elem == PirateElement.Wind)
            {
                var cvel = cps.velocityOverLifetime;
                cvel.enabled  = true;
                cvel.x        = new ParticleSystem.MinMaxCurve(0f, 0f);
                cvel.y        = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
                cvel.z        = new ParticleSystem.MinMaxCurve(0f, 0f);
                cvel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                cvel.orbitalY = new ParticleSystem.MinMaxCurve(12f, 22f);
                cvel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            }
            var cren = coreGo.GetComponent<ParticleSystemRenderer>();
            if (pMat) cren.sharedMaterial = pMat;
            cren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Layer 4: GOD-TIER IMPOSING ELEMENT SIGNATURE AT IMPACT!
            if (elem == PirateElement.Fire)
            {
                SpawnFireGeyserPillar(point, pMat, sMat, smokeMat, core, mid, dark, 1.30f * scale);
                if (smokeMat)
                {
                    var smGo = new GameObject("VFX_FireImpactSmoke");
                    smGo.transform.position = point;
                    var sps = smGo.AddComponent<ParticleSystem>();
                    var sm = sps.main;
                    sm.loop = false;
                    sm.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.25f);
                    sm.startSpeed    = new ParticleSystem.MinMaxCurve(1.5f, 4.5f * scale);
                    sm.startSize     = new ParticleSystem.MinMaxCurve(0.95f * scale, 2.15f * scale);
                    sm.startColor    = new Color(0.16f, 0.10f, 0.08f, 0.52f);
                    var sem = sps.emission; sem.rateOverTime = 0f; sem.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });
                    var scol = sps.colorOverLifetime; scol.enabled = true;
                    var sg = new Gradient();
                    sg.SetKeys(
                        new[] { new GradientColorKey(new Color(0.22f, 0.12f, 0.08f), 0f), new GradientColorKey(new Color(0.06f, 0.06f, 0.06f), 1f) },
                        new[] { new GradientAlphaKey(0.52f, 0f), new GradientAlphaKey(0f, 1f) });
                    scol.color = sg;
                    var sren = smGo.GetComponent<ParticleSystemRenderer>();
                    sren.sharedMaterial = smokeMat; sren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    Object.Destroy(smGo, 1.4f);
                }
            }
            else if (elem == PirateElement.Ice)
            {
                // 6 jagged 3D Royal Glacial Crystal Spikes erupting in a crown at impact!
                SpawnIceSpikesCluster(point, pMat, core, mid, 6, 0.95f * scale, 1.85f * scale, 1.05f);
            }
            else if (elem == PirateElement.Wind)
            {
                // Towering Emerald Hurricane Column spiraling upward!
                SpawnWindTornadoVortex(point, pMat, sMat, core, mid, dark, Vector3.zero, 0.95f, 1.25f * scale);
            }
            else if (elem == PirateElement.Lightning)
            {
                // 14m Sky-to-impact Thunderbolt + 8 branching ground plasma arcs!
                SpawnSkyThunderbolt(point, sMat, core, mid, 14.0f, 0.30f);
                for (int i = 0; i < (isHeavy ? 9 : 7); i++)
                {
                    Vector3 end = point + Random.onUnitSphere * (2.8f * scale);
                    SpawnLightningArcs(point, end, sMat, core, mid, 1, 0.36f * scale, 0.25f, 0.12f);
                }
            }

            var l = root.AddComponent<Light>();
            l.type = LightType.Point; l.color = mid; l.intensity = isHeavy ? 26f : 16f; l.range = isHeavy ? 14f : 9f; l.shadows = LightShadows.None;
            root.AddComponent<FadePointLight>().Init(l, 0.28f);

            Object.Destroy(root, 1.4f);
        }

        // =====================================================================
        // 4. IMPOSING BASIC ATTACK SLASHES & HIT-3 SIGNATURE FINISHERS!
        // =====================================================================
        public static void SpawnSlashPowerAccent(Vector3 center, Vector3 forward, Vector3 right, PirateElement elem, int comboStep, Material auraMat, Material sparkMat, Material smokeMat)
        {
            if (!SuppressNetworkBroadcast)
                PirateLegends.Multiplayer.PirateNetworkPlayer.BroadcastLocalSlash(center, forward, right, elem, comboStep);
            GetPalette(elem, out Color core, out Color mid, out Color dark);
            bool heavy = comboStep == 3;
            float mult = heavy ? 1.55f : 1.15f;
            Material pMat = auraMat ? auraMat : sparkMat;
            Material sMat = sparkMat ? sparkMat : auraMat;

            var go = new GameObject($"VFX_{elem}_SlashAccent_{comboStep}");
            go.transform.SetPositionAndRotation(center + forward * 0.75f, Quaternion.LookRotation(forward));

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(0.26f, 0.56f);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(4.5f * mult, 11.5f * mult);
            main.startSize       = new ParticleSystem.MinMaxCurve(0.24f * mult, 0.62f * mult);
            main.startRotation   = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor      = new ParticleSystem.MinMaxGradient(core, mid);
            main.gravityModifier = elem == PirateElement.Ice ? 0.42f : elem == PirateElement.Fire ? -0.40f : 0f;

            var em = ps.emission; em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, heavy ? 58 : 34) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle     = 58f;
            sh.radius    = 0.75f * mult;

            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(core, 0f), new GradientColorKey(mid, 0.45f), new GradientColorKey(dark, 1f) },
                new[] { new GradientAlphaKey(0.96f, 0f), new GradientAlphaKey(0.70f, 0.45f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var ren = go.GetComponent<ParticleSystemRenderer>();
            if (elem == PirateElement.Wind || elem == PirateElement.Lightning)
            {
                ren.renderMode    = ParticleSystemRenderMode.Stretch;
                ren.lengthScale   = elem == PirateElement.Lightning ? 4.2f : 3.2f;
                ren.velocityScale = 0.09f;
                if (sMat) ren.sharedMaterial = sMat;
            }
            else if (pMat) ren.sharedMaterial = pMat;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            if (elem == PirateElement.Fire && !heavy)
            {
                // Blazing curved arc of 4x4 eroded flame tongues + heat-haze refraction on Fire Hits 1 & 2!
                Vector3 gPos = center - Vector3.up * 1.15f;
                for (int f = -2; f <= 2; f++)
                {
                    Vector3 fp = gPos + forward * (1.55f + (2 - Mathf.Abs(f)) * 0.28f) + right * (f * 0.58f);
                    SpawnFireGeyserPillar(fp, pMat, sMat, smokeMat, core, mid, dark, 0.65f);
                }
                SpawnShockRing3D(gPos + forward * 1.3f, pMat, core, mid, 0.35f, 2.4f, 0.32f, Quaternion.identity);
                SpawnHeatDistortionWave(center + forward * 1.4f, 0.35f, 2.8f, 0.24f);
            }
            else if (elem == PirateElement.Ice && !heavy)
            {
                // 3 sharp 3D glacial crystals + cryo-mist + frost shatter wave on Ice Hits 1 & 2!
                Vector3 gPos = center - Vector3.up * 1.15f;
                SpawnIceSpikesCluster(gPos + forward * 1.75f, pMat, core, mid, 3, 0.85f, 1.35f, 0.72f);
                SpawnShockRing3D(gPos + forward * 1.45f, pMat, core, mid, 0.32f, 2.35f, 0.30f, Quaternion.identity);
                SpawnHeatDistortionWave(center + forward * 1.4f, 0.30f, 2.5f, 0.22f);
            }
            else if (elem == PirateElement.Lightning)
            {
                int count = heavy ? 7 : 4;
                for (int i = 0; i < count; i++)
                {
                    Vector3 a = center + forward * 1.0f - right * (1.5f * mult) + Vector3.up * Random.Range(-0.45f, 0.65f);
                    Vector3 b = center + forward * (1.9f * mult) + right * (1.5f * mult) + Vector3.up * Random.Range(-0.45f, 0.65f);
                    SpawnLightningArcs(a, b, sMat, core, mid, 1, 0.36f * mult, 0.24f, 0.12f);
                }
                SpawnHeatDistortionWave(center + forward * 1.5f, 0.35f, 2.9f, 0.22f);
            }
            else if (elem == PirateElement.Wind)
            {
                var vel = ps.velocityOverLifetime;
                vel.enabled  = true;
                vel.x        = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.y        = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
                vel.z        = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalY = new ParticleSystem.MinMaxCurve(8f, 16f);
                vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
                SpawnShockRing3D(center + forward * 1.35f, pMat, core, mid, 0.40f, 2.65f, 0.28f,
                    Quaternion.Euler(18f, Quaternion.LookRotation(forward).eulerAngles.y, comboStep == 1 ? -24f : 24f));
                SpawnHeatDistortionWave(center + forward * 1.45f, 0.38f, 3.1f, 0.25f);
            }

            // AAA 4x4 Flipbook accent on every slash + Screen-space Air Refraction on Hit-3 Finisher!
            SpawnFlipbookBurst(center + forward * 1.25f, elem, heavy ? 1.25f : 0.68f, heavy ? 8 : 4);
            if (heavy) SpawnHeatDistortionWave(center + forward * 1.6f, 0.55f, 5.2f, 0.38f);

            // HIT 3 EPIC SIGNATURE FINISHER SPECTACLE!!
            if (heavy)
            {
                Vector3 groundPos = center - Vector3.up * 1.20f;
                SpawnShockDome3D(groundPos + forward * 1.8f + Vector3.up * 0.8f, core, mid, 0.45f, 2.8f, 0.42f);
                SpawnShockRing3D(groundPos + forward * 1.6f, pMat, core, mid, 0.6f, 4.8f, 0.52f, Quaternion.identity);
                SpawnShockRing3D(groundPos + forward * 1.6f + Vector3.up * 0.6f, pMat, mid, core, 0.5f, 3.8f, 0.46f, Quaternion.Euler(35f, Random.Range(0f, 360f), 0f));

                if (elem == PirateElement.Fire)
                {
                    // 4 roaring volcanic magma geysers erupting forward!
                    for (int k = 0; k < 4; k++)
                        SpawnFireGeyserPillar(groundPos + forward * (1.8f + k * 1.85f), pMat, sMat, smokeMat, core, mid, dark, 1.25f + k * 0.16f);
                }
                else if (elem == PirateElement.Ice)
                {
                    // 6 towering 3D glacial ice spikes bursting out of the ground in a forward wedge!
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 p = groundPos + forward * (2.1f + k * 1.9f);
                        SpawnIceSpikesCluster(p, pMat, core, mid, 2, 0.65f + k * 0.25f, 1.85f + k * 0.35f, 1.25f);
                    }
                }
                else if (elem == PirateElement.Wind)
                {
                    // Towering 3.8m spinning Emerald Tornado charging forward!
                    SpawnWindTornadoVortex(groundPos + forward * 1.6f, pMat, sMat, core, mid, dark, forward * 11.5f, 1.15f, 1.55f);
                }
                else if (elem == PirateElement.Lightning)
                {
                    // 3 MASSIVE sky-to-ground Thunderbolts slamming down ahead!
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 strikePos = groundPos + forward * (2.4f + k * 2.2f) + right * ((k - 1) * 0.7f);
                        SpawnSkyThunderbolt(strikePos, sMat, core, mid, 14f, 0.34f);
                        SpawnShockRing3D(strikePos + Vector3.up * 0.1f, sMat, core, mid, 0.4f, 2.8f, 0.40f, Quaternion.identity);
                    }
                }
            }

            Object.Destroy(go, 0.95f);
        }

        public static void AttachWaveTrailVfx(GameObject waveGo, PirateElement elem, Material auraMat, Material sparkMat, Material smokeMat)
        {
            if (!waveGo) return;
            GetPalette(elem, out Color core, out Color mid, out Color dark);
            Material pMat = auraMat ? auraMat : sparkMat;
            Material sMat = sparkMat ? sparkMat : auraMat;

            var psGo = new GameObject($"VFX_{elem}_WaveWake");
            psGo.transform.SetParent(waveGo.transform, false);
            psGo.transform.localPosition = Vector3.up * 0.55f;
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.62f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(1.8f, 5.5f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.38f, 0.88f);
            main.startColor    = new ParticleSystem.MinMaxGradient(core, mid);
            main.maxParticles  = 160;
            var em = ps.emission; em.rateOverTime = 115f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(2.2f, 0.5f, 0.6f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(core, 0f), new GradientColorKey(mid, 0.45f), new GradientColorKey(dark, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var ren = psGo.GetComponent<ParticleSystemRenderer>();
            if (elem == PirateElement.Lightning || elem == PirateElement.Wind)
            {
                ren.renderMode = ParticleSystemRenderMode.Stretch;
                ren.lengthScale = 3.4f;
                if (sMat) ren.sharedMaterial = sMat;
            }
            else if (pMat) ren.sharedMaterial = pMat;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var l = waveGo.AddComponent<Light>();
            l.type = LightType.Point; l.color = mid; l.intensity = 18f; l.range = 11f; l.shadows = LightShadows.None;

            if (elem == PirateElement.Lightning)
                waveGo.AddComponent<LiveElectricTrailArc>().Init(sMat, core, mid, 3.4f, 0.55f, 0.14f);
        }

        // =====================================================================
        // SIGNATURE 3D ELEMENTAL GENERATORS
        // =====================================================================
        private static void SpawnFireGeyserPillar(Vector3 pos, Material flameMat, Material sparkMat, Material smokeMat, Color core, Color mid, Color dark, float scale)
        {
            EnsureProMaterials();
            var go = new GameObject("VFX_FireGeyser");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(0.45f, 0.88f);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(4.8f * scale, 11.5f * scale);
            main.startSize       = new ParticleSystem.MinMaxCurve(0.85f * scale, 1.85f * scale);
            main.startRotation   = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            main.startColor      = proFireFlipMat
                ? new ParticleSystem.MinMaxGradient(Color.white, new Color(1f, 0.85f, 0.65f, 1f))
                : new ParticleSystem.MinMaxGradient(core, mid);
            main.gravityModifier = -0.35f;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 12f; sh.radius = 0.42f * scale; sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(proFireFlipMat ? Color.white : core, 0f), new GradientColorKey(proFireFlipMat ? Color.white : mid, 0.45f), new GradientColorKey(dark, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.75f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var ren = go.GetComponent<ParticleSystemRenderer>();
            if (proFireFlipMat)
            {
                EnableFlipbook4x4(ps);
                ren.sharedMaterial = proFireFlipMat;
            }
            else if (flameMat) ren.sharedMaterial = flameMat;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            SpawnHeatDistortionWave(pos + Vector3.up * (1.2f * scale), 0.5f * scale, 3.2f * scale, 0.45f);

            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = mid; l.intensity = 18f * scale; l.range = 9f * scale; l.shadows = LightShadows.None;
            go.AddComponent<FadePointLight>().Init(l, 0.65f);
            Object.Destroy(go, 1.25f);
        }

        private static void SpawnIceSpikesCluster(Vector3 pos, Material mat, Color core, Color mid, int count, float spread, float height, float duration)
        {
            if (!cachedIceSpikeMesh) cachedIceSpikeMesh = BuildProceduralIceSpikeMesh();
            Material spikeMat = CreateGlowMaterial(core, mid, 2.6f);

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("VFX_IceSpike3D");
                float ang = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + Random.Range(-0.4f, 0.4f);
                Vector3 offset = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * Random.Range(0.15f, spread);
                go.transform.position = pos + offset;
                go.transform.rotation = Quaternion.Euler(Random.Range(-18f, 18f), Random.Range(0f, 360f), Random.Range(-18f, 18f));
                go.AddComponent<MeshFilter>().sharedMesh = cachedIceSpikeMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = spikeMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                float sXZ = Random.Range(0.32f, 0.58f) * (height * 0.55f);
                go.AddComponent<EruptAndFade3D>().Init(new Vector3(sXZ, height * Random.Range(0.8f, 1.25f), sXZ), duration);
            }
            Object.Destroy(spikeMat, duration + 0.2f);
        }

        private static void SpawnWindTornadoVortex(Vector3 pos, Material auraMat, Material sparkMat, Color core, Color mid, Color dark, Vector3 moveVel, float duration, float scale)
        {
            var go = new GameObject("VFX_WindTornadoVortex");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.78f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.35f * scale, 0.85f * scale);
            main.startColor    = new ParticleSystem.MinMaxGradient(core, mid);
            main.maxParticles  = 180;
            var em = ps.emission; em.rateOverTime = 140f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 22f; sh.radius = 0.45f * scale; sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime;
            vel.enabled  = true;
            vel.x        = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y        = new ParticleSystem.MinMaxCurve(3.8f * scale, 7.2f * scale);
            vel.z        = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(14f, 24f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(core, 0f), new GradientColorKey(mid, 0.5f), new GradientColorKey(dark, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.92f, 0.18f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var ren = go.GetComponent<ParticleSystemRenderer>();
            ren.renderMode = ParticleSystemRenderMode.Stretch;
            ren.lengthScale = 3.2f;
            ren.velocityScale = 0.08f;
            ren.sharedMaterial = auraMat ? auraMat : sparkMat;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = mid; l.intensity = 16f; l.range = 10f; l.shadows = LightShadows.None;
            go.AddComponent<FadePointLight>().Init(l, duration);
            if (moveVel.sqrMagnitude > 0.01f) go.AddComponent<SimpleDrift>().Init(moveVel);
            Object.Destroy(go, duration + 0.5f);
        }

        private static void SpawnSkyThunderbolt(Vector3 strikePos, Material mat, Color core, Color mid, float skyHeight, float duration)
        {
            Vector3 top = strikePos + new Vector3(Random.Range(-1.2f, 1.2f), skyHeight, Random.Range(-1.2f, 1.2f));
            // Main blinding bolt + 2 jagged outer branches!
            SpawnLightningArcs(top, strikePos, mat, core, mid, 1, 0.75f, duration, 0.34f);
            SpawnLightningArcs(top, strikePos, mat, mid, core, 2, 1.15f, duration * 0.85f, 0.14f);

            var flGo = new GameObject("VFX_ThunderFlash");
            flGo.transform.position = strikePos + Vector3.up * 1.6f;
            var l = flGo.AddComponent<Light>();
            l.type = LightType.Point; l.color = core; l.intensity = 34f; l.range = 18f; l.shadows = LightShadows.None;
            flGo.AddComponent<FadePointLight>().Init(l, duration);
            Object.Destroy(flGo, duration + 0.1f);
        }

        private static void SpawnShockDome3D(Vector3 pos, Color core, Color mid, float s0, float s1, float duration)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "VFX_ShockDome3D";
            go.transform.position = pos;
            var col = go.GetComponent<Collider>();
            if (col) Object.Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            Material mat = CreateGlowMaterial(core, mid, 3.6f);
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.AddComponent<ExpandAndFadeRing>().Init(mr, mat, s0, s1, duration, uniformSphere: true);
        }

        private static void SpawnShockRing3D(Vector3 pos, Material srcMat, Color core, Color mid, float s0, float s1, float duration, Quaternion rot)
        {
            if (!cachedRingMesh) cachedRingMesh = BuildProceduralRingMesh();
            var go = new GameObject("VFX_ShockRing3D");
            go.transform.SetPositionAndRotation(pos + Vector3.up * 0.10f, rot);
            go.AddComponent<MeshFilter>().sharedMesh = cachedRingMesh;
            var mr = go.AddComponent<MeshRenderer>();
            Material mat = CreateGlowMaterial(core, mid, 3.6f);
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.AddComponent<ExpandAndFadeRing>().Init(mr, mat, s0, s1, duration, uniformSphere: false);
        }

        private static void SpawnLightningArcs(Vector3 start, Vector3 end, Material mat, Color core, Color mid, int count, float jitter, float duration, float width)
        {
            for (int c = 0; c < count; c++)
            {
                var go = new GameObject("VFX_LightningArc");
                var lr = go.AddComponent<LineRenderer>();
                const int segs = 11;
                lr.positionCount = segs;
                lr.startWidth = width;
                lr.endWidth   = width * 0.25f;
                lr.useWorldSpace = true;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                if (mat) lr.sharedMaterial = mat;
                var grad = new Gradient();
                Color hdrCore = core * 2.6f; hdrCore.a = 1f;
                Color hdrMid  = mid  * 2.2f; hdrMid.a = 1f;
                grad.SetKeys(
                    new[] { new GradientColorKey(hdrCore, 0f), new GradientColorKey(hdrMid, 0.65f), new GradientColorKey(hdrCore, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.92f, 0.7f), new GradientAlphaKey(0f, 1f) });
                lr.colorGradient = grad;

                for (int i = 0; i < segs; i++)
                {
                    float t = i / (float)(segs - 1);
                    Vector3 p = Vector3.Lerp(start, end, t);
                    if (i > 0 && i < segs - 1) p += Random.insideUnitSphere * jitter;
                    lr.SetPosition(i, p);
                }
                Object.Destroy(go, duration);
            }
        }

        private static Material CreateGlowMaterial(Color core, Color mid, float hdrMult)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var m = new Material(sh);
            Color hdr = Color.Lerp(mid, core, 0.45f) * hdrMult;
            hdr.a = 0.92f;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", hdr);
            if (m.HasProperty("_Color"))     m.SetColor("_Color", hdr);
            if (m.HasProperty("_Surface"))   m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend"))     m.SetFloat("_Blend", 2f);
            if (m.HasProperty("_ZWrite"))    m.SetFloat("_ZWrite", 0f);
            m.renderQueue = 3050;
            return m;
        }

        private static Mesh BuildProceduralIceSpikeMesh()
        {
            var m = new Mesh { name = "ProceduralIceSpike" };
            const int sides = 6;
            var verts = new Vector3[sides + 2];
            verts[0] = Vector3.zero;
            verts[sides + 1] = Vector3.up;
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f;
                verts[i + 1] = new Vector3(Mathf.Cos(a) * 0.5f, 0.18f, Mathf.Sin(a) * 0.5f);
            }
            var tris = new int[sides * 6];
            for (int i = 0; i < sides; i++)
            {
                int ni = (i + 1) % sides;
                tris[i * 6 + 0] = 0; tris[i * 6 + 1] = ni + 1; tris[i * 6 + 2] = i + 1;
                tris[i * 6 + 3] = i + 1; tris[i * 6 + 4] = ni + 1; tris[i * 6 + 5] = sides + 1;
            }
            m.vertices = verts; m.triangles = tris; m.RecalculateNormals();
            return m;
        }

        private static Mesh BuildProceduralRingMesh()
        {
            const int segs = 32;
            var verts = new Vector3[(segs + 1) * 2];
            var tris  = new int[segs * 6];
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts[i * 2]     = new Vector3(c * 0.55f, 0.02f, s * 0.55f);
                verts[i * 2 + 1] = new Vector3(c * 1.00f, 0.14f, s * 1.00f);
            }
            for (int i = 0; i < segs; i++)
            {
                int v = i * 2, t = i * 6;
                tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v + 2; tris[t + 4] = v + 1; tris[t + 5] = v + 3;
            }
            var m = new Mesh { name = "ProceduralShockRing" };
            m.vertices = verts; m.triangles = tris; m.RecalculateNormals();
            return m;
        }
    }

    internal sealed class BodyLightningCrackle : MonoBehaviour
    {
        private Transform root;
        private Material mat;
        private Color core, mid;
        private float timer;

        public void Init(Transform target, Material m, Color c1, Color c2)
        {
            root = target; mat = m; core = c1; mid = c2;
            timer = Random.Range(0.15f, 0.40f);
        }

        private void Update()
        {
            if (!root) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = Random.Range(0.22f, 0.52f);

            Vector3 a = root.position + Vector3.up * Random.Range(0.35f, 1.55f) + Random.insideUnitSphere * 0.35f;
            Vector3 b = root.position + Vector3.up * Random.Range(0.35f, 1.55f) + Random.insideUnitSphere * 0.45f;
            var go = new GameObject("VFX_BodyArc");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 7;
            lr.startWidth = 0.055f; lr.endWidth = 0.015f;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (mat) lr.sharedMaterial = mat;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(core, 0f), new GradientColorKey(mid, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
            lr.colorGradient = g;
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                Vector3 p = Vector3.Lerp(a, b, t);
                if (i > 0 && i < 6) p += Random.insideUnitSphere * 0.14f;
                lr.SetPosition(i, p);
            }
            Destroy(go, 0.10f);
        }
    }

    internal sealed class EruptAndFade3D : MonoBehaviour
    {
        private Vector3 targetScale;
        private float duration, age;

        public void Init(Vector3 target, float life)
        {
            targetScale = target;
            duration = Mathf.Max(0.2f, life);
            transform.localScale = new Vector3(target.x, 0.02f, target.z);
        }

        private void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / duration);
            if (t < 0.14f)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.14f);
                transform.localScale = new Vector3(targetScale.x, targetScale.y * k, targetScale.z);
            }
            else if (t > 0.72f)
            {
                float k = 1f - (t - 0.72f) / 0.28f;
                transform.localScale = targetScale * Mathf.Max(0.01f, k);
            }
            if (age >= duration) Destroy(gameObject);
        }
    }

    internal sealed class ExpandAndFadeRing : MonoBehaviour
    {
        private MeshRenderer mr;
        private Material mat;
        private float s0, s1, duration, age;
        private bool isSphere;

        public void Init(MeshRenderer r, Material m, float startS, float endS, float life, bool uniformSphere = false)
        {
            mr = r; mat = m; s0 = startS; s1 = endS; duration = Mathf.Max(0.1f, life); isSphere = uniformSphere;
            transform.localScale = Vector3.one * s0;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / duration);
            float sc = Mathf.Lerp(s0, s1, 1f - Mathf.Pow(1f - t, 2.2f));
            transform.localScale = isSphere ? Vector3.one * sc : new Vector3(sc, Mathf.Lerp(1.35f, 0.25f, t), sc);
            if (mat && mat.HasProperty("_BaseColor"))
            {
                Color c = mat.GetColor("_BaseColor");
                c.a = Mathf.Clamp01((1f - t) * (isSphere ? 0.65f : 1.0f));
                mat.SetColor("_BaseColor", c);
            }
            if (age >= duration)
            {
                if (mat) Destroy(mat);
                Destroy(gameObject);
            }
        }
    }

    internal sealed class SimpleDrift : MonoBehaviour
    {
        private Vector3 vel;
        public void Init(Vector3 v) => vel = v;
        private void Update() => transform.position += vel * Time.deltaTime;
    }

    internal sealed class BulletSpinAndPulse : MonoBehaviour
    {
        private float spinSpeed, pulseAmp;
        private Vector3 baseScale;

        public void Init(float degPerSec, float pulse)
        {
            spinSpeed = degPerSec; pulseAmp = pulse; baseScale = transform.localScale;
        }

        private void Update()
        {
            transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime, Space.Self);
            if (pulseAmp > 0.001f)
                transform.localScale = baseScale * (1f + Mathf.Sin(Time.time * 42f) * pulseAmp);
        }
    }

    internal sealed class FadePointLight : MonoBehaviour
    {
        private Light target;
        private float startIntensity, duration, age;

        public void Init(Light l, float life)
        {
            target = l; startIntensity = l ? l.intensity : 0f; duration = Mathf.Max(0.02f, life);
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (target) target.intensity = Mathf.Lerp(startIntensity, 0f, Mathf.Clamp01(age / duration));
        }
    }

    internal sealed class LiveElectricTrailArc : MonoBehaviour
    {
        private LineRenderer lr;
        private float length, jitter;
        private Vector3 lastPos;

        public void Init(Material mat, Color core, Color mid, float arcLength, float arcJitter, float width)
        {
            length = arcLength; jitter = arcJitter; lastPos = transform.position;
            lr = gameObject.AddComponent<LineRenderer>();
            lr.positionCount = 8;
            lr.startWidth = width; lr.endWidth = width * 0.18f;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            if (mat) lr.sharedMaterial = mat;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(core, 0f), new GradientColorKey(mid, 0.55f), new GradientColorKey(mid, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.75f, 0.6f), new GradientAlphaKey(0f, 1f) });
            lr.colorGradient = g;
        }

        private void LateUpdate()
        {
            if (!lr) return;
            Vector3 head = transform.position;
            Vector3 moveDir = head - lastPos;
            Vector3 back = moveDir.sqrMagnitude > 0.0001f ? -moveDir.normalized : -transform.forward;
            lastPos = head;
            Vector3 tail = head + back * length;
            for (int i = 0; i < lr.positionCount; i++)
            {
                float t = i / (float)(lr.positionCount - 1);
                Vector3 p = Vector3.Lerp(head, tail, t);
                if (i > 0) p += Random.insideUnitSphere * (jitter * t);
                lr.SetPosition(i, p);
            }
        }
    }

    internal sealed class BillboardDistortionWave : MonoBehaviour
    {
        private float s0, s1, duration, age;

        public void Init(float startScale, float endScale, float life)
        {
            s0 = startScale;
            s1 = endScale;
            duration = Mathf.Max(0.08f, life);
            transform.localScale = Vector3.one * s0;
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / duration);
            float sc = Mathf.Lerp(s0, s1, 1f - Mathf.Pow(1f - t, 2.2f));
            transform.localScale = Vector3.one * sc;
            var cam = Camera.main;
            if (cam) transform.forward = cam.transform.forward;
            if (age >= duration) Destroy(gameObject);
        }
    }

    internal sealed class GlacialAuraAnimator : MonoBehaviour
    {
        private Transform outerRing, innerRing;
        private Transform[] crystals;
        private Material matA, matB;
        private float[] baseY;

        public void Init(Transform r1, Transform r2, Transform[] shards, Material mA, Material mB)
        {
            outerRing = r1; innerRing = r2; crystals = shards; matA = mA; matB = mB;
            if (crystals != null)
            {
                baseY = new float[crystals.Length];
                for (int i = 0; i < crystals.Length; i++) baseY[i] = crystals[i].localPosition.y;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;
            if (outerRing)
            {
                outerRing.Rotate(0f, 48f * dt, 0f, Space.Self);
                float p = 1.85f + Mathf.Sin(t * 3.2f) * 0.08f;
                outerRing.localScale = new Vector3(p, 0.45f, p);
            }
            if (innerRing) innerRing.Rotate(0f, -82f * dt, 0f, Space.Self);
            transform.Rotate(0f, 55f * dt, 0f, Space.Self);
            if (crystals != null)
            {
                for (int i = 0; i < crystals.Length; i++)
                {
                    if (!crystals[i]) continue;
                    Vector3 lp = crystals[i].localPosition;
                    lp.y = baseY[i] + Mathf.Sin(t * 3.8f + i * 1.05f) * 0.16f;
                    crystals[i].localPosition = lp;
                    crystals[i].Rotate(0f, 110f * dt, 0f, Space.Self);
                }
            }
        }

        private void OnDestroy()
        {
            if (matA) Destroy(matA);
            if (matB) Destroy(matB);
        }
    }

    internal sealed class SimpleSpinY : MonoBehaviour
    {
        private float degPerSec;
        public void Init(float speed) => degPerSec = speed;
        private void Update() => transform.Rotate(0f, degPerSec * Time.deltaTime, 0f, Space.Self);
    }
}
