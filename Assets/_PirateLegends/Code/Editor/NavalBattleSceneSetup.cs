using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PirateLegends.CameraSystem;
using PirateLegends.Player;
using PirateLegends.Ships;
using PirateLegends.World;

namespace PirateLegends.EditorTools
{
    /// <summary>
    /// Builds the dedicated Open-Sea Naval Battle Test Scene (SCN_NavalBattle_Test.unity)
    /// and reusable ship/cannon/cannonball prefabs strictly following _PirateLegends folder conventions!
    /// </summary>
    public static class NavalBattleSceneSetup
    {
        public const string ScenePath   = "Assets/_PirateLegends/Scenes/Ocean/SCN_NavalBattle_Test.unity";
        private const string ArchScene  = "Assets/_PirateLegends/Scenes/Ocean/SCN_Archipelago_Prototype.unity";
        private const string ModelsDir  = "Assets/_PirateLegends/Art/Ships/Models";
        private const string MatsDir    = "Assets/_PirateLegends/Art/Ships/Materials";
        private const string PrefabsDir = "Assets/_PirateLegends/Prefabs/Ships";

        [MenuItem("Tools/Pirate Legends/Crear Escena de Batalla Naval (SCN_NavalBattle_Test)")]
        public static void BuildNavalBattleScene()
        {
            Directory.CreateDirectory(MatsDir);
            Directory.CreateDirectory(PrefabsDir);

            // 1. Create URP Materials for Corona Negra Enemy Warship & Naval Cannons
            var matHull  = CreateUrpMat(MatsDir + "/MAT_CN_WarHull.mat",    new Color(0.10f, 0.08f, 0.09f), 0.12f, 0.30f);
            var matSails = CreateUrpMat(MatsDir + "/MAT_CN_BloodSails.mat", new Color(0.42f, 0.05f, 0.06f), 0.00f, 0.18f, new Color(0.55f, 0.04f, 0.04f));
            var matIron  = CreateUrpMat(MatsDir + "/MAT_CN_IronArmor.mat",  new Color(0.18f, 0.19f, 0.22f), 0.85f, 0.65f);
            var matTrim  = CreateUrpMat(MatsDir + "/MAT_CN_CursedTrim.mat", new Color(0.75f, 0.14f, 0.10f), 0.72f, 0.70f, new Color(1.40f, 0.22f, 0.10f));
            var matDeck  = CreateUrpMat(MatsDir + "/MAT_CN_DarkDeck.mat",   new Color(0.15f, 0.11f, 0.09f), 0.05f, 0.25f);
            var matBrass = CreateUrpMat(MatsDir + "/MAT_Cannon_Brass.mat",  new Color(0.78f, 0.58f, 0.22f), 0.85f, 0.72f);
            var matWood  = CreateUrpMat(MatsDir + "/MAT_Cannon_Wood.mat",   new Color(0.28f, 0.16f, 0.08f), 0.05f, 0.25f);

            // 2. Build PF_NavalCannonball.prefab
            var ballPrefab = BuildCannonballPrefab(matIron, matTrim);

            // 3. Build PF_NavalCannon.prefab
            var cannonPrefab = BuildCannonPrefab(matIron, matBrass, matWood);

            // 4. Build PF_EnemyShip_CoronaNegra.prefab (from our Blender-modified warship FBX!)
            var enemyShipPrefab = BuildEnemyShipPrefab(matHull, matSails, matIron, matTrim, matDeck);

            // 5. Create clean Open-Sea Naval Battle Scene!
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.52f, 0.64f, 0.76f);
            RenderSettings.fogDensity = 0.0014f;

            // Lighting & HDR Global Volume
            var lightRoot = new GameObject("01_Iluminacion_y_PostFX").transform;
            var sunGo = new GameObject("Sol_Oceano");
            sunGo.transform.SetParent(lightRoot, false);
            sunGo.transform.rotation = Quaternion.Euler(34f, -42f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.92f, 0.80f);
            sun.intensity = 1.65f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;

