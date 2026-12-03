using UnityEngine;
using PirateLegends.CameraSystem;
using PirateLegends.Combat;
using PirateLegends.Player;

namespace PirateLegends.Ships
{
    /// <summary>
    /// Parabolic physics naval cannonball with 100% URP-safe AAA VFX (ZERO magenta particles!):
    /// - Fiery gunpowder trail
    /// - Multi-layer ship hull explosion (4x4 animated fire flipbook, rising black smoke plume,
    ///   wood splinters, stretched glowing embers, expanding shockwave ring & HDR point light)
    /// - Multi-stage ocean water geyser (central column + spray crown + expanding surface foam ring)
    /// </summary>
    public sealed class NavalCannonball : MonoBehaviour
    {
        public ShipHealth OwnerShip { get; set; }
        public float Damage { get; set; } = 65f;
        public float SeaLevel { get; set; } = 0f;
        public float Gravity { get; set; } = -18f;
        public bool IsEnemyShot { get; set; }

        private Vector3 velocity;
        private float life;
        private bool detonated;

        private static AudioClip splashClip;
        private static AudioClip woodHitClip;

        // Cached 100% URP-safe materials (never Built-in pink Default-Particle!)
        private static Texture2D softDotTex;
        private static Material urpAlphaMat;
        private static Material urpAdditiveMat;
        private static Material urpSolidMat;

        public static Material GetUrpAlphaParticleMat()
        {
            if (urpAlphaMat) return urpAlphaMat;
            EnsureSoftDotTex();
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            urpAlphaMat = new Material(sh) { name = "MAT_Naval_URP_Alpha" };
            urpAlphaMat.SetTexture("_BaseMap", softDotTex);
            urpAlphaMat.SetFloat("_Surface", 1f); // Transparent
            urpAlphaMat.SetFloat("_Blend", 0f);   // Alpha
            urpAlphaMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            urpAlphaMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            urpAlphaMat.SetInt("_ZWrite", 0);
            urpAlphaMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            urpAlphaMat.renderQueue = 3000;
            return urpAlphaMat;
        }

        public static Material GetUrpAdditiveParticleMat()
        {
            if (urpAdditiveMat) return urpAdditiveMat;
            EnsureSoftDotTex();
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            urpAdditiveMat = new Material(sh) { name = "MAT_Naval_URP_Additive" };
            urpAdditiveMat.SetTexture("_BaseMap", softDotTex);
            urpAdditiveMat.SetFloat("_Surface", 1f);
            urpAdditiveMat.SetFloat("_Blend", 2f); // Additive
            urpAdditiveMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            urpAdditiveMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            urpAdditiveMat.SetInt("_ZWrite", 0);
            urpAdditiveMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            urpAdditiveMat.renderQueue = 3100;
            return urpAdditiveMat;
        }

        public static Material GetUrpSolidWoodMat()
        {
            if (urpSolidMat) return urpSolidMat;
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            urpSolidMat = new Material(sh) { name = "MAT_Naval_URP_Wood" };
            urpSolidMat.SetColor("_BaseColor", Color.white);
            return urpSolidMat;
        }

        private static void EnsureSoftDotTex()
        {
            if (softDotTex) return;
            softDotTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float nx = (x - 31.5f) / 31.5f;
                float ny = (y - 31.5f) / 31.5f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Pow(Mathf.Clamp01(1f - r), 1.85f);
                softDotTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            softDotTex.Apply();
        }

