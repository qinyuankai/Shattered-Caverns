using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(20)]
public class CameraController : MonoBehaviour
{
    [SerializeField] private PlayerChunkTracker playerChunkTracker;
    [SerializeField] private Transform player;
    [SerializeField] private Material defaultBackgroundMaterial;
    [SerializeField, Min(0f)] private float smoothTime = 0.2f;
    [SerializeField] private float cameraZ = -10f;
    [SerializeField, Min(0.01f)] private float interactionSize = 12f;
    [FormerlySerializedAs("wideOverviewSidePadding")]
    [SerializeField, Min(0f)] private float overviewSidePadding = 1f;
    [FormerlySerializedAs("openingOverviewTransitionSeconds")]
    [SerializeField, Min(0f)] private float overviewTransitionSeconds = 1f;

    private Camera controlledCamera;
    private SpriteRenderer backdrop;
    private LevelManager levelManager;
    private Vector3 movementVelocity;
    private float followSize;
    private bool isViewingOverview;
    private int placedChunkCount;
    private Rect overviewBounds;
    private float overviewAspect;
    private float overviewSize;
    private bool isTransitioningOverview;
    private Vector2 overviewTransitionStartPosition;
    private float overviewTransitionStartSize;
    private float overviewTransitionElapsed;
    private bool isFocusedForInteraction;
    private Vector3 positionBeforeInteraction;
    private float sizeBeforeInteraction;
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
            Material material = level.cameraBackgroundMaterial != null
                ? level.cameraBackgroundMaterial : defaultBackgroundMaterial;
            if (material != null)
            {
                backdrop.sharedMaterial = material;
            }
            backdrop.sortingLayerName = "Background";
            backdrop.sortingOrder = short.MinValue;
        }

        if (placedChunkCount > 0)
        {
            ApplyView(GetTargetPosition(), followSize);
            EnterOverview();
        }

        FitBackdrop();
    }

    private void OnEnable()
    {
        if (levelManager != null)
        {
            levelManager.ChunkLayoutChanged += RefreshOverviewBounds;
            RefreshOverviewBounds();
        }
    }

    private void OnDisable()
    {
        if (levelManager != null)
        {
            levelManager.ChunkLayoutChanged -= RefreshOverviewBounds;
        }

        isViewingOverview = false;
        isTransitioningOverview = false;
    }

    private void FitBackdrop()
    {
        if (backdrop == null) return;
        Vector2 size = backdrop.sprite.bounds.size;
        float height = controlledCamera.orthographicSize * 2f;
        float scale = Mathf.Max(height / size.y, height * controlledCamera.aspect / size.x);
        backdrop.transform.localScale = new Vector3(scale, scale, 1f);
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
        UpdateCameraView();
        FitBackdrop();
    }

    private void UpdateCameraView()
    {
        if (isFocusedForInteraction)
        {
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

        if (controlledCamera.orthographic) controlledCamera.orthographicSize = followSize;
        if (playerChunkTracker == null)
        {
            return;
        }

        Vector2 targetPosition = GetTargetPosition();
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

        if (isViewingOverview && boundsChanged)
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
        if (isViewingOverview)
        {
            float aspect = controlledCamera.aspect;
            if (aspect > 0f && (aspect != overviewAspect || overviewSize <= 0f))
            {
                float height = overviewBounds.height;
                float width = overviewBounds.width;
                if (width >= height * aspect)
                {
                    width += 2f * overviewSidePadding;
                }

                overviewSize = 0.5f * Mathf.Max(height, width / aspect);
                overviewAspect = aspect;
            }

            position = overviewBounds.center;
            size = overviewSize;
        }
        else
        {
            position = GetTargetPosition();
            size = followSize;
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

    internal void FocusForInteraction(Vector2 targetPosition)
    {
        if (isViewingOverview)
        {
            return;
        }

        if (!isFocusedForInteraction)
        {
            positionBeforeInteraction = transform.position;
            sizeBeforeInteraction = controlledCamera.orthographicSize;
            movementVelocity = Vector3.zero;
            isFocusedForInteraction = true;
        }

        controlledCamera.orthographicSize = interactionSize;
        transform.position = new Vector3(targetPosition.x, targetPosition.y, positionBeforeInteraction.z);
    }

    internal void RestoreFollowView()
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

        transform.position = positionBeforeInteraction;
        controlledCamera.orthographicSize = sizeBeforeInteraction;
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

            worldBounds = hasBounds
                ? Rect.MinMaxRect(
                    Mathf.Min(worldBounds.xMin, bounds.xMin),
                    Mathf.Min(worldBounds.yMin, bounds.yMin),
                    Mathf.Max(worldBounds.xMax, bounds.xMax),
                    Mathf.Max(worldBounds.yMax, bounds.yMax))
                : bounds;
            hasBounds = true;

            if (configuration.IsPlaced)
            {
                placedCount++;
            }
        }

        return placedCount;
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private Vector2 GetTargetPosition()
    {
        if (playerChunkTracker != null && playerChunkTracker.CurrentChunk != null)
        {
            return playerChunkTracker.CurrentChunkCenter;
        }

        return player == null ? transform.position : player.position;
    }
}
