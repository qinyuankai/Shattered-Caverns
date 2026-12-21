using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class GameLevelDefinition
{
    public string id;
    public string displayName;
    public string scenePath;
    public string seasonalArtOverride;
    public bool isPlaceholder;
    public AudioClip music;
    public LevelDialogueLine[] entryDialogue = Array.Empty<LevelDialogueLine>();
    public LevelStorySlide[] completionStory = Array.Empty<LevelStorySlide>();
}

[Serializable]
public sealed class LevelDialogueLine
{
    public enum SpeakerSide
    {
        Player,
        Shadow
    }

    public SpeakerSide speaker;
    public string speakerName;
    [TextArea] public string text;
}

[Serializable]
public sealed class LevelStorySlide
{
    public Sprite artwork;
    [Min(0.1f)] public float duration = 3f;
}

[CreateAssetMenu(menuName = "Shattered Caverns/Game Configuration")]
public class GameConfiguration : ScriptableObject
{
    [Serializable]
    private sealed class SeasonalWorldBackdrop
    {
        public string scenePrefix;
        public Sprite[] sprites = Array.Empty<Sprite>();
        [Range(0f, 1f)] public float lightingInfluence;
        [Range(-100f, 100f)] public float contrast;
        [Range(-100f, 100f)] public float saturation;

        public bool MatchesScene(string sceneName)
        {
            return !string.IsNullOrEmpty(scenePrefix) && sceneName != null
                && sceneName.StartsWith(scenePrefix, StringComparison.Ordinal);
        }
    }

    [SerializeField, Min(1f)] private float worldBackdropTileSize = 32f;
    [SerializeField] private SeasonalWorldBackdrop[] seasonalWorldBackdrops = Array.Empty<SeasonalWorldBackdrop>();
    [SerializeField] private string mainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    [SerializeField] private string levelSelectScenePath = "Assets/Scenes/LevelSelect.unity";
    [SerializeField] private List<GameLevelDefinition> levels = new List<GameLevelDefinition>();
    [SerializeField] private DialogueView dialoguePrefab;
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip buttonSound;
    [SerializeField] private AudioClip completeSound;
    [SerializeField] private AudioClip runSound;
    [SerializeField] private AudioClip climbSound;
    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip landSound;
    [SerializeField] private AudioClip freezeSound;
    [SerializeField] private AudioClip thawSound;
    [SerializeField] private AudioClip enterChunkInteractionSound;
    [SerializeField] private AudioClip blockedChunkInteractionSound;
    [SerializeField] private AudioClip rotateChunkSound;
    [SerializeField] private AudioClip confirmChunkChangeSound;
    [SerializeField] private AudioClip pickupSound;
    [SerializeField] private AudioClip doorMoveSound;
    [SerializeField] private AudioClip plantGrowthSound;
    [SerializeField] private AudioClip mushroomSound;
    [SerializeField] private AudioClip failureSound;
    [SerializeField] private AudioClip fallRespawnSound;
    [SerializeField] private AudioClip teleportSound;
    [SerializeField, Min(0f)] private float transitionDuration = 0.25f;
    [SerializeField, Min(0f)] private float musicFadeDuration = 0.5f;

    public float WorldBackdropTileSize => worldBackdropTileSize;
    public string MainMenuScenePath => mainMenuScenePath;
    public string LevelSelectScenePath => levelSelectScenePath;
    public IReadOnlyList<GameLevelDefinition> Levels => levels;
    internal DialogueView DialoguePrefab => dialoguePrefab;
    public AudioClip MenuMusic => menuMusic;
    public AudioClip ButtonSound => buttonSound;
    public AudioClip CompleteSound => completeSound;
    internal AudioClip RunSound => runSound;
    internal AudioClip ClimbSound => climbSound;
    internal AudioClip JumpSound => jumpSound;
    internal AudioClip LandSound => landSound;
    internal AudioClip FreezeSound => freezeSound;
    internal AudioClip ThawSound => thawSound;
    internal AudioClip EnterChunkInteractionSound => enterChunkInteractionSound;
    internal AudioClip BlockedChunkInteractionSound => blockedChunkInteractionSound;
    internal AudioClip RotateChunkSound => rotateChunkSound;
    internal AudioClip ConfirmChunkChangeSound => confirmChunkChangeSound;
    internal AudioClip PickupSound => pickupSound;
    internal AudioClip DoorMoveSound => doorMoveSound;
    internal AudioClip PlantGrowthSound => plantGrowthSound;
    internal AudioClip MushroomSound => mushroomSound;
    internal AudioClip FailureSound => failureSound;
    internal AudioClip FallRespawnSound => fallRespawnSound;
    internal AudioClip TeleportSound => teleportSound;
    public float TransitionDuration => transitionDuration;
    public float MusicFadeDuration => musicFadeDuration;

    public string GetSeasonalArtKey(string scenePath)
    {
        string artOverride = FindScene(scenePath)?.seasonalArtOverride;
        return string.IsNullOrEmpty(artOverride) ? Path.GetFileNameWithoutExtension(scenePath) : artOverride;
    }

    public Sprite FindWorldBackdrop(string scenePath, out float lightingInfluence, out Vector2 colorAdjustments)
    {
        string artKey = GetSeasonalArtKey(scenePath);
        SeasonalWorldBackdrop backdrop = Array.Find(seasonalWorldBackdrops, entry =>
            entry != null && entry.MatchesScene(artKey));
        lightingInfluence = backdrop?.lightingInfluence ?? 0f;
        colorAdjustments = backdrop == null ? Vector2.zero : new Vector2(backdrop.contrast, backdrop.saturation);
        if (backdrop?.sprites == null || backdrop.sprites.Length == 0)
        {
            return null;
        }

        int levelIndex = -1;
        int seasonalLevelCount = 0;
        foreach (GameLevelDefinition level in levels)
        {
            if (!backdrop.MatchesScene(Path.GetFileNameWithoutExtension(level?.scenePath)))
            {
                continue;
            }

            if (level.scenePath == scenePath)
            {
                levelIndex = seasonalLevelCount;
            }
            seasonalLevelCount++;
        }

        int backdropCount = backdrop.sprites.Length;
        int levelsPerBackdrop = seasonalLevelCount / backdropCount;
        int extraLevels = seasonalLevelCount % backdropCount;
        int backdropIndex = 0;
        while (backdropIndex < backdropCount - 1)
        {
            int levelsInGroup = levelsPerBackdrop + (backdropIndex < extraLevels ? 1 : 0);
            if (levelIndex < levelsInGroup)
            {
                break;
            }

            levelIndex -= levelsInGroup;
            backdropIndex++;
        }

        return backdrop.sprites[backdropIndex];
    }

    public GameLevelDefinition FindLevel(string id)
    {
        return levels.Find(level => level.id == id);
    }

    internal GameLevelDefinition FindNextPlayableLevel(GameLevelDefinition current)
    {
        int index = levels.IndexOf(current);
        if (index < 0) return null;

        for (int i = index + 1; i < levels.Count; i++)
        {
            if (!levels[i].isPlaceholder) return levels[i];
        }

        return null;
    }

    public GameLevelDefinition FindScene(string path)
    {
        return levels.Find(level => level.scenePath == path);
    }
}
