using System;
using System.Collections.Generic;
using PirateLegends.CameraSystem;
using PirateLegends.Multiplayer;
using PirateLegends.Player;
using PirateLegends.World;
using PirateLegends.Ships;
using PirateLegends.Frostbound;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace PirateLegends.UI
{
    [RequireComponent(typeof(UIDocument)), DefaultExecutionOrder(-300)]
    public sealed class TestCharacterSelector : MonoBehaviour
    {
        [Serializable]
        public sealed class CharacterSlot
        {
            public string displayName;
            [TextArea] public string description;
            [TextArea] public string controls;
            public Color accent = Color.white;
            public GameObject prefab;
        }

        [SerializeField] private CharacterSlot[] characters = new CharacterSlot[4];
        [SerializeField] private Camera testCamera;
        [SerializeField] private Transform spawnPoint;
        [Header("Island integration (optional)")]
        [SerializeField] private bool islandMode;
        [SerializeField] private GameObject scenePlayer;
        [SerializeField] private OceanWeather islandWeather;
        [SerializeField] private PirateShipHelm islandShip;
        [SerializeField] private Terrain islandTerrain;
        private VisualElement menu, hud, cards, islandCards;
        private Label selectedName, selectedDescription, controlsLabel, hudName;
        private Button playButton;
        private Button[] slotButtons;
        private Button[] islandButtons;
        private struct IslandDestination
        {
            public string displayName;
            public string terrainName;
            public string dockPointName;
            public Vector2 localOffset;
            public float yaw;
            public Color accent;
        }
        private static readonly IslandDestination[] IslandDestinations =
        {
            new IslandDestination { displayName = "Isla del Náufrago", terrainName = "Isla_Alba",        dockPointName = "Punto de embarque en el muelle", localOffset = new Vector2(0f, 0f),      yaw = 0f, accent = new Color(.38f, .78f, .52f) },
            new IslandDestination { displayName = "Isla Forjafuego",   terrainName = "Isla_Forjafuego",  dockPointName = "Punto_embarque_Forjafuego",      localOffset = new Vector2(22f, -330f),  yaw = 0f, accent = new Color(1f, .44f, .12f) },
            new IslandDestination { displayName = "Isla Tormentaria",  terrainName = "Isla_Tormentaria", dockPointName = "Punto_embarque_Tormentaria",     localOffset = new Vector2(22f, -445f),  yaw = 0f, accent = new Color(.36f, .70f, .96f) },
            new IslandDestination { displayName = "Isla Escarcha",     terrainName = "Isla_Escarcha",    dockPointName = "Punto_embarque_Escarcha",        localOffset = new Vector2(22f, -445f),  yaw = 0f, accent = new Color(.68f, .90f, 1f) },
            new IslandDestination { displayName = "Corona Negra",      terrainName = "Isla_CoronaNegra", dockPointName = "Punto_embarque_CoronaNegra",     localOffset = new Vector2(22f, -520f),  yaw = 0f, accent = new Color(.84f, .24f, .28f) },
        };
        private int selectedIslandIndex;
        private GameObject current;
        private PlayerInputReader reader;
        private PlayerLocomotion fireMotor;
        private TestWalkMotor walkMotor;
        private ThirdPersonOrbitCamera orbit;
        private Transform followTarget;
        private IslandPrototypeGuide islandGuide;
        private Light previewLight;
        private Cloth[] simulatedClothes = Array.Empty<Cloth>();
        private Behaviour[] gameplayEffects = Array.Empty<Behaviour>();
        private int selectedIndex = -1;
        public int SelectedIndex => selectedIndex;
        public bool MenuVisible { get; private set; } = true;
        public GameObject CurrentCharacter => current;

        private void Awake()
        {
            // Keep the authored player for edit-mode work; only the selected one runs in Play.
            if (islandMode && scenePlayer) scenePlayer.SetActive(false);
        }

        private void Start()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            menu = root.Q("selector"); hud = root.Q("hud"); cards = root.Q("cards");
            islandCards = root.Q("island-cards");
            selectedName = root.Q<Label>("selected-name");
            selectedDescription = root.Q<Label>("selected-description");
            controlsLabel = root.Q<Label>("controls"); hudName = root.Q<Label>("hud-name");
            playButton = root.Q<Button>("play");
            playButton.clicked += BeginTest;
            root.Q<Button>("change").clicked += OpenMenu;
            if (islandCards != null)
            {
                if (islandMode)
                {
                    islandButtons = new Button[IslandDestinations.Length];
                    for (int i = 0; i < IslandDestinations.Length; i++)
                    {
                        int idx = i;
                        var dest = IslandDestinations[i];
                        var btn = new Button(() => SelectIsland(idx)) { text = dest.displayName };
                        btn.AddToClassList("island-chip");
                        btn.style.borderLeftColor = dest.accent;
                        islandButtons[i] = btn;
                        islandCards.Add(btn);
                    }
                    SelectIsland(0);
                }
                else
                {
                    var sec = root.Q("island-section");
                    if (sec != null) sec.style.display = DisplayStyle.None;
                }
            }
            slotButtons = new Button[characters.Length];
            for (int i = 0; i < characters.Length; i++)
            {
                int index = i;
                var slot = characters[i];
                var button = new Button(() => SelectCharacter(index));
                button.name = "character-" + i;
                button.AddToClassList("character-card");
                button.style.borderLeftColor = slot.accent;
                button.Add(new Label((i + 1).ToString("00")) { name = "number" });
                var nameLabel = new Label(slot.displayName); nameLabel.AddToClassList("card-name");
                button.Add(nameLabel);
                var status = new Label(slot.prefab ? "DISPONIBLE" : "PRÓXIMAMENTE");
                status.AddToClassList("card-status"); button.Add(status);
                button.SetEnabled(slot.prefab != null);
                slotButtons[i] = button; cards.Add(button);
            }
            if (!testCamera) testCamera = Camera.main;
            orbit = testCamera.GetComponent<ThirdPersonOrbitCamera>();
            if (!orbit) orbit = testCamera.gameObject.AddComponent<ThirdPersonOrbitCamera>();
            orbit.enabled = false;
            if (islandMode)
            {
                hudName.style.display = DisplayStyle.None;
                hud.style.justifyContent = Justify.FlexEnd;
                var lamp = new GameObject("Selector_PreviewLight");
                lamp.transform.SetParent(testCamera.transform,false);
                lamp.transform.localPosition = new Vector3(0,.5f,0);
                previewLight = lamp.AddComponent<Light>(); previewLight.type = LightType.Spot;
                previewLight.color = new Color(1,.91f,.79f); previewLight.intensity = 5;
                previewLight.range = 9; previewLight.spotAngle = 65; previewLight.innerSpotAngle = 40;
                previewLight.shadows = LightShadows.None;
            }
            var session = PirateSessionManager.Instance;
            if (islandMode && session != null && session.HasLobbySelection)
            {
                int lobbyIdx = Mathf.Clamp(session.SelectedCharacterIndex, 0, characters.Length - 1);
                if (characters[lobbyIdx].prefab)
                {
                    SelectCharacter(lobbyIdx);
                    BeginTest();
                    return;
                }
            }
            for (int i = 0; i < characters.Length; i++)
                if (characters[i].prefab) { SelectCharacter(i); break; }
            SetMenu(true);
        }

        public void SelectCharacter(int index)
        {
            if (!Application.isPlaying) return;
            if (index < 0 || index >= characters.Length || !characters[index].prefab) return;
            if (islandMode && current && selectedIndex == index) { OpenMenu(); return; }
            // Deactivate immediately so the old character cannot read input or render this frame.
            if (current) { current.SetActive(false); Destroy(current); }
            selectedIndex = index;
            var slot = characters[index];
            Vector3 position = spawnPoint ? spawnPoint.position : Vector3.zero;
            current = Instantiate(slot.prefab, position, Quaternion.identity);
            current.name = (islandMode ? "IslandCharacter_" : "TestCharacter_") + slot.displayName;
            if (islandMode && spawnPoint) current.transform.SetParent(spawnPoint.parent,true);
            fireMotor = current.GetComponent<PlayerLocomotion>();
            reader = current.GetComponent<PlayerInputReader>();
            if (!reader) reader = current.AddComponent<PlayerInputReader>();
            reader.enabled = false;
            if (fireMotor) { fireMotor.enabled = false; fireMotor.CameraTransform = testCamera.transform; }
            if (islandMode)
            {
                simulatedClothes = current.GetComponentsInChildren<Cloth>();
                foreach (var cloth in simulatedClothes)
                {
                    cloth.clothSolverFrequency = 60;
                    cloth.enabled = false;
                }
                var effects = new List<Behaviour>();
                foreach (var behaviour in current.GetComponentsInChildren<MonoBehaviour>())
                    if (behaviour.enabled && (behaviour is FireAbility || behaviour is FireBasicAttack || behaviour is ElementalBasicAttack || behaviour is LightningAbilities || behaviour is FireMotionVfx || behaviour is WindAbilities || behaviour is FrostboundAbilities || behaviour is FrostboundVfx)) effects.Add(behaviour);
                gameplayEffects = effects.ToArray();
            }
            var animator = current.GetComponentInChildren<Animator>();
            if (islandMode && animator && animator.isHuman && islandTerrain)
            {
                animator.Update(0);
                var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                var leftToes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
                var rightToes = animator.GetBoneTransform(HumanBodyBones.RightToes);
                if (left && right)
                {
                    float sole = leftToes && rightToes ? Mathf.Min(leftToes.position.y,rightToes.position.y)-.04f : Mathf.Min(left.position.y,right.position.y)-.12f;
                    float ground = islandTerrain.SampleHeight(position) + islandTerrain.transform.position.y;
                    current.transform.position += Vector3.up * (ground + .025f - sole);
                }
            }
            if (!fireMotor)
            {
                animator.applyRootMotion = false;
                var renderers = current.GetComponentsInChildren<SkinnedMeshRenderer>();
                Bounds bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                var body = current.GetComponent<CharacterController>();
                if (!body) body = current.AddComponent<CharacterController>();
                body.height = Mathf.Clamp(bounds.size.y, 1f, 2.5f);
                body.radius = .25f;
                body.center = current.transform.InverseTransformPoint(bounds.center);
                body.skinWidth = .025f;
                current.transform.position += Vector3.up * (position.y - bounds.min.y + .025f);
                walkMotor = current.AddComponent<TestWalkMotor>();
                walkMotor.Configure(testCamera.transform);
                walkMotor.enabled = false;
            }
            else walkMotor = null;
            if (islandMode)
            {
                if (!fireMotor) throw new InvalidOperationException("Island characters require PlayerLocomotion.");
                fireMotor.Water = islandWeather;
                if (islandWeather) islandWeather.BindPlayer(reader,current.transform);
                if (islandShip) islandShip.BindPlayer(fireMotor);
                islandGuide = current.GetComponent<IslandPrototypeGuide>();
                if (!islandGuide) islandGuide = current.AddComponent<IslandPrototypeGuide>();
                string abilityKeys = current.GetComponent<FrostboundAbilities>()
                    ? "Clic Izq · Atacar/Disparar   Clic Der · Defensa/Apuntar   Q/Tab · Arma   1/2/3 · Hielo"
                    : current.GetComponent<WindAbilities>()
                        ? "Clic Izq · Atacar/Disparar   Clic Der · Defensa/Apuntar   Q/Tab · Arma   1/2/3 · Viento"
                        : current.GetComponent<ElementalBasicAttack>()
                            ? "Clic Izq · Atacar/Disparar   Clic Der · Defensa/Apuntar   Q/Tab · Arma   1/2/3 · Rayo"
                            : "Clic Izq · Atacar/Disparar   Clic Der · Defensa/Apuntar   Q/Tab · Arma   1/2/3 · Fuego";
                islandGuide.Configure(position,islandTerrain,islandShip,islandWeather,abilityKeys);
                islandGuide.enabled = false;
                var frost = current.GetComponent<FrostboundAbilities>();
                if (frost) { frost.showTestHud = false; frost.aimCamera = testCamera; }
            }
            var target = new GameObject("TestCameraTarget").transform;
            target.SetParent(current.transform, false);
            target.localPosition = Vector3.up * 1.25f;
            followTarget = target;
            orbit.Configure(target, reader, current.transform);
            selectedName.text = slot.displayName;
            selectedName.style.color = slot.accent;
            selectedDescription.text = slot.description;
            controlsLabel.text = slot.controls;
            hudName.text = slot.displayName + "  /  " + slot.controls;
            for (int i = 0; i < slotButtons.Length; i++) slotButtons[i].EnableInClassList("selected", i == index);
            playButton.SetEnabled(true);
            SetMenu(true);
            PositionPreviewCamera();
        }

        private void PositionPreviewCamera()
        {
            // Offset the preview to the right of the selector panel.
            Vector3 focus = current.transform.position + Vector3.up * .95f;
            Vector3 offset = new Vector3(2.7f, .65f, 3.8f);
            testCamera.transform.position = focus + offset;
            testCamera.transform.LookAt(focus);
            testCamera.transform.position -= testCamera.transform.right * .9f;
        }

        public void SelectIsland(int index)
        {
            if (index < 0 || index >= IslandDestinations.Length) return;
            selectedIslandIndex = index;
            if (islandButtons != null)
                for (int i = 0; i < islandButtons.Length; i++)
                    islandButtons[i].EnableInClassList("selected", i == index);
            if (playButton != null && islandMode)
                playButton.text = "EXPLORAR " + IslandDestinations[index].displayName.ToUpperInvariant() + "   →";
        }

        private bool TryResolveIslandSpawn(int index, out Vector3 worldPos, out Quaternion worldRot, out Terrain destTerrain, out Transform dockPoint)
        {
            worldPos = spawnPoint ? spawnPoint.position : Vector3.zero;
            worldRot = spawnPoint ? spawnPoint.rotation : Quaternion.identity;
            destTerrain = islandTerrain;
            dockPoint = null;
            if (index <= 0 || index >= IslandDestinations.Length)
            {
                var d0 = GameObject.Find(IslandDestinations[0].dockPointName);
                if (d0) dockPoint = d0.transform;
                return true;
            }

            var dest = IslandDestinations[index];
            var tGo = GameObject.Find(dest.terrainName);
            var t = tGo ? tGo.GetComponent<Terrain>() : null;
            if (!t || !t.terrainData) return false;
            destTerrain = t;
            Vector3 center = t.transform.position + new Vector3(t.terrainData.size.x * .5f, 0f, t.terrainData.size.z * .5f);
            Vector3 samplePos = new Vector3(center.x + dest.localOffset.x, 0f, center.z + dest.localOffset.y);
            float groundY = t.SampleHeight(samplePos) + t.transform.position.y;
            worldPos = new Vector3(samplePos.x, groundY + .15f, samplePos.z);
            worldRot = Quaternion.Euler(0f, dest.yaw, 0f);
            var dockGo = GameObject.Find(dest.dockPointName);
            if (dockGo) dockPoint = dockGo.transform;
            return true;
        }

        public void BeginTest()
        {
            if (!current) return;
            if (islandMode && spawnPoint)
            {
                TryResolveIslandSpawn(selectedIslandIndex, out var destPos, out var destRot, out var destTerrain, out var dockPoint);

                // If playing Co-Op Multiplayer via Photon Fusion 2, replace the local preview with a networked character!
                var session = PirateSessionManager.Instance;
                if (session != null && session.IsMultiplayer && session.IsConnected && selectedIndex >= 0 && selectedIndex < characters.Length && characters[selectedIndex].prefab)
                {
                    // Stagger crew spawn slightly side-by-side so teammates never overlap on the dock!
                    int slot = session.LocalPlayerSlotIndex;
                    Vector3 staggeredPos = destPos + new Vector3((slot - 1.5f) * 2.2f, 0f, 0f);
                    var netChar = session.SpawnLocalCharacter(characters[selectedIndex].prefab, staggeredPos, destRot);
                    if (netChar != null)
                    {
                        destPos = staggeredPos;
                        current.SetActive(false);
                        Destroy(current);
                        current = netChar;
                        fireMotor = current.GetComponent<PlayerLocomotion>();
                        reader = current.GetComponent<PlayerInputReader>();
                        if (!reader) reader = current.AddComponent<PlayerInputReader>();
                        if (fireMotor)
                        {
                            fireMotor.CameraTransform = testCamera.transform;
                            fireMotor.Water = islandWeather;
                        }
                        if (islandWeather) islandWeather.BindPlayer(reader, current.transform);
                        if (islandShip && fireMotor) islandShip.BindPlayer(fireMotor);
                        simulatedClothes = current.GetComponentsInChildren<Cloth>();
                        var effects = new List<Behaviour>();
                        foreach (var behaviour in current.GetComponentsInChildren<MonoBehaviour>())
                            if (behaviour.enabled && (behaviour is FireAbility || behaviour is FireBasicAttack || behaviour is ElementalBasicAttack || behaviour is LightningAbilities || behaviour is FireMotionVfx || behaviour is WindAbilities || behaviour is FrostboundAbilities || behaviour is FrostboundVfx)) effects.Add(behaviour);
                        gameplayEffects = effects.ToArray();
                        islandGuide = current.GetComponent<IslandPrototypeGuide>();
                        if (!islandGuide) islandGuide = current.AddComponent<IslandPrototypeGuide>();
                        var frostNet = current.GetComponent<FrostboundAbilities>();
                        if (frostNet) { frostNet.showTestHud = false; frostNet.aimCamera = testCamera; }
                        var target = current.transform.Find("TestCameraTarget") ?? current.transform.Find("CameraTarget");
                        if (!target)
                        {
                            target = new GameObject("TestCameraTarget").transform;
                            target.SetParent(current.transform, false);
                            target.localPosition = Vector3.up * 1.25f;
                        }
                        followTarget = target;
                    }
                }

                if (fireMotor) fireMotor.TransferTo(destPos);
                current.transform.rotation = destRot;
                if (islandGuide)
                {
                    string abilityKeys = current.GetComponent<FrostboundAbilities>()
                    ? "Clic Izq · Atacar/Disparar   Clic Der · Defensa/Apuntar   Q/Tab · Arma   1/2/3 · Hielo"
                    : current.GetComponent<WindAbilities>()
                        ? "Clic Izq · Atacar/Disparar   Clic Der · Defensa/Apuntar   Q/Tab · Arma   1/2/3 · Viento"
                        : current.GetComponent<ElementalBasicAttack>()
                            ? "Clic Izq · Atacar/Disparar   Clic Der · Defensa/Apuntar   Q/Tab · Arma   1/2/3 · Rayo"
                            : "Clic Izq · Atacar/Disparar   Clic Der · Defensa/Apuntar   Q/Tab · Arma   1/2/3 · Fuego";
                    islandGuide.Configure(destPos, destTerrain, islandShip, islandWeather, abilityKeys);
                }
                bool isMultiplayer = session != null && session.IsMultiplayer;
                if (!isMultiplayer && islandShip && dockPoint && !islandShip.IsSteering)
                {
                    // Place the ship neatly moored right beside the chosen island's pier (preserving its true waterline height!)
                    float waterlineY = islandShip.transform.position.y;
                    islandShip.transform.SetPositionAndRotation(
                        new Vector3(dockPoint.position.x + 7.5f, waterlineY, dockPoint.position.z - 4.5f),
                        Quaternion.Euler(0f, 180f, 0f));
                }
                orbit.Configure(followTarget,reader,current.transform);
            }
            SetMenu(false);
            reader.enabled = true;
            if (fireMotor) fireMotor.enabled = true;
            if (walkMotor) walkMotor.enabled = true;
            if (islandMode)
            {
                var wind = current.GetComponent<WindAbilities>();
                if (wind) wind.Revive();
            }
            orbit.enabled = true;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }

        public void OpenMenu()
        {
            if (!Application.isPlaying) return;
            // If we were controlling a networked multiplayer character, despawn it cleanly and restore local preview
            var session = PirateSessionManager.Instance;
            if (session != null && session.IsMultiplayer && current != null && current.GetComponent<PirateNetworkPlayer>() != null)
            {
                session.DespawnLocalCharacter();
                current = null;
                SelectCharacter(selectedIndex >= 0 ? selectedIndex : 0);
                return;
            }
            if (islandMode && current)
            {
                reader.enabled = false;
                fireMotor.enabled = false;
                SetIslandSimulation(false);
                fireMotor.MovementLocked = fireMotor.SteeringLocked = false;
                if (islandShip) islandShip.BindPlayer(fireMotor);
                fireMotor.TransferTo(spawnPoint.position);
                current.transform.rotation = Quaternion.identity;
                var animator = current.GetComponentInChildren<Animator>();
                if (animator)
                {
                    animator.SetFloat("Speed",0);
                    animator.ResetTrigger("Attack"); animator.ResetTrigger("Jump");
                    if (animator.HasState(0,Animator.StringToHash("Locomotion"))) animator.CrossFadeInFixedTime("Locomotion",.08f);
                }
                SetMenu(true);
                PositionPreviewCamera();
                return;
            }
            if (selectedIndex >= 0) SelectCharacter(selectedIndex);
        }

        private void SetIslandSimulation(bool gameplay)
        {
            foreach (var cloth in simulatedClothes) if (cloth) cloth.enabled = gameplay;
            foreach (var effect in gameplayEffects) if (effect) effect.enabled = gameplay;
        }

        private void SetMenu(bool visible)
        {
            MenuVisible = visible;
            if (islandMode) SetIslandSimulation(!visible);
            menu.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            hud.style.display = visible ? DisplayStyle.None : DisplayStyle.Flex;
            if (orbit) orbit.enabled = !visible;
            if (previewLight) previewLight.enabled = visible;
            if (islandGuide) islandGuide.enabled = !visible;
            if (visible) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        private void Update()
        {
            if (!MenuVisible && !PirateArchipelagoMapUI.IsFullMapOpen && !PirateSkillTreeUI.IsOpen
                && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                OpenMenu();
        }

        private void LateUpdate()
        {
            if (MenuVisible) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
    }
}
