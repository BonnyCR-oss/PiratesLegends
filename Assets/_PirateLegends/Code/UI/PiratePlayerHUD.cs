using System;
using UnityEngine;
using UnityEngine.UI;
using PirateLegends.Player;
using PirateLegends.Frostbound;

namespace PirateLegends.UI
{
    /// <summary>
    /// AAA Elemental Player HUD for Pirate Legends 3D.
    /// Dynamically transforms its crest, 3 ability icons, names, glowing trim, health sheen,
    /// charge bar, and combat feedback to match the active pirate's element (Fire, Ice, Wind, Lightning).
    /// Works BOTH in live gameplay (auto-binding PlayerHealth & abilities) AND in SCN_InterfaceTest showcase mode!
    /// </summary>
    public sealed class PiratePlayerHUD : MonoBehaviour
    {
        public static bool IsActiveInScene { get; private set; }
        [Serializable]
        public sealed class ElementTheme
        {
            public PirateElement element;
            public string title;
            public string subtitle;
            public Color primaryGlow;
            public Color secondaryGlow;
            public Color healthFill;
            public Color panelTint;
            public Sprite crestIcon;
            public Sprite[] abilityIcons = new Sprite[3];
            public string[] abilityNames = new string[3];
            public float[] previewCooldowns = { 5f, 8f, 12f };
        }

        [Header("Elemental Themes (0=Fire, 1=Ice, 2=Wind, 3=Lightning)")]
        [SerializeField] private ElementTheme[] themes = new ElementTheme[4];

        [Header("Health & Crest Panel (Bottom-Left)")]
        [SerializeField] private Image crestImage;
        [SerializeField] private Image crestRingGlow;
        [SerializeField] private Image healthPanelFrame;
        [SerializeField] private Image healthFillImage;
        [SerializeField] private Image healthTrailImage;
        [SerializeField] private Text captainTitleText;
        [SerializeField] private Text elementSubtitleText;
        [SerializeField] private Text healthValueText;
        [SerializeField] private Image blockBadgeImage;

        [Header("Ability Dock (Bottom-Center)")]
        [SerializeField] private Image dockAccentLine;
        [SerializeField] private Image[] abilityIconImages = new Image[3];
        [SerializeField] private Image[] abilityFrameGlows = new Image[3];
        [SerializeField] private Image[] abilityCooldownVeils = new Image[3];
        [SerializeField] private Text[] abilityNameTexts = new Text[3];
        [SerializeField] private Text[] abilityCooldownTexts = new Text[3];
        [SerializeField] private RectTransform[] abilityCardRects = new RectTransform[3];

        [Header("Ability 3 Charge Bar")]
        [SerializeField] private CanvasGroup chargeBarGroup;
        [SerializeField] private Image chargeBarFill;
        [SerializeField] private Text chargeBarLabel;

        [Header("Weapon & Resources")]
        [SerializeField] private Text weaponModeText;
        [SerializeField] private Image weaponAccentLine;
        [SerializeField] private Text objectiveTitleText;
        [SerializeField] private Text objectiveDetailText;
        [SerializeField] private Text resourcesText;
        [SerializeField] private Image objectiveAccentLine;

        [Header("Center Reticle, Contextual Prompt & Vignette")]
        [SerializeField] private CanvasGroup reticleGroup;
        [SerializeField] private Image reticleRing;
        [SerializeField] private CanvasGroup promptGroup;
        [SerializeField] private Text promptText;
        [SerializeField] private Image damageVignette;

        [Header("Showcase Bar (Only active in SCN_InterfaceTest when no live player exists)")]
        [SerializeField] private GameObject showcaseBarRoot;
        [SerializeField] private Button[] showcaseElementButtons = new Button[4];
        [SerializeField] private Image[] showcaseElementHighlights = new Image[4];

        private PirateElement currentElement = PirateElement.Fire;
        private Color currentGlow = new Color(1f, 0.48f, 0.14f);
        private Color targetGlow = new Color(1f, 0.48f, 0.14f);
        private Color currentHealthColor = new Color(0.92f, 0.24f, 0.16f);
        private Color targetHealthColor = new Color(0.92f, 0.24f, 0.16f);

        private float displayedHp = 180f;
        private float trailHp = 180f;
        private float maxHp = 180f;
        private float damageVignetteAlpha;
        private bool isBlocking;

