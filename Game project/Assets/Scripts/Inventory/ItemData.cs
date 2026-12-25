using LastLight.Core;
using System;

[Serializable]
public class ItemData
{
    public ItemType Type { get; private set; }
    public string ItemId { get; private set; }
    public string DisplayTitle { get; private set; }
    public string ClueDetailText { get; private set; }

    public ItemData(ItemType type, string id, string title, string detail)
    {
        Type = type;
        ItemId = id;
        DisplayTitle = title;
        ClueDetailText = detail;
    }
}
