using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PirateLegends.CameraSystem;
using PirateLegends.Combat;

namespace PirateLegends.Player
{
    /// <summary>
    /// Habilidad 1 del Pirata de Fuego — "ERUPCIÓN INFERNAL" (Daño en Área + Zona Ardiente):
    /// - Fase 1 (Carga 0% - 34%): Manos en llamas HDR + anillo rúnico de magma en el suelo que telegrafía el radio de explosión.
    /// - Fase 2 (Detonación ~36%): Onda expansiva 3D + 8 pilares de fuego perimetrales + explosión de chispas/humo +
    ///   camera shake + daño pesado en área (75 dmg) + empuje radial a todos los enemigos en 6.8m.
    /// - Fase 3 (Zona Ardiente 3.2s): Deja suelo volcánico ardiendo que aplica 3 pulsos de quemadura en área (18 dmg c/u).
    /// - Cooldown de 6.5s con indicador dedicado en el HUD ([1] ERUPCIÓN).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class FireAbility : MonoBehaviour
    {
        [Header("VFX Materials & Meshes")]
        [SerializeField] private Material flameMaterial;
        [SerializeField] private Material sparkMaterial;
        [SerializeField] private Material smokeMaterial;
        [SerializeField] private Material slashMaterial;
        [SerializeField] private Material sheathMaterial;
        [SerializeField] private Mesh shockwaveMesh;

        [Header("Ability 1 — Erupción Infernal")]
        [SerializeField] private float cooldownSeconds = 6.5f;
        [SerializeField] private float aoeRadius = 6.8f;
        [SerializeField] private float blastDamage = 78f;
        [SerializeField] private float burnZoneDuration = 3.2f;
        [SerializeField] private float burnTickInterval = 0.90f;
        [SerializeField] private float burnTickDamage = 18f;
        [SerializeField] private float impactNormalizedTime = 0.36f;

        private Animator animator;
        private PlayerLocomotion locomotion;
        private PlayerInputReader input;
        private ThirdPersonOrbitCamera orbitCam;
        private Transform playerRoot;

        private ParticleSystem leftFlames, rightFlames, leftSparks, rightSparks;
        private Light leftLight, rightLight;
        private bool emitting;

        private float cooldownRemaining;
        private float cd2Remaining;
        private float cd3Remaining;
        private const float Cooldown2 = 7.0f;
        private const float Cooldown3 = 10.5f;
        private bool castInProgress;
        private bool blastTriggeredThisCast;
        private GameObject chargeRingObj;
        private Material chargeRingMat;

        private readonly List<ActiveBurnZone> burnZones = new List<ActiveBurnZone>();
        private readonly List<ActiveShockwave> shockwaves = new List<ActiveShockwave>();

        private Texture2D whiteTex;
        private GUIStyle slotTitleStyle, slotReadyStyle, slotCdStyle;

        private sealed class ActiveShockwave
        {
            public GameObject go;
            public Material mat;
            public Light flashLight;
            public float age;
            public float duration;
            public float startScale;
            public float endScale;
        }

        private sealed class ActiveBurnZone
        {
            public Vector3 center;
            public float radius;
            public float age;
            public float duration;
            public float tickTimer;
            public GameObject visualRoot;
        }

        public bool IsActive => animator && (animator.GetCurrentAnimatorStateInfo(0).IsTag("Attack")
            || (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsTag("Attack")));

        public bool CanCast => cooldownRemaining <= 0f && !IsActive;
        public float CooldownRemaining => Mathf.Max(0f, cooldownRemaining);
        public float Charge3Progress => chargingSolarNova ? Mathf.Clamp01(solarChargeTime / 1.8f) : 0f;
        public void GetHudCooldowns(out float r1, out float m1, out float r2, out float m2, out float r3, out float m3)
        {
            r1 = Mathf.Max(0f, cooldownRemaining); m1 = Mathf.Max(0.1f, cooldownSeconds);
            r2 = Mathf.Max(0f, cd2Remaining);      m2 = Cooldown2;
            r3 = Mathf.Max(0f, cd3Remaining);      m3 = Cooldown3;
        }
        public float CooldownDuration => cooldownSeconds;

        public void ConfigureVfxAssets(Material flame, Material spark, Material smoke, Material slash, Material sheath, Mesh shockwave)
        {
            if (flame) flameMaterial = flame;
            if (spark) sparkMaterial = spark;
            if (smoke) smokeMaterial = smoke;
            if (slash) slashMaterial = slash;
            if (sheath) sheathMaterial = sheath;
            if (shockwave) shockwaveMesh = shockwave;
        }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            locomotion = GetComponentInParent<PlayerLocomotion>();
            input = GetComponentInParent<PlayerInputReader>();
            playerRoot = locomotion ? locomotion.transform : transform;

            // Auto-wire HDR materials from sibling FireBasicAttack if not manually assigned on the prefab yet
            var basic = GetComponentInParent<FireBasicAttack>();
            if (basic)
            {
                if (!flameMaterial) flameMaterial = basic.BladeFlameMaterial;
                if (!sparkMaterial) sparkMaterial = basic.FireSparkMaterial;
                if (!smokeMaterial) smokeMaterial = basic.BladeSmokeMaterial;
                if (!slashMaterial) slashMaterial = basic.FireSlashMaterial;
                if (!sheathMaterial) sheathMaterial = basic.BladeSheathMaterial;
            }
            if (!shockwaveMesh) shockwaveMesh = BuildProceduralRingMesh();

            animator.applyRootMotion = true;
            CreateHand(HumanBodyBones.LeftHand, out leftFlames, out leftSparks, out leftLight);
            CreateHand(HumanBodyBones.RightHand, out rightFlames, out rightSparks, out rightLight);
        }

