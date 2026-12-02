using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GameLevelDefinition
{
    public string id;
    public string displayName;
    public string scenePath;
    public Sprite cameraBackground;
    public Material cameraBackgroundMaterial;
    public Sprite chunkBackground;
    [ColorUsage(false)] public Color wallTone = new Color32(48, 48, 50, 255);
    [Range(0f, 1f)] public float wallDetail = 0.7f;
    [Range(0.01f, 0.3f)] public float wallEdgeWidth = 0.12f;
    public AudioClip music;
}

[CreateAssetMenu(menuName = "Shattered Caverns/Game Configuration")]
public class GameConfiguration : ScriptableObject
{
    [SerializeField] private string mainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    [SerializeField] private Material chunkWallMaterial;
    [SerializeField] private List<GameLevelDefinition> levels = new List<GameLevelDefinition>();
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip buttonSound;
    [SerializeField] private AudioClip completeSound;
    [SerializeField] private AudioClip failureSound;
    [SerializeField, Min(0f)] private float transitionDuration = 0.25f;
    [SerializeField, Min(0f)] private float musicFadeDuration = 0.5f;

    public string MainMenuScenePath => mainMenuScenePath;
    public Material ChunkWallMaterial => chunkWallMaterial;
    public IReadOnlyList<GameLevelDefinition> Levels => levels;
    public AudioClip MenuMusic => menuMusic;
    public AudioClip ButtonSound => buttonSound;
    public AudioClip CompleteSound => completeSound;
    public AudioClip FailureSound => failureSound;
    public float TransitionDuration => transitionDuration;
    public float MusicFadeDuration => musicFadeDuration;

    public GameLevelDefinition FindLevel(string id)
    {
        return levels.Find(level => level.id == id);
    }

    public GameLevelDefinition FindScene(string path)
    {
        return levels.Find(level => level.scenePath == path);
    }
}
