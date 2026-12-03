using UnityEngine;
using UnityEngine.InputSystem;
using PirateLegends.CameraSystem;
using PirateLegends.Player;

namespace PirateLegends.Ships
{
    /// <summary>
    /// Interactive 3D Pirate Naval Cannon mounted on port or starboard of La Desobediente.
    /// - Walk up on deck and press [E] to mount & manually aim with glowing ballistic arc!
    /// - ALSO supports quick Broadside firing directly from the Helm ([Left Click] Port / [F] Starboard)
    ///   so solo players can both sail and fire thunderous broadsides seamlessly!
    /// </summary>
    public sealed class ShipCannonStation : MonoBehaviour
    {
        [SerializeField] private bool isPortSide = true; // true = Left (Babor), false = Right (Estribor)
        [SerializeField] private Transform barrelPivot;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private GameObject cannonballPrefab;
        [SerializeField] private float launchSpeed = 52f;
        [SerializeField] private float reloadSeconds = 2.4f;
        [SerializeField] private float cannonDamage = 75f;

        private ShipHealth ownerShip;
        private PirateShipHelm ownerHelm;
        private LineRenderer arcLine;
        private AudioClip fireClip;

        private bool isManned;
        private PlayerLocomotion gunner;
        private PlayerInputReader gunnerInput;
        private float aimYaw;   // -38..+38 deg
        private float aimPitch = 10f; // -4..+26 deg
        private float reloadTimer;
        private float recoilOffset;
        private Vector3 barrelRestLocalPos;

        public static ShipCannonStation ActiveMannedCannon { get; private set; }
        public bool IsPortSide => isPortSide;
        public bool IsReady => reloadTimer <= 0f;
        public bool IsManned => isManned;

        public void Configure(bool portSide, Transform barrel, Transform muzzle, GameObject ballPrefab)
        {
            isPortSide = portSide;
            barrelPivot = barrel;
            muzzlePoint = muzzle;
            cannonballPrefab = ballPrefab;
        }

        private void Awake()
        {
            ownerShip = GetComponentInParent<ShipHealth>();
            ownerHelm = GetComponentInParent<PirateShipHelm>();
            fireClip = Resources.Load<AudioClip>("Audio/Naval/SFX_Naval_CannonFire");
            if (barrelPivot) barrelRestLocalPos = barrelPivot.localPosition;

            // Ballistic aim preview arc (visible while manning cannon!)
            var arcGo = new GameObject("BallisticArc");
            arcGo.transform.SetParent(transform, false);
            arcLine = arcGo.AddComponent<LineRenderer>();
            arcLine.positionCount = 22;
            arcLine.startWidth = 0.14f;
            arcLine.endWidth = 0.04f;
            arcLine.useWorldSpace = true;
            arcLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var m = new Material(shader);
            m.color = new Color(1f, 0.84f, 0.32f, 0.82f);
            arcLine.sharedMaterial = m;
            arcLine.enabled = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (reloadTimer > 0f) reloadTimer = Mathf.Max(0f, reloadTimer - dt);

            // Smooth barrel recoil recovery
            if (recoilOffset > 0f)
            {
                recoilOffset = Mathf.MoveTowards(recoilOffset, 0f, dt * 2.2f);
                if (barrelPivot)
                    barrelPivot.localPosition = barrelRestLocalPos - Vector3.forward * recoilOffset;
            }

            if (barrelPivot)
                barrelPivot.localRotation = Quaternion.Euler(-aimPitch, aimYaw, 0f);

            var keys = Keyboard.current;
            var mouse = Mouse.current;

            // 1. Manned Cannon Mode
            if (isManned)
            {
                if (gunner) gunner.MovementLocked = true;
                if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    aimYaw   = Mathf.Clamp(aimYaw   + delta.x * 0.14f, -38f, 38f);
                    aimPitch = Mathf.Clamp(aimPitch - delta.y * 0.12f, -4f,  26f);
                }
                UpdateBallisticArc();

                if ((mouse != null && mouse.leftButton.wasPressedThisFrame) || (keys != null && keys.spaceKey.wasPressedThisFrame))
                    FireCannon();

                if (keys != null && (keys.eKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame))
                    DismountCannon();
                return;
            }

