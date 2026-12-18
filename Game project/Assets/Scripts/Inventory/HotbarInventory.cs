using System.Collections.Generic;
using LastLight.Core;
using UnityEngine;

namespace LastLight.Inventory
{
    // Minecraft-style 1-6 + Mouse ScrollWheel hotbar implementing IInventoryService,
    // equipping the held Flashlight (3D model + SpotLight) or item in hand with click SFX.
    public class HotbarInventory : MonoBehaviour, IInventoryService
    {
        [Header("Held Item Visuals (Children of Main Camera / HandSocket)")]
        [SerializeField] private GameObject handFlashlightObject;
        [SerializeField] private Light flashlightSpotLight;
        [SerializeField] private GameObject handBatteryObject;
        [SerializeField] private GameObject handClueObject;

        [Header("Audio (Click on Slot Switch / Flashlight Toggle)")]
        [SerializeField] private AudioSource clickAudio;
        [SerializeField] private AudioClip clickClip;

        [Header("Level Starting Items")]
        [SerializeField] private bool startWithFlashlightInSlot1 = true;
        [SerializeField] private bool startWithBatteryInSlot2 = true;

        private readonly InventorySlotData[] slots = new InventorySlotData[6];
        private int selectedIndex = 0;
        private bool isFlashlightOn = true;

        public IReadOnlyList<InventorySlotData> Slots
        {
            get { return slots; }
        }

        public int SelectedIndex
        {
            get { return selectedIndex; }
        }

        public int KeyCluesCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i].IsOccupied && slots[i].Type == ItemType.KeyClue)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public int RequiredKeyClues
        {
            get
            {
                return LevelConfig.Active != null ? LevelConfig.Active.requiredKeyClues : 3;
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
                        count++;
                    }
                }
                return count;
            }
        }

        void Awake()
        {
            if (GameServices.Inventory == null)
            {
                GameServices.Inventory = this;
            }

            if (clickAudio != null && clickClip != null)
            {
                clickAudio.clip = clickClip;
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
            if (!GameSessionState.IsGameplayActive)
            {
                return;
            }

            HandleHotbarSelection();
            HandleFlashlightToggle();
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
                    ClueDetailText = "Detective flashlight (Left Click to toggle)."
                };
            }

            if (startWithBatteryInSlot2)
            {
                slots[1] = new InventorySlotData
                {
                    IsOccupied = true,
                    Type = ItemType.Battery,
                    ItemId = "battery_start",
                    DisplayTitle = "Battery",
                    ClueDetailText = "Insert at a Power Box (F or E) during blackout."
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
            if (clickAudio == null)
            {
                return;
            }

            if (clickClip != null)
            {
                clickAudio.clip = clickClip;
            }

            if (clickAudio.clip != null)
            {
                clickAudio.Play();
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

        public bool TryPickUp(IWorldItem item)
        {
            if (item == null || item.IsCollected)
            {
                return false;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].IsEmpty)
                {
                    slots[i] = new InventorySlotData
                    {
                        IsOccupied = true,
                        Type = item.Type,
                        ItemId = item.ItemId,
                        DisplayTitle = item.DisplayTitle,
                        ClueDetailText = item.ClueDetailText
                    };
                    UpdateHeldItemVisuals();
                    GameEvents.RaiseInventoryChanged();
                    return true;
                }
            }

            GameEvents.RaiseFeedbackMessage("Inventory full");
            return false;
        }

        public bool TryConsumeBattery()
        {
            if (slots[selectedIndex].IsOccupied && slots[selectedIndex].Type == ItemType.Battery)
            {
                slots[selectedIndex] = InventorySlotData.Empty;
                UpdateHeldItemVisuals();
                GameEvents.RaiseInventoryChanged();
                return true;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].IsOccupied && slots[i].Type == ItemType.Battery)
                {
                    slots[i] = InventorySlotData.Empty;
                    UpdateHeldItemVisuals();
                    GameEvents.RaiseInventoryChanged();
                    return true;
                }
            }

            return false;
        }
    }
}
