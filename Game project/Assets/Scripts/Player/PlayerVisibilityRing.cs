using LastLight.Core;
using UnityEngine;

public class PlayerVisibilityRing : MonoBehaviour
{
    [SerializeField] private Light visibilityLight;

    private void Awake()
    {
        if (visibilityLight == null)
            visibilityLight = GetComponentInChildren<Light>();

        if (visibilityLight != null)
            visibilityLight.enabled = false;
    }

    private void OnEnable()
    {
        GameEvents.OnBlackoutStarted += EnableRing;
        GameEvents.OnLightsRestored += DisableRing;
    }

    private void OnDisable()
    {
        GameEvents.OnBlackoutStarted -= EnableRing;
        GameEvents.OnLightsRestored -= DisableRing;
    }

    private void EnableRing()
    {
        if (visibilityLight != null)
            visibilityLight.enabled = true;
    }

    private void DisableRing()
    {
        if (visibilityLight != null)
            visibilityLight.enabled = false;
    }
}
