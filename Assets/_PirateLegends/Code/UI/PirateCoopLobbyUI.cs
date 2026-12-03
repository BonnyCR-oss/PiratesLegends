using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PirateLegends.Multiplayer;

namespace PirateLegends.UI
{
    /// <summary>
    /// AAA Pre-Match Co-Op Waiting Room Lobby UI built dynamically on a high-sorting ScreenSpaceOverlay Canvas.
    /// - Displays the 6-char room code with 1-click Copy button.
    /// - Displays the 4 Elemental Pirate Splash Art cards so every player picks their pirate before the match starts.
    /// - Live synced Crew Roster (1..4 players) with Host/Captain badge and READY / WAITING pills.
    /// - Every player toggles READY; ONLY the Host/Creator can click "INICIAR PARTIDA" once ALL players are READY!
    /// </summary>
    public sealed class PirateCoopLobbyUI : MonoBehaviour
    {
        public static PirateCoopLobbyUI Instance { get; private set; }

        private Canvas rootCanvas;
        private Text roomCodeText;
        private Text statusText;
        private Text crewHeaderText;
        private Text readyBtnLabel;
        private Button readyButton;
        private Image readyBtnBg;
        private Button startButton;
        private Image startBtnBg;
        private Text startBtnLabel;
        private InputField playerNameInput;

        private readonly Image[] cardBorders = new Image[4];
        private readonly Text[] cardTags = new Text[4];
        private readonly GameObject[] rosterRows = new GameObject[4];
        private readonly Text[] rosterNames = new Text[4];
        private readonly Text[] rosterElems = new Text[4];
        private readonly Image[] rosterReadyBgs = new Image[4];
        private readonly Text[] rosterReadyTexts = new Text[4];

        private string copyFeedback;
        private float copyFeedbackUntil;

        private static readonly (string name, string role, string resPath, Color accent)[] Heroes =
        {
            ("PIRATA DE FUEGO",  "Dominio Volcánico · Espada y Llamas",     "Portraits/SPLASH_Hero_Fire",      new Color(1.00f, 0.45f, 0.14f)),
            ("PIRATA DE HIELO",  "Dominio Glacial · Arco y Escarcha",       "Portraits/SPLASH_Hero_Ice",       new Color(0.28f, 0.86f, 1.00f)),
            ("PIRATA DE VIENTO", "Dominio Tempestad · Agilidad y Ciclón",   "Portraits/SPLASH_Hero_Wind",      new Color(0.24f, 0.94f, 0.56f)),
            ("PIRATA DE RAYO",   "Dominio Tormenta · Relámpago y Trueno",   "Portraits/SPLASH_Hero_Lightning", new Color(0.46f, 0.66f, 1.00f)),
        };

