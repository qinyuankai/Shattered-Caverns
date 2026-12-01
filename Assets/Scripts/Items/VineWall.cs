using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
public sealed class VineWall : MonoBehaviour, IChunkPreviewSpriteSource
{
    private const float CellEdgeInset = 0.001f;

    [SerializeField] private MechanismDirection direction;
    [SerializeField] private BoxCollider2D frontTrigger;
    [SerializeField] private BoxCollider2D backTrigger;
    [SerializeField] private SpriteRenderer wallVisualTemplate;
    [SerializeField] private Sprite[] upwardGrowthFrames;
    [SerializeField] private Sprite[] downwardGrowthFrames;
    [SerializeField] private Tilemap growthWall;
    [SerializeField] private LayerMask solidLayers;
    [SerializeField, Min(1)] private int initialLength = 1;
    [SerializeField, Min(0f)] private float wallWidth = 1f;
    [SerializeField, Min(0.05f)] private float growthInterval = 0.5f;

    private readonly List<RaycastHit2D> skyHits = new List<RaycastHit2D>();
    private readonly List<Collider2D> growthOverlaps = new List<Collider2D>();
    private readonly List<(SpriteRenderer Renderer, Sprite[] Frames, int Distance)> growingTiles =
        new List<(SpriteRenderer Renderer, Sprite[] Frames, int Distance)>();
    private ChunkWeather weather;
    private TilemapCollider2D growthWallCollider;
    private (int Bottom, int Top) span;
    private float elapsed;
    private bool wallVisualsReady;
    private float growthVisualElapsed;
    private int growthVisualDistance;

    public bool CanClimb => isActiveAndEnabled && wallWidth > 0f && direction != null
        && Mathf.Abs(Vector2.Dot(direction.WorldDirection, Vector2.up)) > 0.999f;

    private void Awake()
    {
        weather = GetComponentInParent<ChunkWeather>();
        if (growthWall != null)
        {
            growthWall.TryGetComponent(out growthWallCollider);
        }

        span = (0, Mathf.Max(1, initialLength));
        frontTrigger.enabled = wallWidth > 0f;
        backTrigger.enabled = frontTrigger.enabled;
        if (frontTrigger.enabled)
        {
            UpdateTriggers();
            PrepareWallVisuals();
        }
    }

    private void FixedUpdate()
    {
        if (wallWidth <= 0f || growthWall == null || weather == null || !weather.HasRain)
        {
            elapsed = 0f;
            return;
        }

        elapsed += Time.fixedDeltaTime;
        if (elapsed < growthInterval)
        {
            return;
        }

        elapsed = 0f;
        int bottom = span.Bottom - CountGrowableCells(span.Bottom + 0.5f, -1);
        int top = span.Top + CountGrowableCells(span.Top - 0.5f, 1);

        if (bottom != span.Bottom || top != span.Top)
        {
            BeginGrowthVisuals(bottom, top);
            span = (bottom, top);
            UpdateTriggers();
        }
    }

    private void Update()
    {
        if (growingTiles.Count == 0)
        {
            return;
        }

        growthVisualElapsed += Time.deltaTime;
        ApplyGrowthFrames(Mathf.Clamp01(growthVisualElapsed / growthInterval));
    }

    private bool NeedsWallVisuals => !wallVisualsReady && wallWidth > 0f
        && wallVisualTemplate != null && wallVisualTemplate.sprite != null;

    private void PrepareWallVisuals()
    {
        if (!NeedsWallVisuals)
        {
            return;
        }

        for (int cell = span.Bottom; cell < span.Top; cell++)
        {
            CreateWallVisual(cell);
        }

        wallVisualsReady = true;
    }

    IEnumerable<(SpriteRenderer Renderer, Matrix4x4 LocalToWorld)> IChunkPreviewSpriteSource.GetPreviewSprites()
    {
        if (!NeedsWallVisuals || !wallVisualTemplate.enabled || wallVisualTemplate.forceRenderingOff)
        {
            yield break;
        }

        Matrix4x4 parentMatrix = transform.localToWorldMatrix;
        for (int cell = 0; cell < Mathf.Max(1, initialLength); cell++)
        {
            var (position, rotation, scale) = GetWallVisualPlacement(cell);
            yield return (wallVisualTemplate, parentMatrix * Matrix4x4.TRS(position, rotation, scale));
        }
    }

    private void BeginGrowthVisuals(int bottom, int top)
    {
        if (!wallVisualsReady)
        {
            return;
        }

        ApplyGrowthFrames(1f);
        for (int cell = span.Bottom - 1; cell >= bottom; cell--)
        {
            growingTiles.Add((CreateWallVisual(cell), downwardGrowthFrames, span.Bottom - cell - 1));
        }

        for (int cell = span.Top; cell < top; cell++)
        {
            growingTiles.Add((CreateWallVisual(cell), upwardGrowthFrames, cell - span.Top));
        }

        growthVisualElapsed = 0f;
        growthVisualDistance = Mathf.Max(span.Bottom - bottom, top - span.Top);
        ApplyGrowthFrames(0f);
    }

