using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

[TestFixture, NonParallelizable]
public sealed class GameLogicTests
{
    private GameConfiguration config;
    private GameLevelDefinition first, last;

    [SetUp]
    public void Setup()
    {
        PlayerPrefs.Input = null;
        PlayerPrefs.Writes = 0;
        config = new();
        first = new() { id = "a", scenePath = "Assets/Scenes/Spring1.unity" };
        last = new() { id = "b", scenePath = "Assets/Scenes/Final.unity", seasonalArtOverride = "Winter" };
        var levels = (List<GameLevelDefinition>)config.Levels;
        levels.AddRange(new[] { first, new GameLevelDefinition { id = "gap", isPlaceholder = true }, last });
    }

    [TestCase(0, 0,-1, 1,0)]
    [TestCase(0, 0, 1,-1,0)]
    [TestCase(0, 1, 0, 0,-1)]
    [TestCase(0,-1, 0, 0,1)]
    [TestCase(1, 0,-1,-1,0)]
    [TestCase(1, 0, 1, 1,0)]
    [TestCase(1, 1, 0, 0,1)]
    [TestCase(1,-1, 0, 0,-1)]
    [TestCase(2, 0,-1, 1,0)]
    [TestCase(3, 0,-1,-1,0)]
    public void MirrorTurnsRay(int turn, int x, int y, int dx, int dy)
    {
        var mirror = new WinterMirror();
        mirror.transform.Turn = turn;
        var reflected = mirror.Reflect(new(x,y));
        Assert.That(reflected, Is.EqualTo(new Vector2Int(dx,dy)));
        Assert.That(mirror.Reflect(new(-dx,-dy)), Is.EqualTo(new Vector2Int(-x,-y)));
    }

    [Test] public void Lookup()
    {
        Assert.That(config.FindLevel("a"), Is.SameAs(first));
        Assert.That(config.FindScene(last.scenePath), Is.SameAs(last));
        Assert.That(config.FindLevel("unknown"), Is.Null);
    }
    [Test] public void NextSkipsPlaceholder() => Assert.That(config.FindNextPlayableLevel(first), Is.SameAs(last));
    [Test] public void EndStops() => Assert.That(config.FindNextPlayableLevel(last), Is.Null);
    [Test] public void UnknownStops() => Assert.That(config.FindNextPlayableLevel(new()), Is.Null);
    [Test] public void ArtFallback() => Assert.That(config.GetSeasonalArtKey(first.scenePath), Is.EqualTo("Spring1"));
    [Test] public void ArtOverride() => Assert.That(config.GetSeasonalArtKey(last.scenePath), Is.EqualTo("Winter"));
    [Test] public void MissingBackdrop()
    {
        Assert.That(config.FindWorldBackdrop(first.scenePath, out var light, out var color), Is.Null);
        Assert.That(light, Is.Zero);
        Assert.That(color, Is.EqualTo(Vector2.zero));
    }
    [Test] public void FreshSave()
    {
        var store = new GameSaveStore(config);
        Assert.That(store.Data.unlockedLevelIds, Is.EqualTo(new[]{"a"}));
        Assert.That(PlayerPrefs.Writes, Is.EqualTo(1));
    }
    [Test] public void OldVersionResets()
    {
        PlayerPrefs.Input = new() { version = -1, completedLevelIds = new(){"b"} };
        Assert.That(new GameSaveStore(config).Data.completedLevelIds, Is.Empty);
    }
    [Test] public void RepairIdsAndUnlockSuccessor()
    {
        PlayerPrefs.Input = new() { completedLevelIds = new(){"a","a","old"}, lastLevelId="old",
            seenEntryDialogueLevelIds = new(){"old","b","b"} };
        var store = new GameSaveStore(config);
        Assert.That(store.Data.unlockedLevelIds, Is.EqualTo(new[]{"a","b"}));
        Assert.That(store.Data.completedLevelIds, Is.EqualTo(new[]{"a"}));
        Assert.That(store.Data.seenEntryDialogueLevelIds, Is.EqualTo(new[]{"b"}));
        Assert.That(store.Data.lastLevelId, Is.Null);
    }
    [Test] public void MissingLists()
    {
        PlayerPrefs.Input = new() { unlockedLevelIds=null, completedLevelIds=null, seenEntryDialogueLevelIds=null };
        var store = new GameSaveStore(config);
        Assert.That(store.IsUnlocked("a"), Is.True);
        Assert.That(store.HasSeenEntryDialogue("a"), Is.False);
        Assert.That(store.IsCompleted("a"), Is.False);
    }
    [Test] public void IdempotentEvents()
    {
        var store = new GameSaveStore(config);
        for(int i=0; i<2; i++){store.Unlock("b"); store.Complete("a"); store.MarkEntryDialogueSeen("b");}
        Assert.That(store.Data.unlockedLevelIds, Has.Count.EqualTo(2));
        Assert.That(store.Data.completedLevelIds, Has.Count.EqualTo(1));
        Assert.That(store.Data.seenEntryDialogueLevelIds, Has.Count.EqualTo(1));
    }
    [Test] public void VolumeBounds()
    {
        PlayerPrefs.Input = new() { masterVolume=-2, musicVolume=2, soundVolume=float.NaN };
        var data = new GameSaveStore(config).Data;
        Assert.That(data.masterVolume, Is.Zero);
        Assert.That(data.musicVolume, Is.EqualTo(1f));
        Assert.That(data.soundVolume, Is.EqualTo(.8f));
    }
    [Test] public void ValidSaveIsNotRewritten()
    {
        PlayerPrefs.Input = new() { unlockedLevelIds = new(){"a"}, lastLevelId="a" };
        var store = new GameSaveStore(config);
        Assert.That(PlayerPrefs.Writes, Is.Zero);
        Assert.That(store.Data.lastLevelId, Is.EqualTo("a"));
    }

    [TestCase(1,0)]
    [TestCase(2,0)]
    [TestCase(3,0)]
    [TestCase(4,1)]
    [TestCase(5,1)]
    public void UnevenBackdropGroups(int number, int expected)
    {
        var levels = (List<GameLevelDefinition>)config.Levels;
        for (int i=2; i<=5; i++)
            levels.Add(new() { id="spring"+i, scenePath=$"Assets/Scenes/Spring{i}.unity" });
        var field = typeof(GameConfiguration).GetField("seasonalWorldBackdrops",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var type = field.FieldType.GetElementType();
        var group = System.Activator.CreateInstance(type, true);
        Sprite[] sprites = { new(), new() };
        type.GetField("scenePrefix").SetValue(group, "Spring");
        type.GetField("sprites").SetValue(group, sprites);
        var groups = System.Array.CreateInstance(type, 1);
        groups.SetValue(group, 0);
        field.SetValue(config, groups);
        Assert.That(config.FindWorldBackdrop($"Assets/Scenes/Spring{number}.unity", out _, out _),
            Is.SameAs(sprites[expected]));
        Assert.That(config.FindWorldBackdrop(last.scenePath, out _, out _), Is.Null);
    }
}