        public static PirateCoopLobbyUI Show()
        {
            if (Instance != null)
            {
                Instance.gameObject.SetActive(true);
                return Instance;
            }
            var go = new GameObject("Canvas_PirateCoopLobby", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PirateCoopLobbyUI>();
            Instance.BuildUI();
            return Instance;
        }

        public static void Hide()
        {
            if (Instance != null)
                Instance.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void BuildUI()
        {
            rootCanvas = GetComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 120;

            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var root = GetComponent<RectTransform>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Fullscreen deep obsidian maritime backdrop
            var bg = CreateImg("Fondo_Sala", root, new Color(0.03f, 0.05f, 0.09f, 0.96f));
            Stretch(bg.rectTransform);

            // Top Header Bar
            var header = CreateImg("Barra_Superior", root, new Color(0.06f, 0.09f, 0.15f, 0.98f));
            SetRect(header.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 112f));
            AddGoldBorder(header.gameObject);

            var title = CreateTxt("Titulo", header.rectTransform, font, "SALA DE ESPERA COOPERATIVA  ·  LA DESOBEDIENTE", 28, FontStyle.Bold, new Color(1f, 0.90f, 0.62f), TextAnchor.MiddleLeft);
            SetRect(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(46f, 12f), new Vector2(820f, 40f));

            statusText = CreateTxt("Estado", header.rectTransform, font, "Conectando con Photon Fusion 2...", 15, FontStyle.Normal, new Color(0.72f, 0.86f, 0.98f), TextAnchor.MiddleLeft);
            SetRect(statusText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(46f, -24f), new Vector2(820f, 26f));

            // Room Code Pill + Copy + Leave on Top-Right
            var codePill = CreateImg("Placa_Codigo", header.rectTransform, new Color(0.11f, 0.14f, 0.22f, 1f));
            SetRect(codePill.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-415f, 0f), new Vector2(240f, 56f));
            AddGoldBorder(codePill.gameObject);
            roomCodeText = CreateTxt("Txt_Codigo", codePill.rectTransform, font, "SALA: ------", 22, FontStyle.Bold, new Color(1f, 0.92f, 0.64f), TextAnchor.MiddleCenter);
            Stretch(roomCodeText.rectTransform);

            var copyBtn = CreateBtn("Btn_Copiar", header.rectTransform, font, "COPIAR CÓDIGO", new Color(0.18f, 0.34f, 0.48f, 1f), () =>
            {
                if (PirateSessionManager.Instance != null && !string.IsNullOrEmpty(PirateSessionManager.Instance.RoomCode))
                {
                    GUIUtility.systemCopyBuffer = PirateSessionManager.Instance.RoomCode;
                    copyFeedback = $"¡Código {PirateSessionManager.Instance.RoomCode} copiado al portapapeles!";
                    copyFeedbackUntil = Time.unscaledTime + 2.8f;
                }
            });
            SetRect(copyBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-218f, 0f), new Vector2(184f, 52f));

            var leaveBtn = CreateBtn("Btn_Salir", header.rectTransform, font, "SALIR DE SALA", new Color(0.45f, 0.14f, 0.14f, 1f), () =>
            {
                PirateSessionManager.Instance?.LeaveWaitingRoom();
            });
            SetRect(leaveBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-32f, 0f), new Vector2(174f, 52f));

