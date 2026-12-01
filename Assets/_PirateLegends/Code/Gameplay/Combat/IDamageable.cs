using System.Collections.Generic;
using UnityEngine;

namespace PirateLegends.Combat
{
    public interface IDamageable
    {
        bool IsAlive { get; }
        float CurrentHealth { get; }
        float MaxHealth { get; }
        void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitDir, GameObject attacker = null, bool isHeavy = false);
    }

    /// <summary>
    /// Lightweight floating damage number & combat text manager (zero external asset dependencies).
    /// </summary>
    public sealed class CombatFeedback : MonoBehaviour
    {
        private static CombatFeedback instance;

        private sealed class Popup
        {
            public Vector3 worldPos;
            public string text;
            public Color color;
            public float age;
            public float duration;
            public bool large;
        }

        private readonly List<Popup> popups = new List<Popup>();
        private GUIStyle normalStyle, largeStyle;

        public static void SpawnPopup(Vector3 worldPos, string text, Color color, bool large = false, float duration = 0.85f)
        {
            EnsureInstance();
            instance.popups.Add(new Popup
            {
                worldPos = worldPos + new Vector3(Random.Range(-0.28f, 0.28f), Random.Range(0.05f, 0.28f), Random.Range(-0.28f, 0.28f)),
                text = text,
                color = color,
                age = 0f,
                duration = duration,
                large = large
            });
        }

        public static void SpawnDamage(Vector3 worldPos, float damage, bool isPlayerTarget, bool isHeavy = false, bool isBlocked = false)
        {
            int dmgInt = Mathf.Max(1, Mathf.RoundToInt(damage));
            string label = isBlocked ? $"BLOQUEADO -{dmgInt}" : (isHeavy ? $"-{dmgInt}!" : $"-{dmgInt}");
            Color col = isBlocked
                ? new Color(0.55f, 0.88f, 1f)
                : isPlayerTarget
                    ? new Color(1f, 0.28f, 0.22f)
                    : (isHeavy ? new Color(1f, 0.86f, 0.22f) : new Color(1f, 0.56f, 0.16f));
            SpawnPopup(worldPos, label, col, large: isHeavy || isBlocked, duration: isBlocked ? 0.95f : 0.82f);
        }

        private static void EnsureInstance()
        {
            if (instance != null) return;
            var go = new GameObject("CombatFeedback_HUD");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CombatFeedback>();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var p = popups[i];
                p.age += dt;
                p.worldPos.y += dt * (p.large ? 1.45f : 1.15f);
                if (p.age >= p.duration) popups.RemoveAt(i);
            }
        }

        private void OnGUI()
        {
            if (popups.Count == 0) return;
            var cam = Camera.main;
            if (!cam) return;

            if (normalStyle == null)
            {
                normalStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                largeStyle  = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }

            for (int i = 0; i < popups.Count; i++)
            {
                var p = popups[i];
                Vector3 sp = cam.WorldToScreenPoint(p.worldPos);
                if (sp.z <= 0.1f) continue;

                float alpha = 1f - Mathf.Pow(Mathf.Clamp01(p.age / p.duration), 1.6f);
                float sx = sp.x;
                float sy = Screen.height - sp.y;
                var st = p.large ? largeStyle : normalStyle;

                var rect = new Rect(sx - 90f, sy - 16f, 180f, 32f);
                GUI.color = new Color(0f, 0f, 0f, alpha * 0.85f);
                GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), p.text, st);

                Color c = p.color;
                c.a = alpha;
                GUI.color = c;
                GUI.Label(rect, p.text, st);
            }
            GUI.color = Color.white;
        }
    }
}
