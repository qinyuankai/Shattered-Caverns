using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class SpringRainVisual : MonoBehaviour
{
    [SerializeField] private LevelManager levelManager;
    [SerializeField] private MeshFilter meshFilter;
    [SerializeField] private MeshRenderer meshRenderer;

    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector3> cellEdges = new List<Vector3>();
    private readonly List<int> triangles = new List<int>();
    private Mesh rainMesh;

    private void OnEnable()
    {
        if (levelManager == null || meshFilter == null || meshRenderer == null)
        {
            Debug.LogError("SpringRainVisual requires the LevelManager, MeshFilter, and MeshRenderer.", this);
            enabled = false;
            return;
        }

        levelManager.ChunkLayoutChanged += RefreshRain;
        RefreshRain();
    }

    private void OnDisable()
    {
        if (levelManager != null)
        {
            levelManager.ChunkLayoutChanged -= RefreshRain;
        }

        if (meshRenderer != null)
        {
            meshRenderer.enabled = false;
        }
    }

    private void OnDestroy()
    {
        if (rainMesh != null)
        {
            Destroy(rainMesh);
        }
    }

    private void RefreshRain()
    {
        vertices.Clear();
        cellEdges.Clear();
        triangles.Clear();

        Matrix4x4 worldToLocal = meshFilter.transform.worldToLocalMatrix;
        float worldZ = meshFilter.transform.position.z;
        foreach (var (cell, openOnLeft, openOnRight) in levelManager.Weather.GetRainyChunkCells())
        {
            int start = vertices.Count;
            vertices.Add(worldToLocal.MultiplyPoint3x4(new Vector3(cell.x, cell.y, worldZ)));
            vertices.Add(worldToLocal.MultiplyPoint3x4(new Vector3(cell.x, cell.y + 1f, worldZ)));
            vertices.Add(worldToLocal.MultiplyPoint3x4(new Vector3(cell.x + 1f, cell.y + 1f, worldZ)));
            vertices.Add(worldToLocal.MultiplyPoint3x4(new Vector3(cell.x + 1f, cell.y, worldZ)));

            Vector3 left = new Vector3(0f, openOnLeft ? 1f : 0f, openOnRight ? 1f : 0f);
            Vector3 right = left + Vector3.right;
            cellEdges.Add(left);
            cellEdges.Add(left);
            cellEdges.Add(right);
            cellEdges.Add(right);

            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 3);
        }

        if (vertices.Count == 0)
        {
            meshRenderer.enabled = false;
            return;
        }

        if (rainMesh == null)
        {
            rainMesh = new Mesh { name = "Spring Rain", indexFormat = IndexFormat.UInt32 };
            rainMesh.MarkDynamic();
            meshFilter.sharedMesh = rainMesh;
        }

        rainMesh.Clear();
        rainMesh.SetVertices(vertices);
        rainMesh.SetUVs(0, cellEdges);
        rainMesh.SetTriangles(triangles, 0);
        meshRenderer.enabled = true;
    }
}
