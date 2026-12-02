using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PirateLegends.UI
{
    /// <summary>
    /// Seamless DontDestroyOnLoad cross-scene cinematic transition curtain.
    /// Fades smoothly to obsidian black with a rotating golden compass crest, loads the target scene
    /// asynchronously with zero pop, waits for the new scene's first frame, and reveals it smoothly!
    /// </summary>
    public sealed class PirateSceneTransition : MonoBehaviour
    {
        private static PirateSceneTransition instance;

        private CanvasGroup curtainGroup;
        private RectTransform compassSpinner;
        private Text statusLabel;
        private bool isTransitioning;

        public static void TransitionToScene(string sceneName, string subtitle = "PIRATE LEGENDS 3D")
        {
            if (instance == null)
            {
                var go = new GameObject("PirateSceneTransition_Overlay");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<PirateSceneTransition>();
                instance.BuildOverlay(go);
            }
            if (!instance.isTransitioning)
                instance.StartCoroutine(instance.CoTransition(sceneName, subtitle));
        }

        private void BuildOverlay(GameObject root)
        {
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999; // Always above every scene UI & cinematic!

            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            curtainGroup = root.AddComponent<CanvasGroup>();
            curtainGroup.alpha = 0f;
            curtainGroup.blocksRaycasts = false;

            // Fullscreen obsidian-black veil
            var bgGo = new GameObject("Velo_Transicion", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(root.transform, false);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            bgGo.GetComponent<Image>().color = new Color(0.015f, 0.018f, 0.028f, 1f);

            // Subtle golden spinning compass crest in bottom-right corner
            var spinGo = new GameObject("Emblema_Transicion", typeof(RectTransform), typeof(Image));
            spinGo.transform.SetParent(root.transform, false);
            compassSpinner = spinGo.GetComponent<RectTransform>();
            compassSpinner.anchorMin = new Vector2(1f, 0f);
            compassSpinner.anchorMax = new Vector2(1f, 0f);
            compassSpinner.pivot = new Vector2(0.5f, 0.5f);
            compassSpinner.anchoredPosition = new Vector2(-78f, 72f);
            compassSpinner.sizeDelta = new Vector2(68f, 68f);
            var spinImg = spinGo.GetComponent<Image>();
            spinImg.color = new Color(0.98f, 0.84f, 0.45f, 0.92f);
            var crest = Resources.Load<Sprite>("UI/ICO_Transition_Crest");
            if (crest) spinImg.sprite = crest;

            // Subtle caption next to spinner
            var txtGo = new GameObject("Txt_Transicion", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(root.transform, false);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(1f, 0f);
            txtRt.anchorMax = new Vector2(1f, 0f);
            txtRt.pivot = new Vector2(1f, 0.5f);
            txtRt.anchoredPosition = new Vector2(-128f, 72f);
            txtRt.sizeDelta = new Vector2(360f, 34f);
            statusLabel = txtGo.GetComponent<Text>();
            statusLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            statusLabel.fontSize = 15;
            statusLabel.fontStyle = FontStyle.Bold;
            statusLabel.alignment = TextAnchor.MiddleRight;
            statusLabel.color = new Color(0.95f, 0.86f, 0.64f, 0.88f);
            statusLabel.text = "PIRATE LEGENDS 3D";
        }

        private IEnumerator CoTransition(string sceneName, string subtitle)
        {
            isTransitioning = true;
            if (statusLabel) statusLabel.text = string.IsNullOrEmpty(subtitle) ? "PIRATE LEGENDS 3D" : subtitle;
            curtainGroup.blocksRaycasts = true;

            // 1. Smooth fade IN to obsidian black (0.65s)
            float t = 0f;
            while (t < 0.65f)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 0.65f);
                curtainGroup.alpha = u * u * (3f - 2f * u);
                if (compassSpinner) compassSpinner.Rotate(0f, 0f, -90f * Time.unscaledDeltaTime);
                yield return null;
            }
            curtainGroup.alpha = 1f;

            // 2. Load target scene asynchronously behind the black curtain
            if (Application.CanStreamedLevelBeLoaded(sceneName))
            {
                var op = SceneManager.LoadSceneAsync(sceneName);
                while (op != null && !op.isDone)
                {
                    if (compassSpinner) compassSpinner.Rotate(0f, 0f, -110f * Time.unscaledDeltaTime);
                    yield return null;
                }
            }
            else
            {
                Debug.LogWarning($"[PirateSceneTransition] Scene '{sceneName}' not found in Build Settings!");
            }

            // 3. Brief settle so new scene's 3D stage & menu initialize cleanly
            float settle = 0f;
            while (settle < 0.28f)
            {
                settle += Time.unscaledDeltaTime;
                if (compassSpinner) compassSpinner.Rotate(0f, 0f, -90f * Time.unscaledDeltaTime);
                yield return null;
            }

            // 4. Cinematic slow reveal OUT of black onto the Main Menu (1.15s!)
            t = 0f;
            while (t < 1.15f)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 1.15f);
                curtainGroup.alpha = 1f - (u * u * (3f - 2f * u));
                if (compassSpinner) compassSpinner.Rotate(0f, 0f, -65f * Time.unscaledDeltaTime);
                yield return null;
            }

            curtainGroup.alpha = 0f;
            curtainGroup.blocksRaycasts = false;
            isTransitioning = false;
        }
    }
}
