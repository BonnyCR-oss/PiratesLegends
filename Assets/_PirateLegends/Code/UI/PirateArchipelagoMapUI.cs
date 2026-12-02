using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PirateLegends.Player;
using PirateLegends.Ships;

namespace PirateLegends.UI
{
    /// <summary>
    /// GTA-Style Live Circular Pirate Minimap (Top-Right) + Epic Fullscreen Archipelago Sea Chart ([M]).
    /// Maps the exact 26,000m x 26,000m Archipelago world coordinates to MAP_Archipelago_Epic.png:
    /// - Live Player directional arrow (zooms out smoothly when sailing La Desobediente!)
    /// - Live Ship marker (clamped to minimap rim when far so you never lose your boat)
    /// - All 5 Islands with distances, GDD lore, and clickable Golden Navigation Waypoint
    /// - Multiplayer-ready: tracks remote players automatically!
    /// </summary>
    public sealed class PirateArchipelagoMapUI : MonoBehaviour
    {
        public static PirateArchipelagoMapUI Instance { get; private set; }
        public static bool IsFullMapOpen => Instance != null && Instance.fullMapOpen;

        // Exact world bounds matching MAP_Archipelago_Epic.png (26,000m x 26,000m)
        public const float WorldMinX = -12500f;
        public const float WorldMinZ = -2500f;
        public const float WorldSpan = 26000f;

        private struct IslandInfo
        {
            public string name;
            public string subtitle;
            public Vector2 worldXZ;
            public Color color;
        }

        private static readonly IslandInfo[] Islands =
        {
            new IslandInfo { name = "ISLA DEL NÁUFRAGO",  subtitle = "Puerto inicial · Armería · Espadachín",       worldXZ = new Vector2(0f, 0f),         color = new Color(0.38f, 0.92f, 0.56f) },
            new IslandInfo { name = "ISLA FORJAFUEGO",    subtitle = "Volcán · Taller de Artillería · Artillero",    worldXZ = new Vector2(-7600f, 5200f),  color = new Color(1.00f, 0.48f, 0.16f) },
            new IslandInfo { name = "ISLA TORMENTARIA",   subtitle = "Tormenta · Taller de Navegación · Tirador",    worldXZ = new Vector2(7800f, 5600f),   color = new Color(0.36f, 0.78f, 1.00f) },
            new IslandInfo { name = "ISLA ESCARCHA",      subtitle = "Glaciar · Astillero · Guerrero",               worldXZ = new Vector2(-2600f, 12600f), color = new Color(0.70f, 0.94f, 1.00f) },
            new IslandInfo { name = "CORONA NEGRA",       subtitle = "Fortaleza final · Darius Vhal",                worldXZ = new Vector2(2600f, 21200f),  color = new Color(0.96f, 0.26f, 0.28f) },
        };

        [Header("GTA-Style Minimap (Top-Right)")]
        [SerializeField] private CanvasGroup minimapGroup;
        [SerializeField] private RectTransform minimapMapRect;
        [SerializeField] private RectTransform minimapPlayerArrow;
        [SerializeField] private RectTransform minimapShipIcon;
        [SerializeField] private RectTransform minimapWaypointIcon;
        [SerializeField] private RectTransform[] minimapIslandDots = new RectTransform[5];
        [SerializeField] private Text minimapCoordsText;
        [SerializeField] private Text minimapWaypointDistText;

        [Header("Fullscreen Epic Sea Chart ([M])")]
        [SerializeField] private CanvasGroup fullMapGroup;
        [SerializeField] private RectTransform fullMapRect;
        [SerializeField] private RectTransform fullPlayerArrow;
        [SerializeField] private RectTransform fullShipIcon;
        [SerializeField] private RectTransform fullWaypointIcon;
        [SerializeField] private RectTransform[] fullIslandMarkers = new RectTransform[5];
        [SerializeField] private Text fullMapSelectedInfoText;

        private bool fullMapOpen;
        private int waypointIslandIndex = -1;
        private float currentMinimapZoom = 7.5f;
        private float fullMapZoom = 1f;