        // Preview / live cooldowns & charge
        private readonly float[] cdRemaining = new float[3];
        private readonly float[] cdMax = { 5f, 8f, 12f };
        private readonly float[] readyPulse = new float[3];
        private readonly bool[] wasOnCooldown = new bool[3];
        private float chargeProgress;
        private bool previewCharging;
        private float previewChargeDir = 1f;
        private bool weaponPistol;

        private PlayerHealth boundHealth;
        private FireBasicAttack boundFireBasic;
        private ElementalBasicAttack boundElemBasic;
        private FireAbility boundFire;
        private WindAbilities boundWind;
        private LightningAbilities boundLightning;
        private FrostboundAbilities boundIce;
        private TestCharacterSelector charSelector;
        private CanvasGroup rootCanvasGroup;
        private float nextBindScanTime;
        private float nextIslandScanTime;

        private AudioSource uiAudio;
        private AudioClip switchClip;
        private AudioClip readyClip;

        public void ConfigureReferences(
            ElementTheme[] elementThemes,
            Image crest, Image crestGlow, Image hpFrame, Image hpFill, Image hpTrail,
            Text titleTxt, Text subTxt, Text hpTxt, Image blockBadge,
            Image dockLine, Image[] abIcons, Image[] abGlows, Image[] abVeils, Text[] abNames, Text[] abCds, RectTransform[] abRects,
            CanvasGroup chgGroup, Image chgFill, Text chgLabel,
            Text wepTxt, Image wepLine, Text objTitle, Text objDetail, Text resTxt, Image objLine,
            CanvasGroup retGroup, Image retRing, CanvasGroup prmGroup, Text prmTxt, Image dmgVig,
            GameObject showcaseRoot, Button[] elemBtns, Image[] elemHighlights)
        {
            themes = elementThemes;
            crestImage = crest; crestRingGlow = crestGlow; healthPanelFrame = hpFrame;
            healthFillImage = hpFill; healthTrailImage = hpTrail;
            captainTitleText = titleTxt; elementSubtitleText = subTxt; healthValueText = hpTxt; blockBadgeImage = blockBadge;
            dockAccentLine = dockLine;
            abilityIconImages = abIcons; abilityFrameGlows = abGlows; abilityCooldownVeils = abVeils;
            abilityNameTexts = abNames; abilityCooldownTexts = abCds; abilityCardRects = abRects;
            chargeBarGroup = chgGroup; chargeBarFill = chgFill; chargeBarLabel = chgLabel;
            weaponModeText = wepTxt; weaponAccentLine = wepLine;
            objectiveTitleText = objTitle; objectiveDetailText = objDetail; resourcesText = resTxt; objectiveAccentLine = objLine;
            reticleGroup = retGroup; reticleRing = retRing; promptGroup = prmGroup; promptText = prmTxt; damageVignette = dmgVig;
            showcaseBarRoot = showcaseRoot; showcaseElementButtons = elemBtns; showcaseElementHighlights = elemHighlights;
        }

        private void Awake()
        {
            rootCanvasGroup = GetComponent<CanvasGroup>();
            uiAudio = gameObject.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false;
            uiAudio.spatialBlend = 0f;
            switchClip = Resources.Load<AudioClip>("Audio/UI/SFX_UI_ElementSwitch");
            readyClip = Resources.Load<AudioClip>("Audio/UI/SFX_UI_AbilityReady");
        }

        private void OnEnable()
        {
            IsActiveInScene = true;
            charSelector = FindAnyObjectByType<TestCharacterSelector>();
            TryBindLivePlayer();
            ApplyElementTheme(currentElement, playSound: false, instant: true);
            UpdateHealthVisuals(1f);
            UpdateAbilityVisuals(0f);
        }

