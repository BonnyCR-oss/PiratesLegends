using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using PirateLegends.Enemies;
using PirateLegends.Player;

namespace PirateLegends.EditorTools
{
    public static class ForjafuegoCombatSetup
    {
        private const string EnemyRoot = "Assets/_PirateLegends/Art/Characters/Enemies/";

        [MenuItem("PirateLegends/Setup/Wire Forjafuego Combat")]
        public static string WireAll()
        {
            if (EditorApplication.isPlaying)
                throw new System.InvalidOperationException("Sal de Play Mode antes de configurar el combate de Forjafuego.");

            (string folder, ForjafuegoEnemyKind kind)[] enemies =
            {
                ("ForjafuegoMinion", ForjafuegoEnemyKind.Minion),
                ("ForjafuegoShaco",  ForjafuegoEnemyKind.Shaco),
                ("ForjafuegoShen",   ForjafuegoEnemyKind.Shen),
                ("ForjafuegoAatrox", ForjafuegoEnemyKind.Aatrox),
            };

            int wiredEnemies = 0;
            int cleanedControllers = 0;

            foreach (var e in enemies)
            {
                // 1. Remove preview auto-cycling transitions from AnimatorController so AI drives states cleanly
                string ctrlPath = $"{EnemyRoot}{e.folder}/{e.folder}_Controller.controller";
                var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
                if (ctrl && ctrl.layers.Length > 0)
                {
                    var sm = ctrl.layers[0].stateMachine;
                    foreach (var cs in sm.states)
                    {
                        var st = cs.state;
                        foreach (var tr in st.transitions)
                            st.RemoveTransition(tr);
                    }
                    EditorUtility.SetDirty(ctrl);
                    cleanedControllers++;
                }

                // 2. Add & configure ForjafuegoEnemyCombat on the enemy prefab
                string prefabPath = $"{EnemyRoot}{e.folder}/PF_{e.folder}.prefab";
                var contents = PrefabUtility.LoadPrefabContents(prefabPath);
                if (contents)
                {
                    var combat = contents.GetComponent<ForjafuegoEnemyCombat>() ?? contents.AddComponent<ForjafuegoEnemyCombat>();
                    combat.ConfigureDefaults(e.kind);
                    PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                    PrefabUtility.UnloadPrefabContents(contents);
                    wiredEnemies++;
                }
            }

            // 3. Add PlayerHealth to all playable character prefabs
            string[] playerPrefabs =
            {
                "Assets/_PirateLegends/Prefabs/Characters/PF_Player_Fire.prefab",
                "Assets/_PirateLegends/Prefabs/Characters/PF_Player_Wind.prefab",
                "Assets/_PirateLegends/Frostbound/Prefabs/PF_Player_Frostbound.prefab"
            };
            int wiredPlayers = 0;
            var fireFlameMat  = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Characters/FirePirate/Combat/Materials/MAT_FireBasic_BladeFlame.mat");
            var fireSparkMat  = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Characters/FirePirate/Combat/Materials/MAT_FireBasic_Sparks.mat");
            var fireSmokeMat  = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Characters/FirePirate/Combat/Materials/MAT_FireBasic_BladeSmoke.mat");
            var fireSlashMat  = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Characters/FirePirate/Combat/Materials/MAT_FireBasic_Slash.mat");
            var fireSheathMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Characters/FirePirate/Combat/Materials/MAT_FireBasic_BladeSheath.mat");
            var shockwaveMesh = AssetDatabase.LoadAllAssetsAtPath("Assets/_PirateLegends/Art/Characters/Enemies/ForjafuegoVfx/Models/VFX_Aatrox_GroundCrack.fbx").OfType<Mesh>().FirstOrDefault();

            foreach (string pp in playerPrefabs)
            {
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(pp)) continue;
                var contents = PrefabUtility.LoadPrefabContents(pp);
                if (contents)
                {
                    if (!contents.GetComponent<PlayerHealth>())
                        contents.AddComponent<PlayerHealth>();
                    var fireAb = contents.GetComponentInChildren<FireAbility>(true);
                    if (fireAb)
                        fireAb.ConfigureVfxAssets(fireFlameMat, fireSparkMat, fireSmokeMat, fireSlashMat, fireSheathMat, shockwaveMesh);
                    PrefabUtility.SaveAsPrefabAsset(contents, pp);
                    PrefabUtility.UnloadPrefabContents(contents);
                    wiredPlayers++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.SaveOpenScenes();

            return $"COMBAT_WIRED: {wiredEnemies} enemigos Forjafuego, {cleanedControllers} controllers limpios, {wiredPlayers} prefabs de jugador con PlayerHealth.";
        }
    }
}
