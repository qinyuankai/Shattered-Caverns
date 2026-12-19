using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameFlowState
{
    MainMenu,
    Playing,
    Paused,
    Completed,
    Loading,
    BrowsingChunks,
    LevelSelect,
    Story
}

[DefaultExecutionOrder(-200)]
public class GameFlowController : MonoBehaviour
{
    [SerializeField] private GameConfiguration configuration;
    [SerializeField] private GameAudioPlayer audioPlayer;
    [SerializeField] private GameInterfaceController gameInterface;

    public static GameFlowController Instance { get; private set; }
    public GameFlowState State { get; private set; }
    public GameConfiguration Configuration => configuration;
    public GameSaveStore SaveStore { get; private set; }
    public GameAudioPlayer AudioPlayer => audioPlayer;
    public GameLevelDefinition CurrentLevel { get; private set; }
    public bool BlocksGameplayInput => State != GameFlowState.Playing;
    public event Action StateChanged;

    private PlayerMovement playerMovement;
    private PlayerChunkInteraction chunkInteraction;
    private Vector3? playerSpawnPosition;
    private Coroutine storyRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance()
    {
        Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        GameObject prefab = Resources.Load<GameObject>("GameApplication");
        if (prefab != null) Instantiate(prefab);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SaveStore = new GameSaveStore(configuration);
        audioPlayer.Initialize(SaveStore);
        gameInterface.Initialize(this);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (chunkInteraction != null) chunkInteraction.InteractionStateChanged -= ApplyGameplayState;
        if (Instance == this)
        {
            Time.timeScale = 1f;
            Instance = null;
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) SaveStore?.Save();
    }

    private void OnApplicationQuit()
    {
        SaveStore?.Save();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BindScene(scene);
    }

    private void BindScene(Scene scene)
    {
        StopStory();
        playerMovement = FindObjectOfType<PlayerMovement>();
        if (chunkInteraction != null) chunkInteraction.InteractionStateChanged -= ApplyGameplayState;
        chunkInteraction = FindObjectOfType<PlayerChunkInteraction>();
        if (chunkInteraction != null) chunkInteraction.InteractionStateChanged += ApplyGameplayState;
        CurrentLevel = configuration.FindScene(scene.path);
        string seasonalArtKey = configuration.GetSeasonalArtKey(scene.path);
#if UNITY_EDITOR
        if (State != GameFlowState.Loading && CurrentLevel == null && scene.path != configuration.MainMenuScenePath
            && playerMovement != null && playerMovement.gameObject.scene == scene)
        {
            playerSpawnPosition = playerMovement.transform.position;
            SetState(GameFlowState.Playing);
            gameInterface.ShowScene(true, chunkInteraction, seasonalArtKey);
            return;
        }
#endif

        playerSpawnPosition = CurrentLevel != null && playerMovement != null
            ? (Vector3?)playerMovement.transform.position
            : null;

        if (CurrentLevel != null)
        {
            SaveStore.Unlock(CurrentLevel.id);
            SaveStore.Data.lastLevelId = CurrentLevel.id;
            SaveStore.Save();
        }

        audioPlayer.PlayMusic(CurrentLevel == null ? configuration.MenuMusic : CurrentLevel.music,
            configuration.MusicFadeDuration);
        GameFlowState sceneState = GetSceneState(scene);
        gameInterface.ShowScene(CurrentLevel != null, chunkInteraction, seasonalArtKey);
        if (State == GameFlowState.Loading) ApplyGameplayState();
        else EnterScene(sceneState);
    }

    public void StartGame()
    {
        if (configuration.Levels.Count > 0) LoadLevel(configuration.Levels[0].id);
    }

    public void LoadLevel(string levelId)
    {
        GameLevelDefinition level = configuration.FindLevel(levelId);
        if (level != null && SaveStore.IsUnlocked(levelId)) BeginLoad(level.scenePath);
    }

    public void ReturnToMainMenu()
    {
        BeginLoad(configuration.MainMenuScenePath);
    }

    internal void ReturnToLevelSelect()
    {
        BeginLoad(configuration.LevelSelectScenePath);
    }

    public void RestartLevel()
    {
        if (CurrentLevel != null) BeginLoad(CurrentLevel.scenePath);
    }

    public void RespawnPlayer()
    {
        if (State != GameFlowState.Playing || playerMovement == null || !playerSpawnPosition.HasValue) return;

        if (chunkInteraction != null) chunkInteraction.CancelCurrentInteraction();
        playerMovement.RespawnAt(playerSpawnPosition.Value);

        if (playerMovement.TryGetComponent(out PlayerChunkTracker tracker))
        {
            tracker.RefreshAtCurrentPosition();
        }
    }

    public void LoadNextLevel()
    {
        if (CurrentLevel == null) return;
        for (int i = 0; i < configuration.Levels.Count - 1; i++)
        {
            if (configuration.Levels[i].id == CurrentLevel.id)
            {
                LoadLevel(configuration.Levels[i + 1].id);
                return;
            }
        }
        ReturnToMainMenu();
    }

    public bool HasNextLevel()
    {
        return CurrentLevel != null && configuration.Levels.Count > 0
            && configuration.Levels[configuration.Levels.Count - 1].id != CurrentLevel.id;
    }

    public void PauseGame()
    {
        if (State != GameFlowState.Playing) return;
        SetState(GameFlowState.Paused);
    }

