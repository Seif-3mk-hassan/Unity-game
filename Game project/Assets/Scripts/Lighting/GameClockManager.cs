using UnityEngine;
using LastLight.Core;
using LastLight.World;

namespace LastLight.Lighting
{

    public class GameClockManager : MonoBehaviour, IClockService
    {
        [Header("Timing")]
        [Tooltip("Seconds of light per cycle. MUST be 60 in the final prefab (use 5 only for testing).")]
        [SerializeField] private float lightTimerDuration = 60f;

        [Header("References (RoomLights controller is taken from this object if left empty)")]
        [SerializeField] private RoomLightsController roomLights;
        [SerializeField] private AudioSource ambientSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Audio")]
        [Range(0f, 1f)] [SerializeField] private float ambientVolumeLit = 0f;
        [Range(0f, 1f)] [SerializeField] private float ambientVolumeBlackout = 0.45f;
        [SerializeField] private AudioClip blackoutClip;
        [SerializeField] private AudioClip restoreClip;

        [Header("Input")]
        [SerializeField] private KeyCode batteryKey = KeyCode.F;
        [SerializeField] private bool requireBatterySpot = true;

        [Header("Testing only")]
        [Tooltip("Used ONLY when no real inventory (GameServices.Inventory) exists.")]
        [SerializeField] private int mockBatteries = 2;
        [SerializeField] private bool showDebugOverlay = false;

        public float ElapsedTime { get; private set; }
        public int ElapsedMinutes => Mathf.FloorToInt(ElapsedTime / 60f);
        public float LightTimer { get; private set; }
        public bool IsBlackout { get; private set; }

        private bool ambientPausedByPause;

        private void Awake()
        {
            if (roomLights == null)
            {
                roomLights = GetComponent<RoomLightsController>();
            }

            ElapsedTime = 0f;
            LightTimer = lightTimerDuration;
            IsBlackout = false;

            GameServices.Clock = this;
        }

        private void Start()
        {
            if (requireBatterySpot && FindFirstObjectByType<BatterySpot>() == null)
            {
                requireBatterySpot = false;
            }

            if (ambientSource != null)
            {
                ambientSource.loop = true;
                ambientSource.playOnAwake = false;
                ambientSource.volume = 0f;
                if (ambientSource.isPlaying)
                {
                    ambientSource.Stop();
                }
            }
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(GameServices.Clock, this))
            {
                GameServices.Clock = null;
            }
        }

        private void Update()
        {
            if (!GameSessionState.IsGameplayActive)
            {
                if (ambientSource != null && ambientSource.isPlaying)
                {
                    if (GameSessionState.CurrentState == GameState.Paused)
                    {
                        ambientSource.Pause();
                        ambientPausedByPause = true;
                    }
                    else
                    {
                        ambientSource.Stop();
                        ambientPausedByPause = false;
                    }
                }
                return;
            }

            if (ambientPausedByPause && IsBlackout && ambientSource != null)
            {
                ambientSource.UnPause();
                ambientPausedByPause = false;
            }

            ElapsedTime += Time.deltaTime;

            if (!IsBlackout)
            {

                LightTimer = Mathf.Max(0f, LightTimer - Time.deltaTime);

                if (LightTimer <= 0f)
                {
                    StartBlackout();
                }
            }
            else if (!requireBatterySpot && Input.GetKeyDown(batteryKey))
            {

                TryRestoreLights();
            }
            else if (requireBatterySpot && Input.GetKeyDown(batteryKey))
            {

                if (!BatterySpot.IsPlayerNearAnySpot && !HideoutSpot.IsPlayerHidden)
                {
                    GameEvents.RaiseFeedbackMessage("Find the Breaker Box to insert a Battery!");
                }
            }
        }

        private void StartBlackout()
        {
            if (IsBlackout)
            {
                return;
            }

            LightTimer = 0f;
            IsBlackout = true;

            if (roomLights != null)
            {
                roomLights.SetLights(false);
            }

            SetAmbientEnabled(true);
            AudioClip clipToPlay = blackoutClip != null ? blackoutClip : (sfxSource != null ? sfxSource.clip : null);
            PlaySfx(clipToPlay);

            GameEvents.RaiseBlackoutStarted();
        }

        public bool TryRestoreLightsFromSpot()
        {
            return TryRestoreLightsInternal();
        }

        private void TryRestoreLights()
        {
            TryRestoreLightsInternal();
        }

        private bool TryRestoreLightsInternal()
        {
            if (!IsBlackout || !GameSessionState.IsGameplayActive)
            {
                return false;
            }

            if (!TryConsumeBattery())
            {
                GameEvents.RaiseFeedbackMessage("No batteries");
                return false;
            }

            IsBlackout = false;
            LightTimer = lightTimerDuration;

            if (roomLights != null)
            {
                roomLights.SetLights(true);
            }

            SetAmbientEnabled(false);
            PlaySfx(restoreClip);

            GameEvents.RaiseLightsRestored();
            return true;
        }

        private bool TryConsumeBattery()
        {
            if (GameServices.Inventory != null)
            {
                return GameServices.Inventory.TryConsumeBattery();
            }

            if (mockBatteries > 0)
            {
                mockBatteries--;
                return true;
            }

            return false;
        }

        private void SetAmbientEnabled(bool active)
        {
            if (ambientSource == null)
            {
                return;
            }

            ambientPausedByPause = false;

            if (active)
            {
                ambientSource.loop = true;
                ambientSource.volume = ambientVolumeBlackout > 0f ? ambientVolumeBlackout : 0.45f;
                if (ambientSource.clip != null && !ambientSource.isPlaying)
                {
                    ambientSource.Play();
                }
            }
            else
            {
                ambientSource.volume = ambientVolumeLit;
                if (ambientSource.isPlaying)
                {
                    ambientSource.Stop();
                }
            }
        }

        private void PlaySfx(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }

        [ContextMenu("Test: Force Blackout")]
        private void ForceBlackout()
        {
            if (Application.isPlaying && !IsBlackout)
            {
                StartBlackout();
            }
        }

        private void OnGUI()
        {
            if (!showDebugOverlay)
            {
                return;
            }

            string batteries = GameServices.Inventory != null
                ? GameServices.Inventory.BatteryCount.ToString()
                : mockBatteries + " (mock)";

            GUI.Label(new Rect(10, 10, 400, 100),
                $"ElapsedTime: {ElapsedTime:F1}s  (Minute {ElapsedMinutes})\n" +
                $"LightTimer: {LightTimer:F1}\n" +
                $"IsBlackout: {IsBlackout}\n" +
                $"Batteries: {batteries}");
        }
    }
}