            var skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/StarterIsland/Materials/MAT_IslandSky.mat");
            if (skyMat) RenderSettings.skybox = skyMat;

            var volProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_PirateLegends/Art/VFX/ProPipeline/VFX_Pro_GlobalVolumeProfile.asset");
            if (volProfile)
            {
                var volGo = new GameObject("GlobalVolume_VFX_HDR");
                volGo.transform.SetParent(lightRoot, false);
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true; vol.priority = 10f; vol.sharedProfile = volProfile;
            }

            // Clone REAL animated Ocean ("02_Mar" with MSH_PrototypeOcean + MAT_Alba_ExpandedOcean + OceanWeather)
            // and working Player Ship ("Barco_pirata_fondeado") directly from SCN_Archipelago_Prototype!
            var seaRoot = new GameObject("02_Mar_Abierto").transform;
            var shipsRoot = new GameObject("03_Barcos_Navales").transform;
            CloneOceanAndPlayerShip(seaRoot, shipsRoot, out GameObject oceanGo, out GameObject playerShipGo);
            if (!playerShipGo)
            {
                Debug.LogError("[NavalBattleSetup] Could not clone player ship from SCN_Archipelago_Prototype.unity!");
                return;
            }
            var oceanWeather = oceanGo ? oceanGo.GetComponentInChildren<OceanWeather>(true) : null;
            var oceanRenderer = oceanWeather ? oceanWeather.GetComponent<Renderer>() : (oceanGo ? oceanGo.GetComponentInChildren<Renderer>(true) : null);

            playerShipGo.name = "La_Desobediente";
            playerShipGo.transform.position = new Vector3(0f, 4.68f, 0f);
            playerShipGo.transform.rotation = Quaternion.identity;
            playerShipGo.transform.localScale = Vector3.one * 0.80f;

            // CRITICAL FIX: Re-bind ShipWaterline.ocean to the cloned ocean renderer so water NEVER enters the lower hold (sótano)!
            var waterline = playerShipGo.GetComponentInChildren<ShipWaterline>(true);
            if (waterline && oceanRenderer)
            {
                var soWl = new SerializedObject(waterline);
                soWl.FindProperty("ocean").objectReferenceValue = oceanRenderer;
                soWl.ApplyModifiedPropertiesWithoutUndo();
            }

            // Ensure Player Ship has ShipHealth + 4 Deck Breach Points seated right on the main deck (localY = -3.45)!
            var pBreaches = CreateBreachPoints(playerShipGo.transform, new[]
            {
                new Vector3(-2.1f, -3.42f,  6.5f),
                new Vector3( 2.1f, -3.42f,  6.5f),
                new Vector3(-2.1f, -3.42f,  1.5f),
                new Vector3( 2.1f, -3.42f,  1.5f),
            });
            var pHealth = playerShipGo.GetComponent<ShipHealth>() ?? playerShipGo.AddComponent<ShipHealth>();
            pHealth.Configure("LA DESOBEDIENTE", true, 750f, pBreaches);

            // Mount 6 Interactive 3D Naval Cannons SEATED FLUSH on the actual wooden deck planks!
            MountCannonsOnShip(playerShipGo.transform, cannonPrefab, ballPrefab);

            // Spawn Player (PF_Player_Fire) standing right next to the Helm on the quarterdeck!
            var playerRoot = new GameObject("04_Jugador_y_Camara").transform;
            var firePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Prefabs/Characters/PF_Player_Fire.prefab");
            var playerGo = PrefabUtility.InstantiatePrefab(firePrefab, playerRoot) as GameObject;
            var helm = playerShipGo.GetComponent<PirateShipHelm>();
            Vector3 deckSpawn = playerShipGo.transform.TransformPoint(new Vector3(0.0f, 1.95f, -7.2f));
            if (Physics.Raycast(deckSpawn + Vector3.up * 3f, Vector3.down, out RaycastHit spawnHit, 10f))
                deckSpawn = spawnHit.point + Vector3.up * 0.15f;
            if (playerGo)
            {
                playerGo.name = "Pirata_Capitan";
                playerGo.transform.position = deckSpawn;
                playerGo.transform.rotation = Quaternion.identity;
            }

