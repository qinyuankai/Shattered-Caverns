using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class GameInterfaceBuilder
{
    private const string ApplicationPrefabPath = "Assets/Resources/GameApplication.prefab";
    private const string StartPromptText = "PRESS ANY KEY TO START";
    private const float StartPromptFontSize = 26f;
    private static readonly Color StartPromptColor = new Color(0.97f, 0.86f, 0.68f);
    private const string MainMenuBackgroundPath = "Assets/Art/Backgrounds/MainMenuCaveBackground.png";
    private const string MainMenuQuitIconPath = "Assets/Art/UI/MainMenuQuitIcon.png";
    private const string PauseCardPath = "Assets/Art/UI/PauseMenuCard.png";
    private const string StoneButtonPath = "Assets/Art/UI/MainMenuStoneButton.png";
    private const string ChunkNavigationArrowPath = "Assets/Art/UI/ChunkNavigationArrow.png";
    private const string ChunkInteractionArtPath = "Assets/Art/UI/ChunkInteraction/";
    private static TMP_FontAsset font;
    private static readonly Color Ink = new Color(0.035f, 0.065f, 0.09f);
    private static readonly Color GameplayOverlay = new Color(0.07f, 0.045f, 0.03f, 0.67f);
    private static readonly Color Surface = new Color(0.075f, 0.13f, 0.16f);
    private static readonly Color Accent = new Color(0.5f, 0.87f, 0.72f);
    private static readonly Color Gold = new Color(0.91f, 0.66f, 0.29f);
    private static readonly Color White = new Color(0.9f, 0.94f, 0.91f);
    private static readonly Color Muted = new Color(0.55f, 0.68f, 0.69f);

    [MenuItem("Tools/Shattered Caverns/Build Game Interface")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ApplicationPrefabPath) != null)
        {
            Debug.LogWarning("GameApplication already exists. Edit the existing prefab instead of regenerating it.");
            return;
        }

        GameConfiguration configuration = AssetDatabase.LoadAssetAtPath<GameConfiguration>("Assets/Settings/GameConfiguration.asset");
        font = TMP_Settings.defaultFontAsset;
        if (configuration == null || font == null)
        {
            Debug.LogError("Rebuilding GameApplication requires the existing game configuration and a default TextMeshPro font asset.");
            return;
        }

        BuildApplication(configuration);
        AssetDatabase.SaveAssets();
        Debug.Log("GameApplication created using the existing project configuration.");
    }

    [MenuItem("Tools/Shattered Caverns/Apply Responsive Layout")]
    public static void ApplyResponsiveLayout()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        GameObject root = PrefabUtility.LoadPrefabContents(ApplicationPrefabPath);
        try
        {
            CanvasScaler scaler = root.GetComponentInChildren<CanvasScaler>(true);
            RectTransform pause = root.transform.Find("GameCanvas/GameHUD/PauseButton") as RectTransform;
            RectTransform prompt = root.transform.Find("GameCanvas/MainMenuPanel/StartPrompt") as RectTransform;
            if (scaler == null || pause == null || prompt == null)
            {
                Debug.LogError("GameApplication is missing the CanvasScaler, PauseButton or StartPrompt.");
                return;
            }

            scaler.matchWidthOrHeight = 1f;
            PositionHudPauseButton(pause);
            PositionStartPrompt(prompt);
            PrefabUtility.SaveAsPrefabAsset(root, ApplicationPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    [MenuItem("Tools/Shattered Caverns/Apply Main Menu Redesign %#m")]
    public static void ApplyMainMenuRedesign()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        ConfigureMainMenuBackground();
        GameObject root = PrefabUtility.LoadPrefabContents(ApplicationPrefabPath);
        try
        {
            Transform mainMenu = root.transform.Find("GameCanvas/MainMenuPanel");
            GameInterfaceController ui = root.GetComponentInChildren<GameInterfaceController>(true);
            ApplyMainMenuStyle(mainMenu, ui);
            Assign(ui, "continueLabel",
                mainMenu.Find("ContinueButton/Label").GetComponent<TMP_Text>());
            PrefabUtility.SaveAsPrefabAsset(root, ApplicationPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("Main menu redesign applied.");
    }

    [MenuItem("Tools/Shattered Caverns/Apply Settings Redesign")]
    public static void ApplySettingsRedesign()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        GameObject root = PrefabUtility.LoadPrefabContents(ApplicationPrefabPath);
        try
        {
            Transform settings = root.transform.Find("GameCanvas/SettingsPanel");
            ApplySettingsStyle(settings);
            PrefabUtility.SaveAsPrefabAsset(root, ApplicationPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("Settings redesign applied.");
    }

    [MenuItem("Tools/Shattered Caverns/Apply Pause Redesign")]
    public static void ApplyPauseRedesign()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        GameObject root = PrefabUtility.LoadPrefabContents(ApplicationPrefabPath);
        try
        {
            GameInterfaceController ui = root.GetComponentInChildren<GameInterfaceController>(true);
            ApplyPauseStyle(root.transform.Find("GameCanvas/PausePanel"), ui);
            PrefabUtility.SaveAsPrefabAsset(root, ApplicationPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("Pause redesign applied.");
    }

    [MenuItem("Tools/Shattered Caverns/Apply Result Redesign")]
    public static void ApplyResultRedesign()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        GameObject root = PrefabUtility.LoadPrefabContents(ApplicationPrefabPath);
        try
        {
            GameInterfaceController ui = root.GetComponentInChildren<GameInterfaceController>(true);
            ApplyResultStyle(root.transform.Find("GameCanvas/ResultPanel"), ui);
            PrefabUtility.SaveAsPrefabAsset(root, ApplicationPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("Result redesign applied.");
    }

    [MenuItem("Tools/Shattered Caverns/Apply HUD Redesign")]
    public static void ApplyHudRedesign()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        GameObject root = PrefabUtility.LoadPrefabContents(ApplicationPrefabPath);
        try
        {
            ApplyHudStyle(root.transform.Find("GameCanvas/GameHUD"));
            PrefabUtility.SaveAsPrefabAsset(root, ApplicationPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("HUD redesign applied.");
    }

    [MenuItem("Tools/Shattered Caverns/Apply Interface Polish")]
    public static void ApplyInterfacePolish()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        GameObject root = PrefabUtility.LoadPrefabContents(ApplicationPrefabPath);
        try
        {
            CanvasScaler scaler = root.GetComponentInChildren<CanvasScaler>(true);
            scaler.matchWidthOrHeight = 1f;
            ApplyInterfacePolish(scaler.transform);
            PrefabUtility.SaveAsPrefabAsset(root, ApplicationPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("Interface polish applied.");
    }

    private static void ApplyInterfacePolish(Transform canvas)
    {
        string[] panelNames = { "MainMenuPanel", "LevelSelectPanel", "SettingsPanel", "PausePanel", "ChunkCollectionPanel", "ResultPanel" };
        foreach (string panelName in panelNames)
        {
            Transform panel = canvas.Find(panelName);
            if (panel != null && panel.GetComponent<CanvasGroup>() == null) panel.gameObject.AddComponent<CanvasGroup>();
        }

        Transform mainMenu = canvas.Find("MainMenuPanel");
        foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
            if (mainMenu == null || !button.transform.IsChildOf(mainMenu)) ApplyUnifiedButtonState(button);
    }

    private static void ApplyUnifiedButtonState(Button button)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.82f, 1f, 0.94f);
        colors.selectedColor = new Color(0.91f, 0.72f, 0.4f);
        colors.pressedColor = new Color(0.58f, 0.76f, 0.69f);
        colors.disabledColor = new Color(0.42f, 0.47f, 0.48f, 0.48f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;
        button.colors = colors;
    }

    private static void ConfigureMainMenuBackground()
    {
        TextureImporter importer = AssetImporter.GetAtPath(MainMenuBackgroundPath) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static void ApplyMainMenuStyle(Transform mainMenu, GameInterfaceController ui)
    {
        Sprite backgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuBackgroundPath);
        Transform oldIllustration = mainMenu.Find("CavernIllustration");
        if (oldIllustration != null) Object.DestroyImmediate(oldIllustration.gameObject);

        Transform existingBackground = mainMenu.Find("Background");
        GameObject background = existingBackground == null
            ? new GameObject("Background", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter))
            : existingBackground.gameObject;
        background.transform.SetParent(mainMenu, false);
        background.transform.SetAsFirstSibling();
        Stretch(background.GetComponent<RectTransform>());
        Image backgroundImage = background.GetComponent<Image>();
        backgroundImage.sprite = backgroundSprite;
        backgroundImage.color = Color.white;
        backgroundImage.raycastTarget = false;
        AspectRatioFitter fitter = background.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = backgroundSprite == null ? 16f / 9f : backgroundSprite.rect.width / backgroundSprite.rect.height;

        Transform shade = mainMenu.Find("MenuShade");
        if (shade != null) shade.gameObject.SetActive(false);

        foreach (string name in new[] { "Eyebrow", "Subtitle", "Footer", "StartButton" })
        {
            Transform decoration = mainMenu.Find(name);
            if (decoration != null) Object.DestroyImmediate(decoration.gameObject);
        }

        Transform title = mainMenu.Find("Title");
        if (title != null) Object.DestroyImmediate(title.gameObject);

        foreach (string name in new[] { "ContinueButton", "LevelsButton", "SettingsButton" })
        {
            Transform alternateButton = mainMenu.Find(name);
            if (alternateButton != null) alternateButton.gameObject.SetActive(false);
        }

        TextMeshProUGUI prompt = mainMenu.Find("StartPrompt")?.GetComponent<TextMeshProUGUI>();
        if (prompt == null)
        {
            prompt = Text(mainMenu, "StartPrompt", StartPromptText, Vector2.zero, Vector2.zero,
                StartPromptFontSize, StartPromptColor);
        }

        prompt.font = mainMenu.Find("ContinueButton/Label").GetComponent<TMP_Text>().font;
        prompt.text = StartPromptText;
        prompt.fontSize = StartPromptFontSize;
        prompt.color = StartPromptColor;
        prompt.alignment = TextAlignmentOptions.Center;
        prompt.enableWordWrapping = false;
        prompt.raycastTarget = false;
        PositionStartPrompt(prompt.rectTransform);
        ApplyMainMenuQuit(mainMenu, ui, prompt.font);
    }

    private static void ApplyMainMenuQuit(Transform menu, GameInterfaceController ui, TMP_FontAsset menuFont)
    {
        Button quit = menu.Find("QuitButton").GetComponent<Button>();
        quit.gameObject.SetActive(true);
        Image icon = quit.GetComponent<Image>();
        icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuQuitIconPath);
        icon.color = Color.white;
        icon.preserveAspect = true;
        quit.targetGraphic = icon;
        quit.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colors = quit.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.94f, 0.89f);
        colors.pressedColor = new Color(0.76f, 0.65f, 0.61f);
        quit.colors = colors;
        RectTransform rect = icon.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(28, 24);
        rect.sizeDelta = new Vector2(88, 88);
        Transform label = quit.transform.Find("Label");
        if (label != null) label.gameObject.SetActive(false);
        UnityEventTools.RemovePersistentListener(quit.onClick, ui.QuitGame);
        UnityEventTools.RemovePersistentListener(quit.onClick, ui.OpenQuitConfirmation);
        UnityEventTools.AddPersistentListener(quit.onClick, ui.OpenQuitConfirmation);
        Assign(ui, "quitButton", quit);

        Transform existing = menu.Find("QuitConfirmation");
        if (existing != null)
        {
            Assign(ui, "quitConfirmation", existing.gameObject);
            existing.gameObject.SetActive(false);
            return;
        }

        GameObject overlay = Panel(menu, "QuitConfirmation", new Color(0.055f, 0.028f, 0.024f, 0.78f));
        Image card = Panel(overlay.transform, "Card", Color.white).GetComponent<Image>();
        Place(card.rectTransform, Vector2.zero, new Vector2(520, 340));
        card.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PauseCardPath);
        card.raycastTarget = false;
        TextMeshProUGUI title = Text(card.transform, "Title", "确定退出游戏？", new Vector2(0, 62), new Vector2(420, 58), 36, StartPromptColor);
        title.font = menuFont;
        title.fontStyle = FontStyles.Bold;

        Sprite stone = AssetDatabase.LoadAssetAtPath<Sprite>(StoneButtonPath);
        Button cancel = Button(card.transform, "CancelButton", "取消", new Vector2(-105, -52), new Vector2(184, 69), ui.CancelQuitConfirmation);
        Button confirm = Button(card.transform, "ConfirmButton", "确认退出", new Vector2(105, -52), new Vector2(184, 69), ui.QuitGame);
        StyleStoneButton(cancel.transform, "取消", stone, PauseButtonStyle.Secondary, 24);
        StyleStoneButton(confirm.transform, "确认退出", stone, PauseButtonStyle.Warning, 24);
        foreach (Button button in new[] { cancel, confirm })
        {
            button.targetGraphic = button.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.GetComponentInChildren<TMP_Text>().font = menuFont;
        }

        Assign(ui, "quitConfirmation", overlay);
        overlay.SetActive(false);
    }

    private static void PositionStartPrompt(RectTransform rect)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 96f);
        rect.sizeDelta = new Vector2(520f, 48f);
    }

    private static void ApplySettingsStyle(Transform settings)
    {
        if (settings == null) return;
        settings.GetComponent<Image>().color = new Color(Ink.r, Ink.g, Ink.b, 0.985f);
        StyleSettingsHeading(settings.Find("Title"), "声音设置", new Vector2(0, 300), new Vector2(900, 75), 46, White);
        StyleSettingsHeading(settings.Find("Subtitle"), "调整洞窟中的声音层次，修改会自动保存。", new Vector2(0, 238), new Vector2(900, 38), 18, Muted);
        StyleVolumeRow(settings, "Master", "总音量", "控制游戏中的全部声音", 115);
        StyleVolumeRow(settings, "Music", "背景音乐", "控制环境氛围与背景音乐", 0);
        StyleVolumeRow(settings, "Sound", "游戏音效", "控制按钮、交互与玩法反馈", -115);

        Transform back = settings.Find("BackButton");
        if (back != null)
        {
            Place(back.GetComponent<RectTransform>(), new Vector2(0, -312), new Vector2(300, 56));
            StyleSettingsButton(back);
        }
    }

    private static void StyleSettingsHeading(Transform target, string value, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        if (target == null) return;
        Place(target.GetComponent<RectTransform>(), position, size);
        TextMeshProUGUI text = target.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
    }

    private static void StyleVolumeRow(Transform settings, string prefix, string title, string description, float y)
    {
        Transform existingCard = settings.Find(prefix + "Card");
        GameObject card = existingCard == null
            ? new GameObject(prefix + "Card", typeof(RectTransform), typeof(Image))
            : existingCard.gameObject;
        card.transform.SetParent(settings, false);
        card.transform.SetSiblingIndex(2);
        Place(card.GetComponent<RectTransform>(), new Vector2(0, y), new Vector2(820, 96));
        Image cardImage = card.GetComponent<Image>();
        cardImage.color = new Color(Surface.r, Surface.g, Surface.b, 0.82f);
        cardImage.raycastTarget = false;

        Transform labelTarget = settings.Find(prefix + "Label");
        if (labelTarget != null)
        {
            Place(labelTarget.GetComponent<RectTransform>(), new Vector2(-300, y + 15), new Vector2(180, 34));
            TextMeshProUGUI label = labelTarget.GetComponent<TextMeshProUGUI>();
            label.text = title;
            label.fontSize = 22;
            label.fontStyle = FontStyles.Bold;
            label.color = White;
            label.alignment = TextAlignmentOptions.MidlineLeft;
        }

        Transform descriptionTarget = settings.Find(prefix + "Description");
        GameObject descriptionObject = descriptionTarget == null
            ? new GameObject(prefix + "Description", typeof(RectTransform), typeof(TextMeshProUGUI))
            : descriptionTarget.gameObject;
        descriptionObject.transform.SetParent(settings, false);
        Place(descriptionObject.GetComponent<RectTransform>(), new Vector2(-300, y - 18), new Vector2(230, 26));
        TextMeshProUGUI descriptionText = descriptionObject.GetComponent<TextMeshProUGUI>();
        descriptionText.text = description;
        descriptionText.font = font == null ? TMP_Settings.defaultFontAsset : font;
        descriptionText.fontSize = 14;
        descriptionText.color = Muted;
        descriptionText.alignment = TextAlignmentOptions.MidlineLeft;
        descriptionText.raycastTarget = false;
        descriptionText.enableWordWrapping = false;

        Transform valueTarget = settings.Find(prefix + "Value");
        if (valueTarget != null)
        {
            Place(valueTarget.GetComponent<RectTransform>(), new Vector2(334, y), new Vector2(90, 40));
            TextMeshProUGUI value = valueTarget.GetComponent<TextMeshProUGUI>();
            value.fontSize = 21;
            value.fontStyle = FontStyles.Bold;
            value.color = Accent;
            value.alignment = TextAlignmentOptions.Center;
        }

        Transform sliderTarget = settings.Find(prefix + "Slider");
        if (sliderTarget == null) return;
        Place(sliderTarget.GetComponent<RectTransform>(), new Vector2(82, y), new Vector2(380, 46));
        Slider slider = sliderTarget.GetComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.navigation = new Navigation { mode = Navigation.Mode.Vertical };
        ColorBlock colors = slider.colors;
        colors.normalColor = White;
        colors.highlightedColor = Accent;
        colors.selectedColor = Gold;
        colors.pressedColor = new Color(0.7f, 0.94f, 0.84f);
        colors.disabledColor = new Color(0.35f, 0.42f, 0.43f, 0.5f);
        colors.fadeDuration = 0.1f;
        slider.colors = colors;

        Transform track = sliderTarget.Find("Track");
        if (track != null)
        {
            Place(track.GetComponent<RectTransform>(), Vector2.zero, new Vector2(380, 10));
            track.GetComponent<Image>().color = new Color(0.16f, 0.25f, 0.27f, 1f);
        }
        Transform fill = sliderTarget.Find("FillArea/Fill");
        if (fill != null)
        {
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            Stretch(fillRect);
            fillRect.sizeDelta = new Vector2(0, -34);
            fill.GetComponent<Image>().color = Accent;
        }
        Transform handle = sliderTarget.Find("HandleArea/Handle");
        if (handle != null)
        {
            Place(handle.GetComponent<RectTransform>(), Vector2.zero, new Vector2(22, 34));
            handle.GetComponent<Image>().color = White;
        }
    }

    private static void StyleSettingsButton(Transform target)
    {
        target.GetComponent<Image>().color = new Color(Surface.r, Surface.g, Surface.b, 0.95f);
        Button button = target.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.75f, 1f, 0.9f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.45f, 0.7f, 0.6f);
        button.colors = colors;
        Transform labelTarget = target.Find("Label");
        if (labelTarget == null) return;
        TextMeshProUGUI label = labelTarget.GetComponent<TextMeshProUGUI>();
        label.text = "返回";
        label.fontSize = 21;
        label.color = White;
    }

    private static void ApplyPauseStyle(Transform pause, GameInterfaceController ui)
    {
        if (pause == null) return;
        Image overlay = pause.GetComponent<Image>();
        overlay.color = GameplayOverlay;

        Transform existingCard = pause.Find("ContentCard");
        GameObject card = existingCard == null
            ? new GameObject("ContentCard", typeof(RectTransform), typeof(Image))
            : existingCard.gameObject;
        card.transform.SetParent(pause, false);
        card.transform.SetAsFirstSibling();
        Place(card.GetComponent<RectTransform>(), Vector2.zero, new Vector2(620, 620));
        Image cardImage = card.GetComponent<Image>();
        cardImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PauseCardPath);
        cardImage.type = Image.Type.Simple;
        cardImage.color = Color.white;
        cardImage.raycastTarget = false;

        Image backing = pause.Find("ContentBacking")?.GetComponent<Image>();
        if (backing == null)
            backing = Panel(pause, "ContentBacking", Color.clear).GetComponent<Image>();
        backing.transform.SetAsFirstSibling();
        Place(backing.rectTransform, Vector2.zero, new Vector2(520, 520));
        backing.color = new Color32(59, 46, 39, 255);
        backing.raycastTarget = false;

        foreach (string name in new[] { "Subtitle", "Divider", "RestartHint" })
        {
            Transform decoration = pause.Find(name);
            if (decoration != null) Object.DestroyImmediate(decoration.gameObject);
        }

        StylePauseText(pause.Find("Title"), "暂停探索", new Vector2(0, 214), new Vector2(480, 64),
            46, new Color(0.97f, 0.86f, 0.68f), FontStyles.Bold);
        Sprite stoneButton = AssetDatabase.LoadAssetAtPath<Sprite>(StoneButtonPath);
        StylePauseButton(pause.Find("ResumeButton"), "继续探索", 120, stoneButton, PauseButtonStyle.Primary);
        StylePauseButton(pause.Find("SettingsButton"), "声音设置", 24, stoneButton, PauseButtonStyle.Secondary);
        StylePauseButton(pause.Find("RestartButton"), "重新开始本关", -72, stoneButton, PauseButtonStyle.Warning);
        Transform menu = pause.Find("MenuButton");
        StylePauseButton(menu, "选关界面", -168, stoneButton, PauseButtonStyle.Secondary);
        BindLevelSelectButton(menu, ui);
    }

    private static void BindLevelSelectButton(Transform target, GameInterfaceController ui)
    {
        if (target == null || ui == null) return;

        Button button = target.GetComponent<Button>();
        UnityEventTools.RemovePersistentListener(button.onClick, ui.ReturnToMainMenu);
        UnityEventTools.RemovePersistentListener(button.onClick, ui.ReturnToLevelSelect);
        UnityEventTools.AddPersistentListener(button.onClick, ui.ReturnToLevelSelect);
    }

    private enum PauseButtonStyle
    {
        Primary,
        Secondary,
        Warning
    }

    private static void StylePauseText(Transform target, string value, Vector2 position, Vector2 size,
        float fontSize, Color color, FontStyles fontStyle)
    {
        if (target == null) return;
        Place(target.GetComponent<RectTransform>(), position, size);
        TextMeshProUGUI text = target.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.color = color;
        text.fontStyle = fontStyle;
        text.alignment = TextAlignmentOptions.Center;
    }

    private static void StylePauseButton(Transform target, string value, float y, Sprite sprite, PauseButtonStyle style)
    {
        if (target == null) return;
        Place(target.GetComponent<RectTransform>(), new Vector2(0, y), new Vector2(384, 82));
        StyleStoneButton(target, value, sprite, style, style == PauseButtonStyle.Primary ? 26 : 24);
    }

    private static void StyleStoneButton(Transform target, string value, Sprite sprite, PauseButtonStyle style, float fontSize)
    {
        Image image = target.GetComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.color = style == PauseButtonStyle.Primary
            ? Color.white
            : style == PauseButtonStyle.Warning
                ? new Color(0.92f, 0.68f, 0.59f)
                : new Color(0.83f, 0.77f, 0.69f);
        Button button = target.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.colorMultiplier = 1.15f;
        colors.normalColor = new Color(0.83f, 0.83f, 0.83f);
        colors.highlightedColor = new Color(1f, 0.91f, 0.73f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.66f, 0.56f, 0.46f);
        colors.fadeDuration = 0.1f;
        button.colors = colors;
        Transform labelTarget = target.Find("Label");
        if (labelTarget == null) return;
        TextMeshProUGUI label = labelTarget.GetComponent<TextMeshProUGUI>();
        Stretch(label.rectTransform);
        label.alignment = TextAlignmentOptions.Center;
        label.text = value;
        label.fontSize = fontSize;
        label.fontStyle = style == PauseButtonStyle.Primary ? FontStyles.Bold : FontStyles.Normal;
        label.color = new Color(0.99f, 0.91f, 0.77f);
    }

    private static void ApplyResultStyle(Transform result, GameInterfaceController ui)
    {
        if (result == null || ui == null) return;
        Image overlay = result.GetComponent<Image>();
        overlay.color = new Color(GameplayOverlay.r, GameplayOverlay.g, GameplayOverlay.b, 0.78f);

        Transform existingCard = result.Find("ContentCard");
        GameObject card = existingCard == null
            ? new GameObject("ContentCard", typeof(RectTransform), typeof(Image))
            : existingCard.gameObject;
        card.transform.SetParent(result, false);
        card.transform.SetAsFirstSibling();
        Place(card.GetComponent<RectTransform>(), Vector2.zero, new Vector2(700, 600));
        Image cardImage = card.GetComponent<Image>();
        cardImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PauseCardPath);
        cardImage.color = Color.white;
        cardImage.raycastTarget = false;

        Transform oldAccent = result.Find("StatusAccent");
        if (oldAccent != null) Object.DestroyImmediate(oldAccent.gameObject);

        Color backingColor = new Color32(59, 46, 39, 255);
        Image backing = result.Find("CompletionBacking")?.GetComponent<Image>();
        if (backing == null)
            backing = Panel(result, "CompletionBacking", backingColor).GetComponent<Image>();
        backing.rectTransform.SetAsFirstSibling();
        Place(backing.rectTransform, Vector2.zero, new Vector2(587, 503));
        backing.color = backingColor;
        backing.raycastTarget = false;
        backing.gameObject.SetActive(true);
        Assign(ui, "resultCardArtwork", cardImage);
        Assign(ui, "resultOverlay", overlay);

        StyleResultText(result.Find("Title"), "洞窟已贯通", new Vector2(0, 185), new Vector2(580, 82), 48,
            FontStyles.Bold, Gold);
        StyleResultText(result.Find("Description"), "关卡进度已保存。继续前行，或再次探索。",
            new Vector2(0, 105), new Vector2(570, 58), 19, FontStyles.Normal, new Color(0.99f, 0.91f, 0.77f));
        Sprite buttonSprite = AssetDatabase.LoadAssetAtPath<Sprite>(StoneButtonPath);
        StyleResultButton(result.Find("NextButton"), "继续前往下一关    →", 20f, buttonSprite, true);
        StyleResultButton(result.Find("RetryButton"), "重新开始本关", -76f, buttonSprite, false);
        StyleResultButton(result.Find("MenuButton"), "选关界面", -172f, buttonSprite, false);

        Transform retry = result.Find("RetryButton");
        if (retry != null) Assign(ui, "retryButton", retry.GetComponent<Button>());

        BindLevelSelectButton(result.Find("MenuButton"), ui);

        var serialized = new SerializedObject(ui);
        SerializedProperty artwork = serialized.FindProperty("resultButtonArtwork");
        string[] names = { "NextButton", "RetryButton", "MenuButton" };
        artwork.arraySize = names.Length;
        for (int i = 0; i < names.Length; i++)
        {
            artwork.GetArrayElementAtIndex(i).objectReferenceValue = result.Find(names[i])?.GetComponent<Image>();
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void StyleResultText(Transform target, string value, Vector2 position, Vector2 size, float fontSize,
        FontStyles fontStyle, Color color)
    {
        if (target == null) return;
        Place(target.GetComponent<RectTransform>(), position, size);
        TextMeshProUGUI text = target.GetComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = TextAlignmentOptions.Center;
        text.text = value;
        text.color = color;
    }

    private static void StyleResultButton(Transform target, string value, float y, Sprite sprite, bool primary)
    {
        if (target == null) return;
        Place(target.GetComponent<RectTransform>(), new Vector2(0f, y), new Vector2(430, 84));
        Image image = target.GetComponent<Image>();
        image.sprite = sprite;
        image.color = Color.white;
        Button button = target.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = primary ? new Color(1f, 0.88f, 0.66f) : new Color(0.78f, 1f, 0.91f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = primary ? new Color(0.78f, 0.6f, 0.36f) : new Color(0.5f, 0.7f, 0.63f);
        colors.fadeDuration = 0.1f;
        button.colors = colors;
        Transform labelTarget = target.Find("Label");
        if (labelTarget == null) return;
        TextMeshProUGUI label = labelTarget.GetComponent<TextMeshProUGUI>();
        label.text = value;
        label.fontSize = primary ? 22 : 20;
        label.fontStyle = primary ? FontStyles.Bold : FontStyles.Normal;
        label.color = primary ? new Color(0.99f, 0.91f, 0.77f) : White;
    }

    private static void ApplyHudStyle(Transform hud)
    {
        if (hud == null) return;
        Image hudImage = hud.GetComponent<Image>();
        hudImage.color = Color.clear;
        hudImage.raycastTarget = false;

        foreach (string name in new[] { "StatusCard", "HintCard", "LevelTitle", "FragmentProgress", "InteractionHint" })
        {
            Transform target = hud.Find(name);
            if (target != null) Object.DestroyImmediate(target.gameObject);
        }

        StyleHudPauseButton(hud.Find("PauseButton"));
    }

    private static void ApplyLevelSelectStyle(Transform panel, GameInterfaceController ui)
    {
        panel.GetComponent<Image>().color = new Color32(35, 29, 27, 255);
        Transform title = panel.Find("Title");
        if (title != null) Object.DestroyImmediate(title.gameObject);
        RectTransform back = (RectTransform)panel.Find("BackButton");
        back.anchorMin = back.anchorMax = back.pivot = Vector2.zero;
        back.anchoredPosition = new Vector2(24f, 20f);
        back.sizeDelta = new Vector2(238f, 54f);
        const string art = "Assets/Art/UI/";
        var backButton = back.GetComponent<Button>();
        backButton.navigation = new Navigation { mode = Navigation.Mode.None };
        backButton.transition = Selectable.Transition.SpriteSwap;
        Image backImage = back.GetComponent<Image>();
        backImage.color = Color.white;
        backImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(art + "MainMenuSignNormal.png");
        Sprite focus = AssetDatabase.LoadAssetAtPath<Sprite>(art + "MainMenuSignFocus.png");
        backButton.spriteState = new SpriteState
        {
            highlightedSprite = focus,
            selectedSprite = focus,
            pressedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(art + "MainMenuSignPressed.png"),
            disabledSprite = AssetDatabase.LoadAssetAtPath<Sprite>(art + "MainMenuSignDisabled.png")
        };
        TMP_Text label = back.Find("Label").GetComponent<TMP_Text>();
        label.fontStyle = FontStyles.Normal;
        label.fontSize = 30f;
        label.verticalAlignment = VerticalAlignmentOptions.Geometry;
        label.color = new Color32(240, 221, 193, 255);

        Assign(ui, "levelSelectUnlockIcon", AssetDatabase.LoadAssetAtPath<Sprite>(art + "LevelSelectUnlockIcon.png"));
        Assign(ui, "levelMapBackground", AssetDatabase.LoadAssetAtPath<Sprite>(art + "LevelSelectCorridorBackdrop.png"));
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Chunks/Tiles/Autumn/AutumnRockRules.png"))
        {
            if (asset is Sprite tile && tile.name == "Rock_N_01")
            {
                Assign(ui, "levelPlatformTile", tile);
                break;
            }
        }
        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Player.prefab");
        Assign(ui, "levelExplorer", playerPrefab.transform.Find("Sprite").GetComponent<SpriteRenderer>());
        var mouths = new System.Collections.Generic.List<Sprite>();
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(art + "LevelSelectCaveMouths.png"))
            if (asset is Sprite mouth) mouths.Add(mouth);
        mouths.Sort((left, right) => string.CompareOrdinal(left.name, right.name));
        SerializedObject serialized = new SerializedObject(ui);
        SerializedProperty entrances = serialized.FindProperty("levelEntrances");
        entrances.arraySize = mouths.Count;
        for (int i = 0; i < mouths.Count; i++)
            entrances.GetArrayElementAtIndex(i).objectReferenceValue = mouths[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Assign(ui, "levelNumberFont", AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/Settings/TextMeshPro/Resources/Fonts & Materials/LiberationSans SDF.asset"));
    }

    private static void StyleHudPauseButton(Transform target)
    {
        if (target == null) return;
        PositionHudPauseButton(target.GetComponent<RectTransform>());
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(StoneButtonPath);
        StyleStoneButton(target, "暂停    Esc", sprite, PauseButtonStyle.Secondary, 19);
    }

    private static void PositionHudPauseButton(RectTransform rect)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.anchoredPosition = new Vector2(-30, -22);
        rect.sizeDelta = new Vector2(190, 64);
    }

    private static void BuildApplication(GameConfiguration configuration)
    {
        GameObject root = new GameObject("GameApplication");
        GameFlowController flow = root.AddComponent<GameFlowController>();
        GameAudioPlayer audio = root.AddComponent<GameAudioPlayer>();
        AudioSource music = new GameObject("MusicPlayer", typeof(AudioSource)).GetComponent<AudioSource>();
        music.transform.SetParent(root.transform);
        music.loop = true;
        music.playOnAwake = false;
        AudioSource sound = new GameObject("SoundPlayer", typeof(AudioSource)).GetComponent<AudioSource>();
        sound.transform.SetParent(root.transform);
        sound.playOnAwake = false;
        Assign(audio, "musicSource", music);
        Assign(audio, "soundSource", sound);
        GameObject events = new GameObject("UIEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        events.transform.SetParent(root.transform);
        GameObject canvasObject = new GameObject("GameCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(root.transform);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingLayerName = "UI";
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = 1f;
        GameInterfaceController ui = canvasObject.AddComponent<GameInterfaceController>();
        Assign(flow, "configuration", configuration);
        Assign(flow, "audioPlayer", audio);
        Assign(flow, "gameInterface", ui);
        Assign(ui, "eventSystem", events.GetComponent<EventSystem>());
        Assign(ui, "chunkCollectionFont", font);

        GameObject hud = Panel(canvasObject.transform, "GameHUD", Color.clear);
        Assign(ui, "hudPanel", hud);
        Button(hud.transform, "PauseButton", "暂停    Esc", Vector2.zero, new Vector2(190, 64), ui.OpenPause);
        ApplyHudStyle(hud.transform);
        ChunkInteractionHud interactionHud = hud.AddComponent<ChunkInteractionHud>();
        Assign(interactionHud, "pauseButton", hud.transform.Find("PauseButton"));
        Assign(interactionHud, "countFont", font);
        AssignChunkInteractionArt(interactionHud);
        Assign(ui, "chunkInteractionHud", interactionHud);
        SeasonalCeiling ceiling = hud.AddComponent<SeasonalCeiling>();
        AssignCeilingArt(ceiling);
        Assign(ui, "seasonalCeiling", ceiling);

        GameObject main = Panel(canvasObject.transform, "MainMenuPanel", Ink);
        Assign(ui, "mainMenuPanel", main);
        Button continueButton = Button(main.transform, "ContinueButton", "继续游戏", new Vector2(130, -578), new Vector2(390, 54), ui.ContinueGame, true);
        Assign(ui, "continueButton", continueButton);
        Assign(ui, "continueLabel", continueButton.transform.Find("Label").GetComponent<TMP_Text>());
        Button(main.transform, "LevelsButton", "选择关卡", new Vector2(130, -647), new Vector2(185, 54), ui.OpenLevelSelect, true);
        Button(main.transform, "SettingsButton", "设置", new Vector2(335, -647), new Vector2(185, 54), ui.OpenSettings, true);
        Button(main.transform, "QuitButton", "退出游戏", new Vector2(130, -716), new Vector2(390, 54), ui.QuitGame, true);
        ApplyMainMenuStyle(main.transform, ui);

        GameObject levels = Panel(canvasObject.transform, "LevelSelectPanel", Ink);
        Button(levels.transform, "BackButton", "主菜单", new Vector2(0, -330), new Vector2(280, 55), ui.Back);
        Assign(ui, "levelSelectPanel", levels);
        ApplyLevelSelectStyle(levels.transform, ui);

        GameObject settings = Page(canvasObject.transform, "SettingsPanel", "声音设置", "调整你的洞窟声景。设置会自动保留。", ui.Back);
        Assign(ui, "settingsPanel", settings);
        MakeSlider(settings.transform, ui, "Master", "总音量", 85);
        MakeSlider(settings.transform, ui, "Music", "背景音乐", -25);
        MakeSlider(settings.transform, ui, "Sound", "音效", -135);
        ApplySettingsStyle(settings.transform);

        GameObject pausePanel = Panel(canvasObject.transform, "PausePanel", new Color(Ink.r, Ink.g, Ink.b, 0.96f));
        Assign(ui, "pausePanel", pausePanel);
        Text(pausePanel.transform, "Title", "暂停探索", new Vector2(0, 245), new Vector2(600, 85), 48, White);
        Button(pausePanel.transform, "ResumeButton", "继续探索", new Vector2(0, 70), new Vector2(390, 62), ui.Resume, false, true);
        Button(pausePanel.transform, "SettingsButton", "声音设置", new Vector2(0, -10), new Vector2(390, 54), ui.OpenSettings);
        Button(pausePanel.transform, "RestartButton", "重新开始本关", new Vector2(0, -80), new Vector2(390, 54), ui.RestartLevel);
        Button(pausePanel.transform, "MenuButton", "选关界面", new Vector2(0, -150), new Vector2(390, 54), ui.ReturnToLevelSelect);
        ApplyPauseStyle(pausePanel.transform, ui);

        Color collectionOverlay = GameplayOverlay;
        collectionOverlay.a = 0.85f;
        GameObject collection = Panel(canvasObject.transform, "ChunkCollectionPanel", collectionOverlay);
        ChunkCollectionPanel chunkCollection = collection.AddComponent<ChunkCollectionPanel>();
        Assign(chunkCollection, "navigationArrow", AssetDatabase.LoadAssetAtPath<Sprite>(ChunkNavigationArrowPath));
        Assign(ui, "chunkCollectionPanel", chunkCollection);
        AssignSeasonalInterfaceArt(ui, hud.transform, pausePanel.transform, collection.GetComponent<Image>());
        collection.SetActive(false);

        GameObject result = Panel(canvasObject.transform, "ResultPanel", new Color(Ink.r, Ink.g, Ink.b, 0.97f));
        Assign(ui, "resultPanel", result);
        Text(result.transform, "Title", "", Vector2.zero, Vector2.zero, 48, Gold);
        Text(result.transform, "Description", "", Vector2.zero, Vector2.zero, 19, White);
        Assign(ui, "nextLevelButton", Button(result.transform, "NextButton", "下一关", new Vector2(0, 10), new Vector2(390, 62), ui.NextLevel, false, true));
        Assign(ui, "retryButton", Button(result.transform, "RetryButton", "重新开始本关", new Vector2(0, -75), new Vector2(390, 54), ui.RestartLevel));
        Button(result.transform, "MenuButton", "选关界面", new Vector2(0, -150), new Vector2(390, 54), ui.ReturnToLevelSelect);
        ApplyResultStyle(result.transform, ui);

        Assign(ui, "message", Text(canvasObject.transform, "Message", "", new Vector2(0, -330), new Vector2(1300, 65), 22, Accent));
        GameObject curtain = Panel(canvasObject.transform, "Transition", Ink);
        CanvasGroup group = curtain.AddComponent<CanvasGroup>(); group.alpha = 0; group.blocksRaycasts = false;
        Assign(ui, "transition", group);
        main.SetActive(true); levels.SetActive(false); settings.SetActive(false);
        pausePanel.SetActive(false); result.SetActive(false); hud.SetActive(false);
        ApplyInterfacePolish(canvasObject.transform);
        PrefabUtility.SaveAsPrefabAsset(root, ApplicationPrefabPath);
        Object.DestroyImmediate(root);
    }

    private static GameObject Page(Transform parent, string name, string title, string subtitle, UnityAction back)
    {
        GameObject page = Panel(parent, name, Ink);
        Text(page.transform, "Title", title, new Vector2(0, 295), new Vector2(900, 80), 48, White);
        Text(page.transform, "Subtitle", subtitle, new Vector2(0, 225), new Vector2(1000, 50), 22, Muted);
        Button(page.transform, "BackButton", "返回", new Vector2(0, -330), new Vector2(280, 55), back);
        return page;
    }

    private static void MakeSlider(Transform parent, GameInterfaceController ui, string name, string label, float y)
    {
        Text(parent, name + "Label", label, new Vector2(-285, y + 15), new Vector2(180, 45), 24, White);
        TMP_Text value = Text(parent, name + "Value", "", new Vector2(310, y + 15), new Vector2(120, 45), 22, Accent);
        GameObject root = new GameObject(name + "Slider", typeof(RectTransform), typeof(Slider));
        root.transform.SetParent(parent, false);
        Place(root.GetComponent<RectTransform>(), new Vector2(35, y + 15), new Vector2(370, 40));
        GameObject track = Panel(root.transform, "Track", Surface);
        Place(track.GetComponent<RectTransform>(), Vector2.zero, new Vector2(370, 8));
        GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
        fillArea.transform.SetParent(root.transform, false);
        Stretch(fillArea.GetComponent<RectTransform>());
        GameObject fill = Panel(fillArea.transform, "Fill", Accent);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        Stretch(fillRect); fillRect.sizeDelta = new Vector2(0, -32);
        GameObject handleArea = new GameObject("HandleArea", typeof(RectTransform));
        handleArea.transform.SetParent(root.transform, false); Stretch(handleArea.GetComponent<RectTransform>());
        GameObject handle = Panel(handleArea.transform, "Handle", White);
        Place(handle.GetComponent<RectTransform>(), Vector2.zero, new Vector2(18, 28));
        Slider slider = root.GetComponent<Slider>(); slider.minValue = 0; slider.maxValue = 1;
        slider.fillRect = fillRect; slider.handleRect = handle.GetComponent<RectTransform>(); slider.targetGraphic = handle.GetComponent<Image>();
        string prefix = char.ToLowerInvariant(name[0]) + name.Substring(1);
        Assign(ui, prefix + "Slider", slider); Assign(ui, prefix + "Value", value);
    }

    private static Button Button(Transform parent, string name, string label, Vector2 position, Vector2 size, UnityAction action, bool topLeft = false, bool primary = false)
    {
        GameObject root = Panel(parent, name, primary ? Accent : Surface);
        Place(root.GetComponent<RectTransform>(), position, size, topLeft);
        Button button = root.AddComponent<Button>();
        ColorBlock colors = button.colors; colors.highlightedColor = new Color(0.75f, 1, 0.9f);
        colors.selectedColor = new Color(0.75f, 1, 0.9f); colors.pressedColor = new Color(0.45f, 0.7f, 0.6f);
        colors.disabledColor = new Color(0.4f, 0.45f, 0.45f, 0.5f); button.colors = colors;
        Text(root.transform, "Label", label, Vector2.zero, size - new Vector2(16, 4), 23, primary ? Ink : White);
        UnityEventTools.AddPersistentListener(button.onClick, action);
        return button;
    }

    private static TextMeshProUGUI Text(Transform parent, string name, string value, Vector2 position, Vector2 size, float fontSize, Color color, bool topLeft = false)
    {
        GameObject root = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        root.transform.SetParent(parent, false); Place(root.GetComponent<RectTransform>(), position, size, topLeft);
        TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>();
        text.font = font; text.text = value; text.fontSize = fontSize; text.color = color;
        text.alignment = topLeft ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Center;
        text.raycastTarget = false; text.enableWordWrapping = true;
        return text;
    }

    private static GameObject Panel(Transform parent, string name, Color color)
    {
        GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image));
        root.transform.SetParent(parent, false); Stretch(root.GetComponent<RectTransform>());
        Image image = root.GetComponent<Image>(); image.color = color; image.raycastTarget = color.a > 0;
        return root;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size, bool topLeft = false)
    {
        rect.anchorMin = rect.anchorMax = topLeft ? new Vector2(0, 1) : new Vector2(0.5f, 0.5f);
        rect.pivot = topLeft ? new Vector2(0, 1) : new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size; rect.anchoredPosition = position;
    }

    private static void AssignSeasonalInterfaceArt(GameInterfaceController ui, Transform hud, Transform pause,
        Image chunkCollectionOverlay)
    {
        const string artPath = "Assets/Art/UI/Seasonal/";
        var serialized = new SerializedObject(ui);
        serialized.FindProperty("pauseCardArtwork").objectReferenceValue = pause.Find("ContentCard").GetComponent<Image>();
        serialized.FindProperty("pauseOverlay").objectReferenceValue = pause.GetComponent<Image>();
        serialized.FindProperty("chunkCollectionOverlay").objectReferenceValue = chunkCollectionOverlay;

        Image[] buttons =
        {
            hud.Find("PauseButton").GetComponent<Image>(),
            pause.Find("ResumeButton").GetComponent<Image>(),
            pause.Find("SettingsButton").GetComponent<Image>(),
            pause.Find("RestartButton").GetComponent<Image>(),
            pause.Find("MenuButton").GetComponent<Image>()
        };
        SerializedProperty buttonArtwork = serialized.FindProperty("pauseButtonArtwork");
        buttonArtwork.arraySize = buttons.Length;
        for (int i = 0; i < buttons.Length; i++)
        {
            buttonArtwork.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
        }

        var themes = new (string season, Color tint)[]
        {
            ("Winter", new Color(0.034f, 0.059f, 0.103f)),
            ("Spring", new Color(0.055f, 0.069f, 0.037f)),
            ("Summer", new Color(0.023f, 0.063f, 0.04f)),
            ("Autumn", new Color(0.101f, 0.046f, 0.027f))
        };
        SerializedProperty skins = serialized.FindProperty("seasonalSkins");
        skins.arraySize = themes.Length;
        for (int i = 0; i < themes.Length; i++)
        {
            var (season, tint) = themes[i];
            SerializedProperty skin = skins.GetArrayElementAtIndex(i);
            skin.FindPropertyRelative("scenePrefix").stringValue = season;
            skin.FindPropertyRelative("pauseCard").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>(artPath + season + "PauseCard.png");
            skin.FindPropertyRelative("stoneButton").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>(artPath + season + "StoneButton.png");
            skin.FindPropertyRelative("navigationArrow").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>(artPath + season + "ChunkArrow.png");
            skin.FindPropertyRelative("overlayTint").colorValue = tint;
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AssignCeilingArt(SeasonalCeiling ceiling)
    {
        var serialized = new SerializedObject(ceiling);
        SerializedProperty styles = serialized.FindProperty("styles");
        string[] seasons = { "Winter", "Spring", "Summer", "Autumn" };
        styles.arraySize = seasons.Length;
        for (int i = 0; i < seasons.Length; i++)
        {
            SerializedProperty style = styles.GetArrayElementAtIndex(i);
            style.FindPropertyRelative("scenePrefix").stringValue = seasons[i];
            style.FindPropertyRelative("sprite").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Foregrounds/" + seasons[i] + "Ceiling.png");
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AssignChunkInteractionArt(ChunkInteractionHud hud)
    {
        var serialized = new SerializedObject(hud);
        SerializedProperty defaultIcons = serialized.FindProperty("defaultIcons");
        var icons = new (string field, string springName, string seasonalName)[]
        {
            ("frame", "SpringFrame", "Frame"),
            ("countFrame", "InventoryFrame", "CountFrame"),
            ("directionArrow", "DirectionArrow", "DirectionArrow"),
            ("transferArrow", "TransferArrow", "TransferArrow"),
            ("wall", "Wall", "Wall")
        };
        foreach (var icon in icons)
        {
            defaultIcons.FindPropertyRelative(icon.field).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>(ChunkInteractionArtPath + icon.springName + ".png");
        }

        string[] seasons = { "Winter", "Summer", "Autumn" };
        SerializedProperty styles = serialized.FindProperty("seasonalStyles");
        styles.arraySize = seasons.Length;
        for (int i = 0; i < seasons.Length; i++)
        {
            SerializedProperty style = styles.GetArrayElementAtIndex(i);
            style.FindPropertyRelative("scenePrefix").stringValue = seasons[i];
            Object[] sprites = AssetDatabase.LoadAllAssetsAtPath(ChunkInteractionArtPath + seasons[i] + "Hud.png");
            if (seasons[i] == "Winter")
            {
                style.FindPropertyRelative("freezeCenter").vector2Value = new Vector2(-1.5f, -5.5f) / 314f;
                style.FindPropertyRelative("freezeRadius").floatValue = 106f / 314f;
                style.FindPropertyRelative("freezeFillSprite").objectReferenceValue =
                    System.Array.Find(sprites, asset => asset is Sprite && asset.name == "FreezeFill");
            }
            SerializedProperty styleIcons = style.FindPropertyRelative("icons");
            foreach (var icon in icons)
            {
                styleIcons.FindPropertyRelative(icon.field).objectReferenceValue =
                    System.Array.Find(sprites, asset => asset is Sprite && asset.name == icon.seasonalName);
            }
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Assign(Object target, string property, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(property).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
