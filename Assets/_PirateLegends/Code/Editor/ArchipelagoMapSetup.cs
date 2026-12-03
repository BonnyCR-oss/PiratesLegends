using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using PirateLegends.UI;

namespace PirateLegends.EditorTools
{
    /// <summary>
    /// Builds PF_PirateArchipelagoMap.prefab (GTA-style live forged-brass Minimap + Fullscreen [M] Epic Sea Chart)
    /// and installs it cleanly into SCN_Archipelago_Prototype.unity!
    /// </summary>
    public static class ArchipelagoMapSetup
    {
        private const string MapArtDir  = "Assets/_PirateLegends/Art/UI/Map";
        private const string HudArtDir  = "Assets/_PirateLegends/Art/UI/ElementalHUD";
        private const string PrefabPath = "Assets/_PirateLegends/Prefabs/UI/PF_PirateArchipelagoMap.prefab";
        private const string ArchScene  = "Assets/_PirateLegends/Scenes/Ocean/SCN_Archipelago_Prototype.unity";

        [MenuItem("Tools/Pirate Legends/Instalar Mapa Épico + Minimapa GTA en Archipiélago")]
        public static void BuildAndInstallArchipelagoMap()
        {
            EnsureSpriteImports();

            var sheenMat = AssetDatabase.LoadAssetAtPath<Material>(HudArtDir + "/MAT_HUD_ElementalSheen.mat");
            var tempCanvas = new GameObject("Temp_MapBuilder", typeof(RectTransform), typeof(Canvas));
            var mapRoot = BuildMapHierarchy(tempCanvas.transform, sheenMat);

            Directory.CreateDirectory("Assets/_PirateLegends/Prefabs/UI");
            var prefab = PrefabUtility.SaveAsPrefabAsset(mapRoot, PrefabPath);
            Object.DestroyImmediate(tempCanvas);

            var scene = EditorSceneManager.OpenScene(ArchScene, OpenSceneMode.Single);
            var existing = GameObject.Find("Canvas_PirateArchipelagoMap");
            if (existing) Object.DestroyImmediate(existing);

            var canvasGo = new GameObject("Canvas_PirateArchipelagoMap", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15; // Above HUD, below Skill Tree

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var inst = PrefabUtility.InstantiatePrefab(prefab, canvasGo.transform) as GameObject;
            if (inst) inst.name = "PF_PirateArchipelagoMap";

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ArchScene);
            AssetDatabase.SaveAssets();
            Debug.Log("ARCHIPELAGO_MAP_READY: Installed GTA Minimap + Epic [M] Sea Chart into SCN_Archipelago_Prototype.unity!");
        }

        private static GameObject BuildMapHierarchy(Transform parent, Material sheenMat)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // Uses the dedicated AAA Sea Chart (MAP_Archipelago_ChartAAA.png) — leaving MAP_Archipelago_Epic.png untouched for the cinematic!
            var mapSpr      = AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/MAP_Archipelago_ChartAAA.png")
                           ?? AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/MAP_Archipelago_Epic.png");
            var bezelSpr    = AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/FRAME_Minimap_Compass.png");
            var maskSpr     = AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/MASK_Minimap_Circle.png");
            var arrowSpr    = AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/ICO_Map_PlayerArrowAAA.png")
                           ?? AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/ICO_Map_PlayerArrow.png");
            var shipSpr     = AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/ICO_Map_ShipAAA.png")
                           ?? AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/ICO_Map_Ship.png");
            var wpSpr       = AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/ICO_Map_WaypointAAA.png")
                           ?? AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/SPR_HUD_CircleRing.png");
            var patrolSpr   = AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/ICO_Map_EnemyPatrol.png");
            var treasureSpr = AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/ICO_Map_TreasureReef.png");
            var krakenSpr   = AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/ICO_Map_KrakenZone.png");
            var bannerSpr   = AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/FRAME_ObjectiveBanner_Ornate.png");
            var roundedSpr  = AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/SPR_HUD_RoundedPanel.png");