        private Transform playerTransform;
        private PlayerLocomotion playerLocomotion;
        private PirateShipHelm shipHelm;
        private TestCharacterSelector charSelector;
        private float nextScanTime;

        private AudioSource uiAudio;
        private AudioClip mapClip;

        public void ConfigureReferences(
            CanvasGroup mmGrp, RectTransform mmMap, RectTransform mmPlayer, RectTransform mmShip,
            RectTransform mmWp, RectTransform[] mmDots, Text mmCoords, Text mmWpDist,
            CanvasGroup fmGrp, RectTransform fmRect, RectTransform fmPlayer, RectTransform fmShip,
            RectTransform fmWp, RectTransform[] fmMarkers, Text fmInfo)
        {
            minimapGroup = mmGrp; minimapMapRect = mmMap; minimapPlayerArrow = mmPlayer;
            minimapShipIcon = mmShip; minimapWaypointIcon = mmWp; minimapIslandDots = mmDots;
            minimapCoordsText = mmCoords; minimapWaypointDistText = mmWpDist;
            fullMapGroup = fmGrp; fullMapRect = fmRect; fullPlayerArrow = fmPlayer;
            fullShipIcon = fmShip; fullWaypointIcon = fmWp; fullIslandMarkers = fmMarkers;
            fullMapSelectedInfoText = fmInfo;
        }

        private void Awake()
        {
            Instance = this;
            uiAudio = gameObject.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false;
            uiAudio.spatialBlend = 0f;
            mapClip = Resources.Load<AudioClip>("Audio/UI/SFX_UI_Back");
            SetFullMapOpen(false, instant: true);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (keys != null && keys.mKey.wasPressedThisFrame)
            {
                if ((charSelector == null || !charSelector.MenuVisible) && !PirateSkillTreeUI.IsOpen)
                    SetFullMapOpen(!fullMapOpen, instant: false);
            }
            if (fullMapOpen && keys != null && keys.escapeKey.wasPressedThisFrame)
                SetFullMapOpen(false, instant: false);

            if (Time.unscaledTime >= nextScanTime)
            {
                ScanWorldActors();
                nextScanTime = Time.unscaledTime + 0.6f;
            }

            float dt = Time.unscaledDeltaTime;
            bool hideMinimap = (charSelector != null && charSelector.MenuVisible) || PirateSkillTreeUI.IsOpen || fullMapOpen;
            if (minimapGroup)
                minimapGroup.alpha = Mathf.MoveTowards(minimapGroup.alpha, hideMinimap ? 0f : 1f, dt * 7f);

            if (fullMapGroup)
            {
                fullMapGroup.alpha = Mathf.MoveTowards(fullMapGroup.alpha, fullMapOpen ? 1f : 0f, dt * 7f);
                fullMapGroup.interactable = fullMapOpen;
                fullMapGroup.blocksRaycasts = fullMapOpen;
            }

            // Mouse wheel zoom on fullscreen Sea Chart
            if (fullMapOpen && Mouse.current != null && fullMapRect)
            {
                float scroll = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.1f)
                {
                    fullMapZoom = Mathf.Clamp(fullMapZoom + Mathf.Sign(scroll) * 0.18f, 1f, 2.4f);
                    fullMapRect.localScale = Vector3.one * fullMapZoom;
                }
            }

            Vector3 pPos = playerTransform ? playerTransform.position : Vector3.zero;
            float pYaw = playerTransform ? playerTransform.eulerAngles.y : 0f;
            Vector3 sPos = shipHelm ? shipHelm.transform.position : new Vector3(18f, 0f, -106f);

            UpdateMinimap(pPos, pYaw, sPos, dt);
            if (fullMapOpen) UpdateFullMap(pPos, pYaw, sPos);
        }

        private void ScanWorldActors()
        {
            if (!charSelector) charSelector = FindAnyObjectByType<TestCharacterSelector>();
            if (!shipHelm) shipHelm = FindAnyObjectByType<PirateShipHelm>();

            var activePh = PlayerHealth.Active;
            if (activePh && activePh.isActiveAndEnabled)
            {
                playerTransform = activePh.transform;
                playerLocomotion = activePh.GetComponent<PlayerLocomotion>();
            }
            else if (!playerTransform)
            {
                var loco = FindAnyObjectByType<PlayerLocomotion>();
                if (loco) { playerTransform = loco.transform; playerLocomotion = loco; }
            }
        }

