using LastLight.Core;
using UnityEngine;

namespace LastLight.Culprit
{
    // Based on Lab 5 (AudioSource, Play(), Stop(), volume).
    public class CulpritAudio : MonoBehaviour
    {
        [Header("Audio Sources (Lab 5)")]
        [SerializeField] private AudioSource walkAudio;
        [SerializeField] private AudioSource nearAudio;

        [Header("Audio Clips (Optional Override)")]
        [SerializeField] private AudioClip walkClip;
        [SerializeField] private AudioClip nearClip;

        [Header("Distance Settings (Homeplay 3: 20 m max)")]
        [SerializeField] private float maxHearingDistance = 20f;
        [SerializeField] private float nearWarningDistance = 10f;
        [SerializeField] private float minWalkInterval = 0.3f;
        [SerializeField] private float maxWalkInterval = 1.5f;

        [HideInInspector] public float currentVolume = 0f;
        [HideInInspector] public float currentInterval = 0f;

        private CulpritAI culpritAI;
        private float walkTimer = 0f;

        void Start()
        {
            culpritAI = GetComponent<CulpritAI>();

            if (walkAudio != null)
            {
                walkAudio.playOnAwake = false;
                walkAudio.loop = false;
                walkAudio.spatialBlend = 0f;
                if (walkClip != null)
                {
                    walkAudio.clip = walkClip;
                }
            }

            if (nearAudio != null)
            {
                nearAudio.playOnAwake = false;
                nearAudio.loop = true;
                nearAudio.spatialBlend = 0f;
                if (nearClip != null)
                {
                    nearAudio.clip = nearClip;
                }
            }
        }

        void OnEnable()
        {
            GameEvents.OnLightsRestored += StopAllSounds;
            GameEvents.OnPlayerCaught += StopAllSounds;
        }

        void OnDisable()
        {
            GameEvents.OnLightsRestored -= StopAllSounds;
            GameEvents.OnPlayerCaught -= StopAllSounds;
            StopAllSounds();
        }

        void Update()
        {
            if (!GameSessionState.IsGameplayActive ||
                culpritAI == null ||
                culpritAI.hasCaughtPlayer ||
                culpritAI.currentSpeed <= 0.1f)
            {
                StopAllSounds();
                return;
            }

            float d = culpritAI.currentDistanceToPlayer;

            if (d > maxHearingDistance)
            {
                StopAllSounds();
                return;
            }

            // 1) Walk footsteps within 20 m (volume = 1 - d / 20, interval = max(0.3, 1.5 * d / 20))
            currentVolume = Mathf.Clamp01(1f - (d / maxHearingDistance));
            currentInterval = Mathf.Max(minWalkInterval, maxWalkInterval * (d / maxHearingDistance));

            if (walkAudio != null)
            {
                walkAudio.volume = currentVolume;
                walkTimer -= Time.deltaTime;
                if (walkTimer <= 0f)
                {
                    if (walkClip != null)
                    {
                        walkAudio.clip = walkClip;
                    }
                    if (walkAudio.clip != null)
                    {
                        walkAudio.Play();
                    }
                    walkTimer = currentInterval;
                }
            }

            // 2) "Culprit is near" tension sound within nearWarningDistance (10 m)
            if (nearAudio != null)
            {
                if (d <= nearWarningDistance)
                {
                    if (nearClip != null)
                    {
                        nearAudio.clip = nearClip;
                    }

                    nearAudio.volume = Mathf.Clamp01(1f - (d / nearWarningDistance));
                    if (nearAudio.clip != null && !nearAudio.isPlaying)
                    {
                        nearAudio.Play();
                    }
                }
                else
                {
                    if (nearAudio.isPlaying)
                    {
                        nearAudio.Stop();
                    }
                }
            }
        }

        void StopAllSounds()
        {
            currentVolume = 0f;
            currentInterval = 0f;
            walkTimer = 0f;

            if (walkAudio != null)
            {
                walkAudio.Stop();
                walkAudio.volume = 0f;
            }

            if (nearAudio != null)
            {
                nearAudio.Stop();
                nearAudio.volume = 0f;
            }
        }
    }
}
