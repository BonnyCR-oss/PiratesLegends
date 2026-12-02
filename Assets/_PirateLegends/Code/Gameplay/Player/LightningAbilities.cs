using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PirateLegends.CameraSystem;
using PirateLegends.Combat;

namespace PirateLegends.Player
{
    /// <summary>
    /// Full AAA 3-Ability Kit for the Lightning Pirate (Tormentaria Storm-Sovereign):
    /// [1] DESTELLO VOLTAICO   — High-speed 12m Lightning Blink Dash + Explosive 5.5m Thunder Shockwave!
    /// [2] TORMENTA DE ORBES   — 3 Crackling HDR Plasma Orbs firing sequentially toward crosshair/enemies with jagged trails!
    /// [3] LANZA DEL RELÁMPAGO — HOLD [3] to aim & charge Sovereign Thunder Core, RELEASE [3] to fire a Railgun Thunder-Spear + Storm Field!
    /// </summary>
    public sealed class LightningAbilities : MonoBehaviour
    {
        private readonly float[] cooldowns = { 4.2f, 5.2f, 8.5f };
        private readonly float[] cdRemaining = { 0f, 0f, 0f };
        private readonly string[] labels = { "[1] DESTELLO", "[2] ORBES", "[3] LANZA" };

        private PlayerInputReader input;
        private PlayerLocomotion motor;
        private Animator animator;
        private ThirdPersonOrbitCamera orbitCam;
        private Material auraMat, sparkMat, smokeMat;

        private bool chargingSpear;
        private float spearChargeTime;
        private GameObject spearChargeAura;
        private Light spearChargeLight;
        private Transform spearChargeOrb;
        private AudioSource spearChargeAudio;

        private GUIStyle titleStyle, readyStyle, cdStyle;

        public void ConfigureMaterials(Material aura, Material spark, Material smoke)
        {
            auraMat = aura;
            sparkMat = spark;
            smokeMat = smoke;
        }

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            motor = GetComponent<PlayerLocomotion>();
            animator = GetComponentInChildren<Animator>();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < 3; i++)
                if (cdRemaining[i] > 0f) cdRemaining[i] = Mathf.Max(0f, cdRemaining[i] - dt);

            if (!input || !input.isActiveAndEnabled || !motor || !motor.enabled || motor.SteeringLocked || motor.IsSwimming)
            {
                if (chargingSpear) CancelSpearCharge();
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked) return;

            var keys = Keyboard.current;
            if (keys == null) return;

            bool h3Held = keys.digit3Key.isPressed || keys.numpad3Key.isPressed;
            bool h3Pressed = keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame;
            bool h3Released = keys.digit3Key.wasReleasedThisFrame || keys.numpad3Key.wasReleasedThisFrame;

            if (chargingSpear)
            {
                UpdateSpearCharge(dt, h3Held, h3Released);
                return;
            }

