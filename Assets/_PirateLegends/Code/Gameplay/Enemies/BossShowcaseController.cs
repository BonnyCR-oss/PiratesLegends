using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PirateLegends.Gameplay.Enemies
{
    /// <summary>
    /// Interactive showcase controller for previewing all Island Bosses, Commanders,
    /// and the Final Boss (Darius Vhal Normal + Final Phase) with multi-phase combat states.
    /// </summary>
    public class BossShowcaseController : MonoBehaviour
    {
        [System.Serializable]
        public class BossEntry
        {
            public string bossId;
            public string displayName;
            public string roleTitle;
            public string islandName;
            public Animator animator;
            public Vector3 focusPosition;

            // Mapped combat state names (clean, without Skeleton| prefix)
            public string idleState;
            public string runState;
            public string sprintState;
            public string attack1State;
            public string attack2State;
            public string critState;
            public string spell1State;
            public string spell2State;
            public string spell3State;
            public string ultimateState;
            public string channelState;
            public string tauntState;
            public string deathState;
        }

        public List<BossEntry> bosses = new List<BossEntry>();

        [Header("Camera Controls")]
        public float moveSpeed = 11f;
        public float lookSensitivity = 0.2f;
        public float zoomSpeed = 2.2f;

        [Header("Auto Cycle")]
        public bool autoCycle = true;
        public float cycleInterval = 3.2f;

        private static readonly string[] ActionLabels =
        {
            "Idle / Reposo",
            "Persecucion (Run)",
            "Carga / Sprint",
            "Ataque 1",
            "Ataque 2 (Combo)",
            "Critico / Pesado",
            "Habilidad 1 (Q)",
            "Habilidad 2 (W)",
            "Habilidad 3 (E)",
            "Ultimate / Fase 2",
            "Canalizar / Enrage",
            "Provocar (Taunt)",
            "Muerte (Death)"
        };

        private int currentActionIndex;
        private int selectedBossIndex = -1; // -1 = All
        private float cycleTimer;
        private float yaw;
        private float pitch;
        private Vector2 scrollPos;

        private void Start()
        {
            Vector3 euler = transform.eulerAngles;
            yaw = euler.y;
            pitch = euler.x > 180f ? euler.x - 360f : euler.x;
            PlayAction(0);
        }

        private void Update()
        {
            HandleCameraInput();

            if (autoCycle)
            {
                cycleTimer += Time.deltaTime;
                if (cycleTimer >= cycleInterval)
                {
                    cycleTimer = 0f;
                    currentActionIndex = (currentActionIndex + 1) % ActionLabels.Length;
                    PlayAction(currentActionIndex);
                }
            }
        }

        private void HandleCameraInput()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    yaw += delta.x * lookSensitivity;
                    pitch = Mathf.Clamp(pitch - delta.y * lookSensitivity, -60f, 75f);
                    transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
                }

                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    transform.position += transform.forward * (Mathf.Sign(scroll) * zoomSpeed);
                }
            }

            if (kb != null)
            {
                Vector3 move = Vector3.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move += transform.forward;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move -= transform.forward;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move += transform.right;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move -= transform.right;
                if (kb.eKey.isPressed) move += Vector3.up;
                if (kb.qKey.isPressed) move -= Vector3.up;

                float speed = kb.leftShiftKey.isPressed ? moveSpeed * 2.2f : moveSpeed;
                transform.position += move * (speed * Time.deltaTime);
            }
        }

        private string GetStateName(BossEntry b, int actionIndex)
        {
            return actionIndex switch
            {
                0 => b.idleState,
                1 => b.runState,
                2 => b.sprintState,
                3 => b.attack1State,
                4 => b.attack2State,
                5 => b.critState,
                6 => b.spell1State,
                7 => b.spell2State,
                8 => b.spell3State,
                9 => b.ultimateState,
                10 => b.channelState,
                11 => b.tauntState,
                12 => b.deathState,
                _ => b.idleState
            };
        }

        public void PlayAction(int actionIndex)
        {
            if (actionIndex < 0 || actionIndex >= ActionLabels.Length) return;
            currentActionIndex = actionIndex;
            cycleTimer = 0f;

            for (int i = 0; i < bosses.Count; i++)
            {
                if (selectedBossIndex >= 0 && i != selectedBossIndex) continue;
                var b = bosses[i];
                if (b == null || b.animator == null) continue;

                string state = GetStateName(b, actionIndex);
                if (string.IsNullOrEmpty(state)) state = b.idleState;

                int hash = Animator.StringToHash(state);
                if (!b.animator.HasState(0, hash))
                    hash = Animator.StringToHash("Skeleton|" + state);

                if (b.animator.HasState(0, hash))
                {
                    b.animator.CrossFadeInFixedTime(hash, 0.16f, 0, 0f);
                }
            }
        }

        private void FocusCamera(Vector3 targetPos, float distance, float height)
        {
            Vector3 camPos = targetPos + new Vector3(0f, height, -distance);
            transform.position = camPos;
            transform.LookAt(targetPos + Vector3.up * 1.3f);
            Vector3 euler = transform.eulerAngles;
            yaw = euler.y;
            pitch = euler.x > 180f ? euler.x - 360f : euler.x;
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(14, 14, 280, Screen.height - 28), GUI.skin.box);
            scrollPos = GUILayout.BeginScrollView(scrollPos);

            GUILayout.Label("<b>PIRATES LEGENDS — JEFES DE ISLAS</b>");
            GUILayout.Label($"Estado: <b>{ActionLabels[currentActionIndex]}</b>");

            bool nextAuto = GUILayout.Toggle(autoCycle, " Auto-ciclo de estados de jefe");
            if (nextAuto != autoCycle)
            {
                autoCycle = nextAuto;
                cycleTimer = 0f;
            }

            GUILayout.Space(6);
            GUILayout.Label("<b>Estados de Combate (Jefe):</b>");
            for (int i = 0; i < ActionLabels.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(ActionLabels[i], GUILayout.Height(24)))
                {
                    autoCycle = false;
                    PlayAction(i);
                }
                if (i + 1 < ActionLabels.Length && GUILayout.Button(ActionLabels[i + 1], GUILayout.Height(24)))
                {
                    autoCycle = false;
                    PlayAction(i + 1);
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            GUILayout.Label("<b>Enfocar Jefe (Cámara + Control):</b>");
            if (GUILayout.Button("Vista General (Todos los Jefes)", GUILayout.Height(24)))
            {
                selectedBossIndex = -1;
                FocusCamera(new Vector3(0f, 0.5f, 3.5f), 20f, 8.5f);
            }

            for (int i = 0; i < bosses.Count; i++)
            {
                var b = bosses[i];
                string prefix = (selectedBossIndex == i) ? "► " : "";
                if (GUILayout.Button($"{prefix}{b.displayName} ({b.islandName})", GUILayout.Height(23)))
                {
                    selectedBossIndex = i;
                    FocusCamera(b.focusPosition, 5.2f, 2.2f);
                    PlayAction(currentActionIndex);
                }
            }

            GUILayout.Space(6);
            GUILayout.Label("<size=11>WASD/QE: mover | Click Der: rotar | Rueda: zoom</size>");
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
