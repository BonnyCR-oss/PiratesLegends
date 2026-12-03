using UnityEngine;
using Fusion;
using PirateLegends.CameraSystem;
using PirateLegends.Combat;
using PirateLegends.Player;
using PirateLegends.Frostbound;

namespace PirateLegends.Multiplayer
{
    /// <summary>
    /// Photon Fusion 2 (Shared Mode) Network Controller for all 4 Elemental Pirate Prefabs.
    /// - Single-player safe: if not spawned via NetworkRunner, does nothing at all!
    /// - Local Player (HasStateAuthority): keeps input, locomotion, camera & combat active.
    /// - Remote Players (!HasStateAuthority): disables local input/camera/HUD, syncs Transform + Animator,
    ///   renders floating nameplate + HP bar, receives PvP damage & reproduces elemental VFX via RPC!
    /// </summary>
    public sealed class PirateNetworkPlayer : NetworkBehaviour, IDamageable
    {
        [SerializeField] private PirateElement element = PirateElement.Fire;

        [Networked] public NetworkString<_32> PlayerName { get; set; }
        [Networked] public float CurrentHealth { get; set; }
        [Networked] public float MaxHealth { get; set; }
        [Networked] private Vector3 NetPosition { get; set; }
        [Networked] private float NetYaw { get; set; }
        [Networked] private float NetSpeed { get; set; }
        [Networked] private NetworkBool NetGrounded { get; set; }
        [Networked] private int NetAnimStateHash { get; set; }
        [Networked] private int NetAnimCounter { get; set; }

        public bool IsAlive => Object == null || !Object.IsValid ? true : CurrentHealth > 0f;
        public static PirateNetworkPlayer Local { get; private set; }

        private GUIStyle nameStyle;
        private Material cachedAuraMat, cachedSparkMat, cachedSmokeMat;
        private Animator anim;
        private int lastLocalStateHash;
        private float lastLocalNormTime;
        private int lastRemoteStateHash;
        private int lastRemoteCounter;
        private bool hasSpeedParam, hasGroundedParam;

        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private static readonly int GroundedParam = Animator.StringToHash("Grounded");
        private static readonly int LocomotionHash = Animator.StringToHash("Base Layer.Locomotion");
        private static readonly int IdleHash = Animator.StringToHash("Base Layer.Idle");
        private static readonly int JumpHash = Animator.StringToHash("Base Layer.Jump");
        private static readonly int SwimHash = Animator.StringToHash("Base Layer.Swim");

        public void SetElement(PirateElement elem) => element = elem;

