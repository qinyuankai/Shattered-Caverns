using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class GameFlowValidation
{
    private static int step;
    private static double deadline;
    private static double readyAt;
    private static readonly List<string> results = new List<string>();
    private static readonly List<string> errors = new List<string>();
    private static string oldSave;
    private static bool hadSave;
    private static bool active;
    private static Vector3 initialPosition;
    private static string originalScene;

    static GameFlowValidation()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem("Tools/Shattered Caverns/Validate Game Flow")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        ValidateConfiguration();
        ValidateLevelSelectVisualReferences();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            foreach (Component component in prefab.GetComponentsInChildren<Component>(true))
                if (component == null) throw new Exception("Missing script in " + AssetDatabase.GetAssetPath(prefab));
        }
        originalScene = SceneManager.GetActiveScene().path;
        hadSave = PlayerPrefs.HasKey(GameSaveStore.SaveKey);
        oldSave = PlayerPrefs.GetString(GameSaveStore.SaveKey, "");
        SessionState.SetBool("Caverns.Validation", true);
        SessionState.SetBool("Caverns.HadSave", hadSave);
        SessionState.SetString("Caverns.OldSave", oldSave);
        SessionState.SetString("Caverns.OriginalScene", originalScene);
        PlayerPrefs.DeleteKey(GameSaveStore.SaveKey);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        EditorApplication.isPlaying = true;
    }

    private static void ValidateConfiguration()
    {
        GameConfiguration configuration = AssetDatabase.LoadAssetAtPath<GameConfiguration>("Assets/Settings/GameConfiguration.asset");
        if (configuration == null) throw new Exception("Missing Assets/Settings/GameConfiguration.asset");

        var enabledScenes = new HashSet<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            if (scene.enabled) enabledScenes.Add(scene.path);

        RequireScene(configuration.MainMenuScenePath, "Main menu", enabledScenes);
        RequireScene(configuration.LevelSelectScenePath, "Level select", enabledScenes);
        if (configuration.LevelSelectScenePath == configuration.MainMenuScenePath)
            throw new Exception("Level select must have its own scene");
        if (configuration.Levels.Count == 0) throw new Exception("Game configuration must contain at least one level");
        var ids = new HashSet<string>();
        var scenePaths = new HashSet<string>();
        foreach (GameLevelDefinition level in configuration.Levels)
        {
            if (level == null) throw new Exception("Game configuration contains an empty level entry");
            if (string.IsNullOrWhiteSpace(level.id)) throw new Exception("Level ID cannot be empty");
            if (!ids.Add(level.id)) throw new Exception("Duplicate level ID: " + level.id);
            if (string.IsNullOrWhiteSpace(level.displayName)) throw new Exception("Level display name cannot be empty: " + level.id);
            if (!scenePaths.Add(level.scenePath)) throw new Exception("Duplicate level scene: " + level.scenePath);
            RequireScene(level.scenePath, "Level " + level.id, enabledScenes);
        }
    }

    private static void ValidateLevelSelectVisualReferences()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/GameApplication.prefab");
        if (prefab == null) throw new Exception("Missing Assets/Resources/GameApplication.prefab");
        GameInterfaceController ui = prefab.GetComponentInChildren<GameInterfaceController>(true);
        if (ui == null) throw new Exception("GameApplication prefab is missing GameInterfaceController");
        ChunkInteractionHud hud = Get<ChunkInteractionHud>(ui, "chunkInteractionHud");
        if (hud == null || Get<RectTransform>(hud, "pauseButton") == null || Get<TMP_FontAsset>(hud, "countFont") == null)
            throw new Exception("Assign the chunk interaction HUD, its pause button anchor and count font");
        var serializedHud = new SerializedObject(hud);
        ValidateChunkInteractionIcons(serializedHud.FindProperty("defaultIcons"), "Spring");
        SerializedProperty styles = serializedHud.FindProperty("seasonalStyles");
        var requiredSeasons = new HashSet<string> { "Winter", "Summer", "Autumn" };
        var configuredSeasons = new HashSet<string>();
        for (int i = 0; i < styles.arraySize; i++)
        {
            SerializedProperty style = styles.GetArrayElementAtIndex(i);
            string season = style.FindPropertyRelative("scenePrefix").stringValue;
            if (string.IsNullOrEmpty(season) || !configuredSeasons.Add(season))
                throw new Exception($"Missing or duplicate chunk HUD scene prefix: {season}");
            requiredSeasons.Remove(season);
            ValidateChunkInteractionIcons(style.FindPropertyRelative("icons"), season);
            if (style.FindPropertyRelative("freezeRadius").floatValue > 0f
                && style.FindPropertyRelative("freezeFillSprite").objectReferenceValue == null)
                throw new Exception($"Assign the freeze progress Sprite for {season}");
        }
        if (requiredSeasons.Count != 0)
            throw new Exception("Missing chunk HUD seasons: " + string.Join(", ", requiredSeasons));

        if (Get<TMP_FontAsset>(ui, "chunkCollectionFont") == null || Get<TMP_FontAsset>(ui, "levelNumberFont") == null)
            throw new Exception("Assign the chunk collection and level number fonts");
        Sprite[] entrances = Get<Sprite[]>(ui, "levelEntrances");
        if (entrances == null || entrances.Length < 4 || Array.Exists(entrances, sprite => sprite == null)
            || new HashSet<Sprite>(entrances).Count != entrances.Length)
            throw new Exception("Assign at least four distinct map entrance Sprites");
        SpriteRenderer explorer = Get<SpriteRenderer>(ui, "levelExplorer");
        if (explorer == null || explorer.GetComponent<PlayerVisualAnimation>() == null
            || AssetDatabase.GetAssetPath(explorer) != "Assets/Prefab/Player.prefab")
            throw new Exception("Assign the Player prefab's SpriteRenderer with PlayerVisualAnimation for the level select explorer");
        if (GetSpriteField(ui, "levelPlatformArt") == null)
            throw new Exception("Assign a platform Sprite for the level select map");
        string[] fields = { "levelMapBackground" };
        foreach (string field in fields)
        {
            Sprite sprite = GetSpriteField(ui, field);
            string path = AssetDatabase.GetAssetPath(sprite);
            if (!path.StartsWith("Assets/Art/UI/", StringComparison.Ordinal))
                throw new Exception("GameApplication " + field + " must reference a Sprite in Assets/Art/UI: " + path);
        }
    }

    private static void ValidateChunkInteractionIcons(SerializedProperty icons, string label)
    {
        foreach (string field in new[] { "frame", "countFrame", "directionArrow", "transferArrow", "wall" })
        {
            if (icons.FindPropertyRelative(field).objectReferenceValue == null)
                throw new Exception($"Assign chunk interaction HUD Sprite {field} for {label}");
        }
    }

    private static void RequireScene(string path, string label, HashSet<string> enabledScenes)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new Exception(label + " scene path cannot be empty");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            throw new Exception(label + " scene does not exist: " + path);
        if (!enabledScenes.Contains(path))
            throw new Exception(label + " scene is not enabled in Build Settings: " + path);
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (!SessionState.GetBool("Caverns.Validation", false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            Application.runInBackground = true;
            active = true; step = 0; results.Clear(); errors.Clear();
            deadline = EditorApplication.timeSinceStartup + 90;
            readyAt = EditorApplication.timeSinceStartup + 2;
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            RestoreSave();
            SessionState.SetBool("Caverns.Validation", false);
            string path = SessionState.GetString("Caverns.OriginalScene", "");
            if (!string.IsNullOrEmpty(path)) EditorSceneManager.OpenScene(path);
        }
    }

    private static void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            errors.Add(message + "\n" + stack);
    }

    private static void Tick()
    {
        if (!active || EditorApplication.timeSinceStartup < readyAt) return;
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Timed out at step " + step);
            GameFlowController flow = GameFlowController.Instance;
            if (flow == null || flow.State == GameFlowState.Loading) return;
            GameInterfaceController ui = UnityEngine.Object.FindObjectOfType<GameInterfaceController>();
            switch (step)
            {
                case 0:
                    Require(flow.State == GameFlowState.MainMenu, "Main menu bootstraps persistent application");
                    GameObject mainMenu = Get<GameObject>(ui, "mainMenuPanel");
                    TMPro.TMP_Text startPrompt = mainMenu.transform.Find("StartPrompt")?.GetComponent<TMPro.TMP_Text>();
                    Button quit = Get<Button>(ui, "quitButton");
                    GameObject confirmation = Get<GameObject>(ui, "quitConfirmation");
                    Require(startPrompt != null && startPrompt.gameObject.activeInHierarchy && !startPrompt.raycastTarget
                        && quit.gameObject.activeInHierarchy && mainMenu.GetComponentsInChildren<Button>().Length == 1
                        && mainMenu.GetComponentsInChildren<Button>(true).Length == 3
                        && !confirmation.activeSelf, "Main menu contains only the quit controls and keeps confirmation closed");
                    quit.onClick.Invoke();
                    ui.StartGame();
                    Require(confirmation.activeInHierarchy && mainMenu.activeInHierarchy, "Quit requires confirmation and blocks starting");
                    confirmation.transform.Find("Card/CancelButton").GetComponent<Button>().onClick.Invoke();
                    Require(!confirmation.activeSelf && mainMenu.activeInHierarchy, "Cancel returns to the main menu");
                    TestSaveNormalization(flow);
                    ui.StartGame(); step = 10; break;
                case 10:
                    Require(flow.State == GameFlowState.LevelSelect && SceneManager.GetActiveScene().path == flow.Configuration.LevelSelectScenePath
                        && Get<GameObject>(ui, "levelSelectPanel").activeSelf
                        && !Get<GameObject>(ui, "mainMenuPanel").activeSelf, "Start loads the independent level select scene");
                    Transform levelPanel = Get<GameObject>(ui, "levelSelectPanel").transform;
                    Transform cavern = levelPanel.Find("TierMap");
                    Require(cavern != null && cavern.Find("Route/Explorer") != null
                        && cavern.Find("Route/Door_00") != null, "Level selection builds the continuous route");
                    Require(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == null,
                        "Opening level selection leaves keyboard focus on the explorer");
                    object map = Get<object>(ui, "levelSelectMap");
                    TestLevelSelectVisuals(ui, flow, cavern, map);
                    Click(ui, "LevelSelectPanel/BackButton"); step = 11; break;
                case 11:
                    Require(flow.State == GameFlowState.MainMenu && SceneManager.GetActiveScene().path == flow.Configuration.MainMenuScenePath
                        && Get<GameObject>(ui, "mainMenuPanel").activeSelf && !Get<GameObject>(ui, "levelSelectPanel").activeSelf,
                        "The map's back button loads the main menu scene");
                    ui.StartGame(); step = 12; break;
                case 12:
                    Require(flow.State == GameFlowState.LevelSelect, "Start can reopen the level select scene");
                    object reopenedMap = Get<object>(ui, "levelSelectMap");
                    GetMethod(reopenedMap, "TryEnter").Invoke(reopenedMap, null);
                    Require(Get<int>(reopenedMap, "entering") == 0, "An unlocked map door accepts entry");
                    step = 1; break;
                case 1:
                    if (flow.State == GameFlowState.LevelSelect) return;
                    if (flow.State == GameFlowState.Story)
                    {
                        if (Get<GameObject>(ui, "storyOverlay") == null) return;
                        if (!flow.BlocksGameplayInput || Time.timeScale != 0f
                            || flow.SaveStore.HasSeenEntryDialogue(flow.CurrentLevel.id))
                            throw new Exception("Entry dialogue must pause gameplay and remain unread until it finishes");
                        typeof(GameInterfaceController).GetField("storyAdvanceRequested", BindingFlags.Instance | BindingFlags.NonPublic)
                            .SetValue(ui, true);
                        break;
                    }
                    Require(flow.State == GameFlowState.Playing && flow.CurrentLevel == flow.Configuration.Levels[0],
                        "The first unlocked level loads from level selection");
                    GameSaveStore entrySave = new GameSaveStore(flow.Configuration);
                    Require(entrySave.Data.lastLevelId == flow.CurrentLevel.id,
                        "Successfully entering a level saves its ID");
                    if (flow.CurrentLevel.entryDialogue?.Any(line => line != null && !string.IsNullOrWhiteSpace(line.text)) == true)
                        Require(entrySave.HasSeenEntryDialogue(flow.CurrentLevel.id), "Finishing entry dialogue saves it as read");
                    Require(UnityEngine.Object.FindObjectsOfType<GameFlowController>().Length == 1, "Only one persistent application exists");
                    Require(UnityEngine.Object.FindObjectsOfType<UnityEngine.EventSystems.EventSystem>().Length == 1, "Only one active event system exists");
                    Transform hud = Get<GameObject>(ui, "hudPanel").transform;
                    Require(hud.Find("PauseButton") != null && hud.GetComponent<ChunkInteractionHud>() != null,
                        "Gameplay HUD contains the pause button and chunk interaction display");
                    GetMethod(flow, "OpenChunkCollection").Invoke(flow, null);
                    Require(flow.State == GameFlowState.BrowsingChunks
                        && Get<ChunkCollectionPanel>(ui, "chunkCollectionPanel").gameObject.activeInHierarchy
                        && Mathf.Approximately(Time.timeScale, 0f), "Chunk collection opens with the compact HUD");
                    GetMethod(flow, "CloseChunkCollection").Invoke(flow, null);
                    Require(flow.State == GameFlowState.Playing && Mathf.Approximately(Time.timeScale, 1f),
                        "Closing the chunk collection resumes gameplay");
                    initialPosition = UnityEngine.Object.FindObjectOfType<PlayerMovement>().transform.position;
                    flow.PauseGame();
                    Require(flow.State == GameFlowState.Paused && Time.timeScale == 0, "Pause freezes gameplay");
                    Require(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject
                        == ui.transform.Find("PausePanel/ResumeButton").gameObject, "Pause focuses Resume");
                    Click(ui, "PausePanel/SettingsButton");
                    Require(Get<GameObject>(ui, "settingsPanel").activeSelf, "Settings opens via its controller");
                    Require(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == Get<Slider>(ui, "masterSlider").gameObject,
                        "Settings focus the master volume slider");
                    Get<Slider>(ui, "masterSlider").value = 0.4f;
                    Get<Slider>(ui, "musicSlider").value = 0.3f;
                    Get<Slider>(ui, "soundSlider").value = 0.2f;
                    ui.Back();
                    GameSaveStore loaded = new GameSaveStore(flow.Configuration);
                    Require(Mathf.Approximately(loaded.Data.masterVolume, 0.4f)
                        && Mathf.Approximately(loaded.Data.musicVolume, 0.3f)
                        && Mathf.Approximately(loaded.Data.soundVolume, 0.2f), "Volume sliders persist and reload");
                    Require(flow.State == GameFlowState.Paused && Time.timeScale == 0, "Settings return preserves pause");
                    flow.ResumeGame();
                    Require(flow.State == GameFlowState.Playing && Time.timeScale == 1, "Resume restores gameplay");
                    TestInteractionPause(flow);
                    UnityEngine.Object.FindObjectOfType<PlayerMovement>().transform.position = new Vector3(99, 99, 0);
                    FallBoundary fallBoundary = UnityEngine.Object.FindObjectOfType<FallBoundary>();
                    Require(fallBoundary != null, "The level contains a fall boundary");
                    GetMethod(fallBoundary, "OnTriggerEnter2D").Invoke(fallBoundary, new object[] { FindPlayerCollider() });
                    Require(flow.State == GameFlowState.Loading && Time.timeScale == 0
                        && !Get<GameObject>(ui, "resultPanel").activeSelf, "Falling reloads the level directly");
                    flow.CompleteLevel();
                    Require(!flow.SaveStore.IsCompleted(flow.CurrentLevel.id), "Reloading cannot record completion");
                    step++; break;
                case 2:
                    Require(flow.State == GameFlowState.Playing, "Falling reloads the level");
                    Require(Vector3.Distance(UnityEngine.Object.FindObjectOfType<PlayerMovement>().transform.position, initialPosition) < 3,
                        "Reload restores player spawn instead of retaining modified transform");
                    TriggerFlow(LevelFlowTriggerAction.CompleteLevel);
                    flow.CompleteLevel();
                    Require(flow.State == GameFlowState.Completed && flow.SaveStore.IsCompleted(flow.CurrentLevel.id), "Completion is idempotent and saves progress");
                    bool hasNextLevel = flow.HasNextLevel();
                    Require(Get<Button>(ui, "nextLevelButton").gameObject.activeSelf == hasNextLevel,
                        "Completion shows the next-level button when a next level exists");
                    GameObject focusedButton = Get<Button>(ui, hasNextLevel ? "nextLevelButton" : "retryButton").gameObject;
                    Require(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject
                        == focusedButton, "Completion focuses the next available action");
                    Require(ui.transform.Find("ResultPanel/MenuButton/Label").GetComponent<TMPro.TMP_Text>().text == "选关界面",
                        "Completion uses the level select label");
                    Click(ui, "ResultPanel/MenuButton"); step++; break;
                case 3:
                    Require(flow.State == GameFlowState.LevelSelect && SceneManager.GetActiveScene().path == flow.Configuration.LevelSelectScenePath
                        && Get<GameObject>(ui, "levelSelectPanel").activeSelf, "Completion loads the level select scene directly");
                    Require(!Get<GameObject>(ui, "mainMenuPanel").activeSelf,
                        "Completion skips the main menu panel");
                    ui.Back(); step = 13; break;
                case 13:
                    Require(flow.State == GameFlowState.MainMenu, "Back from level selection restores the main menu");
                    Require(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject
                        == null, "Main menu leaves keyboard focus clear");
                    Require(Mathf.Approximately(flow.AudioPlayer.MasterVolume, 0.4f), "Audio settings survive scene changes");
                    TestAudio(flow);
                    Require(errors.Count == 0, "No runtime errors during flow validation");
                    Finish(null); break;
            }
            readyAt = EditorApplication.timeSinceStartup + 0.3;
        }
        catch (Exception exception)
        {
            Finish(exception);
        }
    }

    private static void TestInteractionPause(GameFlowController flow)
    {
        PlayerChunkInteraction interaction = UnityEngine.Object.FindObjectOfType<PlayerChunkInteraction>();
        MethodInfo enter = typeof(PlayerChunkInteraction).GetMethod("TryEnterInteractionState", BindingFlags.Instance | BindingFlags.NonPublic);
        PlayerMovement player = UnityEngine.Object.FindObjectOfType<PlayerMovement>();
        bool wasFrozen = player.IsFrozen;
        FieldInfo facing = typeof(PlayerMovement).GetField("facingDirection", BindingFlags.Instance | BindingFlags.NonPublic);
        foreach (PlayerFacingDirection direction in Enum.GetValues(typeof(PlayerFacingDirection)))
        {
            facing.SetValue(player, direction);
            enter.Invoke(interaction, new object[] { flow });
            if (interaction.CurrentState != PlayerChunkInteractionState.Normal) break;
        }
        if (interaction.CurrentState == PlayerChunkInteractionState.Normal)
        {
            player.SetFrozen(true);
            enter.Invoke(interaction, new object[] { flow });
        }
        Require(interaction.CurrentState != PlayerChunkInteractionState.Normal, "Existing scene can enter chunk operation");
        flow.PauseGame(); flow.ResumeGame();
        Require(Time.timeScale == 0 && interaction.CurrentState != PlayerChunkInteractionState.Normal,
            "Pause/resume retains chunk operation pause");
        interaction.CancelCurrentInteraction();
        player.SetFrozen(wasFrozen);
        Require(Time.timeScale == 1, "Cancelling chunk operation restores time");
    }

    private static void TestSaveNormalization(GameFlowController flow)
    {
        string validId = flow.Configuration.Levels[0].id;
        var data = new GameSaveData
        {
            lastLevelId = "removed-level",
            unlockedLevelIds = new List<string> { "removed-level", validId, validId },
            completedLevelIds = new List<string> { "removed-level", validId, validId },
            masterVolume = 2f,
            musicVolume = -1f,
            soundVolume = 0.5f
        };
        PlayerPrefs.SetString(GameSaveStore.SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();

        GameSaveStore normalized = new GameSaveStore(flow.Configuration);
        GameSaveStore reloaded = new GameSaveStore(flow.Configuration);
        var unlocked = new List<string> { validId };
        if (flow.Configuration.Levels.Count > 1) unlocked.Add(flow.Configuration.Levels[1].id);
        Require(string.IsNullOrEmpty(normalized.Data.lastLevelId)
            && normalized.Data.unlockedLevelIds.SequenceEqual(unlocked)
            && normalized.Data.completedLevelIds.Count == 1 && normalized.IsCompleted(validId)
            && reloaded.Data.unlockedLevelIds.SequenceEqual(unlocked) && reloaded.Data.completedLevelIds.Count == 1
            && Mathf.Approximately(reloaded.Data.masterVolume, 1f)
            && Mathf.Approximately(reloaded.Data.musicVolume, 0f)
            && Mathf.Approximately(reloaded.Data.soundVolume, 0.5f),
            "Outdated save data is normalized and persisted");
        flow.SaveStore.Save();
    }

    private static void TestAudio(GameFlowController flow)
    {
        AudioClip clip = AudioClip.Create("ValidationTone", 4410, 1, 44100, false);
        flow.AudioPlayer.PlayMusic(clip);
        flow.AudioPlayer.PlayMusic(clip);
        Require(flow.AudioPlayer.CurrentMusic == clip, "Music player accepts clips without duplicate playback setup");
        AudioSource music = Get<AudioSource>(flow.AudioPlayer, "musicSource");
        AudioSource sound = Get<AudioSource>(flow.AudioPlayer, "soundSource");
        Require(Mathf.Approximately(music.volume, 0.12f) && Mathf.Approximately(sound.volume, 0.08f),
            "Master volume multiplies independent music and sound levels");
        flow.AudioPlayer.PlaySound(clip);
        flow.AudioPlayer.PauseMusic();
        Require(flow.AudioPlayer.IsMusicPaused && flow.AudioPlayer.CurrentMusic == clip,
            "Music pause preserves the current clip");
        flow.AudioPlayer.ResumeMusic();
        Require(!flow.AudioPlayer.IsMusicPaused && music.loop,
            "Music resumes with looping enabled");
        flow.AudioPlayer.StopMusic();
        Require(flow.AudioPlayer.CurrentMusic == null && !music.isPlaying,
            "Music stop clears the current clip");
        flow.AudioPlayer.PlayMusic(clip, 0.5f);
        flow.AudioPlayer.StopMusic();
        Require(flow.AudioPlayer.CurrentMusic == null && Mathf.Approximately(music.volume, 0.12f),
            "Immediate stop cancels a pending fade and restores channel gain");
        UnityEngine.Object.Destroy(clip);
    }

    private static void TestLevelSelectVisuals(GameInterfaceController ui, GameFlowController flow,
        Transform cavern, object map)
    {
        Transform route = cavern.Find("Route");
        Image explorerSprite = route.Find("Explorer/Sprite").GetComponent<Image>();
        PlayerVisualAnimation animation = Get<SpriteRenderer>(ui, "levelExplorer").GetComponent<PlayerVisualAnimation>();
        Sprite idleSprite = (Sprite)new SerializedObject(animation).FindProperty("idle.Sprite").objectReferenceValue;
        Require(cavern.parent.Find("Backdrop").GetComponent<Image>().sprite == GetSpriteField(ui, "levelMapBackground")
            && route.Find("RockTier_1").GetComponent<Image>().sprite == GetSpriteField(ui, "levelPlatformArt")
            && explorerSprite.sprite == idleSprite,
            "Map uses illustrated ledges and the Player prefab's idle sprite");
        Require(cavern.GetComponent<Image>() == null && cavern.GetComponentInChildren<RectMask2D>() == null
            && route.GetComponentsInChildren<RawImage>().Length == 0, "Map has no inset frame, clipping panel, or tier backdrop");
        Require(cavern.Find("Page") == null && cavern.Find("NextPage") == null && cavern.Find("PreviousPage") == null,
            "Continuous map has no paging controls");
        const int doorsPerRow = 4;
        Image[] doors = Get<Image[]>(map, "doors");
        Require(doors.Length == flow.Configuration.Levels.Count, "Every configured level has one entrance");
        var boardRect = (RectTransform)cavern;
        var viewportRect = (RectTransform)cavern.parent;
        Require(Mathf.Abs(boardRect.rect.width * boardRect.localScale.x - viewportRect.rect.width) < 0.01f,
            "The platform group fills the viewport horizontally");
        int tierCount = (doors.Length + doorsPerRow - 1) / doorsPerRow;
        for (int i = 0; i + 2 < tierCount; i++)
        {
            var upper = (RectTransform)route.Find("RockTier_" + (i + 1));
            var lower = (RectTransform)route.Find("RockTier_" + (i + 2));
            float overlap = Mathf.Min(upper.anchoredPosition.x + upper.rect.width, lower.anchoredPosition.x + lower.rect.width)
                - Mathf.Max(upper.anchoredPosition.x, lower.anchoredPosition.x);
            Require(Mathf.Approximately(overlap, 210f), "Adjacent alternating ledges share a six-tile overlap");
        }
        bool canScroll = Get<float>(map, "initialTop") - Get<float>(map, "bottom") > boardRect.rect.height;
        for (int i = 0; i < doors.Length; i++)
            for (int j = Mathf.Max(0, i - 3); j < i; j++)
                if (doors[i].sprite == doors[j].sprite) throw new Exception("Repeated entrance within four doors");
        MethodInfo move = GetMethod(map, "Move");
        MethodInfo enter = GetMethod(map, "TryEnter");
        var player = (RectTransform)route.Find("Explorer");
        Require(Get<int>(map, "floor") == 0 && Get<int>(map, "nearby") == 0
            && Mathf.Approximately(Get<float>(map, "cameraOffset"), 0f), "Opening level selection without a saved level starts at door 00");
        MethodInfo reset = GetMethod(map, "ResetToDoor");
        object[] firstDoor = { 0 };
        MethodInfo drop = GetMethod(map, "TryDropThrough");
        move.Invoke(map, new object[] { 1f, 0.1f });
        Sprite firstRunFrame = explorerSprite.sprite;
        move.Invoke(map, new object[] { 1f, 0.1f });
        Require(firstRunFrame != idleSprite && explorerSprite.sprite != firstRunFrame, "Movement advances the run animation");
        reset.Invoke(map, firstDoor);

        var firstLedge = (RectTransform)route.Find("RockTier_1");
        var nextLedge = (RectTransform)route.Find("RockTier_2");
        float overlapCenter = (firstLedge.rect.width + nextLedge.anchoredPosition.x) * 0.5f;
        for (int frame = 0; frame < 360 && player.anchoredPosition.x < overlapCenter; frame++)
            move.Invoke(map, new object[] { 1f, 1f / 60f });
        Require((bool)drop.Invoke(map, null), "The first ledge allows dropping through");
        move.Invoke(map, new object[] { 0f, 1f / 60f });
        Require(Get<int>(map, "floor") < 0 && !(bool)drop.Invoke(map, null), "Dropping becomes airborne");
        for (int frame = 0; frame < 120 && Get<int>(map, "floor") < 0; frame++)
            move.Invoke(map, new object[] { 0f, 1f / 60f });
        Require(Get<int>(map, "floor") == 1, "The next ledge catches the explorer after dropping");
        reset.Invoke(map, firstDoor);

        MethodInfo jump = GetMethod(map, "TryJump");
        float groundY = player.anchoredPosition.y;
        jump.Invoke(map, null);
        move.Invoke(map, new object[] { 0f, 1f / 60f });
        Require(Get<int>(map, "floor") < 0 && player.anchoredPosition.y > groundY && explorerSprite.sprite != idleSprite,
            "The explorer jumps from the first ledge with a jump sprite");
        float airborneSpeed = Get<float>(map, "fallSpeed");
        jump.Invoke(map, null);
        Require(Mathf.Approximately(Get<float>(map, "fallSpeed"), airborneSpeed),
            "The explorer can only jump from the ground");
        for (int frame = 0; frame < 120 && Get<int>(map, "floor") < 0; frame++)
            move.Invoke(map, new object[] { 0f, 1f / 60f });
        Require(Get<int>(map, "floor") == 0 && Get<int>(map, "nearby") == 0
            && Mathf.Approximately(player.anchoredPosition.y, groundY), "The explorer lands at door 00");
        for (int i = 0; i < doors.Length; i++)
        {
            int row = i / doorsPerRow;
            if (Get<int>(map, "floor") != row)
            {
                float fromY = player.anchoredPosition.y;
                float dropDirection = row % 2 == 0 ? -1f : 1f;
                bool airborne = false;
                for (int frame = 0; frame < 360 && Get<int>(map, "floor") != row; frame++)
                {
                    move.Invoke(map, new object[] { dropDirection, 1f / 60f });
                    if (Get<int>(map, "floor") >= 0) continue;
                    airborne = true;
                    enter.Invoke(map, null);
                    if (Get<int>(map, "entering") >= 0) throw new Exception("Entered a door in midair");
                }
                Require(airborne && Get<int>(map, "floor") == row && player.anchoredPosition.y < fromY,
                    "Walking off the open end drops onto tier " + (row + 1));
            }
            float doorX = doors[i].rectTransform.anchoredPosition.x;
            for (int frame = 0; frame < 360 && Get<int>(map, "nearby") != i; frame++)
            {
                float direction = Mathf.Sign(doorX - player.anchoredPosition.x);
                move.Invoke(map, new object[] { direction, 1f / 60f });
            }
            GameLevelDefinition level = flow.Configuration.Levels[i];
            TMP_Text label = doors[i].transform.Find("Number").GetComponent<TMP_Text>();
            bool unlocked = !level.isPlaceholder && flow.SaveStore.IsUnlocked(level.id);
            Require(Get<int>(map, "nearby") == i && Get<int>(map, "floor") == row
                && label.text == level.displayName && label.gameObject.activeSelf == unlocked,
                "Walking reaches the matching door with its label visibility based on unlock state: " + level.displayName);
            if (!unlocked)
            {
                enter.Invoke(map, null);
                if (Get<int>(map, "entering") >= 0) throw new Exception("Locked door accepted entry");
            }
        }
        int lastTier = (doors.Length - 1) / doorsPerRow;
        if (lastTier >= 3)
        {
            float y = player.anchoredPosition.y;
            for (int frame = 0; frame < 300; frame++) move.Invoke(map, new object[] { -1f, 1f / 60f });
            Require(Get<int>(map, "floor") == lastTier && Mathf.Approximately(y, player.anchoredPosition.y)
                && !(bool)drop.Invoke(map, null), "The final ledge catches and retains the explorer");
        }
        reset.Invoke(map, firstDoor);
        Require(Get<int>(map, "floor") == 0 && Get<int>(map, "nearby") == 0
            && Mathf.Approximately(Get<float>(map, "cameraOffset"), 0f), "Reset returns the explorer and camera to door 00");
        string original = flow.SaveStore.Data.lastLevelId;
        int lastDoor = doors.Length - 1;
        string lastLevelId = flow.Configuration.Levels[lastDoor].id;
        flow.SaveStore.Data.lastLevelId = lastLevelId;
        GetMethod(ui, "ShowLevelSelect").Invoke(ui, null);
        Require(Get<int>(map, "nearby") == lastDoor && Get<int>(map, "floor") == lastTier
            && player.anchoredPosition == doors[lastDoor].rectTransform.anchoredPosition,
            "Reopening places the explorer at the saved level's entrance");
        if (canScroll && lastTier >= 4)
            Require(Get<float>(map, "cameraOffset") > 0f, "Reopening scrolls to the saved entrance immediately");
        reset.Invoke(map, firstDoor);
        Require(Get<int>(map, "nearby") == 0 && flow.SaveStore.Data.lastLevelId == lastLevelId,
            "Resetting to door 00 preserves the last visited level");

        flow.SaveStore.Data.lastLevelId = "removed-level";
        GetMethod(ui, "ShowLevelSelect").Invoke(ui, null);
        Require(Get<int>(map, "nearby") == 0 && Get<int>(map, "floor") == 0,
            "Reopening with a missing saved level falls back to door 00");
        flow.SaveStore.Data.lastLevelId = original;
        GetMethod(ui, "ShowLevelSelect").Invoke(ui, null);
    }

    private static void TriggerFlow(LevelFlowTriggerAction action)
    {
        GameObject triggerObject = new GameObject("ValidationLevelFlowTrigger", typeof(BoxCollider2D), typeof(LevelFlowTrigger));
        LevelFlowTrigger trigger = triggerObject.GetComponent<LevelFlowTrigger>();
        typeof(LevelFlowTrigger).GetField("action", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(trigger, action);
        GetMethod(trigger, "OnTriggerEnter2D").Invoke(trigger, new object[] { FindPlayerCollider() });
        UnityEngine.Object.Destroy(triggerObject);
    }

    private static Collider2D FindPlayerCollider()
    {
        foreach (Collider2D candidate in UnityEngine.Object.FindObjectOfType<PlayerMovement>().GetComponentsInChildren<Collider2D>())
        {
            if (!candidate.isTrigger) return candidate;
        }

        throw new Exception("Player physical collider was not found");
    }

    private static T Get<T>(object target, string name)
    {
        return (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }

    private static MethodInfo GetMethod(object target, string name)
    {
        MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
        if (method == null) throw new Exception(target.GetType().Name + " is missing method " + name);
        return method;
    }

    private static Sprite GetSpriteField(object target, string name)
    {
        Sprite sprite = Get<Sprite>(target, name);
        if (sprite == null) throw new Exception(target.GetType().Name + "." + name + " is not assigned");
        return sprite;
    }

    private static void Click(GameInterfaceController ui, string path)
    {
        ui.transform.Find(path).GetComponent<Button>().onClick.Invoke();
    }

    private static void Require(bool condition, string text)
    {
        if (!condition) throw new Exception(text);
        results.Add("PASS " + text);
    }

    private static void Finish(Exception exception)
    {
        active = false;
        EditorApplication.update -= Tick;
        Application.logMessageReceived -= OnLog;
        string report = string.Join("\n", results) + "\n" + string.Join("\n", errors)
            + (exception == null ? "\nSUCCESS" : "\nFAIL " + exception);
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/GameFlowValidation.txt", report);
        if (exception == null) Debug.Log("Game flow validation passed: " + results.Count + " checks.");
        else Debug.LogError(report);
        EditorApplication.isPlaying = false;
    }

    private static void RestoreSave()
    {
        if (SessionState.GetBool("Caverns.HadSave", false))
            PlayerPrefs.SetString(GameSaveStore.SaveKey, SessionState.GetString("Caverns.OldSave", ""));
        else PlayerPrefs.DeleteKey(GameSaveStore.SaveKey);
        PlayerPrefs.Save();
    }
}
