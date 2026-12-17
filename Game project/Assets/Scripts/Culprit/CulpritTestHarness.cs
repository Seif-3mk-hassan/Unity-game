using LastLight.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LastLight.Culprit
{
    // Standalone Test_M4 harness built using Lab 2 (CharacterController movement),
    // Lab 4 (Debug.Log + SceneManager.LoadScene), and Lab 5 (Canvas + UI Text).
    public class CulpritTestHarness : MonoBehaviour, IClockService
    {
        [Header("Scene References")]
        [SerializeField] private CulpritAI culpritAI;
        [SerializeField] private CulpritAudio culpritAudio;
        [SerializeField] private CharacterController dummyPlayerController;

        [Header("Canvas UI (Lab 5 Text)")]
        [SerializeField] private Text statusText;

        [Header("Mock Clock & Player Speed")]
        [Range(0, 6)]
        [SerializeField] private int mockElapsedMinutes = 0;
        [SerializeField] private float dummyLightSpeed = 3.0f;
        [SerializeField] private float dummyDarkSpeed = 2.5f;

        private bool isBlackout = false;
        private int caughtCount = 0;
        private float mockLightTimer = 60f;
        private bool registeredClock = false;

        public float ElapsedTime
        {
            get { return mockElapsedMinutes * 60f; }
        }

        public int ElapsedMinutes
        {
            get { return mockElapsedMinutes; }
        }

        public float LightTimer
        {
            get { return mockLightTimer; }
        }

        public bool IsBlackout
        {
            get { return isBlackout; }
        }

        void OnEnable()
        {
            GameEvents.OnPlayerCaught += HandlePlayerCaught;

            if (GameServices.Clock == null)
            {
                GameServices.Clock = this;
                registeredClock = true;
            }
        }

        void OnDisable()
        {
            GameEvents.OnPlayerCaught -= HandlePlayerCaught;

            if (registeredClock && GameServices.Clock == (IClockService)this)
            {
                GameServices.Clock = null;
                registeredClock = false;
            }
        }

        void Start()
        {
            GameSessionState.PrepareForSceneLoad(false);
            UpdateStatusUI();
        }

        void Update()
        {
            CheckTestKeys();
            MoveDummyPlayer();
            UpdateStatusUI();
        }

        void CheckTestKeys()
        {
            if (Input.GetKeyDown(KeyCode.K))
            {
                if (!isBlackout)
                {
                    isBlackout = true;
                    mockLightTimer = 0f;
                    GameEvents.RaiseBlackoutStarted();
                    Debug.Log("Blackout started (K pressed)");
                }
                else
                {
                    isBlackout = false;
                    mockLightTimer = 60f;
                    GameEvents.RaiseLightsRestored();
                    Debug.Log("Lights restored (K pressed)");
                }
            }

            if (Input.GetKeyDown(KeyCode.Alpha0)) mockElapsedMinutes = 0;
            if (Input.GetKeyDown(KeyCode.Alpha1)) mockElapsedMinutes = 1;
            if (Input.GetKeyDown(KeyCode.Alpha2)) mockElapsedMinutes = 2;
            if (Input.GetKeyDown(KeyCode.Alpha3)) mockElapsedMinutes = 3;
            if (Input.GetKeyDown(KeyCode.Alpha4)) mockElapsedMinutes = 4;
            if (Input.GetKeyDown(KeyCode.Alpha5)) mockElapsedMinutes = 5;
            if (Input.GetKeyDown(KeyCode.Alpha6)) mockElapsedMinutes = 6;

            if (Input.GetKeyDown(KeyCode.R))
            {
                GameSessionState.PrepareForSceneLoad(false);
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        void MoveDummyPlayer()
        {
            if (dummyPlayerController == null || !GameSessionState.IsGameplayActive)
            {
                return;
            }

            float x = Input.GetAxis("Horizontal");
            float z = Input.GetAxis("Vertical");
            Vector3 move = dummyPlayerController.transform.right * x + dummyPlayerController.transform.forward * z;

            float speed = isBlackout ? dummyDarkSpeed : dummyLightSpeed;
            dummyPlayerController.Move(move * speed * Time.deltaTime);
        }

        void HandlePlayerCaught()
        {
            caughtCount++;
            GameSessionState.SetState(GameState.GameOver);
            Debug.Log("Player caught! Caught count: " + caughtCount);
            UpdateStatusUI();
        }

        void UpdateStatusUI()
        {
            if (statusText == null)
            {
                return;
            }

            string modeLabel = "Idle";
            float dist = 0f;
            float speed = 0f;
            bool sees = false;
            float lostTimer = 0f;

            if (culpritAI != null)
            {
                if (!culpritAI.isHunting)
                {
                    modeLabel = "Idle";
                }
                else if (culpritAI.isChasingPlayer)
                {
                    modeLabel = "CHASING (Run)";
                }
                else
                {
                    modeLabel = "Searching (Walk)";
                }

                dist = culpritAI.currentDistanceToPlayer;
                speed = culpritAI.currentSpeed;
                sees = culpritAI.canSeePlayer;
                lostTimer = culpritAI.lostSightTimer;
            }

            float vol = 0f;
            float interval = 0f;
            if (culpritAudio != null)
            {
                vol = culpritAudio.currentVolume;
                interval = culpritAudio.currentInterval;
            }

            statusText.text =
                "Mode: " + modeLabel + " | Sees Player: " + sees + " | Lost: " + lostTimer.ToString("F1") + "/4.0 s | Caught: " + caughtCount + "\n" +
                "Minute [0-6]: " + mockElapsedMinutes + " | Speed: " + speed.ToString("F2") + " | Dist: " + dist.ToString("F2") + " m\n" +
                "Audio Vol: " + vol.ToString("F2") + " | Interval: " + interval.ToString("F2") + " s\n" +
                "[K] Blackout/Restore | [0-6] Minute | [WASD] Hide behind Wall | [R] Reload";
        }
    }
}
