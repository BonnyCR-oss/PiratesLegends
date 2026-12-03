using PirateLegends.Player;
using PirateLegends.World;
using UnityEngine;

namespace PirateLegends.Ships
{
    [DefaultExecutionOrder(-150)]
    public sealed class PirateShipHelm : MonoBehaviour
    {
        [SerializeField] private PlayerLocomotion player;
        [SerializeField] private Transform wheel;
        [SerializeField] private Terrain island;
        [SerializeField] private Terrain[] islands;
        [SerializeField] private OceanWeather weather;
        [SerializeField] private Transform dockBoardingPoint;
        [SerializeField] private Transform[] dockBoardingPoints;
        [SerializeField] private Transform deckBoardingPoint;
        [SerializeField] private Transform cabinDoorLeft;
        [SerializeField] private Transform cabinDoorRight;
        private const float ReferenceHullScale = .65f;
        private Vector3 berth;
        private float hullScale;
        private Quaternion heading, leftDoorRest, rightDoorRest;
        private float pitch, roll, doorProgress;
        private float pitchVelocity, rollVelocity, heaveOffset, heaveVelocity, turnRate, driftVelocity;
        private bool doorsOpen;
        [SerializeField] private float forwardSpeed = 28f;
        [SerializeField] private float reverseSpeed = 10f;
        [SerializeField] private float turnSpeed = 38f;
        private PlayerInputReader input;
        private Matrix4x4 previousWorldToLocal;
        private Quaternion wheelRest;
        private Vector3 wheelAxis;
        private float throttle, speed, wheelAngle;

        public bool IsSteering { get; private set; }
        public bool NetworkControlled { get; set; }
        public bool IsHelmBlockedByRemote { get; set; }
        public string RemoteDriverName { get; set; }
        public System.Action<bool> OnLocalHelmToggleRequest;
        public bool CanTakeHelm => player && player.RidingShip == this
            && !IsHelmBlockedByRemote
            && (wheel.position - (player.transform.position + Vector3.up)).sqrMagnitude < 4f;
        public bool IsNearWheel => player && player.RidingShip == this
            && (wheel.position - (player.transform.position + Vector3.up)).sqrMagnitude < 4f;
        public float Speed => speed;
        public float WheelAngle => wheelAngle;
        public float MaxForwardSpeed => forwardSpeed;
        public float NormalizedTurnRate => Mathf.Clamp(turnRate / Mathf.Max(1f, turnSpeed), -1f, 1f);
        private Transform ActiveDockBoardingPoint
        {
            get
            {
                Transform best = dockBoardingPoint;
                float bestSq = float.PositiveInfinity;
                Vector3 refPos = deckBoardingPoint ? deckBoardingPoint.position : transform.position;
                if (best) bestSq = Vector3.ProjectOnPlane(refPos - best.position, Vector3.up).sqrMagnitude;
                if (dockBoardingPoints != null)
                {
                    for (int i = 0; i < dockBoardingPoints.Length; i++)
                    {
                        var pt = dockBoardingPoints[i];
                        if (!pt) continue;
                        float sq = Vector3.ProjectOnPlane(refPos - pt.position, Vector3.up).sqrMagnitude;
                        if (sq < bestSq) { bestSq = sq; best = pt; }
                    }
                }
                return best;
            }
        }
        private bool IsAlongside
        {
            get
            {
                var dockPt = ActiveDockBoardingPoint;
                return dockPt && deckBoardingPoint && Mathf.Abs(speed) < .6f
                    && Vector3.ProjectOnPlane(deckBoardingPoint.position - dockPt.position, Vector3.up).sqrMagnitude < 10.5f * 10.5f;
            }
        }
        public bool CanBoard
        {
            get
            {
                var dockPt = ActiveDockBoardingPoint;
                return IsAlongside && dockPt && player.Grounded && !player.RidingShip
                    && (player.transform.position - dockPt.position).sqrMagnitude < 2.6f * 2.6f;
            }
        }
        public bool CanDisembark => IsAlongside && player.Grounded && player.RidingShip == this
            && (player.transform.position - deckBoardingPoint.position).sqrMagnitude < 2.2f * 2.2f;
        public bool CanUseCabinDoors => cabinDoorLeft && cabinDoorRight && player.RidingShip == this
            && ((cabinDoorLeft.position + cabinDoorRight.position) * .5f
                - (player.transform.position + Vector3.up)).sqrMagnitude < 1.9f * 1.9f;
        public bool CabinDoorsOpen => doorsOpen;
        public Quaternion RotationDelta { get; private set; } = Quaternion.identity;

