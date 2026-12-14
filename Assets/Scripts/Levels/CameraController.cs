using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(20)]
public class CameraController : MonoBehaviour
{
    private const float ChunkEdgeTolerance = 0.05f;

    [SerializeField] private PlayerChunkTracker playerChunkTracker;
    [SerializeField] private Transform player;
    [SerializeField] private Material defaultBackgroundMaterial;
    [SerializeField, Min(0f)] private float smoothTime = 0.2f;
    [SerializeField] private float cameraZ = -10f;
    [SerializeField, Min(0f)] private float topPadding = 0.5f;
    [SerializeField, Min(0f)] private float wideOverviewTopCrop = 2f;
    [FormerlySerializedAs("wideOverviewSidePadding")]
    [SerializeField, Min(0f)] private float overviewSidePadding = 1f;
    [FormerlySerializedAs("openingOverviewTransitionSeconds")]
    [SerializeField, Min(0f)] private float overviewTransitionSeconds = 1f;

    private Camera controlledCamera;
    private SpriteRenderer backdrop;
    private Vector2 backdropPan;
    private float backdropHorizontalRepeatSpeed;
    private float backdropStartX;
    private float backdropVerticalAnchor;
    private LevelManager levelManager;
    private Vector3 movementVelocity;
    private float followSize;
    private ChunkController followChunk;
    private Rect followChunkBounds;
    private bool hasChunkToLeft;
    private bool hasChunkToRight;
    private bool isViewingOverview;
    private int placedChunkCount;
    private Rect overviewBounds;
    private Vector2 overviewPosition;
    private float overviewAspect;
    private float overviewSize;
    private bool isTransitioningOverview;
    private Vector2 overviewTransitionStartPosition;
    private float overviewTransitionStartSize;
    private float overviewTransitionElapsed;
    private bool isFocusedForInteraction;
    private Rect interactionBounds;
    private Vector2 heldPosition;
    private float heldSize;
    private float holdTimeRemaining;
    private int viewStartedFrame;

    private void Start()
    {
        if (!controlledCamera.orthographic) return;

        var level = LevelManager.FindSceneVisuals(gameObject.scene.path);
        Sprite sprite = level?.cameraBackground;
        if (sprite != null)
        {
            backdrop = new GameObject("CameraBackground").AddComponent<SpriteRenderer>();
            backdrop.transform.SetParent(transform, false);
            backdrop.transform.localPosition = Vector3.forward * (controlledCamera.nearClipPlane + 1f);
            backdrop.sprite = sprite;
            backdropPan = Vector2.Max(level.cameraBackgroundPan, Vector2.zero);
            backdropHorizontalRepeatSpeed = Mathf.Clamp01(level.cameraBackgroundHorizontalRepeatSpeed);
            if (backdropHorizontalRepeatSpeed > 0f)
            {
                backdrop.drawMode = SpriteDrawMode.Tiled;
                backdropStartX = player != null ? player.position.x : transform.position.x;
            }

            backdropVerticalAnchor = level.cameraBackgroundVerticalAnchor;
            Material material = level.cameraBackgroundMaterial != null
                ? level.cameraBackgroundMaterial : defaultBackgroundMaterial;
            if (material != null)
            {
                backdrop.sharedMaterial = material;
            }
            backdrop.sortingLayerName = "Background";
            backdrop.sortingOrder = short.MinValue;
        }

        TrackFollowChunk();
        if (placedChunkCount > 0)
        {
            GetFollowView(out Vector2 position, out float size);
            ApplyView(position, size);
            EnterOverview();
        }

        FitBackdrop();
    }

    private void OnEnable()
    {
        if (levelManager != null)
        {
            levelManager.ChunkLayoutChanged += RefreshOverviewBounds;
            levelManager.PlacedChunkLayoutChanged += RefreshFollowBounds;
            RefreshOverviewBounds();
            RefreshFollowBounds();
        }
    }

    private void OnDisable()
    {
        if (levelManager != null)
        {
            levelManager.ChunkLayoutChanged -= RefreshOverviewBounds;
            levelManager.PlacedChunkLayoutChanged -= RefreshFollowBounds;
        }

        isViewingOverview = false;
        isTransitioningOverview = false;
    }

