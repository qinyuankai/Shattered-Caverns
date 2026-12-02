using UnityEngine;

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

    private Camera controlledCamera;
    private SpriteRenderer backdrop;

    private void Start()
    {
        Sprite sprite = GameFlowController.Instance?.Configuration.FindScene(gameObject.scene.path)?.cameraBackground;
        if (sprite == null || !controlledCamera.orthographic) return;
        backdrop = new GameObject("CameraBackground").AddComponent<SpriteRenderer>();
        backdrop.transform.SetParent(transform, false);
        backdrop.transform.localPosition = Vector3.forward * (controlledCamera.nearClipPlane + 1f);
        backdrop.sprite = sprite;
        backdrop.sortingOrder = short.MinValue;
        FitBackdrop();
    }

    private void FitBackdrop()
    {
        if (backdrop == null) return;
        Vector2 size = backdrop.sprite.bounds.size;
        float height = controlledCamera.orthographicSize * 2f;
        float scale = Mathf.Max(height / size.y, height * controlledCamera.aspect / size.x);
        backdrop.transform.localScale = new Vector3(scale, scale, 1f);
    }
    private Vector3 movementVelocity;
    private bool isFocusedForInteraction;
    private Vector3 positionBeforeInteraction;
    private float sizeBeforeInteraction;
    private Vector2 heldPosition;
    private float heldSize;
    private float holdTimeRemaining;
    private float followSizeBeforeHold;
    private int holdShownFrame;
    private int heldZoomDirection;
    private float nextZoomTime;

    private void OnValidate()
    {
        maxFollowSize = Mathf.Max(minFollowSize, maxFollowSize);
    }

    private void Awake()
    {
        controlledCamera = GetComponent<Camera>();
        if (controlledCamera.orthographic)
        {
            controlledCamera.orthographicSize = Mathf.Clamp(controlledCamera.orthographicSize, minFollowSize, maxFollowSize);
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
        if (!controlledCamera.orthographic || isFocusedForInteraction || holdTimeRemaining > 0f || Time.timeScale == 0f
            || (flow != null && flow.BlocksGameplayInput))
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
        controlledCamera.orthographicSize = Mathf.Clamp(controlledCamera.orthographicSize + sizeChange, minFollowSize, maxFollowSize);
    }

    private void LateUpdate()
    {
        FitBackdrop();
        if (isFocusedForInteraction)
        {
            return;
        }

        if (holdTimeRemaining > 0f)
        {
            if (Time.frameCount != holdShownFrame)
            {
                holdTimeRemaining -= Time.deltaTime;
            }

            if (holdTimeRemaining > 0f)
            {
                ApplyHeldView();
                return;
            }

            controlledCamera.orthographicSize = followSizeBeforeHold;
        }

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

    public void HoldView(Vector2 position, float orthographicSize, float duration)
    {
        if (controlledCamera == null || !controlledCamera.orthographic
            || !IsFinite(position.x) || !IsFinite(position.y)
            || !IsFinite(orthographicSize) || orthographicSize <= 0f
            || !IsFinite(duration) || duration <= 0f)
        {
            return;
        }

        if (holdTimeRemaining <= 0f)
        {
            followSizeBeforeHold = isFocusedForInteraction ? sizeBeforeInteraction : controlledCamera.orthographicSize;
        }

        heldPosition = position;
        heldSize = orthographicSize;
        holdTimeRemaining = duration;
        movementVelocity = Vector3.zero;

        if (!isFocusedForInteraction)
        {
            holdShownFrame = Time.frameCount;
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
            holdShownFrame = Time.frameCount;
            ApplyHeldView();
            return;
        }

        transform.position = positionBeforeInteraction;
        controlledCamera.orthographicSize = sizeBeforeInteraction;
    }

    private void ApplyHeldView()
    {
        transform.position = new Vector3(heldPosition.x, heldPosition.y, cameraZ);
        controlledCamera.orthographicSize = heldSize;
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private Vector2 GetTargetPosition()
    {
        if (playerChunkTracker.CurrentChunk != null)
        {
            return playerChunkTracker.CurrentChunkCenter;
        }

        return player == null ? transform.position : player.position;
    }
}