        public void BindPlayer(PlayerLocomotion selectedPlayer)
        {
            ReleaseHelm();
            player = selectedPlayer;
            input = selectedPlayer.GetComponent<PlayerInputReader>();
            throttle = speed = 0;
        }

        private void Awake()
        {
            berth = transform.position;
            hullScale = transform.lossyScale.x / ReferenceHullScale;
            heading = transform.rotation;
            if (cabinDoorLeft) leftDoorRest = cabinDoorLeft.localRotation;
            if (cabinDoorRight) rightDoorRest = cabinDoorRight.localRotation;
            input = player.GetComponent<PlayerInputReader>();
            previousWorldToLocal = transform.worldToLocalMatrix;
            wheelRest = wheel.localRotation;
            wheelAxis = wheel.InverseTransformDirection(transform.forward);
        }

        public Vector3 CarryDelta(Vector3 worldPoint)
        {
            return transform.TransformPoint(previousWorldToLocal.MultiplyPoint3x4(worldPoint)) - worldPoint;
        }

        public Vector3 DeckRelativePosition(Vector3 worldPoint) => transform.InverseTransformPoint(worldPoint);
        public Vector3 DeckWorldPosition(Vector3 localPoint) => transform.TransformPoint(localPoint);

        public void ApplyNetworkTransform(Vector3 netPos, Quaternion netRot, float netSpeed, float netWheelAngle)
        {
            if (IsSteering) return;
            // Guard against uninitialized zero quaternion or origin teleport!
            float qMag = netRot.x * netRot.x + netRot.y * netRot.y + netRot.z * netRot.z + netRot.w * netRot.w;
            if (qMag < 0.1f) return;
            netRot = Quaternion.Normalize(netRot);

            previousWorldToLocal = transform.worldToLocalMatrix;
            Quaternion oldHeading = heading;
            Vector3 flatFwd = Vector3.ProjectOnPlane(netRot * Vector3.forward, Vector3.up);
            if (flatFwd.sqrMagnitude > 0.001f)
                heading = Quaternion.LookRotation(flatFwd.normalized, Vector3.up);
            speed = netSpeed;
            wheelAngle = netWheelAngle;

            float lerpT = Mathf.Clamp01(Time.deltaTime * 16f);
            Vector3 nextPos = (transform.position - netPos).sqrMagnitude > 400f
                ? netPos
                : Vector3.Lerp(transform.position, netPos, lerpT);
            Quaternion nextRot = (transform.position - netPos).sqrMagnitude > 400f
                ? netRot
                : Quaternion.Slerp(transform.rotation, netRot, lerpT);

            transform.SetPositionAndRotation(nextPos, nextRot);
            RotationDelta = heading * Quaternion.Inverse(oldHeading);
            if (wheel) wheel.localRotation = wheelRest * Quaternion.AngleAxis(wheelAngle, wheelAxis);
            Physics.SyncTransforms();
        }

        public void SetRemoteSteeringGranted(bool granted)
        {
            if (granted)
            {
                IsSteering = true;
                if (player) player.SteeringLocked = true;
                if (input) input.ConsumeJump(float.PositiveInfinity);
            }
            else
            {
                ReleaseHelm();
            }
        }

