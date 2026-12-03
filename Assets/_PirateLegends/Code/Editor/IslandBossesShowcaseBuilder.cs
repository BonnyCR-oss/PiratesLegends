using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PirateLegends.Gameplay.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateLegends.Editor
{
    /// <summary>
    /// Configures all 8 Island Bosses, Commanders, and Darius Vhal (Normal + Final Phase),
    /// builds URP materials, AnimatorControllers, Prefabs, and SCN_IslandBosses_Showcase.unity.
    /// </summary>
    public static class IslandBossesShowcaseBuilder
    {
        private const string BossesRoot = "Assets/_PirateLegends/Art/Characters/Enemies/Bosses";
        private const string ScenePath = "Assets/_PirateLegends/Scenes/Tests/SCN_IslandBosses_Showcase.unity";

        [Serializable]
        private class ManifestMat
        {
            public string materialName;
            public string baseTexture;
            public string normalTexture;
        }

        [Serializable]
        private class BossManifest
        {
            public string bossName;
            public string sourceGlb;
            public string[] clips;
            public ManifestMat[] materials;
        }

        private struct BossSpec
        {
            public string id;
            public string displayName;
            public string roleTitle;
            public string islandName;
            public float targetHeight;
            public Vector3 stagePos;
            public Color pedestalColor;
            public Color labelColor;
            public bool hasEmissionTint;
            public Color emissionTint;
            public string idle, run, sprint, atk1, atk2, crit, sp1, sp2, sp3, ult, channel, taunt, death;
        }

        private static readonly BossSpec[] BossSpecs =
        {
            // Row 1 (front-left & front-right): Escarcha & Tormentaria
            new BossSpec
            {
                id = "Boss_OrlovCronoescarcha", displayName = "Orlov Cronoescarcha",
                roleTitle = "Jefe Principal", islandName = "Isla Escarcha",
                targetHeight = 2.30f, stagePos = new Vector3(-9.5f, 0f, -2.5f),
                pedestalColor = new Color(0.28f, 0.50f, 0.68f), labelColor = new Color(0.65f, 0.95f, 1.0f),
                idle = "Idle1", run = "Run", sprint = "Run",
                atk1 = "Attack1", atk2 = "Attack2", crit = "Crit",
                sp1 = "Spell1", sp2 = "Spell2", sp3 = "Spell3", ult = "Spell4",
                channel = "Channel", taunt = "Taunt", death = "Death"
            },
            new BossSpec
            {
                id = "Boss_BjornRompehielo", displayName = "Bjorn Rompehielo",
                roleTitle = "Jefe Secundario", islandName = "Isla Escarcha",
                targetHeight = 2.15f, stagePos = new Vector3(-5.0f, 0f, -2.5f),
                pedestalColor = new Color(0.22f, 0.38f, 0.54f), labelColor = new Color(0.75f, 0.92f, 1.0f),
                idle = "Idle1", run = "Run", sprint = "Run",
                atk1 = "Attack1", atk2 = "Attack2", crit = "Crit",
                sp1 = "Spell1", sp2 = "Spell2", sp3 = "Spell3", ult = "Spell4",
                channel = "Attack3", taunt = "Taunt", death = "Death"
            },
            new BossSpec
            {
                id = "Boss_VaelorRayoeterno", displayName = "Almirante Vaelor Rayoeterno",
                roleTitle = "Jefe Principal", islandName = "Isla Tormentaria",
                targetHeight = 2.30f, stagePos = new Vector3(5.0f, 0f, -2.5f),
                pedestalColor = new Color(0.16f, 0.28f, 0.48f), labelColor = new Color(0.55f, 0.84f, 1.0f),
                idle = "Idle1", run = "Run_Normal", sprint = "Run_Homeguard",
                atk1 = "Attack1", atk2 = "Attack2", crit = "Crit",
                sp1 = "Spell1", sp2 = "Spell2", sp3 = "Spell3", ult = "Spell4_Idle",
                channel = "Channel", taunt = "Taunt", death = "Death"
            },
            new BossSpec
            {
                id = "Boss_MalcorCuervotormenta", displayName = "Lord Malcor Cuervotormenta",
                roleTitle = "Jefe Secundario", islandName = "Isla Tormentaria",
                targetHeight = 2.20f, stagePos = new Vector3(9.5f, 0f, -2.5f),
                pedestalColor = new Color(0.12f, 0.20f, 0.36f), labelColor = new Color(0.62f, 0.80f, 1.0f),
                idle = "Idle_Loop", run = "RunNormal", sprint = "RunFast",
                atk1 = "Attack1", atk2 = "Attack2", crit = "Crit",
                sp1 = "Spell1", sp2 = "Spell2", sp3 = "Spell3", ult = "Swain_DemonLand_anm",
                channel = "DemonWindup", taunt = "Taunt", death = "Death"
            },

            // Row 2 (mid-back): Corona Negra — Comandantes (Mano Izquierda & Mano Derecha)
            new BossSpec
            {
                id = "Boss_VarekMareaoscura", displayName = "Varek Mareaoscura",
                roleTitle = "Mano Izquierda", islandName = "Corona Negra",
                targetHeight = 2.15f, stagePos = new Vector3(-6.0f, 0f, 4.5f),
                pedestalColor = new Color(0.14f, 0.24f, 0.24f), labelColor = new Color(0.50f, 1.0f, 0.85f),
                idle = "Idle1", run = "Run_Base", sprint = "Run_Haste",
                atk1 = "Attack1", atk2 = "Attack2", crit = "Crit",
                sp1 = "Spell1_Long_Hit", sp2 = "Spell2", sp3 = "Spell3", ult = "Spell4",
                channel = "Spell1_Long_NoMove", taunt = "Taunt_Base", death = "Death"
            },
            new BossSpec
            {
                id = "Boss_KaelenSombrafilo", displayName = "Kaelen Sombrafilo",
                roleTitle = "Mano Derecha", islandName = "Corona Negra",
                targetHeight = 2.15f, stagePos = new Vector3(6.0f, 0f, 4.5f),
                pedestalColor = new Color(0.24f, 0.12f, 0.22f), labelColor = new Color(1.0f, 0.62f, 0.78f),
                idle = "Zed_idle1_anm", run = "Zed_run_anm", sprint = "Run_Haste",
                atk1 = "Zed_attack1_anm", atk2 = "Zed_attack2_anm", crit = "Zed_crit_anm",
                sp1 = "Zed_spell1_anm", sp2 = "Zed_spell2_cast_anm", sp3 = "Zed_spell3_anm", ult = "Spell4_Strike",
                channel = "Spell4", taunt = "Taunt", death = "Death"
            },

            // Row 3 (elevated center throne): Final Boss Darius Vhal — Fase Normal & Fase Final
            new BossSpec
            {
                id = "Boss_DariusVhal_Normal", displayName = "Darius Vhal (Fase Normal)",
                roleTitle = "JEFE FINAL — Fase 1", islandName = "Corona Negra",
                targetHeight = 2.75f, stagePos = new Vector3(-2.4f, 0.35f, 9.5f),
                pedestalColor = new Color(0.20f, 0.14f, 0.26f), labelColor = new Color(0.92f, 0.78f, 1.0f),
                idle = "Battle_Idle", run = "Walk", sprint = "Run_Homeguard",
                atk1 = "AutoAttack1_anm", atk2 = "Attack2", crit = "Crit",
                sp1 = "Spell1", sp2 = "Spell2_Cast_anm", sp3 = "Spell3_Cast_anm", ult = "Spell4",
                channel = "Channel_Loop", taunt = "Taunt", death = "Death"
            },
            new BossSpec
            {
                id = "Boss_DariusVhal_FaseFinal", displayName = "Darius Vhal (FASE FINAL)",
                roleTitle = "JEFE FINAL — Transformacion", islandName = "Corona Negra",
                targetHeight = 3.20f, stagePos = new Vector3(2.4f, 0.35f, 9.5f),
                pedestalColor = new Color(0.32f, 0.08f, 0.14f), labelColor = new Color(1.0f, 0.42f, 0.35f),
                hasEmissionTint = true, emissionTint = new Color(0.35f, 0.08f, 0.05f),
                idle = "Battle_Idle", run = "Walk", sprint = "Run_Homeguard",
                atk1 = "AutoAttack1_anm", atk2 = "Attack2", crit = "Crit",
                sp1 = "Spell1", sp2 = "Spell2_Cast_anm", sp3 = "Spell3_Cast_anm", ult = "Spell4",
                channel = "Channel_Loop", taunt = "Taunt", death = "Death"
            },
        };

        [InitializeOnLoadMethod]
        private static void AutoBuildIfMissing()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!File.Exists(ScenePath) && File.Exists($"{BossesRoot}/Boss_DariusVhal_Normal/Models/Boss_DariusVhal_Normal.fbx"))
                {
                    BuildAll();
                }
            };
        }

        [MenuItem("Tools/Pirate Legends/Construir Jefes de Islas y Escena Showcase")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[IslandBossesShowcase] Sal de Play Mode antes de construir la escena de jefes.");
                return;
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (!urpLit)
            {
                Debug.LogError("[IslandBossesShowcase] No se encontró Universal Render Pipeline/Lit.");
                return;
            }

            var prefabs = new Dictionary<string, GameObject>();

            foreach (var spec in BossSpecs)
            {
                string bossDir = $"{BossesRoot}/{spec.id}";
                string fbxPath = $"{bossDir}/Models/{spec.id}.fbx";
                string texDir = $"{bossDir}/Textures";
                string matDir = $"{bossDir}/Materials";
                string manifestPath = $"{bossDir}/manifest.json";

                if (!File.Exists(fbxPath))
                {
                    Debug.LogWarning($"[IslandBossesShowcase] Falta FBX: {fbxPath}");
                    continue;
                }

                EnsureFolder(matDir);
                ConfigureFbxImporter(fbxPath);

                BossManifest manifest = File.Exists(manifestPath)
                    ? JsonUtility.FromJson<BossManifest>(File.ReadAllText(manifestPath))
                    : null;

                var createdMaterials = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
                Material fallbackMat = null;

                if (manifest != null && manifest.materials != null)
                {
                    for (int i = 0; i < manifest.materials.Length; i++)
                    {
                        var mm = manifest.materials[i];
                        string baseTexPath = string.IsNullOrEmpty(mm.baseTexture) ? "" : $"{texDir}/{mm.baseTexture}";
                        string normTexPath = string.IsNullOrEmpty(mm.normalTexture) ? "" : $"{texDir}/{mm.normalTexture}";

                        if (!string.IsNullOrEmpty(normTexPath)) ConfigureNormalTexture(normTexPath);

                        Texture2D baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(baseTexPath);
                        Texture2D normTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normTexPath);

                        string safeMatName = string.IsNullOrEmpty(mm.materialName) ? $"Slot{i}" : Sanitize(mm.materialName);
                        string matPath = $"{matDir}/MAT_{spec.id}_{safeMatName}.mat";
                        Material mat = CreateOrUpdateMaterial(matPath, urpLit, baseTex, normTex, spec);

                        if (!string.IsNullOrEmpty(mm.materialName) && !createdMaterials.ContainsKey(mm.materialName))
                            createdMaterials[mm.materialName] = mat;
                        if (fallbackMat == null) fallbackMat = mat;
                    }
                }

                string controllerPath = $"{bossDir}/{spec.id}_Controller.controller";
                AnimatorController controller = BuildAnimatorController(fbxPath, controllerPath, spec.idle);

                GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (!fbxAsset) continue;

                string prefabPath = $"{bossDir}/PF_{spec.id}.prefab";
                GameObject prefab = CreateBossPrefab(fbxAsset, prefabPath, createdMaterials, fallbackMat, controller, spec.targetHeight);
                prefabs[spec.id] = prefab;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            BuildShowcaseScene(urpLit, prefabs);
            Debug.Log($"[IslandBossesShowcase] COMPLETADO: {prefabs.Count} jefes configurados y escena {ScenePath} creada.");
        }

        private static string Sanitize(string s)
        {
            var chars = s.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray();
            return new string(chars).Trim('_');
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int idx = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, idx));
            AssetDatabase.CreateFolder(path.Substring(0, idx), path.Substring(idx + 1));
        }

        private static void ConfigureNormalTexture(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            if (importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureFbxImporter(string fbxPath)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) return;

            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.Generic)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                changed = true;
            }
            if (!importer.importAnimation)
            {
                importer.importAnimation = true;
                changed = true;
            }

            var defaultClips = importer.defaultClipAnimations;
            if (defaultClips != null && defaultClips.Length > 0)
            {
                var clips = new ModelImporterClipAnimation[defaultClips.Length];
                for (int i = 0; i < defaultClips.Length; i++)
                {
                    var c = defaultClips[i];
                    string lower = c.name.ToLowerInvariant();
                    bool shouldLoop = lower.Contains("idle") || lower.Contains("run") || lower.Contains("walk") || lower.Contains("channel_loop") || lower.EndsWith("channel");
                    c.loopTime = shouldLoop;
                    c.loopPose = shouldLoop;
                    clips[i] = c;
                }
                importer.clipAnimations = clips;
                changed = true;
            }

            if (changed) importer.SaveAndReimport();
        }

        private static AnimatorController BuildAnimatorController(string fbxPath, string controllerPath, string preferredIdle)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            var clips = AssetDatabase.LoadAllAssetsAtPath(fbxPath)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                .OrderBy(c => c.name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            AnimatorState defaultState = null;
            AnimatorState firstIdleState = null;
            int idx = 0;
            foreach (var clip in clips)
            {
                string cleanName = clip.name.Contains("|")
                    ? clip.name.Substring(clip.name.LastIndexOf('|') + 1)
                    : clip.name;

                int col = idx % 4;
                int row = idx / 4;
                AnimatorState state = sm.AddState(cleanName, new Vector3(260 + col * 240, 40 + row * 70, 0));
                state.motion = clip;

                if (cleanName.Equals(preferredIdle, StringComparison.OrdinalIgnoreCase))
                    defaultState = state;
                if (firstIdleState == null && cleanName.ToLowerInvariant().Contains("idle"))
                    firstIdleState = state;

                idx++;
            }

            if (defaultState != null) sm.defaultState = defaultState;
            else if (firstIdleState != null) sm.defaultState = firstIdleState;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static Material CreateOrUpdateMaterial(
            string matPath, Shader shader, Texture2D baseTex, Texture2D normTex, BossSpec spec)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", Color.white);
            if (baseTex) mat.SetTexture("_BaseMap", baseTex);
            if (normTex)
            {
                mat.SetTexture("_BumpMap", normTex);
                mat.SetFloat("_BumpScale", 0.6f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Smoothness", 0.35f);
            mat.SetFloat("_Metallic", 0.18f);
            mat.SetFloat("_Cull", 0f);

            if (spec.hasEmissionTint && baseTex)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", baseTex);
                mat.SetColor("_EmissionColor", spec.emissionTint);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreateBossPrefab(
            GameObject fbxAsset, string prefabPath,
            Dictionary<string, Material> matMap, Material fallbackMat,
            AnimatorController controller, float targetHeight)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = Path.GetFileNameWithoutExtension(prefabPath);
                instance.transform.position = Vector3.zero;
                instance.transform.rotation = Quaternion.identity;

                // Normalize boss height
                Bounds b = CalculateWorldBounds(instance);
                if (b.size.y > 0.05f)
                {
                    float s = targetHeight / b.size.y;
                    instance.transform.localScale = Vector3.one * s;
                }

                // Assign URP materials matching each material slot
                foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var origMats = r.sharedMaterials;
                    var newMats = new Material[origMats.Length];
                    for (int i = 0; i < origMats.Length; i++)
                    {
                        string slotName = origMats[i] ? origMats[i].name : "";
                        if (!string.IsNullOrEmpty(slotName) && matMap.TryGetValue(slotName, out var matched))
                            newMats[i] = matched;
                        else
                            newMats[i] = fallbackMat ? fallbackMat : origMats[i];
                    }
                    r.sharedMaterials = newMats;
                }

                var animator = instance.GetComponent<Animator>();
                if (!animator) animator = instance.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                var col = instance.GetComponent<CapsuleCollider>();
                if (!col) col = instance.AddComponent<CapsuleCollider>();
                col.height = targetHeight;
                col.radius = targetHeight * 0.24f;
                col.center = new Vector3(0f, targetHeight * 0.5f, 0f);

                return PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static Bounds CalculateWorldBounds(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private static void BuildShowcaseScene(Shader urpLit, Dictionary<string, GameObject> prefabs)
        {
            EnsureFolder("Assets/_PirateLegends/Scenes/Tests");
            string sharedDir = $"{BossesRoot}/ShowcaseShared";
            EnsureFolder(sharedDir);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Dramatic boss showcase lighting
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.38f, 0.44f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.24f, 0.30f);
            RenderSettings.ambientGroundColor = new Color(0.10f, 0.10f, 0.14f);

            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.45f;
            sun.color = new Color(1.0f, 0.95f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(40f, -30f, 0f);

            var rimGo = new GameObject("Rim Light");
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.intensity = 0.65f;
            rim.color = new Color(0.55f, 0.72f, 1.0f);
            rim.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(20f, 155f, 0f);

            // Arena Floor
            Material floorMat = CreateSimpleMat($"{sharedDir}/MAT_BossArenaFloor.mat", urpLit, new Color(0.09f, 0.10f, 0.13f), 0.28f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "BossArena_Floor";
            floor.transform.position = new Vector3(0f, 0f, 3f);
            floor.transform.localScale = new Vector3(6f, 1f, 6f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // Main Camera + Controller
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.10f);
            cam.fieldOfView = 46f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 8.8f, -15.5f);
            camGo.transform.rotation = Quaternion.Euler(22f, 0f, 0f);

            var controller = camGo.AddComponent<BossShowcaseController>();
            var root = new GameObject("01_IslandBosses_Showcase");

            // Section titles
            CreateWorldLabel(root.transform, "Title_Escarcha", "ISLA ESCARCHA", new Vector3(-7.25f, 3.6f, -2.5f), new Color(0.65f, 0.95f, 1.0f), 0.15f);
            CreateWorldLabel(root.transform, "Title_Tormentaria", "ISLA TORMENTARIA", new Vector3(7.25f, 3.6f, -2.5f), new Color(0.55f, 0.84f, 1.0f), 0.15f);
            CreateWorldLabel(root.transform, "Title_CoronaNegra", "CORONA NEGRA — DARIUS VHAL Y COMANDANTES", new Vector3(0f, 4.9f, 9.5f), new Color(1.0f, 0.55f, 0.50f), 0.16f);

            foreach (var spec in BossSpecs)
            {
                if (!prefabs.TryGetValue(spec.id, out var prefab) || !prefab) continue;

                var slotGo = new GameObject($"Stage_{spec.id}");
                slotGo.transform.SetParent(root.transform);
                slotGo.transform.position = spec.stagePos;

                // Pedestal
                Material pedMat = CreateSimpleMat($"{sharedDir}/MAT_Pedestal_{spec.id}.mat", urpLit, spec.pedestalColor, 0.35f);
                var ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ped.name = $"Pedestal_{spec.id}";
                ped.transform.SetParent(slotGo.transform);
                float pedH = spec.stagePos.y > 0.1f ? 0.40f : 0.16f;
                ped.transform.localPosition = new Vector3(0f, -pedH * 0.5f, 0f);
                ped.transform.localScale = new Vector3(3.0f, pedH * 0.5f, 3.0f);
                ped.GetComponent<Renderer>().sharedMaterial = pedMat;

                // Boss Prefab
                GameObject bossGo = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                bossGo.name = $"PF_{spec.id}";
                bossGo.transform.SetParent(slotGo.transform);
                bossGo.transform.localPosition = Vector3.zero;
                bossGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

                // Floating Nameplate
                CreateWorldLabel(slotGo.transform, $"Label_{spec.id}", $"{spec.displayName}\n{spec.roleTitle}", new Vector3(0f, spec.targetHeight + 0.65f, 0f), spec.labelColor, 0.10f);

                controller.bosses.Add(new BossShowcaseController.BossEntry
                {
                    bossId = spec.id,
                    displayName = spec.displayName,
                    roleTitle = spec.roleTitle,
                    islandName = spec.islandName,
                    animator = bossGo.GetComponent<Animator>(),
                    focusPosition = spec.stagePos,
                    idleState = spec.idle,
                    runState = spec.run,
                    sprintState = spec.sprint,
                    attack1State = spec.atk1,
                    attack2State = spec.atk2,
                    critState = spec.crit,
                    spell1State = spec.sp1,
                    spell2State = spec.sp2,
                    spell3State = spec.sp3,
                    ultimateState = spec.ult,
                    channelState = spec.channel,
                    tauntState = spec.taunt,
                    deathState = spec.death
                });
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[IslandBossesShowcase] Escena de jefes guardada en {ScenePath}");
        }

        private static Material CreateSimpleMat(string path, Shader shader, Color color, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CreateWorldLabel(Transform parent, string name, string text, Vector3 localPos, Color color, float charSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.characterSize = charSize;
            tm.fontSize = 36;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
        }
    }
}
