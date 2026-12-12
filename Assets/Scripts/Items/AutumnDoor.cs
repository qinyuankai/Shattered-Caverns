using UnityEngine;

public sealed class AutumnDoor : MonoBehaviour
{
    [SerializeField] private Vector2Int sizeInCells = Vector2Int.one;
    [SerializeField] private Vector2Int openOffsetInCells;
    [SerializeField, Min(0.01f)] private float moveSeconds = 0.2f;
    [SerializeField] private BoxCollider2D doorCollider;
    [SerializeField] private Transform visualRoot;

    private AutumnLever lever;
    private Vector3 closedLocalPosition;
    private bool hasClosedPosition;
    private Vector3 moveStart;
    private Vector3 moveTarget;
    private float moveElapsed;
    private bool isMoving;

    private Vector2 FootprintSize => new Vector2(Mathf.Max(1, sizeInCells.x), Mathf.Max(1, sizeInCells.y));

    private void Awake()
    {
        RememberClosedPosition();
        Vector2 size = FootprintSize;
        Vector2 center = (size - Vector2.one) * 0.5f;
        doorCollider.size = size;
        doorCollider.offset = center;
        visualRoot.localPosition = center;
        visualRoot.localScale = new Vector3(size.x, size.y, 1f);
    }

    internal bool TryBind(AutumnLever source)
    {
        if (lever != null && lever != source) return false;

        lever = source;
        return true;
    }

    internal bool TrySetOpen(bool isOpen)
    {
        if (isOpen && openOffsetInCells == Vector2Int.zero) return false;

        RememberClosedPosition();
        Vector3 targetPosition = closedLocalPosition;
        if (isOpen)
            targetPosition += transform.localRotation * Vector3.Scale((Vector2)openOffsetInCells, transform.localScale);
        if (transform.localPosition == targetPosition)
        {
            isMoving = false;
            return true;
        }

        moveStart = transform.localPosition;
        moveTarget = targetPosition;
        moveElapsed = 0f;
        isMoving = true;
        return true;
    }

    private void FixedUpdate()
    {
        if (!isMoving) return;

        float duration = Mathf.Max(moveSeconds, Time.fixedDeltaTime);
        float nextElapsed = Mathf.Min(moveElapsed + Time.fixedDeltaTime, duration);
        bool arriving = nextElapsed >= duration;
        Vector3 position = Vector3.Lerp(moveStart, moveTarget, nextElapsed / duration);

        transform.localPosition = position;
        Physics2D.SyncTransforms();
        moveElapsed = nextElapsed;
        isMoving = !arriving;
    }

    private void RememberClosedPosition()
    {
        if (hasClosedPosition) return;

        closedLocalPosition = transform.localPosition;
        hasClosedPosition = true;
    }

    private Vector3 ToWorld(Vector3 position)
    {
        return transform.parent == null ? position : transform.parent.TransformPoint(position);
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 size = FootprintSize;
        Vector2 center = (size - Vector2.one) * 0.5f;
        if (hasClosedPosition) center += (Vector2)transform.InverseTransformPoint(ToWorld(closedLocalPosition));

        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(center, new Vector3(size.x, size.y, 0f));
        if (openOffsetInCells != Vector2Int.zero)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(center + (Vector2)openOffsetInCells, new Vector3(size.x, size.y, 0f));
        }
        Gizmos.color = previousColor;
        Gizmos.matrix = previousMatrix;
    }
}

