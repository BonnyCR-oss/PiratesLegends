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
    /// Configures the 4 pirate enemy FBX models, creates 20 themed URP materials (5 islands x 4 enemies),
    /// AnimatorControllers, Prefabs, and builds SCN_PirateEnemies_Showcase.unity.
    /// </summary>
    public static class PirateEnemiesShowcaseBuilder
    {
        private const string EnemiesRoot = "Assets/_PirateLegends/Art/Characters/Enemies/Normal";
        private const string ScenePath = "Assets/_PirateLegends/Scenes/Tests/SCN_PirateEnemies_Showcase.unity";

        private static readonly (string name, bool isFemale, float targetHeight)[] Enemies =
        {
            ("Pirata1",       false, 1.85f),
            ("Pirata2",       false, 1.85f),
            ("PirataEnemigo", false, 1.85f),
            ("PirataMujer",   true,  1.75f),
        };

        private struct IslandTheme
        {
            public string id;
            public string displayName;
            public float smoothness;
            public float metallic;
            public bool hasEmission;
            public Color emissionColor;
            public Color platformColor;
            public Color labelColor;
        }

        private static readonly IslandTheme[] Islands =
        {
            new IslandTheme
            {
                id = "Alba", displayName = "ISLA ALBA (Inicial)",
                smoothness = 0.24f, metallic = 0.08f,
                hasEmission = false, emissionColor = Color.black,
                platformColor = new Color(0.55f, 0.44f, 0.28f), labelColor = new Color(1.0f, 0.90f, 0.62f)
            },
            new IslandTheme
            {
                id = "Escarcha", displayName = "ISLA ESCARCHA (Hielo)",
                smoothness = 0.52f, metallic = 0.18f,
                hasEmission = true, emissionColor = new Color(0.35f, 1.45f, 1.85f),
                platformColor = new Color(0.30f, 0.48f, 0.62f), labelColor = new Color(0.65f, 0.95f, 1.0f)
            },
            new IslandTheme
            {
                id = "Forjafuego", displayName = "ISLA FORJAFUEGO (Volcanica)",
                smoothness = 0.34f, metallic = 0.25f,
                hasEmission = true, emissionColor = new Color(2.10f, 0.72f, 0.12f),
                platformColor = new Color(0.38f, 0.16f, 0.12f), labelColor = new Color(1.0f, 0.58f, 0.24f)
            },
            new IslandTheme
            {
                id = "Tormentaria", displayName = "ISLA TORMENTARIA (Rayo)",
                smoothness = 0.44f, metallic = 0.30f,
                hasEmission = true, emissionColor = new Color(0.28f, 1.10f, 2.20f),
                platformColor = new Color(0.14f, 0.22f, 0.36f), labelColor = new Color(0.50f, 0.82f, 1.0f)
            },
            new IslandTheme
            {
                id = "CoronaNegra", displayName = "ISLA CORONA NEGRA (Maldita)",
                smoothness = 0.28f, metallic = 0.15f,
                hasEmission = true, emissionColor = new Color(0.55f, 1.65f, 0.85f),
                platformColor = new Color(0.18f, 0.12f, 0.22f), labelColor = new Color(0.72f, 1.0f, 0.78f)
            },
        };

        [InitializeOnLoadMethod]
        private static void AutoBuildIfMissing()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                bool needsRebuild = !File.Exists(ScenePath);
                if (!needsRebuild)
                {
                    string ctrlPath = $"{EnemiesRoot}/Pirata1/Pirata1_Preview.controller";
                    string prefabPath = $"{EnemiesRoot}/Pirata1/PF_Pirata1_Alba.prefab";
                    if (File.Exists(ctrlPath) && File.ReadAllText(ctrlPath).Contains("Skeleton|"))
                        needsRebuild = true;
                    if (File.Exists(prefabPath) && File.ReadAllText(prefabPath).Contains("Icosphere"))
                        needsRebuild = true;
                }
                if (needsRebuild && File.Exists($"{EnemiesRoot}/Pirata1/Models/Pirata1.fbx"))
                {
                    BuildAll();
                }
            };
        }

        [MenuItem("Tools/Pirate Legends/Construir Enemigos Piratas y Escena Showcase")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[PirateEnemiesShowcase] Sal de Play Mode antes de construir el showcase.");
                return;
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (!urpLit)
            {
                Debug.LogError("[PirateEnemiesShowcase] No se encontró el shader Universal Render Pipeline/Lit.");
                return;
            }

            var prefabMap = new Dictionary<string, GameObject>();

            foreach (var (enemyName, isFemale, targetHeight) in Enemies)
            {
                string enemyDir = $"{EnemiesRoot}/{enemyName}";
                string fbxPath = $"{enemyDir}/Models/{enemyName}.fbx";
                string texDir = $"{enemyDir}/Textures";
                string matDir = $"{enemyDir}/Materials";

                EnsureFolder(matDir);

                // 1. Configure Normal map importer
                string normalPath = $"{texDir}/T_{enemyName}_Normal.png";
                ConfigureNormalTexture(normalPath);

                // 2. Configure FBX importer (Generic rig + loop settings on Idle/Run clips)
                ConfigureFbxImporter(fbxPath);

                // 3. Build AnimatorController from FBX animation clips
                string controllerPath = $"{enemyDir}/{enemyName}_Preview.controller";
                AnimatorController controller = BuildAnimatorController(fbxPath, controllerPath);

                Texture2D normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (!fbxAsset)
                {
                    Debug.LogError($"[PirateEnemiesShowcase] No se pudo cargar el FBX: {fbxPath}");
                    continue;
                }

                // 4. Create 5 island materials + 5 prefabs
                foreach (var isl in Islands)
                {
                    string baseColorPath = $"{texDir}/T_{enemyName}_{isl.id}_BaseColor.png";
                    string emissionPath = $"{texDir}/T_{enemyName}_{isl.id}_Emission.png";
                    string matPath = $"{matDir}/MAT_{enemyName}_{isl.id}.mat";

                    Texture2D baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(baseColorPath);
                    Texture2D emTex = isl.hasEmission ? AssetDatabase.LoadAssetAtPath<Texture2D>(emissionPath) : null;

                    Material mat = CreateOrUpdateMaterial(matPath, urpLit, baseTex, normalTex, emTex, isl);

                    string prefabPath = $"{enemyDir}/PF_{enemyName}_{isl.id}.prefab";
                    GameObject prefab = CreateEnemyPrefab(fbxAsset, prefabPath, mat, controller, targetHeight);
                    prefabMap[$"{enemyName}_{isl.id}"] = prefab;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            BuildShowcaseScene(urpLit, prefabMap);
            Debug.Log($"[PirateEnemiesShowcase] COMPLETADO: 4 enemigos, 20 materiales URP, 4 AnimatorControllers, 20 prefabs y escena {ScenePath}");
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
            bool changed = false;
            if (importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                changed = true;
            }
            if (changed) importer.SaveAndReimport();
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
                    bool shouldLoop = lower.Contains("idle") || lower.Contains("run");
                    c.loopTime = shouldLoop;
                    c.loopPose = shouldLoop;
                    clips[i] = c;
                }
                importer.clipAnimations = clips;
                changed = true;
            }

            if (changed) importer.SaveAndReimport();
        }

        private static AnimatorController BuildAnimatorController(string fbxPath, string controllerPath)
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
            int idx = 0;
            foreach (var clip in clips)
            {
                string cleanName = clip.name.Contains("|")
                    ? clip.name.Substring(clip.name.LastIndexOf('|') + 1)
                    : clip.name;
                int col = idx % 3;
                int row = idx / 3;
                AnimatorState state = sm.AddState(cleanName, new Vector3(260 + col * 240, 40 + row * 70, 0));
                state.motion = clip;
                if (cleanName.Equals("Idle1", StringComparison.OrdinalIgnoreCase))
                {
                    defaultState = state;
                }
                idx++;
            }

            if (defaultState != null)
            {
                sm.defaultState = defaultState;
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static Material CreateOrUpdateMaterial(
            string matPath, Shader shader, Texture2D baseTex, Texture2D normalTex, Texture2D emTex, IslandTheme isl)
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
            if (normalTex)
            {
                mat.SetTexture("_BumpMap", normalTex);
                mat.SetFloat("_BumpScale", 0.65f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Smoothness", isl.smoothness);
            mat.SetFloat("_Metallic", isl.metallic);
            mat.SetFloat("_Cull", 0f); // Double-sided for pirate coats/capes

            if (isl.hasEmission && emTex)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", emTex);
                mat.SetColor("_EmissionColor", isl.emissionColor);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreateEnemyPrefab(
            GameObject fbxAsset, string prefabPath, Material mat, AnimatorController controller, float targetHeight)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = Path.GetFileNameWithoutExtension(prefabPath);
                instance.transform.position = Vector3.zero;
                instance.transform.rotation = Quaternion.identity;

                // Measure current rendered height and normalize to targetHeight
                Bounds bounds = CalculateWorldBounds(instance);
                if (bounds.size.y > 0.05f)
                {
                    float scale = targetHeight / bounds.size.y;
                    instance.transform.localScale = Vector3.one * scale;
                    bounds = CalculateWorldBounds(instance);
                }

                // Apply URP material to all renderers
                foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                    r.sharedMaterials = mats;
                }

                // Configure Animator
                var animator = instance.GetComponent<Animator>();
                if (!animator) animator = instance.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                // Fit CapsuleCollider
                var col = instance.GetComponent<CapsuleCollider>();
                if (!col) col = instance.AddComponent<CapsuleCollider>();
                col.height = targetHeight;
                col.radius = 0.38f;
                col.center = new Vector3(0f, targetHeight * 0.5f, 0f);

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                return saved;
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

        private static void BuildShowcaseScene(Shader urpLit, Dictionary<string, GameObject> prefabMap)
        {
            EnsureFolder("Assets/_PirateLegends/Scenes/Tests");
            string sharedMatDir = $"{EnemiesRoot}/ShowcaseShared";
            EnsureFolder(sharedMatDir);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.52f, 0.65f);
            RenderSettings.ambientEquatorColor = new Color(0.28f, 0.30f, 0.35f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.14f, 0.18f);

            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.45f;
            sun.color = new Color(1.0f, 0.96f, 0.90f);
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            var rimGo = new GameObject("Rim Fill Light");
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.intensity = 0.55f;
            rim.color = new Color(0.65f, 0.80f, 1.0f);
            rim.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(22f, 150f, 0f);

            // Floor
            Material floorMat = CreateSimpleMat($"{sharedMatDir}/MAT_ShowcaseFloor.mat", urpLit, new Color(0.11f, 0.12f, 0.15f), 0.25f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Showcase_Floor";
            floor.transform.position = new Vector3(0f, 0f, 2f);
            floor.transform.localScale = new Vector3(5f, 1f, 6f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            // Camera + Showcase Controller
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.09f, 0.13f);
            cam.fieldOfView = 45f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 9.5f, -15.5f);
            camGo.transform.rotation = Quaternion.Euler(24f, 0f, 0f);

            var controller = camGo.AddComponent<PirateEnemyShowcaseController>();

            // Arrange 5 island rows x 4 pirate columns
            var root = new GameObject("01_PirateEnemies_5Islands");
            float rowSpacing = 5.5f;
            float colSpacing = 3.2f;
            float startZ = -6.0f;

            for (int r = 0; r < Islands.Length; r++)
            {
                var isl = Islands[r];
                float z = startZ + r * rowSpacing;

                var rowGo = new GameObject($"Row_{r + 1}_{isl.id}");
                rowGo.transform.SetParent(root.transform);
                rowGo.transform.position = new Vector3(0f, 0f, z);

                // Themed platform strip
                Material platMat = CreateSimpleMat($"{sharedMatDir}/MAT_Platform_{isl.id}.mat", urpLit, isl.platformColor, 0.35f);
                var plat = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plat.name = $"Platform_{isl.id}";
                plat.transform.SetParent(rowGo.transform);
                plat.transform.localPosition = new Vector3(0f, -0.08f, 0f);
                plat.transform.localScale = new Vector3(colSpacing * Enemies.Length + 2.0f, 0.16f, 2.6f);
                plat.GetComponent<Renderer>().sharedMaterial = platMat;

                // Row Island Label
                CreateWorldLabel(rowGo.transform, $"Label_{isl.id}", isl.displayName, new Vector3(-7.8f, 1.3f, 0f), isl.labelColor, 0.14f);

                for (int c = 0; c < Enemies.Length; c++)
                {
                    var (enemyName, isFemale, _) = Enemies[c];
                    float x = (c - (Enemies.Length - 1) * 0.5f) * colSpacing;

                    string key = $"{enemyName}_{isl.id}";
                    if (!prefabMap.TryGetValue(key, out var prefab) || !prefab) continue;

                    GameObject enemyGo = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    enemyGo.name = $"PF_{key}";
                    enemyGo.transform.SetParent(rowGo.transform);
                    enemyGo.transform.localPosition = new Vector3(x, 0f, 0f);
                    enemyGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Face camera (-Z)

                    controller.entries.Add(new PirateEnemyShowcaseController.Entry
                    {
                        enemyType = enemyName,
                        islandName = isl.id,
                        animator = enemyGo.GetComponent<Animator>(),
                        isFemale = isFemale
                    });

                    if (r == 0)
                    {
                        CreateWorldLabel(root.transform, $"Header_{enemyName}", enemyName, new Vector3(x, 2.5f, startZ - 1.6f), Color.white, 0.12f);
                    }
                }
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[PirateEnemiesShowcase] Escena guardada en {ScenePath}");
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
