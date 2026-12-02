using UnityEngine;

namespace PirateLegends.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PiratePanelEntrance : MonoBehaviour
    {
        private const float Duration = .28f;
        private RectTransform panel;
        private CanvasGroup group;
        private Vector2 rest;
        private float elapsed;

        private void Awake()
        {
            panel = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            rest = panel.anchoredPosition;
        }

        private void OnEnable()
        {
            if (PlayerPrefs.GetInt("Pirates.Menu.Motion", 0) != 0)
            {
                Finish();
                return;
            }

            elapsed = 0f;
            group.alpha = 0f;
            group.interactable = false;
            panel.anchoredPosition = rest + Vector2.right * 24f;
            panel.localScale = Vector3.one * 0.965f;
        }

        private void Update()
        {
            if (elapsed >= Duration)
                return;

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Duration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            group.alpha = ease;
            panel.anchoredPosition = Vector2.LerpUnclamped(rest + Vector2.right * 24f, rest, ease);
            panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.965f, 1f, ease);
            if (elapsed >= Duration)
                Finish();
        }

        private void OnDisable() => Finish();

        private void Finish()
        {
            if (!group)
                return;

            elapsed = Duration;
            group.alpha = 1f;
            group.interactable = true;
            panel.anchoredPosition = rest;
            panel.localScale = Vector3.one;
        }
    }
}
