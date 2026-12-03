using System;
using UnityEngine;
using UnityEngine.InputSystem;
using PirateLegends.Combat;
using PirateLegends.Player;

namespace PirateLegends.Ships
{
    /// <summary>
    /// Hull integrity, persistent smoking/burning deck breach points, contextual [E] manual repair
    /// consuming Materials, and dramatic sinking sequence for both La Desobediente and Enemy Warships!
    /// </summary>
    public sealed class ShipHealth : MonoBehaviour
    {
        [Header("Hull Settings")]
        [SerializeField] private string shipDisplayName = "LA DESOBEDIENTE";
        [SerializeField] private bool isPlayerShip = true;
        [SerializeField] private float maxHull = 600f;
        [SerializeField] private Transform[] breachPoints;

        private float currentHull;
        private bool isSinking;
        private float sinkTimer;
        private bool[] breachActive;
        private GameObject[] breachVfx;
        private AudioClip sinkClip, repairClip;

        public string ShipName => shipDisplayName;
        public bool IsPlayerShip => isPlayerShip;
        public float CurrentHull => currentHull;
        public float MaxHull => maxHull;
        public bool IsAlive => !isSinking && currentHull > 0f;
        public int ActiveBreachCount
        {
            get
            {
                if (breachActive == null) return 0;
                int c = 0;
                for (int i = 0; i < breachActive.Length; i++) if (breachActive[i]) c++;
                return c;
            }
        }

        public event Action<ShipHealth> OnShipSunk;

        public static int PlayerMaterials { get; set; } = 12;
        public static int PlayerGold { get; set; } = 250;
        public static int PlayerSparks { get; set; } = 4;

        public void Configure(string displayName, bool playerOwned, float hullMax, Transform[] breaches)
        {
            shipDisplayName = displayName;
            isPlayerShip = playerOwned;
            maxHull = hullMax;
            breachPoints = breaches;
        }

        private void Awake()
        {
            currentHull = maxHull;
            int n = breachPoints != null ? breachPoints.Length : 0;
            breachActive = new bool[n];
            breachVfx = new GameObject[n];
            sinkClip   = Resources.Load<AudioClip>("Audio/Naval/SFX_Naval_ShipSink");
            repairClip = Resources.Load<AudioClip>("Audio/Naval/SFX_Naval_Repair");
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (isSinking)
            {
                sinkTimer += dt;
                transform.position += Vector3.down * (2.6f * dt);
                transform.Rotate(new Vector3(4.5f, 0f, 8.5f) * dt, Space.Self);
                if (sinkTimer > 7.5f && !isPlayerShip)
                    Destroy(gameObject);
                return;
            }

            // Active un-repaired hull breaches slowly drain hull integrity (incentivizes manual repair!)
            int breaches = ActiveBreachCount;
            if (breaches > 0 && isPlayerShip)
            {
                currentHull = Mathf.Max(15f, currentHull - breaches * 1.4f * dt);
            }

            // Check manual [E] repair on player ship
            if (isPlayerShip && breaches > 0 && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                var ph = PlayerHealth.Active;
                if (ph && TryGetNearestActiveBreach(ph.transform.position, 4.2f, out int idx))
                    RepairBreach(idx);
            }
        }

        public bool TryGetNearestActiveBreach(Vector3 playerPos, float maxDist, out int breachIdx)
        {
            breachIdx = -1;
            if (breachPoints == null || breachActive == null) return false;
            float bestSq = maxDist * maxDist;
            for (int i = 0; i < breachPoints.Length; i++)
            {
                if (!breachActive[i] || !breachPoints[i]) continue;
                float sq = (breachPoints[i].position - playerPos).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; breachIdx = i; }
            }
            return breachIdx >= 0;
        }

