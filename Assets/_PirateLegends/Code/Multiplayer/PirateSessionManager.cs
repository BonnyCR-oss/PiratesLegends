using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Fusion;
using Fusion.Sockets;
using PirateLegends.UI;

namespace PirateLegends.Multiplayer
{
    /// <summary>
    /// Persistent Game Session & Photon Fusion 2 (Shared Mode) Manager across scenes:
    /// SCN_OpeningCinematic -> SCN_InterfaceTest (Main Menu + Co-Op Waiting Room Lobby) -> SCN_Archipelago_Prototype.
    /// - Manages Pre-Match Waiting Room (character pick, Ready toggle, Host-only Start Match).
    /// - Spawns PF_PirateWorldSync (Weather + Exclusive Ship Helm sync) once on Archipelago load.
    /// - Spawns/despawns each player's chosen elemental pirate prefab over the network.
    /// </summary>
    public sealed class PirateSessionManager : MonoBehaviour, INetworkRunnerCallbacks
    {
        public const string MainMenuSceneName = "SCN_InterfaceTest";
        public const string ArchipelagoSceneName = "SCN_Archipelago_Prototype";

        public static PirateSessionManager Instance { get; private set; }
        public static string LocalPlayerName { get; set; } = "Pirata";

        public bool IsMultiplayer { get; private set; }
        public bool IsRoomCreator { get; private set; }
        public bool InWaitingRoom { get; private set; }
        public bool HasLobbySelection { get; private set; }
        public int SelectedCharacterIndex { get; set; }
        public string RoomCode { get; private set; } = "";
        public bool IsConnecting { get; private set; }
        public bool IsConnected => runner != null && runner.IsRunning;
        public string ConnectionStatus { get; private set; } = "Modo Solitario";
        public int LocalPlayerSlotIndex => runner != null && runner.IsRunning ? Mathf.Abs(runner.LocalPlayer.RawEncoded) % 4 : 0;

        private NetworkRunner runner;
        private NetworkObject localSpawnedObject;
        private NetworkObject localLobbyPlayerObj;
        private bool matchTransitionStarted;
        private string copyFeedback;
        private float copyFeedbackUntil;

        public static PirateSessionManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("PirateSessionManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PirateSessionManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (string.IsNullOrWhiteSpace(LocalPlayerName) || LocalPlayerName == "Pirata")
                LocalPlayerName = "Pirata_" + UnityEngine.Random.Range(100, 999);
            SceneManager.sceneLoaded += OnUnitySceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnUnitySceneLoaded;
                Instance = null;
            }
        }

        // =====================================================================
        // ENTRY POINTS FROM MAIN MENU (SCN_InterfaceTest)
        // =====================================================================
        public async void BeginSoloMatch()
        {
            await ShutdownRunnerAsync();
            IsMultiplayer = false;
            IsRoomCreator = false;
            InWaitingRoom = false;
            HasLobbySelection = false;
            RoomCode = string.Empty;
            ConnectionStatus = "Modo Solitario";
            PirateCoopLobbyUI.Hide();
            PirateSceneTransition.TransitionToScene(ArchipelagoSceneName, "ZARPANDO AL ARCHIPIÉLAGO");
        }

        /// <summary>
        /// Opens the Pre-Match AAA Co-Op Waiting Room Lobby right inside SCN_InterfaceTest
        /// and connects to Photon Fusion 2 Shared Mode room PL_<roomCode>.
        /// </summary>
        public async void OpenCoopWaitingRoom(string roomCode, bool isCreator)
        {
            await ShutdownRunnerAsync();
            IsMultiplayer = true;
            IsRoomCreator = isCreator;
            InWaitingRoom = true;
            HasLobbySelection = false;
            matchTransitionStarted = false;
            RoomCode = string.IsNullOrWhiteSpace(roomCode) ? "PIRATA" : roomCode.Trim().ToUpperInvariant();
            ConnectionStatus = $"Conectando a sala {RoomCode} (Photon Fusion 2)...";

            PirateCoopLobbyUI.Show();
            await ConnectFusionSharedAsync(RoomCode);
        }

        public async void LeaveWaitingRoom()
        {
            InWaitingRoom = false;
            HasLobbySelection = false;
            PirateCoopLobbyUI.Hide();
            await ShutdownRunnerAsync();
            IsMultiplayer = false;
            IsRoomCreator = false;
            RoomCode = string.Empty;
            ConnectionStatus = "Menú Principal";
        }

        /// <summary>
        /// Called on ALL connected clients via RPC when the Host clicks "INICIAR PARTIDA" in the waiting room!
        /// </summary>
        public void OnLobbyStartMatchReceived()
        {
            if (matchTransitionStarted) return;
            matchTransitionStarted = true;
            if (PirateLobbyPlayer.Local != null)
                SelectedCharacterIndex = PirateLobbyPlayer.Local.SelectedCharacter;
            HasLobbySelection = true;
            InWaitingRoom = false;
            PirateCoopLobbyUI.Hide();
            PirateSceneTransition.TransitionToScene(ArchipelagoSceneName, $"ZARPANDO EN TRIPULACIÓN · SALA {RoomCode}");
        }

