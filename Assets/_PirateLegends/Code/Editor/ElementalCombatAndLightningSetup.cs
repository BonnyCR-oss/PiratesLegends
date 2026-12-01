using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using PirateLegends.Player;
using PirateLegends.UI;

namespace PirateLegends.EditorTools
{
    public static class ElementalCombatAndLightningSetup
    {
        private const string FirePrefabPath      = "Assets/_PirateLegends/Prefabs/Characters/PF_Player_Fire.prefab";
        private const string WindPrefabPath      = "Assets/_PirateLegends/Prefabs/Characters/PF_Player_Wind.prefab";
        private const string IcePrefabPath       = "Assets/_PirateLegends/Frostbound/Prefabs/PF_Player_Frostbound.prefab";
        private const string LightningPrefabPath = "Assets/_PirateLegends/Prefabs/Characters/PF_Player_Lightning.prefab";

        private const string FireCtrlPath      = "Assets/_PirateLegends/Art/Characters/FirePirate/Animations/AC_FirePirate.controller";
        private const string WindCtrlPath      = "Assets/_PirateLegends/Art/Characters/greenCharacter/Animations/AC_Wind.controller";
        private const string IceCtrlPath       = "Assets/_PirateLegends/Frostbound/Animations/AC_Frostbound.controller";
        private const string LightningCtrlPath = "Assets/_PirateLegends/Art/Characters/LightningPirate/Animations/AC_LightningPirate.controller";

        private const string ModelsDir = "Assets/_PirateLegends/Art/Characters/FirePirate/Combat/Models/";
        private const string SharedDir = "Assets/_PirateLegends/Art/Characters/SharedCombat/Models/";
        private const string AnimDir   = "Assets/_PirateLegends/Art/Characters/FirePirate/Animations/";
        private const string MatRoot   = "Assets/_PirateLegends/Art/Characters/SharedCombat/Materials/";