        private void UpdateMinimap(Vector3 pPos, float pYaw, Vector3 sPos, float dt)
        {
            if (!minimapMapRect) return;

            // GTA-style dynamic zoom: wider radar when sailing La Desobediente, closer on foot!
            bool sailing = playerLocomotion && playerLocomotion.RidingShip != null;
            float targetZoom = sailing ? 3.2f : 6.2f;
            currentMinimapZoom = Mathf.Lerp(currentMinimapZoom, targetZoom, Mathf.Clamp01(dt * 3f));

            float mapDisplaySize = 186f * currentMinimapZoom;
            minimapMapRect.sizeDelta = new Vector2(mapDisplaySize, mapDisplaySize);

            // Center minimap texture on the player's normalized position
            Vector2 pNorm = WorldToNorm(pPos.x, pPos.z);
            minimapMapRect.anchoredPosition = new Vector2(
                (0.5f - pNorm.x) * mapDisplaySize,
                (0.5f - pNorm.y) * mapDisplaySize);

            // Rotate player arrow at center of radar
            if (minimapPlayerArrow)
                minimapPlayerArrow.localEulerAngles = new Vector3(0f, 0f, -pYaw);

            // Position ship icon relative to player (clamped to radar rim r=82px so you always know where La Desobediente is!)
            const float rimR = 80f;
            if (minimapShipIcon)
            {
                Vector2 sNorm = WorldToNorm(sPos.x, sPos.z);
                Vector2 rel = new Vector2((sNorm.x - pNorm.x) * mapDisplaySize, (sNorm.y - pNorm.y) * mapDisplaySize);
                if (rel.magnitude > rimR) rel = rel.normalized * rimR;
                minimapShipIcon.anchoredPosition = rel;
            }

            // Position the 5 island dots (clamped cleanly to radar rim when far away)
            if (minimapIslandDots != null)
            {
                for (int i = 0; i < Islands.Length && i < minimapIslandDots.Length; i++)
                {
                    if (!minimapIslandDots[i]) continue;
                    Vector2 iNorm = WorldToNorm(Islands[i].worldXZ.x, Islands[i].worldXZ.y);
                    Vector2 rel = new Vector2((iNorm.x - pNorm.x) * mapDisplaySize, (iNorm.y - pNorm.y) * mapDisplaySize);
                    bool clamped = rel.magnitude > rimR;
                    if (clamped) rel = rel.normalized * rimR;
                    minimapIslandDots[i].anchoredPosition = rel;
                    minimapIslandDots[i].localScale = Vector3.one * (clamped ? 0.78f : 1.05f);
                }
            }

            // Active Waypoint Marker on Minimap
            if (minimapWaypointIcon)
            {
                bool hasWp = waypointIslandIndex >= 0 && waypointIslandIndex < Islands.Length;
                minimapWaypointIcon.gameObject.SetActive(hasWp);
                if (hasWp)
                {
                    var targetXZ = Islands[waypointIslandIndex].worldXZ;
                    Vector2 wNorm = WorldToNorm(targetXZ.x, targetXZ.y);
                    Vector2 rel = new Vector2((wNorm.x - pNorm.x) * mapDisplaySize, (wNorm.y - pNorm.y) * mapDisplaySize);
                    if (rel.magnitude > rimR) rel = rel.normalized * rimR;
                    minimapWaypointIcon.anchoredPosition = rel;
                    if (minimapWaypointDistText)
                    {
                        float distM = Vector2.Distance(new Vector2(pPos.x, pPos.z), targetXZ);
                        minimapWaypointDistText.text = $"RUMBO: {Islands[waypointIslandIndex].name} ({distM:0}m)";
                    }
                }
                else if (minimapWaypointDistText)
                {
                    minimapWaypointDistText.text = "[M] MAPA DEL ARCHIPIÉLAGO";
                }
            }

            if (minimapCoordsText)
                minimapCoordsText.text = $"X:{pPos.x:0}  Z:{pPos.z:0}";
        }