        private void OnDisable()
        {
            IsActiveInScene = false;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            // Hide HUD cleanly while the Island Character Selector menu is visible
            if (charSelector == null) charSelector = FindAnyObjectByType<TestCharacterSelector>();
            bool hideForMenu = charSelector != null && charSelector.MenuVisible;
            if (rootCanvasGroup)
            {
                float targetAlpha = hideForMenu ? 0f : 1f;
                rootCanvasGroup.alpha = Mathf.MoveTowards(rootCanvasGroup.alpha, targetAlpha, dt * 6f);
                rootCanvasGroup.interactable = !hideForMenu;
                rootCanvasGroup.blocksRaycasts = !hideForMenu;
            }
            if (hideForMenu)
            {
                boundHealth = null;
                return;
            }

            if (Time.unscaledTime >= nextBindScanTime)
            {
                TryBindLivePlayer();
                nextBindScanTime = Time.unscaledTime + 0.35f;
            }

            bool liveMode = boundHealth != null && boundHealth.isActiveAndEnabled;
            if (showcaseBarRoot && showcaseBarRoot.activeSelf == liveMode)
                showcaseBarRoot.SetActive(!liveMode);

            if (liveMode)
            {
                PollLivePlayerState(dt);
                if (Time.unscaledTime >= nextIslandScanTime)
                {
                    UpdateNearestIslandHeader();
                    nextIslandScanTime = Time.unscaledTime + 1.5f;
                }
            }
            else
            {
                UpdatePreviewSimulation(dt);
            }

            // Smoothly interpolate elemental glow palette for ultra-fluid transitions
            currentGlow = Color.Lerp(currentGlow, targetGlow, Mathf.Clamp01(dt * 8f));
            currentHealthColor = Color.Lerp(currentHealthColor, targetHealthColor, Mathf.Clamp01(dt * 8f));
            ApplyDynamicGlowColors();

            UpdateHealthVisuals(dt);
            UpdateAbilityVisuals(dt);
            UpdateChargeBarVisuals(dt);
            UpdateVignette(dt);
        }

        private void TryBindLivePlayer()
        {
            var active = PlayerHealth.Active;
            if (!active)
            {
                // Fallback: find active enabled PlayerHealth
                foreach (var ph in FindObjectsByType<PlayerHealth>())
                    if (ph.isActiveAndEnabled && ph.CanBeTargeted) { active = ph; break; }
            }
            if (active == boundHealth && active != null) return;
            boundHealth = active;
            boundFireBasic = null; boundElemBasic = null;
            boundFire = null; boundWind = null; boundLightning = null; boundIce = null;
            if (!boundHealth) return;

            var root = boundHealth.transform;
            boundFireBasic = root.GetComponent<FireBasicAttack>();
            boundElemBasic = root.GetComponent<ElementalBasicAttack>();
            boundFire = root.GetComponentInChildren<FireAbility>(true);
            boundIce = root.GetComponentInChildren<FrostboundAbilities>(true);
            boundWind = root.GetComponentInChildren<WindAbilities>(true);
            boundLightning = root.GetComponentInChildren<LightningAbilities>(true);

            PirateElement detected = boundIce ? PirateElement.Ice
                : boundWind ? PirateElement.Wind
                : boundLightning ? PirateElement.Lightning
                : boundElemBasic ? boundElemBasic.Element
                : PirateElement.Fire;

            for (int i = 0; i < 3; i++) { cdRemaining[i] = 0f; wasOnCooldown[i] = false; }
            displayedHp = boundHealth.CurrentHealth;
            trailHp = displayedHp;
            maxHp = Mathf.Max(1f, boundHealth.MaxHealth);
            ApplyElementTheme(detected, playSound: false, instant: false);
        }

        private void PollLivePlayerState(float dt)
        {
            maxHp = Mathf.Max(1f, boundHealth.MaxHealth);
            float prevHp = displayedHp;
            displayedHp = boundHealth.CurrentHealth;
            if (displayedHp < prevHp - 0.5f) damageVignetteAlpha = Mathf.Max(damageVignetteAlpha, 0.58f);

            isBlocking = (boundFireBasic && boundFireBasic.IsBlocking) || (boundElemBasic && boundElemBasic.IsBlocking);
            bool pistol = (boundFireBasic && boundFireBasic.IsPistolEquipped) || (boundElemBasic && boundElemBasic.IsPistolEquipped);
            if (pistol != weaponPistol)
            {
                weaponPistol = pistol;
                if (weaponModeText) weaponModeText.text = weaponPistol ? "PISTOLA" : "ESPADA";
            }

            bool aiming = (boundFireBasic && boundFireBasic.IsAiming)
                || (boundElemBasic && boundElemBasic.IsAiming)
                || (boundIce && boundIce.IsAimingBow);
            SetAiming(aiming);

            // Poll live cooldowns & Ability 3 charge progress for the active element!
            float r1 = 0f, m1 = 5f, r2 = 0f, m2 = 8f, r3 = 0f, m3 = 12f;
            float chg = 0f;
            if (boundFire)
            {
                boundFire.GetHudCooldowns(out r1, out m1, out r2, out m2, out r3, out m3);
                chg = boundFire.Charge3Progress;
            }
            else if (boundIce)
            {
                boundIce.GetHudCooldowns(out r1, out m1, out r2, out m2, out r3, out m3);
                chg = boundIce.Charge3Progress;
            }
            else if (boundWind)
            {
                boundWind.GetHudCooldowns(out r1, out m1, out r2, out m2, out r3, out m3);
                chg = boundWind.Charge3Progress;
            }
            else if (boundLightning)
            {
                boundLightning.GetHudCooldowns(out r1, out m1, out r2, out m2, out r3, out m3);
                chg = boundLightning.Charge3Progress;
            }

            float[] rems = { r1, r2, r3 };
            float[] maxs = { m1, m2, m3 };
            for (int i = 0; i < 3; i++)
            {
                cdMax[i] = Mathf.Max(0.1f, maxs[i]);
                if (rems[i] > 0.05f) wasOnCooldown[i] = true;
                else if (wasOnCooldown[i])
                {
                    wasOnCooldown[i] = false;
                    readyPulse[i] = 1f;
                    if (readyClip && uiAudio) uiAudio.PlayOneShot(readyClip, 0.50f);
                }
                cdRemaining[i] = rems[i];
            }
            chargeProgress = chg;
        }

