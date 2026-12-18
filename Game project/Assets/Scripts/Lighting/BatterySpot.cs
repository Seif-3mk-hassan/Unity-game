using LastLight.Core;
using UnityEngine;

namespace LastLight.Lighting
{
    /// <summary>
    /// Physical Power Box / Battery Spot. During a blackout, the player must walk here
    /// and press F or E to insert a Battery and bring the room lights back on.
    /// </summary>
    public class BatterySpot : MonoBehaviour
    {
        public static bool IsPlayerNearAnySpot { get; private set; }

        [Header("Interaction")]
        [SerializeField] private float interactDistance = 2.5f;
        [SerializeField] private KeyCode interactKeyPrimary = KeyCode.F;
        [SerializeField] private KeyCode interactKeyAlt = KeyCode.E;

        [Header("Visual & Audio")]
        [SerializeField] private Light statusLight;
        [SerializeField] private AudioSource insertAudio;

        private Transform playerTransform;
        private GameClockManager clockManager;
        private bool wasInRange = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsPlayerNearAnySpot = false;
        }

        void Start()
        {
            if (insertAudio == null)
            {
                insertAudio = GetComponent<AudioSource>();
            }
        }

        void Update()
        {
            if (clockManager == null)
            {
                clockManager = FindFirstObjectByType<GameClockManager>();
            }

            if (playerTransform == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag(GameLayers.PlayerTag);
                if (playerObj != null)
                {
                    playerTransform = playerObj.transform;
                }
            }

            bool isBlackout = GameServices.Clock != null && GameServices.Clock.IsBlackout;
            if (statusLight != null)
            {
                statusLight.color = isBlackout ? new Color(1f, 0.2f, 0.15f) : new Color(0.2f, 0.9f, 0.35f);
            }

            if (!GameSessionState.IsGameplayActive || playerTransform == null)
            {
                ClearPromptIfNeeded();
                return;
            }

            float dist = Vector3.Distance(transform.position, playerTransform.position);
            bool inRange = dist <= interactDistance && isBlackout;

            if (inRange)
            {
                IsPlayerNearAnySpot = true;
                wasInRange = true;
                GameEvents.RaiseInteractPrompt("Press F or E to insert Battery", 1f);

                if (Input.GetKeyDown(interactKeyPrimary) || Input.GetKeyDown(interactKeyAlt))
                {
                    if (clockManager != null && clockManager.TryRestoreLightsFromSpot())
                    {
                        if (insertAudio != null && insertAudio.clip != null)
                        {
                            insertAudio.Play();
                        }
                        ClearPromptIfNeeded();
                    }
                }
            }
            else if (wasInRange)
            {
                ClearPromptIfNeeded();
            }
        }

        void OnDisable()
        {
            ClearPromptIfNeeded();
        }

        void ClearPromptIfNeeded()
        {
            if (wasInRange)
            {
                wasInRange = false;
                IsPlayerNearAnySpot = false;
                GameEvents.RaiseInteractPrompt("", 0f);
            }
        }
    }
}