            // Main Camera with ThirdPersonOrbitCamera (exact SCN_Archipelago_Prototype settings!)
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(playerRoot, false);
            camGo.transform.position = deckSpawn + new Vector3(0f, 3.2f, -6f);
            var cam = camGo.GetComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.farClipPlane = 4500f;
            var cData = camGo.AddComponent<UniversalAdditionalCameraData>();
            cData.renderPostProcessing = true;
            cData.volumeLayerMask |= 1 << 0;
            var orbit = camGo.AddComponent<ThirdPersonOrbitCamera>();
            orbit.SetOrbitParameters(5.5f, 14f);

            if (playerGo)
            {
                var reader = playerGo.GetComponent<PlayerInputReader>();
                var loco = playerGo.GetComponent<PlayerLocomotion>();
                if (loco) loco.CameraTransform = cam.transform;
                var pivot = playerGo.transform.Find("CameraTarget") ?? playerGo.transform;
                orbit.Configure(pivot, reader, playerGo.transform);

                // Wire OceanWeather to our open-sea sun & player so real waves, foam & sky run cleanly!
                if (oceanWeather)
                {
                    var soOw = new SerializedObject(oceanWeather);
                    soOw.FindProperty("input").objectReferenceValue = reader;
                    soOw.FindProperty("player").objectReferenceValue = playerGo.transform;
                    soOw.FindProperty("sun").objectReferenceValue = sun;
                    soOw.FindProperty("island").objectReferenceValue = null;
                    soOw.FindProperty("islands").arraySize = 0;
                    soOw.FindProperty("dockRamp").objectReferenceValue = null;
                    soOw.FindProperty("localLighting").objectReferenceValue = null;
                    soOw.FindProperty("rain").objectReferenceValue = null;
                    soOw.FindProperty("initialPreset").enumValueIndex = (int)IslandWeatherPreset.DayClear;
                    soOw.ApplyModifiedPropertiesWithoutUndo();
                    if (loco) loco.Water = oceanWeather;
                }

                // Wire PirateShipHelm.player & real OceanWeather so La Desobediente rides real waves!
                if (helm)
                {
                    var soHelm = new SerializedObject(helm);
                    soHelm.FindProperty("player").objectReferenceValue = loco;
                    soHelm.FindProperty("island").objectReferenceValue = null;
                    soHelm.FindProperty("islands").arraySize = 0;
                    soHelm.FindProperty("dockBoardingPoint").objectReferenceValue = null;
                    soHelm.FindProperty("dockBoardingPoints").arraySize = 0;
                    soHelm.FindProperty("weather").objectReferenceValue = oceanWeather;
                    soHelm.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Spawn First Corona Negra Enemy Warship 95m ahead AT WATERLINE y=4.68f!
            var enemyGo = PrefabUtility.InstantiatePrefab(enemyShipPrefab, shipsRoot) as GameObject;
            ShipHealth enemyHealth = null;
            if (enemyGo)
            {
                enemyGo.name = "Galeon_CoronaNegra_01";
                enemyGo.transform.position = new Vector3(38f, 4.68f, 92f);
                enemyGo.transform.rotation = Quaternion.Euler(0f, -155f, 0f);
                var ai = enemyGo.GetComponent<EnemyShipAI>();
                if (ai) ai.Configure(playerShipGo.transform, ballPrefab);
                enemyHealth = enemyGo.GetComponent<ShipHealth>();
            }

            // Naval Battle HUD, Boarding System & Wave Controller
            var mgrGo = new GameObject("05_Naval_Battle_Manager");
            var hud = mgrGo.AddComponent<NavalBattleHUD>();
            hud.Configure(pHealth, helm, enemyShipPrefab, ballPrefab, enemyHealth);
            var boarding = mgrGo.AddComponent<ShipBoardingSystem>();
            boarding.Configure(playerShipGo.transform, helm);

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneInBuild(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("NAVAL_BATTLE_SCENE_READY: Created SCN_NavalBattle_Test.unity + Corona Negra Warship + Cannons + Cannonballs!");
        }

        private static void CloneOceanAndPlayerShip(Transform seaParent, Transform shipParent, out GameObject oceanClone, out GameObject shipClone)
        {
            oceanClone = null;
            shipClone = null;
            var arch = EditorSceneManager.OpenScene(ArchScene, OpenSceneMode.Additive);
            foreach (var root in arch.GetRootGameObjects())
            {
                if (root.name == "02_Mar" && oceanClone == null)
                {
                    oceanClone = Object.Instantiate(root, seaParent);
                    oceanClone.name = "Mar_Animado_Oceano";
                    oceanClone.transform.position = Vector3.zero;
                    oceanClone.transform.localScale = Vector3.one;
                }
                if (shipClone == null)
                {
                    var helm = root.GetComponentInChildren<PirateShipHelm>(true);
                    if (helm) shipClone = Object.Instantiate(helm.gameObject, shipParent);
                }
            }
            EditorSceneManager.CloseScene(arch, true);
        }

        private static void MountCannonsOnShip(Transform shipRoot, GameObject cannonPrefab, GameObject ballPrefab)
        {
            var container = new GameObject("Canones_Navales").transform;
            container.SetParent(shipRoot, false);

            // 3 Port (Left, -X) + 3 Starboard (Right, +X) along the open mid-deck gunwales (z = 1.8, 5.2, 8.6)
            // Raycast straight down onto StylShip_FloorMid so every wheel sits 100% FLUSH on the deck planks!
            Physics.SyncTransforms();
            float[] zCoords = { 1.8f, 5.2f, 8.6f };
            for (int side = 0; side < 2; side++)
            {
                bool isPort = (side == 0);
                float xOff = isPort ? -3.15f : 3.15f;
                float yRot = isPort ? -90f : 90f;

                for (int i = 0; i < zCoords.Length; i++)
                {
                    float localDeckY = -3.49f;
                    Vector3 probeWorld = shipRoot.TransformPoint(new Vector3(xOff * 0.72f, 2.0f, zCoords[i]));
                    if (Physics.Raycast(probeWorld, Vector3.down, out RaycastHit hit, 14f))
                    {
                        float hitLocalY = shipRoot.InverseTransformPoint(hit.point).y;
                        if (hitLocalY > -5.5f && hitLocalY < -1.0f) localDeckY = hitLocalY;
                    }

                    var cGo = PrefabUtility.InstantiatePrefab(cannonPrefab, container) as GameObject;
                    if (!cGo) continue;
                    cGo.name = (isPort ? "Canon_Babor_" : "Canon_Estribor_") + (i + 1);
                    cGo.transform.localPosition = new Vector3(xOff, localDeckY, zCoords[i]);
                    cGo.transform.localRotation = Quaternion.Euler(0f, yRot, 0f);
                    cGo.transform.localScale = Vector3.one * 1.15f;

                    var barrel = cGo.transform.Find("Cannon_Barrel") ?? cGo.transform;
                    var muzzle = barrel.Find("MuzzlePoint");
                    if (!muzzle)
                    {
                        var mGo = new GameObject("MuzzlePoint");
                        mGo.transform.SetParent(barrel, false);
                        mGo.transform.localPosition = new Vector3(0f, 0f, 1.45f);
                        muzzle = mGo.transform;
                    }

                    var st = cGo.GetComponent<ShipCannonStation>() ?? cGo.AddComponent<ShipCannonStation>();
                    st.Configure(isPort, barrel, muzzle, ballPrefab);
                }
            }
        }

        private static GameObject BuildCannonballPrefab(Material matIron, Material matGlow)
        {
            string path = PrefabsDir + "/PF_NavalCannonball.prefab";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "/SM_Cannonball_Naval.fbx");
            var go = src ? Object.Instantiate(src) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "PF_NavalCannonball";
            go.transform.localScale = Vector3.one * 1.15f;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Length >= 2 ? new[] { matIron, matGlow } : new[] { matIron };
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject BuildCannonPrefab(Material matIron, Material matBrass, Material matWood)
        {
            string path = PrefabsDir + "/PF_NavalCannon.prefab";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "/SM_PirateCannon_Naval.fbx");
            var go = src ? Object.Instantiate(src) : GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "PF_NavalCannon";
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r.name.Contains("Barrel"))
                    r.sharedMaterials = r.sharedMaterials.Length >= 2 ? new[] { matIron, matBrass } : new[] { matIron };
                else
                    r.sharedMaterials = r.sharedMaterials.Length >= 2 ? new[] { matWood, matBrass } : new[] { matWood };
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject BuildEnemyShipPrefab(Material hull, Material sails, Material iron, Material trim, Material deck)
        {
            string path = PrefabsDir + "/PF_EnemyShip_CoronaNegra.prefab";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(ModelsDir + "/SM_EnemyShip_CoronaNegra.fbx");
            var root = new GameObject("PF_EnemyShip_CoronaNegra");
            if (src)
            {
                var visual = Object.Instantiate(src, root.transform);
                visual.name = "Visual_Warship_CoronaNegra";
                visual.transform.localScale = Vector3.one * 0.80f; // Matches La Desobediente's exact 0.80 scale!
                foreach (var r in visual.GetComponentsInChildren<Renderer>())
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        string mn = mats[i] ? mats[i].name.ToLower() : "";
                        if (mn.Contains("sail")) mats[i] = sails;
                        else if (mn.Contains("iron")) mats[i] = iron;
                        else if (mn.Contains("trim")) mats[i] = trim;
                        else if (mn.Contains("deck")) mats[i] = deck;
                        else mats[i] = hull;
                    }
                    r.sharedMaterials = mats;
                }
            }

