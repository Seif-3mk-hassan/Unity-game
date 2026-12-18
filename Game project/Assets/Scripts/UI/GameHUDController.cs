using LastLight.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GameHUDController : MonoBehaviour
{
    [Header("Timer")]
    [SerializeField] private TMP_Text timerText;

    [Header("Clue Counter")]
    [SerializeField] private TMP_Text clueCounterText;

    [Header("Inventory")]
    [SerializeField] private Image[] slotBackgrounds = new Image[6];
    [SerializeField] private TMP_Text[] slotTexts = new TMP_Text[6];
    [SerializeField] private Image[] slotIcons = new Image[6];

    [Header("Item Icons (Optional Sprites)")]
    [SerializeField] private Sprite flashlightIcon;
    [SerializeField] private Sprite batteryIcon;
    [SerializeField] private Sprite keyClueIcon;
    [SerializeField] private Sprite decoyClueIcon;
    [SerializeField] private Sprite emptySlotIcon;

    [Header("Interaction")]
    [SerializeField] private GameObject interactionPanel;
    [SerializeField] private TMP_Text interactionText;
    [SerializeField] private Slider progressBar;

    [Header("Feedback")]
    [SerializeField] private GameObject feedbackPanel;
    [SerializeField] private TMP_Text feedbackText;

    [Header("Evidence View")]
    [SerializeField] private GameObject evidencePanel;
    [SerializeField] private TMP_Text evidenceListText;

    [Header("Slot Colors")]
    [SerializeField]
    private Color normalSlotColor =
        new Color(0.2f, 0.2f, 0.2f, 0.9f);

    [SerializeField]
    private Color selectedSlotColor =
        new Color(0.8f, 0.65f, 0.2f, 1f);

    [Header("Shared Flow & Optional Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private string startMenuSceneName = "StartMenu";
    [SerializeField] private float feedbackDuration = 2.5f;

    private int selectedSlot = 0;
    private float feedbackTimer = 0f;
    private bool lockFeedbackPanel = false;

    private void Awake()
    {
        if (interactionPanel != null)
            interactionPanel.SetActive(false);

        if (feedbackPanel != null)
            feedbackPanel.SetActive(false);

        if (evidencePanel != null)
            evidencePanel.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (progressBar != null)
            progressBar.value = 0f;

        UpdateSelectedSlot();
    }

    private void OnEnable()
    {
        GameEvents.OnBlackoutStarted += HandleBlackoutStarted;
        GameEvents.OnLightsRestored += HandleLightsRestored;
        GameEvents.OnPlayerCaught += HandlePlayerCaught;
        GameEvents.OnInventoryChanged += RefreshInventoryUI;
        GameEvents.OnFeedbackMessage += HandleFeedbackEvent;
        GameEvents.OnInteractPrompt += HandleInteractPrompt;
    }

    private void OnDisable()
    {
        GameEvents.OnBlackoutStarted -= HandleBlackoutStarted;
        GameEvents.OnLightsRestored -= HandleLightsRestored;
        GameEvents.OnPlayerCaught -= HandlePlayerCaught;
        GameEvents.OnInventoryChanged -= RefreshInventoryUI;
        GameEvents.OnFeedbackMessage -= HandleFeedbackEvent;
        GameEvents.OnInteractPrompt -= HandleInteractPrompt;
    }

    private void Start()
    {
        RefreshTimerUI();
        RefreshInventoryUI();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            ReturnToMainMenu();
            return;
        }

        if (GameSessionState.CurrentState == GameState.GameOver)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                RetryLevel();
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) && GameSessionState.CurrentState != GameState.LevelComplete)
        {
            TogglePause();
        }

        if (GameSessionState.IsGameplayActive && Input.GetKeyDown(KeyCode.Tab))
        {
            ToggleEvidenceView();
        }

        if (!lockFeedbackPanel && feedbackTimer > 0f && GameSessionState.IsGameplayActive)
        {
            feedbackTimer -= Time.deltaTime;
            if (feedbackTimer <= 0f)
            {
                HideFeedback();
            }
        }

        RefreshTimerUI();
    }

    public void RetryLevel()
    {
        string currentScene = SceneManager.GetActiveScene().name;
        bool lockCursor = !currentScene.StartsWith("Test_");
        GameSessionState.PrepareForSceneLoad(lockCursor);
        SceneManager.LoadScene(currentScene);
    }

    public void ReturnToMainMenu()
    {
        if (Application.CanStreamedLevelBeLoaded(startMenuSceneName))
        {
            GameSessionState.PrepareForSceneLoad(false);
            SceneManager.LoadScene(startMenuSceneName);
        }
        else
        {
            Debug.LogWarning("[GameHUDController] '" + startMenuSceneName + "' is not in Build Settings yet.");
        }
    }

    public void TogglePause()
    {
        if (GameSessionState.CurrentState == GameState.Playing)
        {
            GameSessionState.SetState(GameState.Paused);
            if (pausePanel != null)
                pausePanel.SetActive(true);
            else
            {
                lockFeedbackPanel = true;
                ShowFeedback("PAUSED - Esc: Resume | M: Main Menu");
            }
        }
        else if (GameSessionState.CurrentState == GameState.Paused)
        {
            GameSessionState.SetState(GameState.Playing);
            if (pausePanel != null)
                pausePanel.SetActive(false);
            lockFeedbackPanel = false;
            HideFeedback();
        }
    }

    private void RefreshTimerUI()
    {
        if (GameServices.Clock == null)
            return;

        if (GameServices.Clock.IsBlackout)
        {
            SetTimerDisplay("BLACKOUT! Find Power Box");
        }
        else
        {
            int secondsLeft = Mathf.CeilToInt(GameServices.Clock.LightTimer);
            SetTimerDisplay("LIGHTS: " + secondsLeft + "s");
        }
    }

    private void RefreshInventoryUI()
    {
        IInventoryService inv = GameServices.Inventory;
        if (inv == null)
        {
            int req = LevelConfig.Active != null ? LevelConfig.Active.requiredKeyClues : 3;
            SetClueCount(0, req);
            return;
        }

        SetClueCount(inv.KeyCluesCount, inv.RequiredKeyClues);
        SetSelectedSlot(inv.SelectedIndex);

        string evidenceSummary = "";
        int clueNumber = 1;

        for (int i = 0; i < slotTexts.Length; i++)
        {
            if (inv.Slots != null && i < inv.Slots.Count && inv.Slots[i].IsOccupied)
            {
                InventorySlotData slot = inv.Slots[i];
                string label = slot.Type == ItemType.Battery ? "Battery" : slot.DisplayTitle;
                if (string.IsNullOrEmpty(label))
                {
                    label = slot.Type.ToString();
                }

                UpdateSlotIcon(i, slot.Type, true);
                bool hasIcon = slotIcons != null && i < slotIcons.Length && slotIcons[i] != null && slotIcons[i].enabled;
                if (hasIcon && slotTexts[i] != null)
                {
                    slotTexts[i].text = (i + 1) + "\n\n";
                }
                else
                {
                    SetInventorySlot(i, label);
                }

                if (slot.Type == ItemType.KeyClue || slot.Type == ItemType.DecoyClue)
                {
                    string prefix = slot.Type == ItemType.KeyClue ? "[KEY] " : "[DECOY] ";
                    evidenceSummary += clueNumber + ". " + prefix + slot.DisplayTitle + ": " + slot.ClueDetailText + "\n";
                    clueNumber++;
                }
            }
            else
            {
                UpdateSlotIcon(i, ItemType.Battery, false);
                SetInventorySlot(i, "Empty");
            }
        }

        if (string.IsNullOrEmpty(evidenceSummary))
        {
            evidenceSummary = "No clues collected yet.";
        }
        SetEvidenceList(evidenceSummary);
    }

    private void UpdateSlotIcon(int index, ItemType type, bool occupied)
    {
        if (slotIcons == null || index < 0 || index >= slotIcons.Length || slotIcons[index] == null)
        {
            return;
        }

        Sprite targetSprite = emptySlotIcon;
        if (occupied)
        {
            if (type == ItemType.Flashlight) targetSprite = flashlightIcon;
            else if (type == ItemType.Battery) targetSprite = batteryIcon;
            else if (type == ItemType.KeyClue) targetSprite = keyClueIcon;
            else if (type == ItemType.DecoyClue) targetSprite = decoyClueIcon;
        }

        slotIcons[index].sprite = targetSprite;
        slotIcons[index].enabled = targetSprite != null;
    }

    private void HandleBlackoutStarted()
    {
        HandleFeedbackEvent("BLACKOUT! Find a Power Box to insert a Battery");
    }

    private void HandleLightsRestored()
    {
        HandleFeedbackEvent("Lights Restored! Culprit Driven Back");
    }

    private void HandlePlayerCaught()
    {
        HideInteractionPrompt();
        HideEvidenceView();

        GameSessionState.SetState(GameState.GameOver);

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        lockFeedbackPanel = true;
        ShowFeedback("CAUGHT BY CULPRIT! Press R to Retry | M for Menu");
    }

    private void HandleFeedbackEvent(string message)
    {
        if (string.IsNullOrEmpty(message))
        {
            lockFeedbackPanel = false;
            feedbackTimer = 0f;
            HideFeedback();
            return;
        }

        lockFeedbackPanel = false;
        feedbackTimer = feedbackDuration;
        ShowFeedback(message);
    }

    private void HandleInteractPrompt(string prompt, float progress)
    {
        if (string.IsNullOrEmpty(prompt))
        {
            HideInteractionPrompt();
        }
        else
        {
            ShowInteractionPrompt(prompt, progress);
        }
    }

    public void SetTimerDisplay(string message)
    {
        if (timerText != null)
            timerText.text = message;
    }

    public void SetClueCount(int current, int required)
    {
        if (clueCounterText != null)
            clueCounterText.text = "KEY CLUES: " + current + " / " + required;
    }

    public void SetInventorySlot(int index, string itemName)
    {
        if (index < 0 || index >= slotTexts.Length)
            return;

        if (slotTexts[index] != null)
            slotTexts[index].text = (index + 1) + "\n" + itemName;
    }

    public void SetSelectedSlot(int index)
    {
        if (index < 0 || index >= slotBackgrounds.Length)
            return;

        selectedSlot = index;
        UpdateSelectedSlot();
    }

    private void UpdateSelectedSlot()
    {
        for (int i = 0; i < slotBackgrounds.Length; i++)
        {
            if (slotBackgrounds[i] != null)
            {
                slotBackgrounds[i].color =
                    (i == selectedSlot)
                    ? selectedSlotColor
                    : normalSlotColor;
            }
        }
    }

    public void ShowInteractionPrompt(string message, float progress)
    {
        if (interactionPanel != null)
            interactionPanel.SetActive(true);

        if (interactionText != null)
            interactionText.text = message;

        if (progressBar != null)
            progressBar.value = Mathf.Clamp01(progress);
    }

    public void HideInteractionPrompt()
    {
        if (interactionPanel != null)
            interactionPanel.SetActive(false);
    }

    public void ShowFeedback(string message)
    {
        if (feedbackPanel != null)
            feedbackPanel.SetActive(true);

        if (feedbackText != null)
            feedbackText.text = message;
    }

    public void HideFeedback()
    {
        if (feedbackPanel != null)
            feedbackPanel.SetActive(false);
    }

    public void ToggleEvidenceView()
    {
        if (evidencePanel != null)
            evidencePanel.SetActive(!evidencePanel.activeSelf);
    }

    public void SetEvidenceList(string details)
    {
        if (evidenceListText != null)
            evidenceListText.text = details;
    }

    public void HideEvidenceView()
    {
        if (evidencePanel != null)
            evidencePanel.SetActive(false);
    }
}
