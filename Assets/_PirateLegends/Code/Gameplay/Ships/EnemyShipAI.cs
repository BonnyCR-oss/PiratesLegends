using System.Collections;
using UnityEngine;
using PirateLegends.Player;

namespace PirateLegends.Ships
{
    /// <summary>
    /// Corona Negra Enemy Warship Naval AI:
    /// - Sails across the open ocean with realistic wave pitch/roll/heave
    /// - Circles La Desobediente at 58-82m to present its broadside
    /// - Fires staggered flaming cannonball volleys computed with real parabolic elevation!
    /// </summary>
    [RequireComponent(typeof(ShipHealth))]
    public sealed class EnemyShipAI : MonoBehaviour
    {
        [SerializeField] private Transform playerShip;
        [SerializeField] private GameObject cannonballPrefab;
        [SerializeField] private float sailSpeed = 13.5f;
        [SerializeField] private float turnSpeed = 24f;
        [SerializeField] private float preferredBroadsideRange = 66f;
        [SerializeField] private float volleyInterval = 5.5f;
        [SerializeField] private float shotSpeed = 48f;
        [SerializeField] private float shotDamage = 38f;

        private ShipHealth health;
        private AudioClip fireClip;
        private float volleyTimer = 3.5f;
        private float orbitDir = 1f;
        private float baseY;
        private bool boardedHold;

        public void SetBoardedHold(bool hold) => boardedHold = hold;

        public void Configure(Transform targetShip, GameObject ballPrefab)
        {
            playerShip = targetShip;
            cannonballPrefab = ballPrefab;
        }

        private void Awake()
        {
            health = GetComponent<ShipHealth>();
            fireClip = Resources.Load<AudioClip>("Audio/Naval/SFX_Naval_CannonFire");
            baseY = transform.position.y;
            orbitDir = Random.value > 0.5f ? 1f : -1f;
        }

        private void Update()
        {
            if (!health || !health.IsAlive || boardedHold) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (!playerShip)
            {
                var helm = FindAnyObjectByType<PirateShipHelm>();
                if (helm) playerShip = helm.transform;
                else return;
            }

            Vector3 toTarget = playerShip.position - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            if (dist < 0.1f) return;
            Vector3 dirToTarget = toTarget / dist;

            // Desired heading: approach if far, circle cleanly for broadside at preferred range, veer out if too close!
            Vector3 tangent = Vector3.Cross(Vector3.up, dirToTarget) * orbitDir;
            Vector3 desiredDir;
            if (dist > preferredBroadsideRange + 18f)
                desiredDir = (dirToTarget * 0.85f + tangent * 0.25f).normalized;
            else if (dist < preferredBroadsideRange - 18f)
                desiredDir = (-dirToTarget * 0.55f + tangent * 0.85f).normalized;
            else
                desiredDir = tangent;

            Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
            float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, targetRot.eulerAngles.y, turnSpeed * dt);

            // Realistic ocean wave heave, pitch & roll!
            float t = Time.time;
            float wavePitch = Mathf.Sin(t * 1.15f + transform.position.x * 0.03f) * 2.4f;
            float waveRoll  = Mathf.Cos(t * 0.92f + transform.position.z * 0.03f) * 3.6f;
            float waveHeave = Mathf.Sin(t * 1.35f) * 0.45f;

            transform.rotation = Quaternion.Euler(wavePitch, yaw, waveRoll);
            Vector3 fwdFlat = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
            Vector3 pos = transform.position + fwdFlat * (sailSpeed * dt);
            pos.y = baseY + waveHeave;
            transform.position = pos;

            // Fire staggered enemy broadside volley when in range!
            if (dist < 135f)
            {
                volleyTimer -= dt;
                if (volleyTimer <= 0f)
                {
                    volleyTimer = volleyInterval + Random.Range(-0.6f, 1.0f);
                    StartCoroutine(CoFireVolley());
                }
            }
        }

        private IEnumerator CoFireVolley()
        {
            if (!playerShip || !health || !health.IsAlive) yield break;
            // Pick port or starboard side facing the player ship
            float sideSign = Vector3.Dot(transform.right, playerShip.position - transform.position) >= 0f ? 1f : -1f;

            for (int i = 0; i < 3; i++)
            {
                if (!health || !health.IsAlive || !playerShip) yield break;
                float zOff = (i - 1) * 4.8f;
                Vector3 muzzle = transform.TransformPoint(new Vector3(sideSign * 5.2f, 3.2f, zOff));

                // Aim slightly ahead with gentle scatter so battles feel thrilling and fair!
                Vector3 targetPos = playerShip.position + Vector3.up * 2.0f + new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-6f, 6f));
                Vector3 launchVel = ComputeBallisticVelocity(muzzle, targetPos, shotSpeed, -18f);

                GameObject ballGo = cannonballPrefab
                    ? Instantiate(cannonballPrefab, muzzle, Quaternion.LookRotation(launchVel.normalized))
                    : GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ballGo.name = "Enemy_NavalCannonball";
                ballGo.transform.position = muzzle;
                foreach (var col in ballGo.GetComponentsInChildren<Collider>()) Destroy(col);

                var proj = ballGo.AddComponent<NavalCannonball>();
                proj.Launch(launchVel, health, shotDamage, 0f, enemy: true);

                NavalCannonball.SpawnCannonMuzzleBlast(muzzle, launchVel.normalized, isEnemy: true);
                if (fireClip) AudioSource.PlayClipAtPoint(fireClip, muzzle, 0.78f);

                yield return new WaitForSeconds(0.24f);
            }
        }

        private static Vector3 ComputeBallisticVelocity(Vector3 from, Vector3 to, float speed, float gravity)
        {
            Vector3 diff = to - from;
            Vector3 diffXZ = new Vector3(diff.x, 0f, diff.z);
            float dist = Mathf.Max(1f, diffXZ.magnitude);
            float flightTime = Mathf.Clamp(dist / Mathf.Max(10f, speed * 0.88f), 0.5f, 3.8f);
            Vector3 velXZ = diffXZ / flightTime;
            float velY = (diff.y - 0.5f * gravity * flightTime * flightTime) / flightTime;
            return velXZ + Vector3.up * velY;
        }
    }
}
