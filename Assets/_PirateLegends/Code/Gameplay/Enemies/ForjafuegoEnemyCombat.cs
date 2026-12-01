using System.Collections.Generic;
using UnityEngine;
using PirateLegends.Combat;
using PirateLegends.Player;

namespace PirateLegends.Enemies
{
    /// <summary>
    /// Full combat AI + Health + World-Space Health Bar + Hit Reactions + Death/Respawn
    /// for Isla Forjafuego enemies (Minion, Shaco, Shen, Aatrox).
    /// Synchronizes directly with ForjafuegoEnemyVfx and each character's Animator states.
    /// </summary>
    public sealed class ForjafuegoEnemyCombat : MonoBehaviour, IDamageable
    {
        public static readonly List<ForjafuegoEnemyCombat> ActiveEnemies = new List<ForjafuegoEnemyCombat>();

        [Header("Identity & Stats")]
        [SerializeField] private ForjafuegoEnemyKind kind = ForjafuegoEnemyKind.Minion;
        [SerializeField] private string displayName = "Enemigo Forjafuego";
        [SerializeField] private float maxHealth = 160f;
        [SerializeField] private float moveSpeed = 4.0f;
        [SerializeField] private float aggroRange = 24f;
        [SerializeField] private float attackRange = 2.6f;
        [SerializeField] private float leashRange = 55f;
        [SerializeField] private float attackDamage = 18f;
        [SerializeField] private float attackCooldown = 1.8f;
        [SerializeField] private float respawnSeconds = 16f;
        [SerializeField] private float healthBarHeight = 2.45f;

        private Animator animator;
        private CapsuleCollider bodyCollider;
        private Renderer[] renderers;
        private MaterialPropertyBlock flashMpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private Vector3 homePosition;
        private Quaternion homeRotation;
        private float currentHealth;
        private bool isDead;
        private bool isShielded;
        private float shieldTimer;
        private float shieldCooldown;

        private enum AiState { Idle, Chase, Attack, Stunned, ReturnHome, Dead }
        private AiState state = AiState.Idle;

        private float stateTimer;
        private float attackCooldownTimer;
        private float hitImpactTimer;
        private bool impactApplied;
        private float currentAttackDamage;
        private float currentAttackRadius;
        private bool currentAttackIsHeavy;
        private bool currentAttackIsRanged;
        private float flashTimer;
        private float stunCooldown;
        private int attackComboIndex;
        private float deathElapsed;
        private Vector3 knockbackVelocity;

        // Shared OnGUI textures/styles for crisp overhead health bars
        private static Texture2D barTex;
        private static GUIStyle nameStyle, hpStyle;

        public ForjafuegoEnemyKind Kind => kind;
        public string DisplayName => displayName;
        public bool IsAlive => !isDead && currentHealth > 0f;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsShielded => isShielded;

        public void ConfigureDefaults(ForjafuegoEnemyKind enemyKind)
        {
            kind = enemyKind;
            switch (enemyKind)
            {
                case ForjafuegoEnemyKind.Minion:
                    displayName = "Acólito del Caos";
                    maxHealth = 135f;
                    moveSpeed = 3.5f;
                    aggroRange = 24f;
                    attackRange = 12.0f;
                    attackDamage = 14f;
                    attackCooldown = 2.15f;
                    healthBarHeight = 2.15f;
                    break;

                case ForjafuegoEnemyKind.Shaco:
                    displayName = "Bufón de Ceniza";
                    maxHealth = 185f;
                    moveSpeed = 5.3f;
                    aggroRange = 24f;
                    attackRange = 2.45f;
                    attackDamage = 18f;
                    attackCooldown = 1.45f;
                    healthBarHeight = 2.35f;
                    break;

                case ForjafuegoEnemyKind.Shen:
                    displayName = "Guardián Infernal";
                    maxHealth = 260f;
                    moveSpeed = 4.1f;
                    aggroRange = 24f;
                    attackRange = 2.65f;
                    attackDamage = 20f;
                    attackCooldown = 1.75f;
                    healthBarHeight = 2.45f;
                    break;

                case ForjafuegoEnemyKind.Aatrox:
                    displayName = "JEFE · Capitán Forjafuego";
                    maxHealth = 480f;
                    moveSpeed = 4.4f;
                    aggroRange = 28f;
                    attackRange = 3.45f;
                    attackDamage = 28f;
                    attackCooldown = 1.95f;
                    healthBarHeight = 3.25f;
                    break;
            }
        }

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            bodyCollider = GetComponent<CapsuleCollider>();
            renderers = GetComponentsInChildren<Renderer>();
            flashMpb = new MaterialPropertyBlock();
            homePosition = transform.position;
            homeRotation = transform.rotation;
            currentHealth = maxHealth;
        }

