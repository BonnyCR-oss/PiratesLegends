using UnityEngine;
using Fusion;
using PirateLegends.Ships;
using PirateLegends.World;

namespace PirateLegends.Multiplayer
{
    /// <summary>
    /// Photon Fusion 2 (Shared Mode) World & Ship Synchronizer for SCN_Archipelago_Prototype.
    /// - Synchronizes OceanWeather (clock hour, weather kind, storm intensity, cloud coverage) across ALL players.
    /// - Synchronizes La Desobediente's position, rotation, and speed across ALL players.
    /// - Enforces EXCLUSIVE helm ownership: only ONE player can steer the wheel at a time while all other players
    ///   can freely board the ship, walk on deck, and ride smoothly along!
    /// </summary>
    public sealed class PirateWorldNetworkSync : NetworkBehaviour
    {
        public static PirateWorldNetworkSync Instance { get; private set; }

        // Weather state (authoritatively driven by StateAuthority)
        [Networked] public float NetHour { get; set; }
        [Networked] public int NetWeatherKind { get; set; }
        [Networked] public float NetStorm { get; set; }
        [Networked] public float NetCloud { get; set; }

        // Ship state & Exclusive Helm Driver
        [Networked] public Vector3 NetShipPos { get; set; }
        [Networked] public Quaternion NetShipRot { get; set; }
        [Networked] public float NetShipSpeed { get; set; }
        [Networked] public PlayerRef HelmDriver { get; set; }
        [Networked] public NetworkString<_32> HelmDriverName { get; set; }

        private OceanWeather weather;
        private PirateShipHelm ship;
        private bool shipInitialized;

        public override void Spawned()
        {
            Instance = this;
            BindSceneObjects();

            if (Object.HasStateAuthority)
            {
                HelmDriver = PlayerRef.None;
                HelmDriverName = string.Empty;
                if (weather)
                {
                    NetHour = weather.Hour;
                    NetWeatherKind = weather.WeatherKindInt;
                    NetStorm = weather.RainAmount;
                    NetCloud = weather.CloudAmount;
                }
                if (ship)
                {
                    NetShipPos = ship.transform.position;
                    NetShipRot = ship.transform.rotation;
                    NetShipSpeed = ship.Speed;
                    shipInitialized = true;
                }
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (ship)
            {
                ship.OnLocalHelmToggleRequest -= HandleLocalHelmRequest;
                ship.NetworkControlled = false;
                ship.IsHelmBlockedByRemote = false;
            }
            if (weather) weather.NetworkControlled = false;
            if (Instance == this) Instance = null;
        }

        private void BindSceneObjects()
        {
            if (!weather) weather = FindAnyObjectByType<OceanWeather>();
            if (!ship) ship = FindAnyObjectByType<PirateShipHelm>();
            if (ship)
            {
                ship.NetworkControlled = true;
                ship.OnLocalHelmToggleRequest -= HandleLocalHelmRequest;
                ship.OnLocalHelmToggleRequest += HandleLocalHelmRequest;
            }
        }

        private void HandleLocalHelmRequest(bool wantsToSteer)
        {
            if (Object == null || !Object.IsValid || Runner == null) return;
            RPC_RequestHelm(Runner.LocalPlayer, PirateSessionManager.LocalPlayerName, wantsToSteer);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestHelm(PlayerRef requester, NetworkString<_32> requesterName, NetworkBool wantsToSteer)
        {
            if (wantsToSteer)
            {
                if (HelmDriver == PlayerRef.None || HelmDriver == requester)
                {
                    HelmDriver = requester;
                    HelmDriverName = requesterName;
                    RPC_NotifyHelmResult(requester, true);
                }
                else
                {
                    RPC_NotifyHelmResult(requester, false);
                }
            }
            else if (HelmDriver == requester)
            {
                HelmDriver = PlayerRef.None;
                HelmDriverName = string.Empty;
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_NotifyHelmResult(PlayerRef target, NetworkBool granted)
        {
            if (Runner == null || target != Runner.LocalPlayer || !ship) return;
            ship.SetRemoteSteeringGranted(granted);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_PushShipState(PlayerRef sender, Vector3 pos, Quaternion rot, float speed)
        {
            if (sender != HelmDriver) return;
            NetShipPos = pos;
            NetShipRot = rot;
            NetShipSpeed = speed;
            shipInitialized = true;
        }

        public void OnRemotePlayerLeft(PlayerRef player)
        {
            if (Object != null && Object.IsValid && Object.HasStateAuthority && HelmDriver == player)
            {
                HelmDriver = PlayerRef.None;
                HelmDriverName = string.Empty;
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (Object == null || !Object.IsValid) return;
            if (!weather || !ship) BindSceneObjects();

            // 1. Weather Sync (StateAuthority -> All Peers)
            if (weather)
            {
                if (Object.HasStateAuthority)
                {
                    weather.NetworkControlled = false;
                    NetHour = weather.Hour;
                    NetWeatherKind = weather.WeatherKindInt;
                    NetStorm = weather.RainAmount;
                    NetCloud = weather.CloudAmount;
                }
                else
                {
                    weather.NetworkControlled = true;
                    weather.ApplyNetworkWeather(NetHour, NetWeatherKind, NetStorm, NetCloud);
                }
            }

            // 2. Ship & Exclusive Helm Sync
            if (ship)
            {
                bool localIsDriver = Runner != null && HelmDriver == Runner.LocalPlayer;
                bool remoteIsDriver = HelmDriver != PlayerRef.None && !localIsDriver;

                ship.NetworkControlled = true;
                ship.IsHelmBlockedByRemote = remoteIsDriver;
                ship.RemoteDriverName = HelmDriverName.Value;

                if (localIsDriver && ship.IsSteering)
                {
                    if (Object.HasStateAuthority)
                    {
                        NetShipPos = ship.transform.position;
                        NetShipRot = ship.transform.rotation;
                        NetShipSpeed = ship.Speed;
                        shipInitialized = true;
                    }
                    else
                    {
                        RPC_PushShipState(Runner.LocalPlayer, ship.transform.position, ship.transform.rotation, ship.Speed);
                    }
                }
                else if (Object.HasStateAuthority && HelmDriver == PlayerRef.None)
                {
                    // Keep moored ship synced from authority when nobody is steering
                    NetShipPos = ship.transform.position;
                    NetShipRot = ship.transform.rotation;
                    NetShipSpeed = ship.Speed;
                    shipInitialized = true;
                }
            }
        }

        private void Update()
        {
            if (Object == null || !Object.IsValid || !ship) return;
            bool localIsDriver = Runner != null && HelmDriver == Runner.LocalPlayer;
            if (!localIsDriver && (shipInitialized || NetShipPos.sqrMagnitude > 0.01f))
            {
                ship.ApplyNetworkTransform(NetShipPos, NetShipRot, NetShipSpeed);
            }
        }
    }
}
