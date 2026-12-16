using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [SerializeField] private PlayerMovement playerMovement;

    private LevelManager levelManager;
    private DandelionPickup carriedDandelion;

    public bool IsCarryingDandelion => carriedDandelion != null;

    private void Awake()
    {
        levelManager = FindObjectOfType<LevelManager>();

        if (levelManager == null)
        {
            Debug.LogError("LevelManager is not found.", this);
        }

        if (playerMovement == null)
        {
            Debug.LogError("PlayerMovement is not assigned.", this);
            return;
        }

        playerMovement.Respawned += ReturnCarriedDandelion;
    }

    private void OnDestroy()
    {
        if (playerMovement != null)
        {
            playerMovement.Respawned -= ReturnCarriedDandelion;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        ItemPickup itemPickup = other.GetComponentInParent<ItemPickup>();

        if (itemPickup == null)
        {
            return;
        }

        if (itemPickup.OnPickedUp(this))
        {
            itemPickup.OnPickupSucceeded();
            GameFlowController flow = GameFlowController.Instance;
            flow?.AudioPlayer.PlaySound(flow.Configuration.PickupSound);
        }
    }

    internal bool TryCollectDandelion(DandelionPickup pickup)
    {
        if (IsCarryingDandelion)
        {
            return false;
        }

        carriedDandelion = pickup;
        return true;
    }

    private void ReturnCarriedDandelion()
    {
        DandelionPickup pickup = carriedDandelion;
        carriedDandelion = null;
        if (pickup != null)
        {
            pickup.RestorePickup();
        }
    }

    internal bool TryCollectFragment(ChunkController chunk, int fragmentId)
    {
        return levelManager != null
            && levelManager.TryCollectFragment(chunk, fragmentId);
    }
}