        public void Launch(Vector3 initialVelocity, ShipHealth owner, float damage, float seaY, bool enemy)
        {
            velocity = initialVelocity;
            OwnerShip = owner;
            Damage = damage;
            SeaLevel = seaY;
            IsEnemyShot = enemy;

            if (!splashClip)  splashClip  = Resources.Load<AudioClip>("Audio/Naval/SFX_Naval_WaterSplash");
            if (!woodHitClip) woodHitClip = Resources.Load<AudioClip>("Audio/Naval/SFX_Naval_WoodImpact");

            // Crisp URP-safe fiery gunpowder trail behind the cannonball!
            var tr = gameObject.AddComponent<TrailRenderer>();
            tr.time = 0.55f;
            tr.startWidth = 0.40f;
            tr.endWidth = 0.03f;
            tr.minVertexDistance = 0.14f;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.sharedMaterial = GetUrpAdditiveParticleMat();
            var grad = new Gradient();
            Color c0 = enemy ? new Color(1f, 0.28f, 0.10f) : new Color(1f, 0.78f, 0.30f);
            Color c1 = new Color(0.28f, 0.24f, 0.22f);
            grad.SetKeys(
                new[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = grad;
        }

        private void Update()
        {
            if (detonated) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            life += dt;
            if (life > 9f) { Destroy(gameObject); return; }

            Vector3 prevPos = transform.position;
            velocity.y += Gravity * dt;
            Vector3 nextPos = prevPos + velocity * dt;
            Vector3 seg = nextPos - prevPos;
            float dist = seg.magnitude;

            // 1. Check direct hull collision via SphereCast (zero tunneling!)
            if (dist > 0.001f)
            {
                var hits = Physics.SphereCastAll(prevPos, 0.60f, seg / dist, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < hits.Length; i++)
                {
                    var ship = hits[i].collider.GetComponentInParent<ShipHealth>();
                    if (ship != null && ship == OwnerShip) continue;
                    if (ship != null)
                    {
                        DetonateOnShip(ship, hits[i].point, hits[i].normal);
                        return;
                    }
                }
            }

            // 2. Check ocean surface impact -> towering multi-stage geyser!
            if (nextPos.y <= SeaLevel)
            {
                nextPos.y = SeaLevel;
                DetonateOnWater(nextPos);
                return;
            }

            transform.position = nextPos;
            transform.Rotate(360f * dt, 220f * dt, 0f);
        }

        private void DetonateOnShip(ShipHealth targetShip, Vector3 hitPoint, Vector3 normal)
        {
            detonated = true;
            targetShip.TakeHullDamage(Damage, hitPoint, IsEnemyShot);

            // AAA 6-Layer GPU-Rich 100% URP-Safe Naval Hull Explosion!
            SpawnHullFireballAndSmoke(hitPoint, normal, IsEnemyShot);
            SpawnWoodSplintersAndEmbers(hitPoint, normal);
            SpawnHeatDistortionWave(hitPoint, 1.2f, 11.5f, 0.45f);
            SpawnShockwaveRing(hitPoint + normal * 0.25f, Quaternion.LookRotation(normal.sqrMagnitude > 0.01f ? normal : Vector3.up),
                IsEnemyShot ? new Color(2.8f, 0.55f, 0.20f, 0.95f) : new Color(3.2f, 1.60f, 0.38f, 0.95f), 0.9f, 11.5f, 0.46f);
            SpawnExplosionLight(hitPoint + normal * 0.8f, IsEnemyShot ? new Color(1f, 0.35f, 0.14f) : new Color(1f, 0.65f, 0.24f), 48f, 28f, 0.42f);

            Play3DClip(woodHitClip, hitPoint, 0.98f, Random.Range(0.90f, 1.08f));

            CombatFeedback.SpawnPopup(hitPoint + Vector3.up * 2.8f, $"-{Damage:0}",
                IsEnemyShot ? new Color(1f, 0.30f, 0.25f) : new Color(1f, 0.88f, 0.34f), true, 1.4f);

            var cam = Camera.main ? Camera.main.GetComponent<ThirdPersonOrbitCamera>() : null;
            if (cam && Vector3.Distance(cam.transform.position, hitPoint) < 75f)
                cam.AddImpulse(0.16f, 0.32f);

            Destroy(gameObject);
        }

        private void DetonateOnWater(Vector3 hitPoint)
        {
            detonated = true;
            SpawnWaterGeyserMultiStage(hitPoint);
            SpawnShockwaveRing(hitPoint + Vector3.up * 0.25f, Quaternion.Euler(90f, 0f, 0f),
                new Color(0.85f, 0.96f, 1.0f, 0.88f), 1.2f, 14f, 0.85f);
            Play3DClip(splashClip, hitPoint, 0.85f, Random.Range(0.88f, 1.12f));
            Destroy(gameObject);
        }

        private static ParticleSystem CreateCleanPs(string name, Vector3 pos, float duration)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = duration;
            return ps;
        }

        private static void Enable4x4Flipbook(ParticleSystem ps)
        {
            var tsa = ps.textureSheetAnimation;
            tsa.enabled = true;
            tsa.numTilesX = 4;
            tsa.numTilesY = 4;
            tsa.animation = ParticleSystemAnimationType.WholeSheet;
        }

        public static void SpawnCannonMuzzleBlast(Vector3 pos, Vector3 dir, bool isEnemy)
        {
            var fireMat  = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_FireFlipbook");
            var smokeMat = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_SmokeFlipbook");
            Quaternion rot = Quaternion.LookRotation(dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward);

            // 1. Blazing HDR Gunpowder Flame Cone
            var flame = CreateCleanPs("VFX_CannonMuzzle_Flame", pos, 0.35f);
            flame.transform.rotation = rot;
            var fm = flame.main;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            fm.startSpeed = new ParticleSystem.MinMaxCurve(8f, 18f);
            fm.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.6f);
            fm.startColor = isEnemy
                ? new ParticleSystem.MinMaxGradient(new Color(3.2f, 0.65f, 0.22f, 1f), new Color(2.4f, 0.20f, 0.08f, 1f))
                : new ParticleSystem.MinMaxGradient(new Color(3.5f, 1.85f, 0.55f, 1f), new Color(2.8f, 0.65f, 0.12f, 1f));
            var fem = flame.emission; fem.rateOverTime = 0f; fem.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });
            var fsh = flame.shape; fsh.shapeType = ParticleSystemShapeType.Cone; fsh.angle = 20f; fsh.radius = 0.22f;
            var frend = flame.GetComponent<ParticleSystemRenderer>();
            if (fireMat) { frend.sharedMaterial = fireMat; Enable4x4Flipbook(flame); }
            else frend.sharedMaterial = GetUrpAdditiveParticleMat();
            flame.Play();
            Destroy(flame.gameObject, 1.0f);

