using LastLight.Core;
using UnityEngine;

namespace LastLight.Player
{
    // Based on Lab 2 (MouseLook: Mouse X, Mouse Y, Mathf.Clamp(-90, 90), CursorLockMode.Locked).
    public class MouseLook : MonoBehaviour
    {
        [Header("Mouse Look Settings (Lab 2)")]
        [SerializeField] private float mouseSensitivity = 180f;
        [SerializeField] private Transform playerBody;

        private float xRotation = 0f;

        void Start()
        {
            if (playerBody == null && transform.parent != null)
            {
                playerBody = transform.parent;
            }

            if (GameSessionState.IsGameplayActive)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void Update()
        {
            if (!GameSessionState.IsGameplayActive)
            {
                return;
            }

            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -90f, 90f);

            transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

            if (playerBody != null)
            {
                playerBody.Rotate(Vector3.up * mouseX);
            }
        }
    }
}
