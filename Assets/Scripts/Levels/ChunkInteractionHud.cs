using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(30)]
public class ChunkInteractionHud : MonoBehaviour
{
    private const float FrameLeftPadding = 107f / 1254f;
    private const float FrameTopPadding = 101f / 1254f;
    private const float PauseButtonTopPadding = 126f / 724f;
    private const float PreFreezeFillLimit = 0.99f;

    [Serializable]
    private sealed class IconSet
    {
        public Sprite frame;
        public Sprite countFrame;
        public Sprite directionArrow;
        public Sprite transferArrow;
        public Sprite wall;

        public bool IsComplete => frame != null && countFrame != null && directionArrow != null
            && transferArrow != null && wall != null;
    }

    [Serializable]
    private sealed class SeasonalStyle
    {
        public string scenePrefix;
        public IconSet icons;
        public Sprite freezeFillSprite;
        public Vector2 freezeCenter;
        [Range(0f, 0.5f)] public float freezeRadius;
    }

    [SerializeField] private RectTransform pauseButton;
    [SerializeField] private TMP_FontAsset countFont;
    [SerializeField] private IconSet defaultIcons;
    [SerializeField] private SeasonalStyle[] seasonalStyles = Array.Empty<SeasonalStyle>();
    [SerializeField, Min(1f)] private float frameSize = 120f;
    [SerializeField, Min(0f)] private float frameLeftMargin = 50.36f;

    private PlayerChunkInteraction interaction;
    private PlayerFreezeController freezeController;
    private SeasonalStyle activeStyle;
    private Camera gameplayCamera;
    private SpriteRenderer[] playerSprites = System.Array.Empty<SpriteRenderer>();
    private RectTransform hud;
    private RectTransform display;
    private RectTransform actionIcons;
    private RectTransform directionalGroup;
    private Image freezeFill;
    private Image frame;
    private Image countFrame;
    private Image directionArrow;
    private Image transferArrow;
    private Image wall;
    private TMP_Text countLabel;
    private ChunkInteractionAvailability displayedAvailability;
    private Vector2 displayedDirection;
    private int displayedCount = -1;

