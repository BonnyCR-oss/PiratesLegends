using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using PirateLegends.Player;
using PirateLegends.UI;

namespace PirateLegends.EditorTools
{
    /// <summary>
    /// Builds the Hand-Forged AAA Elemental Player HUD (PF_PiratePlayerHUD.prefab) using our
    /// bespoke painted antique brass/mahogany pirate frames + 16 painted elemental icons,
    /// and installs it as "02 - HUD del jugador" inside SCN_InterfaceTest.unity!
    /// </summary>
    public static class ElementalPlayerHudSetup
    {
        private const string ArtDir     = "Assets/_PirateLegends/Art/UI/ElementalHUD";
        private const string PrefabDir  = "Assets/_PirateLegends/Prefabs/UI";
        private const string PrefabPath = PrefabDir + "/PF_PiratePlayerHUD.prefab";
        private const string ScenePath  = "Assets/_PirateLegends/Scenes/Tests/SCN_InterfaceTest.unity";

        [MenuItem("Tools/Pirate Legends/Construir HUD Elemental del Jugador (SCN_InterfaceTest)")]
        public static void BuildAndInstallElementalHud()
        {
            Directory.CreateDirectory(ArtDir);
            Directory.CreateDirectory(PrefabDir);

            GenerateHelperSprites();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            EnsureSpriteImportSettings();

            // Create/update URP Elemental Sheen UI material
            var sheenShader = Shader.Find("PirateLegends/UI/ElementalSheen");
            string matPath = ArtDir + "/MAT_HUD_ElementalSheen.mat";
            var sheenMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!sheenMat && sheenShader)
            {
                sheenMat = new Material(sheenShader);
                AssetDatabase.CreateAsset(sheenMat, matPath);
            }
            if (sheenMat && sheenShader)
            {
                sheenMat.shader = sheenShader;
                sheenMat.SetColor("_SheenColor", new Color(1f, 0.94f, 0.76f, 1f));
                sheenMat.SetFloat("_SheenSpeed", 0.38f);
                sheenMat.SetFloat("_SheenWidth", 0.14f);
                sheenMat.SetFloat("_SheenStrength", 0.40f);
                sheenMat.SetFloat("_PulseSpeed", 2.0f);
                sheenMat.SetFloat("_PulseStrength", 0.06f);
                EditorUtility.SetDirty(sheenMat);
            }

            // Open SCN_InterfaceTest.unity and replace "02 - HUD del jugador"
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var mainMenu = Object.FindAnyObjectByType<PirateMainMenu>(FindObjectsInactive.Include);
            var canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
            if (!canvas)
            {
                Debug.LogError("[ElementalHudSetup] No Canvas found in SCN_InterfaceTest.unity!");
                return;
            }

            var oldHud = canvas.transform.Find("02 - HUD del jugador");
            if (oldHud) Object.DestroyImmediate(oldHud.gameObject);

            var hudRoot = BuildHudHierarchy(canvas.transform, sheenMat, mainMenu);

            if (mainMenu)
            {
                var so = new SerializedObject(mainMenu);
                var hudProp = so.FindProperty("hud");
                if (hudProp != null) hudProp.objectReferenceValue = hudRoot;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(mainMenu);
            }

            hudRoot.SetActive(true);
            PrefabUtility.SaveAsPrefabAsset(hudRoot, PrefabPath);
            hudRoot.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("ELEMENTAL_HUD_FORGED_READY: Installed AAA Ornate PF_PiratePlayerHUD into SCN_InterfaceTest.unity!");
        }

