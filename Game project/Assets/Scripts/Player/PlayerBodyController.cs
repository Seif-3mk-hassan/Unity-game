using LastLight.Core;
using LastLight.World;
using UnityEngine;

namespace LastLight.Player
{

    [DefaultExecutionOrder(50)]
    public class PlayerBodyController : MonoBehaviour
    {
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private Animator animator;
        [SerializeField] private RuntimeAnimatorController locomotionController;

        private Transform headBone;
        private Transform neckBone;
        private Transform ctrlHeadBone;
        private Transform ctrlNeckBone;
        private Renderer[] bodyRenderers;
        private bool renderersVisible = true;
        private bool isCurrentlyRunning = false;

        void Start()
        {
            if (playerMovement == null)
            {
                playerMovement = GetComponentInParent<PlayerMovement>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (animator != null && locomotionController != null)
            {
                animator.runtimeAnimatorController = locomotionController;
                animator.applyRootMotion = false;
            }

            if (animator != null)
            {
                headBone = FindChildRecursive(animator.transform, "Character1_Head");
                neckBone = FindChildRecursive(animator.transform, "Character1_Neck");
                ctrlHeadBone = FindChildRecursive(animator.transform, "Character1_Ctrl_Head");
                ctrlNeckBone = FindChildRecursive(animator.transform, "Character1_Ctrl_Neck");
                bodyRenderers = animator.GetComponentsInChildren<Renderer>(true);
            }
        }

        void Update()
        {
            bool shouldShow = !HideoutSpot.IsPlayerHidden;
            if (shouldShow != renderersVisible)
            {
                renderersVisible = shouldShow;
                SetRenderersVisible(shouldShow);
            }

            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            bool active = GameplayGate.IsGameplayActive && playerMovement != null && !HideoutSpot.IsPlayerHidden;
            isCurrentlyRunning = active && playerMovement.IsSprinting;
            bool walking = active && playerMovement.IsMoving && !isCurrentlyRunning;

            animator.SetBool("isWalking", walking);
            animator.SetBool("isRunning", isCurrentlyRunning);
        }

        void LateUpdate()
        {
            if (animator != null && animator.transform != transform)
            {
                Vector3 pos = animator.transform.localPosition;
                pos.z = isCurrentlyRunning ? -0.36f : -0.22f;
                animator.transform.localPosition = pos;
            }

            if (neckBone != null)
            {
                neckBone.localScale = Vector3.zero;
            }

            if (headBone != null)
            {
                headBone.localScale = Vector3.zero;
            }

            if (ctrlNeckBone != null)
            {
                ctrlNeckBone.localScale = Vector3.zero;
            }

            if (ctrlHeadBone != null)
            {
                ctrlHeadBone.localScale = Vector3.zero;
            }
        }

        void SetRenderersVisible(bool visible)
        {
            if (bodyRenderers == null)
            {
                return;
            }

            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] != null)
                {
                    bodyRenderers[i].enabled = visible;
                }
            }
        }

        static Transform FindChildRecursive(Transform root, string exactName)
        {
            if (root.name == exactName)
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), exactName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