            // Clean hull BoxCollider (cannon hit-box + walkable enemy deck surface at top y=2.6m!)
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.2f, 0f);
            col.size = new Vector3(11.5f, 4.8f, 26f);

            // Dedicated flat walkable deck floor collider on the enemy warship so you can run across it cleanly!
            var deckGo = new GameObject("Cubierta_Caminable_Enemigo");
            deckGo.transform.SetParent(root.transform, false);
            var deckCol = deckGo.AddComponent<BoxCollider>();
            deckCol.center = new Vector3(0f, 2.55f, 0f);
            deckCol.size = new Vector3(9.5f, 0.35f, 22f);

            var breaches = CreateBreachPoints(root.transform, new[]
            {
                new Vector3(-4.2f, 3.5f,  4.0f),
                new Vector3( 4.2f, 3.5f,  4.0f),
                new Vector3(-4.2f, 3.5f, -4.0f),
                new Vector3( 4.2f, 3.5f, -4.0f),
            });
            var sh = root.AddComponent<ShipHealth>();
            sh.Configure("GALEÓN CORONA NEGRA", false, 600f, breaches);
            root.AddComponent<EnemyShipAI>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Transform[] CreateBreachPoints(Transform ship, Vector3[] localOffsets)
        {
            var pts = new Transform[localOffsets.Length];
            var holder = new GameObject("Puntos_Brecha_Casco").transform;
            holder.SetParent(ship, false);
            for (int i = 0; i < localOffsets.Length; i++)
            {
                var p = new GameObject($"Brecha_{i + 1}").transform;
                p.SetParent(holder, false);
                p.localPosition = localOffsets[i];
                pts[i] = p;
            }
            return pts;
        }

        private static Material CreateUrpMat(string path, Color baseCol, float metallic, float smooth, Color? emission = null)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (!mat)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = sh;
            mat.SetColor("_BaseColor", baseCol);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smooth);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void RegisterSceneInBuild(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes) if (s.path == scenePath) return;
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
