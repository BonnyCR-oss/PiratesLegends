using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using PirateLegends.World;

namespace PirateLegends.EditorTools
{
    /// <summary>
    /// Non-destructive AAA Volcanic Overhaul for Isla Forjafuego (2nd Island):
    /// - Applies realistic 1024px Volcanic Basalt PBR + HDR animated ForjafuegoLava rivers to Volcan_Forjafuego_Gigante!
    /// - Removes any weird static distortion bubbles & replaces them with REAL blazing 4x4 fire plumes, molten lava glow, and ember showers at the harbor entrance & volcano summit!
    /// - Locks live Volcano Eruptions (fire fountain, ballistic lava bombs, dark volcanic smoke) to the ACTUAL 220m summit crater!
    /// - Leaves all 4 Forjafuego enemies untouched.
    /// </summary>
    public static class ForjafuegoVfxUpgradeSetup
    {
        [MenuItem("Tools/Pirate Legends/Mejorar VFX AAA de Isla Forjafuego")]
        public static void UpgradeForjafuegoVfx()
        {
            var ffTerrainGo = GameObject.Find("Isla_Forjafuego");
            var ffSetGo = GameObject.Find("Poblado_Forjafuego");
            if (!ffTerrainGo || !ffSetGo)
            {
                Debug.LogError("No se encontró Isla_Forjafuego o Poblado_Forjafuego en la escena activa.");
                return;
            }

            var terrain = ffTerrainGo.GetComponent<Terrain>();
            Vector3 center = terrain.transform.position + new Vector3(terrain.terrainData.size.x * 0.5f, 0f, terrain.terrainData.size.z * 0.5f);
            System.Func<float, float, float, Vector3> worldAt = (lx, lz, yOff) =>
            {
                float wx = center.x + lx;
                float wz = center.z + lz;
                float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y + yOff;
                return new Vector3(wx, wy, wz);
            };

            var fireFlipMat  = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_FireFlipbook");
            var smokeFlipMat = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_SmokeFlipbook");

            // 1. Build/Update Realistic 1024px Volcano Basalt PBR Material & Assign to Volcan_Forjafuego_Gigante (with 6 flowing HDR Lava Rivers!)
            var volcanoBasaltMat = EnsureVolcanoBasaltMat();
            var lavaMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials/MAT_FF_LavaCore.mat");
            Vector3 summitCraterPos = new Vector3(center.x - 20f, 212f, center.z + 285f);

            var volcanoTr = ffSetGo.transform.Find("Volcan_Forjafuego_Gigante");
            if (volcanoTr)
            {
                foreach (var mr in volcanoTr.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = mr.sharedMaterials;
                    var next = new Material[mats.Length];
                    for (int i = 0; i < mats.Length; i++)
                    {
                        // Slot 0 = Realistic Volcanic Basalt Rock, Slot 1 = Flowing HDR Magma Rivers & Crater Lake!
                        if (i == 1 && lavaMat) next[i] = lavaMat;
                        else next[i] = volcanoBasaltMat ? volcanoBasaltMat : mats[i];
                    }
                    mr.sharedMaterials = next;
                    EditorUtility.SetDirty(mr);
                    // Compute exact top summit crater position from the sculpted volcano bounds!
                    summitCraterPos = new Vector3(mr.bounds.center.x, mr.bounds.max.y - 16f, mr.bounds.center.z);
                }
            }

            // 2. Upgrade ALL existing Fire & Smoke ParticleSystems in Poblado_Forjafuego to 4x4 Flipbooks + HDR Erosion!
            int upgradedFire = 0, upgradedSmoke = 0;
            foreach (var ps in ffSetGo.GetComponentsInChildren<ParticleSystem>(true))
            {
                string n = ps.gameObject.name;
                var ren = ps.GetComponent<ParticleSystemRenderer>();
                if (!ren) continue;

                if (fireFlipMat && (n.Contains("Llamas") || n.Contains("Fuego_Faro") || n.Contains("Chispas_Pilon")))
                {
                    ren.sharedMaterial = fireFlipMat;
                    EnableFlipbook4x4(ps);
                    var m = ps.main;
                    m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.94f, 0.72f, 1f), new Color(1f, 0.45f, 0.12f, 1f));
                    upgradedFire++;
                }
                else if (smokeFlipMat && n.Contains("Humo"))
                {
                    ren.sharedMaterial = smokeFlipMat;
                    EnableFlipbook4x4(ps);
                    upgradedSmoke++;
                }
                EditorUtility.SetDirty(ps);
            }

            // 3. Clean old AAA overlay group (deletes any weird static HeatShimmer bubbles cleanly!)
            var oldGroup = ffSetGo.transform.Find("VFX_Forjafuego_AAA_Overhaul");
            if (oldGroup) Object.DestroyImmediate(oldGroup.gameObject);

