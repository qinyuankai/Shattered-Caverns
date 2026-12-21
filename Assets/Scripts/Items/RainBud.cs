using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RainBud : MonoBehaviour
{
    [SerializeField] private GameObject closedBud;
    [SerializeField] private BoxCollider2D openPlatform;
    [SerializeField] private LayerMask blockingLayers;

    private readonly List<Collider2D> overlaps = new List<Collider2D>();
    private LevelManager levelManager;

    private void Awake()
    {
        levelManager = FindObjectOfType<LevelManager>();
        if (levelManager == null || closedBud == null || openPlatform == null)
        {
            Debug.LogError("RainBud requires a LevelManager and its prefab references.", this);
            enabled = false;
        }
    }

    private void FixedUpdate()
    {
        CellWeather weather = levelManager.Weather.GetAirWeatherAbove(transform.position);
        bool shouldOpen = (weather & CellWeather.Rain) != 0;

        if (shouldOpen == openPlatform.gameObject.activeSelf)
        {
            return;
        }

        if (shouldOpen && !WeatherMechanismPhysics.HasRoomFor(
            openPlatform, blockingLayers, null, overlaps))
        {
            return;
        }

        openPlatform.gameObject.SetActive(shouldOpen);
        closedBud.SetActive(!shouldOpen);
        if (shouldOpen)
        {
            GameFlowController flow = GameFlowController.Instance;
            flow?.AudioPlayer.PlaySoundWithoutOverlap(flow.Configuration.PlantGrowthSound);
        }
    }
}
