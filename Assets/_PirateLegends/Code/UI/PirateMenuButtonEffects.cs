using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PirateLegends.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class PirateMenuButtonEffects : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISubmitHandler
    {
        [SerializeField] private bool leadButton;
        [SerializeField] private Image topGlow;
        [SerializeField] private Image bottomGlow;
        [SerializeField] private RectTransform glint;
        private Button button;
        private RectTransform rect;
        private bool hovered, pressed;
        private float submitTime;
        private float focus;

        private static AudioSource sharedUiSource;
        private static AudioClip hoverClip;
        private static AudioClip clickClip;

        private void Awake()
        {
            rect = (RectTransform)transform;
            button = GetComponent<Button>();
            EnsureUiAudio();
        }

        private static void EnsureUiAudio()
        {
            if (sharedUiSource == null)
            {
                var go = new GameObject("PirateMenu_UIAudio");
                DontDestroyOnLoad(go);
                sharedUiSource = go.AddComponent<AudioSource>();
                sharedUiSource.playOnAwake = false;
                sharedUiSource.spatialBlend = 0f;
            }
            if (!hoverClip) hoverClip = Resources.Load<AudioClip>("Audio/UI/SFX_UI_Hover");
            if (!clickClip) clickClip = Resources.Load<AudioClip>("Audio/UI/SFX_UI_Click");
        }

        public static void PlayClick()
        {
            EnsureUiAudio();
            if (sharedUiSource && clickClip)
            {
                sharedUiSource.pitch = Random.Range(0.95f, 1.06f);
                sharedUiSource.PlayOneShot(clickClip, 0.72f);
            }
        }

        private void Update()
        {
            bool selected = EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject;
            bool highlighted = button.IsInteractable() && (hovered || selected);
            float time = Time.unscaledTime;
            focus = Mathf.MoveTowards(focus, highlighted ? 1f : 0f, Time.unscaledDeltaTime * 8.5f);
            float target = pressed || time < submitTime ? .968f : 1f + focus * .034f;
            rect.localScale = Vector3.one * Mathf.Lerp(rect.localScale.x, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 20f));
            float pulse = leadButton ? .24f + .16f * Mathf.Sin(time * 2.4f) : .04f;
            var glow = new Color(1f, .74f, .34f, Mathf.Clamp01(pulse + focus * .72f));
            if (topGlow) topGlow.color = glow;
            if (bottomGlow) bottomGlow.color = glow;
            if (glint)
            {
                glint.gameObject.SetActive(highlighted);
                if (highlighted)
                {
                    float halfWidth = rect.rect.width * .5f;
                    float position = Mathf.Repeat(time * .85f, 1f);
                    glint.anchoredPosition = new Vector2(Mathf.Lerp(-halfWidth + 19f, halfWidth - 19f, position), 0f);
                }
            }
        }

        private void OnDisable()
        {
            hovered = pressed = false;
            focus = submitTime = 0f;
            if (rect)
                rect.localScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData _)
        {
            if (!hovered && button && button.IsInteractable())
            {
                EnsureUiAudio();
                if (sharedUiSource && hoverClip)
                {
                    sharedUiSource.pitch = Random.Range(0.96f, 1.06f);
                    sharedUiSource.PlayOneShot(hoverClip, 0.42f);
                }
            }
            hovered = true;
        }

        public void OnPointerExit(PointerEventData _) { hovered = false; pressed = false; }

        public void OnPointerDown(PointerEventData data)
        {
            if (button && button.IsInteractable() && data.button == PointerEventData.InputButton.Left)
            {
                pressed = true;
                PlayClick();
            }
        }

        public void OnPointerUp(PointerEventData _) => pressed = false;

        public void OnSubmit(BaseEventData _)
        {
            submitTime = Time.unscaledTime + .14f;
            PlayClick();
        }
    }
}