            var vfxRoot = new GameObject("VFX_Forjafuego_AAA_Overhaul").transform;
            vfxRoot.SetParent(ffSetGo.transform, true);

            // 4. REAL Roaring Fire Plumes + Reference-Matched White-Hot Crater Core + Parabolic Spark Fountain!
            if (fireFlipMat)
            {
                SpawnContinuousFirePlume("VFX_Fuego_Real_CanalEntrada_O", vfxRoot, worldAt(15.5f, -314f, 0.6f), 2.4f, 4.5f, 18f, fireFlipMat);
                SpawnContinuousFirePlume("VFX_Fuego_Real_CanalEntrada_E", vfxRoot, worldAt(28.5f, -314f, 0.6f), 2.4f, 4.5f, 18f, fireFlipMat);
                SpawnContinuousFirePlume("VFX_Fuego_Real_CraterVolcan",   vfxRoot, summitCraterPos + Vector3.up * 6f, 26f, 48f, 28f, fireFlipMat);
                SpawnCraterWhiteHotCore("VFX_Nucleo_Blanco_Crater",       vfxRoot, summitCraterPos + Vector3.up * 8f);
                SpawnCraterSparkFountain("VFX_Fuente_Chispas_Volcan",     vfxRoot, summitCraterPos + Vector3.up * 10f, fireFlipMat);
            }
            if (smokeFlipMat)
            {
                SpawnContinuousVolcanoSmoke("VFX_Humo_Real_CraterVolcan", vfxRoot, summitCraterPos + Vector3.up * 22f, smokeFlipMat);
            }

            // 5. Warm Flickering HDR Magma & Forge Lights across Harbor Entrance, City & Volcano Summit!
            var forgeLights = new List<Light>();
            var lightSpecs = new (string name, Vector3 pos, Color col, float intensity, float range)[]
            {
                ("Luz_HDR_PilonEntrada_O", worldAt(6f, -326f, 16f),    new Color(1f, 0.36f, 0.06f), 28f, 56f),
                ("Luz_HDR_PilonEntrada_E", worldAt(38f, -326f, 16f),   new Color(1f, 0.36f, 0.06f), 28f, 56f),
                ("Luz_HDR_CanalLava_Sur",  worldAt(22f, -314f, 5f),    new Color(1f, 0.28f, 0.04f), 26f, 48f),
                ("Luz_HDR_PortonCiudad",   worldAt(60f, -140f, 12f),   new Color(1f, 0.40f, 0.08f), 28f, 60f),
                ("Luz_HDR_PlazaForja",     worldAt(96f, -42f, 14f),    new Color(1f, 0.38f, 0.08f), 36f, 85f),
                ("Luz_HDR_ForjaOeste",     worldAt(-146f, -142f, 12f), new Color(1f, 0.32f, 0.06f), 24f, 60f),
            };
            foreach (var ls in lightSpecs)
            {
                var lgo = new GameObject(ls.name);
                lgo.transform.SetParent(vfxRoot, true);
                lgo.transform.position = ls.pos;
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point; l.color = ls.col; l.intensity = ls.intensity; l.range = ls.range; l.shadows = LightShadows.None;
                forgeLights.Add(l);
            }

            // Volcano Summit Crater Flash Light (illuminates the real 220m summit during eruptions!)
            var craterLightGo = new GameObject("Luz_HDR_CalderaVolcan");
            craterLightGo.transform.SetParent(vfxRoot, true);
            craterLightGo.transform.position = summitCraterPos + Vector3.up * 26f;
            var craterLight = craterLightGo.AddComponent<Light>();
            craterLight.type = LightType.Point;
            craterLight.color = new Color(1f, 0.30f, 0.04f);
            craterLight.intensity = 42f;
            craterLight.range = 280f;
            craterLight.shadows = LightShadows.None;

            // 6. Lava Vent Geyser positions across Harbor, City & Volcano Slope
            var vents = new[]
            {
                worldAt(2f, -304f, 0.5f),
                worldAt(42f, -308f, 0.5f),
                worldAt(16f, -214f, 0.5f),
                worldAt(68f, -95f, 0.5f),
                worldAt(132f, -35f, 0.5f),
                worldAt(26f, 62f, 0.5f),
                worldAt(4f, 134f, 0.5f),
                worldAt(-76f, -180f, 0.5f),
            };

