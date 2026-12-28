using System;

// Only the host APIs used by the linked production sources. No Unity runtime is loaded.
public class DialogueView { }
namespace UnityEngine
{
    public sealed class DisallowMultipleComponent : Attribute { }
    public sealed class SerializeField : Attribute { }
    public sealed class CreateAssetMenuAttribute : Attribute { public string menuName; }
    public sealed class TextAreaAttribute : Attribute { }
    public sealed class MinAttribute : Attribute { public MinAttribute(float min) { } }
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    public class ScriptableObject { }
    public class Sprite { }
    public class AudioClip { }
    public class MonoBehaviour { public Transform transform = new(); }
    public class Transform
    {
        public int Turn;
        public Vector2 TransformVector(Vector3 v) => Turn switch
        {
            0 => new(v.x, v.y), 1 => new(-v.y, v.x),
            2 => new(-v.x, -v.y), 3 => new(v.y, -v.x),
            _ => throw new InvalidOperationException()
        };
    }
    public record struct Vector3(float x, float y);
    public record struct Vector2(float x, float y) { public static Vector2 zero => default; }
    public record struct Vector2Int(int x, int y)
    {
        public static Vector2Int operator *(Vector2Int a, int b) => new(a.x * b, a.y * b);
        public static Vector2Int operator -(Vector2Int a, Vector2Int b) => new(a.x - b.x, a.y - b.y);
    }
    public static class Mathf { public static float Clamp01(float v) => Math.Clamp(v, 0f, 1f); }
    public static class PlayerPrefs
    {
        public static GameSaveData Input;
        public static int Writes;
        public static string GetString(string key, string fallback) => Input == null ? fallback : "memory";
        public static void SetString(string key, string value) { }
        public static void Save() => Writes++;
    }
    public static class JsonUtility
    {
        public static T FromJson<T>(string value) where T : class => PlayerPrefs.Input as T;
        public static string ToJson(object data) => "memory";
    }
}
