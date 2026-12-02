using System.Collections.Generic;
using UnityEngine;
using PirateLegends.CameraSystem;
using PirateLegends.Combat;

namespace PirateLegends.Player
{
    public enum PirateElement
    {
        Fire,
        Ice,
        Wind,
        Lightning
    }

    /// <summary>
    /// Shared Elemental Basic Combat Kit (Dual Sabers + 3-Hit Combo + Elemental Wave + RMB Block Guard
    /// + Q/Tab Shared Pirate Flintlock Pistol + Over-the-Shoulder Aim + Elemental Bullets)
    /// themed automatically for Ice, Wind, Lightning, or Fire pirates!
    /// </summary>
    public sealed class ElementalBasicAttack : MonoBehaviour
    {
        [Header("Element Identity")]
        [SerializeField] private PirateElement element = PirateElement.Ice;

        [Header("Blender Models")]
        [SerializeField] private GameObject saberPrefab;
        [SerializeField] private GameObject slashArcPrefab;
        [SerializeField] private GameObject crossSlashPrefab;
        [SerializeField] private GameObject wavePrefab;
        [SerializeField] private GameObject piratePistolPrefab;
        [SerializeField] private GameObject elementalBulletPrefab;

        [Header("Elemental Materials")]
        [SerializeField] private Material slashMaterial;
        [SerializeField] private Material sparkMaterial;
        [SerializeField] private Material auraParticleMaterial;
        [SerializeField] private Material bladeSheathMaterial;
        [SerializeField] private Material smokeMaterial;

        [Header("Combo Tuning")]
        [SerializeField] private float saberWorldScale = 0.62f;
        [SerializeField] private float comboResetSeconds = 1.25f;
        [SerializeField] private float hit1Duration = 0.52f;
        [SerializeField] private float hit2Duration = 0.52f;
        [SerializeField] private float hit3Duration = 0.78f;
        [SerializeField] private float lungeDistance = 2.0f;

        private PlayerInputReader input;
        private PlayerLocomotion locomotion;
        private Animator animator;
        private ThirdPersonOrbitCamera orbitCam;

        private Transform rightSaber, leftSaber;
        private Transform pistolObj, pistolMuzzle;
        private TrailRenderer rightTrail, leftTrail;
        private Light swingLight;
        private ParticleSystem burstSparks;
        private ParticleSystem blockAura;

        private bool pistolMode;
        private bool isBlocking;
        private bool isAiming;
        private float pistolCooldown;
        private static readonly int BlockingHash = Animator.StringToHash("Blocking");
        private static readonly int AimingHash   = Animator.StringToHash("Aiming");

        private GUIStyle slotStyle, slotActiveStyle, hintStyle;
        private Texture2D whiteTex;

        private int comboStep;
        private float comboWindowTimer;
        private float attackTimer;
        private float currentAttackDuration;
        private float vfxDelayTimer;
        private int pendingVfxStep;
        private bool queuedNext;
        private Vector3 lungeDir;
        private float swingLightIntensity;

        private Color coreColor, midColor, darkColor, uiAccent;
        private string saberLabel, pistolLabel;

        private readonly List<ActiveSlash> activeSlashes = new List<ActiveSlash>();
        private readonly List<ActiveWave> activeWaves = new List<ActiveWave>();
        private readonly List<ActiveBullet> activeBullets = new List<ActiveBullet>();

        private sealed class ActiveBullet
        {
            public GameObject go;
            public Vector3 velocity;
            public float life;
            public float maxLife;
        }

        private sealed class ActiveSlash
        {
            public GameObject go;
            public Material mat;
            public float life;
            public float maxLife;
            public float sweepDeg;
            public float startScale;
            public float endScale;
        }

        private sealed class ActiveWave
        {
            public GameObject go;
            public Material mat;
            public Vector3 velocity;
            public float life;
            public float maxLife;
            public HashSet<IDamageable> hitTargets;
        }

        public PirateElement Element => element;
        public bool IsBasicAttacking => attackTimer > 0f;
        public bool IsBlocking => isBlocking;
        public bool IsPistolEquipped => pistolMode;
        public bool IsAiming => isAiming;

        public void Configure(
            PirateElement elem,
            GameObject saber, GameObject slashArc, GameObject crossSlash, GameObject wave,
            GameObject pistol, GameObject bullet,
            Material slashMat, Material sparkMat, Material auraMat, Material sheathMat, Material smokeMat)
        {
            element = elem;
            saberPrefab = saber;
            slashArcPrefab = slashArc;
            crossSlashPrefab = crossSlash;
            wavePrefab = wave;
            piratePistolPrefab = pistol;
            elementalBulletPrefab = bullet;
            slashMaterial = slashMat;
            sparkMaterial = sparkMat;
            auraParticleMaterial = auraMat;
            bladeSheathMaterial = sheathMat;
            smokeMaterial = smokeMat;
        }

