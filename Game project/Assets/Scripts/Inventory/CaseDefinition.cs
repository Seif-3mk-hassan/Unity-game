using LastLight.Core;
using System;
using UnityEngine;

[Serializable]
public class ClueDefinition
{
    public string id;
    public string title;
    [TextArea(3, 8)] public string detail;
}

[CreateAssetMenu(menuName = "Last Light/Case File")]
public class CaseDefinition : ScriptableObject
{
    public string caseTitle;
    public string nextScene;
    public string exitHint = "southwest exit";
    [TextArea(3, 8)] public string briefing;
    [TextArea(3, 10)] public string conclusion;
    public ClueDefinition[] keyClues;
    public ClueDefinition[] decoyClues;

    public bool HasEnoughClues(int keys, int decoys)
    {
        if (!Valid(keyClues, keys) || !Valid(decoyClues, decoys)) return false;
        var ids = new System.Collections.Generic.HashSet<string>();
        for (int i = 0; i < keys; i++) if (!ids.Add(keyClues[i].id)) return false;
        for (int i = 0; i < decoys; i++) if (!ids.Add(decoyClues[i].id)) return false;
        return true;
    }

    private bool Valid(ClueDefinition[] clues, int count)
    {
        if (clues == null || clues.Length < count) return false;
        for (int i = 0; i < count; i++)
            if (clues[i] == null || string.IsNullOrWhiteSpace(clues[i].id) ||
                string.IsNullOrWhiteSpace(clues[i].title) || string.IsNullOrWhiteSpace(clues[i].detail)) return false;
        return true;
    }
}
