using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using PirateLegends.Cinematics;
using PirateLegends.Player;

namespace PirateLegends.EditorTools
{
    /// <summary>
    /// Creates the AAA 6-Act Opening Cinematic scene (SCN_OpeningCinematic.unity):
    /// - Live 3D Hero Stage with all 4 Elemental Pirates in dramatic V-formation, 4 colored rim lights,
    ///   HDR ACES Bloom Global Volume, and floating 3D golden embers!
    /// - 2.5D Crossfading Nautical Chart / Storm / Elemental Awakening layers + 6 ElevenLabs Spanish VO lines!
    /// - Registers SCN_OpeningCinematic as Build Settings Scene 0 -> SCN_InterfaceTest (Main Menu)!
    /// </summary>
    public static class OpeningCinematicSetup
    {
        public const string SceneDir  = "Assets/_PirateLegends/Scenes/Cinematics";
        public const string ScenePath = SceneDir + "/SCN_OpeningCinematic.unity";
        private const string MenuScenePath = "Assets/_PirateLegends/Scenes/Tests/SCN_InterfaceTest.unity";
        private const string ArchScenePath = "Assets/_PirateLegends/Scenes/Ocean/SCN_Archipelago_Prototype.unity";

        private const string HudArtDir  = "Assets/_PirateLegends/Art/UI/ElementalHUD";
        private const string TreeArtDir = "Assets/_PirateLegends/Art/UI/SkillTree";
        private const string MapArtDir  = "Assets/_PirateLegends/Art/UI/Map";

        [MenuItem("Tools/Pirate Legends/Crear Escena de Cinemática de Apertura AAA (SCN_OpeningCinematic)")]
        public static void BuildOpeningCinematicScene()
        {
            Directory.CreateDirectory(SceneDir);
            EnsureArtSprites();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.06f, 0.08f, 0.13f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.03f, 0.06f);
            RenderSettings.fogDensity = 0.045f;

