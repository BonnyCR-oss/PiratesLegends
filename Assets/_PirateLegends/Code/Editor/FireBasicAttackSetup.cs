using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using PirateLegends.Player;

public static class FireBasicAttackSetup
{
    private const string PrefabPath     = "Assets/_PirateLegends/Prefabs/Characters/PF_Player_Fire.prefab";
    private const string ModelsDir      = "Assets/_PirateLegends/Art/Characters/FirePirate/Combat/Models/";
    private const string MatDir         = "Assets/_PirateLegends/Art/Characters/FirePirate/Combat/Materials/";
    private const string SharedDir      = "Assets/_PirateLegends/Art/Characters/SharedCombat/Models/";
    private const string AnimDir        = "Assets/_PirateLegends/Art/Characters/FirePirate/Animations/";
    private const string MocapSlashPath = "Assets/_PirateLegends/Art/Characters/Enemies/CorsarioEspadachin/Animations/Meshy_AI_model@Standing Melee AttackconEspada.fbx";
    private const string MocapJumpPath  = "Assets/_PirateLegends/Art/Characters/Enemies/CorsarioEspadachin/Animations/Meshy_AI_model@Standing Melee Run Jump Attack.fbx";
    private const string BaseModelPath  = "Assets/_PirateLegends/Art/Characters/FirePirate/Models/CHR_FirePirate_Mixamo.fbx";
    private const string ControllerPath = "Assets/_PirateLegends/Art/Characters/FirePirate/Animations/AC_FirePirate.controller";

