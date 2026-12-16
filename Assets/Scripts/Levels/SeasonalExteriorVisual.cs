using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(30)]
public sealed class SeasonalExteriorVisual : MonoBehaviour
{
    [Serializable]
    private sealed class SeasonalMaterials
    {
        public string scenePrefix;
        public Material openMaterial;
        public Material groundMaterial;
    }

    [SerializeField] private SeasonalMaterials[] styles = Array.Empty<SeasonalMaterials>();

    private readonly List<Rect> chunks = new List<Rect>();
    private readonly List<float> horizontalEdges = new List<float>();
    private readonly List<(float Left, float Right, float Top)> skyline =
        new List<(float Left, float Right, float Top)>();
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector3> meshUv = new List<Vector3>();
    private readonly List<int> openTriangles = new List<int>();
    private readonly List<int> groundTriangles = new List<int>();

    private Camera viewCamera;
    private LevelManager levelManager;
    private MeshRenderer exteriorRenderer;
    private Mesh exteriorMesh;
    private Rect drawnBounds;
    private float bottom;
    private float drawDepth;
    private bool layoutDirty = true;

    private void Start()
    {
        viewCamera = GetComponent<Camera>();
        string artKey = GameFlowController.Instance?.Configuration?.GetSeasonalArtKey(gameObject.scene.path);
        SeasonalMaterials style = artKey == null ? null : Array.Find(styles, entry =>
            entry != null && !string.IsNullOrEmpty(entry.scenePrefix)
            && artKey.StartsWith(entry.scenePrefix, StringComparison.Ordinal));
        if (!viewCamera.orthographic || style == null)
        {
            enabled = false;
            return;
        }

        levelManager = FindObjectOfType<LevelManager>();
        if (levelManager == null || style.openMaterial == null || style.groundMaterial == null)
        {
            Debug.LogError("SeasonalExteriorVisual requires the LevelManager and both materials.", this);
            enabled = false;
            return;
        }

        GameObject visual = new GameObject("SeasonalExterior", typeof(MeshFilter), typeof(MeshRenderer));
        visual.layer = gameObject.layer;
        visual.transform.SetParent(levelManager.transform, false);
        exteriorMesh = new Mesh { name = "Seasonal Exterior" };
        exteriorMesh.MarkDynamic();
        visual.GetComponent<MeshFilter>().sharedMesh = exteriorMesh;

        exteriorRenderer = visual.GetComponent<MeshRenderer>();
        exteriorRenderer.sharedMaterials = new[] { style.openMaterial, style.groundMaterial };
        exteriorRenderer.sortingLayerName = "Background";
        exteriorRenderer.sortingOrder = short.MinValue + 1;
        exteriorRenderer.shadowCastingMode = ShadowCastingMode.Off;
        exteriorRenderer.receiveShadows = false;
        exteriorRenderer.enabled = false;
        Subscribe();
    }

    private void OnEnable()
    {
        if (exteriorRenderer != null) Subscribe();
    }

    private void OnDisable()
    {
        if (levelManager != null) levelManager.ChunkLayoutChanged -= InvalidateLayout;
        if (exteriorRenderer != null) exteriorRenderer.enabled = false;
    }

    private void OnDestroy()
    {
        if (exteriorRenderer != null) Destroy(exteriorRenderer.gameObject);
        if (exteriorMesh != null) Destroy(exteriorMesh);
    }

    private void Subscribe()
    {
        levelManager.ChunkLayoutChanged += InvalidateLayout;
        InvalidateLayout();
    }

    private void InvalidateLayout()
    {
        layoutDirty = true;
    }

    private void LateUpdate()
    {
        if (exteriorRenderer == null) return;

        bool layoutChanged = layoutDirty;
        if (layoutChanged)
        {
            RebuildSkyline();
            layoutDirty = false;
        }

        if (skyline.Count == 0)
        {
            exteriorRenderer.enabled = false;
            return;
        }

        Vector2 center = viewCamera.transform.position;
        float halfHeight = viewCamera.orthographicSize;
        Vector2 extents = new Vector2(halfHeight * viewCamera.aspect, halfHeight);
        Vector2 visibleMin = center - extents;
        Vector2 visibleMax = center + extents;
        float depth = viewCamera.transform.position.z + viewCamera.nearClipPlane + 1f;
        if (!layoutChanged && depth == drawDepth
            && visibleMin.x >= drawnBounds.xMin && visibleMin.y >= drawnBounds.yMin
            && visibleMax.x <= drawnBounds.xMax && visibleMax.y <= drawnBounds.yMax) return;

        Vector2 min = visibleMin - extents;
        Vector2 max = visibleMax + extents;
        drawnBounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        drawDepth = depth;
        RebuildMesh();
    }