            // 1. URP HDR Cinema Camera + Post-Processing + AudioListener
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 1.8f, 5.5f);
            camGo.transform.LookAt(new Vector3(0f, 1.3f, 0f));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.015f, 0.022f, 0.042f);
            cam.fieldOfView = 38f; // True 50mm cinematic lens FOV!
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.volumeLayerMask |= 1 << 0;

            // 2. HDR ACES + Bloom Global Volume
            var volProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_PirateLegends/Art/VFX/ProPipeline/VFX_Pro_GlobalVolumeProfile.asset");
            if (volProfile)
            {
                var volGo = new GameObject("GlobalVolume_VFX_HDR");
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true; vol.priority = 10f; vol.sharedProfile = volProfile;
            }

            // 3. LIVE 3D HERO STAGE (All 4 Elemental Pirates in dramatic V-Formation + Rim Lights + 3D Embers!)
            var heroStage = Build3DHeroStage(out ParticleSystem embers);

            // 4. EventSystem (InputSystemUIInputModule)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // 5. Fullscreen 1920x1080 Cinema Canvas
            var canvasGo = new GameObject("Canvas_OpeningCinematic", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var rootRt = canvasGo.GetComponent<RectTransform>();
            var director = canvasGo.AddComponent<PirateOpeningCinematic>();

            var font       = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var sheenMat   = AssetDatabase.LoadAssetAtPath<Material>(HudArtDir + "/MAT_HUD_ElementalSheen.mat");
            var bannerSpr  = AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/FRAME_ObjectiveBanner_Ornate.png");
            var vigSpr     = AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/SPR_HUD_Vignette.png");
            var roundedSpr = AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/SPR_HUD_RoundedPanel.png");

            // Shakeable 2.5D Backdrop Group (fades out cleanly in Act 5 to reveal the Live 3D Hero Stage!)
            var stageGo = new GameObject("Escenario_Fondos_25D", typeof(RectTransform), typeof(CanvasGroup));
            stageGo.transform.SetParent(rootRt, false);
            var stageRt = stageGo.GetComponent<RectTransform>();
            StretchFull(stageRt);
            var bgStageGrp = stageGo.GetComponent<CanvasGroup>();
            bgStageGrp.blocksRaycasts = false;

            var bgA = CreateImage("Backdrop_A", stageRt, null, Color.black);
            StretchFull(bgA.rectTransform);
            var bgB = CreateImage("Backdrop_B", stageRt, null, new Color(1f, 1f, 1f, 0f));
            StretchFull(bgB.rectTransform);

            // Atmosphere Grade + Cinema Edge Vignette
            var grade = CreateImage("ColorGrade_Atmosfera", rootRt, null, new Color(0.08f, 0.02f, 0.04f, 0.25f));
            StretchFull(grade.rectTransform);
            grade.raycastTarget = false;

            var vig = CreateImage("Vignette_Cine", rootRt, vigSpr, new Color(0.01f, 0.01f, 0.02f, 0.84f));
            StretchFull(vig.rectTransform);
            vig.raycastTarget = false;

            // Centerpiece Emblem (Darius Vhal / 4 Elements)
            var crestGo = new GameObject("Emblema_Central", typeof(RectTransform), typeof(CanvasGroup));
            crestGo.transform.SetParent(rootRt, false);
            var crestRt = crestGo.GetComponent<RectTransform>();
            SetAnchorPos(crestRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 36f), new Vector2(720f, 300f));
            var crestGrp = crestGo.GetComponent<CanvasGroup>();
            crestGrp.alpha = 0f; crestGrp.blocksRaycasts = false;

            var crestImg = CreateImage("Icono_Elemento", crestRt, null, Color.white);
            crestImg.material = sheenMat;
            SetAnchorPos(crestImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(188f, 188f));

            var crestCap = CreateText("Txt_Emblema", crestRt, font, "DARIUS VHAL · LA CORONA NEGRA", 30, FontStyle.Bold, new Color(1f, 0.90f, 0.65f), TextAnchor.MiddleCenter);
            SetAnchorPos(crestCap.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(720f, 46f));

            // Ornate Final Title Card (floats cleanly above the 3D silhouettes in Act 6!)
            var titleGo = new GameObject("Tarjeta_Titulo_Final", typeof(RectTransform), typeof(CanvasGroup));
            titleGo.transform.SetParent(rootRt, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            SetAnchorPos(titleRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(880f, 224f));
            var titleGrp = titleGo.GetComponent<CanvasGroup>();
            titleGrp.alpha = 0f; titleGrp.blocksRaycasts = false;

            var titleBanner = CreateImage("Placa_Titulo", titleRt, bannerSpr, Color.white);
            titleBanner.material = sheenMat;
            StretchFull(titleBanner.rectTransform);

            var titleMain = CreateText("Txt_Titulo_Principal", titleRt, font, "PIRATE LEGENDS 3D", 42, FontStyle.Bold, new Color(1f, 0.92f, 0.66f), TextAnchor.MiddleCenter);
            SetAnchorPos(titleMain.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(740f, 54f));

            var titleSub = CreateText("Txt_Subtitulo_Principal", titleRt, font, "LA REBELIÓN DE LA DESOBEDIENTE", 15, FontStyle.Bold, new Color(0.92f, 0.86f, 0.74f), TextAnchor.MiddleCenter);
            SetAnchorPos(titleSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -28f), new Vector2(680f, 26f));

            // 2.39:1 Cinema Letterbox Bars
            var topBar = CreateImage("Letterbox_Top", rootRt, null, Color.black);
            SetAnchorPos(topBar.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 92f));
            var botBar = CreateImage("Letterbox_Bottom", rootRt, null, Color.black);
            SetAnchorPos(botBar.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 118f));

            // Subtle golden progress hairline along very bottom
            var progLine = CreateImage("Barra_Progreso_Cine", rootRt, null, new Color(0.92f, 0.72f, 0.28f, 0.75f));
            SetAnchorPos(progLine.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 4f));
            progLine.type = Image.Type.Filled; progLine.fillMethod = Image.FillMethod.Horizontal; progLine.fillAmount = 0f;

            // Cinematic Subtitles inside lower letterbox
            var subGo = new GameObject("Subtitulos_Cine", typeof(RectTransform), typeof(CanvasGroup));
            subGo.transform.SetParent(rootRt, false);
            var subRt = subGo.GetComponent<RectTransform>();
            SetAnchorPos(subRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(1420f, 76f));
            var subGrp = subGo.GetComponent<CanvasGroup>();
            subGrp.alpha = 0f; subGrp.blocksRaycasts = false;
            var subTxt = CreateText("Txt_Subtitulos", subRt, font, "", 22, FontStyle.Italic, new Color(0.98f, 0.94f, 0.84f), TextAnchor.MiddleCenter);
            StretchFull(subTxt.rectTransform);

            // Skip Button bottom-right
            var skipImg = CreateImage("Btn_Saltar_Cinematica", rootRt, roundedSpr, new Color(0.14f, 0.12f, 0.10f, 0.86f));
            if (roundedSpr) skipImg.type = Image.Type.Sliced;
            SetAnchorPos(skipImg.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 38f), new Vector2(182f, 40f));
            var skipOut = skipImg.gameObject.AddComponent<Outline>();
            skipOut.effectColor = new Color(0.84f, 0.66f, 0.30f, 0.78f);
            skipOut.effectDistance = new Vector2(1.2f, -1.2f);
            var skipBtn = skipImg.gameObject.AddComponent<Button>();
            var skipLbl = CreateText("Label", skipImg.rectTransform, font, "SALTAR  [ESPACIO]", 12, FontStyle.Bold, new Color(0.98f, 0.92f, 0.74f), TextAnchor.MiddleCenter);
            StretchFull(skipLbl.rectTransform);

            // Screen Flash & Fade-to-Black Curtain
            var flash = CreateImage("Flash_Relampago", rootRt, null, new Color(1f, 1f, 1f, 0f));
            StretchFull(flash.rectTransform); flash.raycastTarget = false;

            var fadeGo = new GameObject("Cortina_Negro", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            fadeGo.transform.SetParent(rootRt, false);
            StretchFull(fadeGo.GetComponent<RectTransform>());
            fadeGo.GetComponent<Image>().color = Color.black;
            fadeGo.GetComponent<Image>().raycastTarget = false;
            var fadeGrp = fadeGo.GetComponent<CanvasGroup>();
            fadeGrp.alpha = 1f; fadeGrp.blocksRaycasts = false;

            // Load Art & Audio Assets (Act 2 uses the official Darius Vhal AAA Splash Art!)
            var lagoonSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_PirateLegends/Art/UI/T_Menu_TropicalLagoon.png");
            var mapSpr    = AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/MAP_Archipelago_Epic.png");
            var stormSpr  = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_PirateLegends/Art/Characters/Enemies/Bosses/Boss_DariusVhal_Normal/SPLASH_DariusVhal.png")
                         ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_PirateLegends/Art/UI/T_Menu_StormSea.png");
            var harborSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_PirateLegends/Art/UI/T_Menu_LanternHarbor.png");
            var elemBgs = new[]
            {
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_PirateLegends/Art/Characters/FirePirate/SPLASH_Hero_Fire.png")
                    ?? AssetDatabase.LoadAssetAtPath<Sprite>(TreeArtDir + "/BG_SkillTree_Fire.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_PirateLegends/Art/Characters/iceCharacter/SPLASH_Hero_Ice.png")
                    ?? AssetDatabase.LoadAssetAtPath<Sprite>(TreeArtDir + "/BG_SkillTree_Ice.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_PirateLegends/Art/Characters/greenCharacter/SPLASH_Hero_Wind.png")
                    ?? AssetDatabase.LoadAssetAtPath<Sprite>(TreeArtDir + "/BG_SkillTree_Wind.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_PirateLegends/Art/Characters/LightningPirate/SPLASH_Hero_Lightning.png")
                    ?? AssetDatabase.LoadAssetAtPath<Sprite>(TreeArtDir + "/BG_SkillTree_Lightning.png")
            };
            var elemCrests = new[]
            {
                AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/ICO_Fire_Crest.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/ICO_Ice_Crest.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/ICO_Wind_Crest.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/ICO_Lightning_Crest.png")
            };
            var music = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_PirateLegends/Audio/Music/musicaFondoMenuinicio.mp3");

            director.ConfigureReferences(
                cam, heroStage, embers,
                bgStageGrp, stageRt, bgA, bgB, grade, flash, fadeGrp,
                crestGrp, crestRt, crestImg, crestCap,
                titleGrp, titleRt, titleMain, titleSub,
                subGrp, subTxt, progLine, skipBtn,
                lagoonSpr, mapSpr, stormSpr, harborSpr,
                elemBgs, elemCrests, music);

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterBuildOrder();
            AssetDatabase.SaveAssets();
            Debug.Log("AAA_OPENING_CINEMATIC_READY: Built 6-Act AAA SCN_OpeningCinematic.unity with Live 3D Heroes!");
        }

        private static Transform Build3DHeroStage(out ParticleSystem embers)
        {
            var root = new GameObject("01_Escenario_3D_Heroes").transform;

            var stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/CoronaNegraIsland/Materials/MAT_CN_CursedStone.mat")
                        ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Materials/MAT_FF_BasaltMid.mat");
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");

            // Helper to create emissive HDR forged-gold / elemental rune materials cleanly in URP
            Material MakeGlowMat(string matName, Color baseCol, Color hdrEmit, float metal = 0.7f, float smooth = 0.75f)
            {
                string dir = "Assets/_PirateLegends/Art/UI/Map";
                string path = $"{dir}/{matName}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m) { m = new Material(urpLit); AssetDatabase.CreateAsset(m, path); }
                else m.shader = urpLit;
                m.SetColor("_BaseColor", baseCol);
                m.SetFloat("_Metallic", metal);
                m.SetFloat("_Smoothness", smooth);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", hdrEmit);
                EditorUtility.SetDirty(m);
                return m;
            }

            var goldRuneMat = MakeGlowMat("MAT_Cinema_GoldRune", new Color(0.85f, 0.65f, 0.22f), new Color(2.4f, 1.65f, 0.45f), 0.88f, 0.78f);
            var darkObsidianMat = MakeGlowMat("MAT_Cinema_Obsidian", new Color(0.06f, 0.07f, 0.10f), new Color(0.02f, 0.03f, 0.06f), 0.25f, 0.62f);

            // 1. GRAND STEPPED OBSIDIAN & GOLD ELEMENTAL ALTAR (Cylinder height=2 -> pos.y=-0.5, scale.y=0.5 => top EXACTLY at y = 0.0!)
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "Altar_Cubierta_3D";
            floor.transform.SetParent(root, false);
            floor.transform.position = new Vector3(0f, -0.50f, 0f);
            floor.transform.localScale = new Vector3(13.5f, 0.50f, 13.5f);
            if (stoneMat) floor.GetComponent<Renderer>().sharedMaterial = stoneMat;
            Object.DestroyImmediate(floor.GetComponent<Collider>());

            // Lower outer sanctuary terrace
            var lowerDeck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lowerDeck.name = "Altar_Base_Exterior";
            lowerDeck.transform.SetParent(root, false);
            lowerDeck.transform.position = new Vector3(0f, -0.82f, 0f);
            lowerDeck.transform.localScale = new Vector3(22f, 0.45f, 22f);
            lowerDeck.GetComponent<Renderer>().sharedMaterial = darkObsidianMat;
            Object.DestroyImmediate(lowerDeck.GetComponent<Collider>());

            // Glowing forged-gold concentric sanctuary rune ring cleanly ABOVE y = 0.0!
            var goldRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            goldRing.name = "Anillo_Runas_Dorado";
            goldRing.transform.SetParent(root, false);
            goldRing.transform.position = new Vector3(0f, 0.004f, 0f);
            goldRing.transform.localScale = new Vector3(6.8f, 0.004f, 6.8f);
            goldRing.GetComponent<Renderer>().sharedMaterial = goldRuneMat;
            Object.DestroyImmediate(goldRing.GetComponent<Collider>());

            var innerCap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            innerCap.name = "Altar_Centro_Obsidiana";
            innerCap.transform.SetParent(root, false);
            innerCap.transform.position = new Vector3(0f, 0.006f, 0f);
            innerCap.transform.localScale = new Vector3(6.55f, 0.004f, 6.55f);
            if (stoneMat) innerCap.GetComponent<Renderer>().sharedMaterial = stoneMat;
            Object.DestroyImmediate(innerCap.GetComponent<Collider>());

            // 2. REAL 3D PIRATE GALLEON "LA DESOBEDIENTE" LOOMING MAJESTICALLY IN THE MOONLIT MIST BEHIND THE 4 HEROES!
            var shipFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Stylized_Pirate_Ship/StylShip_3dModel/StylShip_Unity.fbx");
            if (shipFbx)
            {
                var ship = PrefabUtility.InstantiatePrefab(shipFbx, root) as GameObject;
                if (ship)
                {
                    ship.name = "Galeon_La_Desobediente_Fondo";
                    ship.transform.position = new Vector3(0.4f, 1.35f, -12.5f);
                    ship.transform.rotation = Quaternion.Euler(2f, 64f, -3f);
                    ship.transform.localScale = Vector3.one * 0.46f;
                    foreach (var col in ship.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);

                    // Apply verified URP ship materials so sails, masts & hull look crisp in HDR!
                    string sMatDir = "Assets/_PirateLegends/Art/Environment/Archipelago/Materials";
                    var mHull  = AssetDatabase.LoadAssetAtPath<Material>(sMatDir + "/StylShip_ShipHull_Mat_URP.mat");
                    var mDeck  = AssetDatabase.LoadAssetAtPath<Material>(sMatDir + "/StylShip_Decks_Mat_URP.mat");
                    var mMast  = AssetDatabase.LoadAssetAtPath<Material>(sMatDir + "/StylShip_Masts_Mat_URP.mat");
                    var mSail  = AssetDatabase.LoadAssetAtPath<Material>(sMatDir + "/StylShip_SailsRope_Mat_URP.mat");
                    var mElem  = AssetDatabase.LoadAssetAtPath<Material>(sMatDir + "/StylShip_Elements_Mat_URP.mat");
                    var mProps = AssetDatabase.LoadAssetAtPath<Material>(sMatDir + "/StylShip_Props_Mat_URP.mat");

                    foreach (var r in ship.GetComponentsInChildren<Renderer>(true))
                    {
                        var mats = r.sharedMaterials;
                        for (int m = 0; m < mats.Length; m++)
                        {
                            string mn = mats[m] ? mats[m].name.ToLowerInvariant() : r.name.ToLowerInvariant();
                            if (mn.Contains("sail") || mn.Contains("rope")) mats[m] = mSail ?? mats[m];
                            else if (mn.Contains("mast")) mats[m] = mMast ?? mats[m];
                            else if (mn.Contains("deck") || mn.Contains("floor")) mats[m] = mDeck ?? mats[m];
                            else if (mn.Contains("elem")) mats[m] = mElem ?? mats[m];
                            else if (mn.Contains("prop")) mats[m] = mProps ?? mats[m];
                            else mats[m] = mHull ?? mats[m];
                        }
                        r.sharedMaterials = mats;
                    }

                    // Warm golden lantern spotlight illuminating La Desobediente's billowing sails!
                    var shipLightGo = new GameObject("Luz_Galeon_Velas");
                    shipLightGo.transform.SetParent(root, false);
                    shipLightGo.transform.position = new Vector3(-2.5f, 5.2f, -7.2f);
                    var shipLight = shipLightGo.AddComponent<Light>();
                    shipLight.type = LightType.Point;
                    shipLight.color = new Color(1.00f, 0.78f, 0.44f);
                    shipLight.range = 24f;
                    shipLight.intensity = 42f;
                    shipLight.shadows = LightShadows.None;
                }
            }

            // 3. EPIC DRAMATIC LIGHTING (Front Moonlight Key + Warm Fill + Altar Uplight)
            var keyGo = new GameObject("Luz_Luna_Clave");
            keyGo.transform.SetParent(root, false);
            keyGo.transform.rotation = Quaternion.Euler(28f, 162f, 0f);
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1.00f, 0.94f, 0.86f);
            key.intensity = 1.75f;
            key.shadows = LightShadows.Soft;

            var fillGo = new GameObject("Luz_Relleno_Frontal");
            fillGo.transform.SetParent(root, false);
            fillGo.transform.position = new Vector3(0f, 2.2f, 3.8f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(1.00f, 0.86f, 0.70f);
            fill.range = 12f;
            fill.intensity = 6.5f;
            fill.shadows = LightShadows.None;

            // Ensure MAT_FirePirate has balanced metallic/smoothness so it never turns grey
            var fireMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Art/Characters/FirePirate/Materials/MAT_FirePirate.mat");
            if (fireMat)
            {
                fireMat.SetFloat("_Metallic", 0f);
                fireMat.SetFloat("_Smoothness", 0.42f);
                EditorUtility.SetDirty(fireMat);
            }

            var sparkMat = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_FireFlipbook")
                        ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Resources/VFXPro/MAT_VFX_Pro_FireFlipbook.mat");
            var smokeMat = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_SmokeFlipbook")
                        ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/_PirateLegends/Resources/VFXPro/MAT_VFX_Pro_SmokeFlipbook.mat");

            // 4. ALL 4 ELEMENTAL PIRATES AT EXACT SAME FLOOR HEIGHT (y = 0, runtime foot-snapped in Start!)
            (string path, Vector3 pos, float yaw, Color rimCol, string elemTag)[] heroes =
            {
                ("Assets/_PirateLegends/Prefabs/Characters/PF_Player_Fire.prefab",       new Vector3(-0.85f, 0f,  0.30f),  10f, new Color(1.00f, 0.44f, 0.10f), "Fuego"),
                ("Assets/_PirateLegends/Frostbound/Prefabs/PF_Player_Frostbound.prefab", new Vector3( 0.85f, 0f,  0.30f), -10f, new Color(0.28f, 0.86f, 1.00f), "Hielo"),
                ("Assets/_PirateLegends/Prefabs/Characters/PF_Player_Wind.prefab",       new Vector3(-2.15f, 0f, -0.55f),  18f, new Color(0.22f, 0.94f, 0.54f), "Viento"),
                ("Assets/_PirateLegends/Prefabs/Characters/PF_Player_Lightning.prefab",  new Vector3( 2.15f, 0f, -0.55f), -18f, new Color(0.46f, 0.64f, 1.00f), "Rayo"),
            };

            for (int i = 0; i < heroes.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(heroes[i].path);
                if (prefab)
                {
                    var inst = PrefabUtility.InstantiatePrefab(prefab, root) as GameObject;
                    if (inst)
                    {
                        inst.transform.position = heroes[i].pos;
                        inst.transform.rotation = Quaternion.Euler(0f, heroes[i].yaw, 0f);
                        foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
                        foreach (var col in inst.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                        foreach (var cl in inst.GetComponentsInChildren<Cloth>(true)) cl.enabled = false;
                        var anim = inst.GetComponentInChildren<Animator>(true);
                        if (anim) { anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
                    }
                }

                // Glowing HDR Elemental Sigil Ring directly under each pirate's boots!
                var sigil = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                sigil.name = $"Sigilo_Elemental_{heroes[i].elemTag}";
                sigil.transform.SetParent(root, false);
                sigil.transform.position = new Vector3(heroes[i].pos.x, 0.022f, heroes[i].pos.z);
                sigil.transform.localScale = new Vector3(1.26f, 0.006f, 1.26f);
                sigil.GetComponent<Renderer>().sharedMaterial = MakeGlowMat($"MAT_Cinema_Sigil_{heroes[i].elemTag}", heroes[i].rimCol, heroes[i].rimCol * 3.4f, 0.3f, 0.85f);
                Object.DestroyImmediate(sigil.GetComponent<Collider>());

                var sigilCore = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                sigilCore.name = $"Sigilo_Centro_{heroes[i].elemTag}";
                sigilCore.transform.SetParent(root, false);
                sigilCore.transform.position = new Vector3(heroes[i].pos.x, 0.025f, heroes[i].pos.z);
                sigilCore.transform.localScale = new Vector3(1.06f, 0.006f, 1.06f);
                if (stoneMat) sigilCore.GetComponent<Renderer>().sharedMaterial = stoneMat;
                Object.DestroyImmediate(sigilCore.GetComponent<Collider>());

                // Dramatic HDR Colored Elemental Rim Light behind each pirate!
                var rimGo = new GameObject($"Luz_Contraluz_{heroes[i].elemTag}");
                rimGo.transform.SetParent(root, false);
                rimGo.transform.position = heroes[i].pos + new Vector3(0f, 2.1f, -1.45f);
                var rim = rimGo.AddComponent<Light>();
                rim.type = LightType.Point;
                rim.color = heroes[i].rimCol;
                rim.range = 8.0f;
                rim.intensity = 15f;
                rim.shadows = LightShadows.None;

                // Rising Elemental Aura Sparks around each hero!
                var auraGo = new GameObject($"Aura_Elemental_{heroes[i].elemTag}");
                auraGo.transform.SetParent(root, false);
                auraGo.transform.position = heroes[i].pos + new Vector3(0f, 0.12f, -0.1f);
                var auraPs = auraGo.AddComponent<ParticleSystem>();
                var am = auraPs.main;
                am.loop = true;
                am.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3.0f);
                am.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.15f);
                am.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
                am.startColor = new ParticleSystem.MinMaxGradient(heroes[i].rimCol, Color.Lerp(heroes[i].rimCol, Color.white, 0.55f));
                am.maxParticles = 60;
                am.gravityModifier = -0.14f;
                var aEm = auraPs.emission;
                aEm.rateOverTime = 16f;
                var aSh = auraPs.shape;
                aSh.shapeType = ParticleSystemShapeType.Circle;
                aSh.radius = 0.58f;
                aSh.rotation = new Vector3(-90f, 0f, 0f);
                var aTex = auraPs.textureSheetAnimation;
                aTex.enabled = true; aTex.numTilesX = 4; aTex.numTilesY = 4;
                var aRend = auraGo.GetComponent<ParticleSystemRenderer>();
                if (sparkMat) aRend.sharedMaterial = sparkMat;
            }

            // 5. Low-lying Swirling Altar Mist around their boots!
            var mistGo = new GameObject("Particulas_Niebla_Altar");
            mistGo.transform.SetParent(root, false);
            mistGo.transform.position = new Vector3(0f, 0.22f, -0.2f);
            var mistPs = mistGo.AddComponent<ParticleSystem>();
            var mm = mistPs.main;
            mm.loop = true;
            mm.startLifetime = new ParticleSystem.MinMaxCurve(5.5f, 8.5f);
            mm.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            mm.startSize = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
            mm.startColor = new Color(0.18f, 0.28f, 0.42f, 0.16f);
            mm.maxParticles = 45;
            var mEm = mistPs.emission;
            mEm.rateOverTime = 6f;
            var mSh = mistPs.shape;
            mSh.shapeType = ParticleSystemShapeType.Box;
            mSh.scale = new Vector3(8.5f, 0.3f, 5.5f);
            var mTex = mistPs.textureSheetAnimation;
            mTex.enabled = true; mTex.numTilesX = 4; mTex.numTilesY = 4;
            var mRend = mistGo.GetComponent<ParticleSystemRenderer>();
            if (smokeMat) mRend.sharedMaterial = smokeMat;

            // 6. Live 3D Floating Golden Embers / Stardust Particle System!
            var psGo = new GameObject("Particulas_Brasas_3D");
            psGo.transform.SetParent(root, false);
            psGo.transform.position = new Vector3(0f, 0.4f, 1.0f);
            embers = psGo.AddComponent<ParticleSystem>();
            var main = embers.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.11f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.72f, 0.28f, 0.95f), new Color(0.55f, 0.88f, 1f, 0.95f));
            main.maxParticles = 280;
            main.gravityModifier = -0.06f;

            var em = embers.emission;
            em.rateOverTime = 44f;

            var shape = embers.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(8.5f, 1.4f, 5.0f);

            var eTex = embers.textureSheetAnimation;
            eTex.enabled = true; eTex.numTilesX = 4; eTex.numTilesY = 4;

            var psRend = psGo.GetComponent<ParticleSystemRenderer>();
            if (sparkMat) psRend.sharedMaterial = sparkMat;

            return root;
        }

        private static void EnsureArtSprites()
        {
            string[] menuBgs =
            {
                "Assets/_PirateLegends/Art/UI/T_Menu_TropicalLagoon.png",
                "Assets/_PirateLegends/Art/UI/T_Menu_StormSea.png",
                "Assets/_PirateLegends/Art/UI/T_Menu_LanternHarbor.png"
            };
            foreach (var p in menuBgs)
            {
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp && imp.textureType != TextureImporterType.Sprite)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.SaveAndReimport();
                }
            }
        }

        private static void RegisterBuildOrder()
        {
            var existing = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var ordered = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(ArchScenePath, true)
            };
            foreach (var s in existing)
            {
                if (s.path == ScenePath || s.path == MenuScenePath || s.path == ArchScenePath) continue;
                ordered.Add(s);
            }
            EditorBuildSettings.scenes = ordered.ToArray();
        }

        private static Image CreateImage(string name, RectTransform parent, Sprite spr, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = spr; img.color = col;
            return img;
        }

        private static Text CreateText(string name, RectTransform parent, Font font, string text, int size, FontStyle style, Color col, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.fontStyle = style; t.color = col; t.alignment = align;
            t.raycastTarget = false;
            var sh = go.GetComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.92f);
            sh.effectDistance = new Vector2(1.6f, -1.6f);
            return t;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static void SetAnchorPos(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }
    }
}
