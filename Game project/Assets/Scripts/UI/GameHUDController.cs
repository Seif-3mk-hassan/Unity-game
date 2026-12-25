using System.Collections.Generic;
using LastLight.Core;
using LastLight.UI;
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

    [Header("Stamina Bar")]
    [SerializeField] private Slider staminaBar;
    [SerializeField] private Image staminaFillImage;

    [Header("Feedback")]
    [SerializeField] private GameObject feedbackPanel;
    [SerializeField] private TMP_Text feedbackText;

    [Header("Evidence View (Tab)")]
    [SerializeField] private GameObject evidencePanel;
    [SerializeField] private TMP_Text evidenceListText;

    [Header("Readable Note Reader")]
    [SerializeField] private GameObject notePanel;
    [SerializeField] private TMP_Text noteTitleText;
    [SerializeField] private TMP_Text noteBodyText;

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
    [SerializeField] private string firstLevelSceneName = "Level01";
    [SerializeField] private float feedbackDuration = 2.8f;

    private int selectedSlot = 0;
    private float feedbackTimer = 0f;
    private bool lockFeedbackPanel = false;
    private bool isReadingNote = false;
    private int noteOpenedFrame = -1;
    private CaseDefinition activeCaseFile;
    private readonly List<string> discoveredNotes = new List<string>();

    private RuntimeMenusUI.OptionsPanelHandle optionsHandle;
    private RuntimeMenusUI.SummaryPanelHandle gameOverHandle;
    private RuntimeMenusUI.SummaryPanelHandle levelCompleteHandle;
    private RuntimeMenusUI.SummaryPanelHandle endingHandle;
    private MinecraftInventoryUI minecraftInventory;
    private int lastPopupSlotIndex = -1;
    private string lastPopupItemTitle = "";

    private void Awake()
    {
        GameSettings.EnsureLoaded();
        if (interactionPanel != null) interactionPanel.SetActive(false);
        if (feedbackPanel != null) feedbackPanel.SetActive(false);
        if (evidencePanel != null) evidencePanel.SetActive(false);
        if (notePanel != null) notePanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (progressBar != null) progressBar.value = 0f;

        if (staminaBar != null)
        {
            staminaBar.value = 1f;
            staminaBar.gameObject.SetActive(false);
        }

        EnsureRuntimeFlowMenus();
        UpdateSelectedSlot();
    }

    private void EnsureRuntimeFlowMenus()
    {
        Canvas targetCanvas = timerText != null ? timerText.canvas : FindFirstObjectByType<Canvas>();
        if (targetCanvas == null)
        {
            return;
        }

        Transform canvasTr = targetCanvas.transform;
        TMP_FontAsset font = RuntimeMenusUI.ResolveFont(canvasTr, timerText != null ? timerText.font : null);

        if (pausePanel == null)
        {
            pausePanel = RuntimeMenusUI.CreatePausePanel(
                canvasTr,
                font,
                ResumeFromPause,
                OpenPauseOptions,
                RetryLevel,
                ReturnToMainMenu);
        }

        if (optionsHandle == null)
        {
            optionsHandle = RuntimeMenusUI.CreateOptionsPanel(canvasTr, font, ClosePauseOptions);
        }

        if (gameOverPanel == null)
        {
            gameOverHandle = RuntimeMenusUI.CreateGameOverPanel(canvasTr, font, RetryLevel, ReturnToMainMenu);
            gameOverPanel = gameOverHandle.Root;
        }

        if (levelCompleteHandle == null)
        {
            levelCompleteHandle = RuntimeMenusUI.CreateLevelCompletePanel(canvasTr, font, LoadNextLevel, RetryLevel, ReturnToMainMenu);
        }

        if (endingHandle == null)
        {
            endingHandle = RuntimeMenusUI.CreateEndingPanel(canvasTr, font, PlayAgainFromBeginning, ReturnToMainMenu, QuitApplication);
        }

        if (minecraftInventory == null)
        {
            minecraftInventory = new MinecraftInventoryUI(targetCanvas, font);
            minecraftInventory.StyleBottomHotbar(slotBackgrounds);
        }

        StyleHudToastAndPrompts();
    }

    private void StyleHudToastAndPrompts()
    {
        if (feedbackPanel != null)
        {
            RectTransform frt = feedbackPanel.GetComponent<RectTransform>();
            if (frt != null)
            {
                frt.sizeDelta = new Vector2(700f, 54f);
            }
            Image fbg = feedbackPanel.GetComponent<Image>();
            if (fbg != null)
            {
                fbg.color = new Color(0.06f, 0.08f, 0.11f, 0.88f);
            }
        }

        if (feedbackText != null)
        {
            RectTransform trt = feedbackText.GetComponent<RectTransform>();
            if (trt != null)
            {
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(18f, 6f);
                trt.offsetMax = new Vector2(-18f, -6f);
            }
            feedbackText.fontSize = 19f;
            feedbackText.alignment = TextAlignmentOptions.Center;
            feedbackText.textWrappingMode = TextWrappingModes.Normal;
        }

        if (interactionPanel != null)
        {
            RectTransform irt = interactionPanel.GetComponent<RectTransform>();
            if (irt != null)
            {
                irt.anchoredPosition = new Vector2(0f, 246f);
                irt.sizeDelta = new Vector2(520f, 76f);
            }
            Image ibg = interactionPanel.GetComponent<Image>();
            if (ibg != null)
            {
                ibg.color = new Color(0.06f, 0.08f, 0.11f, 0.86f);
            }
        }

        if (interactionText != null)
        {
            RectTransform itrt = interactionText.GetComponent<RectTransform>();
            if (itrt != null)
            {
                itrt.anchorMin = new Vector2(0f, 0.35f);
                itrt.anchorMax = new Vector2(1f, 1f);
                itrt.offsetMin = new Vector2(16f, 0f);
                itrt.offsetMax = new Vector2(-16f, -6f);
            }
            interactionText.fontSize = 19f;
            interactionText.alignment = TextAlignmentOptions.Center;
        }

        if (staminaBar != null)
        {
            RectTransform srt = staminaBar.GetComponent<RectTransform>();
            if (srt != null)
            {
                srt.anchoredPosition = new Vector2(0f, 136f);
            }
        }
    }

    private void OnEnable()
    {
        GameEvents.OnBlackoutStarted += HandleBlackoutStarted;
        GameEvents.OnLightsRestored += HandleLightsRestored;
        GameEvents.OnPlayerCaught += HandlePlayerCaught;
        GameEvents.OnInventoryChanged += RefreshInventoryUI;
        GameEvents.OnFeedbackMessage += HandleFeedbackEvent;
        GameEvents.OnInteractPrompt += HandleInteractPrompt;
        GameEvents.OnStaminaChanged += HandleStaminaChanged;
        GameEvents.OnNoteOpened += HandleNoteOpened;
    }

    private void OnDisable()
    {
        GameEvents.OnBlackoutStarted -= HandleBlackoutStarted;
        GameEvents.OnLightsRestored -= HandleLightsRestored;
        GameEvents.OnPlayerCaught -= HandlePlayerCaught;
        GameEvents.OnInventoryChanged -= RefreshInventoryUI;
        GameEvents.OnFeedbackMessage -= HandleFeedbackEvent;
        GameEvents.OnInteractPrompt -= HandleInteractPrompt;
        GameEvents.OnStaminaChanged -= HandleStaminaChanged;
        GameEvents.OnNoteOpened -= HandleNoteOpened;
    }

    private void Start()
    {
        LevelItemSpawner spawner = FindFirstObjectByType<LevelItemSpawner>();
        if (spawner != null)
        {
            activeCaseFile = spawner.caseFile;
        }

        RefreshTimerUI();
        RefreshInventoryUI();

        if (LevelConfig.Active != null)
        {
            feedbackTimer = 5.0f;
            ShowFeedback(LevelConfig.Active.caseTitle + " — Find " + LevelConfig.Active.requiredKeyClues + " Key Clues! (Shift: Run | 1-6 / Scroll: Select | Q: Drop | Tab: Case Notebook)");
        }
    }

    private void Update()
    {
        minecraftInventory?.Tick();

        if (Input.GetKeyDown(KeyCode.M))
        {
            ReturnToMainMenu();
            return;
        }

        if (isReadingNote)
        {
            if (Time.frameCount > noteOpenedFrame &&
                (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Escape)))
            {
                CloseNote();
            }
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

        if (GameSessionState.CurrentState == GameState.LevelComplete)
        {
            if ((Input.GetKeyDown(KeyCode.N) || Input.GetKeyDown(KeyCode.Return)) && CanAdvanceToNextLevel())
            {
                LoadNextLevel();
            }
            else if (Input.GetKeyDown(KeyCode.R))
            {
                RetryLevel();
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (optionsHandle != null && optionsHandle.Root != null && optionsHandle.Root.activeSelf)
            {
                ClosePauseOptions();
            }
            else
            {
                TogglePause();
            }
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

    public void HandleNoteOpened(string title, string body)
    {
        string entry = "<b>" + title + "</b>\n" + body;
        if (!discoveredNotes.Contains(entry))
        {
            discoveredNotes.Add(entry);
            RefreshInventoryUI();
        }

        if (notePanel != null)
        {
            isReadingNote = true;
            noteOpenedFrame = Time.frameCount;
            HideInteractionPrompt();
            HideEvidenceView();
            if (noteTitleText != null) noteTitleText.text = title;
            if (noteBodyText != null) noteBodyText.text = body + "\n\n<size=14><color=#CCCCCC>[Press E, Tab, or Esc to close]</color></size>";
            notePanel.SetActive(true);
            GameSessionState.SetState(GameState.Paused);
        }
        else if (evidencePanel != null)
        {
            evidencePanel.SetActive(true);
            SetEvidenceList(entry);
        }
        else
        {
            HandleFeedbackEvent(title + ": " + body);
        }
    }

    public void CloseNote()
    {
        isReadingNote = false;
        if (notePanel != null)
        {
            notePanel.SetActive(false);
        }

        if (GameSessionState.CurrentState == GameState.Paused)
        {
            GameSessionState.SetState(GameState.Playing);
        }
    }

    public void HandleLevelComplete()
    {
        HideInteractionPrompt();
        HideEvidenceView();
        HideFeedback();
        CloseNoteIfOpenSilent();
        GameSessionState.SetState(GameState.LevelComplete);

        LevelConfig cfg = LevelConfig.Active;
        string title = cfg != null ? cfg.caseTitle : "Case Closed";
        string report = cfg != null ? cfg.caseReportText : "All key evidence secured.";
        string statsLine = BuildRunStatsLine();

        if (CanAdvanceToNextLevel())
        {
            if (levelCompleteHandle != null && levelCompleteHandle.Root != null)
            {
                if (levelCompleteHandle.TitleText != null)
                    levelCompleteHandle.TitleText.text = title.ToUpperInvariant() + " — CASE CLOSED";
                if (levelCompleteHandle.BodyText != null)
                    levelCompleteHandle.BodyText.text = report + "\n\n<color=#E5C158>" + statsLine + "</color>";
                levelCompleteHandle.Root.transform.SetAsLastSibling();
                levelCompleteHandle.Root.SetActive(true);
                return;
            }
        }
        else if (endingHandle != null && endingHandle.Root != null)
        {
            string epilogue =
                "<b>FINAL CASE REPORT (" + title + "):</b>\n" + report + "\n\n" +
                "<b>INVESTIGATION SUMMARY ACROSS ALL THREE CRIME SCENES:</b>\n" +
                "• Case 01 (Ravenscroft Study): Exposed Henry Voss for staging the portrait theft.\n" +
                "• Case 02 (Westside Apartment): Uncovered caretaker Mason Reed's cover-up.\n" +
                "• Case 03 (St. Jude Clinic — Ward C): Secured proof of Dr. Iris Shaw's billing fraud.\n\n" +
                "<color=#E5C158>" + statsLine + "</color>";

            if (endingHandle.BodyText != null)
                endingHandle.BodyText.text = epilogue;
            endingHandle.Root.transform.SetAsLastSibling();
            endingHandle.Root.SetActive(true);
            return;
        }

        string fallbackSummary = "<b>" + title + " — CASE CLOSED</b>\n\n" + report;
        if (evidencePanel != null)
        {
            evidencePanel.SetActive(true);
            SetEvidenceList(fallbackSummary);
        }

        lockFeedbackPanel = true;
        if (CanAdvanceToNextLevel())
        {
            ShowFeedback("CASE COMPLETE! Press N / Enter: " + cfg.nextSceneName + " | R: Replay | M: Menu");
        }
        else
        {
            ShowFeedback("ALL CASES SOLVED! Press R: Replay | M: Main Menu");
        }
    }

    private string BuildRunStatsLine()
    {
        float seconds = GameServices.Clock != null ? GameServices.Clock.ElapsedTime : Time.timeSinceLevelLoad;
        int mins = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);
        IInventoryService inv = GameServices.Inventory;
        int keyClues = inv != null ? inv.KeyCluesCount : 0;
        int reqClues = inv != null ? inv.RequiredKeyClues : (LevelConfig.Active != null ? LevelConfig.Active.requiredKeyClues : 3);
        return string.Format("Survival Time: {0:00}:{1:00}   |   Key Clues: {2} / {3}", mins, secs, keyClues, reqClues);
    }

    public void PlayAgainFromBeginning()
    {
        if (Application.CanStreamedLevelBeLoaded(firstLevelSceneName))
        {
            GameSessionState.PrepareForSceneLoad(true);
            SceneManager.LoadScene(firstLevelSceneName);
            return;
        }

        RetryLevel();
    }

    public void QuitApplication()
    {
        Application.Quit();
    }

    private void ResumeFromPause()
    {
        if (GameSessionState.CurrentState == GameState.Paused)
        {
            TogglePause();
        }
    }

    private void OpenPauseOptions()
    {
        if (optionsHandle == null || optionsHandle.Root == null)
        {
            return;
        }

        if (pausePanel != null) pausePanel.SetActive(false);
        optionsHandle.RefreshValues?.Invoke();
        optionsHandle.Root.transform.SetAsLastSibling();
        optionsHandle.Root.SetActive(true);
    }

    private void ClosePauseOptions()
    {
        if (optionsHandle != null && optionsHandle.Root != null)
        {
            optionsHandle.Root.SetActive(false);
        }

        if (GameSessionState.CurrentState == GameState.Paused && pausePanel != null)
        {
            pausePanel.transform.SetAsLastSibling();
            pausePanel.SetActive(true);
        }
    }

    private void CloseNoteIfOpenSilent()
    {
        isReadingNote = false;
        if (notePanel != null)
        {
            notePanel.SetActive(false);
        }
    }

    private bool CanAdvanceToNextLevel()
    {
        LevelConfig cfg = LevelConfig.Active;
        return cfg != null && !cfg.isFinalLevel && !string.IsNullOrEmpty(cfg.nextSceneName)
            && Application.CanStreamedLevelBeLoaded(cfg.nextSceneName);
    }

    public void LoadNextLevel()
    {
        if (!CanAdvanceToNextLevel())
        {
            ReturnToMainMenu();
            return;
        }

        string nextScene = LevelConfig.Active.nextSceneName;
        GameSessionState.PrepareForSceneLoad(true);
        SceneManager.LoadScene(nextScene);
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
            {
                pausePanel.transform.SetAsLastSibling();
                pausePanel.SetActive(true);
            }
            else
            {
                lockFeedbackPanel = true;
                ShowFeedback("PAUSED - Esc: Resume | M: Main Menu");
            }
        }
        else if (GameSessionState.CurrentState == GameState.Paused)
        {
            if (optionsHandle != null && optionsHandle.Root != null)
            {
                optionsHandle.Root.SetActive(false);
            }
            GameSessionState.SetState(GameState.Playing);
            if (pausePanel != null)
                pausePanel.SetActive(false);
            lockFeedbackPanel = false;
            HideFeedback();
        }
    }

    private void HandleStaminaChanged(float normalized)
    {
        if (staminaBar == null)
        {
            return;
        }

        float clamped = Mathf.Clamp01(normalized);
        staminaBar.value = clamped;
        staminaBar.gameObject.SetActive(clamped < 0.995f);

        if (staminaFillImage != null)
        {
            if (clamped < 0.2f)
            {
                staminaFillImage.color = new Color(0.95f, 0.25f, 0.2f, 1f);
            }
            else if (clamped < 0.45f)
            {
                staminaFillImage.color = new Color(0.95f, 0.72f, 0.2f, 1f);
            }
            else
            {
                staminaFillImage.color = new Color(0.35f, 0.85f, 0.95f, 1f);
            }
        }
    }

    private void RefreshTimerUI()
    {
        if (GameServices.Clock == null)
            return;

        if (GameServices.Clock.IsBlackout)
        {
            SetTimerDisplay("BLACKOUT! Find the Breaker Box");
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
        if (activeCaseFile != null)
        {
            evidenceSummary += "<b>" + activeCaseFile.caseTitle + "</b>\n" + activeCaseFile.briefing + "\n\n";
        }
        else if (LevelConfig.Active != null)
        {
            evidenceSummary += "<b>" + LevelConfig.Active.caseTitle + "</b>\n\n";
        }

        evidenceSummary += "<b>COLLECTED CLUES (" + inv.KeyCluesCount + " / " + inv.RequiredKeyClues + " Key):</b>\n";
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
                    evidenceSummary += clueNumber + ". <b>" + prefix + slot.DisplayTitle + "</b>\n    " + slot.ClueDetailText + "\n";
                    clueNumber++;
                }
            }
            else
            {
                UpdateSlotIcon(i, ItemType.Battery, false);
                if (slotTexts[i] != null)
                {
                    slotTexts[i].text = (i + 1) + "\n\n";
                }
            }
        }

        if (clueNumber == 1)
        {
            evidenceSummary += "No clues collected yet.\n";
        }

        if (discoveredNotes.Count > 0)
        {
            evidenceSummary += "\n<b>DISCOVERED NOTES:</b>\n";
            for (int n = 0; n < discoveredNotes.Count; n++)
            {
                evidenceSummary += discoveredNotes[n] + "\n";
            }
        }

        SetEvidenceList(evidenceSummary);
        minecraftInventory?.UpdateStackCounts(inv.Slots);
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
        HandleFeedbackEvent("BLACKOUT! Reach the Breaker Box to insert a Battery (or Hide with E/F)");
    }

    private void HandleLightsRestored()
    {
        HandleFeedbackEvent("Lights Restored! Culprit Driven Back");
    }

    private void HandlePlayerCaught()
    {
        HideInteractionPrompt();
        HideEvidenceView();
        HideFeedback();
        CloseNoteIfOpenSilent();

        GameSessionState.SetState(GameState.GameOver);

        if (gameOverPanel != null)
        {
            if (gameOverHandle != null && gameOverHandle.BodyText != null)
            {
                string caseName = LevelConfig.Active != null ? LevelConfig.Active.caseTitle : "Investigation";
                gameOverHandle.BodyText.text = caseName + "\nThe culprit caught you before you could reach the exit.\n\n<color=#E5C158>" + BuildRunStatsLine() + "</color>";
            }
            gameOverPanel.transform.SetAsLastSibling();
            gameOverPanel.SetActive(true);
            return;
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

        if (GameServices.Inventory != null && GameServices.Inventory.Slots != null && index < GameServices.Inventory.Slots.Count)
        {
            InventorySlotData slot = GameServices.Inventory.Slots[index];
            string currentTitle = slot.IsOccupied
                ? (slot.EffectiveCount > 1 ? slot.DisplayTitle + " x" + slot.EffectiveCount : slot.DisplayTitle)
                : "";
            if (index != lastPopupSlotIndex || currentTitle != lastPopupItemTitle)
            {
                lastPopupSlotIndex = index;
                lastPopupItemTitle = currentTitle;
                string subtitle = "";
                if (slot.IsOccupied)
                {
                    subtitle = slot.Type == ItemType.Flashlight ? "Left Click: Toggle Light" :
                        slot.Type == ItemType.Battery ? "Power Box (F / E)  |  Q: Drop" :
                        slot.Type == ItemType.KeyClue ? "Key Evidence  |  Tab: Read  |  Q: Drop" :
                        "Evidence  |  Tab: Inspect  |  Q: Drop";
                }
                minecraftInventory?.ShowHotbarItemPopup(currentTitle, subtitle);
            }
        }
    }

    private void UpdateSelectedSlot()
    {
        if (minecraftInventory != null)
        {
            minecraftInventory.UpdateHotbarSelectionVisual(selectedSlot);
            return;
        }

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