        public void TakeHullDamage(float amount, Vector3 hitPoint, bool fromEnemy)
        {
            if (isSinking || amount <= 0f) return;
            currentHull = Mathf.Max(0f, currentHull - amount);

            // Activate a persistent smoking breach point near the impact!
            if (breachPoints != null && breachPoints.Length > 0 && UnityEngine.Random.value < 0.72f)
            {
                int best = -1;
                float bestSq = float.PositiveInfinity;
                for (int i = 0; i < breachPoints.Length; i++)
                {
                    if (breachActive[i] || !breachPoints[i]) continue;
                    float sq = (breachPoints[i].position - hitPoint).sqrMagnitude;
                    if (sq < bestSq) { bestSq = sq; best = i; }
                }
                if (best >= 0) ActivateBreach(best);
            }

            if (currentHull <= 0f)
                BeginSinking();
        }

        private void ActivateBreach(int idx)
        {
            breachActive[idx] = true;
            var pt = breachPoints[idx];
            if (!pt) return;

            var fx = new GameObject($"BreachFire_{idx}");
            fx.transform.SetParent(pt, false);
            fx.transform.localPosition = Vector3.zero;
            var ps = fx.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.35f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.12f, 0.9f), new Color(0.18f, 0.16f, 0.16f, 0.75f));
            var em = ps.emission; em.rateOverTime = 18f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 22f; shape.radius = 0.35f; shape.rotation = new Vector3(-90f, 0f, 0f);
            var rend = fx.GetComponent<ParticleSystemRenderer>();
            var mat = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_FireFlipbook");
            if (mat)
            {
                rend.sharedMaterial = mat;
                var tsa = ps.textureSheetAnimation; tsa.enabled = true; tsa.numTilesX = 4; tsa.numTilesY = 4;
            }
            else rend.sharedMaterial = NavalCannonball.GetUrpAdditiveParticleMat();
            ps.Play();
            breachVfx[idx] = fx;
        }

        private void RepairBreach(int idx)
        {
            if (PlayerMaterials <= 0)
            {
                CombatFeedback.SpawnPopup(breachPoints[idx].position + Vector3.up * 1.6f, "SIN MATERIALES!", new Color(1f, 0.35f, 0.25f), true, 1.15f);
                return;
            }
            PlayerMaterials--;
            breachActive[idx] = false;
            if (breachVfx[idx]) Destroy(breachVfx[idx]);
            currentHull = Mathf.Min(maxHull, currentHull + 85f);

            if (repairClip) AudioSource.PlayClipAtPoint(repairClip, breachPoints[idx].position, 0.9f);
            CombatFeedback.SpawnPopup(breachPoints[idx].position + Vector3.up * 1.8f, "BRECHA REPARADA (+85)", new Color(0.38f, 1f, 0.58f), true, 1.2f);
        }

        private void BeginSinking()
        {
            isSinking = true;
            sinkTimer = 0f;
            if (sinkClip) AudioSource.PlayClipAtPoint(sinkClip, transform.position, 1.0f);
            ElementalVfxFactory.SpawnImpactExplosion(transform.position + Vector3.up * 3f, PirateElement.Fire, null, null, null, isHeavy: true);

            if (!isPlayerShip)
            {
                PlayerGold += 180;
                PlayerMaterials += 4;
                PlayerSparks += 1;
                CombatFeedback.SpawnPopup(transform.position + Vector3.up * 8f, "¡BARCO ENEMIGO HUNDIDO!\n+180 ORO · +4 MAT · +1 CHISPA", new Color(1f, 0.88f, 0.36f), true, 1.55f);
            }
            else
            {
                CombatFeedback.SpawnPopup(transform.position + Vector3.up * 6f, "¡LA DESOBEDIENTE HA SIDO HUNDIDA!\nRestaurando en 4s...", new Color(1f, 0.28f, 0.24f), true, 1.5f);
                Invoke(nameof(RestorePlayerShip), 4.0f);
            }

            OnShipSunk?.Invoke(this);
        }

        private void RestorePlayerShip()
        {
            isSinking = false;
            currentHull = maxHull;
            transform.position = new Vector3(transform.position.x, 4.68f, transform.position.z);
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            if (breachActive != null)
                for (int i = 0; i < breachActive.Length; i++)
                {
                    breachActive[i] = false;
                    if (breachVfx[i]) Destroy(breachVfx[i]);
                }
        }
    }
}
