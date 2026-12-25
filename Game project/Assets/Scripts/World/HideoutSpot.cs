using LastLight.Core;
using UnityEngine;

namespace LastLight.World
{

    public class HideoutSpot : MonoBehaviour
    {
        public static bool IsPlayerHidden { get; private set; }
        public static HideoutSpot ActiveHideout { get; private set; }
        public static int LastExitFrame { get; private set; } = -10;

        [Header("Hideout Info")]
        [SerializeField] private string hideoutName = "Cabinet Hideout";
        [SerializeField] private Vector3 localHideOffset = new Vector3(0f, 0f, 0f);
        [SerializeField] private Vector3 localExitOffset = new Vector3(0f, 0f, 1.35f);
        [SerializeField] private Light[] lightsToDisableWhileHidden;

        private Transform playerTransform;
        private CharacterController playerController;
        private Light flashlightBeam;
        private int hiddenFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsPlayerHidden = false;
            ActiveHideout = null;
            LastExitFrame = -10;
        }

        public string HideoutName => hideoutName;

        private void Update()
        {
            if (ActiveHideout != this || !IsPlayerHidden || !GameplayGate.IsGameplayActive)
            {
                return;
            }

            GameEvents.RaiseInteractPrompt("HIDDEN (" + hideoutName + ") — Press E or F to Exit", 1f);

            if (Time.frameCount > hiddenFrame && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F)))
            {
                ExitHideout();
            }
        }

        public void ToggleHide(GameObject playerObj)
        {
            if (IsPlayerHidden)
            {
                if (ActiveHideout == this)
                {
                    ExitHideout();
                }
                return;
            }

            EnterHideout(playerObj);
        }

        private void EnterHideout(GameObject playerObj)
        {
            if (playerObj == null)
            {
                playerObj = GameObject.FindGameObjectWithTag(GameLayers.PlayerTag);
            }
            if (playerObj == null)
            {
                return;
            }

            playerTransform = playerObj.transform;
            playerController = playerObj.GetComponent<CharacterController>();

            if (flashlightBeam == null)
            {
                Transform beamTr = playerTransform.Find("Main Camera/FlashlightBeam");
                if (beamTr != null)
                {
                    flashlightBeam = beamTr.GetComponent<Light>();
                }
            }

            if (flashlightBeam != null)
            {
                flashlightBeam.enabled = false;
            }

            if (lightsToDisableWhileHidden != null)
            {
                for (int i = 0; i < lightsToDisableWhileHidden.Length; i++)
                {
                    if (lightsToDisableWhileHidden[i] != null)
                    {
                        lightsToDisableWhileHidden[i].enabled = false;
                    }
                }
            }

            if (playerController != null)
            {
                playerController.enabled = false;
            }

            Vector3 hidePos = transform.TransformPoint(localHideOffset);
            hidePos.y = transform.position.y;
            playerTransform.position = hidePos;
            playerTransform.rotation = Quaternion.LookRotation(transform.TransformDirection(localExitOffset.normalized), Vector3.up);
            Physics.SyncTransforms();

            IsPlayerHidden = true;
            hiddenFrame = Time.frameCount;
            ActiveHideout = this;
            GameEvents.RaiseFeedbackMessage("Hidden inside " + hideoutName + " (Press E or F to exit)");
        }

        public void ExitHideout()
        {
            if (ActiveHideout != this)
            {
                return;
            }

            if (playerTransform != null)
            {
                Vector3 exitPos = transform.TransformPoint(localExitOffset);
                exitPos.y = transform.position.y;
                playerTransform.position = exitPos;
                Physics.SyncTransforms();
            }

            if (playerController != null)
            {
                playerController.enabled = true;
            }

            LastExitFrame = Time.frameCount;
            IsPlayerHidden = false;
            ActiveHideout = null;
            GameEvents.RaiseInteractPrompt("", 0f);
        }

        private void OnDisable()
        {
            if (ActiveHideout == this && IsPlayerHidden)
            {
                ExitHideout();
            }
        }
    }
}