            // 2. Check mounting cannon on deck with [E] (only when not steering helm & no breach closer)
            if (ActiveMannedCannon == null && ownerHelm && !ownerHelm.IsSteering && keys != null && keys.eKey.wasPressedThisFrame)
            {
                var ph = PlayerHealth.Active;
                if (ph && (ph.transform.position - transform.position).sqrMagnitude < 2.8f * 2.8f)
                {
                    // Don't hijack if repairing a nearby breach
                    if (!ownerShip || !ownerShip.TryGetNearestActiveBreach(ph.transform.position, 2.5f, out _))
                        MountCannon(ph.GetComponent<PlayerLocomotion>(), ph.GetComponent<PlayerInputReader>());
                }
            }

            // 3. Solo-friendly Broadside Fire directly from the Helm!
            //    [Left Click] = Port Broadside (Babor) | [F] = Starboard Broadside (Estribor)
            if (ownerHelm && ownerHelm.IsSteering && Cursor.lockState == CursorLockMode.Locked)
            {
                bool wantPort = mouse != null && mouse.leftButton.wasPressedThisFrame;
                bool wantStbd = keys != null && keys.fKey.wasPressedThisFrame;
                if ((isPortSide && wantPort) || (!isPortSide && wantStbd))
                {
                    aimYaw = Random.Range(-3f, 3f);
                    aimPitch = 11f;
                    FireCannon();
                }
            }
        }

        private void MountCannon(PlayerLocomotion loco, PlayerInputReader reader)
        {
            if (!loco) return;
            isManned = true;
            ActiveMannedCannon = this;
            gunner = loco;
            gunnerInput = reader;
            gunner.MovementLocked = true;
            if (arcLine) arcLine.enabled = true;
        }

        private void DismountCannon()
        {
            isManned = false;
            if (ActiveMannedCannon == this) ActiveMannedCannon = null;
            if (gunner) gunner.MovementLocked = false;
            gunner = null;
            gunnerInput = null;
            if (arcLine) arcLine.enabled = false;
        }

        public void FireCannon()
        {
            if (reloadTimer > 0f || !muzzlePoint) return;
            reloadTimer = reloadSeconds;
            recoilOffset = 0.55f;

            Vector3 spawnPos = muzzlePoint.position;
            Vector3 launchDir = muzzlePoint.forward;

            // Spawn 3D Iron Cannonball!
            GameObject ballGo = cannonballPrefab
                ? Instantiate(cannonballPrefab, spawnPos, Quaternion.LookRotation(launchDir))
                : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballGo.name = "Player_NavalCannonball";
            ballGo.transform.position = spawnPos;
            foreach (var col in ballGo.GetComponentsInChildren<Collider>()) Destroy(col);

            var proj = ballGo.AddComponent<NavalCannonball>();
            proj.Launch(launchDir * launchSpeed, ownerShip, cannonDamage, 0f, enemy: false);

            // AAA 100% URP-Safe Gunpowder Muzzle Blast + Heat Distortion + Smoke + Sparks + Boom SFX!
            NavalCannonball.SpawnCannonMuzzleBlast(spawnPos, launchDir, isEnemy: false);
            if (fireClip) AudioSource.PlayClipAtPoint(fireClip, spawnPos, 0.92f);

            var cam = Camera.main ? Camera.main.GetComponent<ThirdPersonOrbitCamera>() : null;
            if (cam) cam.AddImpulse(0.11f, 0.22f);
        }

        private void UpdateBallisticArc()
        {
            if (!arcLine || !muzzlePoint) return;
            Vector3 p0 = muzzlePoint.position;
            Vector3 v0 = muzzlePoint.forward * launchSpeed;
            const float g = -18f;
            int count = arcLine.positionCount;
            for (int i = 0; i < count; i++)
            {
                float t = i * 0.14f;
                Vector3 pt = p0 + v0 * t + Vector3.up * (0.5f * g * t * t);
                if (pt.y < 0.05f) pt.y = 0.05f;
                arcLine.SetPosition(i, pt);
            }
        }
    }
}
