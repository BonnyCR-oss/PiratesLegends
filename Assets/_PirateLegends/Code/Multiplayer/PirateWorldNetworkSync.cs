using UnityEngine;
using Fusion;
using PirateLegends.Ships;
using PirateLegends.World;

namespace PirateLegends.Multiplayer
{
    /// <summary>
    /// Photon Fusion 2 (Shared Mode) World & Ship Synchronizer for SCN_Archipelago_Prototype.
    /// - Uses native Shared Mode StateAuthority transfer when a player takes the ship's helm so there is ZERO RPC spam
    ///   and 60Hz smooth ship position, rotation, waterline height, and wheel angle sync for ALL players!
    /// - Only ONE player can steer the helm at a time; all others can freely board, walk on deck, and ride along smoothly.
    /// - Synchronizes OceanWeather across ALL players.
    /// </summary>
    public sealed class PirateWorldNetworkSync : NetworkBehaviour
    {
        public static PirateWorldNetworkSync Instance { get; private set; }

        // Weather state
        [Networked] public float NetHour { get; set; }
        [Networked] public int NetWeatherKind { get; set; }
        [Networked] public float NetStorm { get; set; }
        [Networked] public float NetCloud { get; set; }
        [Networked] public NetworkBool WeatherSynced { get; set; }

        // Ship state & Exclusive Helm Driver
        [Networked] public Vector3 NetShipPos { get; set; }
        [Networked] public Quaternion NetShipRot { get; set; }
        [Networked] public float NetShipSpeed { get; set; }
        [Networked] public float NetWheelAngle { get; set; }
        [Networked] public NetworkBool ShipSynced { get; set; }
        [Networked] public PlayerRef HelmDriver { get; set; }
        [Networked] public NetworkString<_32> HelmDriverName { get; set; }

        private OceanWeather weather;
        private PirateShipHelm ship;
        private bool pendingTakeAuthority;

        public override void Spawned()
        {
            Instance = this;
            BindSceneObjects();

            if (Object.HasStateAuthority)
            {
                HelmDriver = PlayerRef.None;
                HelmDriverName = string.Empty;
                CaptureWeatherAndShip();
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

        private void CaptureWeatherAndShip()
        {
            if (weather)
            {
                NetHour = weather.Hour;
                NetWeatherKind = weather.WeatherKindInt;
                NetStorm = weather.RainAmount;
                NetCloud = weather.CloudAmount;
                WeatherSynced = true;
            }
            if (ship)
            {
                NetShipPos = ship.transform.position;
                NetShipRot = ship.transform.rotation;
                NetShipSpeed = ship.Speed;
                NetWheelAngle = ship.WheelAngle;
                ShipSynced = true;
            }
        }

        private void HandleLocalHelmRequest(bool wantsToSteer)
        {
            if (Object == null || !Object.IsValid || Runner == null) return;
            if (wantsToSteer)
            {
                // Reject immediately if another player already holds the wheel
                if (HelmDriver != PlayerRef.None && HelmDriver != Runner.LocalPlayer)
                    return;

                if (Object.HasStateAuthority)
                {
                    HelmDriver = Runner.LocalPlayer;
                    HelmDriverName = PirateSessionManager.LocalPlayerName;
                    ship?.SetRemoteSteeringGranted(true);
                }
                else
                {
                    // Request StateAuthority cleanly in Shared Mode so we drive NetShipPos/NetShipRot natively at 60Hz!
                    pendingTakeAuthority = true;
                    Object.RequestStateAuthority();
                }
            }
            else
            {
                pendingTakeAuthority = false;
                if (Object.HasStateAuthority && HelmDriver == Runner.LocalPlayer)
                {
                    HelmDriver = PlayerRef.None;
                    HelmDriverName = string.Empty;
                }
                else if (HelmDriver == Runner.LocalPlayer)
                {
                    RPC_ReleaseHelm(Runner.LocalPlayer);
                }
            }
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReleaseHelm(PlayerRef driver)
        {
            if (HelmDriver == driver)
            {
                HelmDriver = PlayerRef.None;
                HelmDriverName = string.Empty;
            }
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

            // Complete helm grant the exact tick we receive StateAuthority!
            if (pendingTakeAuthority && Object.HasStateAuthority)
            {
                pendingTakeAuthority = false;
                if (HelmDriver == PlayerRef.None || HelmDriver == Runner.LocalPlayer)
                {
                    HelmDriver = Runner.LocalPlayer;
                    HelmDriverName = PirateSessionManager.LocalPlayerName;
                    ship?.SetRemoteSteeringGranted(true);
                }
            }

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
                    WeatherSynced = true;
                }
                else if (WeatherSynced)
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

                if (Object.HasStateAuthority)
                {
                    // If our local player stopped steering, clear HelmDriver
                    if (localIsDriver && !ship.IsSteering)
                    {
                        HelmDriver = PlayerRef.None;
                        HelmDriverName = string.Empty;
                    }
                    // Authoritatively publish the ship's true floating position, rotation, speed & wheel angle!
                    NetShipPos = ship.transform.position;
                    NetShipRot = ship.transform.rotation;
                    NetShipSpeed = ship.Speed;
                    NetWheelAngle = ship.WheelAngle;
                    ShipSynced = true;
                }
            }
        }

        private void Update()
        {
            if (Object == null || !Object.IsValid || !ship) return;
            if (!ShipSynced) return;

            bool localIsDriver = Runner != null && HelmDriver == Runner.LocalPlayer && ship.IsSteering;
            if (!localIsDriver && !Object.HasStateAuthority)
            {
                ship.ApplyNetworkTransform(NetShipPos, NetShipRot, NetShipSpeed, NetWheelAngle);
            }
        }
    }
}
