using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using PirateLegends.Player;
using PirateLegends.Frostbound;

namespace PirateLegends.UI
{
    /// <summary>
    /// AAA Elemental Skill Tree & Sparks UI (GDD v6.0 Section 7).
    /// - 4 distinct elemental themes (Fire, Ice, Wind, Lightning): unique background, unique forged node frame, crest & icons.
    /// - 12 nodes per power (3 branches x 4 tiers: Unlock -> Mejora I -> Mejora II -> Mejora III).
    /// - Branch 1 Unlock is FREE; Branch 2 & 3 Unlock = 2 sparks; I = 1, II = 2, III = 3 (total 22).
    /// - Free Reset button refunds all spent sparks cleanly.
    /// - Press [K] in gameplay to toggle open/closed (auto-detects active player's element!).
    /// </summary>
    public sealed class PirateSkillTreeUI : MonoBehaviour
    {
        public static PirateSkillTreeUI Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.panelVisible;

        [Serializable]
        public sealed class BranchMeta
        {
            public string abilityName;
            public string statKind; // e.g. "Daño", "Alcance", "Duración"
            public string baseDescription;
            public Sprite icon;
        }

        [Serializable]
        public sealed class TreeElementTheme
        {
            public PirateElement element;
            public string treeTitle;
            public string treeSubtitle;
            public Color primaryGlow;
            public Color secondaryGlow;
            public Sprite backgroundSprite;
            public Sprite nodeFrameSprite;
            public Sprite crestSprite;
            public BranchMeta[] branches = new BranchMeta[3];
        }

        [Header("4 Elemental Tree Themes")]
        [SerializeField] private TreeElementTheme[] themes = new TreeElementTheme[4];

        [Header("Root & Background")]
        [SerializeField] private CanvasGroup rootGroup;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image crestImage;
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text sparksCounterText;
        [SerializeField] private Image headerAccentLine;

        [Header("Element Tabs (0=Fire, 1=Ice, 2=Wind, 3=Lightning)")]
        [SerializeField] private Image[] tabHighlights = new Image[4];

        [Header("3 Branches x 4 Nodes (Flattened 12: branch*4 + tier)")]
        [SerializeField] private Text[] branchHeaderTexts = new Text[3];
        [SerializeField] private Image[] nodeFrameImages = new Image[12];
        [SerializeField] private Image[] nodeIconImages = new Image[12];
        [SerializeField] private Image[] nodeGlowImages = new Image[12];
        [SerializeField] private Text[] nodeBadgeTexts = new Text[12];
        [SerializeField] private RectTransform[] nodeRects = new RectTransform[12];
        [SerializeField] private Image[] connectorLines = new Image[9]; // 3 branches x 3 links

        [Header("Right Inspector Panel")]
        [SerializeField] private Image inspectorFrameImage;
        [SerializeField] private Image inspectorIconImage;
        [SerializeField] private Text inspectorTitleText;
        [SerializeField] private Text inspectorTierText;
        [SerializeField] private Text inspectorDescText;
        [SerializeField] private Text inspectorCostText;
        [SerializeField] private Button unlockButton;
        [SerializeField] private Text unlockButtonText;

        // Per-element unlock state: [4 elements][12 nodes]
        private readonly bool[,] unlocked = new bool[4, 12];
        private int availableSparks = 12; // Generous test/campaign balance (max tree = 22)
        private PirateElement activeElement = PirateElement.Fire;
        private int selectedNodeIndex; // 0..11
        private bool panelVisible;

        private AudioSource uiAudio;
        private AudioClip unlockClip;
        private AudioClip resetClip;
        private AudioClip switchClip;

        private static readonly int[] TierCosts = { 2, 1, 2, 3 }; // Branch 0 tier 0 is 0 (FREE)
        private static readonly string[] TierLabels = { "DESBLOQUEAR", "MEJORA I", "MEJORA II", "MEJORA III" };
        private static readonly string[] TierBonuses = { "Activa la habilidad en combate", "+18% ", "+38% ", "+65% " };