        private void UpdateNearestIslandHeader()
        {
            if (!boundHealth || !objectiveTitleText) return;
            Vector3 p = boundHealth.transform.position;
            string bestName = "MAR ABIERTO · ARCHIPIÉLAGO";
            float bestDist = 750f;
            (string objName, string display)[] islands =
            {
                ("Isla_Alba",        "ISLA DEL NÁUFRAGO"),
                ("Isla_Forjafuego",  "ISLA FORJAFUEGO"),
                ("Isla_Tormentaria", "ISLA TORMENTARIA"),
                ("Isla_Escarcha",    "ISLA ESCARCHA"),
                ("Isla_CoronaNegra", "ISLA CORONA NEGRA"),
            };
            foreach (var isl in islands)
            {
                var go = GameObject.Find(isl.objName);
                if (!go) continue;
                Vector3 center = go.transform.position;
                var terr = go.GetComponent<Terrain>();
                if (terr && terr.terrainData) center += terr.terrainData.size * 0.5f;
                float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(center.x, center.z));
                if (d < bestDist) { bestDist = d; bestName = isl.display; }
            }
            objectiveTitleText.text = bestName;
            if (objectiveDetailText)
                objectiveDetailText.text = bestDist < 750f ? "[K] Árbol de Chispas  ·  [ESC] Cambiar Pirata" : "Navegando  ·  [K] Árbol de Chispas";
        }

        private void UpdatePreviewSimulation(float dt)
        {
            // Gently recover health after preview damage so tester can click repeatedly
            if (displayedHp < maxHp)
                displayedHp = Mathf.MoveTowards(displayedHp, maxHp, 14f * dt);

            for (int i = 0; i < 3; i++)
            {
                if (cdRemaining[i] > 0f)
                {
                    wasOnCooldown[i] = true;
                    cdRemaining[i] = Mathf.Max(0f, cdRemaining[i] - dt);
                    if (cdRemaining[i] <= 0f && wasOnCooldown[i])
                    {
                        wasOnCooldown[i] = false;
                        readyPulse[i] = 1f;
                        if (readyClip && uiAudio) uiAudio.PlayOneShot(readyClip, 0.55f);
                    }
                }
            }

            if (previewCharging)
            {
                chargeProgress += dt * 0.65f * previewChargeDir;
                if (chargeProgress >= 1f)
                {
                    chargeProgress = 1f;
                    previewCharging = false;
                    TriggerPreviewCooldown(2);
                }
            }
            else if (chargeProgress > 0f)
            {
                chargeProgress = Mathf.MoveTowards(chargeProgress, 0f, dt * 3.5f);
            }
        }

        public void SelectElementIndex(int index)
        {
            int clamped = Mathf.Clamp(index, 0, 3);
            ApplyElementTheme((PirateElement)clamped, playSound: true, instant: false);
        }