        private void InitElementPalette()
        {
            switch (element)
            {
                case PirateElement.Ice:
                    coreColor   = new Color(0.88f, 0.98f, 1.00f, 0.96f);
                    midColor    = new Color(0.28f, 0.78f, 1.00f, 0.92f);
                    darkColor   = new Color(0.05f, 0.25f, 0.65f, 0.85f);
                    uiAccent    = new Color(0.26f, 0.76f, 1.00f, 0.92f);
                    saberLabel  = "Sables de Hielo";
                    pistolLabel = "Pistola de Hielo";
                    break;

                case PirateElement.Wind:
                    coreColor   = new Color(0.88f, 1.00f, 0.92f, 0.95f);
                    midColor    = new Color(0.22f, 0.94f, 0.56f, 0.90f);
                    darkColor   = new Color(0.04f, 0.42f, 0.28f, 0.85f);
                    uiAccent    = new Color(0.22f, 0.86f, 0.52f, 0.92f);
                    saberLabel  = "Sables de Viento";
                    pistolLabel = "Pistola de Viento";
                    break;

                case PirateElement.Lightning:
                    coreColor   = new Color(0.95f, 0.98f, 1.00f, 0.98f);
                    midColor    = new Color(0.32f, 0.82f, 1.00f, 0.95f);
                    darkColor   = new Color(0.36f, 0.20f, 0.95f, 0.88f);
                    uiAccent    = new Color(0.35f, 0.78f, 1.00f, 0.94f);
                    saberLabel  = "Sables de Rayo";
                    pistolLabel = "Pistola de Rayo";
                    break;

                default: // Fire
                    coreColor   = new Color(1.00f, 0.95f, 0.55f, 0.95f);
                    midColor    = new Color(1.00f, 0.36f, 0.04f, 0.90f);
                    darkColor   = new Color(0.55f, 0.04f, 0.00f, 0.85f);
                    uiAccent    = new Color(1.00f, 0.45f, 0.08f, 0.92f);
                    saberLabel  = "Sables de Fuego";
                    pistolLabel = "Pistola de Fuego";
                    break;
            }
        }

        private void Awake()
        {
            InitElementPalette();
            input = GetComponent<PlayerInputReader>();
            locomotion = GetComponent<PlayerLocomotion>();
            animator = GetComponentInChildren<Animator>();

            EquipWeapons();
            CreateSwingFeedback();
            ElementalVfxFactory.AttachCharacterElementalAura(transform, element, auraParticleMaterial, sparkMaterial, smokeMaterial);
            if (element == PirateElement.Lightning)
            {
                var la = GetComponent<LightningAbilities>() ?? gameObject.AddComponent<LightningAbilities>();
                la.ConfigureMaterials(auraParticleMaterial, sparkMaterial, smokeMaterial);
            }
        }

        private void EquipWeapons()
        {
            if (!animator || !animator.isHuman) return;
            var rHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var lHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);

            if (saberPrefab)
            {
                if (rHand) rightSaber = MountSaber(rHand, $"WP_{element}Saber_Right", 1f, out rightTrail);
                if (lHand) leftSaber  = MountSaber(lHand, $"WP_{element}Saber_Left", -1f, out leftTrail);
            }

            if (rHand && piratePistolPrefab)
            {
                var pObj = Instantiate(piratePistolPrefab);
                pObj.name = "WP_PirateFlintlockPistol";
                pObj.transform.localScale = Vector3.one * 0.85f;
                var midFinger = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
                var thumbBone = animator.GetBoneTransform(HumanBodyBones.RightThumbProximal);
                if (midFinger && thumbBone)
                {
                    Vector3 fingerDir = (midFinger.position - rHand.position).normalized;
                    Vector3 palmPos   = Vector3.Lerp(rHand.position, midFinger.position, 0.50f);
                    Vector3 handUp = Vector3.ProjectOnPlane(rHand.forward, fingerDir);
                    if (handUp.sqrMagnitude < 0.01f) handUp = (thumbBone.position - rHand.position);
                    pObj.transform.SetPositionAndRotation(palmPos, Quaternion.LookRotation(fingerDir, handUp.normalized));
                    pObj.transform.SetParent(rHand, true);
                }
                else
                {
                    pObj.transform.SetParent(rHand, true);
                    pObj.transform.localPosition = new Vector3(0.01f, 0.07f, 0.02f);
                    pObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                }
                StripColliders(pObj);
                var muz = new GameObject("PistolMuzzle");
                muz.transform.SetParent(pObj.transform, false);
                muz.transform.localPosition = new Vector3(0f, 0.088f, 0.42f);
                pistolMuzzle = muz.transform;
                pistolObj = pObj.transform;
                pistolObj.gameObject.SetActive(false);
            }
        }

        private Transform MountSaber(Transform hand, string saberName, float side, out TrailRenderer trail)
        {
            var obj = Instantiate(saberPrefab);
            obj.name = saberName;
            obj.transform.localScale = Vector3.one * saberWorldScale;
            obj.transform.SetParent(hand, true);
            obj.transform.localPosition = new Vector3(side * 0.015f, 0.065f, 0.02f);
            obj.transform.localRotation = Quaternion.Euler(90f, 0f, -side * 12f);
            StripColliders(obj);

            foreach (var r in obj.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    if (mats[i].name.Contains("BladeFireSheath") && bladeSheathMaterial)
                        mats[i] = bladeSheathMaterial;
                    else if (mats[i].name.Contains("Magma") && slashMaterial)
                        mats[i] = slashMaterial;
                }
                r.sharedMaterials = mats;
            }

