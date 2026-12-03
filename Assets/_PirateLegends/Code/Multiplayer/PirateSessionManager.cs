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
    /// SCN_OpeningCinematic -> SCN_InterfaceTest (Main Menu) -> SCN_Archipelago_Prototype (Gameplay).
    /// - Handles Solo and Multiplayer (Photon Fusion 2 Shared Mode with 6-char room codes).
    /// - Spawns/despawns the local player's chosen elemental pirate prefab over the network.
    /// - Renders a sleek top-left session badge + quick Return-to-Menu / Copy-Code controls when cursor is free.
    /// </summary>
    public sealed class PirateSessionManager : MonoBehaviour, INetworkRunnerCallbacks
    {
        public const string MainMenuSceneName = "SCN_InterfaceTest";
        public const string ArchipelagoSceneName = "SCN_Archipelago_Prototype";

        public static PirateSessionManager Instance { get; private set; }
        public static string LocalPlayerName { get; set; } = "Pirata";

        public bool IsMultiplayer { get; private set; }
        public string RoomCode { get; private set; } = "";
        public bool IsConnecting { get; private set; }
        public bool IsConnected => runner != null && runner.IsRunning;
        public string ConnectionStatus { get; private set; } = "Modo Solitario";

        private NetworkRunner runner;
        private NetworkObject localSpawnedObject;
        private bool pendingConnectOnArchipelago;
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
            RoomCode = string.Empty;
            pendingConnectOnArchipelago = false;
            ConnectionStatus = "Modo Solitario";
            PirateSceneTransition.TransitionToScene(ArchipelagoSceneName, "ZARPANDO AL ARCHIPIÉLAGO");
        }

        public async void BeginMultiplayerMatch(string roomCode)
        {
            await ShutdownRunnerAsync();
            IsMultiplayer = true;
            RoomCode = string.IsNullOrWhiteSpace(roomCode) ? "PIRATA" : roomCode.Trim().ToUpperInvariant();
            pendingConnectOnArchipelago = true;
            ConnectionStatus = $"Conectando a sala {RoomCode}...";
            PirateSceneTransition.TransitionToScene(ArchipelagoSceneName, $"CONECTANDO A SALA {RoomCode}");
        }

        public async void ReturnToMainMenu()
        {
            await ShutdownRunnerAsync();
            IsMultiplayer = false;
            RoomCode = string.Empty;
            pendingConnectOnArchipelago = false;
            ConnectionStatus = "Menú Principal";
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            PirateSceneTransition.TransitionToScene(MainMenuSceneName, "VOLVIENDO AL MENÚ PRINCIPAL");
        }

        private void OnUnitySceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == ArchipelagoSceneName && IsMultiplayer && pendingConnectOnArchipelago)
            {
                pendingConnectOnArchipelago = false;
                _ = ConnectFusionSharedAsync(RoomCode);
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
                Scene = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex),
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
                ConnectionStatus = $"Conectado · Sala {code}";
                Debug.Log($"[PirateSessionManager] Connected to Photon Fusion 2 Shared Mode room PL_{code}!");
            }
            else
            {
                ConnectionStatus = $"Sin conexión ({res.ShutdownReason}) · Modo local";
                Debug.LogWarning($"[PirateSessionManager] Fusion StartGame failed: {res.ShutdownReason}");
                await ShutdownRunnerAsync();
            }
        }

        public async Task ShutdownRunnerAsync()
        {
            DespawnLocalCharacter();
            if (runner != null)
            {
                var r = runner;
                runner = null;
                try { await r.Shutdown(); } catch { }
                if (r != null) Destroy(r.gameObject);
            }
            IsConnecting = false;
        }

        /// <summary>
        /// Spawns (or replaces) the local player's elemental pirate prefab over Photon Fusion 2.
        /// Returns the spawned GameObject, or null if not connected yet.
        /// </summary>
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
        // COMPACT SESSION HUD & RETURN-TO-MENU OVERLAY IN ARCHIPELAGO
        // =====================================================================
        private void OnGUI()
        {
            if (SceneManager.GetActiveScene().name != ArchipelagoSceneName) return;

            // Top-left compact badge showing Multiplayer room status (or solo Menu button when selector is open)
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
                GUI.color = new Color(0.05f, 0.08f, 0.14f, 0.88f);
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
        public void OnPlayerLeft(NetworkRunner r, PlayerRef player) { }
        public void OnInput(NetworkRunner r, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner r, PlayerRef player, NetworkInput input) { }
        public void OnShutdown(NetworkRunner r, ShutdownReason shutdownReason)
        {
            IsConnecting = false;
            localSpawnedObject = null;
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