    private void ApplyGrowthFrames(float progress)
    {
        foreach (var tile in growingTiles)
        {
            float tileProgress = progress * growthVisualDistance - tile.Distance;
            int frame = Mathf.FloorToInt(tileProgress * (tile.Frames.Length + 1));
            tile.Renderer.enabled = frame >= 0;
            if (frame >= 0)
            {
                tile.Renderer.sprite = frame < tile.Frames.Length
                    ? tile.Frames[frame]
                    : wallVisualTemplate.sprite;
            }
        }

        if (progress >= 1f)
        {
            growingTiles.Clear();
        }
    }

    private SpriteRenderer CreateWallVisual(int cell)
    {
        SpriteRenderer visual = Instantiate(wallVisualTemplate, transform);
        var (position, rotation, scale) = GetWallVisualPlacement(cell);
        visual.transform.SetLocalPositionAndRotation(position, rotation);
        visual.transform.localScale = scale;
        visual.gameObject.SetActive(true);
        return visual;
    }

    private (Vector3 Position, Quaternion Rotation, Vector3 Scale) GetWallVisualPlacement(int cell)
    {
        float centerX = (frontTrigger.size.x - backTrigger.size.x) * 0.5f;
        float width = wallWidth + frontTrigger.size.x + backTrigger.size.x;
        Vector3 spriteSize = wallVisualTemplate.sprite.bounds.size;
        Vector3 position = new Vector3(centerX, cell + 0.5f, 0f);
        Vector3 scale = new Vector3(width / spriteSize.x, 1f / spriteSize.y, 1f);
        return (position, wallVisualTemplate.transform.localRotation, scale);
    }

    private void UpdateTriggers()
    {
        float frontX = (wallWidth + frontTrigger.size.x) * 0.5f;
        float backX = -(wallWidth + backTrigger.size.x) * 0.5f;
        UpdateTrigger(frontTrigger, frontX, span);
        UpdateTrigger(backTrigger, backX, span);
    }

    private bool ReceivesRain(float y)
    {
        float halfWall = wallWidth * 0.5f;
        return (frontTrigger.enabled && WeatherMechanismPhysics.HasClearSky(
                transform.TransformPoint(new Vector3(halfWall + frontTrigger.size.x, y, 0f)), solidLayers, null, skyHits))
            || (backTrigger.enabled && WeatherMechanismPhysics.HasClearSky(
                transform.TransformPoint(new Vector3(-halfWall - backTrigger.size.x, y, 0f)), solidLayers, null, skyHits));
    }

    private int CountGrowableCells(float endY, int step)
    {
        if (!ReceivesRain(endY))
        {
            return 0;
        }

        int frontCount = CountClearCells(endY, step, frontTrigger);
        return backTrigger.enabled
            ? Mathf.Max(frontCount, CountClearCells(endY, step, backTrigger))
            : frontCount;
    }

    private int CountClearCells(float endY, int step, BoxCollider2D trigger)
    {
        int count = 0;
        Vector2 size = new Vector2(trigger.size.x, 1f);
        Collider2D wallCollider = growthWallCollider;
        if (growthWallCollider != null && growthWallCollider.usedByComposite)
        {
            CompositeCollider2D composite = growthWallCollider.composite;
            if (composite != null)
            {
                wallCollider = composite;
            }
        }
        for (int i = 0; i < 2; i++)
        {
            float y = endY + (i + 1) * step;
            Vector2 center = new Vector2(trigger.offset.x, y);
            if (growthWall.GetColliderType(WallCellAt(new Vector2(0f, y))) == Tile.ColliderType.None
                || ContainsSolidWallCell(center, size)
                || !WeatherMechanismPhysics.HasRoomForBox(
                    trigger.transform, center, size, solidLayers, wallCollider, growthOverlaps))
            {
                break;
            }

            count++;
        }

        return count;
    }

    private bool ContainsSolidWallCell(Vector2 center, Vector2 size)
    {
        Vector2 half = Vector2.Max(Vector2.zero, size * 0.5f - Vector2.one * CellEdgeInset);
        Vector2 otherDiagonal = new Vector2(half.x, -half.y);
        Vector3Int a = WallCellAt(center - half);
        Vector3Int b = WallCellAt(center + half);
        Vector3Int c = WallCellAt(center - otherDiagonal);
        Vector3Int d = WallCellAt(center + otherDiagonal);
        Vector3Int min = Vector3Int.Min(Vector3Int.Min(a, b), Vector3Int.Min(c, d));
        Vector3Int max = Vector3Int.Max(Vector3Int.Max(a, b), Vector3Int.Max(c, d));
        BoundsInt cells = new BoundsInt(min, max - min + Vector3Int.one);

        foreach (Vector3Int cell in cells.allPositionsWithin)
        {
            if (growthWall.GetColliderType(cell) != Tile.ColliderType.None)
            {
                return true;
            }
        }

        return false;
    }

    private Vector3Int WallCellAt(Vector2 localPoint)
    {
        return growthWall.WorldToCell(transform.TransformPoint(localPoint));
    }

    private static void UpdateTrigger(BoxCollider2D trigger, float x, (int Bottom, int Top) span)
    {
        float y = (span.Bottom + span.Top) * 0.5f;
        float length = span.Top - span.Bottom;
        trigger.offset = new Vector2(x, y);
        trigger.size = new Vector2(trigger.size.x, length);
    }
}
