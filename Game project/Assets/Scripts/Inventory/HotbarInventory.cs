using System.Collections.Generic;
using LastLight.Core;
using UnityEngine;

namespace LastLight.Inventory
{

    public class HotbarInventory : MonoBehaviour, IInventoryService
    {
        [Header("Held Item Visuals (Children of Main Camera / HandSocket)")]
        [SerializeField] private GameObject handFlashlightObject;
        [SerializeField] private Light flashlightSpotLight;
        [SerializeField] private GameObject handBatteryObject;
        [SerializeField] private GameObject handClueObject;

        [Header("World Pickup / Drop References")]
        [SerializeField] private Transform dropOriginPlayer;
        [SerializeField] private WorldItem batteryPrefab;
        [SerializeField] private WorldItem keyCluePrefab;
        [SerializeField] private WorldItem decoyCluePrefab;
        [SerializeField] private LayerMask floorAndWallMask;

        [Header("Audio")]
        [SerializeField] private AudioSource clickAudio;
        [SerializeField] private AudioClip clickClip;
        [SerializeField] private AudioSource feedbackAudio;
        [SerializeField] private AudioClip pickupClip;
        [SerializeField] private AudioClip dropClip;
        [SerializeField] private AudioClip errorClip;

        [Header("Level Starting Items")]
        [SerializeField] private bool startWithFlashlightInSlot1 = true;
        [SerializeField] private bool startWithBatteryInSlot2 = true;

        private readonly InventorySlotData[] slots = new InventorySlotData[6];
        private int selectedIndex = 0;
        private bool isFlashlightOn = true;
        private float nextErrorSoundTime = 0f;

        public IReadOnlyList<InventorySlotData> Slots => slots;
        public int SelectedIndex => selectedIndex;