            if ((keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) && cdRemaining[0] <= 0f)
                CastVoltaicBlink();
            else if ((keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) && cdRemaining[1] <= 0f)
                CastOrbStorm();
            else if (h3Pressed && cdRemaining[2] <= 0f)
                BeginSpearCharge();
        }

        private void FaceCamera()
        {
            if (!Camera.main) return;
            Vector3 fwd = Camera.main.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(fwd.normalized);
        }

        private void Shake(float amp, float dur)
        {
            if (!orbitCam && Camera.main) orbitCam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
            if (orbitCam) orbitCam.AddImpulse(amp, dur);
        }

        // [1] DESTELLO VOLTAICO — Instant 12m Lightning Blink Dash + Explosive 5.5m Thunder Shockwave!
        private void CastVoltaicBlink()
        {
            cdRemaining[0] = cooldowns[0];
            FaceCamera();
            Vector3 startPos = transform.position;
            Vector3 dashDir = transform.forward;
            float dashDist = 11.5f;

            // Wall-safe raycast so we never clip inside cliffs or walls
            if (Physics.Raycast(startPos + Vector3.up * 1.0f, dashDir, out RaycastHit hit, dashDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                dashDist = Mathf.Max(1.5f, hit.distance - 0.9f);

            Vector3 endPos = startPos + dashDir * dashDist;
            if (Physics.Raycast(endPos + Vector3.up * 4.0f, Vector3.down, out RaycastHit gHit, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                endPos.y = gHit.point.y;

            ElementalVfxFactory.GetPalette(PirateElement.Lightning, out Color core, out Color mid, out _);
            ElementalVfxFactory.SpawnAbilityCastBurst(startPos, PirateElement.Lightning, 1.25f);
            SpawnChainBolt(startPos + Vector3.up * 1.1f, endPos + Vector3.up * 1.1f, core * 2.8f, mid * 2.4f);

            // Teleport cleanly via CharacterController toggle
            var cc = GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            transform.position = endPos;
            if (cc) cc.enabled = true;

            if (animator) animator.CrossFadeInFixedTime("BasicAttack3", 0.06f, 0, 0.10f);
            Shake(0.15f, 0.28f);
            ElementalVfxFactory.SpawnImpactExplosion(endPos + Vector3.up * 0.4f, PirateElement.Lightning, auraMat, sparkMat, smokeMat, isHeavy: true);
            PirateLegends.Audio.ElementalAudioHub.PlayAbility(endPos, PirateElement.Lightning, 1, 1.0f);
            int hits = DealAreaDamage(endPos, 5.8f, 76f, true);
            CombatFeedback.SpawnPopup(endPos + Vector3.up * 2.4f, hits > 0 ? $"DESTELLO VOLTAICO x{hits}!" : "DESTELLO VOLTAICO!", new Color(0.45f, 0.94f, 1f), true, 1.25f);
        }

        // [2] TORMENTA DE ORBES — 3 Crackling HDR Plasma Orbs firing sequentially toward crosshair/enemies!
        private void CastOrbStorm()
        {
            cdRemaining[1] = cooldowns[1];
            FaceCamera();
            if (animator) animator.CrossFadeInFixedTime("BasicAttack2", 0.06f, 0, 0f);
            ElementalVfxFactory.SpawnAbilityCastBurst(transform.position, PirateElement.Lightning, 1.15f);
            PirateLegends.Audio.ElementalAudioHub.PlayAbility(transform.position, PirateElement.Lightning, 2, 1.0f);
            StartCoroutine(CoOrbStorm());
        }

        private IEnumerator CoOrbStorm()
        {
            ElementalVfxFactory.GetPalette(PirateElement.Lightning, out Color core, out Color mid, out _);
            Vector3[] offsets = { new Vector3(-0.85f, 1.95f, 0.2f), new Vector3(0f, 2.25f, 0.35f), new Vector3(0.85f, 1.95f, 0.2f) };

            for (int i = 0; i < 3; i++)
            {
                Vector3 spawnPos = transform.TransformPoint(offsets[i]);
                Vector3 aimDir = Camera.main ? Camera.main.transform.forward : transform.forward;
                Vector3 target = spawnPos + aimDir * 24f;
                if (Physics.Raycast(spawnPos, aimDir, out RaycastHit hit, 32f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    target = hit.point;

                StartCoroutine(CoFlyPlasmaOrb(spawnPos, target, core, mid));
                Shake(0.07f, 0.14f);
                yield return new WaitForSeconds(0.14f);
            }
        }

        private IEnumerator CoFlyPlasmaOrb(Vector3 start, Vector3 end, Color core, Color mid)
        {
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "VFX_PlasmaOrb";
            var col = orb.GetComponent<Collider>(); if (col) Destroy(col);
            orb.transform.position = start;
            orb.transform.localScale = Vector3.one * 0.42f;
            ElementalVfxFactory.AttachBulletVfx(orb, PirateElement.Lightning, auraMat, sparkMat, smokeMat);

            float dist = Vector3.Distance(start, end);
            float dur = Mathf.Clamp(dist / 42f, 0.10f, 0.65f);
            float age = 0f;
            while (age < dur && orb)
            {
                age += Time.deltaTime;
                orb.transform.position = Vector3.Lerp(start, end, age / dur);
                yield return null;
            }
            if (orb) Destroy(orb);

            ElementalVfxFactory.SpawnImpactExplosion(end, PirateElement.Lightning, auraMat, sparkMat, smokeMat, isHeavy: false);
            DealAreaDamage(end, 3.6f, 46f, true);
        }

        // [3] LANZA DEL RELÁMPAGO — HOLD [3] to aim & charge Sovereign Thunder Core, RELEASE [3] to unleash!
        private void BeginSpearCharge()
        {
            chargingSpear = true;
            spearChargeTime = 0f;
            if (motor) motor.MovementLocked = true;
            if (!orbitCam && Camera.main) orbitCam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
            if (orbitCam) orbitCam.SetAiming(true);
            if (animator) { animator.CrossFadeInFixedTime("BasicAttack1", 0.08f, 0, 0.12f); animator.speed = 0.22f; }
            spearChargeAura = ElementalVfxFactory.CreateElementalChargeAura(transform, PirateElement.Lightning, sparkMat ? sparkMat : auraMat, out spearChargeLight, out spearChargeOrb);
            PirateLegends.Audio.ElementalAudioHub.StopChargeLoop(ref spearChargeAudio);
            spearChargeAudio = PirateLegends.Audio.ElementalAudioHub.StartChargeLoop(transform, PirateElement.Lightning);
        }

        private void UpdateSpearCharge(float dt, bool held, bool released)
        {
            spearChargeTime += dt;
            if (Camera.main)
            {
                Vector3 fwd = Camera.main.transform.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(fwd.normalized), 720f * dt);
            }
            float pct = Mathf.Clamp01(spearChargeTime / 1.8f);
            PirateLegends.Audio.ElementalAudioHub.UpdateChargeLoop(spearChargeAudio, pct);
            if (spearChargeOrb)
                spearChargeOrb.localScale = Vector3.one * Mathf.Lerp(0.24f, 0.88f, pct) * (1f + Mathf.Sin(Time.time * 32f) * 0.10f);
            if (spearChargeLight)
                spearChargeLight.intensity = Mathf.Lerp(16f, 42f, pct);

            if (released || !held || spearChargeTime >= 4.5f)
                ReleaseThunderSpear(pct);
        }

        private void ReleaseThunderSpear(float chargePct)
        {
            chargingSpear = false;
            cdRemaining[2] = cooldowns[2];
            PirateLegends.Audio.ElementalAudioHub.StopChargeLoop(ref spearChargeAudio);
            if (spearChargeAura) Destroy(spearChargeAura);
            spearChargeAura = null; spearChargeLight = null; spearChargeOrb = null;
            if (orbitCam) orbitCam.SetAiming(false);
            if (motor) motor.MovementLocked = false;
            if (animator) { animator.speed = 1.0f; animator.CrossFadeInFixedTime("BasicAttack3", 0.06f, 0, 0f); }

            Vector3 origin = transform.position + Vector3.up * 1.45f + transform.forward * 0.6f;
            Vector3 aimDir = Camera.main ? Camera.main.transform.forward : transform.forward;
            Vector3 target = origin + aimDir * 24f;
            if (Physics.Raycast(origin, aimDir, out RaycastHit hit, 34f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                target = hit.point;
            else
                target.y = transform.position.y + 0.3f;

            ElementalVfxFactory.GetPalette(PirateElement.Lightning, out Color core, out Color mid, out _);
            SpawnChainBolt(origin, target, core * 3.2f, mid * 2.6f);
            PirateLegends.Audio.ElementalAudioHub.PlayAbility(target, PirateElement.Lightning, 3, 1.0f);
            StartCoroutine(CoStormTempestAt(target, Mathf.Lerp(1.0f, 1.45f, chargePct)));
        }

        private void CancelSpearCharge()
        {
            chargingSpear = false;
            PirateLegends.Audio.ElementalAudioHub.StopChargeLoop(ref spearChargeAudio);
            if (spearChargeAura) Destroy(spearChargeAura);
            spearChargeAura = null; spearChargeLight = null; spearChargeOrb = null;
            if (orbitCam) orbitCam.SetAiming(false);
            if (motor) motor.MovementLocked = false;
            if (animator) animator.speed = 1.0f;
        }

        private IEnumerator CoStormTempestAt(Vector3 center, float mult)
        {
            Shake(0.20f, 0.45f);
            ElementalVfxFactory.SpawnAbilityCastBurst(center, PirateElement.Lightning, 1.85f * mult);
            ElementalVfxFactory.SpawnImpactExplosion(center + Vector3.up * 0.4f, PirateElement.Lightning, auraMat, sparkMat, smokeMat, isHeavy: true);
            int hits = DealAreaDamage(center, 8.5f * mult, 92f * mult, true);
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 2f;
                Vector3 p = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (4.8f * mult);
                ElementalVfxFactory.SpawnImpactExplosion(p, PirateElement.Lightning, auraMat, sparkMat, smokeMat, isHeavy: false);
            }
            CombatFeedback.SpawnPopup(center + Vector3.up * 2.6f, hits > 0 ? $"LANZA DEL RELÁMPAGO x{hits}!" : "LANZA DEL RELÁMPAGO!", new Color(0.45f, 0.94f, 1f), true, 1.35f);

            for (int tick = 0; tick < 5; tick++)
            {
                yield return new WaitForSeconds(0.50f);
                Vector2 rnd = Random.insideUnitCircle * (6.2f * mult);
                Vector3 boltPos = center + new Vector3(rnd.x, 0f, rnd.y);
                ElementalVfxFactory.SpawnImpactExplosion(boltPos, PirateElement.Lightning, auraMat, sparkMat, smokeMat, isHeavy: false);
                DealAreaDamage(center, 8.0f * mult, 24f * mult, false);
            }
        }

        private void SpawnChainBolt(Vector3 a, Vector3 b, Color core, Color mid)
        {
            for (int k = 0; k < 2; k++)
            {
                var go = new GameObject("VFX_ThunderBeam");
                var lr = go.AddComponent<LineRenderer>();
                lr.positionCount = 12;
                lr.startWidth = k == 0 ? 0.34f : 0.14f;
                lr.endWidth = k == 0 ? 0.14f : 0.05f;
                lr.useWorldSpace = true;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (sparkMat) lr.sharedMaterial = sparkMat;
                var g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(core, 0f), new GradientColorKey(mid, 0.5f), new GradientColorKey(core, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.88f, 0.7f), new GradientAlphaKey(0f, 1f) });
                lr.colorGradient = g;
                for (int i = 0; i < 12; i++)
                {
                    float t = i / 11f;
                    Vector3 p = Vector3.Lerp(a, b, t);
                    if (i > 0 && i < 11) p += Random.insideUnitSphere * (k == 0 ? 0.42f : 0.78f);
                    lr.SetPosition(i, p);
                }
                Destroy(go, 0.30f);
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
                var dmg = cols[i].GetComponentInParent<IDamageable>();
                if (dmg == null || !dmg.IsAlive || !seen.Add(dmg)) continue;
                Vector3 dir = cols[i].bounds.center - center; dir.y = 0f;
                dmg.TakeDamage(damage, cols[i].bounds.center, dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward, gameObject, isHeavy);
                count++;
            }
            return count;
        }

        private void OnDisable()
        {
            if (chargingSpear) CancelSpearCharge();
        }

        public float Charge3Progress => chargingSpear ? Mathf.Clamp01(spearChargeTime / 1.8f) : 0f;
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
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                titleStyle.normal.textColor = new Color(0.92f, 0.98f, 1f);
                readyStyle = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                readyStyle.normal.textColor = new Color(0.45f, 1f, 0.72f);
                cdStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                cdStyle.normal.textColor = Color.white;
            }

            float slotW = 94f, slotH = 42f, gap = 8f;
            float sx0 = (Screen.width * 0.5f) + 180f;
            float sy = Screen.height - 70f;

            for (int i = 0; i < 3; i++)
            {
                float sx = sx0 + i * (slotW + gap);
                bool ready = cdRemaining[i] <= 0.01f;
                GUI.color = ready ? new Color(0.28f, 0.84f, 1f, 0.95f) : new Color(0.30f, 0.34f, 0.38f, 0.85f);
                GUI.DrawTexture(new Rect(sx - 2f, sy - 2f, slotW + 4f, slotH + 4f), Texture2D.whiteTexture);
                GUI.color = ready ? new Color(0.06f, 0.14f, 0.28f, 0.92f) : new Color(0.08f, 0.09f, 0.12f, 0.90f);
                GUI.DrawTexture(new Rect(sx, sy, slotW, slotH), Texture2D.whiteTexture);
                if (!ready)
                {
                    GUI.color = new Color(0f, 0f, 0f, 0.55f);
                    GUI.DrawTexture(new Rect(sx, sy, slotW, slotH * Mathf.Clamp01(cdRemaining[i] / cooldowns[i])), Texture2D.whiteTexture);
                }
                GUI.color = Color.white;
                GUI.Label(new Rect(sx, sy + 2f, slotW, 17f), labels[i], titleStyle);
                if (ready) GUI.Label(new Rect(sx, sy + 20f, slotW, 17f), "LISTO", readyStyle);
                else       GUI.Label(new Rect(sx, sy + 18f, slotW, 20f), $"{cdRemaining[i]:F1}s", cdStyle);
            }

            // Aim crosshair when charging [3] Lanza del Relámpago
            if (chargingSpear)
            {
                float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
                GUI.color = new Color(0.55f, 0.94f, 1f, 0.96f);
                GUI.DrawTexture(new Rect(cx - 14f, cy - 1f, 9f, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx + 5f,  cy - 1f, 9f, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - 1f,  cy - 14f, 2f, 9f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - 1f,  cy + 5f,  2f, 9f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }
    }
}