        public void ConfigureReferences(
            TreeElementTheme[] elemThemes,
            CanvasGroup grp, Image bg, Image crest, Text title, Text sub, Text sparksTxt, Image headLine,
            Image[] tabHighs, Text[] bHeaders,
            Image[] nFrames, Image[] nIcons, Image[] nGlows, Text[] nBadges, RectTransform[] nRects, Image[] links,
            Image inspFrame, Image inspIcon, Text inspTitle, Text inspTier, Text inspDesc, Text inspCost,
            Button unlBtn, Text unlBtnTxt)
        {
            themes = elemThemes;
            rootGroup = grp; backgroundImage = bg; crestImage = crest;
            titleText = title; subtitleText = sub; sparksCounterText = sparksTxt; headerAccentLine = headLine;
            tabHighlights = tabHighs; branchHeaderTexts = bHeaders;
            nodeFrameImages = nFrames; nodeIconImages = nIcons; nodeGlowImages = nGlows;
            nodeBadgeTexts = nBadges; nodeRects = nRects; connectorLines = links;
            inspectorFrameImage = inspFrame; inspectorIconImage = inspIcon;
            inspectorTitleText = inspTitle; inspectorTierText = inspTier;
            inspectorDescText = inspDesc; inspectorCostText = inspCost;
            unlockButton = unlBtn; unlockButtonText = unlBtnTxt;
        }

        private void Awake()
        {
            Instance = this;
            uiAudio = gameObject.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false;
            uiAudio.spatialBlend = 0f;
            unlockClip = Resources.Load<AudioClip>("Audio/UI/SFX_UI_SparkUnlock");
            resetClip  = Resources.Load<AudioClip>("Audio/UI/SFX_UI_TreeReset");
            switchClip = Resources.Load<AudioClip>("Audio/UI/SFX_UI_ElementSwitch");

            // GDD Rule: Ability 1 (node 0) starts FREE & unlocked for every element!
            for (int e = 0; e < 4; e++) unlocked[e, 0] = true;

            SetVisible(false, instant: true);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (keys != null && keys.kKey.wasPressedThisFrame)
            {
                // Don't open if character selector menu is currently visible
                var sel = FindAnyObjectByType<TestCharacterSelector>();
                if (sel == null || !sel.MenuVisible)
                    ToggleOpen();
            }
            if (panelVisible && keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                SetVisible(false, instant: false);
            }

            if (rootGroup)
            {
                float target = panelVisible ? 1f : 0f;
                rootGroup.alpha = Mathf.MoveTowards(rootGroup.alpha, target, Time.unscaledDeltaTime * 7f);
                rootGroup.interactable = panelVisible;
                rootGroup.blocksRaycasts = panelVisible;
            }

            if (!panelVisible) return;

            // Gentle alive pulse on purchasable nodes
            float pulse = 0.72f + Mathf.Sin(Time.unscaledTime * 3.4f) * 0.28f;
            var theme = GetTheme(activeElement);
            if (theme == null) return;

            for (int i = 0; i < 12; i++)
            {
                if (nodeGlowImages == null || i >= nodeGlowImages.Length || !nodeGlowImages[i]) continue;
                bool isUnl = unlocked[(int)activeElement, i];
                bool canBuy = CanUnlockNode(activeElement, i);
                bool isSel = (i == selectedNodeIndex);

                if (isUnl)
                    nodeGlowImages[i].color = new Color(theme.primaryGlow.r, theme.primaryGlow.g, theme.primaryGlow.b, isSel ? 0.95f : 0.62f);
                else if (canBuy)
                    nodeGlowImages[i].color = new Color(theme.secondaryGlow.r, theme.secondaryGlow.g, theme.secondaryGlow.b, 0.55f * pulse);
                else
                    nodeGlowImages[i].color = new Color(0f, 0f, 0f, 0f);

                if (nodeRects != null && i < nodeRects.Length && nodeRects[i])
                    nodeRects[i].localScale = Vector3.one * (isSel ? 1.09f : 1.0f);
            }
        }

        public void ToggleOpen()
        {
            SetVisible(!panelVisible, instant: false);
        }

        public void OpenForActivePlayer()
        {
            DetectActivePlayerElement();
            SetVisible(true, instant: false);
        }

        public void CloseTree()
        {
            SetVisible(false, instant: false);
        }

