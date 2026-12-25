using LastLight.Core;
using UnityEngine;

public class WorldItem : MonoBehaviour, IWorldItem
{
    public ItemType Type => type;
    public string ItemId => itemId;
    public string DisplayTitle => displayTitle;
    public string ClueDetailText => clueDetailText;
    public ItemType type;
    public string itemId;
    public string displayTitle;
    [TextArea] public string clueDetailText;
    public bool IsCollected { get; private set; }

    public ItemData GetData()
    {
        return new ItemData(type, itemId, displayTitle, clueDetailText);
    }

    public void SetData(ItemData data)
    {
        type = data.Type;
        itemId = data.ItemId;
        displayTitle = data.DisplayTitle;
        clueDetailText = data.ClueDetailText;
        IsCollected = false;
    }

    public void Collect()
    {
        IsCollected = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