    private void FitBackdrop()
    {
        if (backdrop == null) return;
        Vector2 size = backdrop.sprite.bounds.size;
        float viewHeight = controlledCamera.orthographicSize * 2f;
        Vector2 viewSize = new Vector2(viewHeight * controlledCamera.aspect, viewHeight);
        bool repeatsHorizontally = backdropHorizontalRepeatSpeed > 0f;
        Vector2 pan = backdropPan;
        if (repeatsHorizontally) pan.x = 0f;
        Vector2 offset = Vector2.zero;
        if (pan != Vector2.zero && player != null && placedChunkCount > 0)
        {
            Vector2 travel = Vector2.Scale(viewSize, pan);
            Vector2 position = player.position;
            float x = Mathf.InverseLerp(overviewBounds.xMin, overviewBounds.xMax, position.x);
            float y = Mathf.InverseLerp(overviewBounds.yMin, overviewBounds.yMax, position.y);
            offset = Vector2.Scale(travel, Vector2.one - 2f * new Vector2(x, y));
            viewSize += 2f * travel;
        }

        float scale = viewSize.y / size.y;
        if (repeatsHorizontally)
        {
            float width = size.x * scale;
            int tilesOnEachSide = Mathf.CeilToInt(viewSize.x / (2f * width));
            backdrop.size = new Vector2((2 * tilesOnEachSide + 1) * size.x, size.y);

            float referenceWidth = size.x * (2f * followSize / size.y);
            float trackedX = player != null ? player.position.x : transform.position.x;
            float cycles = (trackedX - backdropStartX) * backdropHorizontalRepeatSpeed / referenceWidth;
            offset.x = (Mathf.Floor(cycles + 0.5f) - cycles) * width;
        }
        else
        {
            scale = Mathf.Max(scale, viewSize.x / size.x);
        }

        float verticalMargin = (size.y * scale - viewHeight) * 0.5f;
        offset.y += backdropVerticalAnchor * Mathf.Max(0f, verticalMargin - Mathf.Abs(offset.y));
        backdrop.transform.localScale = new Vector3(scale, scale, 1f);
        Vector3 localPosition = backdrop.transform.localPosition;
        backdrop.transform.localPosition = new Vector3(offset.x, offset.y, localPosition.z);
    }

    private void Awake()
    {
        controlledCamera = GetComponent<Camera>();
        followSize = controlledCamera.orthographicSize;
        levelManager = FindObjectOfType<LevelManager>();

        if (playerChunkTracker == null)
        {
            playerChunkTracker = FindObjectOfType<PlayerChunkTracker>();
        }

        if (player == null && playerChunkTracker != null)
        {
            player = playerChunkTracker.transform;
        }

        if (playerChunkTracker == null)
        {
            Debug.LogError("PlayerChunkTracker is not found.", this);
        }
    }

    private void Update()
    {
        GameFlowController flow = GameFlowController.Instance;
        if (!controlledCamera.orthographic || isFocusedForInteraction || Time.timeScale == 0f
            || (flow != null && flow.BlocksGameplayInput) || !Input.GetKeyDown(KeyCode.M))
        {
            return;
        }

        if (placedChunkCount == 1)
        {
            return;
        }

        if (isViewingOverview)
        {
            isViewingOverview = false;
            BeginOverviewTransition();
        }
        else if (holdTimeRemaining <= 0f && placedChunkCount > 0)
        {
            EnterOverview();
        }
    }

    private void LateUpdate()
    {
        TrackFollowChunk();
        UpdateCameraView();
        FitBackdrop();
    }

    private void UpdateCameraView()
    {
        if (isFocusedForInteraction)
        {
            UpdateOverviewView();
            return;
        }

        if (holdTimeRemaining > 0f)
        {
            if (Time.frameCount != viewStartedFrame)
            {
                holdTimeRemaining -= Time.deltaTime;
            }

            if (holdTimeRemaining > 0f)
            {
                ApplyHeldView();
                return;
            }

            if (isViewingOverview || isTransitioningOverview) BeginOverviewTransition();
        }

        if (isViewingOverview || isTransitioningOverview)
        {
            UpdateOverviewView();
            return;
        }

        GetFollowView(out Vector2 targetPosition, out float size);
        if (controlledCamera.orthographic) controlledCamera.orthographicSize = size;
        if (playerChunkTracker == null)
        {
            return;
        }

        Vector3 target = new Vector3(targetPosition.x, targetPosition.y, cameraZ);

        transform.position = Vector3.SmoothDamp(
            transform.position,
            target,
            ref movementVelocity,
            smoothTime
        );
    }