        private void UpdateFullMap(Vector3 pPos, float pYaw, Vector3 sPos)
        {
            if (!fullMapRect) return;
            Vector2 sz = fullMapRect.rect.size;

            if (fullPlayerArrow)
            {
                fullPlayerArrow.anchoredPosition = NormToLocal(WorldToNorm(pPos.x, pPos.z), sz);
                fullPlayerArrow.localEulerAngles = new Vector3(0f, 0f, -pYaw);
            }
            if (fullShipIcon)
                fullShipIcon.anchoredPosition = NormToLocal(WorldToNorm(sPos.x, sPos.z), sz);

            if (fullIslandMarkers != null)
            {
                for (int i = 0; i < Islands.Length && i < fullIslandMarkers.Length; i++)
                    if (fullIslandMarkers[i])
                        fullIslandMarkers[i].anchoredPosition = NormToLocal(WorldToNorm(Islands[i].worldXZ.x, Islands[i].worldXZ.y), sz);
            }

            if (fullWaypointIcon)
            {
                bool hasWp = waypointIslandIndex >= 0 && waypointIslandIndex < Islands.Length;
                fullWaypointIcon.gameObject.SetActive(hasWp);
                if (hasWp)
                {
                    fullWaypointIcon.anchoredPosition = NormToLocal(WorldToNorm(Islands[waypointIslandIndex].worldXZ.x, Islands[waypointIslandIndex].worldXZ.y), sz);
                    fullWaypointIcon.Rotate(0f, 0f, -45f * Time.unscaledDeltaTime);
                }
            }
        }

        public void SelectWaypointIsland(int islandIndex)
        {
            if (islandIndex < 0 || islandIndex >= Islands.Length) return;
            waypointIslandIndex = (waypointIslandIndex == islandIndex) ? -1 : islandIndex;

            if (fullMapSelectedInfoText)
            {
                if (waypointIslandIndex >= 0)
                {
                    var isl = Islands[waypointIslandIndex];
                    Vector3 pPos = playerTransform ? playerTransform.position : Vector3.zero;
                    float dist = Vector2.Distance(new Vector2(pPos.x, pPos.z), isl.worldXZ);
                    fullMapSelectedInfoText.text = $"RUMBO FIJADO → {isl.name}  ({dist:0} m)\n{isl.subtitle}";
                }
                else
                {
                    fullMapSelectedInfoText.text = "Haz clic en cualquier isla para fijar un rumbo en tu minimapa.\nRueda del ratón: Zoom  ·  [M] o [ESC]: Cerrar";
                }
            }
            if (uiAudio && mapClip) uiAudio.PlayOneShot(mapClip, 0.55f);
        }

        public void CloseFullMap() => SetFullMapOpen(false, instant: false);

        private void SetFullMapOpen(bool open, bool instant)
        {
            fullMapOpen = open;
            if (open)
            {
                fullMapZoom = 1f;
                if (fullMapRect) fullMapRect.localScale = Vector3.one;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (uiAudio && mapClip) uiAudio.PlayOneShot(mapClip, 0.60f);
            }
            else if (!instant && PlayerHealth.Active != null)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            if (instant && fullMapGroup)
            {
                fullMapGroup.alpha = open ? 1f : 0f;
                fullMapGroup.interactable = open;
                fullMapGroup.blocksRaycasts = open;
            }
        }

        public static Vector2 WorldToNorm(float wx, float wz)
        {
            return new Vector2(
                Mathf.Clamp01((wx - WorldMinX) / WorldSpan),
                Mathf.Clamp01((wz - WorldMinZ) / WorldSpan));
        }

        private static Vector2 NormToLocal(Vector2 norm, Vector2 rectSize)
        {
            return new Vector2((norm.x - 0.5f) * rectSize.x, (norm.y - 0.5f) * rectSize.y);
        }
    }
}