        private void OnEnable()
        {
            if (!ActiveEnemies.Contains(this)) ActiveEnemies.Add(this);
            PlayAnim(GetIdleAnim(), 0.08f);
        }

        private void OnDisable()
        {
            ActiveEnemies.Remove(this);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            UpdateHitFlash(dt);

            if (stunCooldown > 0f) stunCooldown -= dt;
            if (attackCooldownTimer > 0f) attackCooldownTimer -= dt;
            if (shieldCooldown > 0f) shieldCooldown -= dt;
            if (shieldTimer > 0f)
            {
                shieldTimer -= dt;
                if (shieldTimer <= 0f) isShielded = false;
            }

            if (isDead)
            {
                deathElapsed += dt;
                if (deathElapsed >= 3.8f && deathElapsed < respawnSeconds)
                {
                    SetVisualsVisible(false);
                }
                else if (deathElapsed >= respawnSeconds)
                {
                    Respawn();
                }
                return;
            }

            // Apply knockback decay
            if (knockbackVelocity.sqrMagnitude > 0.01f)
            {
                MoveGrounded(knockbackVelocity * dt);
                knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, 18f * dt);
            }

            var player = PlayerHealth.Active;
            bool hasTarget = player != null && player.CanBeTargeted;
            float distToPlayer = hasTarget ? Vector3.Distance(transform.position, player.transform.position) : 999f;
            float distToHome = Vector3.Distance(transform.position, homePosition);

            switch (state)
            {
                case AiState.Idle:
                    if (hasTarget && distToPlayer <= aggroRange)
                    {
                        EnterChase();
                    }
                    else if (currentHealth < maxHealth)
                    {
                        currentHealth = Mathf.Min(maxHealth, currentHealth + maxHealth * 0.05f * dt);
                    }
                    break;

                case AiState.ReturnHome:
                    if (hasTarget && distToPlayer <= aggroRange * 0.7f && distToHome < leashRange * 0.7f)
                    {
                        EnterChase();
                        break;
                    }
                    Vector3 toHome = homePosition - transform.position;
                    toHome.y = 0f;
                    if (toHome.magnitude <= 1.0f)
                    {
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, homeRotation, 320f * dt);
                        currentHealth = maxHealth;
                        state = AiState.Idle;
                        PlayAnim(GetIdleAnim(), 0.16f);
                    }
                    else
                    {
                        FaceDirection(toHome.normalized, dt, 420f);
                        MoveGrounded(toHome.normalized * (moveSpeed * 1.15f * dt));
                        currentHealth = Mathf.Min(maxHealth, currentHealth + maxHealth * 0.12f * dt);
                    }
                    break;

                case AiState.Chase:
                    if (!hasTarget || distToHome > leashRange)
                    {
                        state = AiState.ReturnHome;
                        PlayAnim(GetRunAnim(), 0.15f);
                        break;
                    }

                    Vector3 toPlayer = player.transform.position - transform.position;
                    toPlayer.y = 0f;
                    if (toPlayer.sqrMagnitude > 0.001f) FaceDirection(toPlayer.normalized, dt, 520f);

                    // Shen activates Flame Shield if damaged below 65% HP
                    if (kind == ForjafuegoEnemyKind.Shen && currentHealth < maxHealth * 0.65f && shieldCooldown <= 0f)
                    {
                        StartShenShield();
                        break;
                    }

                    // Shaco throws ranged dagger (Spell3) at mid-range when closing in!
                    if (kind == ForjafuegoEnemyKind.Shaco && attackCooldownTimer <= 0f && distToPlayer >= 5.5f && distToPlayer <= 13.5f && Random.value < 0.03f)
                    {
                        StartAttack(player.transform.position, forceRanged: true);
                        break;
                    }

