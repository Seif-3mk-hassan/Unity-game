using LastLight.Core;
using LastLight.Lighting;
using LastLight.World;
using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float interactionDistance = 2.8f;
    [SerializeField] private float aimAssistRadius = 0.16f;
    [SerializeField] private float holdDuration = 0.45f;

    private IWorldItem targetItem;
    private ReadableNote targetNote;
    private HideoutSpot targetHideout;
    private float heldTime;
    private bool completed;
    private bool wasShowingPrompt;

    private void Awake()
    {
        if (cameraTransform == null)
        {
            Camera playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera != null)
            {
                cameraTransform = playerCamera.transform;
            }
        }
    }

    private void Update()
    {
        if (!GameplayGate.IsGameplayActive || cameraTransform == null || HideoutSpot.IsPlayerHidden ||
            Time.frameCount <= HideoutSpot.LastExitFrame + 1)
        {
            ResetInteraction();
            return;
        }

        if (Input.GetKeyUp(KeyCode.E))
        {
            completed = false;
        }

        IWorldItem foundItem = null;
        ReadableNote foundNote = null;
        HideoutSpot foundHideout = null;

        if (TryFindInteractableHit(out RaycastHit hit))
        {
            foundItem = hit.collider.GetComponentInParent<IWorldItem>();
            if (foundItem != null && foundItem.IsCollected)
            {
                foundItem = null;
            }

            if (foundItem == null)
            {
                foundNote = hit.collider.GetComponentInParent<ReadableNote>();
            }

            if (foundItem == null && foundNote == null)
            {
                foundHideout = hit.collider.GetComponentInParent<HideoutSpot>();
            }
        }

        if (foundItem != targetItem || foundNote != targetNote || foundHideout != targetHideout)
        {
            targetItem = foundItem;
            targetNote = foundNote;
            targetHideout = foundHideout;
            heldTime = 0f;
            completed = false;
        }

        if (targetItem != null)
        {
            HandleItemHold();
            return;
        }

        if (targetNote != null)
        {
            wasShowingPrompt = true;
            GameEvents.RaiseInteractPrompt("Press [E] to read: " + targetNote.NoteTitle, 1f);
            if (Input.GetKeyDown(KeyCode.E))
            {
                targetNote.OpenNote();
            }
            return;
        }

        if (targetHideout != null)
        {
            wasShowingPrompt = true;
            GameEvents.RaiseInteractPrompt("Press [E] or [F] to Hide in " + targetHideout.HideoutName, 1f);
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F))
            {
                targetHideout.ToggleHide(gameObject);
            }
            return;
        }

        heldTime = 0f;
        if (wasShowingPrompt)
        {
            wasShowingPrompt = false;
            if (!BatterySpot.IsPlayerNearAnySpot)
            {
                GameEvents.RaiseInteractPrompt("", 0f);
            }
        }
    }

    private bool TryFindInteractableHit(out RaycastHit bestHit)
    {
        int mask = GameLayers.PickupRaycastMask;

        if (Physics.Raycast(
            cameraTransform.position,
            cameraTransform.forward,
            out bestHit,
            interactionDistance,
            mask,
            QueryTriggerInteraction.Ignore))
        {
            if (bestHit.collider.GetComponentInParent<IWorldItem>() != null ||
                bestHit.collider.GetComponentInParent<ReadableNote>() != null ||
                bestHit.collider.GetComponentInParent<HideoutSpot>() != null)
            {
                return true;
            }
        }

        if (Physics.SphereCast(
            cameraTransform.position,
            aimAssistRadius,
            cameraTransform.forward,
            out RaycastHit sphereHit,
            interactionDistance,
            GameLayers.InteractableMask,
            QueryTriggerInteraction.Ignore))
        {
            Vector3 toTarget = sphereHit.point - cameraTransform.position;
            if (!Physics.Raycast(
                cameraTransform.position,
                toTarget.normalized,
                out RaycastHit wallCheck,
                toTarget.magnitude,
                GameLayers.WallMask,
                QueryTriggerInteraction.Ignore))
            {
                bestHit = sphereHit;
                return true;
            }
        }

        return false;
    }

    private void HandleItemHold()
    {
        if (Input.GetKey(KeyCode.E) && !completed)
        {
            heldTime += Time.deltaTime;
        }
        else if (!Input.GetKey(KeyCode.E))
        {
            heldTime = 0f;
        }

        float progress = Mathf.Clamp01(heldTime / Mathf.Max(holdDuration, 0.01f));
        string itemName = string.IsNullOrEmpty(targetItem.DisplayTitle) ? targetItem.Type.ToString() : targetItem.DisplayTitle;
        wasShowingPrompt = true;
        GameEvents.RaiseInteractPrompt("Hold [E] to pick up " + itemName, progress);

        if (progress >= 1f && !completed)
        {
            completed = true;
            heldTime = 0f;

            if (GameServices.Inventory != null)
            {
                if (GameServices.Inventory.TryPickUp(targetItem))
                {
                    wasShowingPrompt = false;
                    GameEvents.RaiseInteractPrompt("", 0f);
                }
            }
            else
            {
                Debug.LogWarning("[PlayerInteraction] Inventory service is not registered.");
            }
        }
    }

    private void OnDisable()
    {
        ResetInteraction();
    }

    private void ResetInteraction()
    {
        targetItem = null;
        targetNote = null;
        targetHideout = null;
        heldTime = 0f;
        completed = false;
        if (wasShowingPrompt)
        {
            wasShowingPrompt = false;
            if (!BatterySpot.IsPlayerNearAnySpot && !HideoutSpot.IsPlayerHidden)
            {
                GameEvents.RaiseInteractPrompt("", 0f);
            }
        }
    }
}