        public void ApplyElementTheme(PirateElement elem, bool playSound, bool instant)
        {
            currentElement = elem;
            var theme = GetTheme(elem);
            if (theme == null) return;

            targetGlow = theme.primaryGlow;
            targetHealthColor = theme.healthFill;
            if (instant)
            {
                currentGlow = targetGlow;
                currentHealthColor = targetHealthColor;
            }

            if (crestImage && theme.crestIcon) crestImage.sprite = theme.crestIcon;
            if (captainTitleText) captainTitleText.text = theme.title;
            if (elementSubtitleText) elementSubtitleText.text = theme.subtitle;

            for (int i = 0; i < 3; i++)
            {
                if (abilityIconImages != null && i < abilityIconImages.Length && abilityIconImages[i] && theme.abilityIcons != null && i < theme.abilityIcons.Length && theme.abilityIcons[i])
                    abilityIconImages[i].sprite = theme.abilityIcons[i];
                if (abilityNameTexts != null && i < abilityNameTexts.Length && abilityNameTexts[i] && theme.abilityNames != null && i < theme.abilityNames.Length)
                    abilityNameTexts[i].text = theme.abilityNames[i];
                if (theme.previewCooldowns != null && i < theme.previewCooldowns.Length)
                    cdMax[i] = Mathf.Max(1f, theme.previewCooldowns[i]);
                readyPulse[i] = 0.85f;
            }

            if (showcaseElementHighlights != null)
            {
                for (int i = 0; i < showcaseElementHighlights.Length; i++)
                    if (showcaseElementHighlights[i])
                        showcaseElementHighlights[i].enabled = (i == (int)elem);
            }

            if (playSound && switchClip && uiAudio)
                uiAudio.PlayOneShot(switchClip, 0.72f);
        }

        public void SimulateDamageHit()
        {
            displayedHp = Mathf.Max(20f, displayedHp - 38f);
            damageVignetteAlpha = 0.72f;
        }

        public void SimulateAllCooldowns()
        {
            for (int i = 0; i < 3; i++) TriggerPreviewCooldown(i);
            weaponPistol = !weaponPistol;
            if (weaponModeText) weaponModeText.text = weaponPistol ? "PISTOLA  [Q]" : "ESPADA  [Q]";
        }

        public void SimulateChargeAbility3()
        {
            previewCharging = true;
            chargeProgress = 0.05f;
            if (switchClip && uiAudio) uiAudio.PlayOneShot(switchClip, 0.55f);
        }

        public void SetPrompt(string text, bool visible)
        {
            if (promptText && !string.IsNullOrEmpty(text)) promptText.text = text;
            if (promptGroup) promptGroup.alpha = visible ? 1f : 0f;
        }

        public void SetAiming(bool aiming)
        {
            if (reticleGroup) reticleGroup.alpha = aiming ? 0.92f : 0f;
        }

        public void SetObjective(string islandTitle, string detail)
        {
            if (objectiveTitleText) objectiveTitleText.text = islandTitle;
            if (objectiveDetailText) objectiveDetailText.text = detail;
        }

        public void SetResources(int gold, int materials, int sparks)
        {
            if (resourcesText) resourcesText.text = $"ORO {gold}   ·   MAT {materials}   ·   CHISPAS {sparks}";
        }

        private void TriggerPreviewCooldown(int idx)
        {
            if (idx < 0 || idx >= 3) return;
            cdRemaining[idx] = cdMax[idx];
            wasOnCooldown[idx] = true;
        }

        private void ApplyDynamicGlowColors()
        {
            float pulse = 0.86f + Mathf.Sin(Time.unscaledTime * 2.6f) * 0.14f;
            if (crestRingGlow) crestRingGlow.color = new Color(currentGlow.r, currentGlow.g, currentGlow.b, 0.90f * pulse);
            if (healthPanelFrame) healthPanelFrame.color = Color.Lerp(new Color(0.84f, 0.66f, 0.30f, 0.95f), currentGlow, 0.42f);
            if (dockAccentLine) dockAccentLine.color = new Color(currentGlow.r, currentGlow.g, currentGlow.b, 0.92f);
            if (weaponAccentLine) weaponAccentLine.color = new Color(currentGlow.r, currentGlow.g, currentGlow.b, 0.85f);
            if (objectiveAccentLine) objectiveAccentLine.color = new Color(currentGlow.r, currentGlow.g, currentGlow.b, 0.88f);
            if (reticleRing) reticleRing.color = new Color(currentGlow.r, currentGlow.g, currentGlow.b, 0.92f);
            if (chargeBarFill) chargeBarFill.color = Color.Lerp(currentGlow, Color.white, chargeProgress * 0.35f);
            if (elementSubtitleText) elementSubtitleText.color = Color.Lerp(currentGlow, Color.white, 0.32f);
        }

