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

    public static class GameEvents
    {

        public static event Action OnBlackoutStarted;

        public static event Action OnLightsRestored;

        public static event Action OnPlayerCaught;

        public static event Action OnInventoryChanged;

        public static event Action<string> OnFeedbackMessage;

        public static event Action<string, float> OnInteractPrompt;

        public static event Action<float> OnStaminaChanged;

        public static event Action<string, string> OnNoteOpened;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnBlackoutStarted = null;
            OnLightsRestored = null;
            OnPlayerCaught = null;
            OnInventoryChanged = null;
            OnFeedbackMessage = null;
            OnInteractPrompt = null;
            OnStaminaChanged = null;
            OnNoteOpened = null;
        }

        public static void RaiseBlackoutStarted() => OnBlackoutStarted?.Invoke();
        public static void RaiseLightsRestored() => OnLightsRestored?.Invoke();
        public static void RaisePlayerCaught() => OnPlayerCaught?.Invoke();
        public static void RaiseInventoryChanged() => OnInventoryChanged?.Invoke();
        public static void RaiseFeedbackMessage(string message) => OnFeedbackMessage?.Invoke(message);
        public static void RaiseInteractPrompt(string prompt, float progress) => OnInteractPrompt?.Invoke(prompt, progress);
        public static void RaiseStaminaChanged(float normalized) => OnStaminaChanged?.Invoke(normalized);
        public static void RaiseNoteOpened(string title, string body) => OnNoteOpened?.Invoke(title, body);
    }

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
        public int Count;

        public bool IsEmpty => !IsOccupied;
        public int EffectiveCount => IsOccupied ? Mathf.Max(1, Count) : 0;

        public static InventorySlotData Empty => default;
    }

    public interface IWorldItem
    {
        ItemType Type { get; }
        string ItemId { get; }
        string DisplayTitle { get; }
        string ClueDetailText { get; }
        bool IsCollected { get; }
    }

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

    public interface IClockService
    {
        float ElapsedTime { get; }
        int ElapsedMinutes { get; }
        float LightTimer { get; }
        bool IsBlackout { get; }
    }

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