    private void RefreshOverviewBounds()
    {
        if (!controlledCamera.orthographic) return;

        placedChunkCount = GetOverviewBounds(out Rect bounds);
        if (placedChunkCount == 0) return;

        bool boundsChanged = bounds.min != overviewBounds.min || bounds.max != overviewBounds.max;
        if (boundsChanged)
        {
            overviewBounds = bounds;
            overviewAspect = 0f;
        }

        if (isFocusedForInteraction)
        {
            if (placedChunkCount == 1) isViewingOverview = true;
        }
        else if (isViewingOverview && boundsChanged)
        {
            BeginOverviewTransition();
        }
        else if (!isViewingOverview && placedChunkCount == 1)
        {
            EnterOverview();
        }
    }

    private void EnterOverview()
    {
        isViewingOverview = true;
        BeginOverviewTransition();
    }

    private void BeginOverviewTransition()
    {
        isTransitioningOverview = true;
        overviewTransitionStartPosition = transform.position;
        overviewTransitionStartSize = controlledCamera.orthographicSize;
        overviewTransitionElapsed = 0f;
        viewStartedFrame = Time.frameCount;
        movementVelocity = Vector3.zero;
    }

    private void UpdateOverviewView()
    {
        Vector2 position;
        float size;
        if (isFocusedForInteraction)
        {
            CalculateOverviewView(interactionBounds, controlledCamera.aspect, out position, out size);
        }
        else if (isViewingOverview)
        {
            float aspect = controlledCamera.aspect;
            if (aspect > 0f && (aspect != overviewAspect || overviewSize <= 0f))
            {
                CalculateOverviewView(overviewBounds, aspect, out overviewPosition, out overviewSize);
                overviewAspect = aspect;
            }

            position = overviewPosition;
            size = overviewSize;
        }
        else
        {
            GetFollowView(out position, out size);
        }

        if (isTransitioningOverview)
        {
            if (Time.frameCount != viewStartedFrame)
            {
                GameFlowController flow = GameFlowController.Instance;
                bool isInteractionPaused = Time.timeScale == 0f && flow != null && !flow.BlocksGameplayInput;
                overviewTransitionElapsed += isInteractionPaused ? Time.unscaledDeltaTime : Time.deltaTime;
            }
            if (overviewTransitionElapsed < overviewTransitionSeconds)
            {
                float blend = Mathf.SmoothStep(0f, 1f, overviewTransitionElapsed / overviewTransitionSeconds);
                ApplyView(Vector2.Lerp(overviewTransitionStartPosition, position, blend),
                    Mathf.Lerp(overviewTransitionStartSize, size, blend));
                return;
            }

            isTransitioningOverview = false;
        }

        ApplyView(position, size);
    }

    private void CalculateOverviewView(Rect bounds, float aspect, out Vector2 position, out float size)
    {
        if (bounds.width >= bounds.height * aspect)
        {
            bounds.yMax = Mathf.Max(bounds.yMin, bounds.yMax - wideOverviewTopCrop);
            bounds.xMin -= overviewSidePadding;
            bounds.xMax += overviewSidePadding;
        }
        else
        {
            bounds.yMax += topPadding;
        }

        position = bounds.center;
        size = 0.5f * Mathf.Max(bounds.height, bounds.width / aspect);
    }

    public void HoldView(Vector2 position, float orthographicSize, float duration)
    {
        if (controlledCamera == null || !controlledCamera.orthographic
            || !IsFinite(position.x) || !IsFinite(position.y)
            || !IsFinite(orthographicSize) || orthographicSize <= 0f
            || !IsFinite(duration) || duration <= 0f)
        {
            return;
        }

        heldPosition = position;
        heldSize = orthographicSize;
        holdTimeRemaining = duration;
        movementVelocity = Vector3.zero;

        if (!isFocusedForInteraction)
        {
            viewStartedFrame = Time.frameCount;
            ApplyHeldView();
        }
    }

