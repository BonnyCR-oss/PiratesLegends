using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PirateLegends.UI
{
    /// <summary>
    /// AAA Nautical Loading Screen for Pirate Legends 3D.
    /// Plays before starting a new match, continuing a match, or transitioning between scenes.
    /// Features Ken Burns background zoom, spinning compass medallion, forged progress bar,
    /// rotating GDD lore/gameplay tips, and ship-bell/sail audio!
    /// </summary>
    public sealed class PirateLoadingScreen : MonoBehaviour
    {
        [Header("Visual Elements")]
        [SerializeField] private CanvasGroup rootGroup;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private RectTransform backgroundRect;
        [SerializeField] private RectTransform compassSpinner;
        [SerializeField] private Image progressFillImage;
        [SerializeField] private Text titleText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private Text percentText;
        [SerializeField] private Text tipText;

        [Header("Rotating Backgrounds (Fire, Ice, Wind, Lightning)")]
        [SerializeField] private Sprite[] backdropSprites;

        private AudioSource sfxSource;
        private AudioClip sailLoadClip;
        private bool isBusy;

        private static readonly string[] PirateTips =
        {
            "CONSEJO · Libera la Isla del Náufrago para abrir la Armería y desbloquear el resto del archipiélago.",
            "CONSEJO · Mantén pulsada la tecla [3] para cargar tu poder elemental máximo antes de soltarlo.",
            "CONSEJO · Pulsa [K] fuera de combate para abrir el Árbol de Chispas y mejorar tus 3 habilidades.",
            "CONSEJO · Pulsa [Q] para alternar entre Espada y Pistola; mantén Clic Derecho para bloquear o apuntar.",
            "CONSEJO · El Capitán Jefe de cada isla solo aparece cuando todos los piratas enemigos han sido derrotados.",
            "CONSEJO · En La Desobediente, un pirata maneja el timón mientras la tripulación opera velas y cañones.",
            "CONSEJO · La Isla de la Corona Negra de Darius Vhal solo se abre tras liberar las cuatro islas anteriores."
        };

        public bool IsLoading => isBusy;

        public void ConfigureReferences(
            CanvasGroup grp, Image bgImg, RectTransform bgRt, RectTransform spinner,
            Image fill, Text title, Text sub, Text pct, Text tip, Sprite[] backdrops)
        {
            rootGroup = grp;
            backgroundImage = bgImg;
            backgroundRect = bgRt;
            compassSpinner = spinner;
            progressFillImage = fill;
            titleText = title;
            subtitleText = sub;
            percentText = pct;
            tipText = tip;
            backdropSprites = backdrops;
        }

        private void Awake()
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
            sailLoadClip = Resources.Load<AudioClip>("Audio/UI/SFX_UI_SailLoad");

            if (rootGroup)
            {
                rootGroup.alpha = 0f;
                rootGroup.interactable = false;
                rootGroup.blocksRaycasts = false;
            }
            gameObject.SetActive(false);
        }

        public void ShowLoadingThenCallback(string title, string subtitle, float durationSeconds, Action onLoaded)
        {
            if (isBusy) return;
            gameObject.SetActive(true);
            StartCoroutine(CoTimedLoading(title, subtitle, Mathf.Max(1.4f, durationSeconds), onLoaded));
        }

        public void LoadSceneAsyncWithScreen(string sceneName, string title, string subtitle)
        {
            if (isBusy) return;
            gameObject.SetActive(true);
            StartCoroutine(CoAsyncSceneLoading(sceneName, title, subtitle));
        }

        private void PrepareVisuals(string title, string subtitle)
        {
            if (titleText) titleText.text = string.IsNullOrEmpty(title) ? "ZARPANDO..." : title.ToUpperInvariant();
            if (subtitleText) subtitleText.text = subtitle ?? string.Empty;
            if (tipText) tipText.text = PirateTips[UnityEngine.Random.Range(0, PirateTips.Length)];
            if (progressFillImage) progressFillImage.fillAmount = 0f;
            if (percentText) percentText.text = "0%";
            if (backgroundImage && backdropSprites != null && backdropSprites.Length > 0)
            {
                var spr = backdropSprites[UnityEngine.Random.Range(0, backdropSprites.Length)];
                if (spr) backgroundImage.sprite = spr;
            }
            if (backgroundRect) backgroundRect.localScale = Vector3.one * 1.02f;

            if (sfxSource && sailLoadClip)
                sfxSource.PlayOneShot(sailLoadClip, 0.72f);
        }

        private void AnimateFrame(float progress, float elapsed)
        {
            float p = Mathf.Clamp01(progress);
            if (progressFillImage) progressFillImage.fillAmount = p;
            if (percentText) percentText.text = $"{Mathf.RoundToInt(p * 100f)}%";
            if (compassSpinner) compassSpinner.Rotate(0f, 0f, -72f * Time.unscaledDeltaTime);
            if (backgroundRect) backgroundRect.localScale = Vector3.one * (1.02f + elapsed * 0.022f);
        }

        private IEnumerator CoTimedLoading(string title, string subtitle, float duration, Action onLoaded)
        {
            isBusy = true;
            PrepareVisuals(title, subtitle);

            if (rootGroup) { rootGroup.blocksRaycasts = true; rootGroup.interactable = true; }

            // Fade in smoothly
            float fade = 0f;
            while (fade < 1f)
            {
                fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime * 3.8f);
                if (rootGroup) rootGroup.alpha = fade;
                AnimateFrame(0.06f * fade, fade * 0.25f);
                yield return null;
            }

            // Smooth non-linear loading curve (feels authentic & crisp)
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float raw = Mathf.Clamp01(elapsed / duration);
                float eased = raw < 0.7f ? Mathf.SmoothStep(0f, 0.78f, raw / 0.7f) : Mathf.SmoothStep(0.78f, 1f, (raw - 0.7f) / 0.3f);
                AnimateFrame(eased, elapsed);
                yield return null;
            }
            AnimateFrame(1f, duration);
            yield return new WaitForSecondsRealtime(0.18f);

            // Trigger target state/HUD underneath before fading out
            onLoaded?.Invoke();

            // Fade out cleanly
            while (fade > 0f)
            {
                fade = Mathf.MoveTowards(fade, 0f, Time.unscaledDeltaTime * 3.4f);
                if (rootGroup) rootGroup.alpha = fade;
                if (compassSpinner) compassSpinner.Rotate(0f, 0f, -72f * Time.unscaledDeltaTime);
                yield return null;
            }

            if (rootGroup) { rootGroup.blocksRaycasts = false; rootGroup.interactable = false; }
            isBusy = false;
            gameObject.SetActive(false);
        }

        private IEnumerator CoAsyncSceneLoading(string sceneName, string title, string subtitle)
        {
            isBusy = true;
            PrepareVisuals(title, subtitle);
            if (rootGroup) { rootGroup.blocksRaycasts = true; rootGroup.interactable = true; }

            float fade = 0f;
            while (fade < 1f)
            {
                fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime * 3.8f);
                if (rootGroup) rootGroup.alpha = fade;
                AnimateFrame(0.05f * fade, fade * 0.2f);
                yield return null;
            }

            var op = SceneManager.LoadSceneAsync(sceneName);
            op.allowSceneActivation = false;
            float elapsed = 0f;
            while (op.progress < 0.9f || elapsed < 1.6f)
            {
                elapsed += Time.unscaledDeltaTime;
                float pct = Mathf.Min(op.progress / 0.9f, Mathf.Clamp01(elapsed / 1.6f));
                AnimateFrame(pct * 0.95f, elapsed);
                yield return null;
            }
            AnimateFrame(1f, elapsed);
            yield return new WaitForSecondsRealtime(0.15f);
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;

            while (fade > 0f)
            {
                fade = Mathf.MoveTowards(fade, 0f, Time.unscaledDeltaTime * 3.2f);
                if (rootGroup) rootGroup.alpha = fade;
                yield return null;
            }

            if (rootGroup) { rootGroup.blocksRaycasts = false; rootGroup.interactable = false; }
            isBusy = false;
            gameObject.SetActive(false);
        }
    }
}