        public int KeyCluesCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i].IsOccupied && slots[i].Type == ItemType.KeyClue)
                    {
                        count += slots[i].EffectiveCount;
                    }
                }
                return count;
            }
        }

        public int RequiredKeyClues
        {
            get
            {
                if (LevelConfig.Active != null)
                {
                    return LevelConfig.Active.requiredKeyClues;
                }
                return 3;
            }
        }

        public int BatteryCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i].IsOccupied && slots[i].Type == ItemType.Battery)
                    {
                        count += slots[i].EffectiveCount;
                    }
                }
                return count;
            }
        }

        void Awake()
        {
            GameServices.Inventory = this;

            if (dropOriginPlayer == null)
            {
                dropOriginPlayer = transform;
            }

            if (floorAndWallMask.value == 0)
            {
                floorAndWallMask = LayerMask.GetMask(GameLayers.DefaultLayer, GameLayers.WallLayer);
            }

            if (clickAudio == null)
            {
                clickAudio = GetComponent<AudioSource>();
            }

            if (feedbackAudio == null)
            {
                feedbackAudio = clickAudio;
            }

            InitStartingSlots();
        }

        void Start()
        {
            UpdateHeldItemVisuals();
            GameEvents.RaiseInventoryChanged();
        }

        void OnDestroy()
        {
            if (ReferenceEquals(GameServices.Inventory, this))
            {
                GameServices.Inventory = null;
            }
        }

        void Update()
        {
            if (!GameplayGate.IsGameplayActive)
            {
                return;
            }

            HandleHotbarSelection();
            HandleFlashlightToggle();

            if (Input.GetKeyDown(KeyCode.Q))
            {
                TryDropSelected();
            }
        }

        void InitStartingSlots()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = InventorySlotData.Empty;
            }

            if (startWithFlashlightInSlot1)
            {
                slots[0] = new InventorySlotData
                {
                    IsOccupied = true,
                    Type = ItemType.Flashlight,
                    ItemId = "flashlight",
                    DisplayTitle = "Flashlight",
                    ClueDetailText = "Detective flashlight (Left Click to toggle).",
                    Count = 1
                };
            }

            if (startWithBatteryInSlot2)
            {
                slots[1] = new InventorySlotData
                {
                    IsOccupied = true,
                    Type = ItemType.Battery,
                    ItemId = "starting-battery",
                    DisplayTitle = "Battery",
                    ClueDetailText = "Insert at a Power Box (F or E) during a blackout.",
                    Count = 1
                };
            }

            selectedIndex = 0;
            isFlashlightOn = true;
        }

        void HandleHotbarSelection()
        {
            int newIndex = selectedIndex;

            if (Input.GetKeyDown(KeyCode.Alpha1)) newIndex = 0;
            else if (Input.GetKeyDown(KeyCode.Alpha2)) newIndex = 1;
            else if (Input.GetKeyDown(KeyCode.Alpha3)) newIndex = 2;
            else if (Input.GetKeyDown(KeyCode.Alpha4)) newIndex = 3;
            else if (Input.GetKeyDown(KeyCode.Alpha5)) newIndex = 4;
            else if (Input.GetKeyDown(KeyCode.Alpha6)) newIndex = 5;

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll > 0.01f)
            {
                newIndex = (selectedIndex - 1 + slots.Length) % slots.Length;
            }
            else if (scroll < -0.01f)
            {
                newIndex = (selectedIndex + 1) % slots.Length;
            }

            if (newIndex != selectedIndex)
            {
                SelectSlot(newIndex);
            }
        }

        void HandleFlashlightToggle()
        {
            InventorySlotData current = slots[selectedIndex];
            if (!current.IsOccupied || current.Type != ItemType.Flashlight)
            {
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                isFlashlightOn = !isFlashlightOn;
                UpdateHeldItemVisuals();
                PlayClick();
            }
        }

        public void SelectSlot(int index)
        {
            if (index < 0 || index >= slots.Length)
            {
                return;
            }

            selectedIndex = index;
            UpdateHeldItemVisuals();
            PlayClick();
            GameEvents.RaiseInventoryChanged();
        }

        void PlayClick()
        {
            if (clickAudio != null && clickClip != null)
            {
                clickAudio.PlayOneShot(clickClip);
            }
        }

        void PlayFeedback(AudioClip clip)
        {
            if (feedbackAudio != null && clip != null)
            {
                feedbackAudio.PlayOneShot(clip);
            }
        }

        void UpdateHeldItemVisuals()
        {
            InventorySlotData current = slots[selectedIndex];
            bool holdingFlashlight = current.IsOccupied && current.Type == ItemType.Flashlight;
            bool holdingBattery = current.IsOccupied && current.Type == ItemType.Battery;
            bool holdingClue = current.IsOccupied && (current.Type == ItemType.KeyClue || current.Type == ItemType.DecoyClue);

            if (handFlashlightObject != null)
            {
                handFlashlightObject.SetActive(holdingFlashlight);
            }

            if (flashlightSpotLight != null)
            {
                flashlightSpotLight.enabled = holdingFlashlight && isFlashlightOn;
            }

            if (handBatteryObject != null)
            {
                handBatteryObject.SetActive(holdingBattery);
            }

            if (handClueObject != null)
            {
                handClueObject.SetActive(holdingClue);
            }
        }

        private static bool CanStackWith(InventorySlotData slot, IWorldItem item, string resolvedTitle)
        {
            if (slot.IsEmpty || item == null || slot.EffectiveCount >= 64)
            {
                return false;
            }

            if (slot.Type == ItemType.Flashlight || item.Type == ItemType.Flashlight)
            {
                return false;
            }

            if (slot.Type == ItemType.Battery && item.Type == ItemType.Battery)
            {
                return true;
            }

            return slot.Type == item.Type && slot.DisplayTitle == resolvedTitle;
        }

        public bool TryPickUp(IWorldItem item)
        {
            if (!GameplayGate.IsGameplayActive || item == null || item.IsCollected)
            {
                return false;
            }

            string title = string.IsNullOrEmpty(item.DisplayTitle) ? item.Type.ToString() : item.DisplayTitle;

            for (int i = 0; i < slots.Length; i++)
            {
                if (!CanStackWith(slots[i], item, title))
                {
                    continue;
                }

                InventorySlotData updated = slots[i];
                updated.Count = updated.EffectiveCount + 1;
                slots[i] = updated;

                if (item is WorldItem worldItem)
                {
                    worldItem.Collect();
                }

                PlayFeedback(pickupClip);
                UpdateHeldItemVisuals();
                GameEvents.RaiseInventoryChanged();
                GameEvents.RaiseFeedbackMessage("Collected " + title + " (x" + updated.Count + ")");
                return true;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty)
                {
                    continue;
                }

                slots[i] = new InventorySlotData
                {
                    IsOccupied = true,
                    Type = item.Type,
                    ItemId = item.ItemId,
                    DisplayTitle = title,
                    ClueDetailText = item.ClueDetailText,
                    Count = 1
                };

                if (item is WorldItem worldItem)
                {
                    worldItem.Collect();
                }

                PlayFeedback(pickupClip);
                UpdateHeldItemVisuals();
                GameEvents.RaiseInventoryChanged();
                GameEvents.RaiseFeedbackMessage("Collected " + title);
                return true;
            }

            GameEvents.RaiseFeedbackMessage("Inventory full (Press Q to drop an item)");
            if (Time.unscaledTime >= nextErrorSoundTime)
            {
                PlayFeedback(errorClip);
                nextErrorSoundTime = Time.unscaledTime + 0.75f;
            }
            return false;
        }

        public bool TryConsumeBattery()
        {
            if (!GameplayGate.IsGameplayActive)
            {
                return false;
            }

            if (slots[selectedIndex].IsOccupied && slots[selectedIndex].Type == ItemType.Battery)
            {
                DecrementSlotCount(selectedIndex);
                return true;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].IsOccupied && slots[i].Type == ItemType.Battery)
                {
                    DecrementSlotCount(i);
                    return true;
                }
            }

            return false;
        }

        private void DecrementSlotCount(int index)
        {
            int nextCount = slots[index].EffectiveCount - 1;
            if (nextCount <= 0)
            {
                slots[index] = InventorySlotData.Empty;
            }
            else
            {
                InventorySlotData updated = slots[index];
                updated.Count = nextCount;
                slots[index] = updated;
            }

            UpdateHeldItemVisuals();
            GameEvents.RaiseInventoryChanged();
        }

        public bool TryDropSelected()
        {
            return TryDropSlot(selectedIndex, false);
        }

        public bool TryDropSlot(int slotIndex, bool ignoreGameplayGate = false)
        {
            if ((!ignoreGameplayGate && !GameplayGate.IsGameplayActive) ||
                slotIndex < 0 || slotIndex >= slots.Length || slots[slotIndex].IsEmpty)
            {
                return false;
            }

            InventorySlotData data = slots[slotIndex];
            if (data.Type == ItemType.Flashlight)
            {
                GameEvents.RaiseFeedbackMessage("Cannot drop your Flashlight");
                if (Time.unscaledTime >= nextErrorSoundTime)
                {
                    PlayFeedback(errorClip);
                    nextErrorSoundTime = Time.unscaledTime + 0.75f;
                }
                return false;
            }

            WorldItem prefab = data.Type == ItemType.Battery ? batteryPrefab :
                data.Type == ItemType.KeyClue ? keyCluePrefab : decoyCluePrefab;
            if (prefab == null)
            {
                GameEvents.RaiseFeedbackMessage("Cannot drop item (missing pickup prefab)");
                return false;
            }

            Transform origin = dropOriginPlayer != null ? dropOriginPlayer : transform;
            if (!TryFindDropPosition(origin, out Vector3 dropPosition))
            {
                GameEvents.RaiseFeedbackMessage("No clear floor spot to drop item");
                return false;
            }

            WorldItem dropped = Instantiate(prefab, dropPosition, Quaternion.identity);
            dropped.SetData(new ItemData(data.Type, data.ItemId, data.DisplayTitle, data.ClueDetailText));

            int remaining = data.EffectiveCount - 1;
            if (remaining <= 0)
            {
                slots[slotIndex] = InventorySlotData.Empty;
            }
            else
            {
                InventorySlotData updated = data;
                updated.Count = remaining;
                slots[slotIndex] = updated;
            }

            UpdateHeldItemVisuals();
            PlayFeedback(dropClip);
            GameEvents.RaiseInventoryChanged();
            GameEvents.RaiseFeedbackMessage("Dropped " + data.DisplayTitle + (remaining > 0 ? " (" + remaining + " left)" : ""));
            return true;
        }

        private bool TryFindDropPosition(Transform origin, out Vector3 dropPosition)
        {
            Vector3 forward = Vector3.ProjectOnPlane(origin.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.01f)
            {
                forward = Vector3.forward;
            }

            Vector3 right = Vector3.ProjectOnPlane(origin.right, Vector3.up).normalized;
            Vector3[] offsets =
            {
                forward * 0.85f,
                forward * 0.50f,
                (forward * 0.55f + right * 0.45f),
                (forward * 0.55f - right * 0.45f),
                forward * 0.15f,
                Vector3.zero
            };

            Vector3 chest = origin.position + Vector3.up;
            int wallOnlyMask = GameLayers.WallMask;
            int itemBlockMask = GameLayers.InteractableMask;

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 offset = offsets[i];
                float dist = offset.magnitude;
                if (dist > 0.25f &&
                    Physics.SphereCast(chest, 0.20f, offset.normalized, out _, dist, wallOnlyMask, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                Vector3 aboveFloor = origin.position + offset + Vector3.up * 1.2f;
                if (!Physics.Raycast(aboveFloor, Vector3.down, out RaycastHit floorHit, 3.0f, floorAndWallMask, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                if (floorHit.normal.y < 0.85f)
                {
                    continue;
                }

                if (dist > 0.1f && Physics.CheckBox(floorHit.point + Vector3.up * 0.18f, new Vector3(0.18f, 0.12f, 0.18f),
                    Quaternion.identity, itemBlockMask, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                dropPosition = floorHit.point + Vector3.up * 0.01f;
                return true;
            }

            dropPosition = origin.position + forward * 0.35f;
            dropPosition.y = origin.position.y + 0.01f;
            return true;
        }
    }
}
