using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace PirateLegends.Cinematics
{
    /// <summary>
    /// AAA 6-Act Opening Cinematic Director (~58 seconds) for Pirate Legends 3D.
    /// Combines 2.5D crossfading nautical charts, storm lightning, 4-element awakening,
    /// AND a LIVE 3D HERO CAMERA SWEEP across all 4 playable elemental pirates in HDR URP
    /// with 3D drifting embers, volumetric rim lights, 6 ElevenLabs Spanish VO lines,
    /// Freesound/ElevenLabs SFX, and seamless transition to the Main Menu!
    /// </summary>
    public sealed class PirateOpeningCinematic : MonoBehaviour
    {
        [Header("Target Scene After Cinematic")]
        [SerializeField] private string mainMenuSceneName = "SCN_InterfaceTest";

        [Header("Optional MP4 Video Override")]
        [SerializeField] private VideoClip overrideVideo;

        [Header("Live 3D Hero Stage Camera & Particles")]
        [SerializeField] private Camera cinemaCamera;
        [SerializeField] private Transform heroStageRoot;
        [SerializeField] private ParticleSystem emberParticles;

        [Header("2.5D Crossfade Stage Visuals")]
        [SerializeField] private CanvasGroup backdropStageGroup;
        [SerializeField] private RectTransform stageShakeRoot;
        [SerializeField] private Image backdropA;
        [SerializeField] private Image backdropB;
        [SerializeField] private Image colorGradeOverlay;
        [SerializeField] private Image flashOverlay;
        [SerializeField] private CanvasGroup fadeBlackGroup;

        [Header("Centerpiece Emblem, Chapter Banner & Title Card")]
        [SerializeField] private CanvasGroup crestGroup;
        [SerializeField] private RectTransform crestRect;
        [SerializeField] private Image crestImage;
        [SerializeField] private Text crestCaptionText;
        [SerializeField] private CanvasGroup titleCardGroup;
        [SerializeField] private RectTransform titleCardRect;
        [SerializeField] private Text titleMainText;
        [SerializeField] private Text titleSubText;

        [Header("Subtitles, Progress Hairline & Skip")]
        [SerializeField] private CanvasGroup subtitleGroup;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Image progressHairline;
        [SerializeField] private Button skipButton;

        [Header("Cinematic Art & Audio")]
        [SerializeField] private Sprite tropicalLagoonSprite;
        [SerializeField] private Sprite archipelagoMapSprite;
        [SerializeField] private Sprite stormSeaSprite;
        [SerializeField] private Sprite lanternHarborSprite;
        [SerializeField] private Sprite[] elementalBgs = new Sprite[4];
        [SerializeField] private Sprite[] elementalCrests = new Sprite[4];
        [SerializeField] private AudioClip themeMusic;

        private AudioSource voSource, sfxSource, ambienceSource, stormSource, musicSource;
        private readonly AudioClip[] voClips = new AudioClip[6]; // VO_Intro_01..06
        private AudioClip thunderClose, thunderDistant, oceanLoop, stormLoop, sailBell;
        private readonly AudioClip[] elemBursts = new AudioClip[4];

        private bool skipping;
        private bool usingA = true;
        private RectTransform activeRect;
        private float kbScale0 = 1.02f, kbScale1 = 1.14f, kbTimer, kbDuration = 8f;
        private Vector2 kbPan0, kbPan1;

        private float shakeAmp, shakeTimer, shakeDur;
        private float totalElapsed;
        private const float EstimatedTotalSeconds = 56f;

        // Live 3D Camera choreography state
        private bool driving3DCamera;
        private Vector3 camStartPos, camEndPos, camLookStart, camLookEnd;
        private float camTimer, camDuration = 10f;

        private static readonly (string label, Color glow)[] ElementInfo =
        {
            ("DOMINIO DEL FUEGO",       new Color(1.00f, 0.48f, 0.14f)),
            ("DOMINIO DEL HIELO",       new Color(0.32f, 0.86f, 1.00f)),
            ("DOMINIO DEL VIENTO",      new Color(0.24f, 0.94f, 0.56f)),
            ("DOMINIO DE LA TORMENTA",  new Color(0.46f, 0.66f, 1.00f)),
        };

        public void ConfigureReferences(
            Camera cam3D, Transform stage3D, ParticleSystem embers,
            CanvasGroup bgStageGrp, RectTransform shakeRt, Image bgA, Image bgB, Image grade, Image flash, CanvasGroup fadeBlk,
            CanvasGroup crestGrp, RectTransform cRt, Image crestImg, Text crestCap,
            CanvasGroup titleGrp, RectTransform tRt, Text titleMain, Text titleSub,
            CanvasGroup subGrp, Text subTxt, Image progLine, Button skipBtn,
            Sprite lagoonSpr, Sprite mapSpr, Sprite stormSpr, Sprite harborSpr,
            Sprite[] elemBgArr, Sprite[] elemCrestArr, AudioClip music)
        {
            cinemaCamera = cam3D; heroStageRoot = stage3D; emberParticles = embers;
            backdropStageGroup = bgStageGrp; stageShakeRoot = shakeRt;
            backdropA = bgA; backdropB = bgB; colorGradeOverlay = grade; flashOverlay = flash; fadeBlackGroup = fadeBlk;
            crestGroup = crestGrp; crestRect = cRt; crestImage = crestImg; crestCaptionText = crestCap;
            titleCardGroup = titleGrp; titleCardRect = tRt; titleMainText = titleMain; titleSubText = titleSub;
            subtitleGroup = subGrp; subtitleText = subTxt; progressHairline = progLine; skipButton = skipBtn;
            tropicalLagoonSprite = lagoonSpr; archipelagoMapSprite = mapSpr; stormSeaSprite = stormSpr; lanternHarborSprite = harborSpr;
            elementalBgs = elemBgArr; elementalCrests = elemCrestArr; themeMusic = music;
        }

        private void Awake()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            voSource       = CreateSource("VO_Source", 1.0f, false);
            var voReverb = voSource.gameObject.AddComponent<AudioReverbFilter>();
            voReverb.reverbPreset = AudioReverbPreset.User;
            voReverb.dryLevel = 0f;
            voReverb.room = -1100f;
            voReverb.roomHF = -800f;
            voReverb.decayTime = 1.25f;
            voReverb.reverbLevel = -1500f;
            sfxSource      = CreateSource("SFX_Source", 0.88f, false);
            ambienceSource = CreateSource("Ocean_Source", 0.28f, true);
            stormSource    = CreateSource("Storm_Source", 0.0f, true);
            musicSource    = CreateSource("Music_Source", 0.0f, true);

            for (int i = 0; i < 6; i++)
                voClips[i] = Resources.Load<AudioClip>($"Audio/Cinematics/VO_Intro_0{i + 1}");

            thunderClose   = Resources.Load<AudioClip>("Audio/World/SFX_Thunder_Close");
            thunderDistant = Resources.Load<AudioClip>("Audio/World/SFX_Thunder_Distant");
            oceanLoop      = Resources.Load<AudioClip>("Audio/World/AMB_Ocean_Calm");
            stormLoop      = Resources.Load<AudioClip>("Audio/World/AMB_Storm_Rain");
            sailBell       = Resources.Load<AudioClip>("Audio/Cinematics/SFX_Cinema_TitleHit");

            elemBursts[0] = Resources.Load<AudioClip>("Audio/Combat/SFX_Fire_Ability3");
            elemBursts[1] = Resources.Load<AudioClip>("Audio/Combat/SFX_Ice_Ability3");
            elemBursts[2] = Resources.Load<AudioClip>("Audio/Combat/SFX_Wind_Ability3");
            elemBursts[3] = Resources.Load<AudioClip>("Audio/Combat/SFX_Lightning_Ability3");

            if (skipButton) skipButton.onClick.AddListener(SkipToMainMenu);
        }

        private AudioSource CreateSource(string n, float vol, bool loop)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.spatialBlend = 0f; s.volume = vol; s.loop = loop;
            return s;
        }

        private void Start()
        {
            Align3DHeroesToAltarFloor();
            if (overrideVideo != null) { StartCoroutine(CoPlayVideoOverride()); return; }
            StartCoroutine(CoPlayAAACinematic());
        }

        private void Align3DHeroesToAltarFloor()
        {
            if (!heroStageRoot) return;
            foreach (Transform child in heroStageRoot)
            {
                if (!child.name.StartsWith("PF_Player_")) continue;
                var anim = child.GetComponentInChildren<Animator>(true);
                if (anim && anim.isHuman)
                {
                    // Evaluate one frame of the idle animation so foot bones are in their true Play Mode pose
                    anim.Update(0.05f);
                    var lf = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                    var rf = anim.GetBoneTransform(HumanBodyBones.RightFoot);
                    var lt = anim.GetBoneTransform(HumanBodyBones.LeftToes);
                    var rt = anim.GetBoneTransform(HumanBodyBones.RightToes);
                    if (lf && rf)
                    {
                        float soleY = (lt && rt)
                            ? Mathf.Min(lt.position.y, rt.position.y) - 0.03f
                            : Mathf.Min(lf.position.y, rf.position.y) - 0.10f;
                        child.position += Vector3.up * (0.03f - soleY);
                    }
                }
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            totalElapsed += dt;

            if (!skipping)
            {
                var keys = Keyboard.current;
                if (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame))
                    SkipToMainMenu();
            }

            if (progressHairline)
                progressHairline.fillAmount = Mathf.Clamp01(totalElapsed / EstimatedTotalSeconds);

            // Smooth Ken Burns zoom & pan on active 2.5D backdrop
            if (activeRect)
            {
                kbTimer += dt;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(kbTimer / Mathf.Max(0.1f, kbDuration)));
                activeRect.localScale = Vector3.one * Mathf.Lerp(kbScale0, kbScale1, t);
                activeRect.anchoredPosition = Vector2.Lerp(kbPan0, kbPan1, t);
            }

            // Impact Camera Shake on both 2.5D stage & 3D hero camera
            Vector2 shakeOffset = Vector2.zero;
            if (shakeTimer > 0f)
            {
                shakeTimer = Mathf.Max(0f, shakeTimer - dt);
                float env = shakeTimer / Mathf.Max(0.01f, shakeDur);
                shakeOffset = new Vector2(Mathf.Sin(Time.time * 62f), Mathf.Cos(Time.time * 79f)) * (shakeAmp * env * env);
            }
            if (stageShakeRoot) stageShakeRoot.anchoredPosition = shakeOffset;

            // Live 3D Hero Dolly & Orbit Camera Sweep!
            if (driving3DCamera && cinemaCamera)
            {
                camTimer += dt;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(camTimer / Mathf.Max(0.1f, camDuration)));
                Vector3 pos = Vector3.Lerp(camStartPos, camEndPos, t);
                Vector3 look = Vector3.Lerp(camLookStart, camLookEnd, t);
                pos += new Vector3(shakeOffset.x, shakeOffset.y, 0f) * 0.008f;
                cinemaCamera.transform.position = pos;
                cinemaCamera.transform.LookAt(look);
            }
        }

        public void SkipToMainMenu()
        {
            if (skipping) return;
            skipping = true;
            StopAllCoroutines();
            StartCoroutine(CoTransitionToMenu());
        }

        private IEnumerator CoPlayAAACinematic()
        {
            if (fadeBlackGroup) fadeBlackGroup.alpha = 1f;
            if (backdropStageGroup) backdropStageGroup.alpha = 1f;
            if (crestGroup) crestGroup.alpha = 0f;
            if (titleCardGroup) titleCardGroup.alpha = 0f;
            if (subtitleGroup) subtitleGroup.alpha = 0f;
            if (flashOverlay) flashOverlay.color = new Color(1f, 1f, 1f, 0f);

            if (oceanLoop && ambienceSource) { ambienceSource.clip = oceanLoop; ambienceSource.Play(); }
            if (stormLoop && stormSource) { stormSource.clip = stormLoop; stormSource.Play(); }

            // =========================================================================
            // ACTO 1 (~9s): PRÓLOGO — EL ARCHIPIÉLAGO LIBRE (Laguna → Carta Náutica)
            // =========================================================================
            CrossfadeBackdrop(tropicalLagoonSprite, 1.02f, 1.12f, new Vector2(-18f, 0f), new Vector2(12f, 8f), 6.5f, new Color(0.04f, 0.08f, 0.14f, 0.22f), 0.1f);
            yield return StartCoroutine(FadeBlack(1f, 0f, 1.4f));
            yield return new WaitForSeconds(0.8f);

            PlaySfx(thunderDistant, 0.42f);
            StartCoroutine(FadeAudio(stormSource, 0f, 0.16f, 4.0f));
            CrossfadeBackdrop(archipelagoMapSprite, 1.04f, 1.22f, new Vector2(0f, -40f), new Vector2(0f, 20f), 9.0f, new Color(0.14f, 0.03f, 0.05f, 0.26f), 1.0f);

            yield return StartCoroutine(PlayActVoice(0,
                "«Cinco islas... antaño libres bajo los vientos del sur.\nHasta que la bandera de la Corona Negra eclipsó el horizonte.»", 7.2f));

            // =========================================================================
            // ACTO 2 (~10s): LA CAÍDA — DARIUS VHAL Y LA CORONA NEGRA
            // =========================================================================
            TriggerShake(14f, 0.55f);
            StartCoroutine(FlashScreen(new Color(0.92f, 0.22f, 0.24f, 0.78f), 0.48f));
            PlaySfx(thunderClose, 0.80f);
            StartCoroutine(FadeAudio(stormSource, 0.16f, 0.34f, 1.5f));
            CrossfadeBackdrop(stormSeaSprite, 1.04f, 1.20f, new Vector2(-34f, -8f), new Vector2(34f, 16f), 9.5f, new Color(0.36f, 0.04f, 0.08f, 0.46f), 0.55f);

            if (crestImage) crestImage.enabled = false;
            if (crestCaptionText)
            {
                crestCaptionText.text = "DARIUS VHAL  ·  LA CORONA NEGRA";
                crestCaptionText.color = new Color(1.00f, 0.34f, 0.30f);
            }
            StartCoroutine(PunchInGroup(crestGroup, crestRect, 0.75f));
            StartCoroutine(DelayedLightningFlash(3.6f, new Color(1f, 0.40f, 0.42f, 0.58f), 0.38f));

            yield return StartCoroutine(PlayActVoice(1,
                "«Darius Vhal sometió cada puerto, cada volcán y cada glaciar con puño de hierro...\ncondenando estos mares al silencio.»", 7.5f));

            yield return StartCoroutine(FadeGroup(crestGroup, 1f, 0f, 0.50f));
            if (crestImage) crestImage.enabled = true;

            // =========================================================================
            // ACTO 3 (~11s): LAS CUATRO ISLAS CAUTIVAS (Recorrido sobre Carta Náutica)
            // =========================================================================
            CrossfadeBackdrop(archipelagoMapSprite, 1.28f, 1.55f, new Vector2(80f, 110f), new Vector2(-50f, -150f), 11.0f, new Color(0.20f, 0.06f, 0.06f, 0.34f), 0.85f);
            PlaySfx(thunderDistant, 0.52f);

            yield return StartCoroutine(PlayActVoice(4, // VO_Intro_05
                "«Desde los muelles de Náufrago hasta el volcán de Forjafuego...\ndesde los relámpagos de Tormentaria hasta el hielo eterno de Escarcha... nadie osaba levantar la vista.»", 9.8f));

            // =========================================================================
            // ACTO 4 (~12s): EL DESPERTAR DE LOS CUATRO ELEMENTOS (Música Heroica!)
            // =========================================================================
            StartCoroutine(FadeAudio(stormSource, 0.34f, 0.12f, 2.5f));
            if (themeMusic && musicSource)
            {
                musicSource.clip = themeMusic;
                musicSource.Play();
                StartCoroutine(FadeAudio(musicSource, 0f, 0.65f, 3.2f));
            }

            float vo3Len = PlayVoiceClip(2, 9.6f); // VO_Intro_03
            SetSubtitle("«Pero una tripulación se negó a arrodillarse.\nArmados con el fuego, el hielo, el viento y la tormenta... zarpan a bordo de La Desobediente.»", true);

            float perElem = Mathf.Max(2.2f, (vo3Len + 0.8f) / 4f);
            for (int e = 0; e < 4; e++)
            {
                var info = ElementInfo[e];
                TriggerShake(11f, 0.32f);
                StartCoroutine(FlashScreen(new Color(info.glow.r, info.glow.g, info.glow.b, 0.56f), 0.34f));
                if (elemBursts[e]) PlaySfx(elemBursts[e], 0.46f);

                Sprite bg = (elementalBgs != null && e < elementalBgs.Length && elementalBgs[e]) ? elementalBgs[e] : lanternHarborSprite;
                CrossfadeBackdrop(bg, 1.04f, 1.16f, new Vector2(e % 2 == 0 ? -24f : 24f, 0f), Vector2.zero, perElem + 0.4f, new Color(info.glow.r * 0.16f, info.glow.g * 0.16f, info.glow.b * 0.16f, 0.20f), 0.25f);

                if (crestImage && elementalCrests != null && e < elementalCrests.Length && elementalCrests[e])
                    crestImage.sprite = elementalCrests[e];
                if (crestCaptionText)
                {
                    crestCaptionText.text = info.label;
                    crestCaptionText.color = Color.Lerp(info.glow, Color.white, 0.35f);
                }
                StartCoroutine(PunchInGroup(crestGroup, crestRect, 0.35f));
                yield return new WaitForSeconds(perElem);
            }

            yield return StartCoroutine(FadeGroup(crestGroup, 1f, 0f, 0.35f));
            SetSubtitle("", false);

            // =========================================================================
            // ACTO 5 (~10s): LIVE 3D HERO REVEAL — LA TRIPULACIÓN EN 3D REAL + HDR BLOOM!
            // =========================================================================
            StartCoroutine(FlashScreen(new Color(1f, 0.92f, 0.72f, 0.62f), 0.50f));
            PlaySfx(thunderDistant, 0.48f);

            // Activate 3D Hero Stage & sweep camera dramatically across all 4 3D Pirates!
            if (heroStageRoot) heroStageRoot.gameObject.SetActive(true);
            if (emberParticles) emberParticles.Play();
            Start3DCameraShot(
                new Vector3(-3.8f, 1.45f, 4.4f), new Vector3(3.6f, 1.85f, 5.1f),
                new Vector3(-0.6f, 1.35f, 0.0f), new Vector3(0.4f, 1.45f, 0.0f),
                10.5f);

            // Dissolve 2D backdrop away so the real 3D Pirates & HDR Rim Lights shine through!
            if (colorGradeOverlay) colorGradeOverlay.color = new Color(0f, 0f, 0f, 0f);
            yield return StartCoroutine(FadeGroup(backdropStageGroup, 1f, 0f, 0.85f));

            yield return StartCoroutine(PlayActVoice(5, // VO_Intro_06
                "«Cuatro piratas. Cuatro fuerzas indomables.\nUn solo destino... romper las cadenas del océano.»", 6.8f));

            yield return new WaitForSeconds(1.2f);

            // =========================================================================
            // ACTO 6 (~8s): CLÍMAX & REVELACIÓN DEL TÍTULO → MENÚ PRINCIPAL
            // =========================================================================
            PlaySfx(sailBell, 0.90f);
            TriggerShake(12f, 0.42f);
            StartCoroutine(FlashScreen(new Color(1f, 0.90f, 0.58f, 0.72f), 0.65f));

            // Dramatic pull-back hero silhouette shot beneath the forged golden title card!
            Start3DCameraShot(
                new Vector3(0f, 1.75f, 5.4f), new Vector3(0f, 2.35f, 7.8f),
                new Vector3(0f, 1.35f, 0f), new Vector3(0f, 1.55f, 0f),
                7.5f);

            if (titleMainText) titleMainText.text = "PIRATE LEGENDS 3D";
            if (titleSubText) titleSubText.text = "LA REBELIÓN DE LA DESOBEDIENTE";
            StartCoroutine(PunchInGroup(titleCardGroup, titleCardRect, 0.85f));

            yield return StartCoroutine(PlayActVoice(3, "«El mar reclama a sus leyendas.»", 3.4f));
            yield return new WaitForSeconds(1.6f);

            yield return StartCoroutine(CoTransitionToMenu());
        }

        private void Start3DCameraShot(Vector3 p0, Vector3 p1, Vector3 l0, Vector3 l1, float dur)
        {
            camStartPos = p0; camEndPos = p1; camLookStart = l0; camLookEnd = l1;
            camTimer = 0f; camDuration = dur; driving3DCamera = true;
            if (cinemaCamera)
            {
                cinemaCamera.transform.position = p0;
                cinemaCamera.transform.LookAt(l0);
            }
        }

        private void TriggerShake(float amplitude, float duration)
        {
            shakeAmp = Mathf.Max(shakeAmp, amplitude);
            shakeDur = Mathf.Max(0.05f, duration);
            shakeTimer = shakeDur;
        }

        private void CrossfadeBackdrop(Sprite spr, float s0, float s1, Vector2 p0, Vector2 p1, float dur, Color grade, float fadeDur)
        {
            if (!spr) return;
            Image next = usingA ? backdropA : backdropB;
            Image prev = usingA ? backdropB : backdropA;
            usingA = !usingA;

            if (next)
            {
                next.sprite = spr;
                next.transform.SetAsLastSibling();
                activeRect = next.rectTransform;
                kbScale0 = s0; kbScale1 = s1; kbPan0 = p0; kbPan1 = p1; kbTimer = 0f; kbDuration = dur;
                activeRect.localScale = Vector3.one * s0;
                activeRect.anchoredPosition = p0;
                StartCoroutine(CoCrossfadeImages(next, prev, fadeDur));
            }
            if (colorGradeOverlay) colorGradeOverlay.color = grade;
        }

        private static IEnumerator CoCrossfadeImages(Image fadeIn, Image fadeOut, float dur)
        {
            if (dur <= 0.05f)
            {
                if (fadeIn) fadeIn.color = Color.white;
                if (fadeOut) fadeOut.color = new Color(1f, 1f, 1f, 0f);
                yield break;
            }
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float a = Mathf.Clamp01(t / dur);
                if (fadeIn) fadeIn.color = new Color(1f, 1f, 1f, a);
                if (fadeOut) fadeOut.color = new Color(1f, 1f, 1f, 1f - a);
                yield return null;
            }
            if (fadeIn) fadeIn.color = Color.white;
            if (fadeOut) fadeOut.color = new Color(1f, 1f, 1f, 0f);
        }

        private IEnumerator CoPlayVideoOverride()
        {
            if (fadeBlackGroup) fadeBlackGroup.alpha = 0f;
            var vp = gameObject.AddComponent<VideoPlayer>();
            vp.playOnAwake = false; vp.renderMode = VideoRenderMode.CameraNearPlane;
            vp.targetCamera = cinemaCamera ? cinemaCamera : Camera.main; vp.clip = overrideVideo;
            vp.Prepare();
            while (!vp.isPrepared) yield return null;
            vp.Play();
            while (vp.isPlaying) yield return null;
            yield return StartCoroutine(CoTransitionToMenu());
        }

        private IEnumerator CoTransitionToMenu()
        {
            StartCoroutine(FadeAudio(musicSource, musicSource ? musicSource.volume : 0f, 0f, 0.70f));
            StartCoroutine(FadeAudio(ambienceSource, ambienceSource ? ambienceSource.volume : 0f, 0f, 0.70f));
            StartCoroutine(FadeAudio(stormSource, stormSource ? stormSource.volume : 0f, 0f, 0.70f));
            if (voSource) voSource.Stop();

            PirateLegends.UI.PirateSceneTransition.TransitionToScene(mainMenuSceneName, "ENTRANDO A LA CUBIERTA...");
            yield return null;
        }

        private IEnumerator PlayActVoice(int index, string subtitle, float fallbackDuration)
        {
            SetSubtitle(subtitle, true);
            float dur = PlayVoiceClip(index, fallbackDuration);
            yield return new WaitForSeconds(dur + 0.65f);
            SetSubtitle("", false);
        }

        private float PlayVoiceClip(int index, float fallback)
        {
            if (voClips != null && index >= 0 && index < voClips.Length && voClips[index] && voSource)
            {
                voSource.Stop();
                voSource.clip = voClips[index];
                voSource.Play();
                return voClips[index].length;
            }
            return fallback;
        }

        private void PlaySfx(AudioClip clip, float vol) { if (sfxSource && clip) sfxSource.PlayOneShot(clip, vol); }

        private void SetSubtitle(string text, bool visible)
        {
            if (subtitleText) subtitleText.text = text;
            StartCoroutine(FadeGroup(subtitleGroup, subtitleGroup ? subtitleGroup.alpha : 0f, visible ? 1f : 0f, 0.28f));
        }

        private IEnumerator DelayedLightningFlash(float delay, Color col, float dur)
        {
            yield return new WaitForSeconds(delay);
            TriggerShake(10f, 0.35f);
            PlaySfx(thunderDistant, 0.65f);
            yield return StartCoroutine(FlashScreen(col, dur));
        }

        private IEnumerator FlashScreen(Color col, float dur)
        {
            if (!flashOverlay) yield break;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                flashOverlay.color = new Color(col.r, col.g, col.b, Mathf.Lerp(col.a, 0f, t / Mathf.Max(0.01f, dur)));
                yield return null;
            }
            flashOverlay.color = new Color(col.r, col.g, col.b, 0f);
        }

        private IEnumerator FadeBlack(float from, float to, float dur) => FadeGroup(fadeBlackGroup, from, to, dur);

        private static IEnumerator PunchInGroup(CanvasGroup grp, RectTransform rt, float dur)
        {
            if (!grp) yield break;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.01f, dur));
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                grp.alpha = ease;
                if (rt) rt.localScale = Vector3.one * Mathf.Lerp(0.86f, 1.0f, ease);
                yield return null;
            }
            grp.alpha = 1f;
            if (rt) rt.localScale = Vector3.one;
        }

        private static IEnumerator FadeGroup(CanvasGroup grp, float from, float to, float dur)
        {
            if (!grp) yield break;
            float t = 0f;
            grp.alpha = from;
            while (t < dur)
            {
                t += Time.deltaTime;
                grp.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / Mathf.Max(0.01f, dur)));
                yield return null;
            }
            grp.alpha = to;
        }

        private static IEnumerator FadeAudio(AudioSource src, float from, float to, float dur)
        {
            if (!src) yield break;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                src.volume = Mathf.Lerp(from, to, Mathf.Clamp01(t / Mathf.Max(0.01f, dur)));
                yield return null;
            }
            src.volume = to;
        }
    }
}
