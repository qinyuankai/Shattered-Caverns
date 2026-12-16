using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(10)]
public sealed class PlayerFreezeController : MonoBehaviour
{
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerChunkTracker chunkTracker;
    [SerializeField] private Collider2D bodyCollider;
    [SerializeField, Min(0f)] private float freezeSeconds = 0.95f;

    private LevelManager levelManager;
    private float shadowElapsedSeconds;
    private bool frozePlayer;

    internal float FreezeProgress => freezeSeconds > 0f
        ? Mathf.Clamp01(shadowElapsedSeconds / freezeSeconds)
        : 0f;

    private void Awake()
    {
        levelManager = FindObjectOfType<LevelManager>();
    }

    private void OnEnable()
    {
        if (playerMovement == null || chunkTracker == null || bodyCollider == null || bodyCollider.isTrigger)
        {
            Debug.LogError("PlayerFreezeController requires PlayerMovement, PlayerChunkTracker and the player's solid collider.", this);
            enabled = false;
            return;
        }

        playerMovement.Respawned += ClearFreezeProgress;
    }

    private void OnDisable()
    {
        if (playerMovement != null)
        {
            playerMovement.Respawned -= ClearFreezeProgress;
        }

        ClearWeatherFreeze();
    }

    private bool IsInShadow()
    {
        return levelManager == null || !levelManager.Weather.IsLit(bodyCollider.bounds.center);
    }

    private void ClearWeatherFreeze(bool playSound = false)
    {
        if (frozePlayer && playerMovement != null)
        {
            if (playSound && playerMovement.IsFrozen) SetWeatherFrozen(false);
            else playerMovement.SetFrozen(false);
        }

        ClearFreezeProgress();
    }

    private void ClearFreezeProgress()
    {
        shadowElapsedSeconds = 0f;
        frozePlayer = false;
    }

    private void SetWeatherFrozen(bool frozen)
    {
        playerMovement.SetFrozen(frozen);
        GameFlowController flow = GameFlowController.Instance;
        flow?.AudioPlayer.PlaySound(frozen ? flow.Configuration.FreezeSound : flow.Configuration.ThawSound);
    }

    private void FixedUpdate()
    {
        ChunkController currentChunk = chunkTracker.CurrentChunk;
        ChunkWeather weather = currentChunk != null ? currentChunk.Weather : null;
        if (weather == null || !weather.CanFreezePlayer)
        {
            ClearWeatherFreeze(playSound: true);
            return;
        }

        if (!IsInShadow())
        {
            ClearFreezeProgress();

            if (playerMovement.IsFrozen)
            {
                SetWeatherFrozen(false);
            }

            return;
        }

        if (playerMovement.IsFrozen || !playerMovement.HasReceivedMovementInput)
        {
            return;
        }

        shadowElapsedSeconds = Mathf.Min(shadowElapsedSeconds + Time.fixedDeltaTime, freezeSeconds);

        if (shadowElapsedSeconds >= freezeSeconds && playerMovement.HasGroundSupport)
        {
            SetWeatherFrozen(true);
            frozePlayer = true;
        }
    }
}