        private void Update()
        {
            if (!player || !input) return;
            previousWorldToLocal = transform.worldToLocalMatrix;
            RotationDelta = Quaternion.identity;
            if (IsSteering && player.RidingShip != this)
            {
                ReleaseHelm();
                OnLocalHelmToggleRequest?.Invoke(false);
            }

            bool canUseHelm = IsSteering || CanTakeHelm;
            bool canUseDoors = CanUseCabinDoors;
            bool boarding = CanBoard;
            bool disembarking = CanDisembark;
            Transform transferPoint = null;
            if (!player.MovementLocked && (canUseHelm || canUseDoors || boarding || disembarking) && input.ConsumeInteract())
            {
                if (canUseHelm)
                {
                    if (IsSteering)
                    {
                        ReleaseHelm();
                        OnLocalHelmToggleRequest?.Invoke(false);
                    }
                    else if (NetworkControlled && OnLocalHelmToggleRequest != null)
                    {
                        OnLocalHelmToggleRequest.Invoke(true);
                    }
                    else
                    {
                        IsSteering = true;
                        player.SteeringLocked = true;
                        input.ConsumeJump(float.PositiveInfinity);
                    }
                }
                else if (canUseDoors) doorsOpen = !doorsOpen;
                else transferPoint = boarding ? deckBoardingPoint : ActiveDockBoardingPoint;
            }

            float dt = Time.deltaTime;
            if (NetworkControlled && !IsSteering)
            {
                AnimateCabinDoors(dt);
                if (transferPoint) player.TransferTo(transferPoint.position);
                return;
            }
            float steering = IsSteering ? input.Move.x : 0f;
            if (IsSteering)
            {
                if (input.ConsumeJump(.15f))
                {
                    throttle = 0f;
                    speed = Mathf.MoveTowards(speed, 0f, dt * 16f);
                }
                else if (Mathf.Abs(input.Move.y) > .1f)
                {
                    throttle = Mathf.MoveTowards(throttle, Mathf.Sign(input.Move.y), dt * 1.4f * Mathf.Abs(input.Move.y));
                }
                else
                {
                    // Natural water drag when not pressing W/S at the helm
                    throttle = Mathf.MoveTowards(throttle, 0f, dt * .55f);
                }
            }
            else
            {
                // When the player leaves the helm, sails slacken and the ship coasts to a smooth stop
                throttle = Mathf.MoveTowards(throttle, 0f, dt * .85f);
            }

            float targetSpeed = throttle * (throttle < 0f ? reverseSpeed : forwardSpeed);
            float accelRate = Mathf.Abs(targetSpeed) > Mathf.Abs(speed) ? 7.5f : (IsSteering ? 5.2f : 6.0f);
            speed = Mathf.MoveTowards(speed, targetSpeed, dt * accelRate);
            Quaternion oldHeading = heading;
            float speedFactor = Mathf.Clamp01(Mathf.Abs(speed) / 2.2f);
            float targetTurn = steering * turnSpeed * speedFactor;
            turnRate = Mathf.Lerp(turnRate, targetTurn, 1f - Mathf.Exp(-5.5f * dt));
            heading = Quaternion.AngleAxis(turnRate * Mathf.Sign(Mathf.Abs(speed) > .05f ? speed : 1f) * dt, Vector3.up) * oldHeading;
            // Subtle hydrodynamic leeway/drift when turning hard at high speed
            float targetDrift = -turnRate * .045f * Mathf.Clamp01(Mathf.Abs(speed) / forwardSpeed);
            driftVelocity = Mathf.Lerp(driftVelocity, targetDrift, 1f - Mathf.Exp(-4f * dt));
            Vector3 velocityWorld = heading * (Vector3.forward * speed + Vector3.right * driftVelocity);
            Vector3 position = transform.position + velocityWorld * dt;
            if (Mathf.Abs(speed) > .001f && !HasClearWater(position, heading))
            {
                speed = throttle = turnRate = driftVelocity = 0f;
                position = transform.position;
                heading = oldHeading;
            }
            if (weather) ApplySwell(ref position, dt);

            Quaternion rotation = heading * Quaternion.Euler(pitch, 0f, roll);
            transform.SetPositionAndRotation(position, rotation);
            // Carry the passenger with the whole hull, but keep the character upright.
            RotationDelta = heading * Quaternion.Inverse(oldHeading);
            AnimateCabinDoors(dt);
            Physics.SyncTransforms();
            if (transferPoint) player.TransferTo(transferPoint.position);

            wheelAngle = Mathf.MoveTowards(wheelAngle, steering * 70f, 230f * dt);
            wheel.localRotation = wheelRest * Quaternion.AngleAxis(wheelAngle, wheelAxis);
        }

