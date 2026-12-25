using LastLight.Core;
using UnityEngine;

public static class GameplayGate
{
    public static System.Func<bool> IsPlaying;
    public static bool IsGameplayActive =>
        Time.timeScale > 0f && GameSessionState.IsGameplayActive && (IsPlaying == null || IsPlaying());

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetGate() { IsPlaying = null; }
}
