using LastLight.Core;
using UnityEngine;

namespace LastLight.UI
{

    public class ExitZoneController : MonoBehaviour
    {
        private bool completed = false;
        private float lastDeniedFeedbackTime = -10f;

        private void OnTriggerEnter(Collider other)
        {
            if (completed || !GameplayGate.IsGameplayActive || !other.CompareTag(GameLayers.PlayerTag))
            {
                return;
            }

            IInventoryService inv = GameServices.Inventory;
            if (inv == null)
            {
                return;
            }

            if (inv.KeyCluesCount < inv.RequiredKeyClues)
            {
                if (Time.unscaledTime - lastDeniedFeedbackTime >= 2.0f)
                {
                    lastDeniedFeedbackTime = Time.unscaledTime;
                    int missing = inv.RequiredKeyClues - inv.KeyCluesCount;
                    GameEvents.RaiseFeedbackMessage("Locked! Find " + missing + " more Key Clue(s) (" + inv.KeyCluesCount + "/" + inv.RequiredKeyClues + ")");
                }
                return;
            }

            completed = true;

            GameHUDController hud = FindFirstObjectByType<GameHUDController>();
            if (hud != null)
            {
                hud.HandleLevelComplete();
            }
            else
            {
                GameSessionState.SetState(GameState.LevelComplete);
                GameEvents.RaiseFeedbackMessage("CASE COMPLETE!");
            }
        }
    }
}
