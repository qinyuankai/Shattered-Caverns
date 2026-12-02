using UnityEngine;
using UnityEngine.Tilemaps;

public class ChunkController : MonoBehaviour
{
    [SerializeField, HideInInspector] private int chunkId;
    [SerializeField] private BoxCollider2D boundary;
    [SerializeField] private SpriteRenderer backgroundRenderer;
    [SerializeField] private ChunkWeather weather;
    [SerializeField] private Tilemap solidTilemap;
    [SerializeField] private TilemapCollider2D solidTilemapCollider;

    public int ChunkId => chunkId;
    public ChunkWeather Weather => weather;
    internal SpriteRenderer BackgroundRenderer => backgroundRenderer;
    internal SpriteRenderer WallRenderer { get; private set; }
    internal Tilemap SolidTilemap => solidTilemap;

    private Color originalBackgroundColor;

    internal void AssignChunkId(int id)
    {
        chunkId = id;
    }

    private void Awake()
    {
        if (boundary == null)
        {
            Debug.LogError("Chunk boundary is not assigned.", this);
        }

        if (backgroundRenderer == null)
        {
            Debug.LogError("Chunk background renderer is not assigned.", this);
        }
        else
        {
            originalBackgroundColor = backgroundRenderer.color;
            Sprite wall = GameFlowController.Instance?.Configuration.FindScene(gameObject.scene.path)?.chunkBackground;
            if (wall != null)
            {
                WallRenderer = new GameObject("ChunkWall").AddComponent<SpriteRenderer>();
                WallRenderer.transform.SetParent(backgroundRenderer.transform, false);
                WallRenderer.sprite = wall;
                WallRenderer.sortingLayerID = backgroundRenderer.sortingLayerID;
                WallRenderer.sortingOrder = backgroundRenderer.sortingOrder - 1;
            }
        }
    }

    private void OnEnable()
    {
        if (solidTilemap != null)
        {
            solidTilemap.RefreshAllTiles();
        }

        if (solidTilemapCollider != null)
        {
            solidTilemapCollider.ProcessTilemapChanges();
        }
    }

    public Vector2 WorldCenter
    {
        get
        {
            return boundary.transform.TransformPoint(boundary.offset);
        }
    }

    public bool ContainsWorldPoint(Vector2 worldPoint)
    {
        Vector2 localPoint = boundary.transform.InverseTransformPoint(worldPoint);
        Vector2 halfSize = boundary.size * 0.5f;
        Vector2 localCenter = boundary.offset;

        return Mathf.Abs(localPoint.x - localCenter.x) <= halfSize.x
            && Mathf.Abs(localPoint.y - localCenter.y) <= halfSize.y;
    }

    internal bool TryGetWorldBounds(out Rect bounds)
    {
        bounds = default;
        if (boundary == null) return false;

        Vector2 center = WorldCenter;
        Vector2 halfSize = boundary.size * 0.5f;
        Vector2 horizontal = boundary.transform.TransformVector(Vector2.right * halfSize.x);
        Vector2 vertical = boundary.transform.TransformVector(Vector2.up * halfSize.y);
        Vector2 extents = new Vector2(Mathf.Abs(horizontal.x) + Mathf.Abs(vertical.x),
            Mathf.Abs(horizontal.y) + Mathf.Abs(vertical.y));
        bounds = Rect.MinMaxRect(center.x - extents.x, center.y - extents.y,
            center.x + extents.x, center.y + extents.y);
        return bounds.width > 0f && bounds.height > 0f;
    }

    public float GetWorldSizeAlongDirection(Vector2 worldDirection)
    {
        Vector2 localDirection = boundary.transform
            .InverseTransformVector(worldDirection)
            .normalized;
        Vector2 size = boundary.size;

        return Mathf.Abs(localDirection.x) * size.x
            + Mathf.Abs(localDirection.y) * size.y;
    }

    public void SetBackgroundColor(Color color)
    {
        if (backgroundRenderer != null)
        {
            backgroundRenderer.color = color;
        }
    }

    public void RestoreBackgroundColor()
    {
        if (backgroundRenderer != null)
        {
            backgroundRenderer.color = originalBackgroundColor;
        }
    }

    public float GetBoundaryDistance(Vector2 worldPoint, Vector2 worldDirection)
    {
        Vector2 localPoint = boundary.transform.InverseTransformPoint(worldPoint);
        Vector2 localDirection = boundary.transform.InverseTransformVector(worldDirection).normalized;
        Vector2 halfSize = boundary.size * 0.5f;
        Vector2 localCenter = boundary.offset;
        float distance = float.PositiveInfinity;

        if (localDirection.x > 0f)
        {
            distance = Mathf.Min(
                distance,
                (localCenter.x + halfSize.x - localPoint.x) / localDirection.x
            );
        }
        else if (localDirection.x < 0f)
        {
            distance = Mathf.Min(
                distance,
                (localCenter.x - halfSize.x - localPoint.x) / localDirection.x
            );
        }

        if (localDirection.y > 0f)
        {
            distance = Mathf.Min(
                distance,
                (localCenter.y + halfSize.y - localPoint.y) / localDirection.y
            );
        }
        else if (localDirection.y < 0f)
        {
            distance = Mathf.Min(
                distance,
                (localCenter.y - halfSize.y - localPoint.y) / localDirection.y
            );
        }

        return distance;
    }
}
