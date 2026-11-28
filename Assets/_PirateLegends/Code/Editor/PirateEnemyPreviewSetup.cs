using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PirateEnemyPreviewSetup
{
    const string Root = "Assets/_PirateLegends/Art/Characters/Enemies/";
    const string Scene = "Assets/_PirateLegends/Scenes/Tests/SCN_Frostbound_AbilitiesTest.unity";

    static readonly string[] EspadachinClips =
    {
        "iddle", "walk", "run_normal", "runfast",
        "Meshy_AI_model@Standing Melee AttackconEspada",
        "Meshy_AI_model@Standing Melee Run Jump Attack",
        "Meshy_AI_model@Flying Kick",
        "Meshy_AI_model@Gunplay",
        "Meshy_AI_model@Reaction"
    };

    static readonly string[] LuchadorClips =
    {
        "Idle", "iddleCombat", "Walking", "punch", "kicking", "damagerRecibidp", "death"
    };

    [MenuItem("Tools/Pirate Legends/Reparar animaciones y prefabs de enemigos")]
    public static void RepairAllEnemiesMenu()
    {
        Debug.Log(RepairAllEnemies());
    }

    [MenuItem("Tools/Pirate Legends/Preparar enemigos de Isla Forjafuego")]
    public static void BuildForjafuegoEnemiesMenu()
    {
        Debug.Log(BuildForjafuegoEnemies());
    }

    public static string BuildForjafuegoEnemies()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Sal de Play Mode antes de preparar los enemigos de Forjafuego.");

        string[] names = { "ForjafuegoAatrox", "ForjafuegoShen", "ForjafuegoShaco", "ForjafuegoMinion" };
        int totalClips = 0;
        foreach (string name in names)
            totalClips += BuildGenericForjafuegoEnemy(name);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"Enemigos de Isla Forjafuego listos: 4 prefabs texturizados y {totalClips} clips Generic preparados.";
    }

    static int BuildGenericForjafuegoEnemy(string name)
    {
        string folder = Root + name + "/";
        string manifestPath = folder + "manifest.json";
        if (!File.Exists(manifestPath))
            throw new FileNotFoundException("Falta manifest.json: " + manifestPath);

        string json = File.ReadAllText(manifestPath);
        float targetHeight = ReadJsonFloat(json, "targetHeight", 2.0f);
        float rawMinZ = ReadJsonFloat(json, "rawMinZ", 0f);
        float scale = ReadJsonFloat(json, "recommendedScale", 1f);
        var matTexMap = ReadJsonStringMap(json, "materials");
        var preferredOrder = ReadJsonStringList(json, "actions");

        // 1. Configure Generic FBX with all curated animation clips
        string modelPath = folder + "Models/" + name + ".fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
        if (!importer) throw new InvalidOperationException("FBX no encontrado: " + modelPath);
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();

        importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
        var defaults = importer.defaultClipAnimations;
        foreach (var c in defaults)
        {
            string clean = c.takeName;
            int bar = clean.LastIndexOf('|');
            if (bar >= 0) clean = clean.Substring(bar + 1);
            clean = clean.Replace(".", "_");
            c.name = clean;
            string low = clean.ToLowerInvariant();
            bool isLoop = low.Contains("idle") || low.Contains("run") || low.Contains("walk");
            c.loopTime = isLoop;
            c.loopPose = isLoop;
        }
        importer.clipAnimations = defaults;
        importer.SaveAndReimport();

        var loadedClips = AssetDatabase.LoadAllAssetsAtPath(modelPath)
            .OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__"))
            .ToList();
        if (loadedClips.Count == 0)
            throw new InvalidOperationException("Sin clips en " + modelPath);

        // Order clips so Idle is first, followed by preferredOrder
        loadedClips.Sort((a, b) =>
        {
            int ia = preferredOrder.FindIndex(p => string.Equals(p.Replace(".", "_"), a.name, StringComparison.OrdinalIgnoreCase));
            int ib = preferredOrder.FindIndex(p => string.Equals(p.Replace(".", "_"), b.name, StringComparison.OrdinalIgnoreCase));
            if (ia < 0) ia = 999;
            if (ib < 0) ib = 999;
            return ia.CompareTo(ib);
        });

        // 2. Build AnimatorController (cycles live idle/run/attacks/spells, keeps Death as standalone state)
        string controllerPath = folder + name + "_Controller.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath)
            ?? AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var machine = controller.layers[0].stateMachine;
        foreach (var existing in machine.states)
            machine.RemoveState(existing.state);

        var states = loadedClips.Select((c, i) =>
        {
            var st = machine.AddState(c.name, new Vector3(220 + (i % 3) * 240, (i / 3) * 90));
            st.motion = c;
            return st;
        }).ToArray();

        // Pick best Idle as default state
        int idleIdx = Array.FindIndex(loadedClips.ToArray(), c => c.name.ToLowerInvariant().Contains("idle"));
        if (idleIdx < 0) idleIdx = 0;
        machine.defaultState = states[idleIdx];

        var cycleIndices = Enumerable.Range(0, states.Length)
            .Where(i => !loadedClips[i].name.ToLowerInvariant().Contains("death"))
            .ToList();
        for (int k = 0; k < cycleIndices.Count; k++)
        {
            int from = cycleIndices[k];
            int to = cycleIndices[(k + 1) % cycleIndices.Count];
            if (from == to) continue;
            var tr = states[from].AddTransition(states[to]);
            tr.hasExitTime = true;
            tr.exitTime = loadedClips[from].isLooping ? Mathf.Max(1f, 2.4f / Mathf.Max(loadedClips[from].length, 0.1f)) : 0.95f;
            tr.duration = 0.18f;
            tr.hasFixedDuration = true;
        }
        EditorUtility.SetDirty(controller);

        // 3. Create URP Lit Materials from extracted PNG textures
        string matsFolder = folder + "Materials";
        if (!AssetDatabase.IsValidFolder(matsFolder))
            AssetDatabase.CreateFolder(folder.TrimEnd('/'), "Materials");
        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        var builtMats = new System.Collections.Generic.Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
        Material fallbackMat = null;
        foreach (var kv in matTexMap)
        {
            string safeMat = new string(kv.Key.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
            string mp = matsFolder + "/MAT_" + name + "_" + safeMat + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (!m) { m = new Material(urpLit); AssetDatabase.CreateAsset(m, mp); }
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.28f);
            if (!string.IsNullOrEmpty(kv.Value))
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "Textures/" + kv.Value);
                if (tex) m.SetTexture("_BaseMap", tex);
            }
            EditorUtility.SetDirty(m);
            builtMats[kv.Key] = m;
            if (!fallbackMat) fallbackMat = m;
        }

        // 4. Build clean grounded Prefab
        var root = new GameObject(name);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
        model.name = "Visual";
        model.transform.SetParent(root.transform, false);
        model.transform.localScale = Vector3.one * scale;
        model.transform.localPosition = new Vector3(0f, -rawMinZ * scale, 0f);
        model.transform.localRotation = Quaternion.identity;

        var animator = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        foreach (var r in model.GetComponentsInChildren<Renderer>())
        {
            var orig = r.sharedMaterials;
            var mapped = new Material[orig.Length];
            for (int i = 0; i < orig.Length; i++)
            {
                string key = orig[i] ? orig[i].name : "";
                if (builtMats.TryGetValue(key, out var found))
                    mapped[i] = found;
                else
                {
                    var partial = builtMats.FirstOrDefault(kv => !string.IsNullOrEmpty(key) && (key.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase) || kv.Key.StartsWith(key, StringComparison.OrdinalIgnoreCase))).Value;
                    mapped[i] = partial ? partial : fallbackMat;
                }
            }
            r.sharedMaterials = mapped;
        }

        var collider = root.AddComponent<CapsuleCollider>();
        collider.height = targetHeight;
        collider.center = Vector3.up * (targetHeight * 0.5f);
        collider.radius = Mathf.Clamp(targetHeight * 0.22f, 0.30f, 0.65f);

        // 5. Attach bespoke Blender VFX meshes & particle auras per character
        AttachForjafuegoVfx(root, name);

        PrefabUtility.SaveAsPrefabAsset(root, folder + "PF_" + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return loadedClips.Count;
    }

    static Mesh LoadVfxMesh(string fbxName)
    {
        string path = Root + "ForjafuegoVfx/Models/" + fbxName + ".fbx";
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();
    }

    static Material CreateEnergyVfxMaterial(string matName, Color coreCol, Color edgeCol, float fresnelPow, float fresnelStr, float baseFill, float emission)
    {
        string vfxMatsFolder = Root + "ForjafuegoVfx/Materials";
        if (!AssetDatabase.IsValidFolder(Root + "ForjafuegoVfx"))
            AssetDatabase.CreateFolder(Root.TrimEnd('/'), "ForjafuegoVfx");
        if (!AssetDatabase.IsValidFolder(vfxMatsFolder))
            AssetDatabase.CreateFolder(Root + "ForjafuegoVfx", "Materials");
        string path = vfxMatsFolder + "/" + matName + ".mat";
        var sh = Shader.Find("PirateLegends/EnemyEnergyVfx") ?? Shader.Find("Universal Render Pipeline/Unlit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        else if (m.shader != sh) m.shader = sh;

        var noiseTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Textures/T_FF_MoltenLava_Albedo.png");
        if (noiseTex) m.SetTexture("_NoiseTex", noiseTex);
        m.SetColor("_CoreColor", coreCol);
        m.SetColor("_EdgeColor", edgeCol);
        m.SetVector("_ScrollSpeed", new Vector4(0.32f, 1.05f, -0.24f, 0.68f));
        m.SetFloat("_FresnelPower", fresnelPow);
        m.SetFloat("_FresnelStrength", fresnelStr);
        m.SetFloat("_BaseFill", baseFill);
        m.SetFloat("_Emission", emission);
        m.SetFloat("_Fade", 1f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void AttachForjafuegoVfx(GameObject root, string name)
    {
        var vfx = root.AddComponent<PirateLegends.Enemies.ForjafuegoEnemyVfx>();
        var sparkMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials/MAT_FF_FireEmbers.mat");
        var flameMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials/MAT_FF_RealisticFlame.mat");
        var smokeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials/MAT_FF_VolcanicSmoke.mat");
        var slash = LoadVfxMesh("VFX_Aatrox_SlashArc");
        var crack = LoadVfxMesh("VFX_Aatrox_GroundCrack");
        var spiritBlade = LoadVfxMesh("VFX_Shen_SpiritBlade");
        var flameShield = LoadVfxMesh("VFX_Shen_FlameShield");
        var daggerBolt = LoadVfxMesh("VFX_Shaco_DaggerBolt");
        var chaosOrb = LoadVfxMesh("VFX_Minion_ChaosOrb");

        if (name == "ForjafuegoAatrox")
        {
            var pMat = CreateEnergyVfxMaterial("MAT_VFX_AatroxCrimson", new Color(1f, .52f, .18f, 1f), new Color(.95f, .06f, .02f, 1f), 1.6f, 1.4f, 0.55f, 3.6f);
            vfx.Configure(PirateLegends.Enemies.ForjafuegoEnemyKind.Aatrox, slash, crack, null, null, null,
                pMat, pMat, sparkMat, flameMat, smokeMat, new Color(1f, .16f, .04f, 1f), new Color(1f, .58f, .14f, 1f));
        }
        else if (name == "ForjafuegoShen")
        {
            var pMat = CreateEnergyVfxMaterial("MAT_VFX_ShenInfernal", new Color(1f, .86f, .32f, 1f), new Color(1f, .32f, .02f, 1f), 1.8f, 1.5f, 0.62f, 3.4f);
            var sMat = CreateEnergyVfxMaterial("MAT_VFX_ShenShield", new Color(1f, .82f, .30f, 1f), new Color(1f, .34f, .03f, 1f), 2.8f, 2.2f, 0.08f, 2.8f);
            vfx.Configure(PirateLegends.Enemies.ForjafuegoEnemyKind.Shen, slash, null, null, spiritBlade, flameShield,
                pMat, sMat, sparkMat, flameMat, smokeMat, new Color(1f, .44f, .06f, 1f), new Color(1f, .86f, .28f, 1f));
        }
        else if (name == "ForjafuegoShaco")
        {
            var pMat = CreateEnergyVfxMaterial("MAT_VFX_ShacoPrestige", new Color(1f, .84f, .38f, 1f), new Color(.72f, .14f, 1f, 1f), 1.9f, 1.6f, 0.48f, 3.4f);
            vfx.Configure(PirateLegends.Enemies.ForjafuegoEnemyKind.Shaco, slash, null, daggerBolt, null, null,
                pMat, pMat, sparkMat, flameMat, smokeMat, new Color(.78f, .22f, 1f, 1f), new Color(1f, .84f, .34f, 1f));
        }
        else if (name == "ForjafuegoMinion")
        {
            var pMat = CreateEnergyVfxMaterial("MAT_VFX_MinionChaos", new Color(1f, .62f, .28f, 1f), new Color(.92f, .08f, .34f, 1f), 2.0f, 1.8f, 0.55f, 3.6f);
            vfx.Configure(PirateLegends.Enemies.ForjafuegoEnemyKind.Minion, null, null, chaosOrb, null, null,
                pMat, pMat, sparkMat, flameMat, smokeMat, new Color(.98f, .14f, .36f, 1f), new Color(1f, .62f, .18f, 1f));
        }
    }

    static float ReadJsonFloat(string json, string key, float fallback)
    {
        var m = System.Text.RegularExpressions.Regex.Match(json, "\"" + key + "\"\\s*:\\s*([-0-9.eE]+)");
        return m.Success && float.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : fallback;
    }

    static System.Collections.Generic.List<string> ReadJsonStringList(string json, string key)
    {
        var list = new System.Collections.Generic.List<string>();
        var m = System.Text.RegularExpressions.Regex.Match(json, "\"" + key + "\"\\s*:\\s*\\[(.*?)\\]", System.Text.RegularExpressions.RegexOptions.Singleline);
        if (!m.Success) return list;
        foreach (System.Text.RegularExpressions.Match item in System.Text.RegularExpressions.Regex.Matches(m.Groups[1].Value, "\"([^\"]+)\""))
            list.Add(item.Groups[1].Value);
        return list;
    }

    static System.Collections.Generic.Dictionary<string, string> ReadJsonStringMap(string json, string key)
    {
        var map = new System.Collections.Generic.Dictionary<string, string>();
        var m = System.Text.RegularExpressions.Regex.Match(json, "\"" + key + "\"\\s*:\\s*\\{(.*?)\\}", System.Text.RegularExpressions.RegexOptions.Singleline);
        if (!m.Success) return map;
        foreach (System.Text.RegularExpressions.Match kv in System.Text.RegularExpressions.Regex.Matches(m.Groups[1].Value, "\"([^\"]+)\"\\s*:\\s*(?:\"([^\"]*)\"|null)"))
            map[kv.Groups[1].Value] = kv.Groups[2].Success ? kv.Groups[2].Value : "";
        return map;
    }

    public static string RepairAllEnemies()
    {
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Sal de Play Mode antes de reparar los enemigos.");

        BuildEnemy("CorsarioEspadachin", EspadachinClips, Vector3.zero, spawnInScene: false);
        BuildEnemy("CorsarioLuchador", LuchadorClips, Vector3.zero, spawnInScene: false);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // Clean ALL stale bone/visual overrides on enemy instances in the open scene (preserving name, position, yaw)
        int refreshed = 0;
        var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        foreach (var animator in UnityEngine.Object.FindObjectsByType<Animator>())
        {
            if (animator == null) continue;
            var outerRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(animator.gameObject);
            if (!outerRoot) continue;
            var source = PrefabUtility.GetCorrespondingObjectFromSource(outerRoot);
            if (!source || (source.name != "PF_CorsarioEspadachin" && source.name != "PF_CorsarioLuchador")) continue;

            string savedName = outerRoot.name;
            Vector3 savedPos = outerRoot.transform.position;
            float savedYaw = outerRoot.transform.eulerAngles.y;
            PrefabUtility.RevertPrefabInstance(outerRoot, InteractionMode.AutomatedAction);
            outerRoot.name = savedName;
            outerRoot.transform.SetPositionAndRotation(savedPos, Quaternion.Euler(0f, savedYaw, 0f));
            refreshed++;
        }

        if (activeScene.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
        }

        return $"Enemigos reparados: 2 prefabs limpios, 16 clips Humanoid y {refreshed} instancias actualizadas.";
    }

    public static string Build()
    {
        if (EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != Scene)
            throw new InvalidOperationException("Abrir la escena de prueba de Frostbound fuera de Play.");
        BuildEnemy("CorsarioEspadachin", EspadachinClips, new Vector3(-2, 0, -1), spawnInScene: true);
        BuildEnemy("CorsarioLuchador", LuchadorClips, new Vector3(2, 0, -1), spawnInScene: true);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return "Dos prefabs y 16 clips Humanoid preparados en la escena de Frostbound.";
    }

    static void BuildEnemy(string name, string[] files, Vector3 position, bool spawnInScene)
    {
        string folder = Root + name + "/";

        // 1. Configure rigged model FBX first with clean Y-up axis conversion and freshly regenerated Humanoid Avatar
        string modelPath = folder + "Models/" + name + "_Rigged.fbx";
        var modelImporter = (ModelImporter)AssetImporter.GetAtPath(modelPath);
        modelImporter.bakeAxisConversion = true;
        modelImporter.materialImportMode = ModelImporterMaterialImportMode.None;
        modelImporter.importCameras = false;
        modelImporter.importLights = false;
        modelImporter.animationType = ModelImporterAnimationType.None;
        modelImporter.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        modelImporter.SaveAndReimport();

        modelImporter = (ModelImporter)AssetImporter.GetAtPath(modelPath);
        modelImporter.bakeAxisConversion = true;
        modelImporter.animationType = ModelImporterAnimationType.Human;
        modelImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        modelImporter.sourceAvatar = null;
        modelImporter.SaveAndReimport();

        var modelAvatar = AssetDatabase.LoadAllAssetsAtPath(modelPath)
            .OfType<Avatar>()
            .FirstOrDefault(a => a && a.isValid && a.isHuman);
        if (!modelAvatar)
            throw new InvalidOperationException("Avatar Humanoid inválido en modelo: " + modelPath);

        // 2. Import all animation clips as Humanoid (CreateFromThisModel because Mixamo FBX root differs from Blender Armature)
        var clips = new AnimationClip[files.Length];
        int loopCount = name == "CorsarioEspadachin" ? 4 : 3;
        for (int i = 0; i < files.Length; i++)
        {
            string path = folder + "Animations/" + files[i] + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.sourceAvatar = null;
            importer.importAnimation = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;

            var settings = importer.defaultClipAnimations;
            foreach (var c in settings)
            {
                c.name = files[i].Replace("Meshy_AI_model@", "");
                c.loopTime = i < loopCount;
                c.loopPose = c.loopTime;
                c.lockRootRotation = true;
                c.lockRootHeightY = true;
                c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = false;
                c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = false;
                c.heightFromFeet = true;
            }
            importer.clipAnimations = settings;
            importer.SaveAndReimport();

            clips[i] = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .First(c => !c.name.StartsWith("__preview__"));
            if (!clips[i].humanMotion)
                throw new InvalidOperationException("No es Humanoid: " + path);
        }

        // 3. Rebuild AnimatorController: cycle smoothly through all enemy animations so they can be seen in scene
        string controllerPath = folder + name + "_Preview.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath)
            ?? AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var machine = controller.layers[0].stateMachine;
        foreach (var existing in machine.states)
            machine.RemoveState(existing.state);

        var states = clips.Select((c, i) =>
        {
            string stateName = files[i].Replace("Meshy_AI_model@", "").Replace(".", "_");
            var state = machine.AddState(stateName, new Vector3(220 + (i % 3) * 240, (i / 3) * 100));
            state.motion = c;
            return state;
        }).ToArray();

        machine.defaultState = states[0];

        for (int i = 0; i < states.Length; i++)
        {
            var transition = states[i].AddTransition(states[(i + 1) % states.Length]);
            transition.hasExitTime = true;
            transition.exitTime = clips[i].isLooping ? Mathf.Max(1f, 2.5f / Mathf.Max(clips[i].length, 0.1f)) : 0.95f;
            transition.duration = 0.2f;
            transition.hasFixedDuration = true;
        }
        EditorUtility.SetDirty(controller);

        // 4. Material
        var material = AssetDatabase.LoadAssetAtPath<Material>(folder + name + ".mat");
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, folder + name + ".mat");
        }
        material.name = name;
        var texturePath = Directory.GetFiles(folder + "Textures", "*.png").Single();
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        material.SetFloat("_Smoothness", .25f);
        EditorUtility.SetDirty(material);

        // 5. Build clean Prefab: rigged FBX already has feet at y = 0 and height = 1.85 m
        var root = new GameObject(name);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
        model.name = "Visual";
        model.transform.SetParent(root.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        var animator = model.GetComponent<Animator>();
        if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)
            throw new InvalidOperationException("Avatar inválido: " + name);
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var renderers = model.GetComponentsInChildren<Renderer>();
        foreach (var r in renderers)
            r.sharedMaterials = Enumerable.Repeat(material, r.sharedMaterials.Length).ToArray();

        var collider = root.AddComponent<CapsuleCollider>();
        collider.height = 1.85f;
        collider.center = Vector3.up * .925f;
        collider.radius = .35f;

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "PF_" + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(root);

        if (spawnInScene)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.Euler(0, 180, 0);
            Undo.RegisterCreatedObjectUndo(instance, "Colocar enemigo de prueba");
        }
    }
}
