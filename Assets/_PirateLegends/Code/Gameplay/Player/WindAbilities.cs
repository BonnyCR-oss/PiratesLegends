using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PirateLegends.CameraSystem;
using PirateLegends.Combat;

namespace PirateLegends.Player
{
    /// <summary>
    /// 3 GOD-TIER Emerald Wind Abilities (Keys 1, 2, 3) with real IDamageable AoE damage,
    /// camera shake, cooldowns, and dedicated HUD ability bar:
    /// - [1] CICLÓN: Giant emerald cyclone blast around the player (68 heavy AoE dmg + knockback).
    /// - [2] RÁFAGA CORTANTE: 3 high-speed advancing emerald gale bursts ahead (54 AoE dmg each).
    /// - [3] TIFÓN ESMERALDA: Ultimate 8.5m hurricane vortex + 3.2s continuous wind-blade storm!
    /// </summary>
    [DefaultExecutionOrder(-110)]
    [RequireComponent(typeof(PlayerLocomotion), typeof(PlayerInputReader))]
    public sealed class WindAbilities : MonoBehaviour
    {
        [SerializeField] private float ability1Duration = 0.85f;
        [SerializeField] private float ability2Duration = 0.85f;

        private Animator animator;
        private PlayerLocomotion motor;
        private PlayerInputReader input;
        private ThirdPersonOrbitCamera orbitCam;
        private Material auraMat, sparkMat, smokeMat;

        private float busyUntil;
        private readonly float[] cooldowns = { 5.5f, 6.5f, 10.0f };
        private readonly float[] cdRemaining = { 0f, 0f, 0f };
        private static readonly string[] SlotNames = { "[1] CICLÓN", "[2] RÁFAGA", "[3] TIFÓN" };

        private Texture2D whiteTex;
        private GUIStyle titleStyle, readyStyle, cdStyle;

        public bool IsDead { get; private set; }
        public bool IsBusy => IsDead || Time.time < busyUntil;

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            motor = GetComponent<PlayerLocomotion>();
            input = GetComponent<PlayerInputReader>();
        }

        private void Start()
        {
            // Grab Wind VFX materials from sibling ElementalBasicAttack if available
            var eb = GetComponent<ElementalBasicAttack>();
            if (eb)
            {
                var t = typeof(ElementalBasicAttack);
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                auraMat  = t.GetField("auraParticleMaterial", flags)?.GetValue(eb) as Material;
                sparkMat = t.GetField("sparkMaterial", flags)?.GetValue(eb) as Material;
                smokeMat = t.GetField("smokeMaterial", flags)?.GetValue(eb) as Material;
            }
        }

