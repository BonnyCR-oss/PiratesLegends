using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Fusion;
using Fusion.Sockets;
using PirateLegends.CameraSystem;

namespace PirateLegends.Multiplayer
{
    /// <summary>
    /// Photon Fusion 2 (Shared Mode) Lobby & Spawner for SCN_Multiplayer_Arena.unity.
    /// Lets players choose their pirate name, room name, and any of the 4 elemental characters!
    /// </summary>
    public sealed class MultiplayerArenaLobby : MonoBehaviour, INetworkRunnerCallbacks
    {
        [Header("Character Prefabs (0=Fuego, 1=Hielo, 2=Viento, 3=Rayo)")]
        [SerializeField] private GameObject[] characterPrefabs;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private ThirdPersonOrbitCamera orbitCamera;

        public static string LocalPlayerName { get; private set; } = "Pirata";

        private readonly string[] charNames = { "Pirata de Fuego", "Pirata de Hielo", "Pirata de Viento", "Pirata de Rayo" };
        private int selectedChar;
        private string playerName = "Pirata";
        private string roomName = "SalaPirata01";
        private string statusText = "Photon Fusion 2 listo. Elige personaje y conecta a una sala.";
        private bool connecting;
        private bool inSession;

        private NetworkRunner runner;

        public void Configure(GameObject[] prefabs, Transform[] spawns, ThirdPersonOrbitCamera cam)
        {
            characterPrefabs = prefabs;
            spawnPoints = spawns;
            orbitCamera = cam;
        }

        private void Start()
        {
            playerName = "Pirata_" + UnityEngine.Random.Range(100, 999);
            if (orbitCamera) orbitCamera.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private async void StartFusionSharedSession()
        {
            if (runner != null || connecting) return;
            connecting = true;
            LocalPlayerName = string.IsNullOrWhiteSpace(playerName) ? "Pirata" : playerName.Trim();
            string targetRoom = string.IsNullOrWhiteSpace(roomName) ? "SalaPirata01" : roomName.Trim();
            statusText = $"Conectando a sala '{targetRoom}' (Shared Mode)...";

            runner = gameObject.AddComponent<NetworkRunner>();
            runner.ProvideInput = true;
            runner.AddCallbacks(this);

            var sceneMgr = gameObject.GetComponent<NetworkSceneManagerDefault>() ?? gameObject.AddComponent<NetworkSceneManagerDefault>();
            var args = new StartGameArgs
            {
                GameMode = GameMode.Shared,
                SessionName = targetRoom,
                Scene = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex),
                SceneManager = sceneMgr
            };

            var res = await runner.StartGame(args);
            connecting = false;

            if (res.Ok)
            {
                inSession = true;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                statusText = $"Conectado a '{targetRoom}'!";
            }
            else
            {
                statusText = $"Error al conectar: {res.ShutdownReason}. Verifica tu App ID de Fusion.";
                if (runner) Destroy(runner);
                runner = null;
            }
        }

        private async void DisconnectSession()
        {
            if (runner != null)
            {
                await runner.Shutdown();
                if (runner) Destroy(runner);
                runner = null;
            }
            inSession = false;
            connecting = false;
            if (orbitCamera) orbitCamera.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            statusText = "Desconectado. Puedes cambiar personaje o sala.";
        }

        public void OnPlayerJoined(NetworkRunner r, PlayerRef player)
        {
            if (player != r.LocalPlayer) return;
            if (characterPrefabs == null || selectedChar >= characterPrefabs.Length || !characterPrefabs[selectedChar])
            {
                statusText = "Falta asignar el prefab del personaje seleccionado.";
                return;
            }

            var prefab = characterPrefabs[selectedChar];
            int idx = Mathf.Abs(player.RawEncoded) % Mathf.Max(1, spawnPoints != null ? spawnPoints.Length : 1);
            Transform sp = (spawnPoints != null && spawnPoints.Length > 0) ? spawnPoints[idx] : null;
            Vector3 pos = sp ? sp.position : new Vector3(0f, 1.5f, -8f);
            Quaternion rot = sp ? sp.rotation : Quaternion.identity;

            r.Spawn(prefab, pos, rot, player);
        }

        public void OnPlayerLeft(NetworkRunner r, PlayerRef player) { }
        public void OnInput(NetworkRunner r, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner r, PlayerRef player, NetworkInput input) { }
        public void OnShutdown(NetworkRunner r, ShutdownReason shutdownReason)
        {
            inSession = false;
            connecting = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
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

        private void OnGUI()
        {
            if (inSession)
            {
                // Compact live multiplayer status badge in top-left corner
                int playerCount = 0;
                if (runner != null && runner.IsRunning)
                    foreach (var _ in runner.ActivePlayers) playerCount++;
                int pingMs = runner != null && runner.IsRunning ? Mathf.RoundToInt((float)(runner.GetPlayerRtt(runner.LocalPlayer) * 1000.0)) : 0;

                GUI.color = new Color(0.04f, 0.08f, 0.14f, 0.85f);
                GUI.DrawTexture(new Rect(14f, 14f, 360f, 34f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(24f, 20f, 340f, 24f), $"Sala: {roomName}  |  Jugadores: {playerCount}  |  Ping: {pingMs}ms  |  [ESC]");

                if (Cursor.lockState != CursorLockMode.Locked)
                {
                    if (GUI.Button(new Rect(14f, 54f, 180f, 32f), "Reanudar (Bloquear Ratón)"))
                    {
                        Cursor.lockState = CursorLockMode.Locked;
                        Cursor.visible = false;
                    }
                    if (GUI.Button(new Rect(202f, 54f, 172f, 32f), "Salir / Cambiar Pirata"))
                        DisconnectSession();
                }
                return;
            }

            float w = 450f, h = 365f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            GUI.color = new Color(0.05f, 0.08f, 0.14f, 0.94f);
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(x + 20f, y + 16f, w - 40f, h - 32f));
            var title = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            GUILayout.Label("ARENA MULTIJUGADOR — PHOTON FUSION 2", title);
            GUILayout.Space(8f);

            GUILayout.Label("Tu Nombre Pirata:");
            playerName = GUILayout.TextField(playerName, 24);
            GUILayout.Space(6f);

            GUILayout.Label("Nombre de la Sala (mismo nombre para jugar juntos):");
            roomName = GUILayout.TextField(roomName, 32);
            GUILayout.Space(8f);

            GUILayout.Label("Elige tu Pirata Elemental:");
            selectedChar = GUILayout.SelectionGrid(selectedChar, charNames, 2);
            GUILayout.Space(14f);

            GUI.enabled = !connecting;
            if (GUILayout.Button(connecting ? "CONECTANDO..." : "CONECTAR Y ENTRAR A SALA (Shared Mode)", GUILayout.Height(40f)))
                StartFusionSharedSession();
            GUI.enabled = true;

            GUILayout.Space(10f);
            var st = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 11 };
            st.normal.textColor = new Color(0.75f, 0.92f, 1f);
            GUILayout.Label(statusText, st);
            GUILayout.EndArea();
        }
    }
}
