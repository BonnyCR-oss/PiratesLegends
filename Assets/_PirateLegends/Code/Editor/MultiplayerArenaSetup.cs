using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PirateLegends.CameraSystem;
using PirateLegends.Multiplayer;

namespace PirateLegends.EditorTools
{
    /// <summary>
    /// Builds a dedicated, lightweight Multiplayer Test Arena scene (SCN_Multiplayer_Arena.unity)
    /// for testing Photon Fusion 2 Shared Mode with all 4 elemental characters!
    /// </summary>
    public static class MultiplayerArenaSetup
    {
        public const string SceneDir  = "Assets/_PirateLegends/Scenes/Multiplayer";
        public const string ScenePath = SceneDir + "/SCN_Multiplayer_Arena.unity";

        [MenuItem("Tools/Pirate Legends/Crear Escena de Prueba Multijugador (Photon Fusion)")]
        public static void BuildMultiplayerArenaScene()
        {
            Directory.CreateDirectory(SceneDir);

            // Create clean scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Lighting & HDR Global Volume (reuses our AAA ACES + HDR Bloom profile!)
            var lightRoot = new GameObject("01_Iluminacion_y_PostFX").transform;
            var sunGo = new GameObject("Sol_Arena");
            sunGo.transform.SetParent(lightRoot, false);
            sunGo.transform.rotation = Quaternion.Euler(46f, -35f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.95f, 0.86f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;

            var volProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_PirateLegends/Art/VFX/ProPipeline/VFX_Pro_GlobalVolumeProfile.asset");
            if (volProfile)
            {
                var volGo = new GameObject("GlobalVolume_VFX_HDR");
                volGo.transform.SetParent(lightRoot, false);
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 10f;
                vol.sharedProfile = volProfile;
            }

            // 2. Arena Floor & Perimeter Pillars (clean flat 70x70m Pirate Duel Arena)
            var envRoot = new GameObject("02_Arena_Pirata").transform;
            var stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Materials/MAT_CN_CursedStone.mat")
                        ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials/MAT_FF_BasaltMid.mat");
            var oceanMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/StarterIsland/Materials/MAT_PrototypeOcean.mat");

            // Flat 72x72m Arena Floor using BoxCollider (top surface EXACTLY at y=0.0m — NEVER Cylinder CapsuleCollider!)
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Plataforma_Arena_Principal";
            floor.transform.SetParent(envRoot, false);
            floor.transform.position = new Vector3(0f, -1f, 0f);
            floor.transform.localScale = new Vector3(72f, 2f, 72f);
            if (stoneMat) floor.GetComponent<Renderer>().sharedMaterial = stoneMat;

            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "Mar_Arena";
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.transform.SetParent(envRoot, false);
            sea.transform.position = new Vector3(0f, -1.8f, 0f);
            sea.transform.localScale = new Vector3(80f, 1f, 80f);
            if (oceanMat) sea.GetComponent<Renderer>().sharedMaterial = oceanMat;

            // 8 Perimeter Arena Pillars for visual cover & spatial orientation
            for (int i = 0; i < 8; i++)
            {
                float a = (i / 8f) * Mathf.PI * 2f;
                var pil = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pil.name = "Pilar_Arena_" + (i + 1);
                pil.transform.SetParent(envRoot, false);
                pil.transform.position = new Vector3(Mathf.Cos(a) * 32f, 4.5f, Mathf.Sin(a) * 32f);
                pil.transform.localScale = new Vector3(2.8f, 9f, 2.8f);
                if (stoneMat) pil.GetComponent<Renderer>().sharedMaterial = stoneMat;
            }

            // 3. 4 Player Spawn Points facing arena center
            var spawnRoot = new GameObject("03_Spawns_Multijugador").transform;
            var spawns = new Transform[4];
            Vector3[] coords =
            {
                new Vector3(0f, 0.5f, -16f),
                new Vector3(0f, 0.5f,  16f),
                new Vector3(-16f, 0.5f, 0f),
                new Vector3( 16f, 0.5f, 0f)
            };
            for (int i = 0; i < 4; i++)
            {
                var sp = new GameObject("Spawn_Player_" + (i + 1));
                sp.transform.SetParent(spawnRoot, false);
                sp.transform.position = coords[i];
                sp.transform.LookAt(Vector3.up * 0.5f);
                spawns[i] = sp.transform;
            }

            // 4. Main Camera with ThirdPersonOrbitCamera matching SCN_Archipelago_Prototype.unity (distance=5.5, pitch=14)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 14f, -28f);
            camGo.transform.LookAt(Vector3.zero);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.farClipPlane = 1500f;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.volumeLayerMask |= 1 << 0;
            var orbit = camGo.AddComponent<ThirdPersonOrbitCamera>();
            orbit.SetOrbitParameters(5.5f, 14f);
            orbit.enabled = false;

            // 5. Multiplayer Lobby & Spawner wired with all 4 character prefabs!
            var mgrGo = new GameObject("04_Multiplayer_Manager");
            var lobby = mgrGo.AddComponent<MultiplayerArenaLobby>();
            var prefabs = new GameObject[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Prefabs/Characters/PF_Player_Fire.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Frostbound/Prefabs/PF_Player_Frostbound.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Prefabs/Characters/PF_Player_Wind.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Prefabs/Characters/PF_Player_Lightning.prefab")
            };
            lobby.Configure(prefabs, spawns, orbit);

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Register scene in Build Settings so Photon Fusion 2 NetworkSceneManager can load it!
            var buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool exists = false;
            foreach (var s in buildScenes) if (s.path == ScenePath) { exists = true; break; }
            if (!exists)
            {
                buildScenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = buildScenes.ToArray();
            }

            Debug.Log("MULTIPLAYER_ARENA_READY: Created & registered " + ScenePath);
        }
    }
}
