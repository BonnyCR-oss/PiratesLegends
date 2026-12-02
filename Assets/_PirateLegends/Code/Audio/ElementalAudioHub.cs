using System.Collections.Generic;
using UnityEngine;
using PirateLegends.Player;

namespace PirateLegends.Audio
{
    /// <summary>
    /// Centralized 3D spatialized elemental combat SFX hub for all 4 Pirate Elements
    /// (Fire, Ice, Wind, Lightning). Auto-loads clips from Resources/Audio/Combat/ with
    /// pitch variation and lightweight AudioSource pooling — zero manual prefab wiring needed!
    /// </summary>
    public static class ElementalAudioHub
    {
        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();
        private static AudioSource[] pool;
        private static int poolIndex;
        private static Transform poolRoot;

        private const int PoolSize = 16;

        public static void PlaySlash(Vector3 pos, PirateElement elem, int comboStep = 1)
        {
            float basePitch = comboStep == 1 ? 0.96f : comboStep == 2 ? 1.04f : 0.88f;
            float vol = comboStep == 3 ? 0.95f : 0.80f;
            PlayClip(GetClip(elem, "Slash"), pos, vol, basePitch + Random.Range(-0.04f, 0.04f));
        }

        public static void PlayShot(Vector3 pos, PirateElement elem, float volume = 0.88f)
        {
            PlayClip(GetClip(elem, "Shot"), pos, volume, Random.Range(0.95f, 1.06f));
        }

        public static void PlayAbility(Vector3 pos, PirateElement elem, int abilityNumber, float volume = 1.0f)
        {
            int idx = Mathf.Clamp(abilityNumber, 1, 3);
            PlayClip(GetClip(elem, "Ability" + idx), pos, volume, Random.Range(0.96f, 1.04f));
        }

        public static void PlayImpact(Vector3 pos, PirateElement elem, bool isHeavy = false)
        {
            string slot = isHeavy ? "Ability3" : "Shot";
            float vol = isHeavy ? 0.72f : 0.50f;
            float pitch = isHeavy ? Random.Range(1.05f, 1.15f) : Random.Range(0.85f, 0.96f);
            PlayClip(GetClip(elem, slot), pos, vol, pitch);
        }

        /// <summary>
        /// Starts a dedicated looping elemental charge-up AudioSource attached to the caster while holding Ability 3.
        /// Call UpdateChargeLoop(src, pct) each frame and StopChargeLoop(ref src) on release or cancel!
        /// </summary>
        public static AudioSource StartChargeLoop(Transform follow, PirateElement elem)
        {
            var clip = GetClip(elem, "Charge");
            if (!clip || !follow) return null;
            var go = new GameObject($"SFX_Charge_{elem}");
            go.transform.SetParent(follow, false);
            go.transform.localPosition = Vector3.up * 1.3f;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0.55f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 4f;
            src.maxDistance = 36f;
            src.pitch = 0.88f;
            src.volume = 0.48f;
            src.Play();
            return src;
        }

        public static void UpdateChargeLoop(AudioSource src, float chargePct)
        {
            if (!src) return;
            float t = Mathf.Clamp01(chargePct);
            src.pitch = Mathf.Lerp(0.88f, 1.28f, t);
            src.volume = Mathf.Lerp(0.48f, 0.92f, t);
        }

        public static void StopChargeLoop(ref AudioSource src)
        {
            if (!src) return;
            src.Stop();
            Object.Destroy(src.gameObject);
            src = null;
        }

        private static AudioClip GetClip(PirateElement elem, string slot)
        {
            string key = $"SFX_{elem}_{slot}";
            if (Cache.TryGetValue(key, out var clip) && clip != null) return clip;
            clip = Resources.Load<AudioClip>("Audio/Combat/" + key);
            Cache[key] = clip;
            return clip;
        }

        private static void EnsurePool()
        {
            if (poolRoot != null && pool != null) return;
            var go = new GameObject("ElementalAudioHub_Pool");
            Object.DontDestroyOnLoad(go);
            poolRoot = go.transform;
            pool = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var child = new GameObject("SFX_" + i);
                child.transform.SetParent(poolRoot, false);
                var src = child.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0.72f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = 4.5f;
                src.maxDistance = 48f;
                src.dopplerLevel = 0.15f;
                pool[i] = src;
            }
            poolIndex = 0;
        }

        private static void PlayClip(AudioClip clip, Vector3 pos, float volume, float pitch)
        {
            if (clip == null) return;
            EnsurePool();
            var src = pool[poolIndex];
            poolIndex = (poolIndex + 1) % PoolSize;
            src.transform.position = pos;
            src.pitch = Mathf.Clamp(pitch, 0.5f, 1.8f);
            src.volume = Mathf.Clamp01(volume);
            src.clip = clip;
            src.Play();
        }
    }
}
