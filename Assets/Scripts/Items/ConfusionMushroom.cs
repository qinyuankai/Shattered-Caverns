using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class ConfusionMushroom : MonoBehaviour
{
    private bool hasTriggered;
    private Tilemap tilemap;
    private Vector3Int tileCell;

    internal void BindTile(Tilemap map, Vector3Int cell)
    {
        tilemap = map;
        tileCell = cell;
    }

    private void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || hasTriggered || other.isTrigger)
        {
            return;
        }

        Rigidbody2D playerBody = other.attachedRigidbody;
        if (playerBody == null || !playerBody.TryGetComponent(out PlayerMovement playerMovement))
        {
            return;
        }

        hasTriggered = true;
        playerMovement.SetHorizontalInputInverted(!playerMovement.IsHorizontalInputInverted);
        GameFlowController flow = GameFlowController.Instance;
        flow?.AudioPlayer.PlaySound(flow.Configuration.MushroomSound);
        if (tilemap != null)
        {
            tilemap.SetTile(tileCell, null);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}