    [MenuItem("Tools/Pirate Legends/Configurar ataque básico de Fuego")]
    public static void SetupFireBasicAttack()
    {
        EnsureFolder("Assets/_PirateLegends/Art/Characters/FirePirate/Combat/Materials");

        // 1. Load REAL Humanoid Motion-Capture Sword Slashes (Hit 1 = Right Slash, Hit 2 = Mirrored Left Slash, Hit 3 = Leaping Jump Finisher!)
        //    plus our Blender BlockGuard, PistolShoot & PistolAim clips!
        var baseAvatar = AssetDatabase.LoadAllAssetsAtPath(BaseModelPath).OfType<Avatar>().FirstOrDefault();

        AnimationClip LoadHumanoidClip(string path, bool isLoop)
        {
            var ami = AssetImporter.GetAtPath(path) as ModelImporter;
            if (ami)
            {
                bool needsReimport = false;
                if (ami.animationType != ModelImporterAnimationType.Human) { ami.animationType = ModelImporterAnimationType.Human; needsReimport = true; }
                bool isExternalSkeleton = path.Contains("Basic1") || path.Contains("Basic2");
                if (isExternalSkeleton)
                {
                    if (ami.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
                    {
                        ami.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                        ami.sourceAvatar = null;
                        needsReimport = true;
                    }
                }
                else if (path.StartsWith(AnimDir) && baseAvatar && ami.sourceAvatar != baseAvatar)
                {
                    ami.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    ami.sourceAvatar = baseAvatar;
                    needsReimport = true;
                }
                var clips = ami.clipAnimations != null && ami.clipAnimations.Length > 0 ? ami.clipAnimations : ami.defaultClipAnimations;
                if (clips != null && clips.Length > 0)
                {
                    for (int c = 0; c < clips.Length; c++)
                    {
                        // Match CHR_FirePirate_Mixamo@Idle & DualWeaponCombo EXACTLY (keepOriginalPositionY=true, heightFromFeet=false) so character NEVER sinks!
                        if (clips[c].loopTime != isLoop || !clips[c].lockRootHeightY || !clips[c].keepOriginalPositionY || clips[c].heightFromFeet)
                        {
                            clips[c].loopTime = isLoop;
                            clips[c].lockRootHeightY = true;
                            clips[c].keepOriginalPositionY = true;
                            clips[c].heightFromFeet = false;
                            clips[c].lockRootRotation = true;
                            clips[c].keepOriginalOrientation = true;
                            clips[c].lockRootPositionXZ = true;
                            clips[c].keepOriginalPositionXZ = true;
                            needsReimport = true;
                        }
                    }
                    if (needsReimport) ami.clipAnimations = clips;
                }
                if (needsReimport) ami.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        }

        var basic1Clip      = LoadHumanoidClip(AnimDir + "ANIM_FirePirate_Basic1.fbx", false);
        var basic2Clip      = LoadHumanoidClip(AnimDir + "ANIM_FirePirate_Basic2.fbx", false);
        var basic3Clip      = LoadHumanoidClip(AnimDir + "ANIM_FirePirate_Basic3.fbx", false);
        var blockClip       = LoadHumanoidClip(AnimDir + "ANIM_FirePirate_Block.fbx", true);
        var pistolShootClip = LoadHumanoidClip(AnimDir + "ANIM_FirePirate_PistolShoot.fbx", false);
        var pistolAimClip   = LoadHumanoidClip(AnimDir + "ANIM_FirePirate_PistolAim.fbx", true);

        string[] stateNames = { "BasicAttack1", "BasicAttack2", "BasicAttack3" };
        var loadedClips = new AnimationClip[] { basic1Clip, basic2Clip, basic3Clip, blockClip, pistolShootClip, pistolAimClip };
        bool[] mirrorFlags = { false, true, false };
        float[] stateSpeeds = { 1.35f, 1.40f, 1.38f };

        // 2. Wire BasicAttack1/2/3 (Real Mocap!) + BlockGuard + PistolAim + PistolShoot into AC_FirePirate.controller!
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (ctrl && ctrl.layers.Length > 0)
        {
            if (!ctrl.parameters.Any(p => p.name == "Blocking"))
                ctrl.AddParameter("Blocking", AnimatorControllerParameterType.Bool);
            if (!ctrl.parameters.Any(p => p.name == "Aiming"))
                ctrl.AddParameter("Aiming", AnimatorControllerParameterType.Bool);

            var sm = ctrl.layers[0].stateMachine;
            var locoState = sm.states.FirstOrDefault(s => s.state.name == "Locomotion").state;
            for (int i = 0; i < 3; i++)
            {
                if (!loadedClips[i]) continue;
                var existing = sm.states.FirstOrDefault(s => s.state.name == stateNames[i]).state;
                if (!existing) existing = sm.AddState(stateNames[i], new Vector3(540f, 40f + i * 70f, 0f));
                existing.motion = loadedClips[i];
                existing.mirror = mirrorFlags[i];
                existing.speed = stateSpeeds[i];
                existing.iKOnFeet = true;
                existing.tag = "BasicAttack";
                existing.writeDefaultValues = true;
                if (locoState && !existing.transitions.Any(t => t.destinationState == locoState))
                {
                    var tr = existing.AddTransition(locoState);
                    tr.hasExitTime = true;
                    tr.exitTime = 0.86f;
                    tr.duration = 0.12f;
                }
            }
            if (loadedClips[3])
            {
                var blockState = sm.states.FirstOrDefault(s => s.state.name == "BlockGuard").state;
                if (!blockState) blockState = sm.AddState("BlockGuard", new Vector3(540f, 260f, 0f));
                blockState.motion = loadedClips[3];
                blockState.tag = "Block";
                blockState.writeDefaultValues = true;
                if (locoState)
                {
                    if (!locoState.transitions.Any(t => t.destinationState == blockState))
                    {
                        var toBlock = locoState.AddTransition(blockState);
                        toBlock.hasExitTime = false;
                        toBlock.duration = 0.08f;
                        toBlock.AddCondition(AnimatorConditionMode.If, 0f, "Blocking");
                    }
                    if (!blockState.transitions.Any(t => t.destinationState == locoState))
                    {
                        var fromBlock = blockState.AddTransition(locoState);
                        fromBlock.hasExitTime = false;
                        fromBlock.duration = 0.10f;
                        fromBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "Blocking");
                    }
                }
            }
            AnimatorState aimState = null;
            if (loadedClips[5])
            {
                aimState = sm.states.FirstOrDefault(s => s.state.name == "PistolAim").state;
                if (!aimState) aimState = sm.AddState("PistolAim", new Vector3(540f, 400f, 0f));
                aimState.motion = loadedClips[5];
                aimState.tag = "Aim";
                aimState.writeDefaultValues = true;
                if (locoState)
                {
                    if (!locoState.transitions.Any(t => t.destinationState == aimState))
                    {
                        var toAim = locoState.AddTransition(aimState);
                        toAim.hasExitTime = false;
                        toAim.duration = 0.10f;
                        toAim.AddCondition(AnimatorConditionMode.If, 0f, "Aiming");
                    }
                    if (!aimState.transitions.Any(t => t.destinationState == locoState))
                    {
                        var fromAim = aimState.AddTransition(locoState);
                        fromAim.hasExitTime = false;
                        fromAim.duration = 0.12f;
                        fromAim.AddCondition(AnimatorConditionMode.IfNot, 0f, "Aiming");
                    }
                }
            }
            if (loadedClips[4])
            {
                var pState = sm.states.FirstOrDefault(s => s.state.name == "PistolShoot").state;
                if (!pState) pState = sm.AddState("PistolShoot", new Vector3(540f, 330f, 0f));
                pState.motion = loadedClips[4];
                pState.tag = "BasicAttack";
                pState.writeDefaultValues = true;
                if (aimState && !pState.transitions.Any(t => t.destinationState == aimState))
                {
                    var trAim = pState.AddTransition(aimState);
                    trAim.hasExitTime = true;
                    trAim.exitTime = 0.85f;
                    trAim.duration = 0.08f;
                    trAim.AddCondition(AnimatorConditionMode.If, 0f, "Aiming");
                }
                if (locoState && !pState.transitions.Any(t => t.destinationState == locoState))
                {
                    var tr = pState.AddTransition(locoState);
                    tr.hasExitTime = true;
                    tr.exitTime = 0.88f;
                    tr.duration = 0.10f;
                    tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "Aiming");
                }
            }
            EditorUtility.SetDirty(ctrl);
        }

        // 3. Ensure clean FBX import settings for combat weapons & VFX meshes
        string[] fbxs = { "WP_FirePirate_MagmaSaber.fbx", "VFX_Fire_SlashArc.fbx", "VFX_Fire_CrossSlash.fbx", "VFX_Fire_EmberWave.fbx" };
        foreach (var f in fbxs)
        {
            var mi = AssetImporter.GetAtPath(ModelsDir + f) as ModelImporter;
            if (mi && (mi.bakeAxisConversion || mi.importCameras || mi.importLights))
            {
                mi.bakeAxisConversion = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.SaveAndReimport();
            }
        }

        // Create realistic turbulent Fire Slash material (PirateLegends/FireSlashVfx with T_FF_Flame.png!)
        var fireSlashShader = Shader.Find("PirateLegends/FireSlashVfx")
                              ?? Shader.Find("PirateLegends/EnemyEnergyVfx")
                              ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var energyShader = fireSlashShader;
        var flameTexForSlash = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Textures/T_FF_Flame.png");
        var slashMat = LoadOrCreateMat(MatDir + "MAT_FireBasic_Slash.mat", fireSlashShader);
        if (flameTexForSlash && slashMat.HasProperty("_BaseMap")) slashMat.SetTexture("_BaseMap", flameTexForSlash);
        if (slashMat.HasProperty("_CoreColor"))  slashMat.SetColor("_CoreColor",  new Color(1f, 0.98f, 0.78f, 1f));
        if (slashMat.HasProperty("_MidColor"))   slashMat.SetColor("_MidColor",   new Color(1f, 0.36f, 0.02f, 1f));
        if (slashMat.HasProperty("_OuterColor")) slashMat.SetColor("_OuterColor", new Color(0.68f, 0.03f, 0.0f, 1f));
        if (slashMat.HasProperty("_Emission"))   slashMat.SetFloat("_Emission", 9.0f);
        if (slashMat.HasProperty("_Fade"))       slashMat.SetFloat("_Fade", 1f);
        if (slashMat.HasProperty("_Progress"))   slashMat.SetFloat("_Progress", 1f);
        if (slashMat.HasProperty("_Scroll"))     slashMat.SetVector("_Scroll", new Vector4(-2.4f, -1.8f, 0f, 0f));
        EditorUtility.SetDirty(slashMat);

        // Create additive Fire Spark particle material
        var partShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        var sparkMat = LoadOrCreateMat(MatDir + "MAT_FireBasic_Sparks.mat", partShader);
        var sparkTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Textures/T_FF_EmberSpark.png");
        if (sparkTex && sparkMat.HasProperty("_BaseMap")) sparkMat.SetTexture("_BaseMap", sparkTex);
        if (sparkMat.HasProperty("_BaseColor")) sparkMat.SetColor("_BaseColor", new Color(1f, 0.72f, 0.18f, 1f));
        if (sparkMat.HasProperty("_Surface"))   sparkMat.SetFloat("_Surface", 1f);
        if (sparkMat.HasProperty("_Blend"))     sparkMat.SetFloat("_Blend", 2f);
        sparkMat.renderQueue = 3100;
        EditorUtility.SetDirty(sparkMat);

        // Create turbulent animated HDR Blade Flame Sheath material (PirateLegends/BladeFireVfx)
        var sheathShader = Shader.Find("PirateLegends/BladeFireVfx") ?? energyShader;
        var sheathMat = LoadOrCreateMat(MatDir + "MAT_FireBasic_BladeSheath.mat", sheathShader);
        var flameTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Textures/T_FF_Flame.png");
        if (flameTex && sheathMat.HasProperty("_BaseMap")) sheathMat.SetTexture("_BaseMap", flameTex);
        if (sheathMat.HasProperty("_CoreColor"))   sheathMat.SetColor("_CoreColor", new Color(1f, 0.96f, 0.68f, 1f));
        if (sheathMat.HasProperty("_MidColor"))    sheathMat.SetColor("_MidColor",  new Color(1f, 0.36f, 0.02f, 1f));
        if (sheathMat.HasProperty("_OuterColor"))  sheathMat.SetColor("_OuterColor", new Color(0.75f, 0.04f, 0.0f, 1f));
        if (sheathMat.HasProperty("_Emission"))    sheathMat.SetFloat("_Emission", 7.0f);
        if (sheathMat.HasProperty("_ScrollSpeed")) sheathMat.SetVector("_ScrollSpeed", new Vector4(0.45f, -3.4f, 0f, 0f));
        if (sheathMat.HasProperty("_WaveAmp"))     sheathMat.SetFloat("_WaveAmp", 0.014f);
        EditorUtility.SetDirty(sheathMat);

        // Create realistic Flame particle material for the burning blades!
        var flameMat = LoadOrCreateMat(MatDir + "MAT_FireBasic_BladeFlame.mat", partShader);
        if (flameTex && flameMat.HasProperty("_BaseMap")) flameMat.SetTexture("_BaseMap", flameTex);
        if (flameMat.HasProperty("_BaseColor")) flameMat.SetColor("_BaseColor", new Color(1f, 0.78f, 0.28f, 1f));
        if (flameMat.HasProperty("_Surface"))   flameMat.SetFloat("_Surface", 1f);
        if (flameMat.HasProperty("_Blend"))     flameMat.SetFloat("_Blend", 2f);
        flameMat.renderQueue = 3100;
        EditorUtility.SetDirty(flameMat);

        // Create subtle dark smoke wisp material curling off the molten blades!
        var smokeMat = LoadOrCreateMat(MatDir + "MAT_FireBasic_BladeSmoke.mat", partShader);
        var smokeTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Textures/T_FF_SmokePuff.png");
        if (smokeTex && smokeMat.HasProperty("_BaseMap")) smokeMat.SetTexture("_BaseMap", smokeTex);
        if (smokeMat.HasProperty("_BaseColor")) smokeMat.SetColor("_BaseColor", new Color(0.16f, 0.12f, 0.11f, 0.34f));
        if (smokeMat.HasProperty("_Surface"))   smokeMat.SetFloat("_Surface", 1f);
        if (smokeMat.HasProperty("_Blend"))     smokeMat.SetFloat("_Blend", 0f);
        smokeMat.renderQueue = 3050;
        EditorUtility.SetDirty(smokeMat);

        // Wire FireBasicAttack onto PF_Player_Fire.prefab cleanly
        var prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (!prefabRoot)
        {
            Debug.LogError("FIRE_BASIC_SETUP_FAILED: Could not load " + PrefabPath);
            return;
        }
        try
        {
            var basic = prefabRoot.GetComponent<FireBasicAttack>();
            if (!basic) basic = prefabRoot.AddComponent<FireBasicAttack>();

            var so = new SerializedObject(basic);
            so.FindProperty("magmaSaberPrefab").objectReferenceValue   = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "WP_FirePirate_MagmaSaber.fbx");
            so.FindProperty("slashArcPrefab").objectReferenceValue     = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "VFX_Fire_SlashArc.fbx");
            so.FindProperty("crossSlashPrefab").objectReferenceValue   = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "VFX_Fire_CrossSlash.fbx");
            so.FindProperty("emberWavePrefab").objectReferenceValue     = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "VFX_Fire_EmberWave.fbx");
            so.FindProperty("piratePistolPrefab").objectReferenceValue  = AssetDatabase.LoadAssetAtPath<GameObject>(SharedDir + "WP_PirateFlintlockPistol.fbx");
            so.FindProperty("elementalBulletPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(SharedDir + "VFX_ElementalBullet.fbx");
            so.FindProperty("fireSlashMaterial").objectReferenceValue  = slashMat;
            so.FindProperty("fireSparkMaterial").objectReferenceValue  = sparkMat;
            so.FindProperty("bladeFlameMaterial").objectReferenceValue = flameMat;
            so.FindProperty("bladeSheathMaterial").objectReferenceValue = sheathMat;
            so.FindProperty("bladeSmokeMaterial").objectReferenceValue = smokeMat;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log("FIRE_BASIC_ATTACK_READY: Dual Magma Sabers + 3-Hit Left-Click Fire Combo wired onto PF_Player_Fire.prefab!");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    private static Material LoadOrCreateMat(string path, Shader shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        else if (m.shader != shader) m.shader = shader;
        return m;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int idx = path.LastIndexOf('/');
        EnsureFolder(path.Substring(0, idx));
        AssetDatabase.CreateFolder(path.Substring(0, idx), path.Substring(idx + 1));
    }
}