            // 2. Thick Billowing Black-Powder Smoke Cloud
            var smoke = CreateCleanPs("VFX_CannonMuzzle_Smoke", pos + dir * 0.4f, 0.6f);
            smoke.transform.rotation = rot;
            var sm = smoke.main;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(4f, 11f);
            sm.startSize = new ParticleSystem.MinMaxCurve(1.6f, 4.2f);
            sm.gravityModifier = -0.22f;
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.32f, 0.30f, 0.28f, 0.78f), new Color(0.12f, 0.12f, 0.13f, 0.62f));
            var sem = smoke.emission; sem.rateOverTime = 0f; sem.SetBursts(new[] { new ParticleSystem.Burst(0.02f, 34) });
            var ssh = smoke.shape; ssh.shapeType = ParticleSystemShapeType.Cone; ssh.angle = 32f; ssh.radius = 0.30f;
            var srend = smoke.GetComponent<ParticleSystemRenderer>();
            if (smokeMat) { srend.sharedMaterial = smokeMat; Enable4x4Flipbook(smoke); }
            else srend.sharedMaterial = GetUrpAlphaParticleMat();
            smoke.Play();
            Destroy(smoke.gameObject, 4.0f);

            // 3. 75 High-Velocity Stretched Burning Powder Sparks
            var sparks = CreateCleanPs("VFX_CannonMuzzle_Sparks", pos, 0.4f);
            sparks.transform.rotation = rot;
            var spm = sparks.main;
            spm.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
            spm.startSpeed = new ParticleSystem.MinMaxCurve(14f, 32f);
            spm.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
            spm.gravityModifier = 0.85f;
            spm.startColor = new ParticleSystem.MinMaxGradient(new Color(3.6f, 2.1f, 0.65f, 1f), new Color(2.6f, 0.65f, 0.12f, 1f));
            var spem = sparks.emission; spem.rateOverTime = 0f; spem.SetBursts(new[] { new ParticleSystem.Burst(0f, 75) });
            var spsh = sparks.shape; spsh.shapeType = ParticleSystemShapeType.Cone; spsh.angle = 26f; spsh.radius = 0.18f;
            var sprend = sparks.GetComponent<ParticleSystemRenderer>();
            sprend.renderMode = ParticleSystemRenderMode.Stretch; sprend.lengthScale = 2.8f;
            sprend.sharedMaterial = GetUrpAdditiveParticleMat();
            sparks.Play();
            Destroy(sparks.gameObject, 1.5f);

            // 4. Real-Time Heat Distortion Wave + Transient HDR Muzzle Light!
            SpawnHeatDistortionWave(pos + dir * 0.6f, 0.6f, 5.5f, 0.30f);
            SpawnExplosionLight(pos + dir * 0.5f, isEnemy ? new Color(1f, 0.35f, 0.12f) : new Color(1f, 0.68f, 0.25f), 42f, 18f, 0.24f);
        }

        private static void SpawnHeatDistortionWave(Vector3 pos, float s0, float s1, float dur)
        {
            var mat = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_HeatDistortion");
            if (!mat) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "VFX_NavalHeatDistortion";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * s0;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = new Material(mat);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<NavalShockwaveFade>().Init(r.sharedMaterial, Color.white, s0, s1, dur);
        }

        private static void SpawnHullFireballAndSmoke(Vector3 pos, Vector3 normal, bool enemy)
        {
            var fireMat  = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_FireFlipbook");
            var smokeMat = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_SmokeFlipbook");

            // 1. Blazing HDR Animated Fireball Burst
            var fire = CreateCleanPs("VFX_NavalHullFireball", pos, 0.55f);
            var fm = fire.main;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.90f);
            fm.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 10.5f);
            fm.startSize = new ParticleSystem.MinMaxCurve(2.0f, 4.6f);
            fm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            fm.startColor = enemy
                ? new ParticleSystem.MinMaxGradient(new Color(2.6f, 0.50f, 0.16f, 1f), new Color(1.8f, 0.15f, 0.06f, 0.95f))
                : new ParticleSystem.MinMaxGradient(new Color(3.0f, 1.45f, 0.30f, 1f), new Color(2.2f, 0.42f, 0.08f, 0.95f));
            var fem = fire.emission; fem.rateOverTime = 0f; fem.SetBursts(new[] { new ParticleSystem.Burst(0f, 44) });
            var fsh = fire.shape; fsh.shapeType = ParticleSystemShapeType.Sphere; fsh.radius = 0.85f;
            var frend = fire.GetComponent<ParticleSystemRenderer>();
            if (fireMat) { frend.sharedMaterial = fireMat; Enable4x4Flipbook(fire); }
            else frend.sharedMaterial = GetUrpAdditiveParticleMat();
            fire.Play();
            Destroy(fire.gameObject, 1.8f);

            // 2. Billowing Black-Powder & Charred Timber Smoke Plume
            var smoke = CreateCleanPs("VFX_NavalBlackSmoke", pos + normal * 0.4f, 0.8f);
            var sm = smoke.main;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.4f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 8.2f);
            sm.startSize = new ParticleSystem.MinMaxCurve(2.4f, 6.2f);
            sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            sm.gravityModifier = -0.38f;
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.16f, 0.14f, 0.13f, 0.85f), new Color(0.06f, 0.06f, 0.07f, 0.72f));
            var sem = smoke.emission; sem.rateOverTime = 0f; sem.SetBursts(new[] { new ParticleSystem.Burst(0.04f, 42) });
            var ssh = smoke.shape; ssh.shapeType = ParticleSystemShapeType.Cone; ssh.angle = 38f; ssh.radius = 0.9f;
            var srend = smoke.GetComponent<ParticleSystemRenderer>();
            if (smokeMat) { srend.sharedMaterial = smokeMat; Enable4x4Flipbook(smoke); }
            else srend.sharedMaterial = GetUrpAlphaParticleMat();
            smoke.Play();
            Destroy(smoke.gameObject, 4.0f);
        }

        private static void SpawnWoodSplintersAndEmbers(Vector3 pos, Vector3 normal)
        {
            // 1. Tumbling Dark Wood Splinters (100% URP-safe solid material -> NEVER pink!)
            var wood = CreateCleanPs("VFX_NavalWoodSplinters", pos, 0.5f);
            var wm = wood.main;
            wm.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.7f);
            wm.startSpeed = new ParticleSystem.MinMaxCurve(7f, 19f);
            wm.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.65f);
            wm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.25f, 0.10f, 1f), new Color(0.16f, 0.09f, 0.05f, 1f));
            wm.gravityModifier = 2.0f;
            var wem = wood.emission; wem.rateOverTime = 0f; wem.SetBursts(new[] { new ParticleSystem.Burst(0f, 64) });
            var wsh = wood.shape; wsh.shapeType = ParticleSystemShapeType.Hemisphere; wsh.radius = 0.75f;
            var wrend = wood.GetComponent<ParticleSystemRenderer>();
            wrend.renderMode = ParticleSystemRenderMode.Stretch;
            wrend.lengthScale = 2.6f;
            wrend.sharedMaterial = GetUrpSolidWoodMat();
            wood.Play();
            Destroy(wood.gameObject, 2.4f);

            // 2. High-Velocity Glowing Orange Embers
            var emb = CreateCleanPs("VFX_NavalEmbers", pos, 0.5f);
            var emm = emb.main;
            emm.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.45f);
            emm.startSpeed = new ParticleSystem.MinMaxCurve(10f, 25f);
            emm.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.32f);
            emm.startColor = new ParticleSystem.MinMaxGradient(new Color(3.2f, 1.65f, 0.40f, 1f), new Color(2.4f, 0.50f, 0.10f, 1f));
            emm.gravityModifier = 1.1f;
            var eem = emb.emission; eem.rateOverTime = 0f; eem.SetBursts(new[] { new ParticleSystem.Burst(0f, 110) });
            var esh = emb.shape; esh.shapeType = ParticleSystemShapeType.Sphere; esh.radius = 0.6f;
            var erend = emb.GetComponent<ParticleSystemRenderer>();
            erend.renderMode = ParticleSystemRenderMode.Stretch;
            erend.lengthScale = 2.5f;
            erend.sharedMaterial = GetUrpAdditiveParticleMat();
            emb.Play();
            Destroy(emb.gameObject, 2.2f);
        }

        private static void SpawnWaterGeyserMultiStage(Vector3 pos)
        {
            var alphaMat = GetUrpAlphaParticleMat();

            // 1. Towering Central Water Column (shoots 18-26m high!)
            var jet = CreateCleanPs("VFX_WaterGeyser_Column", pos + Vector3.up * 0.2f, 0.6f);
            var jm = jet.main;
            jm.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
            jm.startSpeed = new ParticleSystem.MinMaxCurve(15f, 26f);
            jm.startSize = new ParticleSystem.MinMaxCurve(1.5f, 3.6f);
            jm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.94f, 0.98f, 1f, 0.90f), new Color(0.62f, 0.88f, 0.98f, 0.72f));
            jm.gravityModifier = 2.6f;
            var jem = jet.emission; jem.rateOverTime = 0f; jem.SetBursts(new[] { new ParticleSystem.Burst(0f, 115) });
            var jsh = jet.shape; jsh.shapeType = ParticleSystemShapeType.Cone; jsh.angle = 11f; jsh.radius = 0.65f; jsh.rotation = new Vector3(-90f, 0f, 0f);
            jet.GetComponent<ParticleSystemRenderer>().sharedMaterial = alphaMat;
            jet.Play();
            Destroy(jet.gameObject, 2.8f);

            // 2. Wide Foaming Spray Crown at Base
            var crown = CreateCleanPs("VFX_WaterGeyser_Crown", pos + Vector3.up * 0.2f, 0.6f);
            var cm = crown.main;
            cm.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            cm.startSpeed = new ParticleSystem.MinMaxCurve(6f, 14f);
            cm.startSize = new ParticleSystem.MinMaxCurve(1.8f, 4.0f);
            cm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.90f, 0.97f, 1f, 0.82f), new Color(0.45f, 0.80f, 0.95f, 0.58f));
            cm.gravityModifier = 1.9f;
            var cem = crown.emission; cem.rateOverTime = 0f; cem.SetBursts(new[] { new ParticleSystem.Burst(0f, 75) });
            var csh = crown.shape; csh.shapeType = ParticleSystemShapeType.Cone; csh.angle = 48f; csh.radius = 1.2f; csh.rotation = new Vector3(-90f, 0f, 0f);
            crown.GetComponent<ParticleSystemRenderer>().sharedMaterial = alphaMat;
            crown.Play();
            Destroy(crown.gameObject, 2.2f);
        }

        private static void SpawnShockwaveRing(Vector3 pos, Quaternion rot, Color col, float startScale, float endScale, float dur)
        {
            var mat = Resources.Load<Material>("VFXPro/MAT_VFX_Pro_ImpactRingFlipbook") ?? GetUrpAdditiveParticleMat();
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "VFX_NavalShockwaveRing";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = Vector3.one * startScale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = new Material(mat);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var anim = go.AddComponent<NavalShockwaveFade>();
            anim.Init(r.sharedMaterial, col, startScale, endScale, dur);
        }

        private static void SpawnExplosionLight(Vector3 pos, Color col, float intensity, float range, float dur)
        {
            var go = new GameObject("VFX_NavalExplosionLight");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = col; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            go.AddComponent<NavalLightFade>().Init(l, intensity, dur);
        }

        private static void Play3DClip(AudioClip clip, Vector3 pos, float vol, float pitch)
        {
            if (!clip) return;
            var go = new GameObject("SFX_NavalOneShot");
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip; src.volume = vol; src.pitch = pitch;
            src.spatialBlend = 0.65f; src.minDistance = 12f; src.maxDistance = 180f;
            src.Play();
            Destroy(go, clip.length + 0.2f);
        }

        private sealed class NavalShockwaveFade : MonoBehaviour
        {
            private Material mat; private Color baseCol; private float s0, s1, dur, age;
            public void Init(Material m, Color c, float a, float b, float d) { mat = m; baseCol = c; s0 = a; s1 = b; dur = d; }
            private void Update()
            {
                age += Time.deltaTime;
                float t = Mathf.Clamp01(age / Mathf.Max(0.01f, dur));
                transform.localScale = Vector3.one * Mathf.Lerp(s0, s1, 1f - Mathf.Pow(1f - t, 3f));
                if (mat)
                {
                    var c = baseCol; c.a = baseCol.a * (1f - t);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                    else if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
                }
                if (age >= dur) { if (mat) Destroy(mat); Destroy(gameObject); }
            }
        }

        private sealed class NavalLightFade : MonoBehaviour
        {
            private Light l; private float i0, dur, age;
            public void Init(Light light, float startIntensity, float d) { l = light; i0 = startIntensity; dur = d; }
            private void Update()
            {
                age += Time.deltaTime;
                float t = Mathf.Clamp01(age / Mathf.Max(0.01f, dur));
                if (l) l.intensity = Mathf.Lerp(i0, 0f, t * t);
                if (age >= dur) Destroy(gameObject);
            }
        }
    }
}
