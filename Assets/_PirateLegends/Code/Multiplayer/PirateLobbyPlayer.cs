using System.Collections.Generic;
using UnityEngine;
using Fusion;

namespace PirateLegends.Multiplayer
{
    /// <summary>
    /// Lightweight networked player slot in the Pre-Match Co-Op Waiting Room Lobby (Photon Fusion 2 Shared Mode).
    /// Syncs PlayerName, chosen elemental character (0=Fuego, 1=Hielo, 2=Viento, 3=Rayo), Ready state, Host flag,
    /// and broadcasts the Host's "Start Match" command to all crew members simultaneously!
    /// </summary>
    public sealed class PirateLobbyPlayer : NetworkBehaviour
    {
        public static readonly List<PirateLobbyPlayer> All = new List<PirateLobbyPlayer>();
        public static PirateLobbyPlayer Local { get; private set; }

        [Networked] public NetworkString<_32> PlayerName { get; set; }
        [Networked] public int SelectedCharacter { get; set; }
        [Networked] public NetworkBool IsReady { get; set; }
        [Networked] public NetworkBool IsHostCreator { get; set; }

        public override void Spawned()
        {
            DontDestroyOnLoad(gameObject);
            if (!All.Contains(this)) All.Add(this);

            if (Object.HasStateAuthority)
            {
                Local = this;
                PlayerName = PirateSessionManager.LocalPlayerName;
                SelectedCharacter = PirateSessionManager.Instance ? PirateSessionManager.Instance.SelectedCharacterIndex : 0;
                IsReady = false;
                IsHostCreator = PirateSessionManager.Instance != null && PirateSessionManager.Instance.IsRoomCreator;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            All.Remove(this);
            if (Local == this) Local = null;
        }

        private void OnDestroy()
        {
            All.Remove(this);
            if (Local == this) Local = null;
        }

        public void SetCharacter(int charIndex)
        {
            if (Object == null || !Object.IsValid || !Object.HasStateAuthority) return;
            SelectedCharacter = Mathf.Clamp(charIndex, 0, 3);
            if (PirateSessionManager.Instance) PirateSessionManager.Instance.SelectedCharacterIndex = SelectedCharacter;
        }

        public void ToggleReady()
        {
            if (Object == null || !Object.IsValid || !Object.HasStateAuthority) return;
            IsReady = !IsReady;
        }

        public void TriggerStartMatch()
        {
            if (Object == null || !Object.IsValid || !Object.HasStateAuthority || !IsHostCreator) return;
            RPC_StartArchipelagoMatch();
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_StartArchipelagoMatch()
        {
            if (PirateSessionManager.Instance != null)
                PirateSessionManager.Instance.OnLobbyStartMatchReceived();
        }
    }
}
