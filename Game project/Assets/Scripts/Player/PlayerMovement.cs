using LastLight.Core;
using UnityEngine;

namespace LastLight.Player
{
    // Based on Lab 2 (CharacterController, Input.GetAxis Horizontal/Vertical, controller.Move).
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Movement References")]
        [SerializeField] private CharacterController controller;

        [Header("Homeplay 3 v1.1 Speeds")]
        [SerializeField] private float lightSpeed = 3.0f;
        [SerializeField] private float blackoutSpeed = 2.5f;

        void Start()
        {
            if (controller == null)
            {
                controller = GetComponent<CharacterController>();
            }
        }

        void Update()
        {
            if (!GameSessionState.IsGameplayActive || controller == null)
            {
                return;
            }

            float x = Input.GetAxis("Horizontal");
            float z = Input.GetAxis("Vertical");

            Vector3 move = transform.right * x + transform.forward * z;
            if (move.sqrMagnitude > 1f)
            {
                move.Normalize();
            }

            bool isBlackout = GameServices.Clock != null && GameServices.Clock.IsBlackout;
            float currentSpeed = isBlackout ? blackoutSpeed : lightSpeed;

            Vector3 motion = move * currentSpeed;
            motion.y = -2f; // keep grounded on Y = 0

            controller.Move(motion * Time.deltaTime);
        }
    }
}