    internal void FocusForInteraction(ChunkController source, ChunkController target)
    {
        if (isViewingOverview || !controlledCamera.orthographic || source == null
            || !source.TryGetWorldBounds(out Rect bounds)) return;

        if (target != null && target != source && target.TryGetWorldBounds(out Rect targetBounds))
        {
            bounds = CombineBounds(bounds, targetBounds);
        }

        if (isFocusedForInteraction && bounds.min == interactionBounds.min && bounds.max == interactionBounds.max) return;

        interactionBounds = bounds;
        isFocusedForInteraction = true;
        BeginOverviewTransition();
    }

    internal void EndInteractionFocus()
    {
        if (!isFocusedForInteraction)
        {
            return;
        }

        isFocusedForInteraction = false;
        if (holdTimeRemaining > 0f)
        {
            viewStartedFrame = Time.frameCount;
            ApplyHeldView();
            return;
        }

        BeginOverviewTransition();
    }

    private void ApplyHeldView()
    {
        ApplyView(heldPosition, heldSize);
    }

    private void ApplyView(Vector2 position, float size)
    {
        transform.position = new Vector3(position.x, position.y, cameraZ);
        controlledCamera.orthographicSize = size;
    }

    private int GetOverviewBounds(out Rect worldBounds)
    {
        worldBounds = default;
        bool hasBounds = false;
        int placedCount = 0;
        foreach (LevelChunkConfiguration configuration in levelManager.ChunkConfigurations)
        {
            if (configuration == null || configuration.chunk == null
                || !configuration.chunk.gameObject.activeInHierarchy
                || !configuration.chunk.TryGetWorldBounds(out Rect bounds)) continue;

            worldBounds = hasBounds ? CombineBounds(worldBounds, bounds) : bounds;
            hasBounds = true;

            if (configuration.IsPlaced)
            {
                placedCount++;
            }
        }

        return placedCount;
    }

    private static Rect CombineBounds(Rect first, Rect second)
    {
        return Rect.MinMaxRect(
            Mathf.Min(first.xMin, second.xMin),
            Mathf.Min(first.yMin, second.yMin),
            Mathf.Max(first.xMax, second.xMax),
            Mathf.Max(first.yMax, second.yMax));
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private void TrackFollowChunk()
    {
        ChunkController current = playerChunkTracker == null ? null : playerChunkTracker.CurrentChunk;
        if (current == null || current == followChunk) return;

        followChunk = current;
        RefreshFollowBounds();
    }

    private void RefreshFollowBounds()
    {
        if (followChunk == null || !followChunk.isActiveAndEnabled
            || !followChunk.TryGetWorldBounds(out Rect bounds)) return;

        followChunkBounds = bounds;
        hasChunkToLeft = false;
        hasChunkToRight = false;
        if (levelManager == null) return;

        foreach (LevelChunkConfiguration configuration in levelManager.ChunkConfigurations)
        {
            ChunkController chunk = configuration?.chunk;
            if (chunk == null || chunk == followChunk || !configuration.IsPlaced || !chunk.isActiveAndEnabled
                || !chunk.TryGetWorldBounds(out Rect otherBounds)) continue;

            hasChunkToLeft |= otherBounds.xMin < bounds.xMin - ChunkEdgeTolerance;
            hasChunkToRight |= otherBounds.xMax > bounds.xMax + ChunkEdgeTolerance;
            if (hasChunkToLeft && hasChunkToRight) break;
        }
    }

    private void GetFollowView(out Vector2 position, out float size)
    {
        size = followSize;
        if (followChunkBounds.width <= 0f)
        {
            position = player == null ? transform.position : player.position;
            return;
        }

        position = followChunkBounds.center;
        if (!controlledCamera.orthographic) return;

        float halfPadding = topPadding * 0.5f;
        position.y += halfPadding;
        size += halfPadding;

        if (hasChunkToLeft != hasChunkToRight)
        {
            float halfWidth = size * controlledCamera.aspect;
            position.x = hasChunkToLeft ? followChunkBounds.xMax - halfWidth : followChunkBounds.xMin + halfWidth;
        }
    }
}
