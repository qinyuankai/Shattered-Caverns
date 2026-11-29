public sealed class DandelionPickup : ItemPickup
{
    public override bool OnPickedUp(PlayerInventory inventory)
    {
        return inventory.TryCollectDandelion(this);
    }

    public override void OnPickupSucceeded()
    {
        gameObject.SetActive(false);
    }

    internal void RestorePickup()
    {
        gameObject.SetActive(true);
    }
}
