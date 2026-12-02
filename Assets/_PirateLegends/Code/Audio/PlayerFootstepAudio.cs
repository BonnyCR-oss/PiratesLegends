using UnityEngine;
using PirateLegends.Player;

namespace PirateLegends.Audio
{
    /// <summary>
    /// Automatic surface-aware footstep, ship wood deck, swimming splash, and landing thud audio
    /// driven directly by PlayerLocomotion. Works in both single-player and multiplayer!
    /// </summary>
    public sealed class PlayerFootstepAudio : MonoBehaviour
    {
        private PlayerLocomotion locomotion;
        private AudioSource stepSource;

        private AudioClip[] groundSteps;
        private AudioClip[] woodSteps;
        private AudioClip swimSplash;
        private AudioClip landThud;

        private float stepTimer;
        private int stepToggle;
        private bool wasGrounded = true;
        private float airborneTime;

        private void Awake()
        {
            locomotion = GetComponent<PlayerLocomotion>();

            stepSource = gameObject.AddComponent<AudioSource>();
            stepSource.playOnAwake = false;
            stepSource.loop = false;
            stepSource.spatialBlend = 0.65f;
            stepSource.rolloffMode = AudioRolloffMode.Logarithmic;
            stepSource.minDistance = 2.5f;
            stepSource.maxDistance = 24f;

            groundSteps = new[]
            {
                Resources.Load<AudioClip>("Audio/Footsteps/SFX_Step_Ground_1"),
                Resources.Load<AudioClip>("Audio/Footsteps/SFX_Step_Ground_2")
            };
            woodSteps = new[]
            {
                Resources.Load<AudioClip>("Audio/Footsteps/SFX_Step_Wood_1"),
                Resources.Load<AudioClip>("Audio/Footsteps/SFX_Step_Wood_2")
            };
            swimSplash = Resources.Load<AudioClip>("Audio/Footsteps/SFX_Swim_Splash");
            landThud   = Resources.Load<AudioClip>("Audio/Footsteps/SFX_Land_Thud");
        }

        private void Update()
        {
            if (!locomotion || !locomotion.enabled) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Landing thud when touching down after a jump/fall
            bool grounded = locomotion.Grounded;
            if (!grounded && !locomotion.IsSwimming)
            {
                airborneTime += dt;
            }
            else if (grounded && !wasGrounded && airborneTime > 0.24f)
            {
                if (landThud)
                {
                    stepSource.pitch = Random.Range(0.92f, 1.06f);
                    stepSource.PlayOneShot(landThud, Mathf.Clamp(0.45f + airborneTime * 0.25f, 0.45f, 0.85f));
                }
                airborneTime = 0f;
                stepTimer = 0.22f;
            }
            else if (grounded)
            {
                airborneTime = 0f;
            }
            wasGrounded = grounded;

            Vector3 vel = locomotion.Velocity;
            vel.y = 0f;
            float speed = vel.magnitude;

            if (speed < 0.45f || locomotion.SteeringLocked || locomotion.MovementLocked)
            {
                stepTimer = Mathf.Min(stepTimer, 0.08f);
                return;
            }

            stepTimer -= dt;
            if (stepTimer > 0f) return;

            if (locomotion.IsSwimming)
            {
                if (swimSplash)
                {
                    stepSource.pitch = Random.Range(0.88f, 1.12f);
                    stepSource.PlayOneShot(swimSplash, 0.55f);
                }
                stepTimer = 0.72f;
            }
            else if (grounded)
            {
                bool onShip = locomotion.RidingShip != null;
                AudioClip[] bank = onShip ? woodSteps : groundSteps;
                AudioClip clip = bank[stepToggle % bank.Length] ?? bank[0];
                stepToggle++;

                bool sprinting = speed > 5.8f;
                if (clip)
                {
                    stepSource.pitch = (sprinting ? 1.04f : 0.96f) + Random.Range(-0.06f, 0.06f);
                    stepSource.PlayOneShot(clip, sprinting ? 0.52f : 0.36f);
                }
                stepTimer = sprinting ? 0.30f : 0.47f;
            }
        }
    }
}