        private bool chargingTyphoon;
        private float typhoonChargeTime;
        private GameObject typhoonChargeAura;
        private Light typhoonChargeLight;
        private Transform typhoonChargeOrb;
        private AudioSource typhoonChargeAudio;

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < 3; i++)
                if (cdRemaining[i] > 0f) cdRemaining[i] = Mathf.Max(0f, cdRemaining[i] - dt);

            if (!input.enabled || !motor.enabled)
            {
                if (chargingTyphoon) CancelTyphoonCharge();
                return;
            }
            if (IsBusy || chargingTyphoon) motor.MovementLocked = true;

            var keys = Keyboard.current;
            if (keys == null || Cursor.lockState != CursorLockMode.Locked) return;

            bool h3Held = keys.digit3Key.isPressed || keys.numpad3Key.isPressed;
            bool h3Pressed = keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame;
            bool h3Released = keys.digit3Key.wasReleasedThisFrame || keys.numpad3Key.wasReleasedThisFrame;

            if (chargingTyphoon)
            {
                UpdateTyphoonCharge(dt, h3Held, h3Released);
                return;
            }

            if (keys.digit0Key.wasPressedThisFrame || keys.numpad0Key.wasPressedThisFrame) Revive();
            else if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) TryUseAbility(1);
            else if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) TryUseAbility(2);
            else if (h3Pressed && cdRemaining[2] <= 0f && !IsBusy && motor.Grounded) BeginTyphoonCharge();
        }

        private void BeginTyphoonCharge()
        {
            chargingTyphoon = true;
            typhoonChargeTime = 0f;
            motor.MovementLocked = true;
            if (!orbitCam && Camera.main) orbitCam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
            if (orbitCam) orbitCam.SetAiming(true);
            if (animator) { animator.CrossFadeInFixedTime("Ability1", 0.08f, 0, 0.12f); animator.speed = 0.22f; }
            typhoonChargeAura = ElementalVfxFactory.CreateElementalChargeAura(transform, PirateElement.Wind, auraMat, out typhoonChargeLight, out typhoonChargeOrb);
            PirateLegends.Audio.ElementalAudioHub.StopChargeLoop(ref typhoonChargeAudio);
            typhoonChargeAudio = PirateLegends.Audio.ElementalAudioHub.StartChargeLoop(transform, PirateElement.Wind);
        }

        private void UpdateTyphoonCharge(float dt, bool held, bool released)
        {
            typhoonChargeTime += dt;
            if (Camera.main)
            {
                Vector3 fwd = Camera.main.transform.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(fwd.normalized), 720f * dt);
            }
            float pct = Mathf.Clamp01(typhoonChargeTime / 1.8f);
            PirateLegends.Audio.ElementalAudioHub.UpdateChargeLoop(typhoonChargeAudio, pct);
            if (typhoonChargeOrb)
                typhoonChargeOrb.localScale = Vector3.one * Mathf.Lerp(0.24f, 0.85f, pct) * (1f + Mathf.Sin(Time.time * 26f) * 0.08f);
            if (typhoonChargeLight)
                typhoonChargeLight.intensity = Mathf.Lerp(14f, 36f, pct);

            if (released || !held || typhoonChargeTime >= 4.5f)
            {
                chargingTyphoon = false;
                PirateLegends.Audio.ElementalAudioHub.StopChargeLoop(ref typhoonChargeAudio);
                if (typhoonChargeAura) Destroy(typhoonChargeAura);
                typhoonChargeAura = null; typhoonChargeLight = null; typhoonChargeOrb = null;
                if (orbitCam) orbitCam.SetAiming(false);
                if (animator) { animator.speed = 1.0f; animator.CrossFadeInFixedTime("Ability1", 0.06f, 0, 0.42f); }
                cdRemaining[2] = cooldowns[2];
                busyUntil = Time.time + 0.55f;

                Vector3 origin = transform.position + Vector3.up * 1.4f;
                Vector3 aimDir = Camera.main ? Camera.main.transform.forward : transform.forward;
                Vector3 target = origin + aimDir * 15f;
                if (Physics.Raycast(origin, aimDir, out RaycastHit hit, 26f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    target = hit.point;
                else
                    target.y = transform.position.y + 0.3f;

                StartCoroutine(CoEmeraldTyphoonAt(target, Mathf.Lerp(1.0f, 1.45f, pct)));
            }
        }

        private void CancelTyphoonCharge()
        {
            chargingTyphoon = false;
            PirateLegends.Audio.ElementalAudioHub.StopChargeLoop(ref typhoonChargeAudio);
            if (typhoonChargeAura) Destroy(typhoonChargeAura);
            typhoonChargeAura = null; typhoonChargeLight = null; typhoonChargeOrb = null;
            if (orbitCam) orbitCam.SetAiming(false);
            if (animator) animator.speed = 1.0f;
            if (motor) motor.MovementLocked = false;
        }

        private IEnumerator CoEmeraldTyphoonAt(Vector3 center, float mult)
        {
            yield return new WaitForSeconds(0.10f);
            Shake(0.18f, 0.42f);
            ElementalVfxFactory.SpawnAbilityCastBurst(center, PirateElement.Wind, 1.85f * mult);
            ElementalVfxFactory.SpawnImpactExplosion(center + Vector3.up * 0.5f, PirateElement.Wind, auraMat, sparkMat, smokeMat, isHeavy: true);
            PirateLegends.Audio.ElementalAudioHub.PlayAbility(center, PirateElement.Wind, 3, 1.0f);
            int hits = DealAreaDamage(center, 8.5f * mult, 88f * mult, true);
            CombatFeedback.SpawnPopup(center + Vector3.up * 2.6f, hits > 0 ? $"TIFÓN ESMERALDA x{hits}!" : "TIFÓN ESMERALDA!", new Color(0.32f, 1f, 0.62f), true, 1.35f);
            if (!IsDead) motor.MovementLocked = false;

            for (int tick = 0; tick < 5; tick++)
            {
                yield return new WaitForSeconds(0.50f);
                Vector2 rnd = Random.insideUnitCircle * (4.5f * mult);
                ElementalVfxFactory.SpawnImpactExplosion(center + new Vector3(rnd.x, 0f, rnd.y), PirateElement.Wind, auraMat, sparkMat, smokeMat, isHeavy: false);
                DealAreaDamage(center, 8.0f * mult, 24f * mult, false);
            }
        }

        public bool TryUseAbility(int number)
        {
            if (!input.enabled || !motor.enabled || IsBusy || !motor.Grounded || number < 1 || number > 3) return false;
            if (cdRemaining[number - 1] > 0f) return false;

            cdRemaining[number - 1] = cooldowns[number - 1];
            float dur = number == 1 ? Mathf.Max(0.55f, ability1Duration) : number == 2 ? Mathf.Max(0.55f, ability2Duration) : 0.90f;
            busyUntil = Time.time + dur;
            motor.MovementLocked = true;

            if (Camera.main)
            {
                Vector3 fwd = Camera.main.transform.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(fwd.normalized);
            }

            if (animator)
            {
                animator.ResetTrigger("Attack");
                animator.ResetTrigger("Jump");
                string state = number == 3 ? "Ability1" : ("Ability" + number);
                animator.CrossFadeInFixedTime(state, .08f);
            }

            if (number == 1) { PirateLegends.Audio.ElementalAudioHub.PlayAbility(transform.position, PirateElement.Wind, 1, 1.0f); StartCoroutine(CoCycloneBlast()); }
            else if (number == 2) { PirateLegends.Audio.ElementalAudioHub.PlayAbility(transform.position, PirateElement.Wind, 2, 1.0f); StartCoroutine(CoRazorGale()); }
            else { PirateLegends.Audio.ElementalAudioHub.PlayAbility(transform.position, PirateElement.Wind, 3, 1.0f); StartCoroutine(CoEmeraldTyphoon()); }
            return true;
        }

        private void Shake(float amp, float dur)
        {
            if (!orbitCam && Camera.main) orbitCam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
            if (orbitCam) orbitCam.AddImpulse(amp, dur);
        }

        // [1] CICLÓN — Massive emerald vortex burst around player!
        private IEnumerator CoCycloneBlast()
        {
            yield return new WaitForSeconds(0.18f);
            Vector3 center = transform.position;
            Shake(0.14f, 0.30f);
            ElementalVfxFactory.SpawnAbilityCastBurst(center, PirateElement.Wind, 1.45f);
            ElementalVfxFactory.SpawnImpactExplosion(center + Vector3.up * 0.4f, PirateElement.Wind, auraMat, sparkMat, smokeMat, isHeavy: true);
            ElementalVfxFactory.SpawnSlashPowerAccent(center + Vector3.up * 1.2f, transform.forward, transform.right, PirateElement.Wind, 3, auraMat, sparkMat, smokeMat);
            int hits = DealAreaDamage(center, 6.8f, 68f, true);
            if (hits > 0)
                CombatFeedback.SpawnPopup(center + Vector3.up * 2.4f, $"CICLÓN x{hits}!", new Color(0.35f, 1f, 0.65f), true, 1.2f);
            yield return new WaitForSeconds(0.45f);
            if (!IsDead) motor.MovementLocked = false;
        }

        // [2] RÁFAGA CORTANTE — 3 sequential hurricane bursts tearing forward!
        private IEnumerator CoRazorGale()
        {
            Vector3 origin = transform.position;
            Vector3 fwd = transform.forward;
            ElementalVfxFactory.SpawnAbilityCastBurst(origin, PirateElement.Wind, 1.25f);
            yield return new WaitForSeconds(0.14f);
            int total = 0;
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = origin + fwd * (2.8f + i * 2.5f);
                ElementalVfxFactory.SpawnImpactExplosion(p, PirateElement.Wind, auraMat, sparkMat, smokeMat, isHeavy: true);
                total += DealAreaDamage(p, 4.0f, 54f, true);
                Shake(0.09f, 0.16f);
                yield return new WaitForSeconds(0.12f);
            }
            if (total > 0)
                CombatFeedback.SpawnPopup(origin + Vector3.up * 2.4f, $"RÁFAGA x{total}!", new Color(0.35f, 1f, 0.65f), true, 1.2f);
            if (!IsDead) motor.MovementLocked = false;
        }

        // [3] TIFÓN ESMERALDA — Ultimate 8.5m hurricane storm!
        private IEnumerator CoEmeraldTyphoon()
        {
            Vector3 center = transform.position + transform.forward * 2.2f;
            yield return new WaitForSeconds(0.18f);
            Shake(0.18f, 0.42f);
            ElementalVfxFactory.SpawnAbilityCastBurst(center, PirateElement.Wind, 1.85f);
            ElementalVfxFactory.SpawnImpactExplosion(center + Vector3.up * 0.5f, PirateElement.Wind, auraMat, sparkMat, smokeMat, isHeavy: true);
            int hits = DealAreaDamage(center, 8.5f, 88f, true);
            CombatFeedback.SpawnPopup(center + Vector3.up * 2.6f, hits > 0 ? $"TIFÓN ESMERALDA x{hits}!" : "TIFÓN ESMERALDA!", new Color(0.32f, 1f, 0.62f), true, 1.35f);
            if (!IsDead) motor.MovementLocked = false;

            for (int tick = 0; tick < 5; tick++)
            {
                yield return new WaitForSeconds(0.55f);
                Vector2 rnd = Random.insideUnitCircle * 4.5f;
                ElementalVfxFactory.SpawnImpactExplosion(center + new Vector3(rnd.x, 0f, rnd.y), PirateElement.Wind, auraMat, sparkMat, smokeMat, isHeavy: false);
                DealAreaDamage(center, 8.0f, 22f, false);
            }
        }

        private int DealAreaDamage(Vector3 center, float radius, float damage, bool isHeavy)
        {
            var cols = Physics.OverlapSphere(center + Vector3.up * 1.0f, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var seen = new HashSet<IDamageable>();
            int count = 0;
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i].transform.IsChildOf(transform)) continue;
                var d = cols[i].GetComponentInParent<IDamageable>();
                if (d == null || !d.IsAlive || !seen.Add(d)) continue;
                Vector3 dir = cols[i].bounds.center - center; dir.y = 0f;
                d.TakeDamage(damage, cols[i].bounds.center, dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward, gameObject, isHeavy);
                count++;
            }
            return count;
        }

        public void Die()
        {
            if (!input.enabled || !motor.enabled || IsDead) return;
            IsDead = true;
            motor.MovementLocked = true;
            animator.ResetTrigger("Jump");
            animator.ResetTrigger("Attack");
            animator.CrossFadeInFixedTime("Death", .08f);
        }

        public void Revive()
        {
            if (!input.enabled || !motor.enabled) return;
            IsDead = false;
            busyUntil = 0;
            motor.MovementLocked = false;
            animator.CrossFadeInFixedTime("Locomotion", .1f);
        }

        public float Charge3Progress => chargingTyphoon ? Mathf.Clamp01(typhoonChargeTime / 1.8f) : 0f;
        public void GetHudCooldowns(out float r1, out float m1, out float r2, out float m2, out float r3, out float m3)
        {
            r1 = Mathf.Max(0f, cdRemaining[0]); m1 = Mathf.Max(0.1f, cooldowns[0]);
            r2 = Mathf.Max(0f, cdRemaining[1]); m2 = Mathf.Max(0.1f, cooldowns[1]);
            r3 = Mathf.Max(0f, cdRemaining[2]); m3 = Mathf.Max(0.1f, cooldowns[2]);
        }

        private void OnGUI()
        {
            if (PirateLegends.UI.PiratePlayerHUD.IsActiveInScene) return;
            if (!input || !input.isActiveAndEnabled || Cursor.lockState != CursorLockMode.Locked) return;
            if (whiteTex == null)
            {
                whiteTex = new Texture2D(1, 1); whiteTex.SetPixel(0, 0, Color.white); whiteTex.Apply();
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                titleStyle.normal.textColor = new Color(0.88f, 1f, 0.92f);
                readyStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                readyStyle.normal.textColor = new Color(0.45f, 1f, 0.65f);
                cdStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                cdStyle.normal.textColor = Color.white;
            }
            float slotW = 94f, slotH = 42f, gap = 8f;
            float sx0 = (Screen.width * 0.5f) + 180f;
            float sy  = Screen.height - 70f;
            for (int i = 0; i < 3; i++)
            {
                float sx = sx0 + i * (slotW + gap);
                bool ready = cdRemaining[i] <= 0.01f;
                GUI.color = ready ? new Color(0.20f, 0.92f, 0.54f, 0.95f) : new Color(0.30f, 0.34f, 0.38f, 0.85f);
                GUI.DrawTexture(new Rect(sx - 2f, sy - 2f, slotW + 4f, slotH + 4f), whiteTex);
                GUI.color = ready ? new Color(0.04f, 0.20f, 0.12f, 0.92f) : new Color(0.08f, 0.09f, 0.12f, 0.90f);
                GUI.DrawTexture(new Rect(sx, sy, slotW, slotH), whiteTex);
                if (!ready)
                {
                    float pct = Mathf.Clamp01(cdRemaining[i] / Mathf.Max(0.1f, cooldowns[i]));
                    GUI.color = new Color(0f, 0f, 0f, 0.55f);
                    GUI.DrawTexture(new Rect(sx, sy, slotW, slotH * pct), whiteTex);
                }
                GUI.color = Color.white;
                GUI.Label(new Rect(sx, sy + 2f, slotW, 17f), SlotNames[i], titleStyle);
                if (ready) GUI.Label(new Rect(sx, sy + 20f, slotW, 17f), "LISTO", readyStyle);
                else       GUI.Label(new Rect(sx, sy + 18f, slotW, 20f), $"{cdRemaining[i]:F1}s", cdStyle);
            }

            if (chargingTyphoon)
            {
                float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
                GUI.color = new Color(0.28f, 1f, 0.62f, 0.96f);
                GUI.DrawTexture(new Rect(cx - 14f, cy - 1f, 9f, 2f), whiteTex);
                GUI.DrawTexture(new Rect(cx + 5f,  cy - 1f, 9f, 2f), whiteTex);
                GUI.DrawTexture(new Rect(cx - 1f,  cy - 14f, 2f, 9f), whiteTex);
                GUI.DrawTexture(new Rect(cx - 1f,  cy + 5f,  2f, 9f), whiteTex);
                GUI.color = Color.white;
            }
        }

        private void OnDisable() { if (chargingTyphoon) CancelTyphoonCharge(); StopAllCoroutines(); if (motor) motor.MovementLocked = false; }
    }
}
