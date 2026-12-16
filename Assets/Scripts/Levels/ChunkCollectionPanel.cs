using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ChunkCollectionPanel : MonoBehaviour
{
    private const float NavigationArrowVisibleHeightRatio = 670f / 1254f;

    [SerializeField, Range(0.1f, 0.9f)] private float previewHeightRatio = 0.85f;
    [SerializeField] private Sprite navigationArrow;

    private readonly List<LevelChunkConfiguration> pages = new List<LevelChunkConfiguration>();
    private RectTransform panelRect;
    private RectTransform preview;
    private RectTransform content;
    private TMP_Text heading;
    private Button previous;
    private Button next;
    private LevelManager levelManager;
    private int page;
    private Sprite seasonalNavigationArrow;

    internal void ApplyNavigationArtwork(Sprite arrow)
    {
        seasonalNavigationArrow = arrow;
        if (previous != null) previous.image.overrideSprite = seasonalNavigationArrow;
        if (next != null) next.image.overrideSprite = seasonalNavigationArrow;
    }

    internal void Open(LevelManager manager, TMP_FontAsset font)
    {
        if (preview == null) Build(font);

        levelManager = manager;
        pages.Clear();
        foreach (LevelChunkConfiguration configuration in manager.ChunkConfigurations)
        {
            if (configuration != null && configuration.isMovable && configuration.chunk != null)
                pages.Add(configuration);
        }

        page = 0;
        RefreshPage();
        UpdateLayout();
    }

    private void Update()
    {
        bool goBack = Input.GetKeyDown(KeyCode.A);
        bool goForward = Input.GetKeyDown(KeyCode.D);
        if (goBack != goForward) ChangePage(goForward ? 1 : -1);
    }

    private void OnDisable()
    {
        ClearPreview();
        pages.Clear();
        levelManager = null;
    }

    private void OnRectTransformDimensionsChange()
    {
        if (next != null) UpdateLayout();
    }

    private void Build(TMP_FontAsset font)
    {
        panelRect = (RectTransform)transform;
        preview = CreateRect(transform, "Preview");
        preview.gameObject.AddComponent<RectMask2D>();

        heading = CreateText(transform, "ChunkStatus", font, "", 26, 0.9625f);
        previous = CreateArrow("Previous", -1);
        next = CreateArrow("Next", 1);
    }

    private void UpdateLayout()
    {
        Vector2 size = panelRect.rect.size;
        if (size.x <= 0f || size.y <= 0f) return;
        float side = Mathf.Min(size.y * previewHeightRatio, size.x * 0.78f);
        preview.sizeDelta = Vector2.one * side;
        float sideSpace = (size.x - side) * 0.5f;
        float arrowSize = Mathf.Min(size.y * 0.1f / NavigationArrowVisibleHeightRatio, sideSpace);
        float halfArrow = arrowSize * 0.5f;
        float offset = side * 0.5f + Mathf.Min(halfArrow + 12f, sideSpace - halfArrow);
        previous.GetComponent<RectTransform>().sizeDelta = Vector2.one * arrowSize;
        next.GetComponent<RectTransform>().sizeDelta = Vector2.one * arrowSize;
        previous.GetComponent<RectTransform>().anchoredPosition = Vector2.left * offset;
        next.GetComponent<RectTransform>().anchoredPosition = Vector2.right * offset;
    }

    private Button CreateArrow(string name, int direction)
    {
        RectTransform rect = CreateRect(transform, name);
        rect.localScale = new Vector3(direction, 1f, 1f);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = navigationArrow;
        image.overrideSprite = seasonalNavigationArrow;
        image.preserveAspect = true;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.9f, 0.9f, 0.9f);
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.72f, 0.72f, 0.72f);
        button.colors = colors;
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        button.onClick.AddListener(() => ChangePage(direction));
        return button;
    }

    private void ChangePage(int direction)
    {
        int target = page + direction;
        if (target < 0 || target >= pages.Count) return;
        page = target;
        RefreshPage();
        GameFlowController flow = GameFlowController.Instance;
        flow?.AudioPlayer.PlaySound(flow.Configuration.ButtonSound);
    }

    private void RefreshPage()
    {
        ClearPreview();
        previous.interactable = page > 0;
        next.interactable = page + 1 < pages.Count;
        preview.gameObject.SetActive(pages.Count > 0);
        if (pages.Count == 0)
        {
            heading.text = "本关暂无可移动区块";
            return;
        }

        LevelChunkConfiguration configuration = pages[page];
        int id = configuration.chunk.ChunkId;
        bool unlocked = levelManager.IsChunkUnlocked(id);
        int required = Mathf.Max(1, configuration.requiredFragmentCount);
        heading.text = configuration.IsPlaced ? "已放置" : unlocked ? "已解锁" : "未解锁";

        content = CreateRect(preview, "Page");
        content.anchorMin = Vector2.zero;
        content.anchorMax = Vector2.one;
        ChunkPreviewGraphic.DrawChunk(content, configuration.chunk);
        ChunkPreviewGraphic.DrawOverlay(content, levelManager, id, required, unlocked);
    }

    private void ClearPreview()
    {
        if (content == null) return;
        content.gameObject.SetActive(false);
        Destroy(content.gameObject);
        content = null;
    }

    private static TMP_Text CreateText(Transform parent, string name, TMP_FontAsset font, string value,
        float fontSize, float verticalAnchor)
    {
        RectTransform rect = CreateRect(parent, name);
        rect.anchorMin = new Vector2(0f, verticalAnchor);
        rect.anchorMax = new Vector2(1f, verticalAnchor);
        rect.sizeDelta = new Vector2(0f, 54f);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.raycastTarget = false;
        text.color = new Color(0.97f, 0.86f, 0.68f);
        return text;
    }

    private static RectTransform CreateRect(Transform parent, string name)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
        return rect;
    }
}
