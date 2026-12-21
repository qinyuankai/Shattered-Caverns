using UnityEngine;
using UnityEngine.Tilemaps;

public sealed class MechanismTile : Tile
{
    [SerializeField] private Vector2 triggerOffset;
    [SerializeField] private float triggerRotation;
    [SerializeField] private bool usePrefabRendering;

    public override bool StartUp(Vector3Int position, ITilemap tilemap, GameObject instance)
    {
        if (instance == null) return false;

        Tilemap map = tilemap.GetComponent<Tilemap>();
        Quaternion rotation = Quaternion.Euler(0f, 0f, triggerRotation);
        instance.transform.localPosition = map.GetCellCenterLocal(position) + rotation * (Vector3)triggerOffset;
        instance.transform.localRotation = rotation;
        instance.transform.localScale = Vector3.one;

        if (instance.TryGetComponent(out ConfusionMushroom mushroom))
        {
            mushroom.BindTile(map, position);
        }

        if (usePrefabRendering && Application.IsPlaying(map.gameObject))
        {
            map.RemoveTileFlags(position, TileFlags.LockColor);
            map.SetColor(position, Color.clear);
            return true;
        }

        foreach (SpriteRenderer renderer in instance.GetComponentsInChildren<SpriteRenderer>(true))
        {
            renderer.enabled = false;
        }

        return true;
    }
}
