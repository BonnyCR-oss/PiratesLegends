using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using PirateLegends.UI;

namespace PirateLegends.EditorTools
{
    /// <summary>
    /// Upgrades SCN_InterfaceTest.unity Main Menu:
    /// - Wires all 4 elemental pirate prefabs for random showcase on the left ship deck
    /// - Applies animated metallic brass sheen shader to Main Menu ornate frames
    /// - Builds & installs PF_PirateLoadingScreen.prefab wired into PirateMainMenu (before StartSolo / Continue / Join!)
    /// </summary>
    public static class MainMenuPolishSetup
    {
        private const string ScenePath  = "Assets/_PirateLegends/Scenes/Tests/SCN_InterfaceTest.unity";
        private const string HudArtDir  = "Assets/_PirateLegends/Art/UI/ElementalHUD";
        private const string TreeArtDir = "Assets/_PirateLegends/Art/UI/SkillTree";
        private const string PrefabPath = "Assets/_PirateLegends/Prefabs/UI/PF_PirateLoadingScreen.prefab";

        [MenuItem("Tools/Pirate Legends/Pulir Menú Principal + Pantallas de Carga (SCN_InterfaceTest)")]
        public static void PolishMainMenuAndInstallLoadingScreen()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var mainMenu = Object.FindAnyObjectByType<PirateMainMenu>(FindObjectsInactive.Include);
            var canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
            if (!mainMenu || !canvas)
            {
                Debug.LogError("[MainMenuPolish] Missing PirateMainMenu or Canvas in SCN_InterfaceTest.unity!");
                return;
            }

            var sheenMat = AssetDatabase.LoadAssetAtPath<Material>(HudArtDir + "/MAT_HUD_ElementalSheen.mat");

            // 1. Upgrade Main Menu brass frames & showcase plaque with animated metallic sheen!
            var menuPanel = canvas.transform.Find("01 - Menu principal");
            if (menuPanel && sheenMat)
            {
                foreach (var img in menuPanel.GetComponentsInChildren<Image>(true))
                {
                    if (img.name.Contains("Marco de latón") || img.name.Contains("Latón grabado") || img.name.Contains("Costura de latón"))
                        img.material = sheenMat;
                }
            }

            // 2. Build & install PF_PirateLoadingScreen under Canvas (topmost overlay)
            var oldLoad = canvas.transform.Find("03 - Pantalla de carga");
            if (oldLoad) Object.DestroyImmediate(oldLoad.gameObject);

            var loadScreen = BuildLoadingScreen(canvas.transform, sheenMat);
            Directory.CreateDirectory("Assets/_PirateLegends/Prefabs/UI");
            PrefabUtility.SaveAsPrefabAsset(loadScreen.gameObject, PrefabPath);

            // 3. Wire all 4 elemental prefabs, showcase texts, rim light, and loading screen into PirateMainMenu!
            var prefabs = new GameObject[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Prefabs/Characters/PF_Player_Fire.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Frostbound/Prefabs/PF_Player_Frostbound.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Prefabs/Characters/PF_Player_Wind.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PirateLegends/Prefabs/Characters/PF_Player_Lightning.prefab")
            };

            Text nameTxt = null, elemTxt = null;
            if (menuPanel)
            {
                foreach (var t in menuPanel.GetComponentsInChildren<Text>(true))
                {
                    if (t.name == "Nombre de exhibición") nameTxt = t;
                    else if (t.name == "Elemento") elemTxt = t;
                }
            }
            Light rimLight = null;
            var stageGo = GameObject.Find("Escenario - cubierta pirata");
            if (stageGo) rimLight = stageGo.GetComponentInChildren<Light>(true);

