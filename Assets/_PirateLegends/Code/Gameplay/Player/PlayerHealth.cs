using UnityEngine;
using PirateLegends.Combat;
using PirateLegends.CameraSystem;

namespace PirateLegends.Player
{
    /// <summary>
    /// Player health, block mitigation (75% reduction when FireBasicAttack is blocking),
    /// damage screen flash, passive out-of-combat regeneration, HUD bar, and auto-respawn.
    /// </summary>
    public sealed class PlayerHealth : MonoBehaviour, IDamageable
    {
        public static PlayerHealth Active { get; private set; }

        [Header("Health Settings")]
        [SerializeField] private float maxHealth = 180f;
        [SerializeField] private float invulnerabilitySeconds = 0.35f;
        [SerializeField] private float regenDelaySeconds = 5.5f;
        [SerializeField] private float regenPerSecond = 8f;
        [SerializeField] private float respawnDelaySeconds = 2.6f;

        private PlayerInputReader input;
        private PlayerLocomotion locomotion;
        private FireBasicAttack fireBasic;
        private ElementalBasicAttack elemBasic;
        private ThirdPersonOrbitCamera orbitCam;

        private float currentHealth;
        private float invulnTimer;
        private float timeSinceHit = 99f;
        private float damageFlash;
        private float blockFlash;
        private float respawnTimer;
        private bool isDead;
        private Vector3 safeRespawnPos;
        private bool hasSafeRespawn;

        private Texture2D whiteTex;
        private GUIStyle labelStyle, bannerStyle;

        public bool IsAlive => !isDead && currentHealth > 0f;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool CanBeTargeted => isActiveAndEnabled && IsAlive && input != null && input.isActiveAndEnabled;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            locomotion = GetComponent<PlayerLocomotion>();
            fireBasic = GetComponent<FireBasicAttack>();
            elemBasic = GetComponent<ElementalBasicAttack>();
            currentHealth = maxHealth;
        }

        private bool IsPlayerBlocking => (fireBasic && fireBasic.IsBlocking) || (elemBasic && elemBasic.IsBlocking);

        private void OnEnable()
        {
            if (currentHealth <= 0f) currentHealth = maxHealth;
            isDead = false;
            Active = this;
        }

        private void OnDisable()
        {
            if (Active == this) Active = null;
        }

        private void Update()
        {
            if (input && input.isActiveAndEnabled)
                Active = this;

            if (!hasSafeRespawn && input && input.isActiveAndEnabled && locomotion && locomotion.Grounded)
            {
                safeRespawnPos = transform.position;
                hasSafeRespawn = true;
            }

            float dt = Time.deltaTime;
            if (invulnTimer > 0f) invulnTimer -= dt;
            if (damageFlash > 0f) damageFlash = Mathf.MoveTowards(damageFlash, 0f, dt * 2.6f);
            if (blockFlash > 0f)  blockFlash  = Mathf.MoveTowards(blockFlash, 0f, dt * 3.0f);

            if (isDead)
            {
                respawnTimer -= dt;
                if (respawnTimer <= 0f) Respawn();
                return;
            }

            timeSinceHit += dt;
            if (timeSinceHit >= regenDelaySeconds && currentHealth < maxHealth)
            {
                currentHealth = Mathf.Min(maxHealth, currentHealth + regenPerSecond * dt);
            }
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitDir, GameObject attacker = null, bool isHeavy = false)
        {
            if (!CanBeTargeted || invulnTimer > 0f || amount <= 0f) return;

            bool blocked = false;
            if (IsPlayerBlocking)
            {
                // Blocking reduces frontal & side hits (within 120 deg) by 75%!
                Vector3 toAttacker = attacker ? (attacker.transform.position - transform.position) : -hitDir;
                toAttacker.y = 0f;
                if (toAttacker.sqrMagnitude < 0.01f || Vector3.Angle(transform.forward, toAttacker.normalized) <= 120f)
                {
                    blocked = true;
                    amount *= 0.25f;
                }
            }

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            invulnTimer = invulnerabilitySeconds;
            timeSinceHit = 0f;

            if (!orbitCam && Camera.main) orbitCam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
            if (orbitCam) orbitCam.AddImpulse(blocked ? 0.04f : (isHeavy ? 0.11f : 0.07f), blocked ? 0.12f : 0.20f);

            if (blocked)
            {
                blockFlash = 0.85f;
                CombatFeedback.SpawnDamage(transform.position + Vector3.up * 1.9f, amount, true, false, true);
            }
            else
            {
                damageFlash = isHeavy ? 0.95f : 0.65f;
                CombatFeedback.SpawnDamage(transform.position + Vector3.up * 1.9f, amount, true, isHeavy, false);
            }

            // Light knockback
            if (locomotion && hitDir.sqrMagnitude > 0.001f)
            {
                Vector3 push = new Vector3(hitDir.x, 0f, hitDir.z).normalized;
                locomotion.ApplyAbilityMotion(push * (blocked ? 0.25f : (isHeavy ? 1.15f : 0.55f)));
            }

            if (currentHealth <= 0f)
            {
                isDead = true;
                respawnTimer = respawnDelaySeconds;
                if (locomotion) locomotion.MovementLocked = true;
            }
        }