        private void UpdateHealthVisuals(float dt)
        {
            float pct = Mathf.Clamp01(displayedHp / Mathf.Max(1f, maxHp));
            if (trailHp < displayedHp) trailHp = displayedHp;
            else trailHp = Mathf.MoveTowards(trailHp, displayedHp, maxHp * 0.38f * dt);
            float trailPct = Mathf.Clamp01(trailHp / Mathf.Max(1f, maxHp));

            if (healthFillImage)
            {
                healthFillImage.fillAmount = pct;
                healthFillImage.color = Color.Lerp(new Color(0.95f, 0.14f, 0.10f), currentHealthColor, Mathf.Clamp01(pct * 1.4f));
            }
            if (healthTrailImage) healthTrailImage.fillAmount = trailPct;
            if (healthValueText) healthValueText.text = $"{Mathf.CeilToInt(displayedHp)} / {Mathf.CeilToInt(maxHp)} PV";
            if (blockBadgeImage) blockBadgeImage.enabled = isBlocking;
        }

        private void UpdateAbilityVisuals(float dt)
        {
            for (int i = 0; i < 3; i++)
            {
                float rem = cdRemaining[i];
                float ratio = cdMax[i] > 0f ? Mathf.Clamp01(rem / cdMax[i]) : 0f;
                bool onCd = rem > 0.01f;

                if (abilityCooldownVeils != null && i < abilityCooldownVeils.Length && abilityCooldownVeils[i])
                    abilityCooldownVeils[i].fillAmount = ratio;

                if (abilityCooldownTexts != null && i < abilityCooldownTexts.Length && abilityCooldownTexts[i])
                {
                    abilityCooldownTexts[i].enabled = onCd;
                    if (onCd) abilityCooldownTexts[i].text = rem >= 1f ? $"{Mathf.CeilToInt(rem)}s" : $"{rem:0.0}s";
                }

                if (readyPulse[i] > 0f) readyPulse[i] = Mathf.MoveTowards(readyPulse[i], 0f, dt * 2.4f);

                if (abilityFrameGlows != null && i < abilityFrameGlows.Length && abilityFrameGlows[i])
                {
                    float baseA = onCd ? 0.25f : (0.78f + readyPulse[i] * 0.22f);
                    Color c = onCd ? new Color(0.45f, 0.48f, 0.54f, baseA) : Color.Lerp(currentGlow, Color.white, readyPulse[i] * 0.55f);
                    c.a = baseA;
                    abilityFrameGlows[i].color = c;
                }

                if (abilityCardRects != null && i < abilityCardRects.Length && abilityCardRects[i])
                {
                    float scale = 1f + readyPulse[i] * 0.08f;
                    abilityCardRects[i].localScale = Vector3.one * scale;
                }
            }
        }

        private void UpdateChargeBarVisuals(float dt)
        {
            if (!chargeBarGroup) return;
            float targetA = chargeProgress > 0.01f ? 1f : 0f;
            chargeBarGroup.alpha = Mathf.MoveTowards(chargeBarGroup.alpha, targetA, dt * 6f);
            if (chargeBarFill) chargeBarFill.fillAmount = chargeProgress;
            if (chargeBarLabel && chargeProgress > 0.01f)
            {
                var theme = GetTheme(currentElement);
                string ab3 = (theme != null && theme.abilityNames != null && theme.abilityNames.Length > 2) ? theme.abilityNames[2].ToUpperInvariant() : "PODER MÁXIMO";
                chargeBarLabel.text = $"CARGANDO {ab3} · {Mathf.RoundToInt(chargeProgress * 100f)}%";
            }
        }

        private void UpdateVignette(float dt)
        {
            if (!damageVignette) return;
            if (damageVignetteAlpha > 0f)
                damageVignetteAlpha = Mathf.MoveTowards(damageVignetteAlpha, 0f, dt * 1.9f);
            damageVignette.color = new Color(0.82f, 0.08f, 0.06f, damageVignetteAlpha * 0.45f);
        }

        private ElementTheme GetTheme(PirateElement elem)
        {
            if (themes == null) return null;
            for (int i = 0; i < themes.Length; i++)
                if (themes[i] != null && themes[i].element == elem) return themes[i];
            return themes.Length > 0 ? themes[0] : null;
        }
    }
}
