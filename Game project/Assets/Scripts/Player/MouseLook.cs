using LastLight.Core;
using UnityEngine;

namespace LastLight.Player
{

    public class MouseLook : MonoBehaviour
    {
        [Header("Mouse Look Settings")]
        [SerializeField] private float mouseSensitivity = 180f;
        [SerializeField] private Transform playerBody;

        private float xRotation = 0f;
        private Camera attachedCamera;

        void Start()
        {
            GameSettings.EnsureLoaded();
            attachedCamera = GetComponent<Camera>();
            ApplyCameraSettings();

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

        void OnEnable()
        {
            GameSettings.OnSettingsChanged += ApplyCameraSettings;
        }

        void OnDisable()
        {
            GameSettings.OnSettingsChanged -= ApplyCameraSettings;
        }

        void ApplyCameraSettings()
        {
            mouseSensitivity = GameSettings.MouseSensitivity;
            if (attachedCamera != null)
            {
                attachedCamera.fieldOfView = GameSettings.FieldOfView;
            }
        }

        void Update()
        {
            if (!GameSessionState.IsGameplayActive)
            {
                return;
            }

            float sensitivity = GameSettings.MouseSensitivity;
            float mouseX = Input.GetAxis("Mouse X") * sensitivity * Time.deltaTime;
            float mouseY = Input.GetAxis("Mouse Y") * sensitivity * Time.deltaTime;
            float yDelta = GameSettings.InvertY ? mouseY : -mouseY;

            xRotation += yDelta;
            xRotation = Mathf.Clamp(xRotation, -90f, 90f);

            transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

            if (playerBody != null)
            {
                playerBody.Rotate(Vector3.up * mouseX);
            }
        }
    }
}
