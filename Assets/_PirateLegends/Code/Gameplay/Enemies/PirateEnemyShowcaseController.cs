using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PirateLegends.Gameplay.Enemies
{
    /// <summary>
    /// Interactive showcase controller for previewing the 4 pirate enemy archetypes across all 5 island themes.
    /// Allows cycling or selecting combat animations and orbiting/moving the camera in Play Mode.
    /// </summary>
    public class PirateEnemyShowcaseController : MonoBehaviour
    {
        [System.Serializable]
        public class Entry
        {
            public string enemyType;
            public string islandName;
            public Animator animator;
            public bool isFemale;
        }

        [Header("Showcase Entries")]
        public List<Entry> entries = new List<Entry>();

        [Header("Camera Controls")]
        public float moveSpeed = 10f;
        public float lookSensitivity = 0.2f;
        public float zoomSpeed = 2.0f;

        [Header("Auto Cycle")]
        public bool autoCycle = true;
        public float cycleInterval = 3.0f;

        private static readonly (string label, string maleState, string femaleState)[] Actions =
        {
            ("Idle",         "Idle1",                "Idle1"),
            ("Correr",       "Run_Base",             "Run1"),
            ("Sprint",       "Run_Haste",            "RunHaste"),
            ("Ataque 1",     "Attack1",              "Attack1"),
            ("Ataque 2",     "Attack2",              "Attack2"),
            ("Critico",      "Crit",                 "Crit"),
            ("Habilidad 1",  "Gangplank_spell1_anm", "Spell1"),
            ("Habilidad 2",  "Gangplank_Spell2_anm", "Spell2_Throw"),
            ("Habilidad 3",  "Gangplank_spell3_anm", "Spell3"),
            ("Habilidad 4",  "Crit",                 "Spell4"),
            ("Provocar",     "Taunt",                "Taunt"),
            ("Muerte",       "Death",                "Death"),
        };

        private static readonly (string label, Vector3 pos, Vector3 euler)[] IslandViews =
        {
            ("Vista General", new Vector3(0f, 9.5f, -15.5f),  new Vector3(24f, 0f, 0f)),
            ("Alba",          new Vector3(0f, 3.0f, -10.5f),  new Vector3(12f, 0f, 0f)),
            ("Escarcha",      new Vector3(0f, 3.0f, -5.0f),   new Vector3(12f, 0f, 0f)),
            ("Forjafuego",    new Vector3(0f, 3.0f, 0.5f),    new Vector3(12f, 0f, 0f)),
            ("Tormentaria",   new Vector3(0f, 3.0f, 6.0f),    new Vector3(12f, 0f, 0f)),
            ("Corona Negra",  new Vector3(0f, 3.0f, 11.5f),   new Vector3(12f, 0f, 0f)),
        };

        private int currentActionIndex;
        private float cycleTimer;
        private float yaw;
        private float pitch;

        private void Start()
        {
            if (entries.Count == 0)
            {
                var animators = FindObjectsByType<Animator>();
                foreach (var a in animators)
                {
                    entries.Add(new Entry
                    {
                        enemyType = a.gameObject.name,
                        islandName = "Unknown",
                        animator = a,
                        isFemale = a.gameObject.name.Contains("PirataMujer")
                    });
                }
            }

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
                    currentActionIndex = (currentActionIndex + 1) % Actions.Length;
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

        public void PlayAction(int index)
        {
            if (index < 0 || index >= Actions.Length) return;
            currentActionIndex = index;
            cycleTimer = 0f;
            var action = Actions[index];

            foreach (var entry in entries)
            {
                if (entry == null || entry.animator == null) continue;
                string state = entry.isFemale ? action.femaleState : action.maleState;
                int hash = Animator.StringToHash(state);
                if (!entry.animator.HasState(0, hash))
                {
                    hash = Animator.StringToHash("Skeleton|" + state);
                }
                if (entry.animator.HasState(0, hash))
                {
                    entry.animator.CrossFadeInFixedTime(hash, 0.15f, 0, 0f);
                }
            }
        }

        private void SetCameraPreset(int viewIndex)
        {
            var v = IslandViews[viewIndex];
            transform.position = v.pos;
            transform.rotation = Quaternion.Euler(v.euler);
            yaw = v.euler.y;
            pitch = v.euler.x;
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(14, 14, 245, 590), GUI.skin.box);
            GUILayout.Label("<b>PIRATES LEGENDS — ENEMIGOS (5 ISLAS)</b>");
            GUILayout.Label($"Animación actual: <b>{Actions[currentActionIndex].label}</b>");

            bool nextAuto = GUILayout.Toggle(autoCycle, " Auto-ciclo de animaciones");
            if (nextAuto != autoCycle)
            {
                autoCycle = nextAuto;
                cycleTimer = 0f;
            }

            GUILayout.Space(6);
            GUILayout.Label("<b>Seleccionar Animación:</b>");
            for (int i = 0; i < Actions.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(Actions[i].label, GUILayout.Height(24)))
                {
                    autoCycle = false;
                    PlayAction(i);
                }
                if (i + 1 < Actions.Length && GUILayout.Button(Actions[i + 1].label, GUILayout.Height(24)))
                {
                    autoCycle = false;
                    PlayAction(i + 1);
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            GUILayout.Label("<b>Cámara por Isla:</b>");
            for (int i = 0; i < IslandViews.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(IslandViews[i].label, GUILayout.Height(22)))
                {
                    SetCameraPreset(i);
                }
                if (i + 1 < IslandViews.Length && GUILayout.Button(IslandViews[i + 1].label, GUILayout.Height(22)))
                {
                    SetCameraPreset(i + 1);
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6);
            GUILayout.Label("<size=11>WASD/QE: mover | Click Der: rotar | Rueda: zoom</size>");
            GUILayout.EndArea();
        }
    }
}
