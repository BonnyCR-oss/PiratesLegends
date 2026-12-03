using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using PirateLegends.CameraSystem;
using PirateLegends.Player;

namespace PirateLegends.Ships
{
    /// <summary>
    /// Interactive Ship-to-Ship Boarding Mechanic (no enemy NPCs yet — pure grappling & two-way deck leap!):
    /// - When an enemy warship is within 52m, press [G] to fire 3 catenary grappling hook ropes.
    /// - Both ships lock smoothly alongside each other while grappled.
    /// - Press [B] to perform a smooth parabolic leap onto the enemy warship's deck (and [B] again to leap back!).
    /// - Press [G] again to cut the ropes and resume open-sea sailing.
    /// </summary>
    public sealed class ShipBoardingSystem : MonoBehaviour
    {
        public static ShipBoardingSystem Instance { get; private set; }

        [SerializeField] private Transform playerShip;
        [SerializeField] private PirateShipHelm playerHelm;
        [SerializeField] private float maxGrappleDistance = 58f;
        [SerializeField] private float alongsideDistance = 21f;

        private EnemyShipAI grappledEnemy;
        private LineRenderer[] ropes;
        private bool isGrappled;
        private bool isLeaping;
        private bool playerOnEnemyShip;
        private Vector3 enemyPrevPos;
        private Quaternion enemyPrevRot;

        private AudioClip grappleClip;
        private AudioClip leapWhooshClip;

        public bool IsGrappled => isGrappled;
        public bool IsPlayerOnEnemyShip => playerOnEnemyShip;
        public EnemyShipAI GrappledEnemy => grappledEnemy;

        public event Action<EnemyShipAI> OnBoardingStarted;
        public event Action OnBoardingEnded;

        public void Configure(Transform pShip, PirateShipHelm pHelm)
        {
            playerShip = pShip;
            playerHelm = pHelm;
        }

        private void Awake()
        {
            Instance = this;
            grappleClip    = Resources.Load<AudioClip>("Audio/Naval/SFX_Naval_WoodImpact");
            leapWhooshClip = Resources.Load<AudioClip>("Audio/Combat/SFX_Wind_Slash");
            CreateGrappleRopes();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void CreateGrappleRopes()
        {
            ropes = new LineRenderer[3];
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var ropeMat = new Material(shader);
            ropeMat.color = new Color(0.62f, 0.46f, 0.24f, 1f);

            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject($"GrappleRope_{i + 1}");
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.positionCount = 14;
                lr.startWidth = 0.14f;
                lr.endWidth = 0.10f;
                lr.useWorldSpace = true;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.sharedMaterial = ropeMat;
                lr.enabled = false;
                ropes[i] = lr;
            }
        }

        public EnemyShipAI FindNearestGrappleCandidate(out float distance)
        {
            distance = float.MaxValue;
            if (!playerShip) return null;
            EnemyShipAI best = null;
            foreach (var ai in FindObjectsByType<EnemyShipAI>())
            {
                var sh = ai.GetComponent<ShipHealth>();
                if (!sh || !sh.IsAlive) continue;
                float d = Vector3.Distance(playerShip.position, ai.transform.position);
                if (d < distance) { distance = d; best = ai; }
            }
            return best;
        }

        public bool CanThrowGrapples(out EnemyShipAI target, out float dist)
        {
            target = FindNearestGrappleCandidate(out dist);
            return !isGrappled && target != null && dist <= maxGrappleDistance;
        }

        private void Update()
        {
            if (!playerShip) return;
            var keys = Keyboard.current;

            // Release automatically if enemy sinks or disappears
            if (isGrappled && (!grappledEnemy || !grappledEnemy.GetComponent<ShipHealth>().IsAlive))
                ReleaseGrapple();

            // [G] Toggle Grappling Hooks!
            if (keys != null && keys.gKey.wasPressedThisFrame && !isLeaping)
            {
                if (isGrappled)
                {
                    if (playerOnEnemyShip) StartCoroutine(CoLeapBetweenShips(toEnemy: false, cutAfter: true));
                    else ReleaseGrapple();
                }
                else if (CanThrowGrapples(out EnemyShipAI cand, out _))
                {
                    EngageGrapple(cand);
                }
            }

            // [B] Parabolic Boarding Leap between La Desobediente and Enemy Warship!
            if (isGrappled && !isLeaping && keys != null && keys.bKey.wasPressedThisFrame)
            {
                if (playerHelm && playerHelm.IsSteering) return; // step off helm first
                StartCoroutine(CoLeapBetweenShips(toEnemy: !playerOnEnemyShip, cutAfter: false));
            }

            if (isGrappled && grappledEnemy)
            {
                HoldEnemyShipAlongside(Time.deltaTime);
                UpdateRopeVisuals();
                CarryPlayerOnEnemyDeck();
            }
        }

        private void EngageGrapple(EnemyShipAI enemy)
        {
            grappledEnemy = enemy;
            isGrappled = true;
            playerOnEnemyShip = false;
            grappledEnemy.SetBoardedHold(true);
            enemyPrevPos = grappledEnemy.transform.position;
            enemyPrevRot = grappledEnemy.transform.rotation;

            foreach (var lr in ropes) if (lr) lr.enabled = true;
            if (grappleClip) AudioSource.PlayClipAtPoint(grappleClip, playerShip.position + Vector3.up * 3f, 0.9f);

            var cam = Camera.main ? Camera.main.GetComponent<ThirdPersonOrbitCamera>() : null;
            if (cam) cam.AddImpulse(0.10f, 0.22f);

            OnBoardingStarted?.Invoke(grappledEnemy);
        }

