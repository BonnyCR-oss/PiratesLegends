using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PirateLegends.EditorTools
{
    /// <summary>
    /// Configures the AAA VFX Pipeline for Pirate Legends:
    /// 1. URP Asset: enables HDR, Depth Texture (Soft Particles), and Opaque Texture (Heat Distortion).
    /// 2. Main Camera: enables Post-Processing & includes Default layer in Volume Layer Mask.
    /// 3. Global Volume: creates/wires ACES Tonemapping + HDR Bloom + Color Grading + subtle Vignette.
    /// 4. Creates ready-to-use AAA VFX Materials (4x4 Flipbooks + Voronoi Erosion + Heat Distortion).
    /// </summary>
    public static class VfxProPipelineSetup
    {
        private const string BaseDir = "Assets/_PirateLegends/Art/VFX/ProPipeline";
        private const string TexDir  = BaseDir + "/Textures";
        private const string MatDir  = "Assets/_PirateLegends/Resources/VFXPro";
        private const string ProfilePath = BaseDir + "/VFX_Pro_GlobalVolumeProfile.asset";

        [MenuItem("Tools/Pirate Legends/Configurar Pipeline VFX AAA (HDR + Bloom + Materiales)")]
        public static void ConfigureAll()
        {
            Directory.CreateDirectory(MatDir);

            // 1. URP Asset: HDR + Depth Texture + Opaque Texture
            var urpAsset = UniversalRenderPipeline.asset;
            if (urpAsset != null)
            {
                urpAsset.supportsHDR = true;
                urpAsset.supportsCameraDepthTexture = true;
                urpAsset.supportsCameraOpaqueTexture = true;
                EditorUtility.SetDirty(urpAsset);
            }

            // 2. Main Camera: Post-Processing enabled + Default layer included
            var cam = Camera.main;
            if (cam != null)
            {
                var camData = cam.GetUniversalAdditionalCameraData();
                if (camData != null)
                {
                    camData.renderPostProcessing = true;
                    camData.volumeLayerMask |= 1 << 0;
                    EditorUtility.SetDirty(camData);
                }
            }

            // 3. Global Volume Profile (ACES Tonemapping + HDR Bloom + Color Adjustments + Vignette)
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            if (!profile.TryGet<Tonemapping>(out var tone)) tone = profile.Add<Tonemapping>(true);
            tone.active = true;
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.95f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.65f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.68f;
            bloom.highQualityFiltering.overrideState = true;
            bloom.highQualityFiltering.value = true;

            if (!profile.TryGet<ColorAdjustments>(out var colorAdj)) colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.active = true;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 12f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 10f;

            if (!profile.TryGet<Vignette>(out var vignette)) vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.22f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.42f;

            EditorUtility.SetDirty(profile);

            // 4. Global Volume GameObject in active scene
            GameObject volGo = GameObject.Find("GlobalVolume_VFX_HDR");
            if (volGo == null)
            {
                volGo = new GameObject("GlobalVolume_VFX_HDR");
                var lightingRoot = GameObject.Find("06_Luz_y_atmosfera");
                if (lightingRoot != null) volGo.transform.SetParent(lightingRoot.transform, false);
            }
            volGo.layer = 0;
            var vol = volGo.GetComponent<Volume>() ?? volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.weight = 1f;
            vol.sharedProfile = profile;
            EditorUtility.SetDirty(vol);

            // 5. Create AAA VFX Materials
            var erosionShader = Shader.Find("PirateLegends/VFX_ProErosion");
            var distortShader = Shader.Find("PirateLegends/VFX_HeatDistortion");
            var noiseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/T_VFX_Noise_VoronoiPerlin.png");

            if (erosionShader != null)
            {
                CreateErosionMat("MAT_VFX_Pro_FireFlipbook", erosionShader,
                    "T_VFX_Flipbook_Fire.png", noiseTex,
                    new Color(2.8f, 1.35f, 0.45f, 1f), new Color(4.5f, 0.30f, 0.05f, 1f),
                    2.6f, 0.08f, additive: true);

                CreateErosionMat("MAT_VFX_Pro_SmokeFlipbook", erosionShader,
                    "T_VFX_Flipbook_Smoke.png", noiseTex,
                    new Color(0.32f, 0.30f, 0.34f, 1f), new Color(0.12f, 0.10f, 0.14f, 1f),
                    0.9f, 0.04f, additive: false);

                CreateErosionMat("MAT_VFX_Pro_LightningFlipbook", erosionShader,
                    "T_VFX_Flipbook_Lightning.png", noiseTex,
                    new Color(0.65f, 2.2f, 4.2f, 1f), new Color(0.35f, 1.2f, 3.8f, 1f),
                    3.2f, 0.04f, additive: true);

                CreateErosionMat("MAT_VFX_Pro_CrimsonLightningFlipbook", erosionShader,
                    "T_VFX_Flipbook_Lightning.png", noiseTex,
                    new Color(4.2f, 0.25f, 0.20f, 1f), new Color(2.5f, 0.05f, 0.35f, 1f),
                    3.4f, 0.05f, additive: true);

                CreateErosionMat("MAT_VFX_Pro_ImpactRingFlipbook", erosionShader,
                    "T_VFX_Flipbook_ImpactRing.png", noiseTex,
                    new Color(2.6f, 1.8f, 0.9f, 1f), new Color(3.5f, 0.45f, 0.15f, 1f),
                    2.8f, 0.06f, additive: true);

                CreateErosionMat("MAT_VFX_Pro_IceCrystal", erosionShader,
                    "T_VFX_IceCrystalFlake.png", noiseTex,
                    new Color(1.1f, 2.2f, 3.2f, 1f), new Color(1.8f, 2.8f, 3.8f, 1f),
                    1.6f, 0.015f, additive: true);

                CreateErosionMat("MAT_VFX_Pro_FrostWisp", erosionShader,
                    "T_VFX_FrostWisps.png", noiseTex,
                    new Color(0.75f, 1.55f, 2.2f, 1f), new Color(1.2f, 2.1f, 2.8f, 1f),
                    1.25f, 0.045f, additive: false);
            }

            if (distortShader != null)
            {
                string dp = MatDir + "/MAT_VFX_Pro_HeatDistortion.mat";
                var dm = AssetDatabase.LoadAssetAtPath<Material>(dp);
                if (dm == null) { dm = new Material(distortShader); AssetDatabase.CreateAsset(dm, dp); }
                else if (dm.shader != distortShader) dm.shader = distortShader;
                if (noiseTex != null) dm.SetTexture("_NoiseTex", noiseTex);
                dm.SetFloat("_Strength", 0.038f);
                EditorUtility.SetDirty(dm);
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("VFX_PRO_PIPELINE_READY: URP HDR + ACES + Bloom + OpaqueTexture + 6 AAA VFX Materials configured!");
        }

        private static void CreateErosionMat(
            string matName, Shader shader, string mainTexFile, Texture2D noiseTex,
            Color hdrTint, Color hdrEdge, float intensity, float warp, bool additive)
        {
            string path = MatDir + "/" + matName + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else if (mat.shader != shader) mat.shader = shader;

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + mainTexFile);
            if (tex != null) mat.SetTexture("_MainTex", tex);
            if (noiseTex != null) mat.SetTexture("_NoiseTex", noiseTex);
            mat.SetColor("_BaseColor", hdrTint);
            mat.SetColor("_EdgeColor", hdrEdge);
            mat.SetFloat("_EmissionIntensity", intensity);
            mat.SetFloat("_DistortStrength", warp);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            EditorUtility.SetDirty(mat);
        }
    }
}
