
using UnityEngine;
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

    private int selectedSlot = 0;

    private void Awake()
    {
        if (feedbackPanel != null)
            feedbackPanel.SetActive(false);

        if (evidencePanel != null)
            evidencePanel.SetActive(false);

        if (progressBar != null)
            progressBar.value = 0f;

        UpdateSelectedSlot();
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
