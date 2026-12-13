using UnityEngine;

public sealed class AutumnLever : MonoBehaviour
{
    [SerializeField] private AutumnDoor door;
    [SerializeField] private Transform handle;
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
        if (isPulled && (!hasDoor || !door.TrySetOpen(true))) isPulled = false;
        UpdateHandle();
    }

    internal bool CanToggle(LevelManager levelManager)
    {
        return hasDoor && door != null && isActiveAndEnabled &&
            (chunk == null || (levelManager != null && levelManager.IsChunkPlaced(chunk)));
    }

    internal void Toggle()
    {
        bool nextState = !isPulled;
        if (!door.TrySetOpen(nextState)) return;

        isPulled = nextState;
        UpdateHandle();
    }

    private void UpdateHandle()
    {
        handle.localRotation = Quaternion.Euler(0f, 0f, isPulled ? -45f : 45f);
    }
}
