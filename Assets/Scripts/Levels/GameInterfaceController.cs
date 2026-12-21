using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameInterfaceController : MonoBehaviour
{
    private static readonly KeyCode[] KeyboardKeys = System.Array.FindAll(
        (KeyCode[])System.Enum.GetValues(typeof(KeyCode)),
        key => key > KeyCode.None && key < KeyCode.Mouse0 && key != KeyCode.Escape);

    private static readonly KeyCode[] MouseButtons = System.Array.FindAll(
        (KeyCode[])System.Enum.GetValues(typeof(KeyCode)),
        key => key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6);

    [System.Serializable]
    private sealed class SeasonalSkin
    {
        public string scenePrefix;
        public Sprite pauseCard;
        public Sprite stoneButton;
        public Sprite navigationArrow;
        public Color overlayTint;
    }

    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private Button quitButton;
    [SerializeField] private GameObject quitConfirmation;
    [SerializeField] private GameObject levelSelectPanel;
    [SerializeField] private Sprite levelSelectUnlockIcon;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private ChunkCollectionPanel chunkCollectionPanel;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private ChunkInteractionHud chunkInteractionHud;
    [SerializeField] private SeasonalCeiling seasonalCeiling;
    [SerializeField] private SeasonalSkin[] seasonalSkins = System.Array.Empty<SeasonalSkin>();
    [SerializeField] private Image pauseCardArtwork;
    [SerializeField] private Image[] pauseButtonArtwork = System.Array.Empty<Image>();
    [SerializeField] private Image pauseOverlay;
    [SerializeField] private Image chunkCollectionOverlay;
    [SerializeField] private Button nextLevelButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private Image resultCardArtwork;
    [SerializeField] private Image resultOverlay;
    [SerializeField] private Image[] resultButtonArtwork = System.Array.Empty<Image>();
    [SerializeField] private TMP_FontAsset chunkCollectionFont;
    [SerializeField] private TMP_FontAsset levelNumberFont;
    [SerializeField] private Sprite levelMapBackground;
    [SerializeField] private Sprite levelPlatformArt;
    [SerializeField] private Sprite[] levelEntrances;
    [SerializeField] private SpriteRenderer levelExplorer;
    [SerializeField] private LevelSelectMap.Layout tierLayout = new LevelSelectMap.Layout();
    [SerializeField] private TMP_Text message;
    [SerializeField] private TMP_Text masterValue;
    [SerializeField] private TMP_Text musicValue;
    [SerializeField] private TMP_Text soundValue;
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider soundSlider;
    [SerializeField] private CanvasGroup transition;
    [SerializeField] private EventSystem eventSystem;

    private GameFlowController flow;
    private OverviewPlayerMarker overviewPlayerMarker;
    private LevelSelectMap levelSelectMap;
    private LevelManager levelManager;
    private GameObject activePanel;
    private Coroutine panelRevealRoutine;
    private float messageUntil;
    private int mainMenuOpenedFrame = -1;
    private Color defaultPauseOverlay;
    private Color defaultChunkCollectionOverlay;
    private Color defaultResultOverlay;
    private GameObject storyOverlay;
    private bool storyAdvanceRequested;
    private int storyStartFrame;

    public void Initialize(GameFlowController controller)
    {
        flow = controller;
        GameObject marker = new GameObject("OverviewPlayerMarker", typeof(RectTransform), typeof(CanvasRenderer));
        marker.transform.SetParent(hudPanel.transform, false);
        marker.transform.SetAsFirstSibling();
        overviewPlayerMarker = marker.AddComponent<OverviewPlayerMarker>();
        if (pauseOverlay != null) defaultPauseOverlay = pauseOverlay.color;
        if (chunkCollectionOverlay != null) defaultChunkCollectionOverlay = chunkCollectionOverlay.color;
        if (resultOverlay != null) defaultResultOverlay = resultOverlay.color;
        flow.StateChanged += RefreshState;
        masterSlider.onValueChanged.AddListener(SetMasterVolume);
        musicSlider.onValueChanged.AddListener(SetMusicVolume);
        soundSlider.onValueChanged.AddListener(SetSoundVolume);
        transition.alpha = 0f;
        transition.blocksRaycasts = false;
        message.text = "";
        SetPanel(null);
    }

    private void OnDestroy()
    {
        if (flow != null) flow.StateChanged -= RefreshState;
    }

    private void Update()
    {
        if (flow == null) return;
        if (EventSystem.current != null && EventSystem.current != eventSystem)
            eventSystem.enabled = false;
        else if (!eventSystem.enabled && FindObjectOfType<EventSystem>() == null)
            eventSystem.enabled = true;
        if (Time.unscaledTime > messageUntil) message.text = "";
        if (flow.State == GameFlowState.Story)
        {
            if (Time.frameCount == storyStartFrame) return;
            storyAdvanceRequested |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)
                || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetMouseButtonDown(0);
            return;
        }
        if (flow.State == GameFlowState.MainMenu && activePanel == mainMenuPanel)
        {
            UpdateMainMenu();
            return;
        }
        if (flow.State == GameFlowState.BrowsingChunks)
        {
            if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Escape))
            {
                ClickSound();
                flow.CloseChunkCollection();
            }
            return;
        }
        if (Input.GetKeyDown(KeyCode.B) && flow.State == GameFlowState.Playing
            && activePanel == null && chunkCollectionPanel != null)
        {
            if (levelManager == null) levelManager = FindObjectOfType<LevelManager>();
            if (levelManager != null)
            {
                flow.OpenChunkCollection();
                if (flow.State == GameFlowState.BrowsingChunks) ClickSound();
            }
        }
        if (Input.GetKeyDown(KeyCode.Escape) && flow.State != GameFlowState.Loading)
        {
            if (activePanel == settingsPanel || activePanel == levelSelectPanel) Back();
            else if (flow.State == GameFlowState.Playing) OpenPause();
            else if (flow.State == GameFlowState.Paused) Resume();
        }
        if (activePanel == levelSelectPanel) levelSelectMap?.Update();
    }

    private void UpdateMainMenu()
    {
        if (Time.frameCount == mainMenuOpenedFrame) return;

        if (quitConfirmation.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) CancelQuitConfirmation();
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) QuitGame();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            OpenQuitConfirmation();
            return;
        }

        if (System.Array.Exists(MouseButtons, Input.GetKeyDown))
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)quitButton.transform, Input.mousePosition))
                StartGame();
            return;
        }

        if (System.Array.Exists(KeyboardKeys, Input.GetKeyDown)) StartGame();
    }

    public void ShowScene(bool isLevel, PlayerChunkInteraction chunkInteraction, string seasonalArtKey)
    {
        levelManager = FindObjectOfType<LevelManager>();
        string artKey = isLevel ? seasonalArtKey : null;
        if (chunkInteractionHud != null) chunkInteractionHud.Bind(isLevel ? chunkInteraction : null, artKey);
        if (seasonalCeiling != null) seasonalCeiling.Bind(artKey);
        ApplySeasonalSkin(artKey);
        hudPanel.SetActive(isLevel);
        overviewPlayerMarker.Bind(isLevel ? Camera.main : null);
        SetPanel(null);
    }

    private void ApplySeasonalSkin(string seasonalArtKey)
    {
        SeasonalSkin skin = string.IsNullOrEmpty(seasonalArtKey) ? null : System.Array.Find(seasonalSkins, style =>
            style != null && !string.IsNullOrEmpty(style.scenePrefix)
            && seasonalArtKey.StartsWith(style.scenePrefix, System.StringComparison.Ordinal));

        if (pauseCardArtwork != null) pauseCardArtwork.overrideSprite = skin?.pauseCard;
        foreach (Image button in pauseButtonArtwork)
        {
            if (button != null) button.overrideSprite = skin?.stoneButton;
        }

        if (resultCardArtwork != null) resultCardArtwork.overrideSprite = skin?.pauseCard;
        foreach (Image button in resultButtonArtwork)
        {
            if (button != null) button.overrideSprite = skin?.stoneButton;
        }

        ApplyOverlayTint(resultOverlay, defaultResultOverlay, skin);
        ApplyOverlayTint(pauseOverlay, defaultPauseOverlay, skin);
        ApplyOverlayTint(chunkCollectionOverlay, defaultChunkCollectionOverlay, skin);
        if (chunkCollectionPanel != null) chunkCollectionPanel.ApplyNavigationArtwork(skin?.navigationArrow);
    }

    private static void ApplyOverlayTint(Image overlay, Color original, SeasonalSkin skin)
    {
        if (overlay == null) return;
        Color tint = skin == null ? original : skin.overlayTint;
        tint.a = original.a;
        overlay.color = tint;
    }

    private void RefreshState()
    {
        switch (flow.State)
        {
            case GameFlowState.MainMenu:
                SetPanel(mainMenuPanel);
                break;
            case GameFlowState.LevelSelect:
                ShowLevelSelect();
                break;
            case GameFlowState.Playing:
                hudPanel.SetActive(true);
                SetPanel(null);
                break;
            case GameFlowState.Paused:
                SetPanel(pausePanel);
                break;
            case GameFlowState.BrowsingChunks:
                chunkCollectionPanel.Open(levelManager, chunkCollectionFont);
                SetPanel(chunkCollectionPanel.gameObject);
                break;
            case GameFlowState.Completed:
                hudPanel.SetActive(true);
                nextLevelButton.gameObject.SetActive(flow.HasNextLevel());
                SetPanel(resultPanel);
                if (eventSystem != null)
                {
                    Button focus = nextLevelButton.gameObject.activeSelf ? nextLevelButton : retryButton;
                    if (focus != null) eventSystem.SetSelectedGameObject(focus.gameObject);
                }
                break;
            case GameFlowState.Story:
                hudPanel.SetActive(false);
                SetPanel(null);
                break;
            case GameFlowState.Loading:
                SetPanel(null);
                break;
        }
    }

    public void StartGame()
    {
        if (flow != null && flow.State == GameFlowState.MainMenu && activePanel == mainMenuPanel && !quitConfirmation.activeSelf)
            OpenLevelSelect();
    }
    public void RestartLevel() { ClickSound(); flow.RestartLevel(); }
    public void ReturnToMainMenu() { ClickSound(); flow.ReturnToMainMenu(); }
    public void ReturnToLevelSelect()
    {
        if (flow == null || (flow.State != GameFlowState.Paused && flow.State != GameFlowState.Completed)) return;
        ClickSound();
        flow.ReturnToLevelSelect();
    }

    public void NextLevel() { ClickSound(); flow.LoadNextLevel(); }
    public void OpenQuitConfirmation()
    {
        if (flow == null || activePanel != mainMenuPanel || quitConfirmation.activeSelf) return;
        ClickSound();
        quitConfirmation.SetActive(true);
        if (eventSystem != null) eventSystem.SetSelectedGameObject(null);
    }

    public void CancelQuitConfirmation()
    {
        if (activePanel != mainMenuPanel || !quitConfirmation.activeSelf) return;
        ClickSound();
        quitConfirmation.SetActive(false);
        mainMenuOpenedFrame = Time.frameCount;
        if (eventSystem != null) eventSystem.SetSelectedGameObject(null);
    }

    public void QuitGame()
    {
        if (flow == null || activePanel != mainMenuPanel || !quitConfirmation.activeSelf) return;
        ClickSound();
        flow.QuitGame();
    }

    public void OpenLevelSelect()
    {
        if (flow == null || flow.State != GameFlowState.MainMenu) return;
        ClickSound();
        flow.ReturnToLevelSelect();
    }

    internal void ShowLevelSelect()
    {
        if (levelSelectMap == null)
        {
            levelSelectMap = new LevelSelectMap((RectTransform)levelSelectPanel.transform, levelNumberFont,
                flow, tierLayout, levelMapBackground, levelPlatformArt, levelEntrances,
                levelExplorer.GetComponent<PlayerVisualAnimation>());
            levelSelectPanel.transform.Find("BackButton").SetAsLastSibling();
            CreateUnlockAllLevelsButton();
        }
        SetPanel(levelSelectPanel);
        Canvas.ForceUpdateCanvases();
        levelSelectMap.Open();
    }

    private void CreateUnlockAllLevelsButton()
    {
        if (levelSelectUnlockIcon == null) return;

        Button button = Instantiate(quitButton, levelSelectPanel.transform, false);
        button.name = "UnlockAllLevelsButton";
        button.image.sprite = levelSelectUnlockIcon;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(UnlockAllLevels);

        var rect = (RectTransform)button.transform;
        Vector2 topLeft = new Vector2(0f, 1f);
        rect.anchorMin = rect.anchorMax = rect.pivot = topLeft;
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -rect.anchoredPosition.y);

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        label.text = "解锁全部关卡";
        label.fontSize = 20f;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = false;
        label.color = new Color32(242, 215, 180, 255);
        label.raycastTarget = false;

        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0f);
        labelRect.pivot = new Vector2(0.5f, 1f);
        labelRect.anchoredPosition = Vector2.zero;
        labelRect.sizeDelta = new Vector2(156f, 30f);
        label.gameObject.SetActive(true);
    }

    private void UnlockAllLevels()
    {
        if (activePanel != levelSelectPanel) return;

        ClickSound();
        foreach (GameLevelDefinition level in flow.Configuration.Levels)
        {
            if (!level.isPlaceholder) flow.SaveStore.Unlock(level.id);
        }
        flow.SaveStore.Save();
        levelSelectMap.RefreshDoors();
        ShowMessage("已解锁所有可游玩关卡");
    }

    public void OpenSettings()
    {
        ClickSound();
        if (flow.State == GameFlowState.Playing) flow.PauseGame();
        masterSlider.SetValueWithoutNotify(flow.AudioPlayer.MasterVolume);
        musicSlider.SetValueWithoutNotify(flow.AudioPlayer.MusicVolume);
        soundSlider.SetValueWithoutNotify(flow.AudioPlayer.SoundVolume);
        RefreshVolumeLabels();
        SetPanel(settingsPanel);
        if (eventSystem != null) eventSystem.SetSelectedGameObject(masterSlider.gameObject);
    }

    public void OpenPause()
    {
        ClickSound();
        flow.PauseGame();
    }

    public void Resume()
    {
        ClickSound();
        flow.ResumeGame();
        SetPanel(null);
    }

    public void Back()
    {
        ClickSound();
        if (flow.State == GameFlowState.LevelSelect)
        {
            flow.ReturnToMainMenu();
            return;
        }
        flow.SaveStore.Save();
        SetPanel(flow.State == GameFlowState.Paused ? pausePanel : mainMenuPanel);
    }

    public void SetMasterVolume(float value)
    {
        flow.AudioPlayer.SetMasterVolume(value);
        RefreshVolumeLabels();
    }

    public void SetMusicVolume(float value)
    {
        flow.AudioPlayer.SetMusicVolume(value);
        RefreshVolumeLabels();
    }

    public void SetSoundVolume(float value)
    {
        flow.AudioPlayer.SetSoundVolume(value);
        RefreshVolumeLabels();
    }

    private void RefreshVolumeLabels()
    {
        masterValue.text = $"{flow.AudioPlayer.MasterVolume:P0}";
        musicValue.text = $"{flow.AudioPlayer.MusicVolume:P0}";
        soundValue.text = $"{flow.AudioPlayer.SoundVolume:P0}";
    }

    private void ClickSound()
    {
        flow.AudioPlayer.PlaySound(flow.Configuration.ButtonSound);
    }

    private void SetPanel(GameObject panel)
    {
        if (panelRevealRoutine != null)
        {
            StopCoroutine(panelRevealRoutine);
            panelRevealRoutine = null;
        }
        ResetPanelPresentation(activePanel);
        quitConfirmation.SetActive(false);
        mainMenuPanel.SetActive(panel == mainMenuPanel);
        levelSelectPanel.SetActive(panel == levelSelectPanel);
        settingsPanel.SetActive(panel == settingsPanel);
        pausePanel.SetActive(panel == pausePanel);
        if (chunkCollectionPanel != null)
            chunkCollectionPanel.gameObject.SetActive(panel == chunkCollectionPanel.gameObject);
        resultPanel.SetActive(panel == resultPanel);
        if (panel == mainMenuPanel && activePanel != mainMenuPanel) mainMenuOpenedFrame = Time.frameCount;
        activePanel = panel;
        CanvasGroup panelGroup = panel == null ? null : panel.GetComponent<CanvasGroup>();
        if (panelGroup != null)
        {
            panelGroup.alpha = 0f;
            panelGroup.interactable = true;
            panelGroup.blocksRaycasts = true;
            panelRevealRoutine = StartCoroutine(RevealPanel(panelGroup));
        }
        if (eventSystem != null)
        {
            Selectable first = panel == null || panel == mainMenuPanel || panel == levelSelectPanel || panel == chunkCollectionPanel?.gameObject
                ? null : panel.GetComponentInChildren<Selectable>();
            eventSystem.SetSelectedGameObject(first == null ? null : first.gameObject);
        }
    }

    private static void ResetPanelPresentation(GameObject panel)
    {
        if (panel == null) return;
        CanvasGroup group = panel.GetComponent<CanvasGroup>();
        if (group == null) return;
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;
    }

    private IEnumerator RevealPanel(CanvasGroup group)
    {
        const float duration = 0.12f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            group.alpha = 1f - (1f - t) * (1f - t);
            yield return null;
        }
        group.alpha = 1f;
        group.interactable = true;
        panelRevealRoutine = null;
    }

    public void ShowMessage(string text)
    {
        message.text = text;
        messageUntil = Time.unscaledTime + 4f;
    }

    internal IEnumerator PlayDialogue(DialogueView prefab, LevelDialogueLine[] lines,
        string artKey, Sprite playerPortrait)
    {
        DialogueView view = Instantiate(prefab, transition.transform.parent, false);
        AttachStoryOverlay(view.gameObject);
        view.ApplySeason(GetDialogueSeason(artKey));
        view.LeftPortrait.sprite = playerPortrait;
        foreach (LevelDialogueLine line in lines)
        {
            if (line == null || string.IsNullOrWhiteSpace(line.text)) continue;
            bool playerSpeaking = line.speaker == LevelDialogueLine.SpeakerSide.Player;
            view.LeftPortrait.enabled = playerSpeaking && view.LeftPortrait.sprite != null;
            view.RightPortrait.enabled = !playerSpeaking && view.RightPortrait.sprite != null;
            view.SpeakerName.text = string.IsNullOrWhiteSpace(line.speakerName)
                ? (playerSpeaking ? "主角" : "黑影") : line.speakerName;
            view.BodyText.text = line.text;
            storyAdvanceRequested = false;
            yield return new WaitUntil(() => storyAdvanceRequested);
        }
        ClearStory();
    }

    internal IEnumerator PlayCompletionStory(LevelStorySlide[] slides)
    {
        var overlay = new GameObject("CompletionStory", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(transition.transform.parent, false);
        AttachStoryOverlay(overlay);
        Image backdrop = overlay.GetComponent<Image>();
        backdrop.color = Color.black;
        Stretch(backdrop.rectTransform);

        var artObject = new GameObject("Artwork", typeof(RectTransform), typeof(Image));
        artObject.transform.SetParent(overlay.transform, false);
        Image artwork = artObject.GetComponent<Image>();
        artwork.preserveAspect = true;
        artwork.raycastTarget = false;
        Stretch(artwork.rectTransform);

        foreach (LevelStorySlide slide in slides)
        {
            if (slide == null || slide.artwork == null) continue;
            artwork.sprite = slide.artwork;
            storyAdvanceRequested = false;
            float end = Time.unscaledTime + Mathf.Max(0.1f, slide.duration);
            yield return new WaitUntil(() => storyAdvanceRequested || Time.unscaledTime >= end);
        }
        ClearStory();
    }

    internal void ClearStory()
    {
        if (storyOverlay == null) return;
        storyOverlay.SetActive(false);
        Destroy(storyOverlay);
        storyOverlay = null;
    }

    private void AttachStoryOverlay(GameObject overlay)
    {
        storyStartFrame = Time.frameCount;
        storyOverlay = overlay;
        overlay.transform.SetSiblingIndex(transition.transform.GetSiblingIndex());
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static DialogueView.Season GetDialogueSeason(string artKey)
    {
        if (artKey != null && artKey.StartsWith("Summer", System.StringComparison.Ordinal))
            return DialogueView.Season.Summer;
        if (artKey != null && artKey.StartsWith("Autumn", System.StringComparison.Ordinal))
            return DialogueView.Season.Autumn;
        if (artKey != null && artKey.StartsWith("Winter", System.StringComparison.Ordinal))
            return DialogueView.Season.Winter;
        return DialogueView.Season.Spring;
    }

    public IEnumerator FadeTo(float alpha, float duration)
    {
        transition.blocksRaycasts = true;
        float start = transition.alpha;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            transition.alpha = Mathf.Lerp(start, alpha, duration <= 0f ? 1f : elapsed / duration);
            yield return null;
        }
        transition.alpha = alpha;
        transition.blocksRaycasts = alpha > 0f;
    }
}
