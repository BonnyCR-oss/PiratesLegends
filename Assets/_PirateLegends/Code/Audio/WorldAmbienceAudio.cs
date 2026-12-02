using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using PirateLegends.World;

namespace PirateLegends.Audio
{
    /// <summary>
    /// Dynamic world ambience & weather audio controller for Pirates Legends.
    /// Automatically initializes in every gameplay scene and blends:
    /// - Ocean waves (height-aware)
    /// - Tropical wind / breeze (cloud & altitude-aware)
    /// - Storm rain (driven by OceanWeather.RainAmount)
    /// - Realistic delayed thunderclaps (driven by OceanWeather.LightningFlash)
    /// - Biome proximity loops: Isla_Forjafuego volcano rumble & Isla_CoronaNegra dark wind.
    /// </summary>
    public sealed class WorldAmbienceAudio : MonoBehaviour
    {
        private static WorldAmbienceAudio instance;

        private AudioSource oceanSrc;
        private AudioSource windSrc;
        private AudioSource rainSrc;
        private AudioSource volcanoSrc;
        private AudioSource darkWindSrc;
        private AudioSource thunderSrc;

        private AudioClip thunderClose;
        private AudioClip thunderDistant;

        private OceanWeather weather;
        private Transform volcanoAnchor;
        private Transform coronaAnchor;
        private float nextSceneScanTime;
        private float prevLightningFlash;
        private float nextThunderAllowedTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;
            var go = new GameObject("WorldAmbienceAudio");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<WorldAmbienceAudio>();
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;

            oceanSrc    = CreateLoopSource("Loop_Ocean",    "Audio/World/AMB_Ocean_Calm");
            windSrc     = CreateLoopSource("Loop_Wind",     "Audio/World/AMB_Wind_Breeze");
            rainSrc     = CreateLoopSource("Loop_Rain",     "Audio/World/AMB_Storm_Rain");
            volcanoSrc  = CreateLoopSource("Loop_Volcano",  "Audio/World/AMB_Volcano_Rumble");
            darkWindSrc = CreateLoopSource("Loop_DarkWind", "Audio/World/AMB_Dark_Wind");

            var tGo = new GameObject("OneShot_Thunder");
            tGo.transform.SetParent(transform, false);
            thunderSrc = tGo.AddComponent<AudioSource>();
            thunderSrc.playOnAwake = false;
            thunderSrc.loop = false;
            thunderSrc.spatialBlend = 0f;

            thunderClose   = Resources.Load<AudioClip>("Audio/World/SFX_Thunder_Close");
            thunderDistant = Resources.Load<AudioClip>("Audio/World/SFX_Thunder_Distant");

            SceneManager.sceneLoaded += OnSceneLoaded;
            ScanSceneReferences();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (instance == this) instance = null;
        }

        private void OnSceneLoaded(Scene s, LoadSceneMode mode)
        {
            weather = null;
            volcanoAnchor = null;
            coronaAnchor = null;
            ScanSceneReferences();
        }

        private AudioSource CreateLoopSource(string childName, string resourcePath)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = Resources.Load<AudioClip>(resourcePath);
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f; // 2D stereo bed for lush environmental immersion
            src.volume = 0f;
            if (src.clip != null) src.Play();
            return src;
        }

        private void ScanSceneReferences()
        {
            weather = FindAnyObjectByType<OceanWeather>();

            var vGo = GameObject.Find("Volcan_Forjafuego") ?? GameObject.Find("Isla_Forjafuego");
            volcanoAnchor = vGo ? vGo.transform : null;

            var cGo = GameObject.Find("Isla_CoronaNegra");
            coronaAnchor = cGo ? cGo.transform : null;

            nextSceneScanTime = Time.unscaledTime + 4f;
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextSceneScanTime && (!weather || !volcanoAnchor))
                ScanSceneReferences();

            var cam = Camera.main;
            Vector3 listenerPos = cam ? cam.transform.position : Vector3.zero;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float rain = weather ? Mathf.Clamp01(weather.RainAmount) : 0f;
            float clouds = weather ? Mathf.Clamp01(weather.CloudAmount) : 0.15f;
            float seaLevel = weather ? weather.SeaLevel : 0f;
            float altitude = Mathf.Max(0f, listenerPos.y - seaLevel);

            // 1. Ocean Waves — present near sea level, swells slightly louder in storm, softer up high
            float seaFactor = Mathf.Clamp01(1f - altitude / 95f);
            float targetOcean = Mathf.Lerp(0.18f, 0.30f, rain) * Mathf.Lerp(0.35f, 1.0f, seaFactor);

            // 2. Wind Breeze — subtle calm breeze, stronger with altitude, clouds, and storm
            float altWind = Mathf.Clamp01(altitude / 65f) * 0.18f;
            float targetWind = 0.08f + clouds * 0.10f + rain * 0.14f + altWind;

            // 3. Storm Rain — tracks OceanWeather.RainAmount directly
            float targetRain = rain * 0.36f;

            // 4. Volcano Rumble (Isla Forjafuego proximity within 650m)
            float targetVolcano = 0f;
            if (volcanoAnchor)
            {
                float d = Vector3.Distance(listenerPos, volcanoAnchor.position);
                targetVolcano = Mathf.Clamp01(1f - (d - 90f) / 560f) * 0.30f;
            }

            // 5. Cursed Dark Wind (Isla Corona Negra proximity within 700m)
            float targetDark = 0f;
            if (coronaAnchor)
            {
                float d = Vector3.Distance(listenerPos, coronaAnchor.position);
                targetDark = Mathf.Clamp01(1f - (d - 120f) / 580f) * 0.28f;
            }

            SmoothVolume(oceanSrc,    targetOcean,   dt * 1.4f);
            SmoothVolume(windSrc,     targetWind,    dt * 1.2f);
            SmoothVolume(rainSrc,     targetRain,    dt * 1.6f);
            SmoothVolume(volcanoSrc,  targetVolcano, dt * 1.0f);
            SmoothVolume(darkWindSrc, targetDark,    dt * 1.0f);

            // 6. Dynamic Thunderclaps synchronized with OceanWeather lightning flashes!
            if (weather)
            {
                float flash = weather.LightningFlash;
                if (flash > 0.35f && prevLightningFlash <= 0.35f && Time.time >= nextThunderAllowedTime)
                {
                    bool isClose = flash > 0.72f;
                    float delay = isClose ? Random.Range(0.18f, 0.45f) : Random.Range(0.55f, 1.25f);
                    nextThunderAllowedTime = Time.time + Random.Range(2.4f, 4.5f);
                    StartCoroutine(PlayDelayedThunder(delay, isClose));
                }
                prevLightningFlash = flash;
            }
        }

        private IEnumerator PlayDelayedThunder(float delay, bool isClose)
        {
            yield return new WaitForSeconds(delay);
            if (!thunderSrc) yield break;
            var clip = isClose ? (thunderClose ?? thunderDistant) : (thunderDistant ?? thunderClose);
            if (!clip) yield break;
            thunderSrc.pitch = Random.Range(0.90f, 1.08f);
            thunderSrc.PlayOneShot(clip, isClose ? 0.68f : 0.42f);
        }

        private static void SmoothVolume(AudioSource src, float target, float speed)
        {
            if (!src || !src.clip) return;
            src.volume = Mathf.MoveTowards(src.volume, target, speed);
            if (src.volume > 0.002f && !src.isPlaying) src.Play();
            else if (src.volume <= 0.001f && src.isPlaying) src.Pause();
        }
    }
}