                    if (distToPlayer <= attackRange)
                    {
                        if (attackCooldownTimer <= 0f)
                        {
                            StartAttack(player.transform.position, forceRanged: kind == ForjafuegoEnemyKind.Minion);
                        }
                        else
                        {
                            // Keep facing player ready for next strike
                            PlayAnimIfNot(GetIdleAnim(), 0.14f);
                        }
                    }
                    else
                    {
                        Vector3 moveDir = (toPlayer.normalized + ComputeSeparation() * 0.55f).normalized;
                        MoveGrounded(moveDir * (moveSpeed * dt));
                        PlayAnimIfNot(GetRunAnim(), 0.12f);
                    }
                    break;

                case AiState.Attack:
                    stateTimer -= dt;
                    if (hasTarget && !impactApplied)
                    {
                        Vector3 aim = player.transform.position - transform.position;
                        aim.y = 0f;
                        if (aim.sqrMagnitude > 0.01f) FaceDirection(aim.normalized, dt, 360f);
                    }

                    if (!impactApplied)
                    {
                        hitImpactTimer -= dt;
                        if (hitImpactTimer <= 0f)
                        {
                            impactApplied = true;
                            ApplyAttackImpact(player);
                        }
                    }

                    if (stateTimer <= 0f)
                    {
                        attackCooldownTimer = attackCooldown * Random.Range(0.88f, 1.15f);
                        EnterChase();
                    }
                    break;

