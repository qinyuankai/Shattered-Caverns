using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(30)]
public class ChunkInteractionHud : MonoBehaviour
{
    private const float FrameLeftPadding = 107f / 1254f;
    private const float FrameTopPadding = 101f / 1254f;
    private const float PauseButtonTopPadding = 126f / 724f;

    [SerializeField] private RectTransform pauseButton;
    [SerializeField] private TMP_FontAsset countFont;
    [SerializeField] private Sprite frameSprite;
    [SerializeField] private Sprite countFrameSprite;
    [SerializeField] private Sprite directionSprite;
    [SerializeField] private Sprite transferSprite;
    [SerializeField] private Sprite wallSprite;
    [SerializeField, Min(1f)] private float frameSize = 120f;
    [SerializeField, Min(0f)] private float frameLeftMargin = 50.36f;

    private PlayerChunkInteraction interaction;
    private Camera gameplayCamera;
    private SpriteRenderer[] playerSprites = System.Array.Empty<SpriteRenderer>();
    private RectTransform hud;
    private RectTransform display;
    private RectTransform directionalGroup;
    private Image directionArrow;
    private Image transferArrow;
    private Image wall;
    private TMP_Text countLabel;
    private ChunkInteractionAvailability displayedAvailability;
    private Vector2 displayedDirection;
    private int displayedCount = -1;

    private void Awake()
    {
        if (pauseButton == null || countFont == null || frameSprite == null ||
            countFrameSprite == null || directionSprite == null || transferSprite == null || wallSprite == null)
        {
            Debug.LogError("Chunk interaction HUD is missing a reference.", this);
            enabled = false;
            return;
        }

        hud = (RectTransform)transform;
        display = CreateRect("ChunkInteractionDisplay", hud);
        display.anchorMin = display.anchorMax = new Vector2(0f, 1f);
        display.sizeDelta = Vector2.one * frameSize;
        CreateImage("Frame", display, frameSprite, Vector2.zero, frameSize);

        directionalGroup = CreateRect("Direction", display);
        directionArrow = CreateImage("Arrow", directionalGroup, directionSprite, Vector2.zero, frameSize * 0.71f);
        wall = CreateImage("Wall", directionalGroup, wallSprite, Vector2.right * (frameSize * 0.24f), frameSize * 0.28f);
        transferArrow = CreateImage("Transfer", display, transferSprite,
            new Vector2(0.30f, -0.21f) * frameSize, frameSize * 0.40f);

        Vector2 countCenter = new Vector2(0.31f, -0.33f) * frameSize;
        Image countFrame = CreateImage("CountFrame", display, countFrameSprite, countCenter, frameSize * 0.30f);
        RectTransform countRect = CreateRect("Count", countFrame.rectTransform);
        countRect.sizeDelta = Vector2.one * (frameSize * 0.20f);
        countLabel = countRect.gameObject.AddComponent<TextMeshProUGUI>();
        countLabel.font = countFont;
        countLabel.fontSize = frameSize * 0.105f;
        countLabel.fontSharedMaterial = countFont.material;
        countLabel.alignment = TextAlignmentOptions.Center;
        countLabel.color = new Color32(243, 216, 177, 255);
        countLabel.raycastTarget = false;
        display.gameObject.SetActive(false);
    }

    public void Bind(PlayerChunkInteraction source)
    {
        interaction = source;
        gameplayCamera = source != null ? Camera.main : null;
        playerSprites = source != null ? source.GetComponentsInChildren<SpriteRenderer>(true) : System.Array.Empty<SpriteRenderer>();
        displayedAvailability = ChunkInteractionAvailability.Unavailable;
        if (display != null) display.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        displayedAvailability = ChunkInteractionAvailability.Unavailable;
        if (display != null) display.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (interaction != null && interaction.CurrentState is
            (PlayerChunkInteractionState.Placing or PlayerChunkInteractionState.Removing))
        {
            bool showSnapshot = displayedAvailability != ChunkInteractionAvailability.Unavailable &&
                GameFlowController.Instance?.State == GameFlowState.Playing;
            if (showSnapshot) UpdateDisplayPosition();
            if (display.gameObject.activeSelf != showSnapshot) display.gameObject.SetActive(showSnapshot);
            return;
        }

        ChunkInteractionCandidate candidate = interaction == null ? default : interaction.GetInteractionCandidate();
        ChunkInteractionAvailability availability = candidate.Availability;
        if (availability == ChunkInteractionAvailability.Unavailable ||
            availability == ChunkInteractionAvailability.CanRotateCurrentChunk)
        {
            displayedAvailability = ChunkInteractionAvailability.Unavailable;
            if (display.gameObject.activeSelf) display.gameObject.SetActive(false);
            return;
        }

        if (displayedAvailability != availability || displayedDirection != candidate.Direction)
        {
            displayedAvailability = availability;
            displayedDirection = candidate.Direction;
            UpdateIcons(availability, candidate.Direction);
        }

        if (displayedCount != candidate.AvailableChunkCount)
        {
            displayedCount = candidate.AvailableChunkCount;
            countLabel.text = displayedCount.ToString();
        }

        UpdateDisplayPosition();
        if (!display.gameObject.activeSelf) display.gameObject.SetActive(true);
    }