            // LEFT/CENTER PANEL: 2x2 Elemental Pirate Selection Cards (with real Splash Art portraits!)
            var leftHdr = CreateTxt("Sub_Personajes", root, font, "ELIGE TU PIRATA ELEMENTAL", 20, FontStyle.Bold, new Color(0.98f, 0.88f, 0.60f), TextAnchor.MiddleLeft);
            SetRect(leftHdr.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -138f), new Vector2(600f, 34f));

            float cardW = 560f, cardH = 318f, gapX = 28f, gapY = 24f;
            float startX = 56f, startY = -186f;
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                int col = i % 2;
                int row = i / 2;
                float cx = startX + col * (cardW + gapX);
                float cy = startY - row * (cardH + gapY);

                var cardGo = new GameObject($"Card_Pirata_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                cardGo.transform.SetParent(root, false);
                var cardRt = cardGo.GetComponent<RectTransform>();
                SetRect(cardRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(cx, cy), new Vector2(cardW, cardH));
                var borderImg = cardGo.GetComponent<Image>();
                borderImg.color = new Color(0.18f, 0.22f, 0.30f, 1f);
                cardBorders[i] = borderImg;

                // Portrait Splash Art inside card
                var art = CreateImg("Splash_Art", cardRt, Color.white);
                art.rectTransform.anchorMin = Vector2.zero; art.rectTransform.anchorMax = Vector2.one;
                art.rectTransform.offsetMin = new Vector2(5f, 5f); art.rectTransform.offsetMax = new Vector2(-5f, -5f);
                var tex = Resources.Load<Texture2D>(Heroes[i].resPath);
                if (tex != null)
                {
                    art.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                    art.preserveAspect = false;
                }
                else
                {
                    art.color = Color.Lerp(Heroes[i].accent, Color.black, 0.55f);
                }

                // Bottom dark gradient caption strip
                var cap = CreateImg("Caption", art.rectTransform, new Color(0.03f, 0.05f, 0.08f, 0.84f));
                SetRect(cap.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 76f));

                var hName = CreateTxt("Nombre", cap.rectTransform, font, Heroes[i].name, 20, FontStyle.Bold, Heroes[i].accent, TextAnchor.MiddleLeft);
                SetRect(hName.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(18f, -8f), new Vector2(-36f, 30f));

                var hRole = CreateTxt("Rol", cap.rectTransform, font, Heroes[i].role, 13, FontStyle.Normal, new Color(0.88f, 0.90f, 0.94f), TextAnchor.MiddleLeft);
                SetRect(hRole.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(18f, 10f), new Vector2(-36f, 24f));

                var tag = CreateTxt("Seleccionado_Tag", art.rectTransform, font, "", 13, FontStyle.Bold, new Color(1f, 0.92f, 0.58f), TextAnchor.MiddleRight);
                SetRect(tag.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -12f), new Vector2(210f, 26f));
                cardTags[i] = tag;

                var btn = cardGo.GetComponent<Button>();
                btn.targetGraphic = borderImg;
                btn.onClick.AddListener(() => SelectHero(idx));
            }

            // RIGHT PANEL: Crew Roster + Player Name Input
            var rosterPanel = CreateImg("Panel_Tripulacion", root, new Color(0.06f, 0.09f, 0.14f, 0.96f));
            SetRect(rosterPanel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-46f, -186f), new Vector2(610f, 660f));
            AddGoldBorder(rosterPanel.gameObject);

            crewHeaderText = CreateTxt("Titulo_Tripulacion", rosterPanel.rectTransform, font, "TRIPULACIÓN EN SALA (1 / 4)", 20, FontStyle.Bold, new Color(1f, 0.90f, 0.62f), TextAnchor.MiddleLeft);
            SetRect(crewHeaderText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(26f, -20f), new Vector2(-52f, 34f));

            // Player Name input row
            var nameLbl = CreateTxt("Lbl_Nombre", rosterPanel.rectTransform, font, "Tu Nombre Pirata:", 14, FontStyle.Bold, new Color(0.80f, 0.86f, 0.94f), TextAnchor.MiddleLeft);
            SetRect(nameLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -68f), new Vector2(160f, 34f));

            var inpBg = CreateImg("Input_Nombre", rosterPanel.rectTransform, new Color(0.11f, 0.15f, 0.22f, 1f));
            SetRect(inpBg.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(188f, -68f), new Vector2(-214f, 36f));
            AddGoldBorder(inpBg.gameObject);
            var inpTxt = CreateTxt("Text", inpBg.rectTransform, font, PirateSessionManager.LocalPlayerName, 16, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            inpTxt.rectTransform.anchorMin = Vector2.zero; inpTxt.rectTransform.anchorMax = Vector2.one;
            inpTxt.rectTransform.offsetMin = new Vector2(10f, 2f); inpTxt.rectTransform.offsetMax = new Vector2(-10f, -2f);
            playerNameInput = inpBg.gameObject.AddComponent<InputField>();
            playerNameInput.textComponent = inpTxt;
            playerNameInput.characterLimit = 20;
            playerNameInput.text = PirateSessionManager.LocalPlayerName;
            playerNameInput.onEndEdit.AddListener(val =>
            {
                string clean = string.IsNullOrWhiteSpace(val) ? "Pirata" : val.Trim();
                PirateSessionManager.LocalPlayerName = clean;
                if (PirateLobbyPlayer.Local != null && PirateLobbyPlayer.Local.Object != null && PirateLobbyPlayer.Local.Object.HasStateAuthority)
                    PirateLobbyPlayer.Local.PlayerName = clean;
            });

            // 4 Crew Slots
            for (int r = 0; r < 4; r++)
            {
                var rowBg = CreateImg($"Slot_Jugador_{r}", rosterPanel.rectTransform, new Color(0.09f, 0.13f, 0.20f, 0.96f));
                SetRect(rowBg.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -126f - r * 124f), new Vector2(-52f, 108f));
                AddGoldBorder(rowBg.gameObject);
                rosterRows[r] = rowBg.gameObject;

                rosterNames[r] = CreateTxt("Nombre", rowBg.rectTransform, font, "Espacio libre...", 19, FontStyle.Bold, new Color(0.95f, 0.94f, 0.88f), TextAnchor.MiddleLeft);
                SetRect(rosterNames[r].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(20f, -14f), new Vector2(-180f, 32f));

                rosterElems[r] = CreateTxt("Elemento", rowBg.rectTransform, font, "Esperando tripulante", 14, FontStyle.Normal, new Color(0.68f, 0.78f, 0.88f), TextAnchor.MiddleLeft);
                SetRect(rosterElems[r].rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(20f, 18f), new Vector2(-180f, 26f));

                var pill = CreateImg("Estado_Listo", rowBg.rectTransform, new Color(0.28f, 0.22f, 0.12f, 1f));
                SetRect(pill.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(142f, 40f));
                rosterReadyBgs[r] = pill;

                rosterReadyTexts[r] = CreateTxt("Txt_Listo", pill.rectTransform, font, "ESPERANDO", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                Stretch(rosterReadyTexts[r].rectTransform);
            }

            // Bottom Action Bar: [ESTOY LISTO] + [INICIAR PARTIDA (Solo Capitán)]
            var footer = CreateImg("Barra_Inferior", root, new Color(0.06f, 0.09f, 0.15f, 0.98f));
            SetRect(footer.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 114f));
            AddGoldBorder(footer.gameObject);

            readyButton = CreateBtn("Btn_Listo", footer.rectTransform, font, "MARCAR COMO LISTO", new Color(0.16f, 0.44f, 0.26f, 1f), () =>
            {
                PirateLobbyPlayer.Local?.ToggleReady();
            });
            readyBtnBg = readyButton.GetComponent<Image>();
            readyBtnLabel = readyButton.GetComponentInChildren<Text>();
            SetRect(readyButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-210f, 0f), new Vector2(360f, 64f));

            startButton = CreateBtn("Btn_IniciarPartida", footer.rectTransform, font, "INICIAR PARTIDA", new Color(0.68f, 0.48f, 0.14f, 1f), () =>
            {
                PirateLobbyPlayer.Local?.TriggerStartMatch();
            });
            startBtnBg = startButton.GetComponent<Image>();
            startBtnLabel = startButton.GetComponentInChildren<Text>();
            SetRect(startButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(210f, 0f), new Vector2(380f, 64f));
        }

        private void SelectHero(int index)
        {
            if (PirateSessionManager.Instance)
                PirateSessionManager.Instance.SelectedCharacterIndex = index;
            if (PirateLobbyPlayer.Local != null)
                PirateLobbyPlayer.Local.SetCharacter(index);
        }

        private void Update()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            var session = PirateSessionManager.Instance;
            if (session == null) return;

            if (roomCodeText) roomCodeText.text = $"SALA: {session.RoomCode}";
            if (statusText)
            {
                statusText.text = (!string.IsNullOrEmpty(copyFeedback) && Time.unscaledTime < copyFeedbackUntil)
                    ? copyFeedback
                    : session.ConnectionStatus;
            }

            // Refresh 4 character cards highlight
            int myChar = PirateLobbyPlayer.Local != null ? PirateLobbyPlayer.Local.SelectedCharacter : session.SelectedCharacterIndex;
            for (int i = 0; i < 4; i++)
            {
                bool sel = i == myChar;
                cardBorders[i].color = sel ? new Color(1.00f, 0.84f, 0.34f, 1f) : new Color(0.18f, 0.22f, 0.30f, 1f);
                cardTags[i].text = sel ? "★ TU SELECCIÓN" : "";
            }

            // Refresh Crew Roster from live networked PirateLobbyPlayer.All
            var players = PirateLobbyPlayer.All;
            int count = players.Count;
            if (crewHeaderText) crewHeaderText.text = $"TRIPULACIÓN EN SALA ({count} / 4)";

            bool allReady = count > 0;
            for (int r = 0; r < 4; r++)
            {
                if (r < count && players[r] != null && players[r].Object != null && players[r].Object.IsValid)
                {
                    var p = players[r];
                    int cIdx = Mathf.Clamp(p.SelectedCharacter, 0, 3);
                    string crown = p.IsHostCreator ? "★ CAPITÁN  ·  " : "";
                    string pName = string.IsNullOrEmpty(p.PlayerName.Value) ? "Pirata" : p.PlayerName.Value;
                    rosterNames[r].text = crown + pName;
                    rosterElems[r].text = Heroes[cIdx].name;
                    rosterElems[r].color = Heroes[cIdx].accent;

                    bool rdy = p.IsReady;
                    if (!rdy) allReady = false;
                    rosterReadyBgs[r].color = rdy ? new Color(0.14f, 0.52f, 0.28f, 1f) : new Color(0.42f, 0.28f, 0.10f, 1f);
                    rosterReadyTexts[r].text = rdy ? "✓ LISTO" : "ESPERANDO";
                }
                else
                {
                    rosterNames[r].text = "Espacio disponible...";
                    rosterElems[r].text = "Comparte el código de sala para invitar";
                    rosterElems[r].color = new Color(0.50f, 0.58f, 0.68f);
                    rosterReadyBgs[r].color = new Color(0.12f, 0.15f, 0.20f, 0.8f);
                    rosterReadyTexts[r].text = "LIBRE";
                }
            }

            // Ready toggle button state
            bool myReady = PirateLobbyPlayer.Local != null && PirateLobbyPlayer.Local.IsReady;
            readyButton.interactable = PirateLobbyPlayer.Local != null;
            readyBtnBg.color = myReady ? new Color(0.52f, 0.34f, 0.12f, 1f) : new Color(0.16f, 0.50f, 0.28f, 1f);
            readyBtnLabel.text = myReady ? "CANCELAR LISTO" : "✓ ESTOY LISTO";

            // Start button: ONLY Host/Creator can press, and ONLY when ALL connected players are READY!
            bool isHost = PirateLobbyPlayer.Local != null && PirateLobbyPlayer.Local.IsHostCreator;
            bool canStart = isHost && allReady && session.IsConnected;
            startButton.interactable = canStart;
            startBtnBg.color = canStart ? new Color(0.78f, 0.56f, 0.16f, 1f) : new Color(0.18f, 0.20f, 0.24f, 0.9f);
            startBtnLabel.text = !isHost
                ? "ESPERANDO AL CAPITÁN..."
                : (allReady ? "INICIAR PARTIDA  →" : "TODOS DEBEN ESTAR LISTOS");
        }

        private static Image CreateImg(string name, Transform parent, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = col;
            return img;
        }

        private static Text CreateTxt(string name, Transform parent, Font font, string text, int size, FontStyle style, Color col, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.fontStyle = style; t.color = col; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.7f);
            sh.effectDistance = new Vector2(1.2f, -1.2f);
            return t;
        }

        private static Button CreateBtn(string name, Transform parent, Font font, string label, Color bg, UnityEngine.Events.UnityAction onClick)
        {
            var img = CreateImg(name, parent, bg);
            AddGoldBorder(img.gameObject);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            var txt = CreateTxt("Label", img.rectTransform, font, label, 16, FontStyle.Bold, new Color(1f, 0.96f, 0.86f), TextAnchor.MiddleCenter);
            Stretch(txt.rectTransform);
            return btn;
        }

        private static void AddGoldBorder(GameObject go)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = new Color(0.86f, 0.68f, 0.30f, 0.78f);
            o.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static void SetRect(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 piv, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = piv;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }
    }
}