    public void ResumeGame()
    {
        if (State != GameFlowState.Paused) return;
        SetState(GameFlowState.Playing);
    }

    internal void OpenChunkCollection()
    {
        if (State != GameFlowState.Playing
            || (chunkInteraction != null && chunkInteraction.CurrentState != PlayerChunkInteractionState.Normal)) return;
        SetState(GameFlowState.BrowsingChunks);
    }

    internal void CloseChunkCollection()
    {
        if (State == GameFlowState.BrowsingChunks) SetState(GameFlowState.Playing);
    }

    public void CompleteLevel()
    {
        if (State != GameFlowState.Playing || CurrentLevel == null) return;
        bool isFirstCompletion = !SaveStore.IsCompleted(CurrentLevel.id);
        SaveStore.Complete(CurrentLevel.id);
        for (int i = 0; i < configuration.Levels.Count - 1; i++)
        {
            if (configuration.Levels[i].id == CurrentLevel.id)
                SaveStore.Unlock(configuration.Levels[i + 1].id);
        }
        SaveStore.Save();
        if (isFirstCompletion && HasCompletionStory(CurrentLevel))
        {
            SetState(GameFlowState.Story);
            if (chunkInteraction != null) chunkInteraction.CancelCurrentInteraction();
            storyRoutine = StartCoroutine(PlayCompletionStory(CurrentLevel));
            return;
        }
        ShowCompletion();
    }

    private void ShowCompletion()
    {
        SetState(GameFlowState.Completed);
        if (chunkInteraction != null) chunkInteraction.CancelCurrentInteraction();
        audioPlayer.PlaySound(configuration.CompleteSound);
    }

    public void QuitGame()
    {
        SaveStore.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void BeginLoad(string scenePath)
    {
        if (State == GameFlowState.Loading) return;
        if (!Application.CanStreamedLevelBeLoaded(scenePath))
        {
            gameInterface.ShowMessage("场景无法加载，请检查关卡配置与构建列表。");
            return;
        }
        StopStory();
        SetState(GameFlowState.Loading);
        if (chunkInteraction != null) chunkInteraction.CancelCurrentInteraction();
        SaveStore.Save();
        StartCoroutine(LoadScene(scenePath));
    }

    private IEnumerator LoadScene(string scenePath)
    {
        yield return gameInterface.FadeTo(1f, configuration.TransitionDuration);
        AsyncOperation operation = SceneManager.LoadSceneAsync(scenePath);
        while (!operation.isDone) yield return null;
        yield return gameInterface.FadeTo(0f, configuration.TransitionDuration);
        EnterScene(GetSceneState(SceneManager.GetActiveScene()));
    }

    private void EnterScene(GameFlowState sceneState)
    {
        GameLevelDefinition level = CurrentLevel;
        if (sceneState == GameFlowState.Playing && level != null && configuration.DialoguePrefab != null
            && !SaveStore.HasSeenEntryDialogue(level.id) && level.entryDialogue != null
            && Array.Exists(level.entryDialogue, line => line != null && !string.IsNullOrWhiteSpace(line.text)))
        {
            SetState(GameFlowState.Story);
            storyRoutine = StartCoroutine(PlayEntryDialogue(level));
            return;
        }
        SetState(sceneState);
    }

    private IEnumerator PlayEntryDialogue(GameLevelDefinition level)
    {
        Sprite playerPortrait = playerMovement != null
            ? playerMovement.GetComponentInChildren<PlayerVisualAnimation>()?.IdleSprite : null;
        yield return gameInterface.PlayEntryDialogue(configuration.DialoguePrefab, level.entryDialogue,
            configuration.GetSeasonalArtKey(level.scenePath), playerPortrait);
        SaveStore.MarkEntryDialogueSeen(level.id);
        SaveStore.Save();
        storyRoutine = null;
        SetState(GameFlowState.Playing);
    }

    private static bool HasCompletionStory(GameLevelDefinition level)
    {
        return level.completionStory != null
            && Array.Exists(level.completionStory, slide => slide != null && slide.artwork != null);
    }

    private IEnumerator PlayCompletionStory(GameLevelDefinition level)
    {
        yield return gameInterface.PlayCompletionStory(level.completionStory);
        storyRoutine = null;
        ShowCompletion();
    }

    private void StopStory()
    {
        if (storyRoutine == null) return;
        StopCoroutine(storyRoutine);
        storyRoutine = null;
        gameInterface.ClearStory();
    }

    private GameFlowState GetSceneState(Scene scene)
    {
        if (scene.path == configuration.LevelSelectScenePath) return GameFlowState.LevelSelect;
        return CurrentLevel == null ? GameFlowState.MainMenu : GameFlowState.Playing;
    }

    private void SetState(GameFlowState state)
    {
        State = state;
        ApplyGameplayState();
        StateChanged?.Invoke();
    }

    private bool IsGameplayRunning => State == GameFlowState.Playing
        && (chunkInteraction == null || chunkInteraction.CurrentState == PlayerChunkInteractionState.Normal);

    private void ApplyGameplayState()
    {
        bool gameplayRunning = IsGameplayRunning;
        Time.timeScale = State == GameFlowState.MainMenu || State == GameFlowState.LevelSelect || gameplayRunning ? 1f : 0f;
        if (playerMovement != null) playerMovement.SetInputEnabled(gameplayRunning);
    }
}
