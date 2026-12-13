using System.Collections.Generic;
using UnityEngine;

public sealed class AutumnPortal : MonoBehaviour
{
    private const float CellSize = 1f;
    private const float CellHalfSize = CellSize * 0.5f;

    private static readonly List<AutumnPortal> activePortals = new List<AutumnPortal>();

    [SerializeField] private AutumnPortal pairedPortal;

    internal static IReadOnlyList<AutumnPortal> ActivePortals => activePortals;

    private readonly Collider2D[] arrivalOverlaps = new Collider2D[1];
    private ContactFilter2D arrivalFilter;
    private ChunkController chunk;

    private void Awake()
    {
        chunk = GetComponentInParent<ChunkController>();
        arrivalFilter = new ContactFilter2D { useTriggers = false };
        arrivalFilter.SetLayerMask(LayerMask.GetMask("Solid"));
    }

    private void OnEnable()
    {
        activePortals.Add(this);
    }

    private void OnDisable()
    {
        activePortals.Remove(this);
    }

    internal bool Contains(Vector2 worldCenter)
    {
        Vector2 local = transform.InverseTransformPoint(worldCenter);
        return local.x >= -CellHalfSize && local.x < CellHalfSize
            && local.y >= -CellHalfSize && local.y < CellHalfSize;
    }

    internal Vector2 FindArrivalPosition()
    {
        Vector2 position = transform.position;
        while (Physics2D.OverlapPoint(position, arrivalFilter, arrivalOverlaps) > 0)
        {
            position.y += CellSize;
        }

        return position;
    }

    internal AutumnPortal GetDestination(LevelManager levelManager)
    {
        if (pairedPortal == null || pairedPortal == this || pairedPortal.pairedPortal != this ||
            gameObject.scene != pairedPortal.gameObject.scene ||
            !IsPlaced(levelManager) || !pairedPortal.IsPlaced(levelManager))
            return null;

        return pairedPortal;
    }

    private bool IsPlaced(LevelManager levelManager)
    {
        return isActiveAndEnabled && (chunk == null || (levelManager != null && levelManager.IsChunkPlaced(chunk)));
    }
}