    private void RebuildSkyline()
    {
        chunks.Clear();
        horizontalEdges.Clear();
        skyline.Clear();
        bottom = float.PositiveInfinity;

        foreach (LevelChunkConfiguration configuration in levelManager.ChunkConfigurations)
        {
            ChunkController chunk = configuration?.chunk;
            if (chunk == null || !chunk.isActiveAndEnabled || !chunk.TryGetWorldBounds(out Rect bounds)) continue;

            chunks.Add(bounds);
            horizontalEdges.Add(bounds.xMin);
            horizontalEdges.Add(bounds.xMax);
            bottom = Mathf.Min(bottom, bounds.yMin);
        }

        horizontalEdges.Sort();
        for (int i = 1; i < horizontalEdges.Count; i++)
        {
            float left = horizontalEdges[i - 1];
            float right = horizontalEdges[i];
            if (right <= left) continue;

            float top = float.NegativeInfinity;
            foreach (Rect bounds in chunks)
            {
                if (bounds.xMin < right && bounds.xMax > left)
                {
                    top = Mathf.Max(top, bounds.yMax);
                }
            }

            skyline.Add((left, right, top));
        }
    }

    private void RebuildMesh()
    {
        vertices.Clear();
        meshUv.Clear();
        openTriangles.Clear();
        groundTriangles.Clear();
        Matrix4x4 worldToLocal = exteriorRenderer.transform.worldToLocalMatrix;
        float left = drawnBounds.xMin;
        float right = drawnBounds.xMax;
        float low = drawnBounds.yMin;
        float high = drawnBounds.yMax;

        float chunkLeft = skyline[0].Left;
        float chunkRight = skyline[skyline.Count - 1].Right;
        float openBottom = Mathf.Max(low, bottom);

        AddQuad(worldToLocal, groundTriangles, Mathf.Max(left, chunkLeft), Mathf.Min(right, chunkRight),
            low, Mathf.Min(high, bottom));
        AddQuad(worldToLocal, openTriangles, left, Mathf.Min(right, chunkLeft), low, high);
        foreach (var (spanLeft, spanRight, top) in skyline)
        {
            float minX = Mathf.Max(left, spanLeft);
            float maxX = Mathf.Min(right, spanRight);
            AddQuad(worldToLocal, openTriangles, minX, maxX, Mathf.Max(openBottom, top), high);
        }
        AddQuad(worldToLocal, openTriangles, Mathf.Max(left, chunkRight), right, low, high);

        exteriorMesh.Clear();
        exteriorMesh.SetVertices(vertices);
        exteriorMesh.SetUVs(0, meshUv);
        exteriorMesh.subMeshCount = 2;
        exteriorMesh.SetTriangles(openTriangles, 0, false);
        exteriorMesh.SetTriangles(groundTriangles, 1, false);
        exteriorMesh.RecalculateBounds();
        exteriorRenderer.enabled = vertices.Count > 0;
    }

    private void AddQuad(Matrix4x4 worldToLocal, List<int> indices, float left, float right, float low, float high)
    {
        if (right <= left || high <= low) return;

        int start = vertices.Count;
        vertices.Add(worldToLocal.MultiplyPoint3x4(new Vector3(left, low, drawDepth)));
        vertices.Add(worldToLocal.MultiplyPoint3x4(new Vector3(left, high, drawDepth)));
        vertices.Add(worldToLocal.MultiplyPoint3x4(new Vector3(right, high, drawDepth)));
        vertices.Add(worldToLocal.MultiplyPoint3x4(new Vector3(right, low, drawDepth)));
        meshUv.Add(Vector3.zero);
        meshUv.Add(Vector3.zero);
        meshUv.Add(Vector3.zero);
        meshUv.Add(Vector3.zero);
        indices.Add(start);
        indices.Add(start + 1);
        indices.Add(start + 2);
        indices.Add(start);
        indices.Add(start + 2);
        indices.Add(start + 3);
    }
}
