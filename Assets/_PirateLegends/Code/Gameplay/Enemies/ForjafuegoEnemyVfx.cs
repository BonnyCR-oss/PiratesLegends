using UnityEngine;

namespace PirateLegends.Enemies
{
    public enum ForjafuegoEnemyKind
    {
        Aatrox,
        Shen,
        Shaco,
        Minion
    }

    /// <summary>
    /// Layered shader + particle + trail VFX controller synchronized with each Isla Forjafuego enemy's Animator.
    /// Uses Fresnel/dissolve energy meshes, real flame & smoke particles, ribbon trails, and dynamic flash lights.
    /// </summary>
    public sealed class ForjafuegoEnemyVfx : MonoBehaviour
    {
        [SerializeField] private ForjafuegoEnemyKind kind;
        [SerializeField] private Mesh slashMesh;
        [SerializeField] private Mesh shockwaveMesh;
        [SerializeField] private Mesh projectileMesh;
        [SerializeField] private Mesh spiritBladeMesh;
        [SerializeField] private Mesh shieldDomeMesh;
        [SerializeField] private Material primaryVfxMat;
        [SerializeField] private Material secondaryVfxMat;
        [SerializeField] private Material sparkMat;
        [SerializeField] private Material flameMat;
        [SerializeField] private Material smokeMat;
        [SerializeField] private Color primaryColor = new Color(1f, 0.35f, 0.05f, 1f);
        [SerializeField] private Color secondaryColor = new Color(1f, 0.78f, 0.22f, 1f);

        private Animator animator;
        private ForjafuegoEnemyCombat combat;
        private Transform spiritBladeTf;
        private GameObject shieldDomeGo;
        private ParticleSystem shieldRingPs;
        private int lastStateHash;
        private float lastNormalizedTime;
        private bool firedThisCycle;

        public void Configure(
            ForjafuegoEnemyKind enemyKind,
            Mesh slash, Mesh shockwave, Mesh projectile, Mesh spiritBlade, Mesh shieldDome,
            Material primaryMat, Material secondaryMat,
            Material sparks, Material flames, Material smoke,
            Color primaryCol, Color secondaryCol)
        {
            kind = enemyKind;
            slashMesh = slash;
            shockwaveMesh = shockwave;
            projectileMesh = projectile;
            spiritBladeMesh = spiritBlade;
            shieldDomeMesh = shieldDome;
            primaryVfxMat = primaryMat;
            secondaryVfxMat = secondaryMat;
            sparkMat = sparks;
            flameMat = flames;
            smokeMat = smoke;
            primaryColor = primaryCol;
            secondaryColor = secondaryCol;
        }

        private void Start()
        {
            animator = GetComponentInChildren<Animator>();
            combat = GetComponent<ForjafuegoEnemyCombat>();
            BuildPersistentAura();
            BuildCharacterSignatureProp();
        }

