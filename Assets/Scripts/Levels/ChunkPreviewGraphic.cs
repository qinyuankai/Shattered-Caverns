using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

internal interface IChunkPreviewSpriteSource
{
    IEnumerable<(SpriteRenderer Renderer, Matrix4x4 LocalToWorld)> GetPreviewSprites();
}

public sealed class ChunkPreviewGraphic : MaskableGraphic
{
    private static readonly Color MissingFragmentColor = new Color32(3, 3, 3, 255);
    private static readonly Color32 TransparentWhite = new Color32(255, 255, 255, 0);
    private static readonly Vector2[] PreviewCorners =
    {
        new Vector2(-0.5f, 0.5f),
        new Vector2(0.5f, 0.5f),
        new Vector2(0.5f, -0.5f),
        new Vector2(-0.5f, -0.5f)
    };
    private readonly struct SpriteGeometry
    {
        public readonly Texture Texture;
        public readonly Vector2[] Positions;
        public readonly Vector2[] UV;
        public readonly ushort[] Triangles;

        public SpriteGeometry(Sprite sprite)
        {
            Texture = sprite.texture;
            Positions = sprite.vertices;
            UV = sprite.uv;
            Triangles = sprite.triangles;
        }
    }

    private readonly List<UIVertex> vertices = new List<UIVertex>();
    private readonly List<int> indices = new List<int>();
    private readonly List<(Vector2 start, Vector2 end)> dividers = new List<(Vector2 start, Vector2 end)>();
    private Texture sourceTexture;
    private bool drawBorder;

    public override Texture mainTexture => sourceTexture == null ? s_WhiteTexture : sourceTexture;

    internal static void DrawChunk(Transform parent, ChunkController chunk)
    {
        if (!chunk.TryGetWorldBounds(out Rect bounds)) return;

        var geometryBySprite = new Dictionary<Sprite, SpriteGeometry>();

        var entries = new List<(Renderer Renderer, Matrix4x4 LocalToWorld)>();
        foreach (Renderer renderer in chunk.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == chunk.InteractionTintRenderer || !renderer.enabled || renderer.forceRenderingOff
                || !IsVisibleWithinChunk(renderer.transform, chunk.transform)) continue;

            entries.Add((renderer, renderer.transform.localToWorldMatrix));
        }

        if (!chunk.gameObject.activeInHierarchy)
        {
            foreach (IChunkPreviewSpriteSource source in chunk.GetComponentsInChildren<IChunkPreviewSpriteSource>(true))
            {
                if (source is Component component && IsVisibleWithinChunk(component.transform, chunk.transform))
                {
                    foreach (var sprite in source.GetPreviewSprites())
                    {
                        entries.Add((sprite.Renderer, sprite.LocalToWorld));
                    }
                }
            }
        }