            Sprite[] islandSprites =
            {
                AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/ICO_Island_Naufrago.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/ICO_Island_Forjafuego.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/ICO_Island_Tormentaria.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/ICO_Island_Escarcha.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MapArtDir + "/ICO_Island_CoronaNegra.png"),
            };

            var rootGo = new GameObject("PF_PirateArchipelagoMap", typeof(RectTransform));
            rootGo.transform.SetParent(parent, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            StretchFull(rootRt);
            var mapUi = rootGo.AddComponent<PirateArchipelagoMapUI>();

            // =========================================================================
            // 1. TOP-RIGHT: GTA-STYLE LIVE FORGED-BRASS CIRCULAR MINIMAP
            // =========================================================================
            var mmGo = new GameObject("Minimapa_GTA_Pirata", typeof(RectTransform), typeof(CanvasGroup));
            mmGo.transform.SetParent(rootRt, false);
            var mmRt = mmGo.GetComponent<RectTransform>();
            SetAnchorPos(mmRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(242f, 286f));
            var mmGrp = mmGo.GetComponent<CanvasGroup>();
            mmGrp.blocksRaycasts = false;

            // Circular masked viewport (182x182 inside the 242x242 forged compass bezel)
            var maskGo = new GameObject("Mascara_Radar", typeof(RectTransform), typeof(Image), typeof(Mask));
            maskGo.transform.SetParent(mmRt, false);
            var maskRt = maskGo.GetComponent<RectTransform>();
            SetAnchorPos(maskRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -121f), new Vector2(182f, 182f));
            maskGo.GetComponent<Image>().sprite = maskSpr;
            maskGo.GetComponent<Mask>().showMaskGraphic = false;