    private void Awake()
    {
        if (pauseButton == null || countFont == null || defaultIcons == null || !defaultIcons.IsComplete)
        {
            Debug.LogError("Chunk interaction HUD is missing a reference.", this);
            enabled = false;
            return;
        }

        hud = (RectTransform)transform;
        display = CreateRect("ChunkInteractionDisplay", hud);
        display.anchorMin = display.anchorMax = new Vector2(0f, 1f);
        display.sizeDelta = Vector2.one * frameSize;
        IconSet icons = activeStyle?.icons ?? defaultIcons;
        frame = CreateImage("Frame", display, icons.frame, Vector2.zero, frameSize);
        freezeFill = CreateRect("FreezeProgress", display).gameObject.AddComponent<Image>();
        freezeFill.type = Image.Type.Filled;
        freezeFill.fillMethod = Image.FillMethod.Radial360;
        freezeFill.fillOrigin = (int)Image.Origin360.Top;
        freezeFill.fillClockwise = true;
        freezeFill.fillAmount = 0f;
        freezeFill.raycastTarget = false;
        SetFreezeFillLayout();

        actionIcons = CreateRect("ActionIcons", display);
        directionalGroup = CreateRect("Direction", actionIcons);
        directionArrow = CreateImage("Arrow", directionalGroup, icons.directionArrow, Vector2.zero, frameSize * 0.71f);
        wall = CreateImage("Wall", directionalGroup, icons.wall, Vector2.right * (frameSize * 0.24f), frameSize * 0.28f);
        transferArrow = CreateImage("Transfer", actionIcons, icons.transferArrow,
            new Vector2(0.30f, -0.21f) * frameSize, frameSize * 0.40f);

        Vector2 countCenter = new Vector2(0.31f, -0.33f) * frameSize;
        countFrame = CreateImage("CountFrame", actionIcons, icons.countFrame, countCenter, frameSize * 0.30f);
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

    public void Bind(PlayerChunkInteraction source, string seasonalArtKey)
    {
        interaction = source;
        activeStyle = ResolveStyle(seasonalArtKey);
        freezeController = source != null && activeStyle != null && activeStyle.freezeRadius > 0f
            ? source.GetComponent<PlayerFreezeController>()
            : null;
        gameplayCamera = source != null ? Camera.main : null;
        playerSprites = source != null ? source.GetComponentsInChildren<SpriteRenderer>(true) : System.Array.Empty<SpriteRenderer>();
        displayedAvailability = ChunkInteractionAvailability.Unavailable;
        if (display == null) return;

        IconSet icons = activeStyle?.icons ?? defaultIcons;
        frame.sprite = icons.frame;
        countFrame.sprite = icons.countFrame;
        directionArrow.sprite = icons.directionArrow;
        transferArrow.sprite = icons.transferArrow;
        wall.sprite = icons.wall;
        SetFreezeFillLayout();
        freezeFill.fillAmount = 0f;
        display.gameObject.SetActive(false);
    }

    private SeasonalStyle ResolveStyle(string seasonalArtKey)
    {
        if (interaction == null || string.IsNullOrEmpty(seasonalArtKey)) return null;

        foreach (SeasonalStyle style in seasonalStyles)
        {
            if (!string.IsNullOrEmpty(style.scenePrefix) && style.icons != null && style.icons.IsComplete
                && seasonalArtKey.StartsWith(style.scenePrefix, StringComparison.Ordinal))
                return style;
        }
        return null;
    }

    private void SetFreezeFillLayout()
    {
        freezeFill.sprite = activeStyle?.freezeFillSprite;
        RectTransform rect = freezeFill.rectTransform;
        rect.anchoredPosition = (activeStyle?.freezeCenter ?? Vector2.zero) * frameSize;
        rect.sizeDelta = Vector2.one * (2f * frameSize * (activeStyle?.freezeRadius ?? 0f));
    }

    private void OnDisable()
    {
        displayedAvailability = ChunkInteractionAvailability.Unavailable;
        if (display != null) display.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        bool showFreeze = UpdateFreezeFill();
        if (interaction != null && interaction.CurrentState is
            (PlayerChunkInteractionState.Placing or PlayerChunkInteractionState.Removing))
        {
            bool showSnapshot = displayedAvailability != ChunkInteractionAvailability.Unavailable &&
                GameFlowController.Instance?.State == GameFlowState.Playing;
            SetDisplayVisibility(showSnapshot, showFreeze);
            return;
        }

        ChunkInteractionCandidate candidate = interaction == null ? default : interaction.GetInteractionCandidate();
        ChunkInteractionAvailability availability = candidate.Availability;
        if (availability == ChunkInteractionAvailability.Unavailable ||
            availability == ChunkInteractionAvailability.CanRotateCurrentChunk)
        {
            displayedAvailability = ChunkInteractionAvailability.Unavailable;
            SetDisplayVisibility(false, showFreeze);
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

        SetDisplayVisibility(true, showFreeze);
    }

    private bool UpdateFreezeFill()
    {
        float progress = 0f;
        if (interaction != null && activeStyle != null && activeStyle.freezeRadius > 0f
            && GameFlowController.Instance?.State == GameFlowState.Playing)
        {
            progress = interaction.IsPlayerFrozen ? 1f :
                Mathf.Min(freezeController != null ? freezeController.FreezeProgress : 0f, PreFreezeFillLimit);
        }
        freezeFill.fillAmount = progress;
        return progress > 0f;
    }

    private void SetDisplayVisibility(bool showActions, bool showFreeze)
    {
        if (actionIcons.gameObject.activeSelf != showActions) actionIcons.gameObject.SetActive(showActions);

        bool visible = showActions || showFreeze;
        if (visible) UpdateDisplayPosition();
        if (display.gameObject.activeSelf != visible) display.gameObject.SetActive(visible);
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
        Canvas canvas = hud.GetComponentInParent<Canvas>();
        Camera canvasCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        Vector2 screenMin = RectTransformUtility.WorldToScreenPoint(canvasCamera, hud.TransformPoint(center + displayRect.min));
        Vector2 screenMax = RectTransformUtility.WorldToScreenPoint(canvasCamera, hud.TransformPoint(center + displayRect.max));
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