        [MenuItem("Tools/Pirate Legends/Configurar Combate Elemental y Pirata de Rayo")]
        public static string SetupAll()
        {
            if (EditorApplication.isPlaying)
                throw new System.InvalidOperationException("Sal de Play Mode antes de ejecutar esta configuración.");

            EnsureFolder("Assets/_PirateLegends/Art/Characters/SharedCombat/Materials");
            EnsureFolder("Assets/_PirateLegends/Art/Characters/LightningPirate/Materials");
            EnsureFolder("Assets/_PirateLegends/Art/Characters/LightningPirate/Animations");

            // Load shared combat models & bespoke 3D Blender elemental bullet meshes!
            var saberPrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "WP_FirePirate_MagmaSaber.fbx");
            var slashPrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "VFX_Fire_SlashArc.fbx");
            var crossPrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "VFX_Fire_CrossSlash.fbx");
            var wavePrefab   = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "VFX_Fire_EmberWave.fbx");
            var pistolPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SharedDir + "WP_PirateFlintlockPistol.fbx");
            var fallbackBullet = AssetDatabase.LoadAssetAtPath<GameObject>(SharedDir + "VFX_ElementalBullet.fbx");
            var fireBullet      = AssetDatabase.LoadAssetAtPath<GameObject>(SharedDir + "VFX_Bullet_Fireball.fbx") ?? fallbackBullet;
            var iceBullet       = AssetDatabase.LoadAssetAtPath<GameObject>(SharedDir + "VFX_Bullet_IceSpear.fbx") ?? fallbackBullet;
            var windBullet      = AssetDatabase.LoadAssetAtPath<GameObject>(SharedDir + "VFX_Bullet_WindTornado.fbx") ?? fallbackBullet;
            var lightningBullet = AssetDatabase.LoadAssetAtPath<GameObject>(SharedDir + "VFX_Bullet_LightningSpear.fbx") ?? fallbackBullet;
            var smokeMat     = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Characters/FirePirate/Combat/Materials/MAT_FireBasic_BladeSmoke.mat");
            var mistTex      = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_PirateLegends/Art/Characters/SharedCombat/Textures/T_VFX_VolumetricMist.png");
            if (smokeMat && mistTex && smokeMat.HasProperty("_BaseMap")) { smokeMat.SetTexture("_BaseMap", mistTex); EditorUtility.SetDirty(smokeMat); }

            // Upgrade Fire Pirate's bullet mesh & flame texture too!
            var fireFlameMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Characters/FirePirate/Combat/Materials/MAT_FireBasic_BladeFlame.mat");
            var realFlameTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_PirateLegends/Art/Characters/SharedCombat/Textures/T_VFX_RealisticFlame.png");
            if (fireFlameMat && realFlameTex && fireFlameMat.HasProperty("_BaseMap")) { fireFlameMat.SetTexture("_BaseMap", realFlameTex); EditorUtility.SetDirty(fireFlameMat); }
            UpgradeFirePrefabBullet(fireBullet);

            var basic1 = LoadClip(AnimDir + "ANIM_FirePirate_Basic1.fbx");
            var basic2 = LoadClip(AnimDir + "ANIM_FirePirate_Basic2.fbx");
            var basic3 = LoadClip(AnimDir + "ANIM_FirePirate_Basic3.fbx");
            var block  = LoadClip(AnimDir + "ANIM_FirePirate_Block.fbx");
            var aim    = LoadClip(AnimDir + "ANIM_FirePirate_PistolAim.fbx");
            var shoot  = LoadClip(AnimDir + "ANIM_FirePirate_PistolShoot.fbx");

            // 1. Create bespoke HDR materials with dedicated 512x512 realistic VFX textures per element!
            var iceMats = CreateElementMaterialSet("Ice",
                core: new Color(0.92f, 0.99f, 1.00f, 1f),
                mid:  new Color(0.24f, 0.78f, 1.00f, 1f),
                edge: new Color(0.06f, 0.30f, 0.85f, 1f),
                auraTexPath:  "Assets/_PirateLegends/Art/Characters/SharedCombat/Textures/T_VFX_VolumetricMist.png",
                sparkTexPath: "Assets/_PirateLegends/Art/Characters/SharedCombat/Textures/T_VFX_IceCrystalShard.png");

            var windMats = CreateElementMaterialSet("Wind",
                core: new Color(0.92f, 1.00f, 0.94f, 1f),
                mid:  new Color(0.18f, 0.94f, 0.56f, 1f),
                edge: new Color(0.04f, 0.48f, 0.32f, 1f),
                auraTexPath:  "Assets/_PirateLegends/Art/Characters/SharedCombat/Textures/T_VFX_WindVortexWisp.png",
                sparkTexPath: "Assets/_PirateLegends/Art/Characters/SharedCombat/Textures/T_VFX_WindVortexWisp.png");

            var lightMats = CreateElementMaterialSet("Lightning",
                core: new Color(0.96f, 0.99f, 1.00f, 1f),
                mid:  new Color(0.28f, 0.86f, 1.00f, 1f),
                edge: new Color(0.38f, 0.22f, 1.00f, 1f),
                auraTexPath:  "Assets/_PirateLegends/Art/Characters/SharedCombat/Textures/T_VFX_LightningBoltSprite.png",
                sparkTexPath: "Assets/_PirateLegends/Art/Characters/SharedCombat/Textures/T_VFX_LightningBoltSprite.png");

            // 2. Wire 6 combat animation states into Ice & Wind AnimatorControllers
            WireCombatStatesIntoController(IceCtrlPath,  basic1, basic2, basic3, block, aim, shoot);
            WireCombatStatesIntoController(WindCtrlPath, basic1, basic2, basic3, block, aim, shoot);

            // 3. Wire ElementalBasicAttack onto Ice (Frostbound) & Wind prefabs with bespoke 3D bullets!
            WirePrefabCombat(IcePrefabPath,  PirateElement.Ice,  saberPrefab, slashPrefab, crossPrefab, wavePrefab, pistolPrefab, iceBullet,  iceMats,  smokeMat);
            WirePrefabCombat(WindPrefabPath, PirateElement.Wind, saberPrefab, slashPrefab, crossPrefab, wavePrefab, pistolPrefab, windBullet, windMats, smokeMat);

            // 4. Create Lightning Pirate Material, Controller, and Prefab (from Fire Pirate base model + locomotion!)
            var lightningMat = CreateLightningCharacterMaterial();
            if (!AssetDatabase.LoadAssetAtPath<AnimatorController>(LightningCtrlPath))
                AssetDatabase.CopyAsset(FireCtrlPath, LightningCtrlPath);
            AssetDatabase.Refresh();
            var lightningCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(LightningCtrlPath);
            WireCombatStatesIntoController(LightningCtrlPath, basic1, basic2, basic3, block, aim, shoot);

            BuildLightningPiratePrefab(lightningMat, lightningCtrl, saberPrefab, slashPrefab, crossPrefab, wavePrefab, pistolPrefab, lightningBullet, lightMats, smokeMat);

            // 5. Register PF_Player_Lightning in Slot 4 ("Rayo") of TestCharacterSelector in the open scene!
            WireLightningIntoCharacterSelector();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.SaveOpenScenes();
            return "ELEMENTAL_COMBAT_READY: Hielo, Viento y nuevo Pirata de Rayo (con skin eléctrica y slot en el selector) listos.";
        }

        private struct ElementMats
        {
            public Material slash, sheath, aura, spark;
        }

        private static void UpgradeFirePrefabBullet(GameObject fireBullet)
        {
            if (!fireBullet || !AssetDatabase.LoadAssetAtPath<GameObject>(FirePrefabPath)) return;
            var contents = PrefabUtility.LoadPrefabContents(FirePrefabPath);
            if (!contents) return;
            var fb = contents.GetComponent<FireBasicAttack>();
            if (fb)
            {
                var so = new SerializedObject(fb);
                var prop = so.FindProperty("elementalBulletPrefab");
                if (prop != null) { prop.objectReferenceValue = fireBullet; so.ApplyModifiedProperties(); }
            }
            PrefabUtility.SaveAsPrefabAsset(contents, FirePrefabPath);
            PrefabUtility.UnloadPrefabContents(contents);
        }

        private static ElementMats CreateElementMaterialSet(string prefix, Color core, Color mid, Color edge, string auraTexPath, string sparkTexPath)
        {
            var slashShader  = Shader.Find("PirateLegends/FireSlashVfx") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var sheathShader = Shader.Find("PirateLegends/BladeFireVfx") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var partShader   = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var noiseTex     = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Textures/T_FF_MoltenLava_Albedo.png");
            var auraTex      = AssetDatabase.LoadAssetAtPath<Texture2D>(auraTexPath);
            var sparkTex     = AssetDatabase.LoadAssetAtPath<Texture2D>(sparkTexPath);

            var slash = GetOrCreateMat($"{MatRoot}MAT_{prefix}Basic_Slash.mat", slashShader);
            if (noiseTex && slash.HasProperty("_NoiseTex")) slash.SetTexture("_NoiseTex", noiseTex);
            if (slash.HasProperty("_CoreColor")) slash.SetColor("_CoreColor", core);
            if (slash.HasProperty("_MidColor"))  slash.SetColor("_MidColor", mid);
            if (slash.HasProperty("_EdgeColor")) slash.SetColor("_EdgeColor", edge);
            if (slash.HasProperty("_Emission"))  slash.SetFloat("_Emission", 5.2f);
            if (slash.HasProperty("_Progress"))  slash.SetFloat("_Progress", 0.5f);
            if (slash.HasProperty("_Fade"))      slash.SetFloat("_Fade", 1f);
            EditorUtility.SetDirty(slash);

            var sheath = GetOrCreateMat($"{MatRoot}MAT_{prefix}Basic_BladeSheath.mat", sheathShader);
            if (noiseTex && sheath.HasProperty("_NoiseTex")) sheath.SetTexture("_NoiseTex", noiseTex);
            if (sheath.HasProperty("_CoreColor")) sheath.SetColor("_CoreColor", core);
            if (sheath.HasProperty("_MidColor"))  sheath.SetColor("_MidColor", mid);
            if (sheath.HasProperty("_EdgeColor")) sheath.SetColor("_EdgeColor", edge);
            if (sheath.HasProperty("_Emission"))  sheath.SetFloat("_Emission", 4.8f);
            EditorUtility.SetDirty(sheath);

            var aura = GetOrCreateMat($"{MatRoot}MAT_{prefix}Basic_Aura.mat", partShader);
            ConfigureAdditiveParticleMat(aura, auraTex ? auraTex : sparkTex, mid);

            var spark = GetOrCreateMat($"{MatRoot}MAT_{prefix}Basic_Sparks.mat", partShader);
            ConfigureAdditiveParticleMat(spark, sparkTex ? sparkTex : auraTex, core);

            return new ElementMats { slash = slash, sheath = sheath, aura = aura, spark = spark };
        }

        private static void ConfigureAdditiveParticleMat(Material m, Texture2D tex, Color tint)
        {
            if (tex && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend"))   m.SetFloat("_Blend", 2f); // Additive
            if (m.HasProperty("_ZWrite"))  m.SetFloat("_ZWrite", 0f);
            m.renderQueue = 3000;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(m);
        }

        private static Material CreateLightningCharacterMaterial()
        {
            string matPath = "Assets/_PirateLegends/Art/Characters/LightningPirate/Materials/MAT_LightningPirate.mat";
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var mat = GetOrCreateMat(matPath, urpLit);

            var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_PirateLegends/Art/Characters/LightningPirate/Textures/T_LightningPirate_BaseColor.png");
            var emTex   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_PirateLegends/Art/Characters/LightningPirate/Textures/T_LightningPirate_Emission.png");
            var normTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_PirateLegends/Art/Characters/FirePirate/Textures/T_FirePirate_Normal.png");
            var metTex  = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_PirateLegends/Art/Characters/FirePirate/Textures/T_FirePirate_MetallicSmoothness.png");

            if (baseTex) mat.SetTexture("_BaseMap", baseTex);
            if (normTex) { mat.SetTexture("_BumpMap", normTex); mat.EnableKeyword("_NORMALMAP"); }
            if (metTex)  { mat.SetTexture("_MetallicGlossMap", metTex); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); }
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.42f);

            if (emTex)
            {
                mat.SetTexture("_EmissionMap", emTex);
                mat.SetColor("_EmissionColor", new Color(0.32f, 0.88f, 1.0f) * 2.2f);
                mat.EnableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void WireCombatStatesIntoController(string ctrlPath, AnimationClip b1, AnimationClip b2, AnimationClip b3, AnimationClip block, AnimationClip aim, AnimationClip shoot)
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (!ctrl || ctrl.layers.Length == 0) return;

            if (!ctrl.parameters.Any(p => p.name == "Blocking"))
                ctrl.AddParameter("Blocking", AnimatorControllerParameterType.Bool);
            if (!ctrl.parameters.Any(p => p.name == "Aiming"))
                ctrl.AddParameter("Aiming", AnimatorControllerParameterType.Bool);

            var sm = ctrl.layers[0].stateMachine;
            var loco = sm.states.FirstOrDefault(s => s.state.name == "Locomotion").state ?? sm.defaultState;

            (string name, AnimationClip clip, bool mirror, float speed)[] basics =
            {
                ("BasicAttack1", b1, false, 1.35f),
                ("BasicAttack2", b2, true,  1.40f),
                ("BasicAttack3", b3, false, 1.38f),
            };
            for (int i = 0; i < basics.Length; i++)
            {
                if (!basics[i].clip) continue;
                var st = sm.states.FirstOrDefault(s => s.state.name == basics[i].name).state
                         ?? sm.AddState(basics[i].name, new Vector3(540f, 40f + i * 70f, 0f));
                st.motion = basics[i].clip;
                st.mirror = basics[i].mirror;
                st.speed = basics[i].speed;
                st.tag = "BasicAttack";
                st.writeDefaultValues = true;
                if (loco && !st.transitions.Any(t => t.destinationState == loco))
                {
                    var tr = st.AddTransition(loco);
                    tr.hasExitTime = true;
                    tr.exitTime = 0.86f;
                    tr.duration = 0.12f;
                }
            }

            if (block)
            {
                var st = sm.states.FirstOrDefault(s => s.state.name == "BlockGuard").state
                         ?? sm.AddState("BlockGuard", new Vector3(540f, 260f, 0f));
                st.motion = block;
                st.tag = "Block";
                st.writeDefaultValues = true;
                if (loco && !loco.transitions.Any(t => t.destinationState == st))
                {
                    var toBlock = loco.AddTransition(st);
                    toBlock.hasExitTime = false;
                    toBlock.duration = 0.08f;
                    toBlock.AddCondition(AnimatorConditionMode.If, 0f, "Blocking");
                }
                if (loco && !st.transitions.Any(t => t.destinationState == loco))
                {
                    var fromBlock = st.AddTransition(loco);
                    fromBlock.hasExitTime = false;
                    fromBlock.duration = 0.10f;
                    fromBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "Blocking");
                }
            }

            AnimatorState aimState = null;
            if (aim)
            {
                aimState = sm.states.FirstOrDefault(s => s.state.name == "PistolAim").state
                           ?? sm.AddState("PistolAim", new Vector3(540f, 330f, 0f));
                aimState.motion = aim;
                aimState.tag = "PistolAim";
                aimState.writeDefaultValues = true;
                if (loco && !loco.transitions.Any(t => t.destinationState == aimState))
                {
                    var toAim = loco.AddTransition(aimState);
                    toAim.hasExitTime = false;
                    toAim.duration = 0.08f;
                    toAim.AddCondition(AnimatorConditionMode.If, 0f, "Aiming");
                }
                if (loco && !aimState.transitions.Any(t => t.destinationState == loco))
                {
                    var fromAim = aimState.AddTransition(loco);
                    fromAim.hasExitTime = false;
                    fromAim.duration = 0.10f;
                    fromAim.AddCondition(AnimatorConditionMode.IfNot, 0f, "Aiming");
                }
            }

            if (shoot)
            {
                var st = sm.states.FirstOrDefault(s => s.state.name == "PistolShoot").state
                         ?? sm.AddState("PistolShoot", new Vector3(540f, 400f, 0f));
                st.motion = shoot;
                st.tag = "Pistol";
                st.writeDefaultValues = true;
                if (aimState && !st.transitions.Any(t => t.destinationState == aimState))
                {
                    var toAim = st.AddTransition(aimState);
                    toAim.hasExitTime = true;
                    toAim.exitTime = 0.82f;
                    toAim.duration = 0.08f;
                    toAim.AddCondition(AnimatorConditionMode.If, 0f, "Aiming");
                }
                if (loco && !st.transitions.Any(t => t.destinationState == loco))
                {
                    var toLoco = st.AddTransition(loco);
                    toLoco.hasExitTime = true;
                    toLoco.exitTime = 0.84f;
                    toLoco.duration = 0.10f;
                    toLoco.AddCondition(AnimatorConditionMode.IfNot, 0f, "Aiming");
                }
            }

            EditorUtility.SetDirty(ctrl);
        }

        private static void WirePrefabCombat(
            string prefabPath, PirateElement elem,
            GameObject saber, GameObject slashArc, GameObject crossSlash, GameObject wave,
            GameObject pistol, GameObject bullet, ElementMats mats, Material smokeMat)
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)) return;
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            if (!contents) return;

            if (!contents.GetComponent<PlayerHealth>())
                contents.AddComponent<PlayerHealth>();

            var basic = contents.GetComponent<ElementalBasicAttack>() ?? contents.AddComponent<ElementalBasicAttack>();
            basic.Configure(elem, saber, slashArc, crossSlash, wave, pistol, bullet, mats.slash, mats.spark, mats.aura, mats.sheath, smokeMat);

            PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            PrefabUtility.UnloadPrefabContents(contents);
        }

        private static void BuildLightningPiratePrefab(
            Material lightningMat, AnimatorController lightningCtrl,
            GameObject saber, GameObject slashArc, GameObject crossSlash, GameObject wave,
            GameObject pistol, GameObject bullet, ElementMats mats, Material smokeMat)
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(LightningPrefabPath))
                AssetDatabase.CopyAsset(FirePrefabPath, LightningPrefabPath);
            AssetDatabase.Refresh();

            var contents = PrefabUtility.LoadPrefabContents(LightningPrefabPath);
            if (!contents) return;

            contents.name = "PF_Player_Lightning";

            // Remove Fire-specific components
            foreach (var fb in contents.GetComponentsInChildren<FireBasicAttack>(true)) Object.DestroyImmediate(fb);
            foreach (var fa in contents.GetComponentsInChildren<FireAbility>(true))     Object.DestroyImmediate(fa);
            foreach (var fm in contents.GetComponentsInChildren<FireMotionVfx>(true))   Object.DestroyImmediate(fm);

            // Apply Lightning skin material to character renderers
            foreach (var r in contents.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var arr = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < arr.Length; i++) arr[i] = lightningMat;
                r.sharedMaterials = arr;
            }

            // Assign Lightning AnimatorController (same locomotion: Idle/Walk/Run/Jump + 6 combat states)
            var anim = contents.GetComponentInChildren<Animator>(true);
            if (anim && lightningCtrl) anim.runtimeAnimatorController = lightningCtrl;

            if (!contents.GetComponent<PlayerHealth>())
                contents.AddComponent<PlayerHealth>();

            var basic = contents.GetComponent<ElementalBasicAttack>() ?? contents.AddComponent<ElementalBasicAttack>();
            basic.Configure(PirateElement.Lightning, saber, slashArc, crossSlash, wave, pistol, bullet, mats.slash, mats.spark, mats.aura, mats.sheath, smokeMat);

            PrefabUtility.SaveAsPrefabAsset(contents, LightningPrefabPath);
            PrefabUtility.UnloadPrefabContents(contents);
        }

        private static void WireLightningIntoCharacterSelector()
        {
            var sel = Object.FindFirstObjectByType<TestCharacterSelector>();
            if (!sel) return;
            var lightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LightningPrefabPath);
            if (!lightPrefab) return;

            var so = new SerializedObject(sel);
            var charsProp = so.FindProperty("characters");
            if (charsProp == null || !charsProp.isArray) return;

            if (charsProp.arraySize < 4) charsProp.arraySize = 4;
            var slot = charsProp.GetArrayElementAtIndex(3);
            slot.FindPropertyRelative("displayName").stringValue = "Rayo";
            slot.FindPropertyRelative("description").stringValue = "El pirata de tormenta. Canaliza relámpagos con sables y disparos eléctricos.";
            slot.FindPropertyRelative("controls").stringValue = "WASD · Mover   Shift · Correr   Espacio · Saltar\nClic Izq · Atacar/Disparar   Clic Der · Defensa/Apuntar   Q/Tab · Arma";
            slot.FindPropertyRelative("accent").colorValue = new Color(0.32f, 0.84f, 1.0f, 1f);
            slot.FindPropertyRelative("prefab").objectReferenceValue = lightPrefab;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(sel);
        }

        private static AnimationClip LoadClip(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        }

        private static Material GetOrCreateMat(string path, Shader sh)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else if (sh && m.shader != sh) m.shader = sh;
            return m;
        }

        private static void EnsureFolder(string path)
        {
            var parts = path.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
