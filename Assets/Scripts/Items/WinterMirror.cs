using UnityEngine;

[DisallowMultipleComponent]
public sealed class WinterMirror : MonoBehaviour
{
    internal Vector2Int Reflect(Vector2Int incoming)
    {
        Vector2 worldNormal = transform.TransformVector(new Vector3(1f, 1f));
        var normal = new Vector2Int(worldNormal.x > 0f ? 1 : -1, worldNormal.y > 0f ? 1 : -1);
        int incidence = incoming.x * normal.x + incoming.y * normal.y;
        return incoming - normal * incidence;
    }
}
