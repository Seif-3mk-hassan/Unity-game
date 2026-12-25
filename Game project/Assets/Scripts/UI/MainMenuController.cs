using LastLight.Core;
using LastLight.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string firstLevelSceneName = "Level01";
    [SerializeField] private string fallbackIntegrationSceneName = "Integration_M3_M4_M6";

    private RuntimeMenusUI.OptionsPanelHandle optionsHandle;

    private void Start()
    {
        GameSettings.EnsureLoaded();
        GameSessionState.PrepareForSceneLoad(false);
        BuildMenuEnhancements();
    }

    private void Update()
    {
        if (optionsHandle != null && optionsHandle.Root != null && optionsHandle.Root.activeSelf &&
            Input.GetKeyDown(KeyCode.Escape))
        {
            CloseOptions();
        }
    }

    private void BuildMenuEnhancements()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            return;
        }

        TMP_FontAsset font = RuntimeMenusUI.ResolveFont(canvas.transform);
        GameObject playGo = GameObject.Find("Playbutton");
        GameObject quitGo = GameObject.Find("QuitButton");

        Button playBtn = playGo != null ? playGo.GetComponent<Button>() : null;
        if (playGo != null)
        {
            RectTransform prt = playGo.GetComponent<RectTransform>();
            if (prt != null) prt.anchoredPosition = new Vector2(0f, 120f);
        }

        if (quitGo != null)
        {
            RectTransform qrt = quitGo.GetComponent<RectTransform>();
            if (qrt != null) qrt.anchoredPosition = new Vector2(0f, -80f);
        }

        if (playBtn != null && GameObject.Find("OptionsButton") == null)
        {
            RuntimeMenusUI.CloneStyledButton(
                playBtn,
                canvas.transform,
                "OptionsButton",
                "Options",
                new Vector2(0f, 20f),
                new Vector2(300f, 80f),
                OpenOptions);
        }

        if (GameObject.Find("SubtitleText") == null)
        {
            RuntimeMenusUI.CreateLabel(
                "SubtitleText",
                canvas.transform,
                font,
                "FIND THE TRUTH.  GET OUT ALIVE.",
                20f,
                FontStyles.Bold,
                new Color(0.86f, 0.72f, 0.34f, 0.95f),
                new Vector2(0f, 330f),
                new Vector2(700f, 36f),
                TextAlignmentOptions.Center);
        }

        if (GameObject.Find("ControlsFooterText") == null)
        {
            RuntimeMenusUI.CreateLabel(
                "ControlsFooterText",
                canvas.transform,
                font,
                "WASD: Move  |  Shift: Sprint  |  1-6 / Scroll: Hotbar  |  Q: Drop  |  E: Pick Up / Read / Hide  |  F: Breaker Box  |  Tab: Notebook  |  Esc: Pause",
                16f,
                FontStyles.Normal,
                new Color(0.74f, 0.78f, 0.85f, 0.9f),
                new Vector2(0f, -235f),
                new Vector2(1100f, 44f),
                TextAlignmentOptions.Center);
        }

        optionsHandle = RuntimeMenusUI.CreateOptionsPanel(canvas.transform, font, CloseOptions);
    }

    public void OpenOptions()
    {
        if (optionsHandle == null || optionsHandle.Root == null)
        {
            return;
        }

        optionsHandle.RefreshValues?.Invoke();
        optionsHandle.Root.transform.SetAsLastSibling();
        optionsHandle.Root.SetActive(true);
    }

    public void CloseOptions()
    {
        if (optionsHandle != null && optionsHandle.Root != null)
        {
            optionsHandle.Root.SetActive(false);
        }
    }

    public void PlayGame()
    {
        if (Application.CanStreamedLevelBeLoaded(firstLevelSceneName))
        {
            GameSessionState.PrepareForSceneLoad(true);
            SceneManager.LoadScene(firstLevelSceneName);
            return;
        }

        if (Application.CanStreamedLevelBeLoaded(fallbackIntegrationSceneName))
        {
            GameSessionState.PrepareForSceneLoad(true);
            SceneManager.LoadScene(fallbackIntegrationSceneName);
            return;
        }

        Debug.LogWarning("[MainMenuController] Neither '" + firstLevelSceneName + "' nor '" + fallbackIntegrationSceneName + "' is added in Build Settings.");
    }

    public void QuitGame()
    {
        Debug.Log("Quit button clicked!");

        Application.Quit();
    }
}
