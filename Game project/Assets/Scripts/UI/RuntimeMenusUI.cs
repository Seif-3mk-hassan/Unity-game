using System;
using LastLight.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LastLight.UI
{

    public static class RuntimeMenusUI
    {
        public sealed class OptionsPanelHandle
        {
            public GameObject Root;
            public Action RefreshValues;
        }

        public sealed class SummaryPanelHandle
        {
            public GameObject Root;
            public TMP_Text TitleText;
            public TMP_Text BodyText;
        }

        private static Sprite cachedWhiteSprite;

        private static Sprite GetWhiteSprite()
        {
            if (cachedWhiteSprite == null)
            {
                Texture2D tex = Texture2D.whiteTexture;
                cachedWhiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
            return cachedWhiteSprite;
        }

        public static TMP_FontAsset ResolveFont(Transform canvasRoot, TMP_FontAsset preferred = null)
        {
            if (preferred != null)
            {
                return preferred;
            }

            if (canvasRoot != null)
            {
                TMP_Text anyTmp = canvasRoot.GetComponentInChildren<TMP_Text>(true);
                if (anyTmp != null && anyTmp.font != null)
                {
                    return anyTmp.font;
                }
            }

            return TMP_Settings.defaultFontAsset;
        }

        public static Button CloneStyledButton(
            Button template,
            Transform parent,
            string objectName,
            string label,
            Vector2 anchoredPos,
            Vector2 size,
            Action onClick)
        {
            Button btn = UnityEngine.Object.Instantiate(template, parent);
            btn.gameObject.name = objectName;
            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener(() => onClick?.Invoke());

            RectTransform rt = btn.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = anchoredPos;
                rt.sizeDelta = size;
            }

            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>(true);
            if (txt != null)
            {
                txt.text = label;
            }

            return btn;
        }

        public static OptionsPanelHandle CreateOptionsPanel(Transform canvasParent, TMP_FontAsset font, Action onBack)
        {
            TMP_FontAsset resolvedFont = ResolveFont(canvasParent, font);
            GameObject overlay = CreateOverlayBackdrop("OptionsPanel", canvasParent, new Color(0.03f, 0.04f, 0.06f, 0.90f));
            GameObject card = CreateCard("OptionsCard", overlay.transform, new Vector2(640f, 560f),
                new Color(0.09f, 0.11f, 0.15f, 0.98f), new Color(0.75f, 0.60f, 0.25f, 0.85f));

            CreateLabel("OptionsTitle", card.transform, resolvedFont, "OPTIONS & SETTINGS", 30, FontStyles.Bold,
                new Color(0.95f, 0.82f, 0.42f, 1f), new Vector2(0f, 232f), new Vector2(560f, 44f), TextAlignmentOptions.Center);

            TMP_Text volVal = null;
            Slider volSlider = CreateSettingSlider(card.transform, resolvedFont, "Master Volume", 160f, 0f, 1f, GameSettings.MasterVolume,
                v =>
                {
                    GameSettings.SetMasterVolume(v);
                    if (volVal != null) volVal.text = Mathf.RoundToInt(v * 100f) + "%";
                }, out volVal);

            TMP_Text sensVal = null;
            Slider sensSlider = CreateSettingSlider(card.transform, resolvedFont, "Mouse Sensitivity", 95f, 60f, 360f, GameSettings.MouseSensitivity,
                v =>
                {
                    GameSettings.SetMouseSensitivity(v);
                    if (sensVal != null) sensVal.text = Mathf.RoundToInt(v).ToString();
                }, out sensVal);

            TMP_Text fovVal = null;
            Slider fovSlider = CreateSettingSlider(card.transform, resolvedFont, "Field of View", 30f, 55f, 95f, GameSettings.FieldOfView,
                v =>
                {
                    GameSettings.SetFieldOfView(v);
                    if (fovVal != null) fovVal.text = Mathf.RoundToInt(v) + "°";
                }, out fovVal);

            TMP_Text invertBtnText = null;
            CreateSettingCycleButton(card.transform, resolvedFont, "Invert Look Y-Axis", -35f,
                () => GameSettings.InvertY ? "ON" : "OFF",
                () => GameSettings.SetInvertY(!GameSettings.InvertY),
                out invertBtnText);

            TMP_Text qualityBtnText = null;
            CreateSettingCycleButton(card.transform, resolvedFont, "Graphics Quality", -98f,
                () =>
                {
                    string[] names = QualitySettings.names;
                    if (names != null && names.Length > 0)
                    {
                        return names[Mathf.Clamp(GameSettings.QualityIndex, 0, names.Length - 1)];
                    }
                    return "Level " + GameSettings.QualityIndex;
                },
                () =>
                {
                    int len = QualitySettings.names != null && QualitySettings.names.Length > 0 ? QualitySettings.names.Length : 1;
                    GameSettings.SetQualityIndex((GameSettings.QualityIndex + 1) % len);
                },
                out qualityBtnText);

            TMP_Text fullscreenBtnText = null;
            CreateSettingCycleButton(card.transform, resolvedFont, "Display Mode", -161f,
                () => GameSettings.IsFullscreen ? "Fullscreen" : "Windowed",
                () => GameSettings.SetFullscreen(!GameSettings.IsFullscreen),
                out fullscreenBtnText);

            Action refresh = () =>
            {
                GameSettings.EnsureLoaded();
                if (volSlider != null) volSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
                if (volVal != null) volVal.text = Mathf.RoundToInt(GameSettings.MasterVolume * 100f) + "%";

                if (sensSlider != null) sensSlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
                if (sensVal != null) sensVal.text = Mathf.RoundToInt(GameSettings.MouseSensitivity).ToString();

                if (fovSlider != null) fovSlider.SetValueWithoutNotify(GameSettings.FieldOfView);
                if (fovVal != null) fovVal.text = Mathf.RoundToInt(GameSettings.FieldOfView) + "°";

                if (invertBtnText != null) invertBtnText.text = GameSettings.InvertY ? "ON" : "OFF";

                if (qualityBtnText != null)
                {
                    string[] names = QualitySettings.names;
                    qualityBtnText.text = (names != null && names.Length > 0)
                        ? names[Mathf.Clamp(GameSettings.QualityIndex, 0, names.Length - 1)]
                        : "Level " + GameSettings.QualityIndex;
                }

                if (fullscreenBtnText != null) fullscreenBtnText.text = GameSettings.IsFullscreen ? "Fullscreen" : "Windowed";
            };

            CreateActionButton("ResetDefaultsButton", card.transform, resolvedFont, "Reset Defaults",
                new Vector2(-135f, -230f), new Vector2(220f, 48f),
                new Color(0.26f, 0.28f, 0.34f, 1f),
                () =>
                {
                    GameSettings.ResetToDefaults();
                    refresh();
                });

            CreateActionButton("BackButton", card.transform, resolvedFont, "Back",
                new Vector2(135f, -230f), new Vector2(220f, 48f),
                new Color(0.72f, 0.56f, 0.18f, 1f),
                () => onBack?.Invoke());

            refresh();
            overlay.SetActive(false);

            return new OptionsPanelHandle
            {
                Root = overlay,
                RefreshValues = refresh
            };
        }

        public static GameObject CreatePausePanel(
            Transform canvasParent,
            TMP_FontAsset font,
            Action onResume,
            Action onOptions,
            Action onRestart,
            Action onMainMenu)
        {
            TMP_FontAsset resolvedFont = ResolveFont(canvasParent, font);
            GameObject overlay = CreateOverlayBackdrop("PausePanel", canvasParent, new Color(0.02f, 0.03f, 0.05f, 0.84f));
            GameObject card = CreateCard("PauseCard", overlay.transform, new Vector2(460f, 470f),
                new Color(0.08f, 0.10f, 0.14f, 0.98f), new Color(0.75f, 0.60f, 0.25f, 0.8f));

            CreateLabel("PauseTitle", card.transform, resolvedFont, "GAME PAUSED", 32, FontStyles.Bold,
                new Color(0.95f, 0.82f, 0.42f, 1f), new Vector2(0f, 175f), new Vector2(400f, 46f), TextAlignmentOptions.Center);

            CreateActionButton("ResumeButton", card.transform, resolvedFont, "Resume Case",
                new Vector2(0f, 92f), new Vector2(300f, 52f), new Color(0.72f, 0.56f, 0.18f, 1f), onResume);

            CreateActionButton("PauseOptionsButton", card.transform, resolvedFont, "Options",
                new Vector2(0f, 22f), new Vector2(300f, 52f), new Color(0.22f, 0.26f, 0.34f, 1f), onOptions);

            CreateActionButton("PauseRestartButton", card.transform, resolvedFont, "Restart Level",
                new Vector2(0f, -48f), new Vector2(300f, 52f), new Color(0.22f, 0.26f, 0.34f, 1f), onRestart);

            CreateActionButton("PauseMenuButton", card.transform, resolvedFont, "Main Menu",
                new Vector2(0f, -118f), new Vector2(300f, 52f), new Color(0.45f, 0.18f, 0.18f, 1f), onMainMenu);

            CreateLabel("PauseHint", card.transform, resolvedFont, "Press Esc to Resume", 16, FontStyles.Normal,
                new Color(0.75f, 0.78f, 0.84f, 1f), new Vector2(0f, -188f), new Vector2(380f, 30f), TextAlignmentOptions.Center);

            overlay.SetActive(false);
            return overlay;
        }

        public static SummaryPanelHandle CreateGameOverPanel(
            Transform canvasParent,
            TMP_FontAsset font,
            Action onRetry,
            Action onMainMenu)
        {
            TMP_FontAsset resolvedFont = ResolveFont(canvasParent, font);
            GameObject overlay = CreateOverlayBackdrop("GameOverPanel", canvasParent, new Color(0.14f, 0.02f, 0.02f, 0.88f));
            GameObject card = CreateCard("GameOverCard", overlay.transform, new Vector2(540f, 410f),
                new Color(0.11f, 0.06f, 0.07f, 0.98f), new Color(0.86f, 0.24f, 0.24f, 0.9f));

            TMP_Text title = CreateLabel("GameOverTitle", card.transform, resolvedFont, "CAUGHT IN THE DARK", 34, FontStyles.Bold,
                new Color(0.96f, 0.32f, 0.30f, 1f), new Vector2(0f, 140f), new Vector2(480f, 48f), TextAlignmentOptions.Center);

            TMP_Text body = CreateLabel("GameOverBody", card.transform, resolvedFont,
                "The culprit reached you before you could escape.", 19, FontStyles.Normal,
                new Color(0.92f, 0.92f, 0.94f, 1f), new Vector2(0f, 36f), new Vector2(470f, 120f), TextAlignmentOptions.Center);

            CreateActionButton("RetryButton", card.transform, resolvedFont, "Retry Level (R)",
                new Vector2(-120f, -110f), new Vector2(210f, 54f), new Color(0.75f, 0.25f, 0.22f, 1f), onRetry);

            CreateActionButton("GameOverMenuButton", card.transform, resolvedFont, "Main Menu (M)",
                new Vector2(120f, -110f), new Vector2(210f, 54f), new Color(0.24f, 0.27f, 0.33f, 1f), onMainMenu);

            overlay.SetActive(false);
            return new SummaryPanelHandle { Root = overlay, TitleText = title, BodyText = body };
        }

        public static SummaryPanelHandle CreateLevelCompletePanel(
            Transform canvasParent,
            TMP_FontAsset font,
            Action onNextLevel,
            Action onReplay,
            Action onMainMenu)
        {
            TMP_FontAsset resolvedFont = ResolveFont(canvasParent, font);
            GameObject overlay = CreateOverlayBackdrop("LevelCompletePanel", canvasParent, new Color(0.02f, 0.04f, 0.06f, 0.90f));
            GameObject card = CreateCard("LevelCompleteCard", overlay.transform, new Vector2(740f, 520f),
                new Color(0.08f, 0.11f, 0.15f, 0.98f), new Color(0.84f, 0.68f, 0.26f, 0.92f));

            TMP_Text title = CreateLabel("CaseCompleteTitle", card.transform, resolvedFont, "CASE CLOSED", 32, FontStyles.Bold,
                new Color(0.96f, 0.82f, 0.36f, 1f), new Vector2(0f, 205f), new Vector2(680f, 46f), TextAlignmentOptions.Center);

            TMP_Text body = CreateLabel("CaseCompleteBody", card.transform, resolvedFont, "", 19, FontStyles.Normal,
                new Color(0.92f, 0.94f, 0.97f, 1f), new Vector2(0f, 22f), new Vector2(660f, 280f), TextAlignmentOptions.TopLeft);

            CreateActionButton("NextCaseButton", card.transform, resolvedFont, "Next Case (Enter)",
                new Vector2(-215f, -192f), new Vector2(205f, 52f), new Color(0.74f, 0.58f, 0.18f, 1f), onNextLevel);

            CreateActionButton("ReplayCaseButton", card.transform, resolvedFont, "Replay (R)",
                new Vector2(0f, -192f), new Vector2(180f, 52f), new Color(0.24f, 0.27f, 0.33f, 1f), onReplay);

            CreateActionButton("CaseMenuButton", card.transform, resolvedFont, "Main Menu (M)",
                new Vector2(215f, -192f), new Vector2(205f, 52f), new Color(0.24f, 0.27f, 0.33f, 1f), onMainMenu);

            overlay.SetActive(false);
            return new SummaryPanelHandle { Root = overlay, TitleText = title, BodyText = body };
        }

        public static SummaryPanelHandle CreateEndingPanel(
            Transform canvasParent,
            TMP_FontAsset font,
            Action onPlayAgain,
            Action onMainMenu,
            Action onQuit)
        {
            TMP_FontAsset resolvedFont = ResolveFont(canvasParent, font);
            GameObject overlay = CreateOverlayBackdrop("EndingPanel", canvasParent, new Color(0.01f, 0.02f, 0.04f, 0.95f));
            GameObject card = CreateCard("EndingCard", overlay.transform, new Vector2(820f, 580f),
                new Color(0.07f, 0.09f, 0.13f, 0.99f), new Color(0.88f, 0.72f, 0.28f, 0.95f));

            CreateLabel("EndingEyebrow", card.transform, resolvedFont, "LAST LIGHT — FINAL ENDING", 18, FontStyles.Bold,
                new Color(0.72f, 0.80f, 0.92f, 1f), new Vector2(0f, 245f), new Vector2(740f, 28f), TextAlignmentOptions.Center);

            TMP_Text title = CreateLabel("EndingTitle", card.transform, resolvedFont, "THE TRUTH IS OUT. YOU SURVIVED.", 32, FontStyles.Bold,
                new Color(0.98f, 0.84f, 0.38f, 1f), new Vector2(0f, 202f), new Vector2(760f, 46f), TextAlignmentOptions.Center);

            TMP_Text body = CreateLabel("EndingBody", card.transform, resolvedFont, "", 18, FontStyles.Normal,
                new Color(0.92f, 0.94f, 0.97f, 1f), new Vector2(0f, 10f), new Vector2(730f, 320f), TextAlignmentOptions.TopLeft);

            CreateActionButton("PlayAgainButton", card.transform, resolvedFont, "Play Again (Case 1)",
                new Vector2(-240f, -222f), new Vector2(220f, 54f), new Color(0.74f, 0.58f, 0.18f, 1f), onPlayAgain);

            CreateActionButton("EndingMenuButton", card.transform, resolvedFont, "Main Menu (M)",
                new Vector2(0f, -222f), new Vector2(205f, 54f), new Color(0.24f, 0.28f, 0.35f, 1f), onMainMenu);

            CreateActionButton("EndingQuitButton", card.transform, resolvedFont, "Quit Game",
                new Vector2(240f, -222f), new Vector2(205f, 54f), new Color(0.46f, 0.18f, 0.18f, 1f), onQuit);

            overlay.SetActive(false);
            return new SummaryPanelHandle { Root = overlay, TitleText = title, BodyText = body };
        }

        private static GameObject CreateOverlayBackdrop(string name, Transform parent, Color bgColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            img.sprite = GetWhiteSprite();
            img.color = bgColor;
            return go;
        }

        private static GameObject CreateCard(string name, Transform parent, Vector2 size, Color bgColor, Color borderColor)
        {
            GameObject borderGo = new GameObject(name + "_Border", typeof(RectTransform), typeof(Image));
            borderGo.transform.SetParent(parent, false);
            RectTransform brt = borderGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 0.5f);
            brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = size + new Vector2(4f, 4f);
            Image bimg = borderGo.GetComponent<Image>();
            bimg.sprite = GetWhiteSprite();
            bimg.color = borderColor;

            GameObject cardGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(borderGo.transform, false);
            RectTransform crt = cardGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = size;
            Image cimg = cardGo.GetComponent<Image>();
            cimg.sprite = GetWhiteSprite();
            cimg.color = bgColor;
            return cardGo;
        }

        public static TMP_Text CreateLabel(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string text,
            float fontSize,
            FontStyles style,
            Color color,
            Vector2 anchoredPos,
            Vector2 size,
            TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static Button CreateActionButton(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string label,
            Vector2 anchoredPos,
            Vector2 size,
            Color baseColor,
            Action onClick)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            img.sprite = GetWhiteSprite();
            img.color = Color.white;

            Button btn = go.GetComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = baseColor;
            cb.highlightedColor = Color.Lerp(baseColor, Color.white, 0.22f);
            cb.pressedColor = Color.Lerp(baseColor, Color.black, 0.20f);
            cb.selectedColor = cb.highlightedColor;
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick?.Invoke());

            CreateLabel("Label", go.transform, font, label, 20, FontStyles.Bold,
                Color.white, Vector2.zero, size - new Vector2(12f, 8f), TextAlignmentOptions.Center);

            return btn;
        }

        private static Slider CreateSettingSlider(
            Transform parent,
            TMP_FontAsset font,
            string label,
            float posY,
            float minVal,
            float maxVal,
            float initialVal,
            Action<float> onChanged,
            out TMP_Text valueLabel)
        {
            CreateLabel(label + "_Label", parent, font, label, 20, FontStyles.Normal,
                new Color(0.92f, 0.93f, 0.96f, 1f), new Vector2(-150f, posY), new Vector2(240f, 34f), TextAlignmentOptions.Left);

            valueLabel = CreateLabel(label + "_Value", parent, font, "", 19, FontStyles.Bold,
                new Color(0.95f, 0.82f, 0.42f, 1f), new Vector2(230f, posY), new Vector2(90f, 34f), TextAlignmentOptions.Right);

            GameObject sliderGo = new GameObject(label + "_Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(parent, false);
            RectTransform srt = sliderGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.5f, 0.5f);
            srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(72f, posY);
            srt.sizeDelta = new Vector2(200f, 24f);

            GameObject bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(sliderGo.transform, false);
            RectTransform bgrt = bgGo.GetComponent<RectTransform>();
            bgrt.anchorMin = new Vector2(0f, 0.25f);
            bgrt.anchorMax = new Vector2(1f, 0.75f);
            bgrt.offsetMin = Vector2.zero;
            bgrt.offsetMax = Vector2.zero;
            Image bgImg = bgGo.GetComponent<Image>();
            bgImg.sprite = GetWhiteSprite();
            bgImg.color = new Color(0.20f, 0.23f, 0.29f, 1f);

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform fart = fillArea.GetComponent<RectTransform>();
            fart.anchorMin = new Vector2(0f, 0.25f);
            fart.anchorMax = new Vector2(1f, 0.75f);
            fart.offsetMin = Vector2.zero;
            fart.offsetMax = Vector2.zero;

            GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(fillArea.transform, false);
            RectTransform frt = fillGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            Image fillImg = fillGo.GetComponent<Image>();
            fillImg.sprite = GetWhiteSprite();
            fillImg.color = new Color(0.84f, 0.66f, 0.22f, 1f);

            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            RectTransform hart = handleArea.GetComponent<RectTransform>();
            hart.anchorMin = Vector2.zero;
            hart.anchorMax = Vector2.one;
            hart.offsetMin = new Vector2(8f, 0f);
            hart.offsetMax = new Vector2(-8f, 0f);

            GameObject handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleGo.transform.SetParent(handleArea.transform, false);
            RectTransform hrt = handleGo.GetComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(18f, 26f);
            Image handleImg = handleGo.GetComponent<Image>();
            handleImg.sprite = GetWhiteSprite();
            handleImg.color = Color.white;

            Slider slider = sliderGo.GetComponent<Slider>();
            slider.fillRect = frt;
            slider.handleRect = hrt;
            slider.targetGraphic = handleImg;
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.SetValueWithoutNotify(initialVal);
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));

            return slider;
        }

        private static Button CreateSettingCycleButton(
            Transform parent,
            TMP_FontAsset font,
            string label,
            float posY,
            Func<string> getText,
            Action onToggle,
            out TMP_Text buttonLabel)
        {
            CreateLabel(label + "_Label", parent, font, label, 20, FontStyles.Normal,
                new Color(0.92f, 0.93f, 0.96f, 1f), new Vector2(-150f, posY), new Vector2(240f, 36f), TextAlignmentOptions.Left);

            Button btn = CreateActionButton(label + "_Button", parent, font, getText(),
                new Vector2(130f, posY), new Vector2(210f, 40f),
                new Color(0.20f, 0.24f, 0.31f, 1f),
                null);

            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>(true);
            buttonLabel = txt;
            btn.onClick.AddListener(() =>
            {
                onToggle?.Invoke();
                if (txt != null)
                {
                    txt.text = getText();
                }
            });
            return btn;
        }
    }
}