        [MenuItem("Tools/Pirate Legends/Instalar HUD Elemental en Archipiélago (SCN_Archipelago_Prototype)")]
        public static void InstallHudInArchipelagoScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab)
            {
                BuildAndInstallElementalHud();
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            }

            const string archPath = "Assets/_PirateLegends/Scenes/Ocean/SCN_Archipelago_Prototype.unity";
            var scene = EditorSceneManager.OpenScene(archPath, OpenSceneMode.Single);

            // Remove previous Canvas_PiratePlayerHUD if re-installing
            var existing = GameObject.Find("Canvas_PiratePlayerHUD");
            if (existing) Object.DestroyImmediate(existing);

            var canvasGo = new GameObject("Canvas_PiratePlayerHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var inst = PrefabUtility.InstantiatePrefab(prefab, canvasGo.transform) as GameObject;
            if (inst)
            {
                inst.name = "PF_PiratePlayerHUD";
                inst.SetActive(true);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, archPath);
            AssetDatabase.SaveAssets();
            Debug.Log("ARCHIPELAGO_HUD_INSTALLED: PF_PiratePlayerHUD installed cleanly into SCN_Archipelago_Prototype.unity!");
        }

        private static GameObject BuildHudHierarchy(Transform parent, Material sheenMat, PirateMainMenu mainMenu)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Load our 4 bespoke hand-forged AAA pirate UI frames!
            var frameHealth = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/FRAME_HealthBar_Ornate.png");
            var frameSlot   = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/FRAME_AbilitySlot_Ornate.png");
            var frameBanner = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/FRAME_ObjectiveBanner_Ornate.png");
            var frameDock   = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/FRAME_AbilityDock_Ornate.png");

            var roundedSpr = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/SPR_HUD_RoundedPanel.png");
            var ringSpr    = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/SPR_HUD_CircleRing.png");
            var glowSpr    = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/SPR_HUD_SoftGlow.png");
            var vigSpr     = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/SPR_HUD_Vignette.png");

            var rootGo = new GameObject("02 - HUD del jugador", typeof(RectTransform), typeof(CanvasGroup), typeof(PiratePanelEntrance));
            rootGo.transform.SetParent(parent, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            StretchFull(rootRt);
            var hud = rootGo.AddComponent<PiratePlayerHUD>();

            // 1. Full-screen subtle damage edge vignette
            var vigImg = CreateImage("Vignette_Dano", rootRt, vigSpr, new Color(0.82f, 0.08f, 0.06f, 0f));
            StretchFull(vigImg.rectTransform);
            vigImg.raycastTarget = false;

            // =========================================================================
            // 2. TOP-LEFT: Hand-Forged Mahogany & Compass-Finial Objective Plaque
            // =========================================================================
            var objPanel = CreateImage("Panel_Objetivo_Isla", rootRt, frameBanner, Color.white);
            objPanel.material = sheenMat;
            SetAnchorPos(objPanel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -18f), new Vector2(452f, 128f));

            var objLine = CreateImage("Linea_Elemento_Objetivo", objPanel.rectTransform, glowSpr, new Color(1f, 0.50f, 0.15f, 0.85f));
            SetAnchorPos(objLine.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(260f, 4f));

            var objTitle = CreateText("Txt_Isla_Titulo", objPanel.rectTransform, font, "ISLA FORJAFUEGO · OCUPADA", 14, FontStyle.Bold, new Color(0.99f, 0.92f, 0.74f), TextAnchor.MiddleCenter);
            SetAnchorPos(objTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(276f, 24f));

            var objDetail = CreateText("Txt_Objetivo_Detalle", objPanel.rectTransform, font, "Piratas restantes: 8 / 12  ·  Jefe pendiente", 12, FontStyle.Normal, new Color(0.86f, 0.88f, 0.92f), TextAnchor.MiddleCenter);
            SetAnchorPos(objDetail.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(276f, 22f));

            var resTxt = CreateText("Txt_Recursos", objPanel.rectTransform, font, "ORO 420  ·  MAT 18  ·  CHISPAS 5", 11, FontStyle.Bold, new Color(0.96f, 0.80f, 0.40f), TextAnchor.MiddleCenter);
            SetAnchorPos(resTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 27f), new Vector2(276f, 20f));

            // =========================================================================
            // 3. BOTTOM-LEFT: Sculpted Antique Gold Compass-Medallion + Spearhead Health Bar
            //    (FRAME_HealthBar_Ornate.png aspect = 3.45 -> 490 x 142)
            // =========================================================================
            var hpContainer = new GameObject("Panel_Vida_Capitan", typeof(RectTransform));
            hpContainer.transform.SetParent(rootRt, false);
            var hpRt = hpContainer.GetComponent<RectTransform>();
            SetAnchorPos(hpRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(26f, 24f), new Vector2(490f, 142f));

            // Captain title & element subtitle cleanly floating above the forged iron bar
            var capTitle = CreateText("Txt_Capitan_Titulo", hpRt, font, "PIRATA DE FUEGO", 18, FontStyle.Bold, new Color(0.99f, 0.95f, 0.84f), TextAnchor.MiddleLeft);
            SetAnchorPos(capTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(146f, -10f), new Vector2(320f, 24f));

            var elemSub = CreateText("Txt_Elemento_Subtitulo", hpRt, font, "DOMINIO VOLCÁNICO  ·  LA DESOBEDIENTE", 10, FontStyle.Bold, new Color(1f, 0.68f, 0.35f), TextAnchor.MiddleLeft);
            SetAnchorPos(elemSub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(146f, -31f), new Vector2(320f, 16f));

            // Elemental soft halo behind the left medallion socket (center x=71, y=71)
            var crestGlow = CreateImage("Medallon_Halo_Elemental", hpRt, glowSpr, new Color(1f, 0.48f, 0.14f, 0.90f));
            SetAnchorPos(crestGlow.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(71f, 0f), new Vector2(158f, 158f));

            // Dark backing disc + Painted Elemental Crest sitting INSIDE the medallion hole
            var crestBack = CreateImage("Medallon_Fondo", hpRt, ringSpr, new Color(0.03f, 0.04f, 0.06f, 0.98f));
            SetAnchorPos(crestBack.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(71f, 0f), new Vector2(96f, 96f));
            var crestImg = CreateImage("Medallon_Emblema", hpRt, null, Color.white);
            SetAnchorPos(crestImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(71f, 0f), new Vector2(94f, 94f));

            // Health bar dark recessed channel + Delayed Trail + Liquid Fill sitting INSIDE the forged bar channel!
            var hpTrack = CreateImage("Barra_Vida_Pista", hpRt, null, new Color(0.04f, 0.03f, 0.04f, 0.96f));
            SetAnchorPos(hpTrack.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(126f, 0f), new Vector2(304f, 40f));

            var hpTrail = CreateImage("Barra_Vida_Estela", hpTrack.rectTransform, null, new Color(1f, 0.88f, 0.54f, 0.92f));
            StretchFull(hpTrail.rectTransform, 2f);
            hpTrail.type = Image.Type.Filled; hpTrail.fillMethod = Image.FillMethod.Horizontal; hpTrail.fillAmount = 1f;

            var hpFill = CreateImage("Barra_Vida_Relleno", hpTrack.rectTransform, null, new Color(0.92f, 0.22f, 0.14f, 1f));
            StretchFull(hpFill.rectTransform, 2f);
            hpFill.type = Image.Type.Filled; hpFill.fillMethod = Image.FillMethod.Horizontal; hpFill.fillAmount = 1f;
            hpFill.material = sheenMat;

            // FORGED GOLD HEALTH BAR FRAME OVERLAY (physically frames both medallion & health bar!)
            var hpFrame = CreateImage("Marco_Forjado_Vida", hpRt, frameHealth, Color.white);
            StretchFull(hpFrame.rectTransform);
            hpFrame.material = sheenMat;
            hpFrame.raycastTarget = false;

            // Crisp HP Value centered inside the forged bar channel
            var hpTxt = CreateText("Txt_Vida_Valor", hpRt, font, "180 / 180 PV", 13, FontStyle.Bold, new Color(0.99f, 0.96f, 0.90f), TextAnchor.MiddleCenter);
            SetAnchorPos(hpTxt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(138f, 0f), new Vector2(276f, 26f));

            // Block badge tucked below bar
            var blockBadge = CreateImage("Insignia_Bloqueo", hpRt, roundedSpr, new Color(0.35f, 0.88f, 1f, 0.92f));
            SetAnchorPos(blockBadge.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(146f, 12f), new Vector2(96f, 18f));
            var blkTxt = CreateText("Txt_Bloqueo", blockBadge.rectTransform, font, "BLOQUEANDO", 9, FontStyle.Bold, new Color(0.04f, 0.06f, 0.10f), TextAnchor.MiddleCenter);
            StretchFull(blkTxt.rectTransform);
            blockBadge.enabled = false;

            // =========================================================================
            // 4. BOTTOM-RIGHT (SEPARATED): Sculpted Pirate Ship-Prow Action Dock + 3 Forged Skill Relics
            //    (FRAME_AbilityDock_Ornate.png aspect = 3.57 -> 620 x 174)
            // =========================================================================
            var dockRoot = CreateImage("Dock_Habilidades_Elementales", rootRt, frameDock, Color.white);
            dockRoot.material = sheenMat;
            SetAnchorPos(dockRoot.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-26f, 20f), new Vector2(620f, 174f));

            var dockLine = CreateImage("Linea_Brillo_Dock", dockRoot.rectTransform, glowSpr, new Color(1f, 0.50f, 0.15f, 0.85f));
            SetAnchorPos(dockLine.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(460f, 8f));

            var abIcons = new Image[3];
            var abGlows = new Image[3];
            var abVeils = new Image[3];
            var abNames = new Text[3];
            var abCds   = new Text[3];
            var abRects = new RectTransform[3];
            string[] keyLabels = { "1", "2", "3" };

            for (int i = 0; i < 3; i++)
            {
                float xPos = -190f + i * 130f;
                var slotGo = new GameObject($"Slot_Habilidad_{i + 1}", typeof(RectTransform));
                slotGo.transform.SetParent(dockRoot.rectTransform, false);
                var slotRt = slotGo.GetComponent<RectTransform>();
                SetAnchorPos(slotRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(xPos, 6f), new Vector2(116f, 116f));
                abRects[i] = slotRt;

                // Soft glowing elemental back-aura pulsing behind the forged metal slot!
                var slotGlow = CreateImage("Aura_Elemental", slotRt, glowSpr, new Color(1f, 0.50f, 0.15f, 0.85f));
                SetAnchorPos(slotGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(138f, 138f));
                abGlows[i] = slotGlow;

                // Dark inner recess + Painted Ability Icon sitting cleanly INSIDE the forged square window
                var icon = CreateImage("Icono", slotRt, null, Color.white);
                SetAnchorPos(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(84f, 84f));
                abIcons[i] = icon;

                var veil = CreateImage("Cooldown_Velo", icon.rectTransform, null, new Color(0.02f, 0.03f, 0.06f, 0.82f));
                StretchFull(veil.rectTransform);
                veil.type = Image.Type.Filled; veil.fillMethod = Image.FillMethod.Vertical; veil.fillOrigin = 0; veil.fillAmount = 0f;
                abVeils[i] = veil;

                var cdTxt = CreateText("Txt_CD", icon.rectTransform, font, "", 24, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                StretchFull(cdTxt.rectTransform);
                cdTxt.enabled = false;
                abCds[i] = cdTxt;

                // HAND-FORGED ANTIQUE BRASS RELIC FRAME OVERLAY!
                var forgedSlot = CreateImage("Marco_Forjado_Slot", slotRt, frameSlot, Color.white);
                StretchFull(forgedSlot.rectTransform);
                forgedSlot.material = sheenMat;
                forgedSlot.raycastTarget = false;

                // Keybind digit nestled cleanly inside the circular brass socket at bottom-center!
                var keyTxt = CreateText("Txt_Tecla", slotRt, font, keyLabels[i], 13, FontStyle.Bold, new Color(1f, 0.90f, 0.56f), TextAnchor.MiddleCenter);
                SetAnchorPos(keyTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 11f), new Vector2(24f, 24f));

                // Ability name neatly below the forged frame inside the console tray
                var nameTxt = CreateText("Txt_Nombre", slotRt, font, "Habilidad", 10, FontStyle.Bold, new Color(0.95f, 0.90f, 0.78f), TextAnchor.MiddleCenter);
                SetAnchorPos(nameTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(118f, 18f));
                abNames[i] = nameTxt;
            }

            // Weapon Slot on the right side of the Action Dock framed with the same forged relic slot!
            var wepGo = new GameObject("Panel_Arma_Activa", typeof(RectTransform));
            wepGo.transform.SetParent(dockRoot.rectTransform, false);
            var wepRt = wepGo.GetComponent<RectTransform>();
            SetAnchorPos(wepRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(198f, 6f), new Vector2(110f, 110f));

            var wepBg = CreateImage("Fondo_Arma", wepRt, null, new Color(0.05f, 0.06f, 0.09f, 0.94f));
            SetAnchorPos(wepBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(82f, 82f));
            var wepLine = CreateImage("Linea_Arma", wepRt, glowSpr, new Color(1f, 0.50f, 0.15f, 0.85f));
            SetAnchorPos(wepLine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(96f, 96f));
            var wepFrame = CreateImage("Marco_Forjado_Arma", wepRt, frameSlot, Color.white);
            StretchFull(wepFrame.rectTransform);
            wepFrame.material = sheenMat;
            wepFrame.raycastTarget = false;

            var wepHeader = CreateText("Txt_Arma_Header", wepRt, font, "ARMA", 9, FontStyle.Bold, new Color(0.78f, 0.72f, 0.58f), TextAnchor.MiddleCenter);
            SetAnchorPos(wepHeader.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(80f, 14f));
            var wepTxt = CreateText("Txt_Arma_Modo", wepRt, font, "ESPADA", 13, FontStyle.Bold, new Color(0.99f, 0.93f, 0.76f), TextAnchor.MiddleCenter);
            SetAnchorPos(wepTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(84f, 26f));
            var wepKey = CreateText("Txt_Arma_Key", wepRt, font, "Q", 13, FontStyle.Bold, new Color(1f, 0.90f, 0.56f), TextAnchor.MiddleCenter);
            SetAnchorPos(wepKey.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 11f), new Vector2(24f, 24f));
            var wepSub = CreateText("Txt_Arma_Sub", wepRt, font, "Cambiar Arma", 10, FontStyle.Bold, new Color(0.84f, 0.80f, 0.70f), TextAnchor.MiddleCenter);
            SetAnchorPos(wepSub.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(108f, 18f));

            // =========================================================================
            // 5. ABILITY 3 CHARGE BAR (floats cleanly above the Bottom-Right Action Dock)
            // =========================================================================
            var chgGo = CreateImage("Barra_Carga_Habilidad3", rootRt, frameBanner, Color.white);
            SetAnchorPos(chgGo.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(-336f, 198f), new Vector2(360f, 54f));
            var chgGroup = chgGo.gameObject.AddComponent<CanvasGroup>();
            chgGroup.alpha = 0f;
            var chgTrack = CreateImage("Pista_Carga", chgGo.rectTransform, null, new Color(0.03f, 0.03f, 0.05f, 0.96f));
            SetAnchorPos(chgTrack.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(210f, 9f));
            var chgFill = CreateImage("Relleno_Carga", chgTrack.rectTransform, null, new Color(1f, 0.65f, 0.20f, 1f));
            StretchFull(chgFill.rectTransform);
            chgFill.type = Image.Type.Filled; chgFill.fillMethod = Image.FillMethod.Horizontal; chgFill.fillAmount = 0f;
            chgFill.material = sheenMat;
            var chgLabel = CreateText("Txt_Carga", chgGo.rectTransform, font, "CARGANDO PODER MÁXIMO", 10, FontStyle.Bold, new Color(0.99f, 0.94f, 0.82f), TextAnchor.MiddleCenter);
            SetAnchorPos(chgLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(230f, 18f));

            // =========================================================================
            // 6. CENTER: Dynamic Elemental Reticle + Contextual [E] Prompt
            // =========================================================================
            var retGo = new GameObject("Reticula_Apuntado", typeof(RectTransform), typeof(CanvasGroup));
            retGo.transform.SetParent(rootRt, false);
            var retRt = retGo.GetComponent<RectTransform>();
            SetAnchorPos(retRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f));
            var retGroup = retGo.GetComponent<CanvasGroup>();
            retGroup.alpha = 0f; retGroup.blocksRaycasts = false;
            var retRing = CreateImage("Aro_Reticula", retRt, ringSpr, new Color(1f, 0.72f, 0.30f, 0.92f));
            StretchFull(retRing.rectTransform);
            var retDot = CreateImage("Punto_Reticula", retRt, ringSpr, Color.white);
            SetAnchorPos(retDot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5f, 5f));

            var prmPanel = CreateImage("Prompt_Interaccion", rootRt, frameBanner, Color.white);
            SetAnchorPos(prmPanel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(280f, 58f));
            var prmGroup = prmPanel.gameObject.AddComponent<CanvasGroup>();
            prmGroup.alpha = 0f; prmGroup.blocksRaycasts = false;
            var prmTxt = CreateText("Txt_Prompt", prmPanel.rectTransform, font, "[E] Interactuar", 12, FontStyle.Bold, new Color(0.99f, 0.93f, 0.78f), TextAnchor.MiddleCenter);
            StretchFull(prmTxt.rectTransform);

            // =========================================================================
            // 7. TOP-RIGHT: Ornate Dark-Wood & Brass Showcase Controls (SCN_InterfaceTest only)
            // =========================================================================
            var showcaseRoot = CreateImage("Barra_Prueba_Elementos", rootRt, frameBanner, Color.white);
            SetAnchorPos(showcaseRoot.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -18f), new Vector2(580f, 128f));

            var scTitle = CreateText("Txt_Showcase", showcaseRoot.rectTransform, font, "LABORATORIO DE HUD ELEMENTAL", 11, FontStyle.Bold, new Color(0.96f, 0.82f, 0.48f), TextAnchor.MiddleLeft);
            SetAnchorPos(scTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(98f, -20f), new Vector2(260f, 18f));

            var backBtn = CreateOrnateButton("Btn_Volver_Menu", showcaseRoot.rectTransform, roundedSpr, font, "MENÚ",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-96f, -18f), new Vector2(72f, 22f), new Color(0.24f, 0.12f, 0.09f, 0.95f));
            if (mainMenu) UnityEventTools.AddPersistentListener(backBtn.onClick, mainMenu.ShowMenu);

            string[] elemBtnNames = { "FUEGO", "HIELO", "VIENTO", "RAYO" };
            Color[] elemBtnColors =
            {
                new Color(0.42f, 0.16f, 0.07f, 0.96f),
                new Color(0.08f, 0.26f, 0.38f, 0.96f),
                new Color(0.08f, 0.30f, 0.19f, 0.96f),
                new Color(0.14f, 0.18f, 0.44f, 0.96f)
            };
            var elemBtns = new Button[4];
            var elemHighs = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var b = CreateOrnateButton($"Btn_Elem_{elemBtnNames[i]}", showcaseRoot.rectTransform, roundedSpr, font, elemBtnNames[i],
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(96f + i * 62f, 54f), new Vector2(58f, 26f), elemBtnColors[i]);
                var hi = b.gameObject.GetComponentInChildren<Outline>() ? null : b.gameObject.AddComponent<Outline>();
                var hiImg = CreateImage("Seleccionado", b.GetComponent<RectTransform>(), null, new Color(1f, 0.86f, 0.45f, 1f));
                SetAnchorPos(hiImg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 1f), new Vector2(46f, 3f));
                hiImg.enabled = (i == 0);
                UnityEventTools.AddIntPersistentListener(b.onClick, hud.SelectElementIndex, i);
                elemBtns[i] = b;
                elemHighs[i] = hiImg;
            }

            // Action test buttons on second row inside the mahogany plaque
            var dmgBtn = CreateOrnateButton("Btn_Sim_Dano", showcaseRoot.rectTransform, roundedSpr, font, "PROBAR DAÑO",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(96f, 22f), new Vector2(118f, 26f), new Color(0.32f, 0.10f, 0.10f, 0.95f));
            UnityEventTools.AddPersistentListener(dmgBtn.onClick, hud.SimulateDamageHit);

            var cdBtn = CreateOrnateButton("Btn_Sim_CD", showcaseRoot.rectTransform, roundedSpr, font, "COOLDOWN",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(220f, 22f), new Vector2(102f, 26f), new Color(0.14f, 0.17f, 0.24f, 0.95f));
            UnityEventTools.AddPersistentListener(cdBtn.onClick, hud.SimulateAllCooldowns);

            var chgBtn = CreateOrnateButton("Btn_Sim_Carga3", showcaseRoot.rectTransform, roundedSpr, font, "CARGAR [3]",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(328f, 22f), new Vector2(104f, 26f), new Color(0.34f, 0.24f, 0.09f, 0.95f));
            UnityEventTools.AddPersistentListener(chgBtn.onClick, hud.SimulateChargeAbility3);

            // =========================================================================
            // 8. Wire the 4 Elemental Themes
            // =========================================================================
            var themes = new[]
            {
                BuildTheme(PirateElement.Fire, "PIRATA DE FUEGO", "DOMINIO VOLCÁNICO  ·  LA DESOBEDIENTE",
                    new Color(1.00f, 0.46f, 0.12f), new Color(1.00f, 0.78f, 0.28f), new Color(0.92f, 0.22f, 0.10f),
                    "Fire", new[] { "Erupción", "Lluvia Ígnea", "Nova Solar" }, new[] { 5f, 8f, 12f }),

                BuildTheme(PirateElement.Ice, "PIRATA DE HIELO", "DOMINIO GLACIAL  ·  LA DESOBEDIENTE",
                    new Color(0.28f, 0.84f, 1.00f), new Color(0.75f, 0.95f, 1.00f), new Color(0.14f, 0.62f, 0.90f),
                    "Ice", new[] { "Impacto Glacial", "Lanzas Escarcha", "Arco Glacial" }, new[] { 5f, 7f, 11f }),

                BuildTheme(PirateElement.Wind, "PIRATA DE VIENTO", "DOMINIO TEMPESTAD  ·  LA DESOBEDIENTE",
                    new Color(0.22f, 0.94f, 0.56f), new Color(0.70f, 1.00f, 0.84f), new Color(0.12f, 0.72f, 0.42f),
                    "Wind", new[] { "Ciclón", "Ráfaga Cortante", "Tifón Esmeralda" }, new[] { 4f, 7f, 12f }),

                BuildTheme(PirateElement.Lightning, "PIRATA DE RAYO", "DOMINIO TORMENTA  ·  LA DESOBEDIENTE",
                    new Color(0.42f, 0.64f, 1.00f), new Color(0.78f, 0.88f, 1.00f), new Color(0.26f, 0.44f, 0.96f),
                    "Lightning", new[] { "Destello Voltaico", "Tormenta Orbes", "Lanza Relámpago" }, new[] { 4f, 8f, 12f }),
            };

            // Pass null for healthPanelFrame so PiratePlayerHUD doesn't tint our authentic antique gold forged frame!
            hud.ConfigureReferences(
                themes,
                crestImg, crestGlow, null, hpFill, hpTrail,
                capTitle, elemSub, hpTxt, blockBadge,
                dockLine, abIcons, abGlows, abVeils, abNames, abCds, abRects,
                chgGroup, chgFill, chgLabel,
                wepTxt, wepLine, objTitle, objDetail, resTxt, objLine,
                retGroup, retRing, prmGroup, prmTxt, vigImg,
                showcaseRoot.gameObject, elemBtns, elemHighs);

            return rootGo;
        }

        private static PiratePlayerHUD.ElementTheme BuildTheme(
            PirateElement elem, string title, string sub, Color glow1, Color glow2, Color hpCol,
            string prefix, string[] names, float[] cds)
        {
            return new PiratePlayerHUD.ElementTheme
            {
                element = elem,
                title = title,
                subtitle = sub,
                primaryGlow = glow1,
                secondaryGlow = glow2,
                healthFill = hpCol,
                panelTint = Color.white,
                crestIcon = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/ICO_{prefix}_Crest.png"),
                abilityIcons = new[]
                {
                    AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/ICO_{prefix}_H1.png"),
                    AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/ICO_{prefix}_H2.png"),
                    AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/ICO_{prefix}_H3.png")
                },
                abilityNames = names,
                previewCooldowns = cds
            };
        }

        private static void GenerateHelperSprites()
        {
            // Soft radial elemental glow aura (128x128)
            string glowPath = ArtDir + "/SPR_HUD_SoftGlow.png";
            if (!File.Exists(glowPath))
            {
                var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
                for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float nx = (x - 63.5f) / 63.5f;
                    float ny = (y - 63.5f) / 63.5f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.1f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                tex.Apply();
                File.WriteAllBytes(glowPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
        }

        private static void EnsureSpriteImportSettings()
        {
            if (!Directory.Exists(ArtDir)) return;
            foreach (var file in Directory.GetFiles(ArtDir, "*.png"))
            {
                string assetPath = file.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (!imp) continue;
                bool dirty = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (imp.maxTextureSize < 1024 && assetPath.Contains("FRAME_")) { imp.maxTextureSize = 1024; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
        }

        private static Image CreateImage(string name, RectTransform parent, Sprite spr, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = spr;
            img.color = col;
            return img;
        }

        private static Text CreateText(string name, RectTransform parent, Font font, string text, int size, FontStyle style, Color col, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.alignment = align;
            t.raycastTarget = false;
            var sh = go.GetComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1.4f, -1.4f);
            return t;
        }

        private static Button CreateOrnateButton(string name, RectTransform parent, Sprite spr, Font font, string label,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color bg)
        {
            var img = CreateImage(name, parent, spr, bg);
            if (spr) img.type = Image.Type.Sliced;
            SetAnchorPos(img.rectTransform, aMin, aMax, pivot, pos, size);
            var outline = img.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.84f, 0.66f, 0.30f, 0.78f);
            outline.effectDistance = new Vector2(1f, -1f);
            var btn = img.gameObject.AddComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.22f, 1.18f, 1.08f, 1f);
            cb.pressedColor = new Color(0.78f, 0.75f, 0.70f, 1f);
            btn.colors = cb;
            var txt = CreateText("Label", img.rectTransform, font, label, 10, FontStyle.Bold, new Color(0.99f, 0.95f, 0.86f), TextAnchor.MiddleCenter);
            StretchFull(txt.rectTransform);
            return btn;
        }

        private static void StretchFull(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        private static void SetAnchorPos(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