        private void BuildPersistentAura()
        {
            // 1. Subtle dark shadow/ember smoke rising from the character
            if (smokeMat)
            {
                var smGo = new GameObject("VFX_AuraSmoke_" + kind);
                smGo.transform.SetParent(transform, false);
                smGo.transform.localPosition = Vector3.up * (kind == ForjafuegoEnemyKind.Aatrox ? 0.8f : 0.5f);
                var sps = smGo.AddComponent<ParticleSystem>();
                var sm = sps.main;
                sm.loop = true;
                sm.prewarm = true;
                sm.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
                sm.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.65f);
                sm.startSize = new ParticleSystem.MinMaxCurve(0.45f, kind == ForjafuegoEnemyKind.Aatrox ? 1.15f : 0.78f);
                Color smokeTint = kind == ForjafuegoEnemyKind.Shaco
                    ? new Color(0.16f, 0.06f, 0.24f, 0.34f)
                    : new Color(0.16f, 0.10f, 0.09f, 0.28f);
                sm.startColor = smokeTint;
                sm.simulationSpace = ParticleSystemSimulationSpace.World;
                sm.maxParticles = 45;
                var sem = sps.emission;
                sem.rateOverTime = kind == ForjafuegoEnemyKind.Aatrox ? 10f : 6f;
                var ssh = sps.shape;
                ssh.shapeType = ParticleSystemShapeType.Circle;
                ssh.radius = kind == ForjafuegoEnemyKind.Aatrox ? 0.85f : 0.48f;
                ssh.rotation = new Vector3(-90f, 0f, 0f);
                var scol = sps.colorOverLifetime;
                scol.enabled = true;
                var sg = new Gradient();
                sg.SetKeys(
                    new[] { new GradientColorKey(smokeTint, 0f), new GradientColorKey(smokeTint * 0.5f, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(smokeTint.a, 0.25f), new GradientAlphaKey(0f, 1f) });
                scol.color = sg;
                smGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = smokeMat;
            }

            // 2. Crisp rising glowing sparks/embers
            var spGo = new GameObject("VFX_AuraSparks_" + kind);
            spGo.transform.SetParent(transform, false);
            spGo.transform.localPosition = Vector3.up * (kind == ForjafuegoEnemyKind.Aatrox ? 1.2f : 0.85f);
            var ps = spGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, kind == ForjafuegoEnemyKind.Aatrox ? 0.16f : 0.12f);
            main.startColor = new ParticleSystem.MinMaxGradient(primaryColor, secondaryColor);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 70;
            var em = ps.emission;
            em.rateOverTime = kind == ForjafuegoEnemyKind.Aatrox ? 18f : 11f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = kind == ForjafuegoEnemyKind.Aatrox ? 0.95f : 0.52f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);
            vel.y = new ParticleSystem.MinMaxCurve(0.55f, 1.45f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.22f, 0.22f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.45f;
            noise.frequency = 1.2f;
            if (sparkMat) spGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = sparkMat;

            // 3. Subtle warm rim point light
            var lightGo = new GameObject("VFX_Light_" + kind);
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = Vector3.up * 1.45f;
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = primaryColor;
            l.intensity = kind == ForjafuegoEnemyKind.Aatrox ? 7.5f : 4.2f;
            l.range = kind == ForjafuegoEnemyKind.Aatrox ? 8.5f : 5.5f;
            l.shadows = LightShadows.None;
        }

