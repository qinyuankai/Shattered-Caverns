using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Serialization;

[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(20)]
public class CameraController : MonoBehaviour
{
    private const float ChunkEdgeTolerance = 0.05f;
    private static readonly int WorldBackdropTextureId = Shader.PropertyToID("_WorldBackdropTex");
    private static readonly int WorldBackdropOriginId = Shader.PropertyToID("_WorldBackdropOrigin");
    private static readonly int WorldTileSizeId = Shader.PropertyToID("_WorldTileSize");
    private static readonly int LightingInfluenceId = Shader.PropertyToID("_LightingInfluence");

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
    private PlayerMovement playerMovement;
    private SpriteRenderer backdrop;
    private Material worldBackdropMaterial;
    private Volume colorGradingVolume;
    private VolumeProfile colorGradingProfile;
    private ColorAdjustments colorGrading;
    private Canvas gradedCanvas;
    private LevelManager levelManager;
    private Vector3 movementVelocity;
    private float followSize;
    private ChunkController followChunk;
    private Rect followChunkBounds;
    private bool hasChunkToLeft;
    private bool hasChunkToRight;
    private bool isViewingOverview;
    private bool isOpeningOverview;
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

        GameConfiguration configuration = GameFlowController.Instance?.Configuration;
        float lightingInfluence = 0f;
        Vector2 colorAdjustments = Vector2.zero;
        Sprite sprite = configuration?.FindWorldBackdrop(gameObject.scene.path, out lightingInfluence, out colorAdjustments);
        if (colorAdjustments != Vector2.zero)
        {
            ConfigureColorGrading(colorAdjustments);
        }

        if (sprite != null && defaultBackgroundMaterial != null)
        {
            backdrop = new GameObject("CameraBackground").AddComponent<SpriteRenderer>();
            backdrop.transform.SetParent(transform, false);
            backdrop.transform.localPosition = Vector3.forward * (controlledCamera.nearClipPlane + 1f);
            backdrop.sprite = sprite;
            backdrop.sortingLayerName = "Background";
            backdrop.sortingOrder = short.MinValue;

            Vector2 origin = placedChunkCount > 0 ? overviewBounds.min : Vector2.zero;
            worldBackdropMaterial = new Material(defaultBackgroundMaterial);
            worldBackdropMaterial.SetTexture(WorldBackdropTextureId, sprite.texture);
            worldBackdropMaterial.SetVector(WorldBackdropOriginId, new Vector4(origin.x, origin.y, 0f, 0f));
            worldBackdropMaterial.SetFloat(WorldTileSizeId, configuration.WorldBackdropTileSize);
            worldBackdropMaterial.SetFloat(LightingInfluenceId, lightingInfluence);
            backdrop.sharedMaterial = worldBackdropMaterial;
        }

        TrackFollowChunk();
        if (placedChunkCount > 0)
        {
            isViewingOverview = true;
            isOpeningOverview = true;
            isTransitioningOverview = false;
            UpdateOverviewView();
        }

        FitBackdrop();
    }

    private void ConfigureColorGrading(Vector2 adjustments)
    {
        colorGradingProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        colorGrading = colorGradingProfile.Add<ColorAdjustments>();
        colorGrading.contrast.Override(adjustments.x);
        colorGrading.saturation.Override(adjustments.y);
        colorGradingVolume = gameObject.AddComponent<Volume>();
        colorGradingVolume.isGlobal = true;
        colorGradingVolume.sharedProfile = colorGradingProfile;

        controlledCamera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        gradedCanvas = GameFlowController.Instance.GetComponentInChildren<Canvas>(true);
        BindGradedCanvas();
    }

    private void BindGradedCanvas()
    {
        if (gradedCanvas == null) return;

        gradedCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        gradedCanvas.worldCamera = controlledCamera;
    }

    private void OnEnable()
    {
        if (colorGradingVolume != null)
        {
            colorGradingVolume.enabled = true;
            BindGradedCanvas();
        }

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
        if (colorGradingVolume != null)
        {
            colorGradingVolume.enabled = false;
        }

        if (gradedCanvas != null && gradedCanvas.worldCamera == controlledCamera)
        {
            gradedCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            gradedCanvas.worldCamera = null;
        }

        if (levelManager != null)
        {
            levelManager.ChunkLayoutChanged -= RefreshOverviewBounds;
            levelManager.PlacedChunkLayoutChanged -= RefreshFollowBounds;
        }

        isViewingOverview = false;
        isOpeningOverview = false;
        isTransitioningOverview = false;
    }

    private void OnDestroy()
    {
        if (colorGradingVolume != null)
        {
            Destroy(colorGradingVolume);
            Destroy(colorGrading);
            Destroy(colorGradingProfile);
        }

        if (worldBackdropMaterial != null)
        {
            Destroy(worldBackdropMaterial);
        }
    }

    private void FitBackdrop()
    {
        if (backdrop == null) return;
        Vector2 size = backdrop.sprite.bounds.size;
        float viewHeight = controlledCamera.orthographicSize * 2f;
        Vector2 viewSize = new Vector2(viewHeight * controlledCamera.aspect, viewHeight);
        backdrop.transform.localScale = new Vector3(viewSize.x / size.x, viewSize.y / size.y, 1f);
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

        if (player != null)
        {
            player.TryGetComponent(out playerMovement);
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
            || (flow != null && flow.BlocksGameplayInput))
        {
            return;
        }

        bool finishOpening = isOpeningOverview && playerMovement != null && playerMovement.HasReceivedMovementInput;
        if (!finishOpening && !Input.GetKeyDown(KeyCode.M)) return;

        isOpeningOverview = false;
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

    internal bool TryGetOverviewPlayerAnchor(out Vector3 anchor)
    {
        anchor = default;
        if (!isViewingOverview || isFocusedForInteraction || holdTimeRemaining > 0f || placedChunkCount == 0
            || playerMovement == null || !playerMovement.isActiveAndEnabled)
        {
            return false;
        }

        anchor = playerMovement.BodyTop;
        return true;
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

        int previousPlacedChunkCount = placedChunkCount;
        placedChunkCount = GetOverviewBounds(out Rect bounds);
        if (placedChunkCount == 0) return;

        bool becameSingleChunk = placedChunkCount == 1 && previousPlacedChunkCount != 1;

        bool boundsChanged = bounds.min != overviewBounds.min || bounds.max != overviewBounds.max;
        if (boundsChanged)
        {
            overviewBounds = bounds;
            overviewAspect = 0f;
        }

        if (isFocusedForInteraction)
        {
            if (becameSingleChunk) isViewingOverview = true;
        }
        else if (isViewingOverview && boundsChanged)
        {
            BeginOverviewTransition();
        }
        else if (!isViewingOverview && becameSingleChunk)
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
        if (controlledCamera.orthographic && !isViewingOverview && !isFocusedForInteraction && holdTimeRemaining <= 0f)
        {
            BeginOverviewTransition();
        }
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
