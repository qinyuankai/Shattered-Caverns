using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class FallBoundary : MonoBehaviour
{
    private const float RespawnHeightAboveChunk = 0.5f;

    private enum FallOutcome
    {
        [InspectorName("掉空复位")]
        RespawnPlayer,
        [InspectorName("掉空重开")]
        RestartLevel
    }

    [SerializeField] private BoxCollider2D trigger;
    [SerializeField] private FallOutcome outcome = FallOutcome.RestartLevel;
    [SerializeField, Min(0f)] private float distanceBelowChunks = 4f;

    [SerializeField] private Vector2 playableHorizontalRange;

    private LevelManager levelManager;
    private PlayerMovement player;
    private bool wasOutsideHorizontalRange;

    private void OnEnable()
    {
        if (trigger == null)
        {
            Debug.LogError("Fall boundary trigger is not assigned.", this);
            return;
        }

        if (playableHorizontalRange.y > playableHorizontalRange.x)
        {
            player = FindObjectOfType<PlayerMovement>();
        }

        levelManager = FindObjectOfType<LevelManager>();
        if (levelManager == null) return;

        levelManager.PlacedChunkLayoutChanged += RefreshHeight;
        RefreshHeight();
    }

    private void OnDisable()
    {
        if (levelManager != null)
            levelManager.PlacedChunkLayoutChanged -= RefreshHeight;

        levelManager = null;
        player = null;
        wasOutsideHorizontalRange = false;
    }

    private void FixedUpdate()
    {
        if (player == null) return;
        float x = player.transform.position.x;
        bool outsideHorizontalRange = x < playableHorizontalRange.x || x >= playableHorizontalRange.y;
        if (outsideHorizontalRange == wasOutsideHorizontalRange) return;

        wasOutsideHorizontalRange = outsideHorizontalRange;
        if (outsideHorizontalRange)
        {
            HandleFall(player);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || other.isTrigger) return;

        Rigidbody2D body = other.attachedRigidbody;
        if (body == null || !body.TryGetComponent(out PlayerMovement fallingPlayer)) return;

        HandleFall(fallingPlayer);
    }

    private void HandleFall(PlayerMovement fallingPlayer)
    {
        GameFlowController flow = GameFlowController.Instance;
        if (flow == null || flow.State != GameFlowState.Playing) return;

        if (outcome == FallOutcome.RespawnPlayer && TryGetRespawnPosition(fallingPlayer, out Vector3 position))
        {
            flow.RespawnPlayerAt(position);
            return;
        }

        flow.RestartLevel();
    }

    private bool TryGetRespawnPosition(PlayerMovement fallingPlayer, out Vector3 position)
    {
        position = fallingPlayer.transform.position;
        if (levelManager == null
            || !levelManager.TryGetHighestPlacedChunkTop(position.x, position.y, out float top))
        {
            return false;
        }

        if (fallingPlayer.TryGetComponent(out PlayerChunkTracker tracker)
            && tracker.LastOccupiedChunk != null
            && tracker.LastOccupiedChunk.TryGetWorldBounds(out Rect lastChunkBounds)
            && !levelManager.TryGetHighestPlacedChunkTop(lastChunkBounds.center.x, lastChunkBounds.yMax, out top))
        {
            return false;
        }

        position.y = top + RespawnHeightAboveChunk;
        return true;
    }

    private void RefreshHeight()
    {
        float lowestBottom = float.PositiveInfinity;
        foreach (LevelChunkConfiguration configuration in levelManager.ChunkConfigurations)
        {
            if (configuration == null || !configuration.IsPlaced || configuration.chunk == null
                || !configuration.chunk.TryGetWorldBounds(out Rect bounds)) continue;

            lowestBottom = Mathf.Min(lowestBottom, bounds.yMin);
        }

        if (float.IsPositiveInfinity(lowestBottom)) return;

        Vector2 halfSize = trigger.size * 0.5f;
        Transform triggerTransform = trigger.transform;
        float triggerTop = triggerTransform.TransformPoint(trigger.offset).y
            + Mathf.Abs(triggerTransform.TransformVector(Vector2.right * halfSize.x).y)
            + Mathf.Abs(triggerTransform.TransformVector(Vector2.up * halfSize.y).y);

        Vector3 position = transform.position;
        position.y += lowestBottom - distanceBelowChunks - triggerTop;
        transform.position = position;
    }
}