        private void Respawn()
        {
            isDead = false;
            currentHealth = maxHealth;
            invulnTimer = 1.5f;
            damageFlash = 0f;
            if (locomotion)
            {
                locomotion.MovementLocked = false;
                if (hasSafeRespawn) locomotion.TransferTo(safeRespawnPos + Vector3.up * 0.4f);
            }
            CombatFeedback.SpawnPopup(transform.position + Vector3.up * 2.0f, "VIDA RESTAURADA", new Color(0.42f, 1f, 0.58f), true, 1.2f);
        }

        private void OnGUI()
        {
            if (PirateLegends.UI.PiratePlayerHUD.IsActiveInScene) return;
            if (!input || !input.isActiveAndEnabled) return;

            if (whiteTex == null)
            {
                whiteTex = new Texture2D(1, 1);
                whiteTex.SetPixel(0, 0, Color.white);
                whiteTex.Apply();
                labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                labelStyle.normal.textColor = Color.white;
                bannerStyle = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                bannerStyle.normal.textColor = new Color(1f, 0.35f, 0.25f);
            }

            // Damage / Block screen flash tint
            if (damageFlash > 0.01f)
            {
                GUI.color = new Color(0.85f, 0.06f, 0.04f, damageFlash * 0.30f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), whiteTex);
                GUI.color = Color.white;
            }
            else if (blockFlash > 0.01f)
            {
                GUI.color = new Color(1f, 0.65f, 0.15f, blockFlash * 0.18f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), whiteTex);
                GUI.color = Color.white;
            }

            // Player Health Bar (bottom-left, clean pirate crimson-gold style)
            float barW = 280f;
            float barH = 22f;
            float bx = 24f;
            float by = Screen.height - 52f;
            float pct = Mathf.Clamp01(currentHealth / Mathf.Max(1f, maxHealth));

            GUI.color = new Color(0.05f, 0.06f, 0.09f, 0.85f);
            GUI.DrawTexture(new Rect(bx - 3f, by - 3f, barW + 6f, barH + 6f), whiteTex);

            GUI.color = new Color(0.22f, 0.06f, 0.06f, 0.90f);
            GUI.DrawTexture(new Rect(bx, by, barW, barH), whiteTex);

            Color fillCol = pct > 0.45f ? new Color(0.18f, 0.78f, 0.36f, 0.96f)
                          : pct > 0.22f ? new Color(0.95f, 0.62f, 0.12f, 0.96f)
                                        : new Color(0.92f, 0.18f, 0.14f, 0.96f);
            GUI.color = fillCol;
            GUI.DrawTexture(new Rect(bx, by, barW * pct, barH), whiteTex);
            GUI.color = Color.white;

            string hpText = IsPlayerBlocking
                ? $"🛡 VIDA  {Mathf.CeilToInt(currentHealth)} / {Mathf.CeilToInt(maxHealth)}  (BLOQUEANDO)"
                : $"♥ VIDA  {Mathf.CeilToInt(currentHealth)} / {Mathf.CeilToInt(maxHealth)}";
            GUI.Label(new Rect(bx, by - 1f, barW, barH + 2f), hpText, labelStyle);

            if (isDead)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.55f);
                GUI.DrawTexture(new Rect(0f, Screen.height * 0.40f, Screen.width, 92f), whiteTex);
                GUI.color = Color.white;
                GUI.Label(new Rect(0f, Screen.height * 0.40f + 12f, Screen.width, 68f),
                    $"DERROTADO — Reapareciendo en {Mathf.CeilToInt(respawnTimer)}...", bannerStyle);
            }
        }
    }
}
