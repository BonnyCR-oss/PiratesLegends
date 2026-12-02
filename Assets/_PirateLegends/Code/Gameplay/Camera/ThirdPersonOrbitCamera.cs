using UnityEngine;
using PirateLegends.Player;
using PirateLegends.Ships;

namespace PirateLegends.CameraSystem
{
    [RequireComponent(typeof(Camera))]
    public sealed class ThirdPersonOrbitCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Transform playerRoot;
        [SerializeField, Min(.5f)] private float distance = 4f;
        [SerializeField, Min(.01f)] private float sensitivity = .12f;
        [SerializeField] private float minPitch = -25f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private float pitch = 15f;
        [SerializeField] private float yaw;
        [SerializeField, Min(.05f)] private float collisionRadius = .2f;
        private readonly RaycastHit[] hits = new RaycastHit[16];
        private float currentDistance, distanceVelocity;
        private float helmBlend;
        private float helmFreeYaw, helmFreePitch, helmYawVel, helmPitchVel;
        private PlayerLocomotion locomotion;
        private PirateShipHelm lastHelm;
        private float impulseTime, impulseDuration, impulseStrength;
        private bool aiming;
        private float aimBlend;
        private Camera cam;
        private float baseFov = 60f;
        private float ignoreLookUntil;
        public void SetAiming(bool isAiming) => aiming = isAiming;
        public void AddImpulse(float strength, float duration)
        {
            impulseStrength = Mathf.Max(impulseStrength, Mathf.Clamp(strength, 0, .08f));
            impulseDuration = Mathf.Max(.01f, duration);
            impulseTime = impulseDuration;
        }
        public void SetOrbitParameters(float dist, float initialPitch)
        {
            distance = Mathf.Max(.5f, dist);
            pitch = Mathf.Clamp(initialPitch, minPitch, maxPitch);
            currentDistance = distance;
        }
        public void Configure(Transform follow, PlayerInputReader reader, Transform root)
        {
            target = follow; input = reader; playerRoot = root;
            locomotion = root.GetComponent<PlayerLocomotion>();
            yaw = root.eulerAngles.y;
            pitch = Mathf.Clamp(14f, minPitch, maxPitch);
            currentDistance = distance;
            ignoreLookUntil = Time.unscaledTime + 0.15f;
        }
        private void Awake()
        {
            currentDistance = distance;
            cam = GetComponent<Camera>();
            if (cam) baseFov = cam.fieldOfView;
            if (playerRoot) locomotion = playerRoot.GetComponent<PlayerLocomotion>();
        }
        private void LateUpdate()
        {
            if (!target || !input) return;
            PirateShipHelm ship = locomotion ? locomotion.RidingShip : null;
            bool steering = ship && ship.IsSteering;
            if (steering) lastHelm = ship;
            helmBlend = Mathf.MoveTowards(helmBlend, steering ? 1f : 0f, Time.deltaTime / .55f);
            Vector2 look = (steering || Time.unscaledTime < ignoreLookUntil) ? Vector2.zero : input.Look;
            yaw = Mathf.Repeat(yaw + look.x * sensitivity, 360f);
            pitch = Mathf.Clamp(pitch - look.y * sensitivity, minPitch, maxPitch);
            bool aimActive = aiming && !steering;
            aimBlend = Mathf.MoveTowards(aimBlend, aimActive ? 1f : 0f, Time.deltaTime / .18f);
            float smoothAim = Mathf.SmoothStep(0f, 1f, aimBlend);
            if (cam) cam.fieldOfView = Mathf.Lerp(baseFov, 46f, smoothAim);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 backward = rotation * Vector3.back;
            Vector3 shoulderPivot = target.position + rotation * new Vector3(0.68f * smoothAim, 0.22f * smoothAim, 0f);
            float desiredDist = Mathf.Lerp(distance, 2.20f, smoothAim);
            float allowedDistance = desiredDist;
            int count = Physics.SphereCastNonAlloc(shoulderPivot, collisionRadius, backward, hits,
                desiredDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (playerRoot && hits[i].collider.transform.IsChildOf(playerRoot)) continue;
                allowedDistance = Mathf.Min(allowedDistance, Mathf.Max(.05f, hits[i].distance - .05f));
            }
            currentDistance = allowedDistance < currentDistance ? allowedDistance :
                Mathf.SmoothDamp(currentDistance, allowedDistance, ref distanceVelocity, .09f);
            Vector3 position = shoulderPivot + backward * currentDistance;
            if (lastHelm && helmBlend > 0f)
            {
                if (steering && input.FreeLookHeld)
                {
                    Vector2 helmLook = input.Look;
                    helmFreeYaw = Mathf.Repeat(helmFreeYaw + helmLook.x * sensitivity + 180f, 360f) - 180f;
                    helmFreePitch = Mathf.Clamp(helmFreePitch - helmLook.y * sensitivity, -22f, 42f);
                    helmYawVel = helmPitchVel = 0f;
                }
                else
                {
                    // Smoothly return to the default ship helm overview angle once right-click is released
                    helmFreeYaw = Mathf.SmoothDampAngle(helmFreeYaw, 0f, ref helmYawVel, .24f);
                    helmFreePitch = Mathf.SmoothDamp(helmFreePitch, 0f, ref helmPitchVel, .24f);
                }

                Transform hull = lastHelm.transform;
                Vector3 focus = hull.position + hull.forward * 5f + Vector3.up * 4.5f;
                Vector3 baseOffset = -hull.forward * 41f + Vector3.up * 18f;
                Quaternion freeRot = Quaternion.AngleAxis(helmFreeYaw, Vector3.up) * Quaternion.AngleAxis(helmFreePitch, hull.right);
                Vector3 offset = freeRot * baseOffset;
                if (focus.y + offset.y < 2.2f) offset.y = 2.2f - focus.y;
                Vector3 overview = focus + offset;
                int obstacles = Physics.SphereCastNonAlloc(focus, .4f, offset.normalized, hits,
                    offset.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float clearance = offset.magnitude;
                for (int i = 0; i < obstacles; i++)
                {
                    Transform obstacle = hits[i].collider.transform;
                    if (obstacle.IsChildOf(hull) || (playerRoot && obstacle.IsChildOf(playerRoot))) continue;
                    clearance = Mathf.Min(clearance, Mathf.Max(1f, hits[i].distance - .4f));
                }
                overview = focus + offset.normalized * clearance;
                float blend = Mathf.SmoothStep(0f, 1f, helmBlend);
                position = Vector3.Lerp(position, overview, blend);
                rotation = Quaternion.Slerp(rotation, Quaternion.LookRotation(focus - overview), blend);
            }
            if (impulseTime > 0)
            {
                impulseTime = Mathf.Max(0, impulseTime - Time.deltaTime);
                float envelope = impulseTime / impulseDuration;
                Vector2 shake = new Vector2(Mathf.Sin(Time.time * 103), Mathf.Sin(Time.time * 127 + 1));
                position += rotation * new Vector3(shake.x, shake.y, 0) * (impulseStrength * envelope * envelope);
                if (impulseTime == 0) impulseStrength = 0;
            }
            transform.SetPositionAndRotation(position, rotation);
        }
    }
}
