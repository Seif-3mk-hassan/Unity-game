using System.Collections.Generic;
using LastLight.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastLight.UI
{

    public class MinecraftInventoryUI
    {
        private readonly Canvas canvas;
        private readonly TMP_FontAsset font;

        private readonly Image[] selectorFrames = new Image[6];
        private readonly TMP_Text[] stackCountTexts = new TMP_Text[6];
        private GameObject hotbarPopupContainer;
        private CanvasGroup hotbarPopupGroup;
        private TMP_Text hotbarPopupText;
        private TMP_Text hotbarPopupSubText;
        private float hotbarPopupTimer;
        private Image[] hudSlotBackgrounds;

        private static Sprite whiteSprite;

        private static Sprite WhiteSprite
        {
            get
            {
                if (whiteSprite == null)
                {
                    Texture2D tex = Texture2D.whiteTexture;
                    whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                }
                return whiteSprite;
            }
        }

        public MinecraftInventoryUI(Canvas targetCanvas, TMP_FontAsset uiFont)
        {
            canvas = targetCanvas;
            font = RuntimeMenusUI.ResolveFont(targetCanvas != null ? targetCanvas.transform : null, uiFont);
        }

        public void StyleBottomHotbar(Image[] slotBackgrounds)
        {
            hudSlotBackgrounds = slotBackgrounds;
            if (slotBackgrounds == null || canvas == null)
            {
                return;
            }

            Transform invPanel = null;
            for (int i = 0; i < slotBackgrounds.Length && i < 6; i++)
            {
                if (slotBackgrounds[i] == null) continue;
                if (invPanel == null) invPanel = slotBackgrounds[i].transform.parent;

                slotBackgrounds[i].color = new Color(0.21f, 0.22f, 0.24f, 0.94f);
                Outline bevel = slotBackgrounds[i].GetComponent<Outline>();
                if (bevel == null) bevel = slotBackgrounds[i].gameObject.AddComponent<Outline>();
                bevel.effectColor = new Color(0.56f, 0.58f, 0.62f, 0.95f);
                bevel.effectDistance = new Vector2(2f, -2f);

                Transform existingFrame = slotBackgrounds[i].transform.Find("McSelectorFrame");
                if (existingFrame == null)
                {
                    GameObject frameGo = new GameObject("McSelectorFrame", typeof(RectTransform), typeof(Image));
                    frameGo.transform.SetParent(slotBackgrounds[i].transform, false);
                    frameGo.transform.SetAsFirstSibling();

                    RectTransform frt = frameGo.GetComponent<RectTransform>();
                    frt.anchorMin = Vector2.zero;
                    frt.anchorMax = Vector2.one;
                    frt.offsetMin = new Vector2(-4f, -4f);
                    frt.offsetMax = new Vector2(4f, 4f);

                    Image frameImg = frameGo.GetComponent<Image>();
                    frameImg.sprite = WhiteSprite;
                    frameImg.color = new Color(0.96f, 0.96f, 0.98f, 1f);
                    frameImg.raycastTarget = false;

                    GameObject innerGo = new GameObject("Inner", typeof(RectTransform), typeof(Image));
                    innerGo.transform.SetParent(frameGo.transform, false);
                    RectTransform irt = innerGo.GetComponent<RectTransform>();
                    irt.anchorMin = Vector2.zero;
                    irt.anchorMax = Vector2.one;
                    irt.offsetMin = new Vector2(4f, 4f);
                    irt.offsetMax = new Vector2(-4f, -4f);
                    Image innerImg = innerGo.GetComponent<Image>();
                    innerImg.sprite = WhiteSprite;
                    innerImg.color = new Color(0.26f, 0.27f, 0.30f, 1f);
                    innerImg.raycastTarget = false;

                    selectorFrames[i] = frameImg;
                }
                else
                {
                    selectorFrames[i] = existingFrame.GetComponent<Image>();
                }

                Transform existingCount = slotBackgrounds[i].transform.Find("McStackCount");
                if (existingCount == null)
                {
                    GameObject countGo = new GameObject("McStackCount", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Outline));
                    countGo.transform.SetParent(slotBackgrounds[i].transform, false);
                    countGo.transform.SetAsLastSibling();

                    RectTransform crt = countGo.GetComponent<RectTransform>();
                    crt.anchorMin = new Vector2(1f, 0f);
                    crt.anchorMax = new Vector2(1f, 0f);
                    crt.pivot = new Vector2(1f, 0f);
                    crt.anchoredPosition = new Vector2(-5f, 3f);
                    crt.sizeDelta = new Vector2(40f, 24f);

                    TMP_Text ctxt = countGo.GetComponent<TextMeshProUGUI>();
                    if (font != null) ctxt.font = font;
                    ctxt.text = "";
                    ctxt.fontSize = 18f;
                    ctxt.fontStyle = FontStyles.Bold;
                    ctxt.alignment = TextAlignmentOptions.BottomRight;
                    ctxt.color = Color.white;
                    ctxt.raycastTarget = false;

                    Outline shadow = countGo.GetComponent<Outline>();
                    shadow.effectColor = new Color(0f, 0f, 0f, 0.95f);
                    shadow.effectDistance = new Vector2(1.5f, -1.5f);

                    stackCountTexts[i] = ctxt;
                }
                else
                {
                    stackCountTexts[i] = existingCount.GetComponent<TMP_Text>();
                }
            }

            if (invPanel != null)
            {
                Image tray = invPanel.GetComponent<Image>();
                if (tray != null)
                {
                    tray.color = new Color(0.10f, 0.11f, 0.13f, 0.88f);
                    Outline trayOutline = tray.GetComponent<Outline>();
                    if (trayOutline == null) trayOutline = tray.gameObject.AddComponent<Outline>();
                    trayOutline.effectColor = new Color(0.45f, 0.47f, 0.52f, 0.9f);
                    trayOutline.effectDistance = new Vector2(2f, -2f);
                }

                if (hotbarPopupContainer == null)
                {
                    hotbarPopupContainer = new GameObject("HotbarItemPopup", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(CanvasGroup));
                    hotbarPopupContainer.transform.SetParent(invPanel, false);
                    RectTransform prt = hotbarPopupContainer.GetComponent<RectTransform>();
                    prt.anchorMin = new Vector2(0.5f, 1f);
                    prt.anchorMax = new Vector2(0.5f, 1f);
                    prt.anchoredPosition = new Vector2(0f, 44f);
                    prt.sizeDelta = new Vector2(460f, 48f);

                    Image pbg = hotbarPopupContainer.GetComponent<Image>();
                    pbg.sprite = WhiteSprite;
                    pbg.color = new Color(0.06f, 0.08f, 0.11f, 0.86f);
                    pbg.raycastTarget = false;

                    Outline poutline = hotbarPopupContainer.GetComponent<Outline>();
                    poutline.effectColor = new Color(0.60f, 0.52f, 0.28f, 0.85f);
                    poutline.effectDistance = new Vector2(1.5f, -1.5f);

                    hotbarPopupGroup = hotbarPopupContainer.GetComponent<CanvasGroup>();
                    hotbarPopupGroup.alpha = 0f;
                    hotbarPopupGroup.blocksRaycasts = false;
                    hotbarPopupGroup.interactable = false;

                    GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
                    titleGo.transform.SetParent(hotbarPopupContainer.transform, false);
                    RectTransform trt = titleGo.GetComponent<RectTransform>();
                    trt.anchorMin = new Vector2(0f, 0.44f);
                    trt.anchorMax = new Vector2(1f, 1f);
                    trt.offsetMin = new Vector2(12f, 0f);
                    trt.offsetMax = new Vector2(-12f, -3f);
                    hotbarPopupText = titleGo.GetComponent<TextMeshProUGUI>();
                    if (font != null) hotbarPopupText.font = font;
                    hotbarPopupText.fontSize = 18f;
                    hotbarPopupText.fontStyle = FontStyles.Bold;
                    hotbarPopupText.alignment = TextAlignmentOptions.Center;
                    hotbarPopupText.textWrappingMode = TextWrappingModes.NoWrap;
                    hotbarPopupText.overflowMode = TextOverflowModes.Ellipsis;
                    hotbarPopupText.color = new Color(0.98f, 0.94f, 0.80f, 1f);
                    hotbarPopupText.raycastTarget = false;

                    GameObject subGo = new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
                    subGo.transform.SetParent(hotbarPopupContainer.transform, false);
                    RectTransform srt = subGo.GetComponent<RectTransform>();
                    srt.anchorMin = new Vector2(0f, 0f);
                    srt.anchorMax = new Vector2(1f, 0.46f);
                    srt.offsetMin = new Vector2(12f, 3f);
                    srt.offsetMax = new Vector2(-12f, 0f);
                    hotbarPopupSubText = subGo.GetComponent<TextMeshProUGUI>();
                    if (font != null) hotbarPopupSubText.font = font;
                    hotbarPopupSubText.fontSize = 13f;
                    hotbarPopupSubText.fontStyle = FontStyles.Normal;
                    hotbarPopupSubText.alignment = TextAlignmentOptions.Center;
                    hotbarPopupSubText.textWrappingMode = TextWrappingModes.NoWrap;
                    hotbarPopupSubText.overflowMode = TextOverflowModes.Ellipsis;
                    hotbarPopupSubText.color = new Color(0.76f, 0.80f, 0.86f, 1f);
                    hotbarPopupSubText.raycastTarget = false;

                    hotbarPopupContainer.SetActive(false);
                }
            }
        }

        public void UpdateHotbarSelectionVisual(int selectedIndex)
        {
            for (int i = 0; i < selectorFrames.Length; i++)
            {
                if (selectorFrames[i] != null)
                {
                    selectorFrames[i].gameObject.SetActive(i == selectedIndex);
                }

                if (hudSlotBackgrounds != null && i < hudSlotBackgrounds.Length && hudSlotBackgrounds[i] != null)
                {
                    hudSlotBackgrounds[i].color = (i == selectedIndex)
                        ? new Color(0.32f, 0.34f, 0.38f, 0.98f)
                        : new Color(0.20f, 0.21f, 0.24f, 0.92f);
                }
            }
        }

        public void UpdateStackCounts(IReadOnlyList<InventorySlotData> slots)
        {
            for (int i = 0; i < stackCountTexts.Length; i++)
            {
                if (stackCountTexts[i] == null) continue;

                if (slots != null && i < slots.Count && slots[i].IsOccupied && slots[i].EffectiveCount > 1)
                {
                    stackCountTexts[i].text = slots[i].EffectiveCount.ToString();
                    stackCountTexts[i].transform.SetAsLastSibling();
                }
                else
                {
                    stackCountTexts[i].text = "";
                }
            }
        }

        public void ShowHotbarItemPopup(string title, string subtitle = "")
        {
            if (hotbarPopupContainer == null || hotbarPopupText == null || hotbarPopupGroup == null)
            {
                return;
            }

            if (string.IsNullOrEmpty(title))
            {
                hotbarPopupTimer = 0f;
                hotbarPopupGroup.alpha = 0f;
                hotbarPopupContainer.SetActive(false);
                return;
            }

            hotbarPopupText.text = title;
            if (hotbarPopupSubText != null)
            {
                hotbarPopupSubText.text = string.IsNullOrEmpty(subtitle) ? "" : subtitle;
            }

            hotbarPopupTimer = 2.4f;
            hotbarPopupGroup.alpha = 1f;
            hotbarPopupContainer.SetActive(true);
        }

        public void Tick()
        {
            if (hotbarPopupContainer != null && hotbarPopupGroup != null && hotbarPopupTimer > 0f)
            {
                hotbarPopupTimer -= Time.unscaledDeltaTime;
                if (hotbarPopupTimer <= 0f)
                {
                    hotbarPopupGroup.alpha = 0f;
                    hotbarPopupContainer.SetActive(false);
                }
                else
                {
                    hotbarPopupGroup.alpha = Mathf.Clamp01(hotbarPopupTimer / 0.65f);
                }
            }
        }
    }
}
