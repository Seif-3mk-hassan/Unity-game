using LastLight.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string firstLevelSceneName = "Level01";
    [SerializeField] private string fallbackIntegrationSceneName = "Integration_M3_M4_M6";

    private void Start()
    {
        GameSessionState.PrepareForSceneLoad(false);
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
            GameSessionState.PrepareForSceneLoad(false);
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