        private void BuildCharacterSignatureProp()
        {
            if (kind == ForjafuegoEnemyKind.Shen && spiritBladeMesh && primaryVfxMat)
            {
                var bladeGo = new GameObject("VFX_Shen_SpiritBlade");
                bladeGo.transform.SetParent(transform, false);
                bladeGo.transform.localPosition = new Vector3(0.85f, 1.55f, -0.45f);
                bladeGo.transform.localScale = Vector3.one * 0.85f;
                bladeGo.AddComponent<MeshFilter>().sharedMesh = spiritBladeMesh;
                bladeGo.AddComponent<MeshRenderer>().sharedMaterial = primaryVfxMat;
                spiritBladeTf = bladeGo.transform;

                // Fiery flame wisps clinging to Shen's Spirit Blade
                if (flameMat)
                {
                    var bf = CreateFlameEmitter(bladeGo.transform, Vector3.up * 0.7f, 0.18f, 0.45f, 0.95f, 1.4f, 12f, 0.55f);
                    bf.name = "VFX_ShenBladeFlames";
                }

                if (shieldDomeMesh && secondaryVfxMat)
                {
                    shieldDomeGo = new GameObject("VFX_Shen_FlameShield");
                    shieldDomeGo.transform.SetParent(transform, false);
                    shieldDomeGo.transform.localPosition = Vector3.zero;
                    shieldDomeGo.AddComponent<MeshFilter>().sharedMesh = shieldDomeMesh;
                    shieldDomeGo.AddComponent<MeshRenderer>().sharedMaterial = secondaryVfxMat;

                    // Orbiting fire ring around the shield base
                    var ringGo = new GameObject("VFX_ShenShieldRing");
                    ringGo.transform.SetParent(shieldDomeGo.transform, false);
                    ringGo.transform.localPosition = Vector3.up * 0.45f;
                    shieldRingPs = ringGo.AddComponent<ParticleSystem>();
                    var rm = shieldRingPs.main;
                    rm.loop = true;
                    rm.startLifetime = 0.65f;
                    rm.startSpeed = 0.6f;
                    rm.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.58f);
                    rm.startColor = new ParticleSystem.MinMaxGradient(primaryColor, secondaryColor);
                    var rem = shieldRingPs.emission;
                    rem.rateOverTime = 36f;
                    var rsh = shieldRingPs.shape;
                    rsh.shapeType = ParticleSystemShapeType.Circle;
                    rsh.radius = 1.25f;
                    rsh.rotation = new Vector3(-90f, 0f, 0f);
                    if (flameMat) ringGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = flameMat;

                    shieldDomeGo.SetActive(false);
                }
            }
            else if (kind == ForjafuegoEnemyKind.Minion && flameMat)
            {
                // Arcane glowing flame orb hovering near the minion's casting staff
                var orb = CreateFlameEmitter(transform, new Vector3(0.45f, 1.22f, 0.42f), 0.12f, 0.35f, 0.65f, 0.7f, 14f, 0.45f);
                orb.name = "VFX_MinionStaffFlame";
            }
        }

        private GameObject CreateFlameEmitter(Transform parent, Vector3 localPos, float radius, float sMin, float sMax, float speed, float rate, float life)
        {
            var go = new GameObject("VFX_Flames");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.75f, life * 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.7f, speed * 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(sMin, sMax);
            main.startColor = new ParticleSystem.MinMaxGradient(secondaryColor, primaryColor);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = rate;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 12f;
            sh.radius = radius;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(secondaryColor, 0f), new GradientColorKey(primaryColor, 0.5f), new GradientColorKey(primaryColor * 0.4f, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.65f, 0.18f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = flameMat;
            return go;
        }

        private void Update()
        {
            if (spiritBladeTf)
            {
                float t = Time.time;
                spiritBladeTf.localPosition = new Vector3(0.85f + Mathf.Sin(t * 2.1f) * 0.14f, 1.55f + Mathf.Sin(t * 3.0f) * 0.18f, -0.42f);
                spiritBladeTf.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.4f) * 8f, t * 55f, 12f);
            }

            if (!animator || !animator.isActiveAndEnabled) return;
            if (combat && !combat.IsAlive)
            {
                if (shieldDomeGo && shieldDomeGo.activeSelf) shieldDomeGo.SetActive(false);
                return;
            }
            var info = animator.GetCurrentAnimatorStateInfo(0);
            float nt = info.normalizedTime % 1f;
            if (info.shortNameHash != lastStateHash || nt < lastNormalizedTime - 0.5f)
            {
                lastStateHash = info.shortNameHash;
                firedThisCycle = false;
            }
            lastNormalizedTime = nt;

            if (shieldDomeGo)
            {
                bool isShieldState = info.IsName("AS_shenspell4") || (combat && combat.IsShielded);
                if (shieldDomeGo.activeSelf != isShieldState)
                    shieldDomeGo.SetActive(isShieldState);
                if (isShieldState)
                    shieldDomeGo.transform.Rotate(0f, 55f * Time.deltaTime, 0f);
            }

            if (!firedThisCycle && nt >= 0.28f)
            {
                firedThisCycle = true;
                TriggerStateVfx(info);
            }
        }

        private void TriggerStateVfx(AnimatorStateInfo info)
        {
            Vector3 fwd = transform.forward;
            switch (kind)
            {
                case ForjafuegoEnemyKind.Aatrox:
                    if (info.IsName("Attack1") || info.IsName("Attack2") || info.IsName("Attack3") || info.IsName("Crit"))
                    {
                        float roll = info.IsName("Attack2") ? -24f : info.IsName("Crit") ? 88f : 18f;
                        SpawnDissolveMesh(slashMesh, primaryVfxMat, transform.position + Vector3.up * 1.55f + fwd * 1.25f,
                            transform.rotation * Quaternion.Euler(0f, 0f, roll), 1.35f, 1.95f, 0.38f, fwd * 3.0f);
                        SpawnLayeredExplosion(transform.position + Vector3.up * 1.45f + fwd * 2.1f, primaryColor, secondaryColor, 20, 4.8f, false);
                    }
                    else if (info.IsName("Q1_Ult") || info.IsName("Q2_Ult") || info.IsName("Q3_Ult") || info.IsName("Spell4"))
                    {
                        Vector3 hitPos = transform.position + fwd * 2.5f;
                        SpawnDissolveMesh(shockwaveMesh, primaryVfxMat, hitPos, transform.rotation, 1.15f, 2.45f, 0.68f, Vector3.zero);
                        SpawnLayeredExplosion(hitPos + Vector3.up * 0.4f, primaryColor, secondaryColor, 36, 6.8f, true);
                    }
                    break;

                case ForjafuegoEnemyKind.Shen:
                    if (info.IsName("AS_ShenAttack1") || info.IsName("AS_ShenAttack2") || info.IsName("AS_shenspell1attack1"))
                    {
                        SpawnDissolveMesh(slashMesh, primaryVfxMat, transform.position + Vector3.up * 1.25f + fwd * 1.0f,
                            transform.rotation * Quaternion.Euler(0f, 0f, info.IsName("AS_ShenAttack2") ? 22f : -18f), 0.92f, 1.40f, 0.34f, fwd * 2.4f);
                        SpawnLayeredExplosion(transform.position + Vector3.up * 1.2f + fwd * 1.4f, primaryColor, secondaryColor, 18, 4.0f, false);
                    }
                    break;

                case ForjafuegoEnemyKind.Shaco:
                    if (info.IsName("Spell3"))
                    {
                        Vector3 pOrigin = transform.position + Vector3.up * 1.25f + fwd * 0.85f;
                        Vector3 pDir = AimDirectionToPlayer(pOrigin, fwd);
                        SpawnProjectile(projectileMesh, primaryVfxMat, pOrigin, Quaternion.LookRotation(pDir), pDir * 18f, 1.05f, primaryColor, secondaryColor, 0.22f);
                    }
                    else if (info.IsName("Spell1"))
                        SpawnLayeredExplosion(transform.position + Vector3.up * 1.0f, primaryColor, secondaryColor, 32, 5.2f, true);
                    else if (info.IsName("Attack1") || info.IsName("Attack2") || info.IsName("Crit"))
                    {
                        SpawnDissolveMesh(slashMesh, primaryVfxMat, transform.position + Vector3.up * 1.12f + fwd * 0.9f,
                            transform.rotation * Quaternion.Euler(0f, 0f, info.IsName("Crit") ? 0f : -32f), 0.76f, 1.22f, 0.28f, fwd * 2.2f);
                        if (info.IsName("Crit"))
                            SpawnDissolveMesh(slashMesh, primaryVfxMat, transform.position + Vector3.up * 1.12f + fwd * 0.9f,
                                transform.rotation * Quaternion.Euler(0f, 0f, 32f), 0.76f, 1.22f, 0.28f, fwd * 2.2f);
                    }
                    break;

                case ForjafuegoEnemyKind.Minion:
                    if (info.IsName("Attack1") || info.IsName("Attack2"))
                    {
                        Vector3 pOrigin = transform.position + Vector3.up * 1.15f + fwd * 0.75f;
                        Vector3 pDir = AimDirectionToPlayer(pOrigin, fwd);
                        SpawnProjectile(projectileMesh, primaryVfxMat, pOrigin, Quaternion.LookRotation(pDir), pDir * 14f, 1.25f, primaryColor, secondaryColor, 0.34f);
                    }
                    break;
            }
        }

        private Vector3 AimDirectionToPlayer(Vector3 origin, Vector3 fallbackFwd)
        {
            var p = PirateLegends.Player.PlayerHealth.Active;
            if (p != null && p.CanBeTargeted)
            {
                Vector3 toP = (p.transform.position + Vector3.up * 1.1f) - origin;
                if (toP.sqrMagnitude > 0.25f && toP.sqrMagnitude < 900f)
                    return toP.normalized;
            }
            return fallbackFwd;
        }

        private void SpawnDissolveMesh(Mesh mesh, Material mat, Vector3 pos, Quaternion rot, float s0, float s1, float duration, Vector3 vel)
        {
            if (!mesh || !mat) return;
            var go = new GameObject("VFX_EnergyMesh");
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = Vector3.one * s0;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<DissolveVfxRunner>().Init(mr, duration, vel, s0, s1, Vector3.zero, null, null, null, Color.clear, Color.clear);
        }

        private void SpawnProjectile(Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3 vel, float duration, Color c1, Color c2, float trailWidth)
        {
            if (!mesh || !mat) return;
            var go = new GameObject("VFX_EnergyProjectile");
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = Vector3.one * 0.95f;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Smooth glowing ribbon TrailRenderer
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.28f;
            tr.startWidth = trailWidth;
            tr.endWidth = 0.02f;
            tr.material = sparkMat ? sparkMat : mat;
            var tg = new Gradient();
            tg.SetKeys(
                new[] { new GradientColorKey(c2, 0f), new GradientColorKey(c1, 0.55f), new GradientColorKey(c1 * 0.4f, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.55f, 0.5f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = tg;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Dynamic projectile light
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c1;
            l.intensity = 7f;
            l.range = 6.5f;
            l.shadows = LightShadows.None;

            // Spark trail particles
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.30f;
            main.startSpeed = 0.5f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = new ParticleSystem.MinMaxGradient(c2, c1);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 50f;
            if (sparkMat) go.GetComponent<ParticleSystemRenderer>().sharedMaterial = sparkMat;

            go.AddComponent<DissolveVfxRunner>().Init(mr, duration, vel, 0.95f, 1.05f, new Vector3(0f, 0f, 420f), sparkMat, flameMat, smokeMat, c1, c2);
        }

        private void SpawnLayeredExplosion(Vector3 pos, Color c1, Color c2, int sparkCount, float speed, bool withFlamesAndSmoke)
        {
            // 1. Stretched sparks burst
            var spGo = new GameObject("VFX_BurstSparks");
            spGo.transform.position = pos;
            var ps = spGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.68f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.gravityModifier = 0.45f;
            main.startColor = new ParticleSystem.MinMaxGradient(c2, c1);
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, sparkCount) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.28f;
            var r = spGo.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 2.6f;
            r.velocityScale = 0.08f;
            if (sparkMat) r.sharedMaterial = sparkMat;
            ps.Play();

            if (!withFlamesAndSmoke) return;

            // 2. Billowing flame burst
            if (flameMat)
            {
                var fGo = new GameObject("VFX_BurstFlames");
                fGo.transform.position = pos;
                var fps = fGo.AddComponent<ParticleSystem>();
                var fm = fps.main;
                fm.loop = false;
                fm.startLifetime = new ParticleSystem.MinMaxCurve(0.38f, 0.65f);
                fm.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.6f);
                fm.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.85f);
                fm.startColor = new ParticleSystem.MinMaxGradient(c2, c1);
                fm.stopAction = ParticleSystemStopAction.Destroy;
                var fem = fps.emission;
                fem.rateOverTime = 0f;
                fem.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });
                var fcol = fps.colorOverLifetime;
                fcol.enabled = true;
                var fg = new Gradient();
                fg.SetKeys(
                    new[] { new GradientColorKey(c2, 0f), new GradientColorKey(c1, 0.45f), new GradientColorKey(c1 * 0.3f, 1f) },
                    new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.55f, 0.5f), new GradientAlphaKey(0f, 1f) });
                fcol.color = fg;
                fGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = flameMat;
                fps.Play();
            }

            // 3. Expanding smoke ring
            if (smokeMat)
            {
                var smGo = new GameObject("VFX_BurstSmoke");
                smGo.transform.position = pos;
                var sps = smGo.AddComponent<ParticleSystem>();
                var sm = sps.main;
                sm.loop = false;
                sm.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.25f);
                sm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
                sm.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.2f);
                sm.startColor = new Color(0.14f, 0.11f, 0.12f, 0.42f);
                sm.stopAction = ParticleSystemStopAction.Destroy;
                var sem = sps.emission;
                sem.rateOverTime = 0f;
                sem.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });
                var scol = sps.colorOverLifetime;
                scol.enabled = true;
                var sg = new Gradient();
                sg.SetKeys(
                    new[] { new GradientColorKey(new Color(0.16f, 0.12f, 0.12f), 0f), new GradientColorKey(new Color(0.08f, 0.08f, 0.09f), 1f) },
                    new[] { new GradientAlphaKey(0.45f, 0f), new GradientAlphaKey(0f, 1f) });
                scol.color = sg;
                smGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = smokeMat;
                sps.Play();
            }
        }
    }

    internal sealed class DissolveVfxRunner : MonoBehaviour
    {
        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock mpb;
        private float elapsed, duration, startScale, endScale;
        private Vector3 velocity, spin;
        private Material sparkMat, flameMat, smokeMat;
        private Color c1, c2;

        public void Init(MeshRenderer mr, float life, Vector3 vel, float s0, float s1, Vector3 angularVel,
            Material spMat, Material flMat, Material smMat, Color col1, Color col2)
        {
            meshRenderer = mr;
            mpb = new MaterialPropertyBlock();
            duration = life;
            velocity = vel;
            startScale = s0;
            endScale = s1;
            spin = angularVel;
            sparkMat = spMat;
            flameMat = flMat;
            smokeMat = smMat;
            c1 = col1;
            c2 = col2;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(duration, 0.01f));
            transform.position += velocity * Time.deltaTime;
            if (spin.sqrMagnitude > 0.01f) transform.Rotate(spin * Time.deltaTime, Space.Self);
            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);

            // Smooth noise dissolve fade-out in the second half of lifetime (no harsh pop-out)
            if (meshRenderer)
            {
                float fade = t < 0.25f ? Mathf.SmoothStep(0f, 1f, t / 0.25f) : Mathf.SmoothStep(1f, 0f, (t - 0.25f) / 0.75f);
                meshRenderer.GetPropertyBlock(mpb);
                mpb.SetFloat(FadeId, fade);
                meshRenderer.SetPropertyBlock(mpb);
            }

            if (elapsed >= duration)
            {
                if (sparkMat && c1.a > 0.01f)
                {
                    var bgo = new GameObject("VFX_ProjectileImpact");
                    bgo.transform.position = transform.position;
                    var ps = bgo.AddComponent<ParticleSystem>();
                    var main = ps.main;
                    main.loop = false;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 5.2f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.26f);
                    main.startColor = new ParticleSystem.MinMaxGradient(c2, c1);
                    main.stopAction = ParticleSystemStopAction.Destroy;
                    var em = ps.emission;
                    em.rateOverTime = 0f;
                    em.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });
                    var r = bgo.GetComponent<ParticleSystemRenderer>();
                    r.renderMode = ParticleSystemRenderMode.Stretch;
                    r.lengthScale = 2.4f;
                    r.sharedMaterial = sparkMat;
                    ps.Play();

                    if (flameMat)
                    {
                        var fgo = new GameObject("VFX_ProjectileFlameFlash");
                        fgo.transform.position = transform.position;
                        var fps = fgo.AddComponent<ParticleSystem>();
                        var fm = fps.main;
                        fm.loop = false;
                        fm.startLifetime = 0.38f;
                        fm.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.8f);
                        fm.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.35f);
                        fm.startColor = new ParticleSystem.MinMaxGradient(c2, c1);
                        fm.stopAction = ParticleSystemStopAction.Destroy;
                        var fem = fps.emission;
                        fem.rateOverTime = 0f;
                        fem.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });
                        fgo.GetComponent<ParticleSystemRenderer>().sharedMaterial = flameMat;
                        fps.Play();
                    }
                }
                Destroy(gameObject);
            }
        }
    }
}
