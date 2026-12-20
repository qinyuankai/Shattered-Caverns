using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[Serializable]
public class GameSaveData
{
    public int version = 1;
    public string lastLevelId;
    public List<string> unlockedLevelIds = new List<string>();
    public List<string> completedLevelIds = new List<string>();
    public List<string> seenEntryDialogueLevelIds = new List<string>();
    public float masterVolume = 1f;
    public float musicVolume = 0.7f;
    public float soundVolume = 0.8f;
}

public class GameSaveStore
{
    public const string SaveKey = "ShatteredCaverns.Progress.v1";
    public GameSaveData Data { get; private set; }

#if UNITY_EDITOR
    private const string TemporarySaveSessionKey = "ShatteredCaverns.PlayWithTemporarySave";
    private readonly bool useTemporarySave;

    [MenuItem("Tools/Shattered Caverns/Play With Temporary Save")]
    private static void PlayWithTemporarySave()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        SessionState.SetBool(TemporarySaveSessionKey, true);
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Tools/Shattered Caverns/Play With Temporary Save", true)]
    private static bool CanPlayWithTemporarySave() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [InitializeOnLoadMethod]
    private static void RegisterTemporarySaveCleanup()
    {
        EditorApplication.playModeStateChanged += ClearTemporarySaveOnExit;
    }

    private static void ClearTemporarySaveOnExit(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
            SessionState.EraseBool(TemporarySaveSessionKey);
    }
#endif

    public GameSaveStore(GameConfiguration configuration)
    {
#if UNITY_EDITOR
        useTemporarySave = EditorApplication.isPlaying && SessionState.GetBool(TemporarySaveSessionKey, false);
        Data = useTemporarySave ? null : ReadSave();
#else
        Data = ReadSave();
#endif

        bool changed = Data == null || Data.version != 1;
        if (changed)
        {
            Data = new GameSaveData();
        }

        if (Data.unlockedLevelIds == null)
        {
            Data.unlockedLevelIds = new List<string>();
            changed = true;
        }
        if (Data.completedLevelIds == null)
        {
            Data.completedLevelIds = new List<string>();
            changed = true;
        }
        if (Data.seenEntryDialogueLevelIds == null)
        {
            Data.seenEntryDialogueLevelIds = new List<string>();
            changed = true;
        }

        float masterVolume = SanitizeVolume(Data.masterVolume, 1f);
        float musicVolume = SanitizeVolume(Data.musicVolume, 0.7f);
        float soundVolume = SanitizeVolume(Data.soundVolume, 0.8f);
        changed |= masterVolume != Data.masterVolume || musicVolume != Data.musicVolume || soundVolume != Data.soundVolume;
        Data.masterVolume = masterVolume;
        Data.musicVolume = musicVolume;
        Data.soundVolume = soundVolume;
        changed |= NormalizeProgress(configuration);
        if (changed) Save();
    }

    public bool IsUnlocked(string id) => Data.unlockedLevelIds.Contains(id);
    public bool IsCompleted(string id) => Data.completedLevelIds.Contains(id);
    public bool HasSeenEntryDialogue(string id) => Data.seenEntryDialogueLevelIds.Contains(id);

    public void MarkEntryDialogueSeen(string id)
    {
        if (!HasSeenEntryDialogue(id)) Data.seenEntryDialogueLevelIds.Add(id);
    }

    public void Unlock(string id)
    {
        if (!IsUnlocked(id)) Data.unlockedLevelIds.Add(id);
    }

    public void Complete(string id)
    {
        if (!IsCompleted(id)) Data.completedLevelIds.Add(id);
    }

    public void Save()
    {
#if UNITY_EDITOR
        if (useTemporarySave) return;
#endif
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    private static GameSaveData ReadSave()
    {
        try
        {
            return JsonUtility.FromJson<GameSaveData>(PlayerPrefs.GetString(SaveKey, ""));
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static float SanitizeVolume(float value, float fallback)
    {
        return float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp01(value);
    }

    private bool NormalizeProgress(GameConfiguration configuration)
    {
        bool changed = false;
        IReadOnlyList<GameLevelDefinition> levels = configuration.Levels;
        var validIds = new HashSet<string>();
        foreach (GameLevelDefinition level in levels) validIds.Add(level.id);

        changed |= NormalizeIds(Data.unlockedLevelIds, validIds);
        changed |= NormalizeIds(Data.completedLevelIds, validIds);
        changed |= NormalizeIds(Data.seenEntryDialogueLevelIds, validIds);
        GameLevelDefinition previous = null;
        foreach (GameLevelDefinition level in levels)
        {
            if (level.isPlaceholder) continue;

            string id = level.id;
            if (!IsUnlocked(id) && (previous == null || IsCompleted(id) || IsCompleted(previous.id)))
            {
                Unlock(id);
                changed = true;
            }

            previous = level;
        }

        if (!string.IsNullOrEmpty(Data.lastLevelId) && !validIds.Contains(Data.lastLevelId))
        {
            Data.lastLevelId = null;
            changed = true;
        }
        return changed;
    }

    private static bool NormalizeIds(List<string> ids, HashSet<string> validIds)
    {
        bool changed = false;
        var seen = new HashSet<string>();
        for (int i = 0; i < ids.Count;)
        {
            if (validIds.Contains(ids[i]) && seen.Add(ids[i]))
            {
                i++;
                continue;
            }
            ids.RemoveAt(i);
            changed = true;
        }
        return changed;
    }
}
