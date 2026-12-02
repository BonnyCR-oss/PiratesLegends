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
    /// Builds PF_PirateSkillTree.prefab (12 nodes per power, 4 unique elemental backgrounds,
    /// 4 unique forged node frames, sparks counter, free reset) and installs it cleanly into
    /// SCN_Archipelago_Prototype.unity (press [K] to open/close anytime!) AND SCN_InterfaceTest.unity!
    /// </summary>
    public static class ElementalSkillTreeSetup
    {
        private const string TreeArtDir = "Assets/_PirateLegends/Art/UI/SkillTree";
        private const string HudArtDir  = "Assets/_PirateLegends/Art/UI/ElementalHUD";
        private const string PrefabPath = "Assets/_PirateLegends/Prefabs/UI/PF_PirateSkillTree.prefab";

        [MenuItem("Tools/Pirate Legends/Construir e Instalar Árbol de Chispas Elemental")]
        public static void BuildAndInstallSkillTree()
        {
            EnsureSpriteImports();

            var sheenMat = AssetDatabase.LoadAssetAtPath<Material>(HudArtDir + "/MAT_HUD_ElementalSheen.mat");
            var tempCanvas = new GameObject("Temp_TreeBuilder", typeof(RectTransform), typeof(Canvas));
            var treeRoot = BuildTreeHierarchy(tempCanvas.transform, sheenMat);

            Directory.CreateDirectory("Assets/_PirateLegends/Prefabs/UI");
            var prefab = PrefabUtility.SaveAsPrefabAsset(treeRoot, PrefabPath);
            Object.DestroyImmediate(tempCanvas);

            // Install into SCN_Archipelago_Prototype.unity (live gameplay scene — press [K]!)
            InstallIntoScene("Assets/_PirateLegends/Scenes/Ocean/SCN_Archipelago_Prototype.unity", prefab);

            // Also install into SCN_InterfaceTest.unity so user can test [K] there too!
            InstallIntoScene("Assets/_PirateLegends/Scenes/Tests/SCN_InterfaceTest.unity", prefab);

            // Re-open SCN_Archipelago_Prototype.unity ready to test!
            EditorSceneManager.OpenScene("Assets/_PirateLegends/Scenes/Ocean/SCN_Archipelago_Prototype.unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("ELEMENTAL_SKILL_TREE_READY: Built PF_PirateSkillTree.prefab & installed in Archipelago + InterfaceTest!");
        }

        private static void InstallIntoScene(string scenePath, GameObject prefab)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var existing = GameObject.Find("Canvas_PirateSkillTree");
            if (existing) Object.DestroyImmediate(existing);

            var canvasGo = new GameObject("Canvas_PirateSkillTree", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25; // Above HUD

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var inst = PrefabUtility.InstantiatePrefab(prefab, canvasGo.transform) as GameObject;
            if (inst) inst.name = "PF_PirateSkillTree";

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static GameObject BuildTreeHierarchy(Transform parent, Material sheenMat)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var frameBanner = AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/FRAME_ObjectiveBanner_Ornate.png");
            var glowSpr     = AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/SPR_HUD_SoftGlow.png");
            var roundedSpr  = AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/SPR_HUD_RoundedPanel.png");
            var sparkSpr    = AssetDatabase.LoadAssetAtPath<Sprite>(TreeArtDir + "/ICO_Spark_Crystal.png");

            var rootGo = new GameObject("PF_PirateSkillTree", typeof(RectTransform), typeof(CanvasGroup));
            rootGo.transform.SetParent(parent, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            StretchFull(rootRt);
            var rootGrp = rootGo.GetComponent<CanvasGroup>();
            var tree = rootGo.AddComponent<PirateSkillTreeUI>();

            // 1. Fullscreen Dynamic Elemental Constellation Background!
            var bgImg = CreateImage("Fondo_Elemental_Arbol", rootRt, null, Color.white);
            StretchFull(bgImg.rectTransform);

            // Subtle dark overlay for ultra-crisp legibility
            var dim = CreateImage("Velo_Contraste", rootRt, null, new Color(0.02f, 0.03f, 0.05f, 0.34f));
            StretchFull(dim.rectTransform);

            // =========================================================================
            // 2. TOP HEADER: Elemental Crest + Title + 4 Element Tabs + Sparks Counter + Close
            // =========================================================================
            var header = CreateImage("Barra_Superior", rootRt, null, new Color(0.04f, 0.05f, 0.08f, 0.86f));
            SetAnchorPos(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, 108f));

            var headLine = CreateImage("Linea_Elemental_Header", header.rectTransform, null, new Color(1f, 0.50f, 0.15f, 0.95f));
            headLine.material = sheenMat;
            SetAnchorPos(headLine.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 3f));

            var crestImg = CreateImage("Crest_Arbol", header.rectTransform, null, Color.white);
            SetAnchorPos(crestImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(78f, 78f));

            var titleTxt = CreateText("Txt_Titulo_Arbol", header.rectTransform, font, "ÁRBOL DE FUEGO", 26, FontStyle.Bold, new Color(0.99f, 0.94f, 0.82f), TextAnchor.MiddleLeft);
            SetAnchorPos(titleTxt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(122f, 12f), new Vector2(440f, 34f));

            var subTxt = CreateText("Txt_Subtitulo_Arbol", header.rectTransform, font, "CONSTELACIÓN VOLCÁNICA  ·  12 NODOS DE PODER", 12, FontStyle.Bold, new Color(1f, 0.68f, 0.35f), TextAnchor.MiddleLeft);
            SetAnchorPos(subTxt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(122f, -18f), new Vector2(440f, 20f));

            // 4 Element Switcher Tabs centered in Header
            string[] tabLabels = { "FUEGO", "HIELO", "VIENTO", "RAYO" };
            var tabHighs = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var btn = CreateBtn($"Tab_Elem_{tabLabels[i]}", header.rectTransform, roundedSpr, font, tabLabels[i],
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-174f + i * 116f, 0f), new Vector2(106f, 40f), new Color(0.10f, 0.12f, 0.17f, 0.95f));
                var hi = CreateImage("Tab_Glow", btn.GetComponent<RectTransform>(), null, Color.white);
                SetAnchorPos(hi.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(90f, 4f));
                hi.enabled = (i == 0);
                tabHighs[i] = hi;
                UnityEventTools.AddIntPersistentListener(btn.onClick, tree.SelectElementTab, i);
            }

            // Sparks Counter Medallion (Right side of Header)
            var sparkPill = CreateImage("Contador_Chispas", header.rectTransform, frameBanner, Color.white);
            SetAnchorPos(sparkPill.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-132f, 0f), new Vector2(246f, 70f));
            var sparkIco = CreateImage("Icono_Chispa", sparkPill.rectTransform, sparkSpr, Color.white);
            SetAnchorPos(sparkIco.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(72f, 0f), new Vector2(44f, 44f));
            var sparksTxt = CreateText("Txt_Chispas_Num", sparkPill.rectTransform, font, "12", 24, FontStyle.Bold, new Color(1f, 0.90f, 0.45f), TextAnchor.MiddleLeft);
            SetAnchorPos(sparksTxt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(100f, 6f), new Vector2(70f, 30f));
            var sparksLbl = CreateText("Txt_Chispas_Lbl", sparkPill.rectTransform, font, "CHISPAS", 10, FontStyle.Bold, new Color(0.92f, 0.85f, 0.68f), TextAnchor.MiddleLeft);
            SetAnchorPos(sparksLbl.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(100f, -14f), new Vector2(88f, 16f));

            // Close [K / ESC] button
            var closeBtn = CreateBtn("Btn_Cerrar_Arbol", header.rectTransform, roundedSpr, font, "CERRAR [K]",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(96f, 40f), new Color(0.32f, 0.12f, 0.10f, 0.95f));
            UnityEventTools.AddPersistentListener(closeBtn.onClick, tree.CloseTree);

            // =========================================================================
            // 3. LEFT-CENTER CONSTELLATION CANVAS: 3 Branches x 4 Nodes (12 Nodes!)
            // =========================================================================
            var treeArea = new GameObject("Area_Constelacion", typeof(RectTransform));
            treeArea.transform.SetParent(rootRt, false);
            var areaRt = treeArea.GetComponent<RectTransform>();
            SetAnchorPos(areaRt, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(60f, -54f), new Vector2(1260f, -150f));

            var branchHeaders = new Text[3];
            var nodeFrames    = new Image[12];
            var nodeIcons     = new Image[12];
            var nodeGlows     = new Image[12];
            var nodeBadges    = new Text[12];
            var nodeRects     = new RectTransform[12];
            var links         = new Image[9];

            float[] branchXs = { 230f, 620f, 1010f };
            float[] tierYs   = { 270f, 95f, -80f, -255f }; // Top = Unlock, down to Tier III!

            for (int b = 0; b < 3; b++)
            {
                // Branch ornate title banner at top of column
                var bBanner = CreateImage($"Rama_Banner_{b + 1}", areaRt, frameBanner, Color.white);
                SetAnchorPos(bBanner.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(branchXs[b], 385f), new Vector2(310f, 66f));
                var bTxt = CreateText($"Txt_Rama_{b + 1}", bBanner.rectTransform, font, $"[{b + 1}] HABILIDAD", 13, FontStyle.Bold, new Color(0.99f, 0.93f, 0.78f), TextAnchor.MiddleCenter);
                StretchFull(bTxt.rectTransform);
                branchHeaders[b] = bTxt;

                // 3 Glowing vertical constellation connectors between the 4 tiers
                for (int t = 0; t < 3; t++)
                {
                    float midY = (tierYs[t] + tierYs[t + 1]) * 0.5f;
                    var ln = CreateImage($"Link_{b}_{t}", areaRt, null, new Color(0.35f, 0.38f, 0.44f, 0.65f));
                    ln.material = sheenMat;
                    SetAnchorPos(ln.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(branchXs[b], midY), new Vector2(7f, 118f));
                    links[b * 3 + t] = ln;
                }

                // 4 Nodes in this branch
                for (int t = 0; t < 4; t++)
                {
                    int idx = b * 4 + t;
                    float sz = t == 0 ? 128f : 112f;
                    var nGo = new GameObject($"Nodo_{b + 1}_{t}", typeof(RectTransform), typeof(Button));
                    nGo.transform.SetParent(areaRt, false);
                    var nRt = nGo.GetComponent<RectTransform>();
                    SetAnchorPos(nRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(branchXs[b], tierYs[t]), new Vector2(sz, sz));
                    nodeRects[idx] = nRt;

                    // Elemental back-glow
                    var nGlow = CreateImage("Glow", nRt, glowSpr, Color.white);
                    SetAnchorPos(nGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(sz * 1.48f, sz * 1.48f));
                    nodeGlows[idx] = nGlow;

                    // Dark recess + Ability Icon
                    var nBg = CreateImage("Fondo", nRt, roundedSpr, new Color(0.04f, 0.05f, 0.08f, 0.96f));
                    SetAnchorPos(nBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(sz * 0.64f, sz * 0.64f));
                    var nIco = CreateImage("Icono", nRt, null, Color.white);
                    SetAnchorPos(nIco.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(sz * 0.58f, sz * 0.58f));
                    nodeIcons[idx] = nIco;

                    // UNIQUE ELEMENTAL FORGED NODE FRAME!
                    var nFrm = CreateImage("Marco_Elemental", nRt, null, Color.white);
                    StretchFull(nFrm.rectTransform);
                    nFrm.material = sheenMat;
                    nodeFrames[idx] = nFrm;

                    // Roman numeral tier badge (★ / I / II / III) in bottom brass socket
                    var nBad = CreateText("Txt_Tier", nRt, font, t == 0 ? "★" : t == 1 ? "I" : t == 2 ? "II" : "III", 14, FontStyle.Bold, new Color(1f, 0.92f, 0.55f), TextAnchor.MiddleCenter);
                    SetAnchorPos(nBad.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, sz * 0.14f), new Vector2(36f, 24f));
                    nodeBadges[idx] = nBad;

                    var btn = nGo.GetComponent<Button>();
                    btn.targetGraphic = nFrm;
                    UnityEventTools.AddIntPersistentListener(btn.onClick, tree.SelectNode, idx);
                }
            }

            // =========================================================================
            // 4. RIGHT INSPECTOR PANEL (Node Preview, Stats, Unlock & Free Reset!)
            // =========================================================================
            var insp = CreateImage("Panel_Inspector_Nodo", rootRt, roundedSpr, new Color(0.05f, 0.06f, 0.10f, 0.92f));
            if (roundedSpr) insp.type = Image.Type.Sliced;
            SetAnchorPos(insp.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-46f, -34f), new Vector2(460f, 780f));
            var inspOut = insp.gameObject.AddComponent<Outline>();
            inspOut.effectColor = new Color(0.84f, 0.66f, 0.30f, 0.72f);
            inspOut.effectDistance = new Vector2(2f, -2f);

            // Large Forged Preview Frame + Icon
            var inspPrev = new GameObject("Vista_Previa_Nodo", typeof(RectTransform));
            inspPrev.transform.SetParent(insp.rectTransform, false);
            var ipRt = inspPrev.GetComponent<RectTransform>();
            SetAnchorPos(ipRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(168f, 168f));
            var inspIco = CreateImage("Icono_Inspector", ipRt, null, Color.white);
            SetAnchorPos(inspIco.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f));
            var inspFrm = CreateImage("Marco_Inspector", ipRt, null, Color.white);
            StretchFull(inspFrm.rectTransform);
            inspFrm.material = sheenMat;

            var inspTitle = CreateText("Txt_Insp_Titulo", insp.rectTransform, font, "HABILIDAD", 22, FontStyle.Bold, new Color(0.99f, 0.94f, 0.82f), TextAnchor.MiddleCenter);
            SetAnchorPos(inspTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -218f), new Vector2(410f, 32f));

            var inspTier = CreateText("Txt_Insp_Tier", insp.rectTransform, font, "RAMA 1 · DESBLOQUEAR", 13, FontStyle.Bold, new Color(1f, 0.68f, 0.35f), TextAnchor.MiddleCenter);
            SetAnchorPos(inspTier.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -252f), new Vector2(410f, 22f));

            var inspDesc = CreateText("Txt_Insp_Desc", insp.rectTransform, font, "Descripción de la habilidad y mejora de estadísticas.", 15, FontStyle.Normal, new Color(0.86f, 0.89f, 0.94f), TextAnchor.UpperCenter);
            SetAnchorPos(inspDesc.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -296f), new Vector2(390f, 185f));

            var inspCost = CreateText("Txt_Insp_Coste", insp.rectTransform, font, "COSTE: 2 CHISPAS", 15, FontStyle.Bold, new Color(1f, 0.88f, 0.44f), TextAnchor.MiddleCenter);
            SetAnchorPos(inspCost.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 226f), new Vector2(390f, 28f));

            // Big Unlock Button
            var unlBtn = CreateBtn("Btn_Desbloquear_Nodo", insp.rectTransform, roundedSpr, font, "DESBLOQUEAR",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(360f, 56f), new Color(0.54f, 0.34f, 0.10f, 0.96f));
            var unlTxt = unlBtn.GetComponentInChildren<Text>();
            unlTxt.fontSize = 16;
            UnityEventTools.AddPersistentListener(unlBtn.onClick, tree.UnlockSelectedNode);

            // Free Reset Button (GDD Section 7!)
            var rstBtn = CreateBtn("Btn_Reiniciar_Gratis", insp.rectTransform, roundedSpr, font, "REINICIAR CHISPAS (GRATIS)",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 84f), new Vector2(360f, 44f), new Color(0.14f, 0.18f, 0.26f, 0.95f));
            UnityEventTools.AddPersistentListener(rstBtn.onClick, tree.ResetCurrentTreeFree);

            // +3 Test Sparks helper button for rapid prototyping
            var addBtn = CreateBtn("Btn_Chispas_Prueba", insp.rectTransform, roundedSpr, font, "+3 CHISPAS (PRUEBA)",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(240f, 34f), new Color(0.12f, 0.24f, 0.18f, 0.92f));
            UnityEventTools.AddPersistentListener(addBtn.onClick, tree.AddTestSparks);

            // =========================================================================
            // 5. Wire all 4 UNIQUE Elemental Themes (BG + Unique Frame + Crest + 3 Branches)
            // =========================================================================
            var themes = new[]
            {
                BuildElementTheme(PirateElement.Fire, "ÁRBOL DE FUEGO", "CONSTELACIÓN VOLCÁNICA  ·  12 NODOS DE PODER",
                    new Color(1.00f, 0.46f, 0.12f), new Color(1.00f, 0.80f, 0.32f), "Fire",
                    new[] { ("Erupción Infernal", "Daño", "Detonación volcánica en área con pilares de magma."),
                            ("Lluvia Ígnea", "Alcance", "Meteoros ardientes cayendo sobre la zona objetivo."),
                            ("Nova Solar", "Daño y Radio", "Mantén [3] para cargar una explosión solar devastadora.") }),

                BuildElementTheme(PirateElement.Ice, "ÁRBOL DE HIELO", "CONSTELACIÓN GLACIAL  ·  12 NODOS DE PODER",
                    new Color(0.28f, 0.84f, 1.00f), new Color(0.76f, 0.96f, 1.00f), "Ice",
                    new[] { ("Impacto Glacial", "Daño", "Púas de hielo brotando con fuerza desde el suelo."),
                            ("Lanzas de Escarcha", "Alcance", "Tres lanzas cristalinas disparadas hacia tu objetivo."),
                            ("Arco Glacial", "Daño y Radio", "Mantén [3] para tensar el arco y desatar una flecha glacial.") }),

                BuildElementTheme(PirateElement.Wind, "ÁRBOL DE VIENTO", "CONSTELACIÓN TEMPESTAD  ·  12 NODOS DE PODER",
                    new Color(0.22f, 0.94f, 0.56f), new Color(0.72f, 1.00f, 0.84f), "Wind",
                    new[] { ("Ciclón", "Alcance", "Ráfaga giratoria que empuja y daña enemigos cercanos."),
                            ("Ráfaga Cortante", "Daño", "Cortes de viento afilados que atraviesan la línea enemiga."),
                            ("Tifón Esmeralda", "Duración y Radio", "Mantén [3] para invocar un tifón persistente en el objetivo.") }),

                BuildElementTheme(PirateElement.Lightning, "ÁRBOL DE RAYO", "CONSTELACIÓN TORMENTA  ·  12 NODOS DE PODER",
                    new Color(0.44f, 0.66f, 1.00f), new Color(0.80f, 0.86f, 1.00f), "Lightning",
                    new[] { ("Destello Voltaico", "Distancia y Daño", "Teletransporte relámpago con onda eléctrica explosiva."),
                            ("Tormenta de Orbes", "Alcance", "Tres orbes de plasma eléctrico que impactan en cadena."),
                            ("Lanza del Relámpago", "Daño y Radio", "Mantén [3] para cargar y lanzar el rayo soberano.") }),
            };

            tree.ConfigureReferences(
                themes, rootGrp, bgImg, crestImg, titleTxt, subTxt, sparksTxt, headLine,
                tabHighs, branchHeaders,
                nodeFrames, nodeIcons, nodeGlows, nodeBadges, nodeRects, links,
                inspFrm, inspIco, inspTitle, inspTier, inspDesc, inspCost,
                unlBtn, unlTxt);

            return rootGo;
        }

        private static PirateSkillTreeUI.TreeElementTheme BuildElementTheme(
            PirateElement elem, string title, string sub, Color glow1, Color glow2, string prefix,
            (string name, string stat, string desc)[] branchSpecs)
        {
            var branches = new PirateSkillTreeUI.BranchMeta[3];
            for (int i = 0; i < 3; i++)
            {
                branches[i] = new PirateSkillTreeUI.BranchMeta
                {
                    abilityName = branchSpecs[i].name,
                    statKind = branchSpecs[i].stat,
                    baseDescription = branchSpecs[i].desc,
                    icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{HudArtDir}/ICO_{prefix}_H{i + 1}.png")
                };
            }
            return new PirateSkillTreeUI.TreeElementTheme
            {
                element = elem,
                treeTitle = title,
                treeSubtitle = sub,
                primaryGlow = glow1,
                secondaryGlow = glow2,
                backgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{TreeArtDir}/BG_SkillTree_{prefix}.png"),
                nodeFrameSprite  = AssetDatabase.LoadAssetAtPath<Sprite>($"{TreeArtDir}/FRAME_Node_{prefix}.png"),
                crestSprite      = AssetDatabase.LoadAssetAtPath<Sprite>($"{HudArtDir}/ICO_{prefix}_Crest.png"),
                branches = branches
            };
        }

        private static void EnsureSpriteImports()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            if (!Directory.Exists(TreeArtDir)) return;
            foreach (var file in Directory.GetFiles(TreeArtDir, "*.png"))
            {
                string path = file.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!imp) continue;
                bool dirty = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                int desiredMax = path.Contains("BG_SkillTree_") ? 2048 : 512;
                if (imp.maxTextureSize != desiredMax) { imp.maxTextureSize = desiredMax; dirty = true; }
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

        private static Button CreateBtn(string name, RectTransform parent, Sprite spr, Font font, string label,
            Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color bg)
        {
            var img = CreateImage(name, parent, spr, bg);
            if (spr) img.type = Image.Type.Sliced;
            SetAnchorPos(img.rectTransform, aMin, aMax, pivot, pos, size);
            var outl = img.gameObject.AddComponent<Outline>();
            outl.effectColor = new Color(0.84f, 0.66f, 0.30f, 0.78f);
            outl.effectDistance = new Vector2(1.2f, -1.2f);
            var btn = img.gameObject.AddComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.22f, 1.18f, 1.08f, 1f);
            cb.pressedColor = new Color(0.78f, 0.75f, 0.70f, 1f);
            btn.colors = cb;
            var txt = CreateText("Label", img.rectTransform, font, label, 12, FontStyle.Bold, new Color(0.99f, 0.95f, 0.86f), TextAnchor.MiddleCenter);
            StretchFull(txt.rectTransform);
            return btn;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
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
