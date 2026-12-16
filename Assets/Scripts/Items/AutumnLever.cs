using UnityEngine;

public sealed class AutumnLever : MonoBehaviour
{
    private const float HalfCellSize = 0.5f;

    [SerializeField] private AutumnDoor door;
    [SerializeField] private SpriteRenderer leverRenderer;
    [SerializeField] private Sprite releasedSprite;
    [SerializeField] private Sprite pulledSprite;
    [SerializeField] private bool isPulled;

    private ChunkController chunk;
    private bool hasDoor;

    private void Awake()
    {
        chunk = GetComponentInParent<ChunkController>();
        hasDoor = door != null && door.TryBind(this);
        if (door != null && !hasDoor)
            Debug.LogError("An autumn door can only be assigned to one lever.", this);
    }

    private void Start()
    {
        if (isPulled && (!hasDoor || !door.TrySetOpen(true, FindObjectOfType<LevelManager>())))
            isPulled = false;
        UpdateVisual();
    }

    internal bool CanToggle(LevelManager levelManager)
    {
        return hasDoor && door != null && isActiveAndEnabled && door.IsPlaced(levelManager) &&
            (chunk == null || (levelManager != null && levelManager.IsChunkPlaced(chunk)));
    }

    internal bool IntersectsInteractionCircle(Vector2 center, float radiusSquared)
    {
        Vector2 localCenter = transform.InverseTransformPoint(center);
        Vector2 closestLocal = new Vector2(
            Mathf.Clamp(localCenter.x, -HalfCellSize, HalfCellSize),
            Mathf.Clamp(localCenter.y, -HalfCellSize, HalfCellSize));
        Vector2 closest = transform.TransformPoint(closestLocal);
        return (closest - center).sqrMagnitude <= radiusSquared;
    }

    internal void Toggle(LevelManager levelManager)
    {
        bool nextState = !isPulled;
        if (!door.TrySetOpen(nextState, levelManager)) return;

        isPulled = nextState;
        UpdateVisual();
        GameFlowController flow = GameFlowController.Instance;
        flow?.AudioPlayer.PlaySound(flow.Configuration.LeverSound);
    }

    private void UpdateVisual()
    {
        leverRenderer.sprite = isPulled ? pulledSprite : releasedSprite;
    }
}