            var so = new SerializedObject(mainMenu);
            var arrProp = so.FindProperty("showcasePrefabs");
            if (arrProp != null)
            {
                arrProp.arraySize = prefabs.Length;
                for (int i = 0; i < prefabs.Length; i++)
                    arrProp.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
            }
            if (nameTxt) so.FindProperty("showcaseNameText").objectReferenceValue = nameTxt;
            if (elemTxt) so.FindProperty("showcaseElementText").objectReferenceValue = elemTxt;
            if (rimLight) so.FindProperty("showcaseRimLight").objectReferenceValue = rimLight;
            so.FindProperty("loadingScreen").objectReferenceValue = loadScreen;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mainMenu);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("MAIN_MENU_POLISHED_READY: 4 random pirates + Loading Screen + upgraded brass frames & backdrop motion!");
        }

        private static PirateLoadingScreen BuildLoadingScreen(Transform parent, Material sheenMat)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var frameBanner = AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/FRAME_ObjectiveBanner_Ornate.png");
            var frameDock   = AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/FRAME_AbilityDock_Ornate.png");
            var crestSpr    = AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/ICO_Fire_Crest.png");
            var vigSpr      = AssetDatabase.LoadAssetAtPath<Sprite>(HudArtDir + "/SPR_HUD_Vignette.png");

            var backdrops = new Sprite[]
            {
                AssetDatabase.LoadAssetAtPath<Sprite>(TreeArtDir + "/BG_SkillTree_Fire.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(TreeArtDir + "/BG_SkillTree_Ice.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(TreeArtDir + "/BG_SkillTree_Wind.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(TreeArtDir + "/BG_SkillTree_Lightning.png")
            };

            var rootGo = new GameObject("03 - Pantalla de carga", typeof(RectTransform), typeof(CanvasGroup));
            rootGo.transform.SetParent(parent, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            StretchFull(rootRt);
            var grp = rootGo.GetComponent<CanvasGroup>();
            grp.alpha = 0f; grp.blocksRaycasts = false; grp.interactable = false;
            var screen = rootGo.AddComponent<PirateLoadingScreen>();

            // 1. Fullscreen Ken Burns elemental backdrop
            var bgImg = CreateImage("Fondo_Carga", rootRt, backdrops[0], Color.white);
            StretchFull(bgImg.rectTransform);
            var dim = CreateImage("Velo_Oscuro", rootRt, vigSpr, new Color(0.02f, 0.03f, 0.06f, 0.72f));
            StretchFull(dim.rectTransform);

            // 2. Center-Top Ornate Title Banner
            var banner = CreateImage("Placa_Titulo_Carga", rootRt, frameBanner, Color.white);
            banner.material = sheenMat;
            SetAnchorPos(banner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(760f, 198f));

            var titleTxt = CreateText("Txt_Titulo_Carga", banner.rectTransform, font, "ZARPANDO HACIA PUERTO NÁUFRAGO", 24, FontStyle.Bold, new Color(0.99f, 0.93f, 0.76f), TextAnchor.MiddleCenter);
            SetAnchorPos(titleTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(540f, 36f));

            var subTxt = CreateText("Txt_Subtitulo_Carga", banner.rectTransform, font, "Preparando La Desobediente y tu tripulación...", 14, FontStyle.Normal, new Color(0.84f, 0.88f, 0.94f), TextAnchor.MiddleCenter);
            SetAnchorPos(subTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(540f, 26f));

            // 3. Spinning Pirate Compass Medallion in Center
            var spinner = CreateImage("Brujula_Giratoria", rootRt, crestSpr, Color.white);
            spinner.material = sheenMat;
            SetAnchorPos(spinner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(94f, 94f));

            // 4. Bottom Forged Progress Console + Tip
            var progConsole = CreateImage("Consola_Progreso", rootRt, frameDock, Color.white);
            progConsole.material = sheenMat;
            SetAnchorPos(progConsole.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(880f, 152f));

            var track = CreateImage("Pista_Progreso", progConsole.rectTransform, null, new Color(0.03f, 0.04f, 0.07f, 0.96f));
            SetAnchorPos(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(640f, 20f));

            var fill = CreateImage("Relleno_Progreso", track.rectTransform, null, new Color(0.95f, 0.68f, 0.22f, 1f));
            StretchFull(fill.rectTransform, 2f);
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 0f;
            fill.material = sheenMat;

            var pctTxt = CreateText("Txt_Porcentaje", progConsole.rectTransform, font, "0%", 14, FontStyle.Bold, new Color(1f, 0.92f, 0.64f), TextAnchor.MiddleCenter);
            SetAnchorPos(pctTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(100f, 24f));

            var tipTxt = CreateText("Txt_Consejo_Pirata", progConsole.rectTransform, font, "CONSEJO · Mantén [3] para cargar tu poder elemental máximo.", 13, FontStyle.Italic, new Color(0.88f, 0.90f, 0.94f), TextAnchor.MiddleCenter);
            SetAnchorPos(tipTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(660f, 34f));

            screen.ConfigureReferences(grp, bgImg, bgImg.rectTransform, spinner.rectTransform, fill, titleTxt, subTxt, pctTxt, tipTxt, backdrops);
            return screen;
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
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(1.4f, -1.4f);
            return t;
        }

        private static void StretchFull(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        }

        private static void SetAnchorPos(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }
    }
}