        private void ApplySwell(ref Vector3 position, float dt)
        {
            float halfLength = 10.5f * hullScale;
            float halfBeam = 3.6f * hullScale;
            Vector3 fwd = heading * Vector3.forward;
            Vector3 right = heading * Vector3.right;

            // 8-point hull sampling across bow, midship, stern, port and starboard
            float bow = weather.HeightAt(position + fwd * halfLength);
            float forwardMid = weather.HeightAt(position + fwd * (halfLength * .45f));
            float aftMid = weather.HeightAt(position - fwd * (halfLength * .45f));
            float stern = weather.HeightAt(position - fwd * halfLength);
            float starboardFwd = weather.HeightAt(position + fwd * (halfLength * .35f) + right * halfBeam);
            float portFwd = weather.HeightAt(position + fwd * (halfLength * .35f) - right * halfBeam);
            float starboardAft = weather.HeightAt(position - fwd * (halfLength * .35f) + right * halfBeam);
            float portAft = weather.HeightAt(position - fwd * (halfLength * .35f) - right * halfBeam);

            float starboard = (starboardFwd + starboardAft) * .5f;
            float port = (portFwd + portAft) * .5f;
            float surface = (bow * .18f + forwardMid * .22f + aftMid * .22f + stern * .18f + starboard * .10f + port * .10f);

            // Dynamic bow lift under sail power + wave crest surfing
            float speedRatio = Mathf.Clamp(speed / Mathf.Max(1f, forwardSpeed), -1f, 1f);
            float dynamicBowLift = speedRatio * 2.1f;
            float wavePitch = Mathf.Atan2((stern + aftMid * .5f) - (bow + forwardMid * .5f), 2.6f * halfLength) * Mathf.Rad2Deg * 1.65f;
            float pitchTarget = Mathf.Clamp(wavePitch - dynamicBowLift, -11f, 11f);

            // Dynamic wind/rudder heeling (leaning into/against the turn under speed) + wave roll
            float waveRoll = Mathf.Atan2(starboard - port, 2f * halfBeam) * Mathf.Rad2Deg * 1.85f;
            float turnHeel = -NormalizedTurnRate * Mathf.Abs(speedRatio) * 6.8f;
            float rollTarget = Mathf.Clamp(waveRoll + turnHeel, -14f, 14f);

            // Second-order spring-damper for realistic hull inertia on pitch, roll, and heave
            float springPitch = 14f, dampPitch = 5.2f;
            pitchVelocity += ((pitchTarget - pitch) * springPitch - pitchVelocity * dampPitch) * dt;
            pitch = Mathf.Clamp(pitch + pitchVelocity * dt, -12f, 12f);

            float springRoll = 12f, dampRoll = 4.4f;
            rollVelocity += ((rollTarget - roll) * springRoll - rollVelocity * dampRoll) * dt;
            roll = Mathf.Clamp(roll + rollVelocity * dt, -15f, 15f);

            // Hydrodynamic squat + wave heave buoyancy
            float dynamicHeave = Mathf.Abs(speedRatio) * .16f * Mathf.Sin(Time.time * 2.4f);
            float targetY = berth.y + surface + dynamicHeave;
            float springHeave = 16f, dampHeave = 6.0f;
            heaveVelocity += ((targetY - position.y) * springHeave - heaveVelocity * dampHeave) * dt;
            position.y += heaveVelocity * dt;
        }


        private bool HasClearWater(Vector3 position, Quaternion rotation)
        {
            float sea = weather ? weather.SeaLevel : 0f;
            for (int section = -2; section <= 2; section++)
            for (int side = -1; side <= 1; side++)
            {
                Vector3 point = position + rotation * (new Vector3(side * 3.2f, 0f, 1.2f + section * 6.5f) * hullScale);
                float bed = weather ? weather.SampleSeabed(point)
                    : (island ? island.SampleHeight(point) + island.transform.position.y : -12f);
                if (bed > sea - 2.6f) return false;
            }
            return true;
        }

        private void ReleaseHelm()
        {
            IsSteering = false;
            if (player) player.SteeringLocked = false;
        }

        private void OnDisable() => ReleaseHelm();


        private void AnimateCabinDoors(float dt)
        {
            if (!cabinDoorLeft || !cabinDoorRight) return;
            if (!doorsOpen && doorProgress > 0f && IsCabinDoorwayOccupied()) return;
            doorProgress = Mathf.MoveTowards(doorProgress, doorsOpen ? 1f : 0f, dt / .55f);
            float angle = Mathf.SmoothStep(0f, 95f, doorProgress);
            cabinDoorLeft.localRotation = leftDoorRest * Quaternion.AngleAxis(angle, Vector3.up);
            cabinDoorRight.localRotation = rightDoorRest * Quaternion.AngleAxis(-angle, Vector3.up);
        }

        private bool IsCabinDoorwayOccupied()
        {
            Vector3 center = (cabinDoorLeft.position + cabinDoorRight.position) * .5f;
            Vector3 offset = player.transform.position + Vector3.up - center;
            float across = Vector3.Dot(offset, transform.right);
            float along = Vector3.Dot(offset, transform.forward);
            float height = Vector3.Dot(offset, transform.up);
            return Mathf.Abs(across) < 1.45f && along > -1.45f && along < .42f
                && Mathf.Abs(height) < 1.9f;
        }
    }
}
