using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(10)]
public sealed class PlayerAutumnInteraction : MonoBehaviour
{
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private PlayerChunkInteraction chunkInteraction;
    [SerializeField] private PlayerChunkTracker chunkTracker;
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private CircleCollider2D interactionTrigger;
    [SerializeField] private KeyCode leverKey = KeyCode.G;
    [SerializeField, Min(0f)] private float portalCooldown = 0.3f;

    private readonly List<RaycastHit2D> leverPathHits = new List<RaycastHit2D>();
    private LevelManager levelManager;
    private ContactFilter2D leverPathFilter;
    private Vector2 previousCenter;
    private AutumnPortal arrivalPortal;
    private float nextTeleportTime;

    private void Awake()
    {
        levelManager = FindObjectOfType<LevelManager>();
        leverPathFilter = new ContactFilter2D { useTriggers = false };
        leverPathFilter.SetLayerMask(LayerMask.GetMask("Solid"));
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
        if (!interactionTrigger.enabled || !interactionTrigger.gameObject.activeInHierarchy) return;

        Bounds interactionBounds = interactionTrigger.bounds;
        Vector2 interactionCenter = interactionBounds.center;
        float radiusSquared = interactionBounds.extents.x * interactionBounds.extents.x;
        Vector2 playerCenter = body.position;
        AutumnLever nearestLever = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (AutumnLever lever in FindObjectsByType<AutumnLever>(FindObjectsSortMode.None))
        {
            if (lever.gameObject.scene != gameObject.scene || !lever.CanToggle(levelManager)) continue;

            Vector2 leverCenter = lever.transform.position;
            float distance = (leverCenter - playerCenter).sqrMagnitude;
            if (distance >= nearestDistance || !lever.IntersectsInteractionCircle(interactionCenter, radiusSquared)
                || !HasClearLeverPath(playerCenter, leverCenter, lever)) continue;

            nearestLever = lever;
            nearestDistance = distance;
        }

        if (nearestLever != null) nearestLever.Toggle(levelManager);
    }

    private bool HasClearLeverPath(Vector2 playerCenter, Vector2 leverCenter, AutumnLever lever)
    {
        Physics2D.Linecast(playerCenter, leverCenter, leverPathFilter, leverPathHits);
        foreach (RaycastHit2D hit in leverPathHits)
        {
            Transform obstacle = hit.collider.transform;
            if (!obstacle.IsChildOf(body.transform) && !obstacle.IsChildOf(lever.transform))
                return false;
        }
        return true;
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
        GameFlowController flow = GameFlowController.Instance;
        flow?.AudioPlayer.PlaySound(flow.Configuration.TeleportSound);
    }

    private void ResetPortalState()
    {
        previousCenter = body.position;
        arrivalPortal = null;
        nextTeleportTime = 0f;
    }
}