        public async void ReturnToMainMenu()
        {
            InWaitingRoom = false;
            HasLobbySelection = false;
            PirateCoopLobbyUI.Hide();
            await ShutdownRunnerAsync();
            IsMultiplayer = false;
            IsRoomCreator = false;
            RoomCode = string.Empty;
            ConnectionStatus = "Menú Principal";
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            PirateSceneTransition.TransitionToScene(MainMenuSceneName, "VOLVIENDO AL MENÚ PRINCIPAL");
        }

        private float nextWorldSyncCheck;

        private void Update()
        {
            if (IsMultiplayer && IsConnected && runner.IsSharedModeMasterClient
                && Time.unscaledTime >= nextWorldSyncCheck
                && SceneManager.GetActiveScene().name == ArchipelagoSceneName
                && PirateWorldNetworkSync.Instance == null)
            {
                nextWorldSyncCheck = Time.unscaledTime + 0.5f;
                var worldSyncPrefab = Resources.Load<GameObject>("Multiplayer/PF_PirateWorldSync");
                if (worldSyncPrefab != null)
                    runner.Spawn(worldSyncPrefab, Vector3.zero, Quaternion.identity);
            }
        }

        private void OnUnitySceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == ArchipelagoSceneName && IsMultiplayer && IsConnected)
            {
                // Clean up waiting room lobby player object now that we are entering the world
                if (localLobbyPlayerObj != null)
                {
                    try { runner.Despawn(localLobbyPlayerObj); } catch { }
                    localLobbyPlayerObj = null;
                }

                // Shared Mode MasterClient spawns the single World & Ship Synchronizer (Weather + Exclusive Helm!)
                if (runner.IsSharedModeMasterClient && PirateWorldNetworkSync.Instance == null)
                {
                    var worldSyncPrefab = Resources.Load<GameObject>("Multiplayer/PF_PirateWorldSync");
                    if (worldSyncPrefab != null)
                        runner.Spawn(worldSyncPrefab, Vector3.zero, Quaternion.identity);
                }
            }
        }

        // =====================================================================
        // PHOTON FUSION 2 (SHARED MODE) LIFECYCLE
        // =====================================================================
        private async Task ConnectFusionSharedAsync(string code)
        {
            if (runner != null || IsConnecting) return;
            IsConnecting = true;
            ConnectionStatus = $"Conectando a sala {code} (Photon Fusion 2)...";

            var runnerGo = new GameObject("Fusion_NetworkRunner");
            runnerGo.transform.SetParent(transform, false);
            runner = runnerGo.AddComponent<NetworkRunner>();
            runner.ProvideInput = true;
            runner.AddCallbacks(this);

            var sceneMgr = runnerGo.AddComponent<NetworkSceneManagerDefault>();
            var args = new StartGameArgs
            {
                GameMode = GameMode.Shared,
                SessionName = "PL_" + code,
                PlayerCount = 4,
                SceneManager = sceneMgr
            };

            StartGameResult res;
            try
            {
                res = await runner.StartGame(args);
            }
            catch (Exception ex)
            {
                IsConnecting = false;
                ConnectionStatus = $"Error Photon: {ex.Message}";
                Debug.LogWarning($"[PirateSessionManager] Fusion StartGame exception: {ex.Message}");
                await ShutdownRunnerAsync();
                return;
            }

            IsConnecting = false;
            if (res.Ok)
            {
                // If we are the first player in the room (MasterClient), guarantee we have Captain/Host rights!
                if (runner.IsSharedModeMasterClient) IsRoomCreator = true;
                ConnectionStatus = $"Conectado · Sala {code} · Esperando tripulación";

                var lobbyPrefab = Resources.Load<GameObject>("Multiplayer/PF_PirateLobbyPlayer");
                if (lobbyPrefab != null && InWaitingRoom)
                {
                    localLobbyPlayerObj = runner.Spawn(lobbyPrefab, Vector3.zero, Quaternion.identity, runner.LocalPlayer);
                }
                Debug.Log($"[PirateSessionManager] Connected to Photon Fusion 2 Shared Mode room PL_{code} (Host={IsRoomCreator})!");
            }
            else
            {
                ConnectionStatus = $"Error al conectar ({res.ShutdownReason}). Verifica tu conexión.";
                Debug.LogWarning($"[PirateSessionManager] Fusion StartGame failed: {res.ShutdownReason}");
                await ShutdownRunnerAsync();
            }
        }

        public async Task ShutdownRunnerAsync()
        {
            DespawnLocalCharacter();
            if (localLobbyPlayerObj != null && runner != null && runner.IsRunning)
            {
                try { runner.Despawn(localLobbyPlayerObj); } catch { }
            }
            localLobbyPlayerObj = null;

            if (runner != null)
            {
                var r = runner;
                runner = null;
                try { await r.Shutdown(); } catch { }
                if (r != null) Destroy(r.gameObject);
            }
            IsConnecting = false;
        }

        public GameObject SpawnLocalCharacter(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (!IsMultiplayer || runner == null || !runner.IsRunning || !prefab)
                return null;

            DespawnLocalCharacter();
            var netObj = runner.Spawn(prefab, position, rotation, runner.LocalPlayer);
            localSpawnedObject = netObj;
            return netObj != null ? netObj.gameObject : null;
        }

        public void DespawnLocalCharacter()
        {
            if (localSpawnedObject != null && runner != null && runner.IsRunning)
            {
                try { runner.Despawn(localSpawnedObject); } catch { }
            }
            localSpawnedObject = null;
        }

        // =====================================================================
        // COMPACT SESSION BADGE IN ARCHIPELAGO (NO OLD PROTOTYPE HELP BOXES!)
        // =====================================================================
        private void OnGUI()
        {
            if (SceneManager.GetActiveScene().name != ArchipelagoSceneName) return;

            var selector = FindAnyObjectByType<TestCharacterSelector>();
            bool menuVisible = selector != null && selector.MenuVisible;

            if (IsMultiplayer)
            {
                int count = 0;
                int pingMs = 0;
                if (runner != null && runner.IsRunning)
                {
                    foreach (var _ in runner.ActivePlayers) count++;
                    pingMs = Mathf.RoundToInt((float)(runner.GetPlayerRtt(runner.LocalPlayer) * 1000.0));
                }

                string line = IsConnected
                    ? $"CO-OP PHOTON  ·  SALA: {RoomCode}  ·  TRIPULACIÓN: {count}  ·  {pingMs}ms"
                    : $"CO-OP PHOTON  ·  {ConnectionStatus}";

                var prevCol = GUI.color;
                GUI.color = new Color(0.05f, 0.08f, 0.14f, 0.86f);
                GUI.DrawTexture(new Rect(18f, 16f, 445f, 34f), Texture2D.whiteTexture);
                GUI.color = new Color(0.95f, 0.82f, 0.44f, 0.9f);
                GUI.DrawTexture(new Rect(18f, 48f, 445f, 2f), Texture2D.whiteTexture);
                GUI.color = Color.white;

                var lblStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
                lblStyle.normal.textColor = IsConnected ? new Color(0.98f, 0.92f, 0.72f) : new Color(0.75f, 0.88f, 1f);
                GUI.Label(new Rect(30f, 18f, 425f, 30f), line, lblStyle);
                GUI.color = prevCol;

                if (menuVisible)
                {
                    if (GUI.Button(new Rect(18f, 56f, 162f, 30f), "Copiar Código Sala"))
                    {
                        GUIUtility.systemCopyBuffer = RoomCode;
                        copyFeedback = $"¡Código {RoomCode} copiado!";
                        copyFeedbackUntil = Time.unscaledTime + 2.5f;
                    }
                    if (GUI.Button(new Rect(188f, 56f, 185f, 30f), "Volver al Menú Principal"))
                        ReturnToMainMenu();

                    if (!string.IsNullOrEmpty(copyFeedback) && Time.unscaledTime < copyFeedbackUntil)
                    {
                        var fb = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold };
                        fb.normal.textColor = new Color(0.55f, 0.98f, 0.65f);
                        GUI.Label(new Rect(382f, 60f, 220f, 24f), copyFeedback, fb);
                    }
                }
            }
            else if (menuVisible)
            {
                if (GUI.Button(new Rect(18f, 16f, 200f, 34f), "← Volver al Menú Principal"))
                    ReturnToMainMenu();
            }
        }

        // =====================================================================
        // INetworkRunnerCallbacks
        // =====================================================================
        public void OnPlayerJoined(NetworkRunner r, PlayerRef player) { }
        public void OnPlayerLeft(NetworkRunner r, PlayerRef player)
        {
            if (PirateWorldNetworkSync.Instance != null)
                PirateWorldNetworkSync.Instance.OnRemotePlayerLeft(player);
        }
        public void OnInput(NetworkRunner r, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner r, PlayerRef player, NetworkInput input) { }
        public void OnShutdown(NetworkRunner r, ShutdownReason shutdownReason)
        {
            IsConnecting = false;
            localSpawnedObject = null;
            localLobbyPlayerObj = null;
        }
        public void OnConnectedToServer(NetworkRunner r) { }
        public void OnDisconnectedFromServer(NetworkRunner r, NetDisconnectReason reason) { }
        public void OnConnectRequest(NetworkRunner r, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectFailed(NetworkRunner r, NetAddress remoteAddress, NetConnectFailedReason reason) { }
        public void OnUserSimulationMessage(NetworkRunner r, SimulationMessagePtr message) { }
        public void OnSessionListUpdated(NetworkRunner r, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner r, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner r, HostMigrationToken hostMigrationToken) { }
        public void OnReliableDataReceived(NetworkRunner r, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
        public void OnReliableDataProgress(NetworkRunner r, PlayerRef player, ReliableKey key, float progress) { }
        public void OnSceneLoadDone(NetworkRunner r) { }
        public void OnSceneLoadStart(NetworkRunner r) { }
        public void OnObjectExitAOI(NetworkRunner r, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner r, NetworkObject obj, PlayerRef player) { }
    }
}
