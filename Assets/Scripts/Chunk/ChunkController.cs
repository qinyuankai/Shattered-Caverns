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
    internal Tilemap SolidTilemap => solidTilemap;

    private Color originalBackgroundColor;
    private MaterialPropertyBlock wallProperties;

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
            var configuration = GameFlowController.Instance?.Configuration;
            var level = configuration?.FindScene(gameObject.scene.path);
            Sprite wall = level?.chunkBackground;
            if (wall != null)
            {
                backgroundRenderer.sprite = wall;
                backgroundRenderer.color = Color.white;
                backgroundRenderer.sortingOrder--;
                if (configuration.ChunkWallMaterial != null)
                {
                    backgroundRenderer.sharedMaterial = configuration.ChunkWallMaterial;
                    wallProperties = new MaterialPropertyBlock();
                    wallProperties.SetTexture("_MainTex", wall.texture);
                    wallProperties.SetColor("_WallTone", level.wallTone);
                    wallProperties.SetFloat("_WallDetail", level.wallDetail);
                    wallProperties.SetFloat("_EdgeWidth", level.wallEdgeWidth);
                }
            }

            originalBackgroundColor = backgroundRenderer.color;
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

    internal void RefreshWallEdges(LevelManager manager)
    {
        if (wallProperties == null) return;

        AlignBackground();
        Vector2 center = WorldCenter;
        Vector2 size = backgroundRenderer.sprite.bounds.size;
        Vector2 right = backgroundRenderer.transform.TransformVector(Vector2.right * (backgroundRenderer.flipX ? -size.x : size.x));
        Vector2 up = backgroundRenderer.transform.TransformVector(Vector2.up * (backgroundRenderer.flipY ? -size.y : size.y));
        var outerEdges = new Vector4(
            manager.HasVisibleChunkAt(center - right) ? 0f : 1f,
            manager.HasVisibleChunkAt(center + right) ? 0f : 1f,
            manager.HasVisibleChunkAt(center - up) ? 0f : 1f,
            manager.HasVisibleChunkAt(center + up) ? 0f : 1f);
        wallProperties.SetVector("_OuterEdges", outerEdges);
        backgroundRenderer.SetPropertyBlock(wallProperties);
    }

    private void LateUpdate()
    {
        AlignBackground();
    }

    private void AlignBackground()
    {
        if (backgroundRenderer == null)
        {
            return;
        }

        Transform background = backgroundRenderer.transform;
        background.localRotation = GetBackgroundLocalRotation(background.parent);
    }

    internal bool TryGetPreviewBackground(out Sprite sprite, out Matrix4x4 localToWorld)
    {
        sprite = null;
        localToWorld = default;
        if (backgroundRenderer == null || !backgroundRenderer.enabled || backgroundRenderer.forceRenderingOff
            || !backgroundRenderer.gameObject.activeSelf)
        {
            return false;
        }

        sprite = GameFlowController.Instance?.Configuration.FindScene(gameObject.scene.path)?.chunkBackground;
        if (sprite == null)
        {
            return false;
        }

        Transform background = backgroundRenderer.transform;
        Transform parent = background.parent;
        Vector3 scale = background.localScale;
        scale.x *= backgroundRenderer.flipX ? -1f : 1f;
        scale.y *= backgroundRenderer.flipY ? -1f : 1f;
        localToWorld = parent.localToWorldMatrix
            * Matrix4x4.TRS(background.localPosition, GetBackgroundLocalRotation(parent), scale);
        return true;
    }

    private static Quaternion GetBackgroundLocalRotation(Transform parent)
    {
        Vector2 localUp = parent.InverseTransformVector(Vector3.up);
        float localAngle = Vector2.SignedAngle(Vector2.up, localUp);
        return Quaternion.AngleAxis(localAngle, Vector3.forward);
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

    public void SetBackgroundTint(Color tint, float strength)
    {
        if (backgroundRenderer != null)
        {
            backgroundRenderer.color = Color.Lerp(originalBackgroundColor, originalBackgroundColor * tint, strength);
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
