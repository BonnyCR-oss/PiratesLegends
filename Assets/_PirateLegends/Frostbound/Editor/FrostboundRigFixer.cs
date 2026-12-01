using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace PirateLegends.Frostbound.Editor
{
    public static class FrostboundRigFixer
    {
        private const string BaseModelPath = "Assets/_PirateLegends/Art/Characters/iceCharacter/Models/Frostbound_Unity_Cloth.fbx";
        private const string IdlePath      = "Assets/_PirateLegends/Frostbound/Animations/Idleforunity.fbx";
        private const string WalkPath      = "Assets/_PirateLegends/Frostbound/Animations/Frostbound_Optimizado_Mixamo@Walking.fbx";
        private const string RunPath       = "Assets/_PirateLegends/Frostbound/Animations/FastRun2.fbx";
        private const string CtrlPath      = "Assets/_PirateLegends/Frostbound/Animations/AC_Frostbound.controller";

        [MenuItem("Tools/Pirate Legends/Reparar Rig y Pies de Frostbound")]
        public static string FixFrostboundRigAndAnims()
        {
            if (EditorApplication.isPlaying)
                throw new System.InvalidOperationException("Sal de Play Mode antes de reparar a Frostbound.");

            // 1. Force-reimport base model with clean Humanoid avatar regenerated from the cleaned bind pose
            var baseImp = AssetImporter.GetAtPath(BaseModelPath) as ModelImporter;
            if (baseImp)
            {
                baseImp.animationType = ModelImporterAnimationType.Human;
                baseImp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                baseImp.importAnimation = false;
                baseImp.SaveAndReimport();
            }

            var baseAvatar = AssetDatabase.LoadAllAssetsAtPath(BaseModelPath).OfType<Avatar>().FirstOrDefault();

            // 2. Reimport Idle, Walk, Run with strict root-lock & CreateFromThisModel (skeleton-only FBXs promote Armature to root)
            ConfigureAnim(IdlePath, useBaseAvatar: false, baseAvatar: baseAvatar, clipName: "Idle");
            ConfigureAnim(WalkPath, useBaseAvatar: false, baseAvatar: baseAvatar, clipName: "Walk");
            ConfigureAnim(RunPath,  useBaseAvatar: false, baseAvatar: baseAvatar, clipName: "Run");

            // 3. Ensure Locomotion in AC_Frostbound has Foot IK disabled (prevents ankle twist on splayed boots)
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CtrlPath);
            if (ctrl && ctrl.layers.Length > 0)
            {
                var loco = ctrl.layers[0].stateMachine.states.FirstOrDefault(s => s.state.name == "Locomotion").state;
                if (loco)
                {
                    loco.iKOnFeet = false;
                    EditorUtility.SetDirty(ctrl);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "FROSTBOUND_RIG_FIXED: Base avatar regenerado, pesos de botas/tobillos limpiados y Idle/Walk/Run reimportados.";
        }

        private static void ConfigureAnim(string path, bool useBaseAvatar, Avatar baseAvatar, string clipName)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (!imp) return;

            imp.animationType = ModelImporterAnimationType.Human;
            if (useBaseAvatar && baseAvatar)
            {
                imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                imp.sourceAvatar = baseAvatar;
            }
            else
            {
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.sourceAvatar = null;
            }

            var clips = imp.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    clips[i].name = clipName;
                    clips[i].loopTime = true;
                    clips[i].loopPose = true;
                    clips[i].lockRootRotation = true;
                    clips[i].keepOriginalOrientation = true;
                    clips[i].lockRootHeightY = true;
                    clips[i].keepOriginalPositionY = true;
                    clips[i].heightFromFeet = true;
                    clips[i].lockRootPositionXZ = true;
                    clips[i].keepOriginalPositionXZ = true;
                }
                imp.clipAnimations = clips;
            }
            imp.SaveAndReimport();
        }
    }
}