            // 7. Attach & Configure ForjafuegoAtmosphereController on Poblado_Forjafuego
            var ctrl = ffSetGo.GetComponent<ForjafuegoAtmosphereController>() ?? ffSetGo.AddComponent<ForjafuegoAtmosphereController>();
            ctrl.Configure(center, 920f, summitCraterPos, vents, craterLight, forgeLights.ToArray());
            EditorUtility.SetDirty(ctrl);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log($"FORJAFUEGO_AAA_VOLCANO_AND_VFX_READY: summitCrater={summitCraterPos}, upgradedFire={upgradedFire}, upgradedSmoke={upgradedSmoke}");
        }

        private static Material EnsureVolcanoBasaltMat()
        {
            string albPath = "Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Textures/T_FF_VolcanoBasalt_Albedo.png";
            string nrmPath = "Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Textures/T_FF_VolcanoBasalt_Normal.png";
            var nImp = AssetImporter.GetAtPath(nrmPath) as TextureImporter;
            if (nImp != null && nImp.textureType != TextureImporterType.NormalMap)
            {
                nImp.textureType = TextureImporterType.NormalMap;
                nImp.SaveAndReimport();
            }

            string matPath = "Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials/MAT_FF_VolcanoBasalt.mat";
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!m) { m = new Material(lit); AssetDatabase.CreateAsset(m, matPath); }
            else if (m.shader != lit) m.shader = lit;

            var alb = AssetDatabase.LoadAssetAtPath<Texture2D>(albPath);
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
            if (alb) m.SetTexture("_BaseMap", alb);
            if (nrm) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1.35f); }
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.22f);
            m.SetFloat("_Metallic", 0.06f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void SpawnContinuousFirePlume(string name, Transform parent, Vector3 pos, float sizeMin, float sizeMax, float rate, Material fireMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var m = ps.main;
            m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.65f);
            m.startSpeed    = new ParticleSystem.MinMaxCurve(sizeMin * 1.1f, sizeMax * 1.4f);
            m.startSize     = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor    = new ParticleSystem.MinMaxGradient(new Color(1f, 0.94f, 0.72f, 1f), new Color(1f, 0.42f, 0.08f, 1f));
            m.maxParticles  = 140;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 14f; sh.radius = sizeMin * 0.55f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.95f, 0.65f), 0f), new GradientColorKey(new Color(1f, 0.36f, 0.05f), 0.55f), new GradientColorKey(new Color(0.45f, 0.05f, 0.01f), 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.80f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            EnableFlipbook4x4(ps);
            var ren = go.GetComponent<ParticleSystemRenderer>();
            ren.sharedMaterial = fireMat;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void SpawnCraterWhiteHotCore(string name, Transform parent, Vector3 pos)
        {
            // Blinding white-gold incandescent magma core inside the summit mouth (matching reference photo!)
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(24f, 16f, 24f);
            string p = "Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials/MAT_FF_CraterWhiteCore.mat";
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
            else if (m.shader != sh) m.shader = sh;
            m.SetColor("_BaseColor", new Color(7.5f, 4.8f, 2.0f, 1f));
            EditorUtility.SetDirty(m);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static void SpawnCraterSparkFountain(string name, Transform parent, Vector3 pos, Material trailMat)
        {
            // Continuous parabolic fountain of crisp thin golden-orange volcanic spark arcs (matching reference photo!)
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var m = ps.main;
            m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime   = new ParticleSystem.MinMaxCurve(2.2f, 4.2f);
            m.startSpeed      = new ParticleSystem.MinMaxCurve(55f, 115f);
            m.startSize       = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
            m.gravityModifier = 3.2f;
            m.startColor      = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.55f, 1f), new Color(1f, 0.35f, 0.04f, 1f));
            m.maxParticles    = 260;

            var em = ps.emission; em.rateOverTime = 48f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 38f; sh.radius = 8f; sh.rotation = new Vector3(-90f, 0f, 0f);

            var trails = ps.trails;
            trails.enabled = true;
            trails.ratio = 1.0f;
            trails.lifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            trails.minVertexDistance = 1.2f;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 0.0f)));
            var tg = new Gradient();
            tg.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.95f, 0.65f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.04f), 0.5f), new GradientColorKey(new Color(0.6f, 0.05f, 0.01f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) });
            trails.colorOverTrail = tg;

            var ren = go.GetComponent<ParticleSystemRenderer>();
            ren.sharedMaterial = trailMat;
            ren.trailMaterial = trailMat;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void SpawnContinuousVolcanoSmoke(string name, Transform parent, Vector3 pos, Material smokeMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var m = ps.main;
            m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startLifetime = new ParticleSystem.MinMaxCurve(8.5f, 14.0f);
            m.startSpeed    = new ParticleSystem.MinMaxCurve(18f, 36f);
            m.startSize     = new ParticleSystem.MinMaxCurve(48f, 96f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            m.startColor    = new Color(0.18f, 0.13f, 0.12f, 0.68f);
            m.maxParticles  = 90;
            var em = ps.emission; em.rateOverTime = 7f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 22f; sh.radius = 16f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.32f, 0.15f, 0.09f), 0f), new GradientColorKey(new Color(0.08f, 0.08f, 0.09f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.72f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            EnableFlipbook4x4(ps);
            var ren = go.GetComponent<ParticleSystemRenderer>();
            ren.sharedMaterial = smokeMat;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
    }
}
