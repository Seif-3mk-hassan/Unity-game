using LastLight.Core;
using LastLight.World;
using UnityEngine;

namespace LastLight.Player
{

    public class PlayerMovement : MonoBehaviour
    {
        [Header("Movement References")]
        [SerializeField] private CharacterController controller;

        [Header("Walk & Sprint Speeds")]
        [SerializeField] private float lightSpeed = 3.0f;
        [SerializeField] private float blackoutSpeed = 2.5f;
        [SerializeField] private float sprintSpeedLit = 5.4f;
        [SerializeField] private float sprintSpeedBlackout = 4.6f;

        [Header("Stamina")]
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float staminaDrainPerSecond = 26f;
        [SerializeField] private float staminaRegenPerSecond = 18f;
        [SerializeField] private float regenDelay = 0.85f;
        [SerializeField] private float staminaRecoveryThreshold = 15f;

        private float stamina;
        private float regenCooldownTimer;
        private bool exhausted;

        public float StaminaNormalized => maxStamina > 0f ? Mathf.Clamp01(stamina / maxStamina) : 0f;
        public bool IsMoving { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsExhausted => exhausted;

        void Start()
        {
            if (controller == null)
            {
                controller = GetComponent<CharacterController>();
            }

            stamina = maxStamina;
            GameEvents.RaiseStaminaChanged(1f);
        }

        void Update()
        {
            if (!GameplayGate.IsGameplayActive || controller == null || HideoutSpot.IsPlayerHidden)
            {
                IsMoving = false;
                IsSprinting = false;
                return;
            }

            float x = Input.GetAxis("Horizontal");
            float z = Input.GetAxis("Vertical");

            Vector3 move = transform.right * x + transform.forward * z;
            if (move.sqrMagnitude > 1f)
            {
                move.Normalize();
            }

            IsMoving = move.sqrMagnitude > 0.01f;

            bool shiftHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            bool wantsSprint = shiftHeld && IsMoving && !exhausted && stamina > 0f;

            float previousStamina = stamina;
            if (wantsSprint)
            {
                IsSprinting = true;
                stamina = Mathf.Max(0f, stamina - staminaDrainPerSecond * Time.deltaTime);
                regenCooldownTimer = regenDelay;
                if (stamina <= 0f)
                {
                    exhausted = true;
                    IsSprinting = false;
                }
            }
            else
            {
                IsSprinting = false;
                if (regenCooldownTimer > 0f)
                {
                    regenCooldownTimer -= Time.deltaTime;
                }
                else if (stamina < maxStamina)
                {
                    stamina = Mathf.Min(maxStamina, stamina + staminaRegenPerSecond * Time.deltaTime);
                    if (exhausted && stamina >= staminaRecoveryThreshold)
                    {
                        exhausted = false;
                    }
                }
            }

            if (!Mathf.Approximately(previousStamina, stamina))
            {
                GameEvents.RaiseStaminaChanged(StaminaNormalized);
            }

            bool isBlackout = GameServices.Clock != null && GameServices.Clock.IsBlackout;
            float currentSpeed;
            if (IsSprinting)
            {
                currentSpeed = isBlackout ? sprintSpeedBlackout : sprintSpeedLit;
            }
            else
            {
                currentSpeed = isBlackout ? blackoutSpeed : lightSpeed;
            }

            Vector3 motion = move * currentSpeed;
            motion.y = -2f;

            controller.Move(motion * Time.deltaTime);
        }
    }
}
