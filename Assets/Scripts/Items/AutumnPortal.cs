using System.Collections.Generic;
using UnityEngine;

public sealed class AutumnPortal : MonoBehaviour
{
    private static readonly List<AutumnPortal> activePortals = new List<AutumnPortal>();

    [SerializeField] private AutumnPortal pairedPortal;
    [SerializeField] private Vector2 arrivalOffset;

    internal static IReadOnlyList<AutumnPortal> ActivePortals => activePortals;
    internal Vector2 ArrivalPosition => transform.TransformPoint(arrivalOffset);

    private ChunkController chunk;

    private void Awake()
    {
        chunk = GetComponentInParent<ChunkController>();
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
        return local.x >= -0.5f && local.x < 0.5f && local.y >= -0.5f && local.y < 0.5f;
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