                case AiState.Stunned:
                    stateTimer -= dt;
                    if (stateTimer <= 0f)
                    {
                        EnterChase();
                    }
                    break;
            }
        }

        private void EnterChase()
        {
            state = AiState.Chase;
            PlayAnim(GetRunAnim(), 0.12f);
        }

        private void StartShenShield()
        {
            state = AiState.Attack;
            stateTimer = 1.25f;
            impactApplied = true; // Non-damaging defensive cast
            isShielded = true;
            shieldTimer = 4.5f;
            shieldCooldown = 14f;
            PlayAnim("AS_shenspell4", 0.10f);
            CombatFeedback.SpawnPopup(transform.position + Vector3.up * healthBarHeight, "ESCUDO DE LLAMAS", new Color(1f, 0.78f, 0.25f), true, 1.1f);
        }

        private void StartAttack(Vector3 targetPos, bool forceRanged)
        {
            state = AiState.Attack;
            impactApplied = false;
            currentAttackIsRanged = forceRanged;
            currentAttackIsHeavy = false;
            currentAttackDamage = attackDamage;
            currentAttackRadius = attackRange + 0.75f;
            attackComboIndex++;

            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir.normalized);

            string clipName;
            switch (kind)
            {
                case ForjafuegoEnemyKind.Minion:
                    clipName = (attackComboIndex % 2 == 0) ? "Attack2" : "Attack1";
                    stateTimer = 1.15f;
                    hitImpactTimer = 0.38f;
                    currentAttackIsRanged = true;
                    break;

                case ForjafuegoEnemyKind.Shaco:
                    if (forceRanged)
                    {
                        clipName = "Spell3";
                        stateTimer = 0.95f;
                        hitImpactTimer = 0.30f;
                        currentAttackIsRanged = true;
                        currentAttackDamage = attackDamage * 0.9f;
                    }
                    else if (attackComboIndex % 3 == 0)
                    {
                        clipName = "Crit";
                        stateTimer = 1.05f;
                        hitImpactTimer = 0.36f;
                        currentAttackIsHeavy = true;
                        currentAttackDamage = attackDamage * 1.4f;
                    }
                    else
                    {
                        clipName = (attackComboIndex % 2 == 0) ? "Attack2" : "Attack1";
                        stateTimer = 0.88f;
                        hitImpactTimer = 0.30f;
                    }
                    break;

                case ForjafuegoEnemyKind.Shen:
                    if (attackComboIndex % 3 == 0)
                    {
                        clipName = "AS_shenspell1attack1";
                        stateTimer = 1.15f;
                        hitImpactTimer = 0.38f;
                        currentAttackIsHeavy = true;
                        currentAttackDamage = attackDamage * 1.35f;
                        currentAttackRadius = attackRange + 1.1f;
                    }
                    else
                    {
                        clipName = (attackComboIndex % 2 == 0) ? "AS_ShenAttack2" : "AS_ShenAttack1";
                        stateTimer = 0.98f;
                        hitImpactTimer = 0.34f;
                    }
                    break;

                case ForjafuegoEnemyKind.Aatrox:
                default:
                    int step = attackComboIndex % 4;
                    if (step == 0)
                    {
                        clipName = "Q1_Ult";
                        stateTimer = 1.45f;
                        hitImpactTimer = 0.52f;
                        currentAttackIsHeavy = true;
                        currentAttackDamage = attackDamage * 1.45f;
                        currentAttackRadius = attackRange + 1.85f;
                    }
                    else if (step == 3)
                    {
                        clipName = "Crit";
                        stateTimer = 1.25f;
                        hitImpactTimer = 0.44f;
                        currentAttackIsHeavy = true;
                        currentAttackDamage = attackDamage * 1.3f;
                        currentAttackRadius = attackRange + 1.1f;
                    }
                    else
                    {
                        clipName = step == 1 ? "Attack1" : "Attack2";
                        stateTimer = 1.10f;
                        hitImpactTimer = 0.38f;
                    }
                    break;
            }

            PlayAnim(clipName, 0.08f);
        }

        private void ApplyAttackImpact(PlayerHealth player)
        {
            if (player == null || !player.CanBeTargeted) return;

            if (currentAttackIsRanged)
            {
                // Spawn a real damaging elemental bolt aimed at player chest!
                Vector3 origin = transform.position + Vector3.up * 1.25f + transform.forward * 0.75f;
                Vector3 target = player.transform.position + Vector3.up * 1.1f;
                Vector3 dir = (target - origin).normalized;
                var projGo = new GameObject("EnemyCombatBolt_" + kind);
                projGo.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(dir));
                var bolt = projGo.AddComponent<EnemyProjectileHit>();
                bolt.Init(gameObject, dir * (kind == ForjafuegoEnemyKind.Shaco ? 18f : 14f), currentAttackDamage, 1.8f);
                return;
            }

            // Melee cone + radius check
            Vector3 toPlayer = player.transform.position - transform.position;
            float flatDist = new Vector3(toPlayer.x, 0f, toPlayer.z).magnitude;
            if (flatDist <= currentAttackRadius)
            {
                Vector3 flatDir = new Vector3(toPlayer.x, 0f, toPlayer.z).normalized;
                float angle = flatDist < 1.2f ? 0f : Vector3.Angle(transform.forward, flatDir);
                if (angle <= (currentAttackIsHeavy ? 115f : 85f))
                {
                    player.TakeDamage(currentAttackDamage, player.transform.position + Vector3.up * 1.1f, flatDir, gameObject, currentAttackIsHeavy);
                }
            }
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitDir, GameObject attacker = null, bool isHeavy = false)
        {
            if (!IsAlive || amount <= 0f) return;

            if (isShielded) amount *= 0.5f;
            currentHealth = Mathf.Max(0f, currentHealth - amount);
            flashTimer = 0.16f;

            CombatFeedback.SpawnDamage(hitPoint + Vector3.up * 0.45f, amount, false, isHeavy, isShielded);

            // Knockback push
            if (hitDir.sqrMagnitude > 0.001f)
            {
                float kb = (kind == ForjafuegoEnemyKind.Aatrox ? 2.2f : 4.2f) * (isHeavy ? 1.45f : 1.0f);
                knockbackVelocity = new Vector3(hitDir.x, 0f, hitDir.z).normalized * kb;
            }

            if (currentHealth <= 0f)
            {
                Die();
                return;
            }

            // Aggro immediately if hit from afar (e.g., pistol shot!)
            if (state == AiState.Idle || state == AiState.ReturnHome)
            {
                EnterChase();
            }

            // Heavy hits briefly stagger non-shielded enemies (with cooldown to prevent stun-lock)
            if (isHeavy && !isShielded && stunCooldown <= 0f && HasStunAnim())
            {
                state = AiState.Stunned;
                stateTimer = kind == ForjafuegoEnemyKind.Aatrox ? 0.42f : 0.62f;
                stunCooldown = 4.0f;
                PlayAnim("Stunned", 0.06f);
            }
        }

        private void Die()
        {
            isDead = true;
            isShielded = false;
            state = AiState.Dead;
            deathElapsed = 0f;
            if (bodyCollider) bodyCollider.enabled = false;
            PlayAnim(GetDeathAnim(), 0.08f);
            CombatFeedback.SpawnPopup(transform.position + Vector3.up * healthBarHeight, $"{displayName} DERROTADO", new Color(1f, 0.85f, 0.32f), true, 1.45f);
        }

        private void Respawn()
        {
            isDead = false;
            isShielded = false;
            currentHealth = maxHealth;
            state = AiState.Idle;
            attackCooldownTimer = 1.0f;
            knockbackVelocity = Vector3.zero;
            transform.SetPositionAndRotation(homePosition, homeRotation);
            if (bodyCollider) bodyCollider.enabled = true;
            SetVisualsVisible(true);
            PlayAnim(GetIdleAnim(), 0.05f);
        }

        private void SetVisualsVisible(bool visible)
        {
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i]) renderers[i].enabled = visible;
        }

        private Vector3 ComputeSeparation()
        {
            Vector3 push = Vector3.zero;
            for (int i = 0; i < ActiveEnemies.Count; i++)
            {
                var other = ActiveEnemies[i];
                if (!other || other == this || !other.IsAlive) continue;
                Vector3 diff = transform.position - other.transform.position;
                diff.y = 0f;
                float d = diff.magnitude;
                if (d > 0.01f && d < 2.3f)
                    push += diff.normalized * ((2.3f - d) / 2.3f);
            }
            return push;
        }

        private void MoveGrounded(Vector3 delta)
        {
            Vector3 next = transform.position + new Vector3(delta.x, 0f, delta.z);
            // Sample ground cleanly via raycast down from chest height
            Vector3 rayOrigin = new Vector3(next.x, transform.position.y + 3.0f, next.z);
            var hits = Physics.RaycastAll(rayOrigin, Vector3.down, 8.0f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float bestY = float.NegativeInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (!col || col.transform.IsChildOf(transform)) continue;
                if (col.GetComponentInParent<ForjafuegoEnemyCombat>() != null) continue;
                if (col.GetComponentInParent<PlayerHealth>() != null) continue;
                if (hits[i].point.y > bestY) bestY = hits[i].point.y;
            }
            if (bestY > float.NegativeInfinity)
                next.y = Mathf.Lerp(transform.position.y, bestY, 0.45f);
            transform.position = next;
        }

        private void FaceDirection(Vector3 dir, float dt, float degPerSec)
        {
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), degPerSec * dt);
        }

        private void UpdateHitFlash(float dt)
        {
            if (flashTimer <= 0f) return;
            flashTimer -= dt;
            float f = Mathf.Clamp01(flashTimer / 0.16f);
            Color tint = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.25f), f);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (!r || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                r.GetPropertyBlock(flashMpb);
                flashMpb.SetColor(BaseColorId, tint);
                flashMpb.SetColor(EmissionColorId, new Color(1f, 0.28f, 0.08f) * (f * 1.6f));
                r.SetPropertyBlock(flashMpb);
            }
        }

        private string GetIdleAnim() => kind == ForjafuegoEnemyKind.Shen ? "AS_ShenIdle1" : "Idle1";
        private string GetRunAnim()  => kind == ForjafuegoEnemyKind.Shen ? "AS_ShenRun" : (kind == ForjafuegoEnemyKind.Aatrox ? "Unsheath_run01" : "Run");
        private string GetDeathAnim() => kind == ForjafuegoEnemyKind.Shen ? "AS_ShenDeath" : "Death";
        private bool HasStunAnim() => kind == ForjafuegoEnemyKind.Aatrox || kind == ForjafuegoEnemyKind.Minion;

        private void PlayAnim(string stateName, float fade)
        {
            if (!animator || !animator.isActiveAndEnabled) return;
            animator.CrossFadeInFixedTime(stateName, fade, 0, 0f);
        }

        private void PlayAnimIfNot(string stateName, float fade)
        {
            if (!animator || !animator.isActiveAndEnabled) return;
            var info = animator.GetCurrentAnimatorStateInfo(0);
            if (!info.IsName(stateName) && !animator.IsInTransition(0))
                animator.CrossFadeInFixedTime(stateName, fade, 0);
        }

        private void OnGUI()
        {
            if (!IsAlive) return;
            var cam = Camera.main;
            if (!cam) return;

            float camDist = Vector3.Distance(cam.transform.position, transform.position);
            if (camDist > 42f) return;

            Vector3 headPos = transform.position + Vector3.up * healthBarHeight;
            Vector3 sp = cam.WorldToScreenPoint(headPos);
            if (sp.z <= 0.1f) return;

            if (barTex == null)
            {
                barTex = new Texture2D(1, 1);
                barTex.SetPixel(0, 0, Color.white);
                barTex.Apply();
                nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                nameStyle.normal.textColor = new Color(1f, 0.92f, 0.78f);
                hpStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                hpStyle.normal.textColor = Color.white;
            }

            bool isBoss = kind == ForjafuegoEnemyKind.Aatrox;
            float w = isBoss ? 148f : 104f;
            float h = isBoss ? 14f : 11f;
            float sx = sp.x - w * 0.5f;
            float sy = (Screen.height - sp.y) - h * 0.5f;
            float pct = Mathf.Clamp01(currentHealth / Mathf.Max(1f, maxHealth));

            // Name label with shadow
            var nameRect = new Rect(sx - 40f, sy - 18f, w + 80f, 18f);
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(nameRect.x + 1f, nameRect.y + 1f, nameRect.width, nameRect.height), displayName, nameStyle);
            GUI.color = isBoss ? new Color(1f, 0.78f, 0.25f) : Color.white;
            GUI.Label(nameRect, displayName, nameStyle);

            // Health bar frame
            GUI.color = new Color(0.05f, 0.04f, 0.06f, 0.88f);
            GUI.DrawTexture(new Rect(sx - 2f, sy - 2f, w + 4f, h + 4f), barTex);
            GUI.color = new Color(0.22f, 0.05f, 0.05f, 0.92f);
            GUI.DrawTexture(new Rect(sx, sy, w, h), barTex);

            // Fill bar
            GUI.color = isShielded
                ? new Color(1f, 0.78f, 0.22f, 0.98f)
                : isBoss
                    ? new Color(0.95f, 0.16f, 0.10f, 0.98f)
                    : new Color(0.92f, 0.28f, 0.12f, 0.98f);
            GUI.DrawTexture(new Rect(sx, sy, w * pct, h), barTex);

            GUI.color = Color.white;
            GUI.Label(new Rect(sx, sy - 1f, w, h + 2f), $"{Mathf.CeilToInt(currentHealth)} / {Mathf.CeilToInt(maxHealth)}", hpStyle);
        }
    }

    /// <summary>
    /// Invisible collision tracker paired with enemy ranged attacks so Chaos Orbs and Shaco Daggers
    /// accurately hit the player in flight.
    /// </summary>
    internal sealed class EnemyProjectileHit : MonoBehaviour
    {
        private GameObject owner;
        private Vector3 velocity;
        private float damage;
        private float life;
        private float maxLife;

        public void Init(GameObject attacker, Vector3 vel, float dmg, float duration)
        {
            owner = attacker;
            velocity = vel;
            damage = dmg;
            maxLife = duration;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            life += dt;
            Vector3 step = velocity * dt;
            if (Physics.SphereCast(transform.position, 0.42f, step.normalized, out var hit, step.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (!owner || !hit.collider.transform.IsChildOf(owner.transform))
                {
                    var player = hit.collider.GetComponentInParent<PlayerHealth>();
                    if (player != null)
                    {
                        player.TakeDamage(damage, hit.point, velocity.normalized, owner, false);
                        Destroy(gameObject);
                        return;
                    }
                    // Stopped by solid wall/terrain
                    if (hit.collider.GetComponentInParent<ForjafuegoEnemyCombat>() == null)
                    {
                        Destroy(gameObject);
                        return;
                    }
                }
            }
            transform.position += step;
            if (life >= maxLife) Destroy(gameObject);
        }
    }
}
