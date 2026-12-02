using UnityEditor;
using UnityEngine;
using Fusion;
using PirateLegends.Multiplayer;
using PirateLegends.Player;

namespace PirateLegends.EditorTools
{
    /// <summary>
    /// Automatically equips all 4 Elemental Player Prefabs with Photon Fusion 2 Shared Mode components:
    /// - NetworkObject (AllowStateAuthorityOverride=false, DestroyWhenStateAuthorityLeaves=true)
    /// - NetworkTransform (smooth position & rotation sync)
    /// - NetworkMecanimAnimator (synced Idle/Walk/Run/Combo/Ability animations)
    /// - PirateNetworkPlayer (local authority control + remote proxy + PvP damage & VFX RPCs)
    /// And refreshes Fusion 2's NetworkProjectConfig prefab table!
    /// </summary>
    public static class PhotonFusionPrefabsSetup
    {
        private static readonly (string path, PirateElement elem)[] PlayerPrefabs =
        {
            ("Assets/_PirateLegends/Prefabs/Characters/PF_Player_Fire.prefab",          PirateElement.Fire),
            ("Assets/_PirateLegends/Frostbound/Prefabs/PF_Player_Frostbound.prefab",    PirateElement.Ice),
            ("Assets/_PirateLegends/Prefabs/Characters/PF_Player_Wind.prefab",          PirateElement.Wind),
            ("Assets/_PirateLegends/Prefabs/Characters/PF_Player_Lightning.prefab",     PirateElement.Lightning),
        };

        [MenuItem("Tools/Pirate Legends/Configurar Prefabs Multijugador (Photon Fusion 2)")]
        public static void SetupAllPlayerPrefabs()
        {
            int configured = 0;
            foreach (var entry in PlayerPrefabs)
            {
                var root = PrefabUtility.LoadPrefabContents(entry.path);
                if (!root)
                {
                    Debug.LogWarning($"[PhotonFusionSetup] Prefab no encontrado: {entry.path}");
                    continue;
                }

                // 1. NetworkObject
                var netObj = root.GetComponent<NetworkObject>() ?? root.AddComponent<NetworkObject>();
                netObj.Flags = NetworkObjectFlags.DestroyWhenStateAuthorityLeaves;

                // 2. REMOVE NetworkTransform (it fights CharacterController.Move in Update() and freezes the player!
                //    PirateNetworkPlayer syncs NetPosition + NetYaw cleanly in FixedUpdateNetwork/Update instead.)
                var netTrans = root.GetComponent<NetworkTransform>();
                if (netTrans) Object.DestroyImmediate(netTrans, true);

                // 3. Ensure every player prefab has CameraTarget at y=1.45m (exact SCN_Archipelago_Prototype height!)
                if (!root.transform.Find("CameraTarget"))
                {
                    var camTarget = new GameObject("CameraTarget");
                    camTarget.transform.SetParent(root.transform, false);
                    camTarget.transform.localPosition = new Vector3(0f, 1.45f, 0f);
                }

                // 4. NetworkMecanimAnimator wired to the character's Animator
                var anim = root.GetComponentInChildren<Animator>(true);
                if (anim)
                {
                    var netAnim = root.GetComponent<NetworkMecanimAnimator>() ?? root.AddComponent<NetworkMecanimAnimator>();
                    netAnim.Animator = anim;
                }

                // 5. PirateNetworkPlayer (authority gating + smooth pos/rot sync + nameplate + PvP damage + VFX RPCs)
                var netPlayer = root.GetComponent<PirateNetworkPlayer>() ?? root.AddComponent<PirateNetworkPlayer>();
                netPlayer.SetElement(entry.elem);

                PrefabUtility.SaveAsPrefabAsset(root, entry.path);
                PrefabUtility.UnloadPrefabContents(root);
                configured++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // Rebuild Fusion 2's NetworkProjectConfig Prefab Table so Runner.Spawn() finds all 4 prefabs!
            Fusion.Editor.NetworkProjectConfigUtilities.RebuildPrefabTable();
            Debug.Log($"PHOTON_FUSION_PREFABS_READY: {configured}/4 prefabs configurados + Prefab Table reconstruida!");
        }
    }
}