    private void UpdateDisplayPosition()
    {
        Rect buttonRect = pauseButton.rect;
        float buttonVisualTop = buttonRect.yMax - buttonRect.height * PauseButtonTopPadding;
        Vector3 buttonTop = hud.InverseTransformPoint(pauseButton.TransformPoint(new Vector2(buttonRect.center.x, buttonVisualTop)));
        Rect hudRect = hud.rect;
        Vector2 anchor = new Vector2(hudRect.xMin, hudRect.yMax);
        Vector2 position = new Vector2(
            frameLeftMargin + frameSize * (0.5f - FrameLeftPadding),
            buttonTop.y - anchor.y - frameSize * (0.5f - FrameTopPadding));
        if (OverlapsPlayerAt(anchor + position)) position.y -= display.rect.height;

        if (display.anchoredPosition != position) display.anchoredPosition = position;
    }

    private bool OverlapsPlayerAt(Vector2 center)
    {
        if (playerSprites.Length == 0) return false;
        if (gameplayCamera == null || !gameplayCamera.isActiveAndEnabled)
            gameplayCamera = Camera.main;
        if (gameplayCamera == null) return false;

        Rect displayRect = display.rect;
        Vector2 screenMin = RectTransformUtility.WorldToScreenPoint(null, hud.TransformPoint(center + displayRect.min));
        Vector2 screenMax = RectTransformUtility.WorldToScreenPoint(null, hud.TransformPoint(center + displayRect.max));
        Ray lowerRay = gameplayCamera.ScreenPointToRay(screenMin);
        Ray upperRay = gameplayCamera.ScreenPointToRay(screenMax);
        Plane playerPlane = new Plane(Vector3.forward, interaction.transform.position);
        if (!playerPlane.Raycast(lowerRay, out float lowerDistance) ||
            !playerPlane.Raycast(upperRay, out float upperDistance))
            return false;

        Vector3 lower = lowerRay.GetPoint(lowerDistance);
        Vector3 upper = upperRay.GetPoint(upperDistance);
        Rect area = Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);
        foreach (SpriteRenderer sprite in playerSprites)
        {
            if (sprite == null || !sprite.enabled || !sprite.gameObject.activeInHierarchy || sprite.sprite == null) continue;

            Bounds bounds = sprite.bounds;
            Rect spriteArea = Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y);
            if (area.Overlaps(spriteArea)) return true;
        }

        return false;
    }

    private void UpdateIcons(ChunkInteractionAvailability availability, Vector2 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        directionalGroup.localRotation = Quaternion.Euler(0f, 0f, angle);

        bool blocked = availability == ChunkInteractionAvailability.BlockedByWall;
        directionArrow.rectTransform.sizeDelta = Vector2.one * (frameSize * (blocked ? 0.64f : 0.71f));
        directionArrow.rectTransform.anchoredPosition = new Vector2(blocked ? -0.045f : 0f, 0.014f) * frameSize;
        wall.gameObject.SetActive(blocked);

        bool removing = availability == ChunkInteractionAvailability.CanRemove;
        transferArrow.gameObject.SetActive(removing || availability == ChunkInteractionAvailability.CanPlace);
        transferArrow.rectTransform.localScale = new Vector3(removing ? -1f : 1f, 1f, 1f);
        transferArrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, removing ? 19f : -19f);
    }

    private static RectTransform CreateRect(string name, RectTransform parent)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
        return rect;
    }

    private static Image CreateImage(string name, RectTransform parent, Sprite sprite, Vector2 position, float width)
    {
        RectTransform rect = CreateRect(name, parent);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(width, width * sprite.rect.height / sprite.rect.width);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }
}

