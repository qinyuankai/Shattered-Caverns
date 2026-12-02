using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(20)]
public class CameraController : MonoBehaviour
{
    [SerializeField] private PlayerChunkTracker playerChunkTracker;
    [SerializeField] private Transform player;
    [SerializeField, Min(0f)] private float smoothTime = 0.2f;
    [SerializeField] private float cameraZ = -10f;
    [SerializeField, Min(0.01f)] private float interactionSize = 12f;
    [SerializeField, Min(0.01f)] private float minFollowSize = 7f;
    [SerializeField, Min(0.01f)] private float maxFollowSize = 16f;
    [SerializeField, Min(0.01f)] private float zoomStep = 1f;
    [SerializeField, Min(0f)] private float zoomRepeatDelay = 0.25f;
    [SerializeField, Min(0.01f)] private float zoomRepeatInterval = 0.1f;
    [SerializeField, Min(0f)] private float overviewPadding = 1f;
    [FormerlySerializedAs("openingOverviewTransitionSeconds")]
    [SerializeField, Min(0f)] private float overviewTransitionSeconds = 1f;

    private Camera controlledCamera;
    private SpriteRenderer backdrop;
    private LevelManager levelManager;
    private Vector3 movementVelocity;
    private float followSize;
    private bool isViewingOverview;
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
    private int heldZoomDirection;
    private float nextZoomTime;

    private void Start()
    {
        if (!controlledCamera.orthographic) return;

        levelManager = FindObjectOfType<LevelManager>();
        var level = GameFlowController.Instance?.Configuration.FindScene(gameObject.scene.path);
        Sprite sprite = level?.cameraBackground;
        if (sprite != null)
        {
            backdrop = new GameObject("CameraBackground").AddComponent<SpriteRenderer>();
            backdrop.transform.SetParent(transform, false);
            backdrop.transform.localPosition = Vector3.forward * (controlledCamera.nearClipPlane + 1f);
            backdrop.sprite = sprite;
            if (level.cameraBackgroundMaterial != null)
            {
                backdrop.sharedMaterial = level.cameraBackgroundMaterial;
            }
            backdrop.sortingLayerName = "Background";
            backdrop.sortingOrder = short.MinValue;
        }

        if (TryGetOverviewBounds(out Rect bounds))
        {
            ApplyView(GetTargetPosition(), followSize);
            EnterOverview(bounds);
        }

        FitBackdrop();
    }

    private void OnDisable()
    {
        if (!isViewingOverview && !isTransitioningOverview) return;
        isViewingOverview = false;
        isTransitioningOverview = false;
        GameFlowController.Instance?.SetOverviewActive(false);
    }

    private void FitBackdrop()
    {
        if (backdrop == null) return;
        Vector2 size = backdrop.sprite.bounds.size;
        float height = controlledCamera.orthographicSize * 2f;
        float scale = Mathf.Max(height / size.y, height * controlledCamera.aspect / size.x);
        backdrop.transform.localScale = new Vector3(scale, scale, 1f);
    }


    private void OnValidate()
    {
        maxFollowSize = Mathf.Max(minFollowSize, maxFollowSize);
    }

    private void Awake()
    {
        controlledCamera = GetComponent<Camera>();
        if (controlledCamera.orthographic)
        {
            followSize = Mathf.Clamp(controlledCamera.orthographicSize, minFollowSize, maxFollowSize);
            controlledCamera.orthographicSize = followSize;
        }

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
            || (flow != null && flow.BlocksGameplayInput))
        {
            heldZoomDirection = 0;
            return;
        }

        if (Input.GetKeyDown(KeyCode.M))
        {
            if (isViewingOverview)
            {
                isViewingOverview = false;
                BeginOverviewTransition();
            }
            else if (holdTimeRemaining <= 0f && TryGetOverviewBounds(out Rect bounds))
            {
                EnterOverview(bounds);
            }

            heldZoomDirection = 0;
            return;
        }

        if (isViewingOverview || isTransitioningOverview || holdTimeRemaining > 0f)
        {
            heldZoomDirection = 0;
            return;
        }

        bool zoomIn = Input.GetKey(KeyCode.Plus) || Input.GetKey(KeyCode.KeypadPlus)
            || (Input.GetKey(KeyCode.Equals)
                && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)));
        bool zoomOut = Input.GetKey(KeyCode.Minus) || Input.GetKey(KeyCode.KeypadMinus);
        if (zoomIn == zoomOut)
        {
            heldZoomDirection = 0;
            return;
        }

        int direction = zoomIn ? -1 : 1;
        bool directionChanged = direction != heldZoomDirection;
        float now = Time.time;
        if (!directionChanged && now < nextZoomTime)
        {
            return;
        }

        heldZoomDirection = direction;
        nextZoomTime = now + (directionChanged ? zoomRepeatDelay : zoomRepeatInterval);
        float sizeChange = direction * zoomStep;
        followSize = Mathf.Clamp(followSize + sizeChange, minFollowSize, maxFollowSize);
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

    private void EnterOverview(Rect bounds)
    {
        overviewBounds = bounds;
        overviewAspect = 0f;
        isViewingOverview = true;
        GameFlowController.Instance?.SetOverviewActive(true);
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
                float halfWidth = overviewBounds.width * 0.5f + overviewPadding;
                float halfHeight = overviewBounds.height * 0.5f + overviewPadding;
                overviewSize = Mathf.Max(halfHeight, halfWidth / aspect);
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
            if (Time.frameCount != viewStartedFrame) overviewTransitionElapsed += Time.deltaTime;
            if (overviewTransitionElapsed < overviewTransitionSeconds)
            {
                float blend = Mathf.SmoothStep(0f, 1f, overviewTransitionElapsed / overviewTransitionSeconds);
                ApplyView(Vector2.Lerp(overviewTransitionStartPosition, position, blend),
                    Mathf.Lerp(overviewTransitionStartSize, size, blend));
                return;
            }

            isTransitioningOverview = false;
            if (!isViewingOverview) GameFlowController.Instance?.SetOverviewActive(false);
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

    private bool TryGetOverviewBounds(out Rect worldBounds)
    {
        worldBounds = default;
        if (levelManager == null || controlledCamera.aspect <= 0f) return false;
        bool hasBounds = false;
        foreach (LevelChunkConfiguration configuration in levelManager.ChunkConfigurations)
        {
            if (configuration == null || !configuration.IsPlaced || configuration.chunk == null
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
        }

        return hasBounds;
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
