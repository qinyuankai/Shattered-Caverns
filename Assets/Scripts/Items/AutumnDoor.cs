using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public sealed class AutumnDoor : MonoBehaviour
{
    private enum MoveDirection
    {
        None,
        Left,
        Right,
        Up,
        Down
    }

    [SerializeField] private Vector2Int sizeInCells = Vector2Int.one;
    [SerializeField] private MoveDirection openDirection;
    [SerializeField, Min(0.01f)] private float moveSpeed = 5f;
    [SerializeField] private BoxCollider2D doorCollider;
    [SerializeField] private SpriteRenderer doorRenderer;

    private AutumnLever lever;
    private Vector3 moveTarget;
    private bool isMoving;

    internal Vector2Int FootprintSize => new Vector2Int(Mathf.Max(1, sizeInCells.x), Mathf.Max(1, sizeInCells.y));

    private Vector3 WorldMoveTarget
    {
        get
        {
            Transform parent = transform.parent;
            return parent == null ? moveTarget : parent.TransformPoint(moveTarget);
        }
    }

    private void Awake()
    {
        Vector2 size = FootprintSize;
        Vector2 center = (size - Vector2.one) * 0.5f;
        doorCollider.size = size;
        doorCollider.offset = center;
        doorRenderer.transform.localPosition = center;
        doorRenderer.size = size;
    }

    internal bool TryBind(AutumnLever source)
    {
        if (lever != null && lever != source) return false;

        lever = source;
        return true;
    }

    internal bool TrySetOpen(bool isOpen)
    {
        if (isMoving) return false;

        Vector2 direction = GetOpenDirection();
        if (direction == Vector2.zero) return false;
        if (!isOpen) direction = -direction;

        Vector3 step = transform.TransformVector(direction);
        if (step == Vector3.zero) return false;

        HashSet<Vector2Int> blockedCells = CollectBlockedCells();
        Vector2Int footprint = FootprintSize;
        int distance = direction.x != 0f ? footprint.x : footprint.y;
        Vector3 start = transform.position;
        Vector3 candidate = start + step * distance;
        while (OverlapsBlockedCells(candidate, blockedCells))
        {
            distance++;
            candidate = start + step * distance;
        }

        Transform parent = transform.parent;
        moveTarget = parent == null ? candidate : parent.InverseTransformPoint(candidate);
        isMoving = true;
        return true;
    }

    private void FixedUpdate()
    {
        if (!isMoving) return;

        Vector3 target = WorldMoveTarget;
        float step = Mathf.Max(0.01f, moveSpeed) * Time.fixedDeltaTime;
        Vector3 nextPosition = Vector3.MoveTowards(transform.position, target, step);
        if (nextPosition == target)
        {
            transform.localPosition = moveTarget;
            isMoving = false;
        }
        else
        {
            transform.position = nextPosition;
        }
        Physics2D.SyncTransforms();
    }

    private HashSet<Vector2Int> CollectBlockedCells()
    {
        var blockedCells = new HashSet<Vector2Int>();
        var scene = gameObject.scene;
        foreach (ChunkController chunk in FindObjectsByType<ChunkController>(FindObjectsSortMode.None))
        {
            Tilemap tilemap = chunk.SolidTilemap;
            if (chunk.gameObject.scene != scene || tilemap == null || !tilemap.gameObject.activeInHierarchy)
            {
                continue;
            }

            foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
            {
                if (tilemap.HasTile(cell) && tilemap.GetColliderType(cell) != Tile.ColliderType.None)
                {
                    blockedCells.Add(WorldCell(tilemap.GetCellCenterWorld(cell)));
                }
            }
        }

        foreach (AutumnDoor door in FindObjectsByType<AutumnDoor>(FindObjectsSortMode.None))
        {
            if (door != this && door.gameObject.scene == scene)
            {
                blockedCells.UnionWith(door.GetFootprintCells(door.transform.position));
                if (door.isMoving)
                    blockedCells.UnionWith(door.GetFootprintCells(door.WorldMoveTarget));
            }
        }

        foreach (AutumnLever lever in FindObjectsByType<AutumnLever>(FindObjectsSortMode.None))
        {
            if (lever.gameObject.scene == scene)
            {
                blockedCells.Add(WorldCell(lever.transform.position));
            }
        }

        foreach (AutumnPortal portal in AutumnPortal.ActivePortals)
        {
            if (portal.gameObject.scene == scene)
            {
                blockedCells.Add(WorldCell(portal.transform.position));
            }
        }

        return blockedCells;
    }

    private bool OverlapsBlockedCells(Vector3 origin, HashSet<Vector2Int> blockedCells)
    {
        foreach (Vector2Int cell in GetFootprintCells(origin))
        {
            if (blockedCells.Contains(cell)) return true;
        }

        return false;
    }

    private IEnumerable<Vector2Int> GetFootprintCells(Vector3 origin)
    {
        Vector2Int footprint = FootprintSize;
        Vector3 right = transform.TransformVector(Vector3.right);
        Vector3 up = transform.TransformVector(Vector3.up);
        for (int y = 0; y < footprint.y; y++)
        {
            for (int x = 0; x < footprint.x; x++)
            {
                yield return WorldCell(origin + right * x + up * y);
            }
        }
    }

    private static Vector2Int WorldCell(Vector3 center)
    {
        return new Vector2Int(Mathf.FloorToInt(center.x), Mathf.FloorToInt(center.y));
    }

    private Vector2 GetOpenDirection()
    {
        return openDirection switch
        {
            MoveDirection.Left => Vector2.left,
            MoveDirection.Right => Vector2.right,
            MoveDirection.Up => Vector2.up,
            MoveDirection.Down => Vector2.down,
            _ => Vector2.zero
        };
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 size = FootprintSize;
        Vector2 center = (size - Vector2.one) * 0.5f;

        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(center, new Vector3(size.x, size.y, 0f));
        if (openDirection != MoveDirection.None)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(center + Vector2.Scale(GetOpenDirection(), size), new Vector3(size.x, size.y, 0f));
        }
        Gizmos.color = previousColor;
        Gizmos.matrix = previousMatrix;
    }
}