        entries.Sort(CompareDrawEntries);
        foreach (var (renderer, localToWorld) in entries)
        {
            if (renderer is SpriteRenderer spriteRenderer && spriteRenderer.sprite != null)
            {
                SpriteGeometry geometry = GetSpriteGeometry(spriteRenderer.sprite, geometryBySprite);
                ChunkPreviewGraphic graphic = Create(parent, spriteRenderer.name, geometry.Texture);
                if (spriteRenderer.drawMode == SpriteDrawMode.Tiled
                    && spriteRenderer.GetComponentInParent<AutumnDoor>(true) is AutumnDoor door)
                {
                    graphic.AppendDoor(door, geometry, bounds, spriteRenderer.color);
                }
                else
                {
                    Matrix4x4 flip = Matrix4x4.Scale(new Vector3(
                        spriteRenderer.flipX ? -1f : 1f, spriteRenderer.flipY ? -1f : 1f, 1f));
                    graphic.AppendSprite(geometry, localToWorld * flip, bounds, spriteRenderer.color);
                }
            }
            else if (renderer is TilemapRenderer && renderer.TryGetComponent(out Tilemap tilemap))
            {
                DrawTilemap(parent, tilemap, bounds, geometryBySprite);
            }
        }
    }

    internal static void DrawOverlay(Transform parent, LevelManager manager, int chunkId, int count, bool unlocked)
    {
        ChunkPreviewGraphic overlay = Create(parent, "PreviewOverlay");
        overlay.drawBorder = true;
        if (unlocked) return;

        if (count == 1)
        {
            if (!manager.HasFragment(chunkId, 1)) overlay.AddRectangle(MissingFragmentColor);
            return;
        }

        for (int i = 0; i < count; i++)
        {
            if (!manager.HasFragment(chunkId, i + 1))
                overlay.AddSector(GetShardBoundary(i, count), GetShardBoundary(i + 1, count));
        }

        if (count == 2)
        {
            overlay.dividers.Add((GetEdgePoint(GetShardBoundary(0, count)), GetEdgePoint(GetShardBoundary(1, count))));
            return;
        }

        for (int i = 0; i < count; i++)
            overlay.dividers.Add((Vector2.zero, GetEdgePoint(GetShardBoundary(i, count))));
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        foreach (UIVertex normalized in vertices)
        {
            UIVertex vertex = normalized;
            vertex.position = rect.center + Vector2.Scale(vertex.position, rect.size);
            mesh.AddVert(vertex);
        }

        for (int i = 0; i < indices.Count; i += 3)
            mesh.AddTriangle(indices[i], indices[i + 1], indices[i + 2]);

        if (!drawBorder || rect.width <= 0f || rect.height <= 0f) return;

        float pixelSize = canvas == null ? 1f : 1f / Mathf.Max(0.01f, canvas.scaleFactor);
        float halfWidth = Mathf.Max(pixelSize * 0.75f, rect.width * 0.0015f);
        foreach ((Vector2 start, Vector2 end) in dividers)
        {
            DrawDivider(mesh, rect.center + Vector2.Scale(start, rect.size),
                rect.center + Vector2.Scale(end, rect.size), halfWidth, pixelSize * 0.5f);
        }
        DrawBorder(mesh, rect, halfWidth * 2f, pixelSize);
    }

    private static ChunkPreviewGraphic Create(Transform parent, string name, Texture texture = null)
    {
        ChunkPreviewGraphic graphic = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer))
            .AddComponent<ChunkPreviewGraphic>();
        graphic.rectTransform.SetParent(parent, false);
        graphic.rectTransform.anchorMin = Vector2.zero;
        graphic.rectTransform.anchorMax = Vector2.one;
        graphic.rectTransform.offsetMin = Vector2.zero;
        graphic.rectTransform.offsetMax = Vector2.zero;
        graphic.raycastTarget = false;
        graphic.sourceTexture = texture;
        graphic.SetMaterialDirty();
        return graphic;
    }

    private static void DrawTilemap(Transform parent, Tilemap tilemap, Rect bounds,
        Dictionary<Sprite, SpriteGeometry> geometryBySprite)
    {
        ChunkPreviewGraphic batch = null;
        Matrix4x4 transformMatrix = tilemap.transform.localToWorldMatrix;
        Grid grid = tilemap.gameObject.activeInHierarchy ? null : tilemap.GetComponentInParent<Grid>(true);
        bool useGridCoordinates = grid != null && grid.cellLayout == GridLayout.CellLayout.Rectangle
            && grid.cellSwizzle == GridLayout.CellSwizzle.XYZ;
        Vector3 gridStep = useGridCoordinates ? grid.cellSize + grid.cellGap : Vector3.zero;
        Vector3 tileAnchor = tilemap.tileAnchor;

        foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
        {
            Sprite sprite = tilemap.GetSprite(cell);
            if (sprite == null) continue;
            SpriteGeometry geometry = GetSpriteGeometry(sprite, geometryBySprite);
            if (batch == null || batch.sourceTexture != geometry.Texture || batch.vertices.Count > 64000)
                batch = Create(parent, tilemap.name, geometry.Texture);

            Vector3 cellCenter = useGridCoordinates
                ? Vector3.Scale((Vector3)cell + tileAnchor, gridStep)
                : tilemap.GetCellCenterLocal(cell);
            Matrix4x4 matrix = transformMatrix * Matrix4x4.Translate(cellCenter)
                * tilemap.orientationMatrix * tilemap.GetTransformMatrix(cell);
            batch.AppendSprite(geometry, matrix, bounds, tilemap.color * tilemap.GetColor(cell));
        }
    }

    private static bool IsVisibleWithinChunk(Transform renderer, Transform root)
    {
        for (Transform current = renderer; current != root; current = current.parent)
        {
            if (!current.gameObject.activeSelf) return false;
        }
        return true;
    }

    private static int CompareDrawEntries(
        (Renderer Renderer, Matrix4x4 LocalToWorld) a, (Renderer Renderer, Matrix4x4 LocalToWorld) b)
    {
        int layerComparison = SortingLayer.GetLayerValueFromID(a.Renderer.sortingLayerID)
            .CompareTo(SortingLayer.GetLayerValueFromID(b.Renderer.sortingLayerID));
        if (layerComparison != 0) return layerComparison;
        int orderComparison = a.Renderer.sortingOrder.CompareTo(b.Renderer.sortingOrder);
        return orderComparison != 0 ? orderComparison : b.LocalToWorld.m23.CompareTo(a.LocalToWorld.m23);
    }

    private static SpriteGeometry GetSpriteGeometry(Sprite sprite, Dictionary<Sprite, SpriteGeometry> geometryBySprite)
    {
        if (!geometryBySprite.TryGetValue(sprite, out SpriteGeometry geometry))
        {
            geometry = new SpriteGeometry(sprite);
            geometryBySprite.Add(sprite, geometry);
        }

        return geometry;
    }

    private void AppendDoor(AutumnDoor door, SpriteGeometry geometry, Rect bounds, Color tint)
    {
        Vector2Int size = door.FootprintSize;
        Matrix4x4 doorToWorld = door.transform.localToWorldMatrix;
        for (int y = 0; y < size.y; y++)
        {
            for (int x = 0; x < size.x; x++)
            {
                Matrix4x4 cellToDoor = Matrix4x4.Translate(new Vector3(x, y, 0f));
                AppendSprite(geometry, doorToWorld * cellToDoor, bounds, tint);
            }
        }
    }

    private void AppendSprite(SpriteGeometry geometry, Matrix4x4 matrix, Rect bounds, Color tint)
    {
        int start = vertices.Count;
        for (int i = 0; i < geometry.Positions.Length; i++)
        {
            Vector2 point = matrix.MultiplyPoint3x4(geometry.Positions[i]);
            Vector2 normalized = new Vector2((point.x - bounds.center.x) / bounds.width,
                (point.y - bounds.center.y) / bounds.height);
            AddVertex(normalized, tint, geometry.UV[i]);
        }

        foreach (ushort index in geometry.Triangles) indices.Add(start + index);
    }

    private void AddSector(float start, float end)
    {
        Vector2 previous = GetEdgePoint(start);
        int firstCorner = Mathf.FloorToInt(start * PreviewCorners.Length) + 1;
        for (int corner = firstCorner; (float)corner / PreviewCorners.Length < end; corner++)
        {
            Vector2 point = PreviewCorners[corner % PreviewCorners.Length];
            AddTriangle(Vector2.zero, previous, point, MissingFragmentColor);
            previous = point;
        }
        AddTriangle(Vector2.zero, previous, GetEdgePoint(end), MissingFragmentColor);
    }

    private static float GetShardBoundary(int index, int count)
    {
        float fraction = (float)index / count;
        float variation = count > 2 ? Mathf.Sin(fraction * 2f * Mathf.PI) * 0.12f / count : 0f;
        return 0.082f + fraction + variation;
    }

    private static Vector2 GetEdgePoint(float perimeterFraction)
    {
        float edge = Mathf.Repeat(perimeterFraction, 1f) * PreviewCorners.Length;
        int side = Mathf.FloorToInt(edge);
        return Vector2.Lerp(PreviewCorners[side], PreviewCorners[(side + 1) % PreviewCorners.Length], edge - side);
    }

    private void AddRectangle(Color color)
    {
        AddTriangle(PreviewCorners[0], PreviewCorners[1], PreviewCorners[2], color);
        AddTriangle(PreviewCorners[0], PreviewCorners[2], PreviewCorners[3], color);
    }

    private static void DrawDivider(VertexHelper mesh, Vector2 start, Vector2 end, float halfWidth, float halfFeather)
    {
        Vector2 normal = Vector2.Perpendicular(end - start).normalized;
        Vector2 core = normal * (halfWidth - halfFeather);
        Vector2 edge = normal * (halfWidth + halfFeather);
        int first = mesh.currentVertCount;
        mesh.AddVert(start - edge, TransparentWhite, Vector4.zero);
        mesh.AddVert(end - edge, TransparentWhite, Vector4.zero);
        mesh.AddVert(start - core, Color.white, Vector4.zero);
        mesh.AddVert(end - core, Color.white, Vector4.zero);
        mesh.AddVert(start + core, Color.white, Vector4.zero);
        mesh.AddVert(end + core, Color.white, Vector4.zero);
        mesh.AddVert(start + edge, TransparentWhite, Vector4.zero);
        mesh.AddVert(end + edge, TransparentWhite, Vector4.zero);

        for (int i = 0; i < 6; i += 2)
        {
            int side = first + i;
            mesh.AddTriangle(side, side + 1, side + 3);
            mesh.AddTriangle(side, side + 3, side + 2);
        }
    }

    private static void DrawBorder(VertexHelper mesh, Rect rect, float width, float feather)
    {
        int first = mesh.currentVertCount;
        AddBorderRing(mesh, rect, 0f, TransparentWhite);
        AddBorderRing(mesh, rect, feather, Color.white);
        AddBorderRing(mesh, rect, width, Color.white);
        AddBorderRing(mesh, rect, width + feather, TransparentWhite);

        int corners = PreviewCorners.Length;
        for (int band = 0; band < 3; band++)
        {
            int outer = first + band * corners;
            int inner = outer + corners;
            for (int side = 0; side < corners; side++)
            {
                int next = (side + 1) % corners;
                mesh.AddTriangle(outer + side, outer + next, inner + next);
                mesh.AddTriangle(outer + side, inner + next, inner + side);
            }
        }
    }

    private static void AddBorderRing(VertexHelper mesh, Rect rect, float inset, Color32 tint)
    {
        Vector2 size = Vector2.Max(Vector2.zero, rect.size - Vector2.one * (inset * 2f));
        foreach (Vector2 corner in PreviewCorners)
            mesh.AddVert(rect.center + Vector2.Scale(corner, size), tint, Vector4.zero);
    }

    private void AddTriangle(Vector2 a, Vector2 b, Vector2 c, Color color)
    {
        int start = vertices.Count;
        AddVertex(a, color, Vector2.zero);
        AddVertex(b, color, Vector2.zero);
        AddVertex(c, color, Vector2.zero);
        indices.Add(start);
        indices.Add(start + 1);
        indices.Add(start + 2);
    }

    private void AddVertex(Vector2 position, Color32 tint, Vector2 uv)
    {
        UIVertex vertex = UIVertex.simpleVert;
        vertex.position = position;
        vertex.uv0 = uv;
        vertex.color = tint;
        vertices.Add(vertex);
    }
}