        public override void Spawned()
        {
            CacheVfxMaterials();
            anim = GetComponentInChildren<Animator>(true);
            if (anim)
            {
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (var p in anim.parameters)
                {
                    if (p.nameHash == SpeedParam) hasSpeedParam = true;
                    else if (p.nameHash == GroundedParam) hasGroundedParam = true;
                }
            }

            if (Object.HasStateAuthority)
            {
                Local = this;
                MaxHealth = 250f;
                CurrentHealth = 250f;
                PlayerName = !string.IsNullOrWhiteSpace(PirateSessionManager.LocalPlayerName)
                    ? PirateSessionManager.LocalPlayerName
                    : MultiplayerArenaLobby.LocalPlayerName;
                NetPosition = transform.position;
                NetYaw = transform.eulerAngles.y;

                // Ensure core player movement & input are active (same setup as SCN_Archipelago_Prototype)
                var cc = GetComponent<CharacterController>();
                if (cc) cc.enabled = true;
                var reader = GetComponent<PlayerInputReader>();
                if (reader) reader.enabled = true;
                var loco = GetComponent<PlayerLocomotion>();
                if (loco) loco.enabled = true;

                // Bind Main Camera's ThirdPersonOrbitCamera identically to SCN_Archipelago_Prototype
                var cam = Camera.main;
                var orbit = cam ? cam.GetComponent<ThirdPersonOrbitCamera>() : FindAnyObjectByType<ThirdPersonOrbitCamera>();
                if (cam)
                {
                    if (loco) loco.CameraTransform = cam.transform;
                    var frost = GetComponent<FrostboundAbilities>();
                    if (frost) { frost.showTestHud = false; frost.aimCamera = cam; }
                }
                if (orbit)
                {
                    Transform pivot = transform.Find("CameraTarget") ?? transform.Find("CameraTarget_Exploracion") ?? transform.Find("CameraPivot");
                    if (!pivot)
                    {
                        var pivGo = new GameObject("CameraTarget");
                        pivGo.transform.SetParent(transform, false);
                        pivGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
                        pivot = pivGo.transform;
                    }
                    orbit.SetOrbitParameters(5.5f, 14f);
                    orbit.Configure(pivot, reader, transform);
                    orbit.enabled = true;
                }
            }
            else
            {
                // Disable ALL local input, locomotion, CharacterController, HUD & combat scripts on remote proxies
                // so remote players NEVER hijack our keyboard, mouse, camera, or fight smooth network interpolation!
                var cc = GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                DisableIfPresent<PlayerInputReader>();
                DisableIfPresent<PlayerLocomotion>();
                DisableIfPresent<ElementalBasicAttack>();
                DisableIfPresent<FireBasicAttack>();
                DisableIfPresent<FireAbility>();
                DisableIfPresent<WindAbilities>();
                DisableIfPresent<LightningAbilities>();
                DisableIfPresent<FrostboundAbilities>();

                if (NetPosition.sqrMagnitude > 0.001f)
                {
                    transform.position = NetPosition;
                    transform.rotation = Quaternion.Euler(0f, NetYaw, 0f);
                }

                // Attach visual elemental aura so remote pirates radiate their element!
                ElementalVfxFactory.AttachCharacterElementalAura(transform, element, cachedAuraMat, cachedSparkMat, cachedSmokeMat);
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (Object == null || !Object.IsValid) return;
            if (Object.HasStateAuthority)
            {
                NetPosition = transform.position;
                NetYaw = transform.eulerAngles.y;

                if (anim)
                {
                    if (hasSpeedParam) NetSpeed = anim.GetFloat(SpeedParam);
                    if (hasGroundedParam) NetGrounded = anim.GetBool(GroundedParam);

                    var st = anim.IsInTransition(0) ? anim.GetNextAnimatorStateInfo(0) : anim.GetCurrentAnimatorStateInfo(0);
                    int h = st.fullPathHash;
                    float nt = st.normalizedTime;
                    bool isRestart = (h == lastLocalStateHash && nt < lastLocalNormTime - 0.15f && nt < 0.25f);

                    if (h != lastLocalStateHash || isRestart)
                    {
                        lastLocalStateHash = h;
                        NetAnimStateHash = h;
                        NetAnimCounter++;

                        // Broadcast elemental attack/ability VFX automatically when entering any non-locomotion combat state!
                        bool isLocomotion = h == LocomotionHash || h == IdleHash || h == JumpHash || h == SwimHash || st.IsName("Locomotion") || st.IsName("Idle") || st.IsName("Walk") || st.IsName("Run") || st.IsName("Jump") || st.IsName("Fall") || st.IsName("Swim");
                        if (!isLocomotion)
                        {
                            Vector3 fxPos = transform.position + Vector3.up * 1.15f + transform.forward * 0.7f;
                            RPC_PlaySlashVfx(fxPos, transform.forward, transform.right, (int)element, NetAnimCounter % 3);
                        }
                    }
                    lastLocalNormTime = nt;
                }
            }
        }

        private void Update()
        {
            if (Object == null || !Object.IsValid || Object.HasStateAuthority) return;

            // Smoothly interpolate remote proxies without fighting local CharacterController!
            Vector3 targetPos = NetPosition;
            if ((transform.position - targetPos).sqrMagnitude > 100f)
                transform.position = targetPos;
            else
                transform.position = Vector3.Lerp(transform.position, targetPos, Mathf.Clamp01(Time.deltaTime * 16f));

            Quaternion targetRot = Quaternion.Euler(0f, NetYaw, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Mathf.Clamp01(Time.deltaTime * 16f));

            // Sync remote Animator parameters & exact attack/ability states!
            if (anim)
            {
                if (hasSpeedParam) anim.SetFloat(SpeedParam, NetSpeed, 0.08f, Time.deltaTime);
                if (hasGroundedParam) anim.SetBool(GroundedParam, NetGrounded);

                if (NetAnimStateHash != 0 && (NetAnimStateHash != lastRemoteStateHash || NetAnimCounter != lastRemoteCounter))
                {
                    lastRemoteStateHash = NetAnimStateHash;
                    lastRemoteCounter = NetAnimCounter;
                    if (anim.HasState(0, NetAnimStateHash))
                        anim.CrossFadeInFixedTime(NetAnimStateHash, 0.08f, 0, 0f);
                }
            }
        }

        private void DisableIfPresent<T>() where T : UnityEngine.Behaviour
        {
            var comp = GetComponent<T>();
            if (comp) comp.enabled = false;
        }

        private void CacheVfxMaterials()
        {
            var eb = GetComponent<ElementalBasicAttack>();
            if (eb)
            {
                var t = typeof(ElementalBasicAttack);
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                cachedAuraMat  = t.GetField("auraParticleMaterial", flags)?.GetValue(eb) as Material;
                cachedSparkMat = t.GetField("sparkMaterial", flags)?.GetValue(eb) as Material;
                cachedSmokeMat = t.GetField("smokeMaterial", flags)?.GetValue(eb) as Material;
            }
        }

        // =====================================================================
        // PvP / CO-OP DAMAGE SYNC (IDamageable -> RPC to StateAuthority)
        // =====================================================================
        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitDirection, GameObject attacker, bool isHeavy = false)
        {
            if (Object == null || !Object.IsValid) return;
            if (Object.HasStateAuthority) return; // don't self-hit

            // Show immediate local hit feedback + send authoritative damage RPC to the target's owner
            ElementalVfxFactory.SpawnMeleeHitImpact(hitPoint, hitDirection, element, cachedAuraMat, cachedSparkMat, isHeavy);
            RPC_ReceiveDamage(amount, hitPoint, isHeavy);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReceiveDamage(float amount, Vector3 hitPoint, bool isHeavy)
        {
            if (CurrentHealth <= 0f) return;
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            CombatFeedback.SpawnPopup(hitPoint + Vector3.up * 0.5f, $"-{amount:0}", isHeavy ? new Color(1f, 0.35f, 0.2f) : Color.white, isHeavy, isHeavy ? 1.15f : 0.95f);

            if (CurrentHealth <= 0f)
            {
                CombatFeedback.SpawnPopup(transform.position + Vector3.up * 2.4f, "¡DERROTADO!", new Color(1f, 0.25f, 0.2f), true, 1.3f);
                Invoke(nameof(RespawnSelf), 3.0f);
            }
        }

        private void RespawnSelf()
        {
            if (Object == null || !Object.IsValid || !Object.HasStateAuthority) return;
            CurrentHealth = MaxHealth;
            var cc = GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            transform.position = new Vector3(Random.Range(-14f, 14f), 1.5f, Random.Range(-14f, 14f));
            if (cc) cc.enabled = true;
            CombatFeedback.SpawnPopup(transform.position + Vector3.up * 2.4f, "¡RESPAWN!", new Color(0.4f, 1f, 0.65f), true, 1.15f);
        }

        // =====================================================================
        // REAL-TIME VFX SYNC ACROSS ALL PLAYERS (Lightweight RPCs!)
        // =====================================================================
        public static void BroadcastLocalImpact(Vector3 point, PirateElement elem, bool isHeavy)
        {
            if (Local != null && Local.Object != null && Local.Object.IsValid && Local.Object.HasStateAuthority)
                Local.RPC_PlayImpactVfx(point, (int)elem, isHeavy);
        }

        public static void BroadcastLocalAbilityCast(Vector3 point, PirateElement elem, float scale)
        {
            if (Local != null && Local.Object != null && Local.Object.IsValid && Local.Object.HasStateAuthority)
                Local.RPC_PlayAbilityCastVfx(point, (int)elem, scale);
        }

        public static void BroadcastLocalSlash(Vector3 center, Vector3 fwd, Vector3 right, PirateElement elem, int comboStep)
        {
            if (Local != null && Local.Object != null && Local.Object.IsValid && Local.Object.HasStateAuthority)
                Local.RPC_PlaySlashVfx(center, fwd, right, (int)elem, comboStep);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.Proxies)]
        private void RPC_PlayImpactVfx(Vector3 point, int elemInt, bool isHeavy)
        {
            ElementalVfxFactory.SuppressNetworkBroadcast = true;
            ElementalVfxFactory.SpawnImpactExplosion(point, (PirateElement)elemInt, cachedAuraMat, cachedSparkMat, cachedSmokeMat, isHeavy);
            ElementalVfxFactory.SuppressNetworkBroadcast = false;
            PirateLegends.Audio.ElementalAudioHub.PlayImpact(point, (PirateElement)elemInt, isHeavy);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.Proxies)]
        private void RPC_PlayAbilityCastVfx(Vector3 point, int elemInt, float scale)
        {
            ElementalVfxFactory.SuppressNetworkBroadcast = true;
            ElementalVfxFactory.SpawnAbilityCastBurst(point, (PirateElement)elemInt, scale);
            ElementalVfxFactory.SuppressNetworkBroadcast = false;
            PirateLegends.Audio.ElementalAudioHub.PlayAbility(point, (PirateElement)elemInt, scale >= 1.5f ? 3 : 1, 0.85f);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.Proxies)]
        private void RPC_PlaySlashVfx(Vector3 center, Vector3 fwd, Vector3 right, int elemInt, int step)
        {
            ElementalVfxFactory.SuppressNetworkBroadcast = true;
            ElementalVfxFactory.SpawnSlashPowerAccent(center, fwd, right, (PirateElement)elemInt, step, cachedAuraMat, cachedSparkMat, cachedSmokeMat);
            ElementalVfxFactory.SuppressNetworkBroadcast = false;
            PirateLegends.Audio.ElementalAudioHub.PlaySlash(center, (PirateElement)elemInt, step);
        }

        // =====================================================================
        // FLOATING NAMEPLATE & HP BAR ABOVE REMOTE PLAYERS
        // =====================================================================
        private void OnGUI()
        {
            if (Object == null || !Object.IsValid || Object.HasStateAuthority) return;
            var cam = Camera.main;
            if (!cam) return;

            Vector3 worldTop = transform.position + Vector3.up * 2.35f;
            Vector3 screenPos = cam.WorldToScreenPoint(worldTop);
            if (screenPos.z <= 0.1f || screenPos.z > 65f) return;

            float sx = screenPos.x;
            float sy = Screen.height - screenPos.y;

            if (nameStyle == null)
            {
                nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                nameStyle.normal.textColor = Color.white;
            }

            string label = string.IsNullOrEmpty(PlayerName.Value) ? "Pirata" : PlayerName.Value;
            GUI.color = new Color(0f, 0f, 0f, 0.72f);
            GUI.Label(new Rect(sx - 69f, sy - 25f, 140f, 20f), label, nameStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(sx - 70f, sy - 26f, 140f, 20f), label, nameStyle);

            float barW = 86f, barH = 7f;
            float hpPct = MaxHealth > 0f ? Mathf.Clamp01(CurrentHealth / MaxHealth) : 1f;
            GUI.color = new Color(0.08f, 0.08f, 0.10f, 0.85f);
            GUI.DrawTexture(new Rect(sx - barW * 0.5f - 1f, sy - 5f, barW + 2f, barH + 2f), Texture2D.whiteTexture);
            GUI.color = new Color(0.22f, 0.92f, 0.42f, 0.96f);
            GUI.DrawTexture(new Rect(sx - barW * 0.5f, sy - 4f, barW * hpPct, barH), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
