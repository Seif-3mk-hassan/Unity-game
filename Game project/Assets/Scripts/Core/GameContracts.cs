using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastLight.Core
{
    public enum ItemType
    {
        Battery,
        KeyClue,
        DecoyClue,
        Flashlight
    }

    public enum GameState
    {
        Playing,
        Paused,
        LevelComplete,
        GameOver
    }

    /// <summary>
    /// Shared tag and layer names matching ProjectSettings/TagManager.asset.
    /// </summary>
    public static class GameLayers
    {
        public const string PlayerTag = "Player";

        public const string DefaultLayer = "Default";
        public const string IgnoreRaycastLayer = "Ignore Raycast";
        public const string WallLayer = "Wall";
        public const string InteractableLayer = "Interactable";

        public static int WallMask => LayerMask.GetMask(WallLayer);
        public static int InteractableMask => LayerMask.GetMask(InteractableLayer);
        public static int PickupRaycastMask => LayerMask.GetMask(WallLayer, InteractableLayer);
    }

    /// <summary>
    /// Global events connecting Member 2, 3, 4, 5, and 6 systems without tight coupling.
    /// </summary>
    public static class GameEvents
    {
        /// <summary>Fired once by M3 when LightTimer reaches 0.</summary>
        public static event Action OnBlackoutStarted;

        /// <summary>Fired once by M3 when a battery is consumed (F) during blackout.</summary>
        public static event Action OnLightsRestored;

        /// <summary>Fired once by M4 when the culprit catches the player (d <= 1.0 m).</summary>
        public static event Action OnPlayerCaught;

        /// <summary>Fired by M5 whenever slots, selection, or item counts change.</summary>
        public static event Action OnInventoryChanged;

        /// <summary>Fired by M2/M3/M5/M6 to show brief HUD feedback ("Inventory full", "Not enough evidence", etc.).</summary>
        public static event Action<string> OnFeedbackMessage;

        /// <summary>Fired by M2 while aiming at an item within 1.5 m: (promptText, holdProgress0To1). Empty string hides prompt.</summary>
        public static event Action<string, float> OnInteractPrompt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnBlackoutStarted = null;
            OnLightsRestored = null;
            OnPlayerCaught = null;
            OnInventoryChanged = null;
            OnFeedbackMessage = null;
            OnInteractPrompt = null;
        }

        public static void RaiseBlackoutStarted() => OnBlackoutStarted?.Invoke();
        public static void RaiseLightsRestored() => OnLightsRestored?.Invoke();
        public static void RaisePlayerCaught() => OnPlayerCaught?.Invoke();
        public static void RaiseInventoryChanged() => OnInventoryChanged?.Invoke();
        public static void RaiseFeedbackMessage(string message) => OnFeedbackMessage?.Invoke(message);
        public static void RaiseInteractPrompt(string prompt, float progress) => OnInteractPrompt?.Invoke(prompt, progress);
    }

    /// <summary>
    /// Shared gameplay pause/end-state gate checked by M2, M3, M4, M5, and managed by M6.
    /// </summary>
    public static class GameSessionState
    {
        public static GameState CurrentState { get; private set; } = GameState.Playing;
        public static bool IsGameplayActive => CurrentState == GameState.Playing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
        }

        public static void SetState(GameState newState)
        {
            CurrentState = newState;

            if (newState == GameState.Playing)
            {
                Time.timeScale = 1f;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Time.timeScale = 0f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        /// <summary>
        /// Always call before SceneManager.LoadScene so the next scene never starts frozen.
        /// </summary>
        public static void PrepareForSceneLoad(bool lockCursor)
        {
            CurrentState = GameState.Playing;
            Time.timeScale = 1f;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }
    }

    [Serializable]
    public struct InventorySlotData
    {
        public bool IsOccupied;
        public ItemType Type;
        public string ItemId;
        public string DisplayTitle;
        public string ClueDetailText;

        public bool IsEmpty => !IsOccupied;

        public static InventorySlotData Empty => default;
    }

    /// <summary>
    /// Implemented by M5's WorldItem component on pickup prefabs; consumed by M2's raycast.
    /// </summary>
    public interface IWorldItem
    {
        ItemType Type { get; }
        string ItemId { get; }
        string DisplayTitle { get; }
        string ClueDetailText { get; }
        bool IsCollected { get; }
    }

    /// <summary>
    /// Implemented by M5's InventoryManager; consumed by M2 (pickup), M3 (battery), and M6 (HUD/Exit).
    /// </summary>
    public interface IInventoryService
    {
        IReadOnlyList<InventorySlotData> Slots { get; }
        int SelectedIndex { get; }
        int KeyCluesCount { get; }
        int RequiredKeyClues { get; }
        int BatteryCount { get; }

        bool TryPickUp(IWorldItem item);
        bool TryConsumeBattery();
    }

    /// <summary>
    /// Implemented by M3's GameClockManager; consumed by M4 (ElapsedMinutes) and M6 (HUD).
    /// </summary>
    public interface IClockService
    {
        float ElapsedTime { get; }
        int ElapsedMinutes { get; }
        float LightTimer { get; }
        bool IsBlackout { get; }
    }

    /// <summary>
    /// Lightweight service registry so members can test with mocks in Test_MX scenes
    /// and seamlessly plug into real systems in Level01-03.
    /// </summary>
    public static class GameServices
    {
        public static IInventoryService Inventory { get; set; }
        public static IClockService Clock { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetServices()
        {
            Inventory = null;
            Clock = null;
        }
    }
}
