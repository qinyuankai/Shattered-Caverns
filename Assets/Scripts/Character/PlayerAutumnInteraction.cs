using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(10)]
public sealed class PlayerAutumnInteraction : MonoBehaviour
{
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private PlayerChunkInteraction chunkInteraction;
    [SerializeField] private PlayerChunkTracker chunkTracker;
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private Collider2D interactionTrigger;
    [SerializeField] private KeyCode leverKey = KeyCode.G;
    [SerializeField, Min(0f)] private float portalCooldown = 0.3f;

    private readonly List<Collider2D> leverOverlaps = new List<Collider2D>();
    private LevelManager levelManager;
    private ContactFilter2D leverFilter;
    private Vector2 previousCenter;
    private AutumnPortal arrivalPortal;
    private float nextTeleportTime;

    private void Awake()
    {
        levelManager = FindObjectOfType<LevelManager>();
        leverFilter = new ContactFilter2D { useTriggers = true };
        leverFilter.SetLayerMask(LayerMask.GetMask("ManualTrigger"));
    }

    private void OnEnable()
    {
        movement.Respawned += ResetPortalState;
        ResetPortalState();
    }

    private void OnDisable()
    {
        movement.Respawned -= ResetPortalState;
    }

    private bool CanInteract()
    {
        GameFlowController flow = GameFlowController.Instance;
        return flow != null && !flow.BlocksGameplayInput && !movement.IsFrozen &&
            chunkInteraction.CurrentState == PlayerChunkInteractionState.Normal;
    }

    private void Update()
    {
        if (!Input.GetKeyDown(leverKey) || !CanInteract()) return;

        interactionTrigger.OverlapCollider(leverFilter, leverOverlaps);
        AutumnLever nearestLever = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (Collider2D overlap in leverOverlaps)
        {
            if (!overlap.TryGetComponent(out AutumnLever lever) || !lever.CanToggle(levelManager)) continue;

            float distance = ((Vector2)lever.transform.position - body.position).sqrMagnitude;
            if (distance >= nearestDistance) continue;

            nearestLever = lever;
            nearestDistance = distance;
        }

        if (nearestLever != null) nearestLever.Toggle();
    }

    private void FixedUpdate()
    {
        Vector2 center = body.position;
        Vector2 from = previousCenter;
        previousCenter = center;

        IReadOnlyList<AutumnPortal> portals = AutumnPortal.ActivePortals;
        if (portals.Count == 0) return;

        if (arrivalPortal != null && !arrivalPortal.Contains(center)) arrivalPortal = null;
        if (Time.fixedTime < nextTeleportTime || !CanInteract()) return;

        foreach (AutumnPortal portal in portals)
        {
            if (portal == arrivalPortal || portal.gameObject.scene != gameObject.scene ||
                !portal.Contains(center) || portal.Contains(from))
                continue;

            AutumnPortal destination = portal.GetDestination(levelManager);
            if (destination == null) continue;

            TeleportTo(destination);
            return;
        }
    }

    private void TeleportTo(AutumnPortal portal)
    {
        Vector2 center = portal.FindArrivalPosition();
        Vector2 velocity = body.velocity;
        transform.position = new Vector3(center.x, center.y, transform.position.z);
        body.position = center;
        body.velocity = velocity;

        arrivalPortal = portal;
        previousCenter = center;
        nextTeleportTime = Time.fixedTime + portalCooldown;
        chunkTracker.RefreshAtCurrentPosition();
    }

    private void ResetPortalState()
    {
        previousCenter = body.position;
        arrivalPortal = null;
        nextTeleportTime = 0f;
    }
}