        public void ReleaseGrapple()
        {
            if (!isGrappled) return;
            isGrappled = false;
            playerOnEnemyShip = false;
            if (grappledEnemy) grappledEnemy.SetBoardedHold(false);
            grappledEnemy = null;
            foreach (var lr in ropes) if (lr) lr.enabled = false;
            OnBoardingEnded?.Invoke();
        }

        private void HoldEnemyShipAlongside(float dt)
        {
            // Smoothly pull & align the enemy warship parallel to La Desobediente at ~21m broadside!
            Vector3 toEnemy = grappledEnemy.transform.position - playerShip.position;
            float sideSign = Vector3.Dot(playerShip.right, toEnemy) >= 0f ? 1f : -1f;

            Vector3 desiredPos = playerShip.position + playerShip.right * (sideSign * alongsideDistance);
            desiredPos.y = 4.68f + Mathf.Sin(Time.time * 1.35f) * 0.35f;

            Quaternion desiredRot = Quaternion.Euler(
                Mathf.Sin(Time.time * 1.1f) * 1.8f,
                playerShip.eulerAngles.y,
                Mathf.Cos(Time.time * 0.9f) * 2.5f);

            enemyPrevPos = grappledEnemy.transform.position;
            enemyPrevRot = grappledEnemy.transform.rotation;

            grappledEnemy.transform.position = Vector3.Lerp(grappledEnemy.transform.position, desiredPos, Mathf.Clamp01(dt * 1.8f));
            grappledEnemy.transform.rotation = Quaternion.Slerp(grappledEnemy.transform.rotation, desiredRot, Mathf.Clamp01(dt * 2.0f));
        }

        private void CarryPlayerOnEnemyDeck()
        {
            if (!playerOnEnemyShip || isLeaping || !grappledEnemy) return;
            var ph = PlayerHealth.Active;
            if (!ph) return;
            var cc = ph.GetComponent<CharacterController>();
            Vector3 delta = grappledEnemy.transform.position - enemyPrevPos;
            if (delta.sqrMagnitude > 0.000001f)
            {
                if (cc) cc.enabled = false;
                ph.transform.position += delta;
                if (cc) cc.enabled = true;
            }
        }

        private IEnumerator CoLeapBetweenShips(bool toEnemy, bool cutAfter)
        {
            var ph = PlayerHealth.Active;
            if (!ph || !grappledEnemy || !playerShip) yield break;

            isLeaping = true;
            var loco = ph.GetComponent<PlayerLocomotion>();
            var cc = ph.GetComponent<CharacterController>();
            if (loco) loco.MovementLocked = true;
            if (cc) cc.enabled = false;

            if (leapWhooshClip) AudioSource.PlayClipAtPoint(leapWhooshClip, ph.transform.position, 0.85f);

            Vector3 startPos = ph.transform.position;
            Transform destShip = toEnemy ? grappledEnemy.transform : playerShip;
            Vector3 destLocal = toEnemy ? new Vector3(0f, 3.6f, 1.5f) : new Vector3(0f, -3.1f, 3.5f);

            float dur = 0.80f;
            float elapsed = 0f;
            while (elapsed < dur && destShip)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                Vector3 endPos = destShip.TransformPoint(destLocal);
                Vector3 pos = Vector3.Lerp(startPos, endPos, Mathf.SmoothStep(0f, 1f, t));
                pos.y += Mathf.Sin(t * Mathf.PI) * 5.2f; // Thrilling high pirate arc over the waves!
                ph.transform.position = pos;

                Vector3 flatDir = endPos - startPos; flatDir.y = 0f;
                if (flatDir.sqrMagnitude > 0.01f)
                    ph.transform.rotation = Quaternion.Slerp(ph.transform.rotation, Quaternion.LookRotation(flatDir.normalized), Time.deltaTime * 10f);
                yield return null;
            }

            if (destShip)
            {
                Vector3 finalPos = destShip.TransformPoint(destLocal);
                if (Physics.Raycast(finalPos + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 12f))
                    finalPos = hit.point + Vector3.up * 0.12f;
                ph.transform.position = finalPos;
            }

            playerOnEnemyShip = toEnemy;
            if (cc) cc.enabled = true;
            if (loco) loco.MovementLocked = false;
            isLeaping = false;

            var cam = Camera.main ? Camera.main.GetComponent<ThirdPersonOrbitCamera>() : null;
            if (cam) cam.AddImpulse(0.08f, 0.16f);

            if (cutAfter) ReleaseGrapple();
        }

        private void UpdateRopeVisuals()
        {
            Vector3 toEnemy = grappledEnemy.transform.position - playerShip.position;
            float sideSign = Vector3.Dot(playerShip.right, toEnemy) >= 0f ? 1f : -1f;
            float[] zOffsets = { 6.5f, 1.5f, -3.5f };

            for (int r = 0; r < ropes.Length; r++)
            {
                var lr = ropes[r];
                if (!lr) continue;
                Vector3 pA = playerShip.TransformPoint(new Vector3(sideSign * 3.6f, -2.2f, zOffsets[r]));
                Vector3 pB = grappledEnemy.transform.TransformPoint(new Vector3(-sideSign * 4.2f, 2.8f, zOffsets[r] * 0.7f));
                int n = lr.positionCount;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)(n - 1);
                    Vector3 pt = Vector3.Lerp(pA, pB, t);
                    pt.y -= Mathf.Sin(t * Mathf.PI) * 1.35f; // Natural catenary rope sag!
                    lr.SetPosition(i, pt);
                }
            }
        }
    }
}