            // Scrolling AAA Sea Chart inside circular mask
            var mmMapImg = CreateImage("Carta_Nautica_Scroll", maskRt, mapSpr, Color.white);
            SetAnchorPos(mmMapImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 1100f));

            // 5 AAA Island Medallion Beacons on Minimap
            Color[] islColors =
            {
                new Color(0.38f, 0.92f, 0.56f),
                new Color(1.00f, 0.48f, 0.16f),
                new Color(0.36f, 0.78f, 1.00f),
                new Color(0.72f, 0.96f, 1.00f),
                new Color(0.96f, 0.24f, 0.28f)
            };
            var mmDots = new RectTransform[5];
            for (int i = 0; i < 5; i++)
            {
                var spr = islandSprites[i] != null ? islandSprites[i] : maskSpr;
                var col = islandSprites[i] != null ? Color.white : islColors[i];
                var d = CreateImage($"Beacon_Isla_{i}", maskRt, spr, col);
                SetAnchorPos(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));
                mmDots[i] = d.rectTransform;
            }

            // Ship Icon (La Desobediente) on Minimap
            var mmShip = CreateImage("Icono_Barco_Minimapa", maskRt, shipSpr, Color.white);
            SetAnchorPos(mmShip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));

            // Golden Astrolabe Waypoint on Minimap
            var mmWp = CreateImage("Waypoint_Minimapa", maskRt, wpSpr, Color.white);
            SetAnchorPos(mmWp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));
            mmWp.gameObject.SetActive(false);

            // Player Directional Compass Arrow dead-center of Minimap!
            var mmPlayer = CreateImage("Flecha_Jugador_Minimapa", maskRt, arrowSpr, Color.white);
            SetAnchorPos(mmPlayer.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f));

            // Hand-Forged Antique Gold Compass Bezel overlay!
            var bezel = CreateImage("Marco_Brujula_Forjado", mmRt, bezelSpr, Color.white);
            bezel.material = sheenMat;
            SetAnchorPos(bezel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -121f), new Vector2(242f, 242f));

            // Crisp "N" North marker on top of compass bezel
            var northBg = CreateImage("Norte_Fondo", mmRt, maskSpr, new Color(0.06f, 0.08f, 0.12f, 0.95f));
            SetAnchorPos(northBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -12f), new Vector2(24f, 24f));
            var northTxt = CreateText("Txt_Norte", northBg.rectTransform, font, "N", 12, FontStyle.Bold, new Color(1f, 0.88f, 0.45f), TextAnchor.MiddleCenter);
            StretchFull(northTxt.rectTransform);

            // Bottom coordinates + [M] hint strip under minimap
            var mmWpDist = CreateText("Txt_Rumbo_Minimapa", mmRt, font, "[M] MAPA DEL ARCHIPIÉLAGO", 11, FontStyle.Bold, new Color(0.98f, 0.90f, 0.64f), TextAnchor.MiddleCenter);
            SetAnchorPos(mmWpDist.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(250f, 20f));

            var mmCoords = CreateText("Txt_Coords_Minimapa", mmRt, font, "X:0  Z:0", 10, FontStyle.Normal, new Color(0.75f, 0.82f, 0.90f), TextAnchor.MiddleCenter);
            SetAnchorPos(mmCoords.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(220f, 16f));

            // =========================================================================
            // 2. FULLSCREEN AAA ARCHIPELAGO SEA CHART ([M] TO TOGGLE!)
            // =========================================================================
            var fmGo = new GameObject("Mapa_Completo_Archipielago", typeof(RectTransform), typeof(CanvasGroup));
            fmGo.transform.SetParent(rootRt, false);
            var fmRt = fmGo.GetComponent<RectTransform>();
            StretchFull(fmRt);
            var fmGrp = fmGo.GetComponent<CanvasGroup>();
            fmGrp.alpha = 0f; fmGrp.interactable = false; fmGrp.blocksRaycasts = false;

            var fmBg = CreateImage("Fondo_Oscuro_Mapa", fmRt, null, new Color(0.02f, 0.04f, 0.07f, 0.93f));
            StretchFull(fmBg.rectTransform);

            // Top Banner Title
            var fmHeader = CreateImage("Titulo_Carta_Nautica", fmRt, bannerSpr, Color.white);
            fmHeader.material = sheenMat;
            SetAnchorPos(fmHeader.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(640f, 102f));
            var fmTitle = CreateText("Txt_Titulo_Mapa", fmHeader.rectTransform, font, "CARTA NÁUTICA DEL ARCHIPIÉLAGO", 20, FontStyle.Bold, new Color(0.99f, 0.92f, 0.72f), TextAnchor.MiddleCenter);
            StretchFull(fmTitle.rectTransform);

            // Close button top-right
            var closeImg = CreateImage("Btn_Cerrar_Mapa", fmRt, roundedSpr, new Color(0.32f, 0.12f, 0.10f, 0.95f));
            if (roundedSpr) closeImg.type = Image.Type.Sliced;
            SetAnchorPos(closeImg.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -34f), new Vector2(130f, 42f));
            var closeBtn = closeImg.gameObject.AddComponent<Button>();
            var closeTxt = CreateText("Label", closeImg.rectTransform, font, "CERRAR [M]", 12, FontStyle.Bold, new Color(0.99f, 0.94f, 0.84f), TextAnchor.MiddleCenter);
            StretchFull(closeTxt.rectTransform);
            UnityEventTools.AddPersistentListener(closeBtn.onClick, mapUi.CloseFullMap);

            // Clipped square viewport for the 2048x2048 AAA Sea Chart (830x830)
            var fmView = new GameObject("Viewport_Mapa", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            fmView.transform.SetParent(fmRt, false);
            var fmViewRt = fmView.GetComponent<RectTransform>();
            SetAnchorPos(fmViewRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(830f, 830f));
            fmView.GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.14f, 1f);

            var fmMapImg = CreateImage("Carta_Epica_2048", fmViewRt, mapSpr, Color.white);
            SetAnchorPos(fmMapImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(830f, 830f));

            // Decorative AAA Maritime POI Sprites directly anchored on the Sea Chart!
            AddStaticSeaPoi(fmMapImg.rectTransform, patrolSpr,   "POI_Patrulla_Norte",   new Vector2( 2200f, 16600f), 36f);
            AddStaticSeaPoi(fmMapImg.rectTransform, patrolSpr,   "POI_Patrulla_Este",    new Vector2( 6200f, 11400f), 36f);
            AddStaticSeaPoi(fmMapImg.rectTransform, treasureSpr, "POI_Tesoro_Cenizas",   new Vector2(-5200f,  1800f), 32f);
            AddStaticSeaPoi(fmMapImg.rectTransform, treasureSpr, "POI_Tesoro_Este",      new Vector2( 9600f, 11200f), 32f);
            AddStaticSeaPoi(fmMapImg.rectTransform, treasureSpr, "POI_Tesoro_Norte",     new Vector2(-6400f, 15200f), 32f);
            AddStaticSeaPoi(fmMapImg.rectTransform, krakenSpr,   "POI_Remolino_Centro",  new Vector2(  800f,  9800f), 34f);
            AddStaticSeaPoi(fmMapImg.rectTransform, krakenSpr,   "POI_Remolino_Oeste",   new Vector2(-5800f, 10800f), 34f);

            // 5 Clickable AAA Island Medallion Markers & Plaque Labels directly over the real islands!
            string[] islNames = { "ISLA DEL NÁUFRAGO", "ISLA FORJAFUEGO", "ISLA TORMENTARIA", "ISLA ESCARCHA", "CORONA NEGRA" };
            var fmMarkers = new RectTransform[5];
            for (int i = 0; i < 5; i++)
            {
                var mGo = new GameObject($"Marcador_{islNames[i]}", typeof(RectTransform), typeof(Button));
                mGo.transform.SetParent(fmMapImg.rectTransform, false);
                var mRt = mGo.GetComponent<RectTransform>();
                SetAnchorPos(mRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 84f));

                var iconSpr = islandSprites[i] != null ? islandSprites[i] : maskSpr;
                var iconCol = islandSprites[i] != null ? Color.white : islColors[i];
                var medallion = CreateImage("Medallon_Isla", mRt, iconSpr, iconCol);
                SetAnchorPos(medallion.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(54f, 54f));

                // Dark nautical nameplate pill underneath medallion for crisp readability
                var pill = CreateImage("Placa_Nombre", mRt, roundedSpr, new Color(0.05f, 0.08f, 0.13f, 0.88f));
                if (roundedSpr) pill.type = Image.Type.Sliced;
                SetAnchorPos(pill.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(168f, 22f));
                var pillOut = pill.gameObject.AddComponent<Outline>();
                pillOut.effectColor = new Color(0.84f, 0.68f, 0.34f, 0.65f);
                pillOut.effectDistance = new Vector2(1f, -1f);

                var lbl = CreateText("Nombre", pill.rectTransform, font, islNames[i], 11, FontStyle.Bold, Color.Lerp(islColors[i], new Color(1f, 0.96f, 0.86f), 0.55f), TextAnchor.MiddleCenter);
                StretchFull(lbl.rectTransform);

                var btn = mGo.GetComponent<Button>();
                btn.targetGraphic = medallion;
                UnityEventTools.AddIntPersistentListener(btn.onClick, mapUi.SelectWaypointIsland, i);
                fmMarkers[i] = mRt;
            }

            // Full Map Ship, Astrolabe Waypoint & Player Compass Arrow
            var fmShip = CreateImage("Barco_MapaCompleto", fmMapImg.rectTransform, shipSpr, Color.white);
            SetAnchorPos(fmShip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));

            var fmWp = CreateImage("Waypoint_MapaCompleto", fmMapImg.rectTransform, wpSpr, Color.white);
            SetAnchorPos(fmWp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72f, 72f));
            fmWp.gameObject.SetActive(false);

            var fmPlayer = CreateImage("Jugador_MapaCompleto", fmMapImg.rectTransform, arrowSpr, Color.white);
            SetAnchorPos(fmPlayer.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f));

            // Left-side AAA Cartographic Legend Panel
            BuildLegendPanel(fmRt, roundedSpr, font, arrowSpr, shipSpr, islandSprites[0], patrolSpr, treasureSpr, krakenSpr);

            // Bottom Info & Legend Strip
            var fmInfo = CreateText("Txt_Info_Navegacion", fmRt, font,
                "Haz clic en cualquier isla para fijar un rumbo en tu minimapa.\nRueda del ratón: Zoom  ·  [M] o [ESC]: Cerrar",
                14, FontStyle.Bold, new Color(0.96f, 0.90f, 0.72f), TextAnchor.MiddleCenter);
            SetAnchorPos(fmInfo.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(860f, 48f));

            mapUi.ConfigureReferences(
                mmGrp, mmMapImg.rectTransform, mmPlayer.rectTransform, mmShip.rectTransform,
                mmWp.rectTransform, mmDots, mmCoords, mmWpDist,
                fmGrp, fmMapImg.rectTransform, fmPlayer.rectTransform, fmShip.rectTransform,
                fmWp.rectTransform, fmMarkers, fmInfo);

            return rootGo;
        }

        private static void AddStaticSeaPoi(RectTransform mapRt, Sprite spr, string name, Vector2 worldXZ, float size)
        {
            if (!spr) return;
            float nx = (worldXZ.x - PirateArchipelagoMapUI.WorldMinX) / PirateArchipelagoMapUI.WorldSpan;
            float ny = (worldXZ.y - PirateArchipelagoMapUI.WorldMinZ) / PirateArchipelagoMapUI.WorldSpan;
            var img = CreateImage(name, mapRt, spr, new Color(1f, 1f, 1f, 0.92f));
            img.raycastTarget = false;
            SetAnchorPos(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2((nx - 0.5f) * mapRt.sizeDelta.x, (ny - 0.5f) * mapRt.sizeDelta.y),
                new Vector2(size, size));
        }

        private static void BuildLegendPanel(RectTransform parent, Sprite roundedSpr, Font font,
            Sprite arrowSpr, Sprite shipSpr, Sprite islandSpr, Sprite patrolSpr, Sprite treasureSpr, Sprite krakenSpr)
        {
            var panel = CreateImage("Panel_Leyenda_Carta", parent, roundedSpr, new Color(0.05f, 0.08f, 0.13f, 0.88f));
            if (roundedSpr) panel.type = Image.Type.Sliced;
            SetAnchorPos(panel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(46f, -4f), new Vector2(268f, 348f));
            var pOut = panel.gameObject.AddComponent<Outline>();
            pOut.effectColor = new Color(0.84f, 0.68f, 0.34f, 0.72f);
            pOut.effectDistance = new Vector2(1.4f, -1.4f);

            var hdr = CreateText("Titulo_Leyenda", panel.rectTransform, font, "LEYENDA NÁUTICA", 13, FontStyle.Bold, new Color(1f, 0.90f, 0.60f), TextAnchor.MiddleCenter);
            SetAnchorPos(hdr.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(240f, 26f));

            (Sprite spr, string label)[] rows =
            {
                (arrowSpr,    "Tu Posición / Rumbo"),
                (shipSpr,     "La Desobediente"),
                (islandSpr,   "Islas del Archipiélago"),
                (patrolSpr,   "Patrulla Corona Negra"),
                (treasureSpr, "Arrecife del Tesoro"),
                (krakenSpr,   "Corriente / Remolino"),
            };

            for (int i = 0; i < rows.Length; i++)
            {
                float y = -58f - i * 46f;
                var ico = CreateImage($"Ico_Leyenda_{i}", panel.rectTransform, rows[i].spr, Color.white);
                SetAnchorPos(ico.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(18f, y), new Vector2(34f, 34f));

                var txt = CreateText($"Txt_Leyenda_{i}", panel.rectTransform, font, rows[i].label, 12, FontStyle.Bold, new Color(0.92f, 0.90f, 0.82f), TextAnchor.MiddleLeft);
                SetAnchorPos(txt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(62f, y), new Vector2(196f, 26f));
            }
        }

        private static void EnsureSpriteImports()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            if (!Directory.Exists(MapArtDir)) return;
            foreach (var file in Directory.GetFiles(MapArtDir, "*.png"))
            {
                string path = file.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!imp) continue;
                bool dirty = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                int desiredMax = path.Contains("MAP_Archipelago") ? 2048 : 512;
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
            t.font = font; t.text = text; t.fontSize = size; t.fontStyle = style; t.color = col; t.alignment = align;
            t.raycastTarget = false;
            var sh = go.GetComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.88f);
            sh.effectDistance = new Vector2(1.4f, -1.4f);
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