        private void SetVisible(bool show, bool instant)
        {
            panelVisible = show;
            if (show)
            {
                DetectActivePlayerElement();
                ApplyThemeAndRefresh(playSound: false);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (!instant && PlayerHealth.Active != null)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            if (instant && rootGroup)
            {
                rootGroup.alpha = show ? 1f : 0f;
                rootGroup.interactable = show;
                rootGroup.blocksRaycasts = show;
            }
        }

        private void DetectActivePlayerElement()
        {
            var ph = PlayerHealth.Active;
            if (!ph) return;
            var root = ph.transform;
            if (root.GetComponentInChildren<FrostboundAbilities>(true)) activeElement = PirateElement.Ice;
            else if (root.GetComponentInChildren<WindAbilities>(true)) activeElement = PirateElement.Wind;
            else if (root.GetComponentInChildren<LightningAbilities>(true)) activeElement = PirateElement.Lightning;
            else
            {
                var eb = root.GetComponent<ElementalBasicAttack>();
                activeElement = eb ? eb.Element : PirateElement.Fire;
            }
        }

        public void SelectElementTab(int elemIdx)
        {
            activeElement = (PirateElement)Mathf.Clamp(elemIdx, 0, 3);
            selectedNodeIndex = 0;
            ApplyThemeAndRefresh(playSound: true);
        }

        public void SelectNode(int nodeIdx)
        {
            selectedNodeIndex = Mathf.Clamp(nodeIdx, 0, 11);
            RefreshInspector();
            if (switchClip && uiAudio) uiAudio.PlayOneShot(switchClip, 0.45f);
        }

        public void UnlockSelectedNode()
        {
            int e = (int)activeElement;
            int idx = selectedNodeIndex;
            if (unlocked[e, idx] || !CanUnlockNode(activeElement, idx)) return;
            int cost = GetNodeCost(idx);
            if (availableSparks < cost) return;

            availableSparks -= cost;
            unlocked[e, idx] = true;
            if (unlockClip && uiAudio) uiAudio.PlayOneShot(unlockClip, 0.85f);
            ApplyThemeAndRefresh(playSound: false);
        }

        public void ResetCurrentTreeFree()
        {
            int e = (int)activeElement;
            int refunded = 0;
            for (int i = 1; i < 12; i++)
            {
                if (unlocked[e, i])
                {
                    unlocked[e, i] = false;
                    refunded += GetNodeCost(i);
                }
            }
            unlocked[e, 0] = true;
            availableSparks += refunded;
            if (resetClip && uiAudio) uiAudio.PlayOneShot(resetClip, 0.78f);
            ApplyThemeAndRefresh(playSound: false);
        }

        public void AddTestSparks()
        {
            availableSparks = Mathf.Min(22, availableSparks + 3);
            if (switchClip && uiAudio) uiAudio.PlayOneShot(switchClip, 0.55f);
            ApplyThemeAndRefresh(playSound: false);
        }

        private int GetNodeCost(int nodeIdx)
        {
            if (nodeIdx == 0) return 0; // Ability 1 starter is FREE!
            int tier = nodeIdx % 4;
            return TierCosts[tier];
        }

        private bool CanUnlockNode(PirateElement elem, int nodeIdx)
        {
            int e = (int)elem;
            if (unlocked[e, nodeIdx]) return false;
            int tier = nodeIdx % 4;
            if (tier == 0) return true; // Branch 2 or 3 base unlock available anytime
            return unlocked[e, nodeIdx - 1]; // Must buy I -> II -> III in order!
        }

        private void ApplyThemeAndRefresh(bool playSound)
        {
            var theme = GetTheme(activeElement);
            if (theme == null) return;

            if (backgroundImage && theme.backgroundSprite) backgroundImage.sprite = theme.backgroundSprite;
            if (crestImage && theme.crestSprite) crestImage.sprite = theme.crestSprite;
            if (titleText) titleText.text = theme.treeTitle;
            if (subtitleText) { subtitleText.text = theme.treeSubtitle; subtitleText.color = Color.Lerp(theme.primaryGlow, Color.white, 0.35f); }
            if (headerAccentLine) headerAccentLine.color = theme.primaryGlow;
            if (sparksCounterText) sparksCounterText.text = $"{availableSparks}";

            if (tabHighlights != null)
                for (int i = 0; i < tabHighlights.Length; i++)
                    if (tabHighlights[i])
                    {
                        tabHighlights[i].enabled = (i == (int)activeElement);
                        tabHighlights[i].color = theme.primaryGlow;
                    }

            int e = (int)activeElement;
            for (int b = 0; b < 3; b++)
            {
                var br = (theme.branches != null && b < theme.branches.Length) ? theme.branches[b] : null;
                if (branchHeaderTexts != null && b < branchHeaderTexts.Length && branchHeaderTexts[b] && br != null)
                {
                    branchHeaderTexts[b].text = $"[{b + 1}] {br.abilityName.ToUpperInvariant()}";
                    branchHeaderTexts[b].color = Color.Lerp(theme.primaryGlow, Color.white, 0.45f);
                }

                for (int t = 0; t < 4; t++)
                {
                    int idx = b * 4 + t;
                    bool isUnl = unlocked[e, idx];
                    bool canBuy = CanUnlockNode(activeElement, idx);

                    if (nodeFrameImages != null && idx < nodeFrameImages.Length && nodeFrameImages[idx])
                    {
                        if (theme.nodeFrameSprite) nodeFrameImages[idx].sprite = theme.nodeFrameSprite;
                        nodeFrameImages[idx].color = isUnl ? Color.white : canBuy ? new Color(0.82f, 0.82f, 0.85f, 0.95f) : new Color(0.40f, 0.42f, 0.46f, 0.82f);
                    }
                    if (nodeIconImages != null && idx < nodeIconImages.Length && nodeIconImages[idx])
                    {
                        if (br != null && br.icon) nodeIconImages[idx].sprite = br.icon;
                        nodeIconImages[idx].color = isUnl ? Color.white : canBuy ? new Color(0.75f, 0.78f, 0.82f, 0.92f) : new Color(0.28f, 0.30f, 0.34f, 0.85f);
                    }
                    if (nodeBadgeTexts != null && idx < nodeBadgeTexts.Length && nodeBadgeTexts[idx])
                    {
                        string roman = t == 0 ? "★" : t == 1 ? "I" : t == 2 ? "II" : "III";
                        nodeBadgeTexts[idx].text = roman;
                        nodeBadgeTexts[idx].color = isUnl ? new Color(1f, 0.92f, 0.55f) : new Color(0.72f, 0.75f, 0.80f);
                    }

                    if (t < 3 && connectorLines != null)
                    {
                        int linkIdx = b * 3 + t;
                        if (linkIdx < connectorLines.Length && connectorLines[linkIdx])
                        {
                            bool lit = unlocked[e, idx] && unlocked[e, idx + 1];
                            connectorLines[linkIdx].color = lit
                                ? new Color(theme.primaryGlow.r, theme.primaryGlow.g, theme.primaryGlow.b, 0.95f)
                                : new Color(0.32f, 0.34f, 0.40f, 0.55f);
                        }
                    }
                }
            }

            RefreshInspector();
            if (playSound && switchClip && uiAudio) uiAudio.PlayOneShot(switchClip, 0.65f);
        }

        private void RefreshInspector()
        {
            var theme = GetTheme(activeElement);
            if (theme == null) return;
            int b = selectedNodeIndex / 4;
            int t = selectedNodeIndex % 4;
            var br = (theme.branches != null && b < theme.branches.Length) ? theme.branches[b] : null;
            bool isUnl = unlocked[(int)activeElement, selectedNodeIndex];
            bool canBuy = CanUnlockNode(activeElement, selectedNodeIndex);
            int cost = GetNodeCost(selectedNodeIndex);

            if (inspectorFrameImage && theme.nodeFrameSprite) inspectorFrameImage.sprite = theme.nodeFrameSprite;
            if (inspectorIconImage && br != null && br.icon) inspectorIconImage.sprite = br.icon;
            if (inspectorTitleText && br != null) inspectorTitleText.text = br.abilityName.ToUpperInvariant();
            if (inspectorTierText)
            {
                inspectorTierText.text = $"RAMA {b + 1}  ·  {TierLabels[t]}";
                inspectorTierText.color = Color.Lerp(theme.primaryGlow, Color.white, 0.32f);
            }
            if (inspectorDescText && br != null)
            {
                string bonus = t == 0 ? br.baseDescription : $"{TierBonuses[t]}{br.statKind} en {br.abilityName}.\n\n{br.baseDescription}";
                inspectorDescText.text = bonus;
            }
            if (inspectorCostText)
                inspectorCostText.text = isUnl ? "ESTADO: DESBLOQUEADO" : cost == 0 ? "COSTE: GRATIS" : $"COSTE: {cost} CHISPA(S)";

            if (unlockButton && unlockButtonText)
            {
                if (isUnl)
                {
                    unlockButton.interactable = false;
                    unlockButtonText.text = "YA DESBLOQUEADO";
                }
                else if (!canBuy)
                {
                    unlockButton.interactable = false;
                    unlockButtonText.text = "REQUIERE NODO ANTERIOR";
                }
                else if (availableSparks < cost)
                {
                    unlockButton.interactable = false;
                    unlockButtonText.text = $"FALTAN CHISPAS ({cost})";
                }
                else
                {
                    unlockButton.interactable = true;
                    unlockButtonText.text = $"DESBLOQUEAR ({cost} CHISPAS)";
                }
            }
        }

        private TreeElementTheme GetTheme(PirateElement elem)
        {
            if (themes == null) return null;
            for (int i = 0; i < themes.Length; i++)
                if (themes[i] != null && themes[i].element == elem) return themes[i];
            return themes.Length > 0 ? themes[0] : null;
        }
    }
}
