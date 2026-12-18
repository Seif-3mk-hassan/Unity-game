using UnityEngine;
using LastLight.Core;

namespace LastLight.Lighting
{
    /// <summary>
    /// M3 - Owns the two clocks and the blackout loop.
    ///  - ElapsedTime : total play time, keeps running during blackouts, never reset by batteries.
    ///  - LightTimer  : counts 60 -> 0 only while lights are ON. At 0 the blackout starts.
    /// During a blackout, pressing F spends one battery (from M5's inventory) and restores lights.
    /// Other members read this through GameServices.Clock (IClockService).
    /// </summary>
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
        [Range(0f, 1f)] [SerializeField] private float ambientVolumeLit = 0.5f;
        [Range(0f, 1f)] [SerializeField] private float ambientVolumeBlackout = 0.1f;
        [SerializeField] private AudioClip blackoutClip;
        [SerializeField] private AudioClip restoreClip;

        [Header("Input")]
        [SerializeField] private KeyCode batteryKey = KeyCode.F;
        [SerializeField] private bool requireBatterySpot = true;

        [Header("Testing only")]
        [Tooltip("Used ONLY when no real inventory (GameServices.Inventory) exists, e.g. in Test_M3.")]
        [SerializeField] private int mockBatteries = 2;
        [SerializeField] private bool showDebugOverlay = false;

        public float ElapsedTime { get; private set; }
        public int ElapsedMinutes => Mathf.FloorToInt(ElapsedTime / 60f);
        public float LightTimer { get; private set; }
        public bool IsBlackout { get; private set; }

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
                ambientSource.volume = ambientVolumeLit;
                if (ambientSource.clip != null && !ambientSource.isPlaying)
                {
                    ambientSource.Play();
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
                return;
            }

            // Clock 1: total time. Runs in light AND dark.
            ElapsedTime += Time.deltaTime;

            if (!IsBlackout)
            {
                // Clock 2: light countdown. Only while lights are on.
                LightTimer = Mathf.Max(0f, LightTimer - Time.deltaTime);

                if (LightTimer <= 0f)
                {
                    StartBlackout();
                }
            }
            else if (!requireBatterySpot && Input.GetKeyDown(batteryKey))
            {
                // Direct F only works when spots are not required; otherwise BatterySpot handles F/E.
                TryRestoreLights();
            }
            else if (requireBatterySpot && Input.GetKeyDown(batteryKey))
            {
                // Feedback is handled unless standing at a BatterySpot; let BatterySpot run first if present.
                if (!BatterySpot.IsPlayerNearAnySpot)
                {
                    GameEvents.RaiseFeedbackMessage("Find a Power Box to insert a Battery!");
                }
            }
        }

        private void StartBlackout()
        {
            if (IsBlackout)
            {
                return; // runs once per cycle
            }

            LightTimer = 0f;
            IsBlackout = true;

            if (roomLights != null)
            {
                roomLights.SetLights(false);
            }

            SetAmbient(ambientVolumeBlackout);
            PlaySfx(blackoutClip);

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
            LightTimer = lightTimerDuration; // lights return until next countdown finishes
            // ElapsedTime is intentionally untouched.

            if (roomLights != null)
            {
                roomLights.SetLights(true);
            }

            SetAmbient(ambientVolumeLit);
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

            // Test_M3 fallback so the loop can be tested before M5's inventory exists.
            if (mockBatteries > 0)
            {
                mockBatteries--;
                return true;
            }

            return false;
        }

        private void SetAmbient(float volume)
        {
            if (ambientSource != null)
            {
                ambientSource.volume = volume;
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