            // 1. Elemental Blade Aura Particles
            var auraGo = new GameObject($"VFX_{element}_BladeAura");
            auraGo.transform.SetParent(obj.transform, false);
            auraGo.transform.localPosition = new Vector3(0f, 0.52f, 0.03f);
            var fps = auraGo.AddComponent<ParticleSystem>();
            var fMain = fps.main;
            fMain.loop = true;
            fMain.playOnAwake = true;
            fMain.simulationSpace = ParticleSystemSimulationSpace.World;
            fMain.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
            fMain.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.35f);
            fMain.startSize = new ParticleSystem.MinMaxCurve(0.055f, 0.14f);
            fMain.startRotation = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            fMain.startColor = new ParticleSystem.MinMaxGradient(coreColor, midColor);
            fMain.maxParticles = 100;
            var fEm = fps.emission;
            fEm.rateOverTime = element == PirateElement.Lightning ? 48f : 56f;
            var fShape = fps.shape;
            fShape.shapeType = ParticleSystemShapeType.Box;
            fShape.scale = new Vector3(0.03f, 0.68f, 0.04f);
            var fVel = fps.velocityOverLifetime;
            fVel.enabled = true;
            fVel.space = ParticleSystemSimulationSpace.World;
            float riseMin = element == PirateElement.Ice ? -0.35f : 0.7f;
            float riseMax = element == PirateElement.Ice ?  0.35f : 1.9f;
            fVel.x = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            fVel.y = new ParticleSystem.MinMaxCurve(riseMin, riseMax);
            fVel.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            var fCol = fps.colorOverLifetime;
            fCol.enabled = true;
            var fg = new Gradient();
            fg.SetKeys(
                new[] { new GradientColorKey(coreColor, 0f), new GradientColorKey(midColor, 0.45f), new GradientColorKey(darkColor, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fCol.color = fg;
            var fRen = auraGo.GetComponent<ParticleSystemRenderer>();
            if (auraParticleMaterial) fRen.sharedMaterial = auraParticleMaterial;
            else if (sparkMaterial) fRen.sharedMaterial = sparkMaterial;
            fRen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 2. Crisp Sparks / Frost Crystals / Wind Wisps / Electric Arcs
            var spGo = new GameObject($"VFX_{element}_BladeSparks");
            spGo.transform.SetParent(obj.transform, false);
            spGo.transform.localPosition = new Vector3(0f, 0.55f, 0.02f);
            var eps = spGo.AddComponent<ParticleSystem>();
            var eMain = eps.main;
            eMain.loop = true;
            eMain.playOnAwake = true;
            eMain.simulationSpace = ParticleSystemSimulationSpace.World;
            eMain.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.52f);
            eMain.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.1f);
            eMain.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.048f);
            eMain.startColor = new ParticleSystem.MinMaxGradient(coreColor, midColor);
            eMain.maxParticles = 70;
            var eEm = eps.emission;
            eEm.rateOverTime = 32f;
            var eShape = eps.shape;
            eShape.shapeType = ParticleSystemShapeType.Box;
            eShape.scale = new Vector3(0.04f, 0.68f, 0.04f);
            var eRen = spGo.GetComponent<ParticleSystemRenderer>();
            if (sparkMaterial) eRen.sharedMaterial = sparkMaterial;
            eRen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // 3. Elemental Ribbon Trail
            var trailGo = new GameObject($"VFX_{element}_BladeTrail");
            trailGo.transform.SetParent(obj.transform, false);
            trailGo.transform.localPosition = new Vector3(0f, 0.78f, 0.02f);
            trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = 0.22f;
            trail.minVertexDistance = 0.04f;
            trail.startWidth = 0.34f;
            trail.endWidth = 0.02f;
            trail.emitting = false;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            var tg = new Gradient();
            tg.SetKeys(
                new[] { new GradientColorKey(coreColor, 0f), new GradientColorKey(midColor, 0.45f), new GradientColorKey(darkColor, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.75f, 0.45f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = tg;
            if (auraParticleMaterial) trail.sharedMaterial = auraParticleMaterial;
            else if (sparkMaterial) trail.sharedMaterial = sparkMaterial;

            return obj.transform;
        }

        private void CreateSwingFeedback()
        {
            var lgo = new GameObject($"{element}Basic_SwingLight");
            lgo.transform.SetParent(transform, false);
            lgo.transform.localPosition = new Vector3(0f, 1.35f, 1.15f);
            swingLight = lgo.AddComponent<Light>();
            swingLight.type = LightType.Point;
            swingLight.color = midColor;
            swingLight.range = 6.5f;
            swingLight.intensity = 0f;
            swingLight.shadows = LightShadows.None;

            var pgo = new GameObject($"{element}Basic_BurstSparks");
            pgo.transform.SetParent(transform, false);
            pgo.transform.localPosition = new Vector3(0f, 1.25f, 0.9f);
            burstSparks = pgo.AddComponent<ParticleSystem>();
            burstSparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = burstSparks.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.52f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.4f, 9.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(coreColor, midColor);
            main.maxParticles = 160;
            var em = burstSparks.emission;
            em.rateOverTime = 0f;
            var shape = burstSparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 36f;
            shape.radius = 0.35f;
            var pr = pgo.GetComponent<ParticleSystemRenderer>();
            if (sparkMaterial) pr.sharedMaterial = sparkMaterial;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var bgo = new GameObject($"{element}Basic_BlockAura");
            bgo.transform.SetParent(transform, false);
            bgo.transform.localPosition = new Vector3(0f, 1.28f, 0.72f);
            blockAura = bgo.AddComponent<ParticleSystem>();
            blockAura.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var bm = blockAura.main;
            bm.playOnAwake = false;
            bm.loop = true;
            bm.simulationSpace = ParticleSystemSimulationSpace.Local;
            bm.startLifetime = new ParticleSystem.MinMaxCurve(0.20f, 0.38f);
            bm.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.7f);
            bm.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
            bm.startColor = new ParticleSystem.MinMaxGradient(coreColor, midColor);
            bm.maxParticles = 90;
            var bem = blockAura.emission;
            bem.rateOverTime = 45f;
            var bsh = blockAura.shape;
            bsh.shapeType = ParticleSystemShapeType.Donut;
            bsh.radius = 0.52f;
            bsh.donutRadius = 0.08f;
            var bpr = bgo.GetComponent<ParticleSystemRenderer>();
            if (auraParticleMaterial) bpr.sharedMaterial = auraParticleMaterial;
            else if (sparkMaterial) bpr.sharedMaterial = sparkMaterial;
            bpr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            UpdateVfx(dt);

            if (rightTrail) rightTrail.emitting = attackTimer > 0f;
            if (leftTrail)  leftTrail.emitting  = attackTimer > 0f;

            if (swingLight)
            {
                swingLightIntensity = Mathf.MoveTowards(swingLightIntensity, 0f, dt * 32f);
                swingLight.intensity = swingLightIntensity;
            }

            if (comboWindowTimer > 0f)
            {
                comboWindowTimer -= dt;
                if (comboWindowTimer <= 0f) comboStep = 0;
            }

            bool canAct = input && input.isActiveAndEnabled && locomotion && !locomotion.SteeringLocked && !locomotion.IsSwimming;
            if (!orbitCam && Camera.main) orbitCam = Camera.main.GetComponent<ThirdPersonOrbitCamera>();
            if (pistolCooldown > 0f) pistolCooldown -= dt;

            if (canAct && input.PistolPressed && attackTimer <= 0.08f)
                SetPistolMode(!pistolMode);

            bool wantBlock = canAct && !pistolMode && attackTimer <= 0f && input.BlockHeld;
            if (wantBlock != isBlocking)
            {
                isBlocking = wantBlock;
                if (animator) animator.SetBool(BlockingHash, isBlocking);
                if (blockAura)
                {
                    if (isBlocking) blockAura.Play();
                    else blockAura.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }

            bool wantAim = canAct && pistolMode && input.BlockHeld;
            if (wantAim != isAiming)
            {
                isAiming = wantAim;
                if (animator) animator.SetBool(AimingHash, isAiming);
                if (orbitCam) orbitCam.SetAiming(isAiming);
            }

            if (locomotion) locomotion.MovementLocked = isBlocking || isAiming || attackTimer > 0f;

            if (isBlocking || isAiming)
            {
                Vector3 aimFwd = Camera.main ? Camera.main.transform.forward : transform.forward;
                aimFwd.y = 0f;
                if (aimFwd.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(aimFwd.normalized), 820f * dt);
                if (isBlocking)
                    swingLightIntensity = Mathf.Max(swingLightIntensity, 5.5f + Mathf.Sin(Time.time * 28f) * 1.2f);
            }

            if (canAct && !isBlocking && input.BasicAttackPressed)
            {
                if (pistolMode)
                {
                    if (pistolCooldown <= 0f) TriggerPistolShot();
                }
                else
                {
                    if (attackTimer <= 0.08f) TriggerNextComboHit();
                    else if (attackTimer < currentAttackDuration * 0.65f) queuedNext = true;
                }
            }

            if (pendingVfxStep > 0)
            {
                vfxDelayTimer -= dt;
                if (vfxDelayTimer <= 0f)
                {
                    EmitComboSlashVfx(pendingVfxStep);
                    pendingVfxStep = 0;
                }
            }

            if (attackTimer > 0f)
            {
                attackTimer -= dt;
                float elapsed = currentAttackDuration - attackTimer;
                if (elapsed < currentAttackDuration * 0.45f && locomotion)
                {
                    float stepSpeed = (lungeDistance / (currentAttackDuration * 0.45f)) * (comboStep == 3 ? 1.35f : 1.0f);
                    locomotion.ApplyAbilityMotion(lungeDir * (stepSpeed * dt));
                }

                if (attackTimer <= 0f)
                {
                    if (queuedNext)
                    {
                        queuedNext = false;
                        TriggerNextComboHit();
                    }
                    else
                    {
                        if (locomotion) locomotion.MovementLocked = false;
                        if (animator) animator.speed = 1f;
                    }
                }
            }
        }

        private void SetPistolMode(bool equipPistol)
        {
            pistolMode = equipPistol;
            if (pistolObj)  pistolObj.gameObject.SetActive(pistolMode);
            if (rightSaber) rightSaber.gameObject.SetActive(!pistolMode);
            if (leftSaber)  leftSaber.gameObject.SetActive(!pistolMode);
            if (!pistolMode && isAiming)
            {
                isAiming = false;
                if (animator) animator.SetBool(AimingHash, false);
                if (orbitCam) orbitCam.SetAiming(false);
            }
            if (pistolMode && isBlocking)
            {
                isBlocking = false;
                if (animator) animator.SetBool(BlockingHash, false);
                if (blockAura) blockAura.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void TriggerPistolShot()
        {
            pistolCooldown = 0.42f;
            attackTimer = 0.30f;
            currentAttackDuration = 0.30f;
            queuedNext = false;

            Vector3 aimDir = Camera.main ? Camera.main.transform.forward : transform.forward;
            Vector3 flatAim = new Vector3(aimDir.x, 0f, aimDir.z);
            if (flatAim.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flatAim.normalized);
            lungeDir = Vector3.zero;
            if (locomotion) locomotion.MovementLocked = true;
            if (orbitCam) orbitCam.AddImpulse(0.055f, 0.14f);

            if (animator)
            {
                animator.speed = 1.25f;
                animator.CrossFadeInFixedTime("PistolShoot", 0.04f, 0, 0f);
            }

            Vector3 spawnPos = pistolMuzzle ? pistolMuzzle.position : (transform.position + Vector3.up * 1.42f + transform.forward * 0.85f);
            Vector3 shotDir = aimDir.normalized;
            if (Camera.main && Physics.Raycast(Camera.main.transform.position + Camera.main.transform.forward * 1.5f, aimDir, out var aimHit, 120f))
            {
                Vector3 toHit = aimHit.point - spawnPos;
                if (toHit.sqrMagnitude > 1.5f) shotDir = toHit.normalized;
            }

            ElementalVfxFactory.SpawnMuzzleFlash(spawnPos, shotDir, element, auraParticleMaterial, sparkMaterial, smokeMaterial);
            PirateLegends.Audio.ElementalAudioHub.PlayShot(spawnPos, element);
            swingLightIntensity = 14f;

            GameObject bgo = elementalBulletPrefab
                ? Instantiate(elementalBulletPrefab, spawnPos, Quaternion.LookRotation(shotDir))
                : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bgo.name = $"{element}ElementalBullet";
            bgo.transform.position = spawnPos;
            bgo.transform.rotation = Quaternion.LookRotation(shotDir);
            bgo.transform.localScale = Vector3.one * 0.95f;
            StripColliders(bgo);
            if (bladeSheathMaterial)
            {
                foreach (var r in bgo.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterial = bladeSheathMaterial;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            ElementalVfxFactory.AttachBulletVfx(bgo, element, auraParticleMaterial, sparkMaterial, smokeMaterial);

            var tr = bgo.AddComponent<TrailRenderer>();
            tr.time = 0.22f;
            tr.startWidth = 0.28f;
            tr.endWidth = 0.02f;
            tr.minVertexDistance = 0.05f;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var bg = new Gradient();
            bg.SetKeys(
                new[] { new GradientColorKey(coreColor, 0f), new GradientColorKey(midColor, 0.5f), new GradientColorKey(darkColor, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = bg;
            if (auraParticleMaterial) tr.sharedMaterial = auraParticleMaterial;
            else if (sparkMaterial) tr.sharedMaterial = sparkMaterial;

            var bl = bgo.AddComponent<Light>();
            bl.type = LightType.Point;
            bl.color = midColor;
            bl.range = 7f;
            bl.intensity = 10f;
            bl.shadows = LightShadows.None;

            activeBullets.Add(new ActiveBullet
            {
                go = bgo,
                velocity = shotDir * (element == PirateElement.Lightning ? 46f : 36f),
                life = 0f,
                maxLife = 2.6f
            });
        }

        private void SpawnElementalImpactBurst(Vector3 point, bool isHeavy = false)
        {
            ElementalVfxFactory.SpawnImpactExplosion(point, element, auraParticleMaterial, sparkMaterial, smokeMaterial, isHeavy);
        }

        private void TriggerNextComboHit()
        {
            comboStep = (comboStep % 3) + 1;
            currentAttackDuration = comboStep == 1 ? hit1Duration : comboStep == 2 ? hit2Duration : hit3Duration;
            attackTimer = currentAttackDuration;
            comboWindowTimer = comboResetSeconds;
            queuedNext = false;

            Vector3 aimFwd = Camera.main ? Camera.main.transform.forward : transform.forward;
            aimFwd.y = 0f;
            if (aimFwd.sqrMagnitude > 0.01f)
            {
                aimFwd.Normalize();
                transform.rotation = Quaternion.LookRotation(aimFwd);
            }
            lungeDir = transform.forward;
            if (locomotion) locomotion.MovementLocked = true;

            if (animator)
            {
                string stateName = comboStep == 1 ? "BasicAttack1" : comboStep == 2 ? "BasicAttack2" : "BasicAttack3";
                animator.speed = 1.0f;
                animator.CrossFadeInFixedTime(stateName, 0.10f, 0, 0f);
            }
            pendingVfxStep = comboStep;
            vfxDelayTimer = comboStep == 3 ? 0.14f : 0.10f;
        }

        private void EmitComboSlashVfx(int step)
        {
            if (orbitCam) orbitCam.AddImpulse(step == 3 ? 0.06f : 0.03f, step == 3 ? 0.16f : 0.10f);
            Vector3 chestPos = transform.position + Vector3.up * 1.25f + transform.forward * 0.40f;
            ElementalVfxFactory.SpawnSlashPowerAccent(chestPos, transform.forward, transform.right, element, step, auraParticleMaterial, sparkMaterial, smokeMaterial);
            PirateLegends.Audio.ElementalAudioHub.PlaySlash(chestPos, element, step);
            if (step == 1)
            {
                SpawnSlash(slashArcPrefab, chestPos, Quaternion.Euler(14f, transform.eulerAngles.y, -26f), 145f, 0.94f, 1.50f, 0.34f);
                SpawnSlash(slashArcPrefab, chestPos + transform.forward * 0.20f, Quaternion.Euler(22f, transform.eulerAngles.y, -20f), 150f, 0.76f, 1.25f, 0.28f);
                SpawnSlash(slashArcPrefab, chestPos + transform.forward * 0.10f, Quaternion.Euler(6f, transform.eulerAngles.y, -32f), 140f, 0.62f, 1.05f, 0.24f);
                swingLightIntensity = 16f;
                if (burstSparks) burstSparks.Emit(36);
                DealMeleeConeDamage(26f, 3.3f, 110f, isHeavy: false);
            }
            else if (step == 2)
            {
                SpawnSlash(slashArcPrefab, chestPos, Quaternion.Euler(-12f, transform.eulerAngles.y, 204f), -150f, 0.98f, 1.58f, 0.34f);
                SpawnSlash(slashArcPrefab, chestPos + transform.forward * 0.20f, Quaternion.Euler(-18f, transform.eulerAngles.y, 198f), -155f, 0.80f, 1.32f, 0.28f);
                SpawnSlash(slashArcPrefab, chestPos + transform.forward * 0.10f, Quaternion.Euler(-4f, transform.eulerAngles.y, 210f), -145f, 0.66f, 1.12f, 0.24f);
                swingLightIntensity = 18f;
                if (burstSparks) burstSparks.Emit(42);
                DealMeleeConeDamage(30f, 3.4f, 115f, isHeavy: false);
            }
            else
            {
                SpawnSlash(crossSlashPrefab ? crossSlashPrefab : slashArcPrefab, chestPos + transform.forward * 0.28f,
                    Quaternion.Euler(0f, transform.eulerAngles.y, 0f), 22f, 1.18f, 1.92f, 0.44f);
                SpawnSlash(slashArcPrefab, chestPos + transform.forward * 0.16f, Quaternion.Euler(10f, transform.eulerAngles.y, 0f), 170f, 1.02f, 1.72f, 0.36f);
                SpawnElementalWave(transform.position + Vector3.up * 0.08f + transform.forward * 1.1f, transform.forward);
                swingLightIntensity = 24f;
                if (burstSparks) burstSparks.Emit(60);
                DealMeleeConeDamage(46f, 3.9f, 130f, isHeavy: true);
            }
        }

        private void DealMeleeConeDamage(float damage, float range, float halfAngleDeg, bool isHeavy)
        {
            Vector3 center = transform.position + Vector3.up * 1.1f + transform.forward * (range * 0.42f);
            var cols = Physics.OverlapSphere(center, range * 0.78f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var hitSet = new HashSet<IDamageable>();
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i].transform.IsChildOf(transform)) continue;
                var dmg = cols[i].GetComponentInParent<IDamageable>();
                if (dmg == null || !dmg.IsAlive || !hitSet.Add(dmg)) continue;

                Vector3 targetPos = cols[i].bounds.center;
                Vector3 toTarget = targetPos - transform.position;
                Vector3 flatDir = new Vector3(toTarget.x, 0f, toTarget.z);
                if (flatDir.magnitude > range + 0.6f) continue;
                if (flatDir.sqrMagnitude > 0.25f && Vector3.Angle(transform.forward, flatDir.normalized) > halfAngleDeg) continue;

                Vector3 hitDir = flatDir.sqrMagnitude > 0.01f ? flatDir.normalized : transform.forward;
                dmg.TakeDamage(damage, targetPos, hitDir, gameObject, isHeavy);
                ElementalVfxFactory.SpawnMeleeHitImpact(targetPos, hitDir, element, auraParticleMaterial, sparkMaterial, isHeavy);
            }
        }

        private void SpawnSlash(GameObject prefab, Vector3 pos, Quaternion rot, float sweepDeg, float s0, float s1, float maxLife)
        {
            if (!prefab) return;
            var go = Instantiate(prefab, pos, rot);
            StripColliders(go);
            Material instMat = null;
            if (slashMaterial)
            {
                instMat = new Material(slashMaterial);
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterial = instMat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }
            go.transform.localScale = Vector3.one * s0;
            activeSlashes.Add(new ActiveSlash
            {
                go = go, mat = instMat, life = 0f, maxLife = maxLife,
                sweepDeg = sweepDeg, startScale = s0, endScale = s1
            });
        }

        private void SpawnElementalWave(Vector3 pos, Vector3 dir)
        {
            if (!wavePrefab) return;
            var go = Instantiate(wavePrefab, pos, Quaternion.LookRotation(dir));
            StripColliders(go);
            Material instMat = null;
            if (slashMaterial)
            {
                instMat = new Material(slashMaterial);
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterial = instMat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }
            go.transform.localScale = new Vector3(1.1f, 1.0f, 1.1f);
            ElementalVfxFactory.AttachWaveTrailVfx(go, element, auraParticleMaterial, sparkMaterial, smokeMaterial);
            activeWaves.Add(new ActiveWave
            {
                go = go, mat = instMat, velocity = dir * 18.5f, life = 0f, maxLife = 0.65f,
                hitTargets = new HashSet<IDamageable>()
            });
        }

        private void UpdateVfx(float dt)
        {
            for (int i = activeSlashes.Count - 1; i >= 0; i--)
            {
                var s = activeSlashes[i];
                s.life += dt;
                float t = Mathf.Clamp01(s.life / s.maxLife);
                if (s.go)
                {
                    s.go.transform.Rotate(0f, (s.sweepDeg / s.maxLife) * dt, 0f, Space.Self);
                    s.go.transform.localScale = Vector3.one * Mathf.Lerp(s.startScale, s.endScale, Mathf.Sqrt(t));
                }
                if (s.mat)
                {
                    if (s.mat.HasProperty("_Progress")) s.mat.SetFloat("_Progress", Mathf.Lerp(0.05f, 1.48f, Mathf.Pow(t, 0.72f)));
                    if (s.mat.HasProperty("_Fade"))
                    {
                        float fade = t < 0.14f ? (t / 0.14f) : (1f - (t - 0.14f) / 0.86f);
                        s.mat.SetFloat("_Fade", Mathf.Clamp01(fade));
                    }
                }
                if (s.life >= s.maxLife)
                {
                    if (s.go) Destroy(s.go);
                    if (s.mat) Destroy(s.mat);
                    activeSlashes.RemoveAt(i);
                }
            }

            for (int i = activeWaves.Count - 1; i >= 0; i--)
            {
                var w = activeWaves[i];
                w.life += dt;
                float t = Mathf.Clamp01(w.life / w.maxLife);
                if (w.go)
                {
                    w.go.transform.position += w.velocity * dt;
                    float grow = Mathf.Lerp(1.0f, 2.2f, t);
                    w.go.transform.localScale = new Vector3(grow, Mathf.Lerp(1.1f, 0.7f, t), grow);
                    var waveCols = Physics.OverlapSphere(w.go.transform.position + Vector3.up * 0.85f, 1.45f * grow * 0.65f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    for (int c = 0; c < waveCols.Length; c++)
                    {
                        if (waveCols[c].transform.IsChildOf(transform)) continue;
                        var dmg = waveCols[c].GetComponentInParent<IDamageable>();
                        if (dmg != null && dmg.IsAlive && w.hitTargets != null && w.hitTargets.Add(dmg))
                        {
                            dmg.TakeDamage(34f, waveCols[c].bounds.center, w.velocity.normalized, gameObject, true);
                            SpawnElementalImpactBurst(waveCols[c].bounds.center);
                        }
                    }
                }
                if (w.mat && w.mat.HasProperty("_Fade"))
                {
                    float fade = t < 0.12f ? (t / 0.12f) : (1f - (t - 0.12f) / 0.88f);
                    w.mat.SetFloat("_Fade", Mathf.Clamp01(fade));
                }
                if (w.life >= w.maxLife)
                {
                    if (w.go) Destroy(w.go);
                    if (w.mat) Destroy(w.mat);
                    activeWaves.RemoveAt(i);
                }
            }

            for (int i = activeBullets.Count - 1; i >= 0; i--)
            {
                var b = activeBullets[i];
                b.life += dt;
                bool hit = false;
                if (b.go)
                {
                    Vector3 pos = b.go.transform.position;
                    Vector3 step = b.velocity * dt;
                    if (Physics.SphereCast(pos, 0.18f, step.normalized, out var hitInfo, step.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        if (!hitInfo.collider.transform.IsChildOf(transform))
                        {
                            var dmg = hitInfo.collider.GetComponentInParent<IDamageable>();
                            if (dmg != null && dmg.IsAlive)
                                dmg.TakeDamage(28f, hitInfo.point, step.normalized, gameObject, false);
                            SpawnElementalImpactBurst(hitInfo.point);
                            hit = true;
                        }
                    }
                    if (!hit) b.go.transform.position = pos + step;
                }
                if (hit || b.life >= b.maxLife)
                {
                    if (b.go) Destroy(b.go);
                    activeBullets.RemoveAt(i);
                }
            }
        }

        private static void StripColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
        }

        private void LateUpdate()
        {
            if (pistolMode && pistolObj && pistolObj.gameObject.activeInHierarchy && (isAiming || attackTimer > 0f))
            {
                Vector3 aimDir = Camera.main ? Camera.main.transform.forward : transform.forward;
                float recoilPitch = attackTimer > 0f ? Mathf.Sin(Mathf.Clamp01(attackTimer / 0.30f) * Mathf.PI) * -22f : 0f;
                pistolObj.rotation = Quaternion.LookRotation(aimDir.normalized, Vector3.up) * Quaternion.Euler(recoilPitch, 0f, 0f);
            }
        }

        private void OnGUI()
        {
            if (!input || !input.isActiveAndEnabled || Cursor.lockState != CursorLockMode.Locked) return;
            if (whiteTex == null)
            {
                whiteTex = new Texture2D(1, 1);
                whiteTex.SetPixel(0, 0, Color.white);
                whiteTex.Apply();
                slotStyle = new GUIStyle(GUI.skin.box) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
                slotStyle.normal.textColor = new Color(.78f, .84f, .90f);
                slotActiveStyle = new GUIStyle(GUI.skin.box) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                slotActiveStyle.normal.textColor = Color.white;
                hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleCenter };
                hintStyle.normal.textColor = new Color(.82f, .88f, .94f, .85f);
            }

            float barW = 330f, slotW = 158f, slotH = 38f;
            float bx = (Screen.width - barW) * 0.5f;
            float by = Screen.height - 68f;
            GUI.backgroundColor = !pistolMode ? uiAccent : new Color(0.12f, 0.14f, 0.18f, 0.72f);
            GUI.Box(new Rect(bx, by, slotW, slotH), !pistolMode ? $"▶ {saberLabel.ToUpperInvariant()}" : saberLabel, !pistolMode ? slotActiveStyle : slotStyle);
            GUI.backgroundColor = pistolMode ? uiAccent : new Color(0.12f, 0.14f, 0.18f, 0.72f);
            GUI.Box(new Rect(bx + slotW + 14f, by, slotW, slotH), pistolMode ? $"▶ {pistolLabel.ToUpperInvariant()}" : pistolLabel, pistolMode ? slotActiveStyle : slotStyle);
            GUI.backgroundColor = Color.white;
            GUI.Label(new Rect(bx, by + slotH + 2f, barW, 18f), "Q / Tab · Cambiar arma", hintStyle);

            if (pistolMode && isAiming)
            {
                float cx = Screen.width * 0.5f;
                float cy = Screen.height * 0.5f;
                GUI.color = coreColor;
                GUI.DrawTexture(new Rect(cx - 12f, cy - 1f, 8f, 2f), whiteTex);
                GUI.DrawTexture(new Rect(cx + 4f,  cy - 1f, 8f, 2f), whiteTex);
                GUI.DrawTexture(new Rect(cx - 1f,  cy - 12f, 2f, 8f), whiteTex);
                GUI.DrawTexture(new Rect(cx - 1f,  cy + 4f,  2f, 8f), whiteTex);
                GUI.color = midColor;
                GUI.DrawTexture(new Rect(cx - 1.5f, cy - 1.5f, 3f, 3f), whiteTex);
                GUI.color = Color.white;
            }
        }

        private void OnDisable()
        {
            attackTimer = 0f;
            comboStep = 0;
            queuedNext = false;
            isBlocking = false;
            isAiming = false;
            if (animator) { animator.SetBool(BlockingHash, false); animator.SetBool(AimingHash, false); animator.speed = 1f; }
            if (orbitCam) orbitCam.SetAiming(false);
            if (blockAura) blockAura.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (locomotion) locomotion.MovementLocked = false;
            foreach (var s in activeSlashes) { if (s.go) Destroy(s.go); if (s.mat) Destroy(s.mat); }
            foreach (var w in activeWaves) { if (w.go) Destroy(w.go); if (w.mat) Destroy(w.mat); }
            foreach (var b in activeBullets) { if (b.go) Destroy(b.go); }
            activeSlashes.Clear();
            activeWaves.Clear();
            activeBullets.Clear();
            SetPistolMode(false);
        }
    }
}
