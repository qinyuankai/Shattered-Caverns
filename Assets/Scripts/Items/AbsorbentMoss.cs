using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class AbsorbentMoss : MonoBehaviour
{
    [SerializeField] private BoxCollider2D dryMoss;
    [SerializeField] private BoxCollider2D wetMoss;
    [SerializeField] private LayerMask blockingLayers;
    [SerializeField, Min(0f)] private float absorptionSeconds = 3f;

    private readonly List<Collider2D> overlaps = new List<Collider2D>();
    private LevelManager levelManager;
    private float absorbedSeconds;
    private bool isSaturated;

    private void Awake()
    {
        levelManager = FindObjectOfType<LevelManager>();
        if (levelManager == null || dryMoss == null || wetMoss == null)
        {
            Debug.LogError("AbsorbentMoss requires a LevelManager and its prefab references.", this);
            enabled = false;
        }
    }

    private void FixedUpdate()
    {
        if (wetMoss.gameObject.activeSelf)
        {
            return;
        }

        if (!isSaturated)
        {
            Bounds dryBounds = dryMoss.bounds;
            Vector2 aboveTop = new Vector2(dryBounds.center.x, Mathf.Ceil(dryBounds.max.y));
            CellWeather weather = levelManager.Weather.GetAirWeatherAt(aboveTop);
            if ((weather & CellWeather.Rain) == 0)
            {
                return;
            }

            absorbedSeconds += Time.fixedDeltaTime;
            isSaturated = absorbedSeconds >= absorptionSeconds;
        }

        if (isSaturated && WeatherMechanismPhysics.HasRoomFor(
            wetMoss, blockingLayers, dryMoss, overlaps))
        {
            dryMoss.gameObject.SetActive(false);
            wetMoss.gameObject.SetActive(true);
            GameFlowController flow = GameFlowController.Instance;
            flow?.AudioPlayer.PlaySoundWithoutOverlap(flow.Configuration.PlantGrowthSound);
        }
    }
}