        private static Mesh BuildProceduralRingMesh()
        {
            const int segs = 36;
            const float innerR = 0.72f;
            const float outerR = 1.95f;
            var verts = new Vector3[(segs + 1) * 2];
            var uvs   = new Vector2[(segs + 1) * 2];
            var tris  = new int[segs * 6];
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float a = u * Mathf.PI * 2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                verts[i * 2]     = new Vector3(c * innerR, 0.04f, s * innerR);
                verts[i * 2 + 1] = new Vector3(c * outerR, 0.12f, s * outerR);
                uvs[i * 2]       = new Vector2(u * 2f, 0f);
                uvs[i * 2 + 1]   = new Vector2(u * 2f, 1f);
            }
            for (int i = 0; i < segs; i++)
            {
                int v = i * 2, t = i * 6;
                tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v + 2; tris[t + 4] = v + 1; tris[t + 5] = v + 3;
            }
            var m = new Mesh { name = "ProceduralFireShockwaveRing" };
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            return m;
        }

        public void OnCastTriggered()
        {
            cooldownRemaining = cooldownSeconds;
            castInProgress = true;
            blastTriggeredThisCast = false;

            // Face camera forward cleanly on cast
            if (Camera.main && playerRoot)
            {
                Vector3 fwd = Camera.main.transform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude > 0.01f)
                    playerRoot.rotation = Quaternion.LookRotation(fwd.normalized);
            }

            SpawnChargeRing();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (cooldownRemaining > 0f) cooldownRemaining = Mathf.Max(0f, cooldownRemaining - dt);
            if (cd2Remaining > 0f)      cd2Remaining      = Mathf.Max(0f, cd2Remaining - dt);
            if (cd3Remaining > 0f)      cd3Remaining      = Mathf.Max(0f, cd3Remaining - dt);

            UpdateShockwaves(dt);
            UpdateBurnZones(dt);

            if (input && input.isActiveAndEnabled && locomotion && locomotion.enabled && !locomotion.SteeringLocked && !locomotion.IsSwimming && Cursor.lockState == CursorLockMode.Locked)
            {
                var keys = Keyboard.current;
                if (keys != null)
                {
                    bool h3Held = keys.digit3Key.isPressed || keys.numpad3Key.isPressed;
                    bool h3Pressed = keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame;
                    bool h3Released = keys.digit3Key.wasReleasedThisFrame || keys.numpad3Key.wasReleasedThisFrame;

                    if (chargingSolarNova)
                    {
                        UpdateSolarNovaCharge(dt, h3Held, h3Released);
                    }
                    else if ((keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) && cd2Remaining <= 0f)
                    {
                        CastMeteorRain();
                    }
                    else if (h3Pressed && cd3Remaining <= 0f)
                    {
                        BeginSolarNovaCharge();
                    }
                }
            }
            else if (chargingSolarNova)
            {
                CancelSolarNovaCharge();
            }
        }

        private bool chargingSolarNova;
        private float solarChargeTime;
        private GameObject solarChargeAura;
        private Light solarChargeLight;
        private Transform solarChargeOrb;
        private AudioSource solarChargeAudio;

        private void CastMeteorRain()
        {
            cd2Remaining = Cooldown2;
            if (Camera.main && playerRoot)
            {
                Vector3 fwd = Camera.main.transform.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude > 0.01f) playerRoot.rotation = Quaternion.LookRotation(fwd.normalized);
            }
            // Use smooth dramatic spell-casting animation (FireAttack) instead of awkward sword-spin!
            if (animator)
            {
                animator.speed = 1.25f;
                animator.CrossFadeInFixedTime("FireAttack", 0.10f, 0, 0.08f);
                blastTriggeredThisCast = true; // prevent H1 eruption apex from firing during H2
            }
            ElementalVfxFactory.SpawnAbilityCastBurst(playerRoot ? playerRoot.position : transform.position, PirateElement.Fire, 1.35f);
            PirateLegends.Audio.ElementalAudioHub.PlayAbility(playerRoot ? playerRoot.position : transform.position, PirateElement.Fire, 2, 1.0f);
            StartCoroutine(CoMeteorRain());
        }

        private IEnumerator CoMeteorRain()
        {
            Vector3 origin = playerRoot ? playerRoot.position : transform.position;
            Vector3 fwd    = playerRoot ? playerRoot.forward  : transform.forward;
            Vector3 right  = playerRoot ? playerRoot.right    : transform.right;
            yield return new WaitForSeconds(0.18f);

            int totalHits = 0;
            for (int i = 0; i < 5; i++)
            {
                Vector3 target = origin + fwd * (3.2f + i * 2.0f) + right * Random.Range(-1.8f, 1.8f);
                ElementalVfxFactory.SpawnImpactExplosion(target, PirateElement.Fire, flameMaterial, sparkMaterial, smokeMaterial, isHeavy: true);
                totalHits += DealAreaDamage(target, 3.8f, 48f, isHeavy: true, knockback: true);
                if (!orbitCam && Camera.main) orbitCam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
                if (orbitCam) orbitCam.AddImpulse(0.10f, 0.16f);
                yield return new WaitForSeconds(0.11f);
            }
            if (animator) animator.speed = 1.0f;
            if (totalHits > 0)
                CombatFeedback.SpawnPopup(origin + Vector3.up * 2.5f, $"LLUVIA ÍGNEA x{totalHits}!", new Color(1f, 0.72f, 0.22f), true, 1.2f);
        }

        private void BeginSolarNovaCharge()
        {
            chargingSolarNova = true;
            solarChargeTime = 0f;
            if (locomotion) locomotion.MovementLocked = true;
            if (!orbitCam && Camera.main) orbitCam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
            if (orbitCam) orbitCam.SetAiming(true);
            if (animator)
            {
                blastTriggeredThisCast = true;
                animator.CrossFadeInFixedTime("FireAttack", 0.10f, 0, 0.15f);
                animator.speed = 0.25f; // hold tense channeling stance while charging!
            }
            solarChargeAura = ElementalVfxFactory.CreateElementalChargeAura(
                playerRoot ? playerRoot : transform, PirateElement.Fire, flameMaterial, out solarChargeLight, out solarChargeOrb);
            PirateLegends.Audio.ElementalAudioHub.StopChargeLoop(ref solarChargeAudio);
            solarChargeAudio = PirateLegends.Audio.ElementalAudioHub.StartChargeLoop(playerRoot ? playerRoot : transform, PirateElement.Fire);
        }

        private void UpdateSolarNovaCharge(float dt, bool stillHeld, bool released)
        {
            solarChargeTime += dt;
            if (Camera.main && playerRoot)
            {
                Vector3 fwd = Camera.main.transform.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude > 0.01f)
                    playerRoot.rotation = Quaternion.RotateTowards(playerRoot.rotation, Quaternion.LookRotation(fwd.normalized), 720f * dt);
            }
            float pct = Mathf.Clamp01(solarChargeTime / 1.8f);
            PirateLegends.Audio.ElementalAudioHub.UpdateChargeLoop(solarChargeAudio, pct);
            if (solarChargeOrb)
                solarChargeOrb.localScale = Vector3.one * Mathf.Lerp(0.24f, 0.88f, pct) * (1f + Mathf.Sin(Time.time * 24f) * 0.08f);
            if (solarChargeLight)
                solarChargeLight.intensity = Mathf.Lerp(14f, 38f, pct);

            if (released || !stillHeld || solarChargeTime >= 4.5f)
                ReleaseSolarNova(pct);
        }

        private void ReleaseSolarNova(float chargePct)
        {
            chargingSolarNova = false;
            cd3Remaining = Cooldown3;
            PirateLegends.Audio.ElementalAudioHub.StopChargeLoop(ref solarChargeAudio);
            if (solarChargeAura) Destroy(solarChargeAura);
            solarChargeAura = null; solarChargeLight = null; solarChargeOrb = null;
            if (orbitCam) { orbitCam.SetAiming(false); orbitCam.AddImpulse(0.22f, 0.45f); }
            if (locomotion) locomotion.MovementLocked = false;
            if (animator) { animator.speed = 1.15f; animator.CrossFadeInFixedTime("FireAttack", 0.06f, 0, 0.48f); }

            // Aimed Solar Nova detonation right where you're aiming (up to 28m away)!
            Vector3 origin = (playerRoot ? playerRoot.position : transform.position) + Vector3.up * 1.4f;
            Vector3 aimDir = Camera.main ? Camera.main.transform.forward : (playerRoot ? playerRoot.forward : transform.forward);
            Vector3 target = origin + aimDir * 16f;
            if (Physics.Raycast(origin, aimDir, out RaycastHit hit, 28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                target = hit.point;
            else
                target.y = (playerRoot ? playerRoot.position.y : transform.position.y) + 0.3f;

            float mult = Mathf.Lerp(1.0f, 1.45f, chargePct);
            ElementalVfxFactory.SpawnAbilityCastBurst(origin, PirateElement.Fire, 1.4f);
            ElementalVfxFactory.SpawnImpactExplosion(target + Vector3.up * 0.4f, PirateElement.Fire, flameMaterial, sparkMaterial, smokeMaterial, isHeavy: true);
            PirateLegends.Audio.ElementalAudioHub.PlayAbility(target, PirateElement.Fire, 3, 1.0f);
            for (int i = 0; i < 8; i++)
            {
                float a = (i / 8f) * Mathf.PI * 2f;
                Vector3 p = target + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (4.6f * mult);
                SpawnFlamePillar(p + Vector3.up * 0.1f, 1.45f * mult, 32);
            }
            int hits = DealAreaDamage(target, 9.0f * mult, 95f * mult, isHeavy: true, knockback: true);
            SpawnBurnZone(target, 8.2f * mult);
            CombatFeedback.SpawnPopup(target + Vector3.up * 2.6f, hits > 0 ? $"NOVA SOLAR x{hits}!" : "NOVA SOLAR!", new Color(1f, 0.88f, 0.28f), true, 1.35f);
        }

        private void CancelSolarNovaCharge()
        {
            chargingSolarNova = false;
            PirateLegends.Audio.ElementalAudioHub.StopChargeLoop(ref solarChargeAudio);
            if (solarChargeAura) Destroy(solarChargeAura);
            solarChargeAura = null; solarChargeLight = null; solarChargeOrb = null;
            if (orbitCam) orbitCam.SetAiming(false);
            if (locomotion) locomotion.MovementLocked = false;
            if (animator) animator.speed = 1.0f;
        }

        private void LateUpdate()
        {
            var state = animator.GetCurrentAnimatorStateInfo(0);
            bool inAttack = state.IsTag("Attack");
            bool active = inAttack && state.normalizedTime >= .04f && state.normalizedTime < .92f;

            if (active != emitting)
            {
                emitting = active;
                SetEmission(leftFlames, active); SetEmission(rightFlames, active);
                SetEmission(leftSparks, active); SetEmission(rightSparks, active);
            }

            float intensity = active ? (blastTriggeredThisCast ? 4.2f : 2.8f + state.normalizedTime * 5.5f) + Mathf.Sin(Time.time * 37f) * .6f : 0f;
            if (leftLight) leftLight.intensity = intensity;
            if (rightLight) rightLight.intensity = intensity;

            // Animate telegraphing charge ring during windup
            if (chargeRingObj && playerRoot)
            {
                chargeRingObj.transform.position = playerRoot.position + Vector3.up * 0.14f;
                chargeRingObj.transform.Rotate(0f, 110f * Time.deltaTime, 0f, Space.Self);
                float chargeT = inAttack ? Mathf.Clamp01(state.normalizedTime / Mathf.Max(0.05f, impactNormalizedTime)) : 1f;
                float sc = Mathf.Lerp(0.45f, aoeRadius * 0.42f, Mathf.SmoothStep(0f, 1f, chargeT));
                chargeRingObj.transform.localScale = new Vector3(sc, 0.35f, sc);
            }

            // Trigger the Area-of-Effect Detonation right at the animation apex!
            if (inAttack && !blastTriggeredThisCast && state.normalizedTime >= impactNormalizedTime)
            {
                blastTriggeredThisCast = true;
                castInProgress = false;
                DestroyChargeRing();
                ExecuteInfernalEruption();
            }
            else if (!inAttack && !animator.IsInTransition(0) && (castInProgress || chargeRingObj != null))
            {
                castInProgress = false;
                DestroyChargeRing();
            }
        }

        private void ExecuteInfernalEruption()
        {
            Vector3 center = playerRoot ? playerRoot.position : transform.position;

            if (!orbitCam && Camera.main) orbitCam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
            if (orbitCam) orbitCam.AddImpulse(0.15f, 0.36f);

            // 1. Expanding 3D Magma Shockwave Mesh + Flash Light + AAA Flipbook & Heat Distortion Cast Burst
            ElementalVfxFactory.SpawnAbilityCastBurst(center, PirateElement.Fire, 1.65f);
            PirateLegends.Audio.ElementalAudioHub.PlayAbility(center, PirateElement.Fire, 1, 1.0f);
            SpawnShockwaveRing(center + Vector3.up * 0.12f, aoeRadius);

            // 2. 8 Towering Perimeter Flame Pillars + Center Eruption
            SpawnFlamePillar(center + Vector3.up * 0.1f, 1.35f, 38);
            const int pillarCount = 8;
            for (int i = 0; i < pillarCount; i++)
            {
                float ang = (i / (float)pillarCount) * Mathf.PI * 2f;
                Vector3 pPos = center + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * (aoeRadius * 0.58f);
                SpawnFlamePillar(pPos + Vector3.up * 0.1f, 0.95f, 22);
            }

            // 3. Radial Sparks + Volcanic Ash Smoke Burst
            SpawnRadialDebrisBurst(center + Vector3.up * 0.65f);

            // 4. Instant Heavy AoE Damage + Radial Knockback to ALL enemies in radius!
            int hitCount = DealAreaDamage(center, aoeRadius, blastDamage, isHeavy: true, knockback: true);
            if (hitCount > 0)
            {
                CombatFeedback.SpawnPopup(center + Vector3.up * 2.45f,
                    hitCount > 1 ? $"ERUPCIÓN x{hitCount}!" : "ERUPCIÓN INFERNAL!",
                    new Color(1f, 0.88f, 0.25f), large: true, duration: 1.15f);
            }

            // 5. Leave Persistent Burning Ground Zone (3.2s Burn DoT)
            SpawnBurnZone(center, aoeRadius * 0.92f);
        }

        private int DealAreaDamage(Vector3 center, float radius, float damage, bool isHeavy, bool knockback)
        {
            var cols = Physics.OverlapSphere(center + Vector3.up * 1.0f, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var hitSet = new HashSet<IDamageable>();
            int hits = 0;

            for (int i = 0; i < cols.Length; i++)
            {
                if (playerRoot && cols[i].transform.IsChildOf(playerRoot)) continue;
                var dmg = cols[i].GetComponentInParent<IDamageable>();
                if (dmg == null || !dmg.IsAlive || !hitSet.Add(dmg)) continue;

                Vector3 targetPos = cols[i].bounds.center;
                Vector3 radial = targetPos - center;
                radial.y = 0f;
                if (radial.magnitude > radius + 0.85f) continue;

                Vector3 hitDir = knockback && radial.sqrMagnitude > 0.01f ? radial.normalized : (playerRoot ? playerRoot.forward : transform.forward);
                dmg.TakeDamage(damage, targetPos, hitDir, playerRoot ? playerRoot.gameObject : gameObject, isHeavy);
                hits++;
            }
            return hits;
        }

        private void SpawnChargeRing()
        {
            DestroyChargeRing();
            if (!shockwaveMesh) return;
            chargeRingObj = new GameObject("VFX_FireAbility1_ChargeRing");
            chargeRingObj.transform.position = (playerRoot ? playerRoot.position : transform.position) + Vector3.up * 0.14f;
            chargeRingObj.AddComponent<MeshFilter>().sharedMesh = shockwaveMesh;
            var mr = chargeRingObj.AddComponent<MeshRenderer>();
            Material src = slashMaterial ? slashMaterial : sheathMaterial;
            if (src)
            {
                chargeRingMat = new Material(src);
                if (chargeRingMat.HasProperty("_Fade")) chargeRingMat.SetFloat("_Fade", 0.72f);
                mr.sharedMaterial = chargeRingMat;
            }
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private void DestroyChargeRing()
        {
            if (chargeRingObj) Destroy(chargeRingObj);
            if (chargeRingMat) Destroy(chargeRingMat);
            chargeRingObj = null;
            chargeRingMat = null;
        }

        private void SpawnShockwaveRing(Vector3 pos, float radius)
        {
            var go = new GameObject("VFX_FireAbility1_Shockwave");
            go.transform.position = pos;
            Material instMat = null;

            if (shockwaveMesh)
            {
                go.AddComponent<MeshFilter>().sharedMesh = shockwaveMesh;
                var mr = go.AddComponent<MeshRenderer>();
                Material src = slashMaterial ? slashMaterial : sheathMaterial;
                if (src)
                {
                    instMat = new Material(src);
                    mr.sharedMaterial = instMat;
                }
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            var fl = go.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = new Color(1f, 0.45f, 0.06f);
            fl.intensity = 28f;
            fl.range = radius * 2.8f;
            fl.shadows = LightShadows.None;

            shockwaves.Add(new ActiveShockwave
            {
                go = go,
                mat = instMat,
                flashLight = fl,
                age = 0f,
                duration = 0.68f,
                startScale = 0.55f,
                endScale = radius * 0.52f
            });
        }

        private void SpawnFlamePillar(Vector3 pos, float scale, int burstCount)
        {
            var go = new GameObject("VFX_FireAbility1_Pillar");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.2f * scale, 10.5f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.55f * scale, 1.45f * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.94f, 0.48f, 0.96f), new Color(1f, 0.28f, 0.02f, 0.92f));
            main.gravityModifier = -0.35f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, burstCount) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 14f;
            sh.radius = 0.42f * scale;
            sh.rotation = new Vector3(-90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.96f, 0.62f), 0f), new GradientColorKey(new Color(1f, 0.34f, 0.02f), 0.45f), new GradientColorKey(new Color(0.55f, 0.03f, 0.0f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.12f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.22f, 1.0f), new Keyframe(1f, 0.15f)));

            var ren = go.GetComponent<ParticleSystemRenderer>();
            if (flameMaterial) ren.sharedMaterial = flameMaterial;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        private void SpawnRadialDebrisBurst(Vector3 pos)
        {
            // Stretched blazing sparks ring
            var spGo = new GameObject("VFX_FireAbility1_Sparks");
            spGo.transform.position = pos;
            var ps = spGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6.5f, 15.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.gravityModifier = 0.65f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.94f, 0.48f), new Color(1f, 0.30f, 0.02f));
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 75) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Hemisphere;
            sh.radius = 0.6f;
            var ren = spGo.GetComponent<ParticleSystemRenderer>();
            ren.renderMode = ParticleSystemRenderMode.Stretch;
            ren.lengthScale = 2.8f;
            ren.velocityScale = 0.09f;
            ren.sharedMaterial = sparkMaterial ? sparkMaterial : flameMaterial;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();

            // Expanding volcanic smoke ring
            if (smokeMaterial)
            {
                var smGo = new GameObject("VFX_FireAbility1_Smoke");
                smGo.transform.position = pos;
                var sps = smGo.AddComponent<ParticleSystem>();
                var sm = sps.main;
                sm.loop = false;
                sm.startLifetime = new ParticleSystem.MinMaxCurve(0.95f, 1.65f);
                sm.startSpeed = new ParticleSystem.MinMaxCurve(3.2f, 7.2f);
                sm.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
                sm.startColor = new Color(0.16f, 0.11f, 0.10f, 0.42f);
                sm.stopAction = ParticleSystemStopAction.Destroy;
                var sem = sps.emission;
                sem.rateOverTime = 0f;
                sem.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });
                var ssh = sps.shape;
                ssh.shapeType = ParticleSystemShapeType.Circle;
                ssh.radius = 1.2f;
                ssh.rotation = new Vector3(-90f, 0f, 0f);
                var scol = sps.colorOverLifetime;
                scol.enabled = true;
                var sg = new Gradient();
                sg.SetKeys(
                    new[] { new GradientColorKey(new Color(0.22f, 0.13f, 0.10f), 0f), new GradientColorKey(new Color(0.08f, 0.08f, 0.08f), 1f) },
                    new[] { new GradientAlphaKey(0.45f, 0f), new GradientAlphaKey(0f, 1f) });
                scol.color = sg;
                var sren = smGo.GetComponent<ParticleSystemRenderer>();
                sren.sharedMaterial = smokeMaterial;
                sren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                sps.Play();
            }
        }

        private void SpawnBurnZone(Vector3 center, float radius)
        {
            var root = new GameObject("VFX_FireAbility1_BurnZone");
            root.transform.position = center + Vector3.up * 0.12f;

            var ps = root.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.78f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.88f, 0.35f, 0.85f), new Color(1f, 0.26f, 0.02f, 0.80f));
            main.maxParticles = 140;
            var em = ps.emission;
            em.rateOverTime = 58f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius * 0.85f;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.90f, 0.42f), 0f), new GradientColorKey(new Color(1f, 0.25f, 0.02f), 0.55f), new GradientColorKey(new Color(0.45f, 0.02f, 0.0f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.20f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var ren = root.GetComponent<ParticleSystemRenderer>();
            if (flameMaterial) ren.sharedMaterial = flameMaterial;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var l = root.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.38f, 0.04f);
            l.intensity = 9f;
            l.range = radius * 1.9f;
            l.shadows = LightShadows.None;

            burnZones.Add(new ActiveBurnZone
            {
                center = center,
                radius = radius,
                age = 0f,
                duration = burnZoneDuration,
                tickTimer = burnTickInterval,
                visualRoot = root
            });
        }

        private void UpdateShockwaves(float dt)
        {
            for (int i = shockwaves.Count - 1; i >= 0; i--)
            {
                var s = shockwaves[i];
                s.age += dt;
                float t = Mathf.Clamp01(s.age / s.duration);
                if (s.go)
                {
                    float sc = Mathf.Lerp(s.startScale, s.endScale, 1f - Mathf.Pow(1f - t, 2.4f));
                    s.go.transform.localScale = new Vector3(sc, Mathf.Lerp(1.25f, 0.35f, t), sc);
                    s.go.transform.Rotate(0f, 45f * dt, 0f, Space.Self);
                }
                if (s.mat)
                {
                    if (s.mat.HasProperty("_Progress")) s.mat.SetFloat("_Progress", Mathf.Lerp(0.15f, 1.45f, t));
                    if (s.mat.HasProperty("_Fade")) s.mat.SetFloat("_Fade", 1f - Mathf.Pow(t, 1.4f));
                }
                if (s.flashLight) s.flashLight.intensity = Mathf.Lerp(28f, 0f, Mathf.Pow(t, 0.55f));

                if (s.age >= s.duration)
                {
                    if (s.go) Destroy(s.go);
                    if (s.mat) Destroy(s.mat);
                    shockwaves.RemoveAt(i);
                }
            }
        }

        private void UpdateBurnZones(float dt)
        {
            for (int i = burnZones.Count - 1; i >= 0; i--)
            {
                var z = burnZones[i];
                z.age += dt;
                z.tickTimer -= dt;
                if (z.tickTimer <= 0f)
                {
                    z.tickTimer = burnTickInterval;
                    DealAreaDamage(z.center, z.radius, burnTickDamage, isHeavy: false, knockback: false);
                }
                if (z.age >= z.duration)
                {
                    if (z.visualRoot) Destroy(z.visualRoot);
                    burnZones.RemoveAt(i);
                }
            }
        }

        private void CreateHand(HumanBodyBones bone, out ParticleSystem flames, out ParticleSystem sparks, out Light glow)
        {
            Transform hand = animator.GetBoneTransform(bone);
            flames = CreateEmitter(hand, "Fire_Flames", false);
            sparks = CreateEmitter(hand, "Fire_Embers", true);
            var obj = new GameObject("Fire_Glow");
            obj.transform.SetParent(hand, false);
            glow = obj.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, .22f, .025f);
            glow.range = 3.2f;
            glow.shadows = LightShadows.None;
            glow.intensity = 0f;
        }

        private ParticleSystem CreateEmitter(Transform hand, string emitterName, bool sparks)
        {
            var obj = new GameObject(emitterName);
            obj.transform.position = hand.position;
            obj.transform.SetParent(hand, true);
            var ps = obj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.startLifetime = new ParticleSystem.MinMaxCurve(sparks ? .25f : .18f, sparks ? .6f : .42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(sparks ? .9f : .15f, sparks ? 2.3f : .75f);
            main.startSize = new ParticleSystem.MinMaxCurve(sparks ? .018f : .13f, sparks ? .045f : .29f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-.4f, .4f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .28f, .015f), new Color(1f, .85f, .2f));
            main.gravityModifier = sparks ? -.1f : -.035f;
            main.maxParticles = 250;
            var emission = ps.emission;
            emission.rateOverTime = sparks ? 45f : 125f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = sparks ? .08f : .12f;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] {
                new GradientColorKey(new Color(1f, .95f, .45f), 0f),
                new GradientColorKey(new Color(1f, .35f, .015f), .35f),
                new GradientColorKey(new Color(.65f, .025f, .002f), 1f)
            }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .12f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, .5f), new Keyframe(.2f, 1f), new Keyframe(1f, 0f)));
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = flameMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        private void OnAnimatorMove()
        {
            if (IsActive && locomotion && locomotion.isActiveAndEnabled) locomotion.ApplyAbilityMotion(animator.deltaPosition);
        }

        private static void SetEmission(ParticleSystem particles, bool active)
        {
            if (!particles) return;
            if (active) particles.Play();
            else particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void OnGUI()
        {
            if (PirateLegends.UI.PiratePlayerHUD.IsActiveInScene) return;
            if (!input || !input.isActiveAndEnabled || Cursor.lockState != CursorLockMode.Locked) return;

            if (whiteTex == null)
            {
                whiteTex = new Texture2D(1, 1);
                whiteTex.SetPixel(0, 0, Color.white);
                whiteTex.Apply();
                slotTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                slotTitleStyle.normal.textColor = new Color(1f, 0.90f, 0.62f);
                slotReadyStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                slotReadyStyle.normal.textColor = new Color(0.45f, 1f, 0.58f);
                slotCdStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                slotCdStyle.normal.textColor = Color.white;
            }

            // Dedicated 3-Slot Fire Ability Bar ([1] ERUPCIÓN, [2] METEOROS, [3] NOVA)
            string[] names = { "[1] ERUPCIÓN", "[2] METEOROS", "[3] NOVA" };
            float[] rems   = { cooldownRemaining, cd2Remaining, cd3Remaining };
            float[] maxes  = { cooldownSeconds, Cooldown2, Cooldown3 };
            float slotW = 96f, slotH = 42f, gap = 8f;
            float sx0 = (Screen.width * 0.5f) + 180f;
            float sy  = Screen.height - 70f;

            for (int i = 0; i < 3; i++)
            {
                float sx = sx0 + i * (slotW + gap);
                bool ready = rems[i] <= 0.01f;

                GUI.color = ready ? new Color(1f, 0.46f, 0.08f, 0.95f) : new Color(0.32f, 0.34f, 0.38f, 0.85f);
                GUI.DrawTexture(new Rect(sx - 2f, sy - 2f, slotW + 4f, slotH + 4f), whiteTex);
                GUI.color = ready ? new Color(0.24f, 0.08f, 0.03f, 0.92f) : new Color(0.08f, 0.09f, 0.12f, 0.90f);
                GUI.DrawTexture(new Rect(sx, sy, slotW, slotH), whiteTex);

                if (!ready)
                {
                    float pct = Mathf.Clamp01(rems[i] / Mathf.Max(0.1f, maxes[i]));
                    GUI.color = new Color(0f, 0f, 0f, 0.55f);
                    GUI.DrawTexture(new Rect(sx, sy, slotW, slotH * pct), whiteTex);
                }
                GUI.color = Color.white;
                GUI.Label(new Rect(sx, sy + 2f, slotW, 17f), names[i], slotTitleStyle);
                if (ready) GUI.Label(new Rect(sx, sy + 20f, slotW, 17f), "LISTO", slotReadyStyle);
                else       GUI.Label(new Rect(sx, sy + 18f, slotW, 20f), $"{rems[i]:F1}s", slotCdStyle);
            }

            if (chargingSolarNova)
            {
                float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
                GUI.color = new Color(1f, 0.62f, 0.16f, 0.96f);
                GUI.DrawTexture(new Rect(cx - 14f, cy - 1f, 9f, 2f), whiteTex);
                GUI.DrawTexture(new Rect(cx + 5f,  cy - 1f, 9f, 2f), whiteTex);
                GUI.DrawTexture(new Rect(cx - 1f,  cy - 14f, 2f, 9f), whiteTex);
                GUI.DrawTexture(new Rect(cx - 1f,  cy + 5f,  2f, 9f), whiteTex);
                GUI.color = Color.white;
            }
        }

        private void OnDisable()
        {
            if (chargingSolarNova) CancelSolarNovaCharge();
            emitting = false;
            castInProgress = false;
            blastTriggeredThisCast = false;
            DestroyChargeRing();
            foreach (var ps in new[] { leftFlames, rightFlames, leftSparks, rightSparks })
                if (ps) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (leftLight) leftLight.intensity = 0f;
            if (rightLight) rightLight.intensity = 0f;
            foreach (var s in shockwaves) { if (s.go) Destroy(s.go); if (s.mat) Destroy(s.mat); }
            foreach (var z in burnZones) { if (z.visualRoot) Destroy(z.visualRoot); }
            shockwaves.Clear();
            burnZones.Clear();
        }
    }
}
