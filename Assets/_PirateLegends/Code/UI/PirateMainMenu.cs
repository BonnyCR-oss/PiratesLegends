using PirateLegends.Multiplayer;
using PirateLegends.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PirateLegends.UI
{
    public sealed class PirateMainMenu : MonoBehaviour
    {
        private static readonly int Ability = Animator.StringToHash("Base Layer.DualWeaponCombo");
        private static readonly int Idle = Animator.StringToHash("Base Layer.Locomotion");
        private const float IdleDuration = 5.5f;

        [SerializeField] private GameObject firePrefab;
        [SerializeField] private GameObject[] showcasePrefabs; // 0=Fire, 1=Ice, 2=Wind, 3=Lightning
        [SerializeField] private Camera previewCamera;
        [SerializeField] private Transform stage;
        [SerializeField] private Light showcaseRimLight;
        [SerializeField] private Text showcaseNameText;
        [SerializeField] private Text showcaseElementText;
        [SerializeField] private PirateLoadingScreen loadingScreen;
        [SerializeField] private GameObject menu, modePanel, hud, settings;
        [SerializeField] private GameObject soloPanel, friendsPanel;
        [SerializeField] private GameObject[] mainOptions;
        [SerializeField] private Text status;
        [SerializeField] private Text teamCodeText, teamFeedback, displayModeText, qualityText, motionText;
        [SerializeField] private InputField joinCode;
        [SerializeField] private Slider masterVolume, musicVolume;
        [SerializeField] private AudioSource menuMusic;
        [SerializeField] private Renderer backdrop;

        private MaterialPropertyBlock backdropProperties;
        private int backdropIndex = -1;
        private int currentShowcaseIndex = -1;
        private GameObject activePreviewInstance;
        private bool reduceMotion;
        private string teamCode;
        private Animator animator;
        private bool canShowAbility;
        private bool showcasingAbility;
        private float nextAbility;
        private Vector3 cameraRestPos;
        private Quaternion cameraRestRot;
        private bool hasCameraRest;
        private Vector2 smoothedParallax;
        private AudioSource uiAudio;
        private AudioClip backClip;

        private static readonly (string name, string subtitle, Color rimColor, PirateElement elem)[] ShowcaseMeta =
        {
            ("PIRATA DE FUEGO",  "DOMINIO VOLCÁNICO  ·  TRIPULACIÓN",  new Color(1.00f, 0.45f, 0.14f), PirateElement.Fire),
            ("PIRATA DE HIELO",  "DOMINIO GLACIAL  ·  TRIPULACIÓN",    new Color(0.28f, 0.84f, 1.00f), PirateElement.Ice),
            ("PIRATA DE VIENTO", "DOMINIO TEMPESTAD  ·  TRIPULACIÓN",  new Color(0.24f, 0.94f, 0.56f), PirateElement.Wind),
            ("PIRATA DE RAYO",   "DOMINIO TORMENTA  ·  TRIPULACIÓN",   new Color(0.46f, 0.64f, 1.00f), PirateElement.Lightning),
        };

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            backdropProperties = new MaterialPropertyBlock();

            uiAudio = gameObject.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false;
            uiAudio.spatialBlend = 0f;
            backClip = Resources.Load<AudioClip>("Audio/UI/SFX_UI_Back");

            if (masterVolume) masterVolume.onValueChanged.AddListener(SetMasterVolume);
            if (musicVolume) musicVolume.onValueChanged.AddListener(SetMusicVolume);
            ApplySettings();
            PickBackdrop();
            if (menuMusic) menuMusic.Play();
            MountRandomPiratePreview();
            RestartShowcase();
        }

        private void Update()
        {
            // Subtle mouse parallax on animated sea backdrop + gentle ship-deck breathing sway on camera
            if (!reduceMotion && menu && menu.activeInHierarchy)
            {
                Vector2 targetPar = Vector2.zero;
                if (Mouse.current != null && Screen.width > 0 && Screen.height > 0)
                {
                    Vector2 mp = Mouse.current.position.ReadValue();
                    targetPar = new Vector2((mp.x / Screen.width - 0.5f) * 2f, (mp.y / Screen.height - 0.5f) * 2f);
                }
                smoothedParallax = Vector2.Lerp(smoothedParallax, targetPar, Time.unscaledDeltaTime * 3.5f);
                if (backdrop)
                {
                    backdropProperties.SetVector("_Parallax", new Vector4(smoothedParallax.x, smoothedParallax.y, 0f, 0f));
                    backdrop.SetPropertyBlock(backdropProperties);
                }

                if (hasCameraRest && previewCamera)
                {
                    float t = Time.unscaledTime;
                    Vector3 sway = new Vector3(
                        Mathf.Sin(t * 0.55f) * 0.045f - smoothedParallax.x * 0.06f,
                        Mathf.Sin(t * 0.92f) * 0.028f - smoothedParallax.y * 0.03f,
                        0f);
                    previewCamera.transform.position = cameraRestPos + previewCamera.transform.TransformVector(sway);
                    previewCamera.transform.rotation = cameraRestRot * Quaternion.Euler(Mathf.Sin(t * 0.65f) * 0.35f, Mathf.Cos(t * 0.45f) * 0.45f, 0f);
                }
            }

            if (reduceMotion || !canShowAbility || !animator || !stage.gameObject.activeInHierarchy || animator.IsInTransition(0))
                return;

            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.fullPathHash != Idle)
                return;

            if (showcasingAbility)
            {
                showcasingAbility = false;
                nextAbility = Time.time + IdleDuration;
            }
            else if (Time.time >= nextAbility)
            {
                animator.CrossFadeInFixedTime(Ability, .14f, 0, 0);
                showcasingAbility = true;
            }
        }

        public void ShowMenu()
        {
            if (loadingScreen && loadingScreen.IsLoading) return;
            bool reopened = menu && !menu.activeSelf;
            if (hud) hud.SetActive(false);
            if (menu) menu.SetActive(true);
            if (stage) stage.gameObject.SetActive(true);
            ShowPanel(null);
            if (status) status.text = string.Empty;
            PlayerPrefs.Save();
            PlayBackSound();
            if (reopened)
            {
                PickBackdrop();
                if (menuMusic) menuMusic.UnPause();
                MountRandomPiratePreview();
                RestartShowcase();
            }
        }

        private void PlayBackSound()
        {
            if (uiAudio && backClip)
            {
                uiAudio.pitch = Random.Range(0.96f, 1.04f);
                uiAudio.PlayOneShot(backClip, 0.55f);
            }
        }

        private void ShowPanel(GameObject active)
        {
            if (mainOptions != null)
                foreach (var option in mainOptions)
                    if (option) option.SetActive(!active);
            if (modePanel) modePanel.SetActive(active == modePanel);
            if (soloPanel) soloPanel.SetActive(active == soloPanel);
            if (friendsPanel) friendsPanel.SetActive(active == friendsPanel);
            if (settings) settings.SetActive(active == settings);
        }

        public void ChooseMode() => ShowPanel(modePanel);
        public void ShowSoloOptions() => ShowPanel(soloPanel);

        public void StartSolo()
        {
            LaunchMatchWithLoading("ZARPANDO HACIA PUERTO NÁUFRAGO", "Preparando La Desobediente y tu poder elemental...", () =>
            {
                if (menuMusic) menuMusic.Stop();
                PirateSessionManager.EnsureInstance().BeginSoloMatch();
            });
        }

        public void Continue()
        {
            LaunchMatchWithLoading("CONTINUANDO TRAVESÍA PIRATA", "Restaurando islas liberadas, tripulación y chispas...", () =>
            {
                if (menuMusic) menuMusic.Stop();
                PirateSessionManager.EnsureInstance().BeginSoloMatch();
            });
        }

        private void LaunchMatchWithLoading(string loadTitle, string loadSubtitle, System.Action onComplete = null)
        {
            System.Action action = onComplete ?? ActivateGameplayHud;
            if (loadingScreen)
            {
                loadingScreen.ShowLoadingThenCallback(loadTitle, loadSubtitle, 1.8f, action);
            }
            else
            {
                action();
            }
        }

        private void ActivateGameplayHud()
        {
            ShowPanel(null);
            if (menu) menu.SetActive(false);
            if (stage) stage.gameObject.SetActive(false);
            if (menuMusic) menuMusic.Pause();
            if (hud)
            {
                hud.SetActive(true);
                // Sync the Elemental HUD to the currently showcased pirate so it feels seamless!
                var playerHud = hud.GetComponent<PiratePlayerHUD>();
                if (playerHud && currentShowcaseIndex >= 0 && currentShowcaseIndex < ShowcaseMeta.Length)
                    playerHud.ApplyElementTheme(ShowcaseMeta[currentShowcaseIndex].elem, playSound: false, instant: true);
            }
        }

        public void ShowFriends()
        {
            ShowPanel(friendsPanel);
            if (teamFeedback) teamFeedback.text = string.Empty;
        }

        public void GenerateTeamCode()
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var characters = new char[6];
            for (int i = 0; i < characters.Length; i++)
                characters[i] = alphabet[Random.Range(0, alphabet.Length)];
            teamCode = new string(characters);
            if (teamCodeText) teamCodeText.text = teamCode;
            if (joinCode) joinCode.text = teamCode;
            if (teamFeedback) teamFeedback.text = $"Sala {teamCode} lista · Pulsa 'Zarpar en Sala' para iniciar en Photon Fusion 2.";
        }

        public void CopyTeamCode()
        {
            if (string.IsNullOrEmpty(teamCode))
            {
                if (teamFeedback) teamFeedback.text = "Genera un código primero.";
                return;
            }
            GUIUtility.systemCopyBuffer = teamCode;
            if (teamFeedback) teamFeedback.text = "Código copiado al portapapeles.";
        }

        public void CheckJoinCode()
        {
            string code = joinCode ? joinCode.text.Trim().ToUpperInvariant() : "";
            if (string.IsNullOrEmpty(code) && !string.IsNullOrEmpty(teamCode))
                code = teamCode;
            bool valid = code.Length == 6;
            foreach (char character in code)
                valid &= "ABCDEFGHJKLMNPQRSTUVWXYZ23456789".IndexOf(character) >= 0;
            if (valid)
            {
                string finalCode = code;
                LaunchMatchWithLoading($"UNIENDO A TRIPULACIÓN · {finalCode}", "Conectando sala cooperativa en Photon Fusion 2...", () =>
                {
                    if (menuMusic) menuMusic.Stop();
                    PirateSessionManager.EnsureInstance().BeginMultiplayerMatch(finalCode);
                });
            }
            else if (teamFeedback)
                teamFeedback.text = "Ingresa un código válido de 6 caracteres (o genera uno primero).";
        }

        public void OpenSettings()
        {
            ShowPanel(settings);
            RefreshSettingsLabels();
        }

        public void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void PickBackdrop()
        {
            backdropIndex = backdropIndex < 0 ? Random.Range(0, 4) : (backdropIndex + Random.Range(1, 4)) % 4;
            UpdateBackdrop();
        }

        private void UpdateBackdrop()
        {
            if (!backdrop || backdropProperties == null) return;
            backdropProperties.SetFloat("_BackdropIndex", Mathf.Max(0, backdropIndex));
            backdropProperties.SetFloat("_ReduceMotion", reduceMotion ? 1f : 0f);
            backdrop.SetPropertyBlock(backdropProperties);
        }

        private void ApplySettings()
        {
            if (masterVolume) masterVolume.SetValueWithoutNotify(PlayerPrefs.GetFloat("Pirates.Menu.Master", 1f));
            if (musicVolume) musicVolume.SetValueWithoutNotify(PlayerPrefs.GetFloat("Pirates.Menu.Music", .65f));
            AudioListener.volume = masterVolume ? masterVolume.value : 1f;
            if (menuMusic && musicVolume) menuMusic.volume = musicVolume.value;
            Screen.fullScreen = PlayerPrefs.GetInt("Pirates.Menu.Fullscreen", Screen.fullScreen ? 1 : 0) != 0;
            QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt("Pirates.Menu.Quality",
                QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1));
            reduceMotion = PlayerPrefs.GetInt("Pirates.Menu.Motion", 0) != 0;
            RefreshSettingsLabels();
            UpdateBackdrop();
        }

        private void SetMasterVolume(float value)
        {
            AudioListener.volume = value;
            PlayerPrefs.SetFloat("Pirates.Menu.Master", value);
        }

        private void SetMusicVolume(float value)
        {
            if (menuMusic) menuMusic.volume = value;
            PlayerPrefs.SetFloat("Pirates.Menu.Music", value);
        }

        public void ToggleDisplayMode()
        {
            bool fullScreen = PlayerPrefs.GetInt("Pirates.Menu.Fullscreen", Screen.fullScreen ? 1 : 0) == 0;
            Screen.fullScreen = fullScreen;
            PlayerPrefs.SetInt("Pirates.Menu.Fullscreen", fullScreen ? 1 : 0);
            RefreshSettingsLabels();
        }

        public void CycleQuality()
        {
            int level = (QualitySettings.GetQualityLevel() + 1) % QualitySettings.names.Length;
            QualitySettings.SetQualityLevel(level);
            PlayerPrefs.SetInt("Pirates.Menu.Quality", level);
            RefreshSettingsLabels();
        }

        public void ToggleMotion()
        {
            reduceMotion = !reduceMotion;
            PlayerPrefs.SetInt("Pirates.Menu.Motion", reduceMotion ? 1 : 0);
            RestartShowcase();
            UpdateBackdrop();
            RefreshSettingsLabels();
        }

        private void RefreshSettingsLabels()
        {
            if (displayModeText)
                displayModeText.text = PlayerPrefs.GetInt("Pirates.Menu.Fullscreen", Screen.fullScreen ? 1 : 0) != 0
                    ? "Pantalla completa" : "Modo ventana";
            if (qualityText) qualityText.text = "Calidad · " + QualitySettings.names[QualitySettings.GetQualityLevel()];
            if (motionText) motionText.text = "Reducir movimiento · " + (reduceMotion ? "Sí" : "No");
        }

        private void RestartShowcase()
        {
            if (animator && animator.HasState(0, Idle))
                animator.Play(Idle, 0, 0);
            showcasingAbility = false;
            nextAbility = Time.time + IdleDuration;
        }

        private void MountRandomPiratePreview()
        {
            if (activePreviewInstance)
            {
                Destroy(activePreviewInstance);
                activePreviewInstance = null;
            }

            // Pick a random valid prefab from all 4 pirates (avoiding immediate repeat when returning to menu)
            GameObject chosenPrefab = firePrefab;
            int chosenIndex = 0;

            if (showcasePrefabs != null && showcasePrefabs.Length > 0)
            {
                int validCount = 0;
                for (int i = 0; i < showcasePrefabs.Length; i++) if (showcasePrefabs[i]) validCount++;
                if (validCount > 0)
                {
                    int attempts = 0;
                    do
                    {
                        chosenIndex = Random.Range(0, showcasePrefabs.Length);
                        attempts++;
                    }
                    while ((!showcasePrefabs[chosenIndex] || (validCount > 1 && chosenIndex == currentShowcaseIndex)) && attempts < 12);
                    if (showcasePrefabs[chosenIndex]) chosenPrefab = showcasePrefabs[chosenIndex];
                }
            }

            if (!chosenPrefab || !stage) return;
            currentShowcaseIndex = Mathf.Clamp(chosenIndex, 0, ShowcaseMeta.Length - 1);
            var meta = ShowcaseMeta[currentShowcaseIndex];

            // Update showcase plaque & rim light to match the chosen pirate's element!
            if (showcaseNameText) showcaseNameText.text = meta.name;
            if (showcaseElementText)
            {
                showcaseElementText.text = meta.subtitle;
                showcaseElementText.color = Color.Lerp(meta.rimColor, Color.white, 0.35f);
            }
            if (showcaseRimLight) showcaseRimLight.color = meta.rimColor;

            var holder = new GameObject("Montaje de vista previa");
            holder.SetActive(false);
            holder.transform.SetParent(stage, false);
            var preview = Instantiate(chosenPrefab, holder.transform, false);
            preview.name = meta.name;
            foreach (var script in preview.GetComponentsInChildren<MonoBehaviour>(true))
                script.enabled = script is FireAbility && script.enabled;
            foreach (var collider in preview.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            foreach (var cloth in preview.GetComponentsInChildren<Cloth>(true))
                cloth.enabled = false;

            animator = preview.GetComponentInChildren<Animator>();
            preview.transform.SetParent(stage, false);
            Destroy(holder);
            activePreviewInstance = preview;

            if (animator)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                canShowAbility = animator.HasState(0, Ability);
            }

            var meshes = preview.GetComponentsInChildren<SkinnedMeshRenderer>();
            if (meshes.Length == 0) return;

            var bounds = meshes[0].bounds;
            foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
            preview.transform.position += stage.position - new Vector3(bounds.center.x, preview.transform.position.y, bounds.center.z);
            float height = Mathf.Max(bounds.size.y, 1f);
            Vector3 focus = stage.position + Vector3.up * height * .46f;
            previewCamera.transform.position = focus + new Vector3(.21f, .09f, 1f) * height * 2.03f;
            previewCamera.transform.LookAt(focus);
            previewCamera.transform.position += previewCamera.transform.right * (height * .42f);

            cameraRestPos = previewCamera.transform.position;
            cameraRestRot = previewCamera.transform.rotation;
            hasCameraRest = true;
        }
    }
}
