using System;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class SeasonalCeiling : MonoBehaviour
{
    [Serializable]
    private struct SeasonalArtwork
    {
        public string scenePrefix;
        public Sprite sprite;
    }

    [SerializeField] private SeasonalArtwork[] styles = Array.Empty<SeasonalArtwork>();
    [SerializeField, Range(0f, 0.35f)] private float viewportHeight = 0.16f;

    private Image ceiling;

    internal void Bind(string seasonalArtKey)
    {
        Sprite sprite = FindArtwork(seasonalArtKey);
        if (sprite == null)
        {
            if (ceiling != null) ceiling.gameObject.SetActive(false);
            return;
        }

        if (ceiling == null)
        {
            ceiling = new GameObject("CeilingForeground", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            RectTransform rect = ceiling.rectTransform;
            rect.SetParent(transform, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = new Vector2(0f, 1f - viewportHeight);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            ceiling.raycastTarget = false;
        }

        ceiling.sprite = sprite;
        ceiling.gameObject.SetActive(true);
    }

    private Sprite FindArtwork(string seasonalArtKey)
    {
        if (string.IsNullOrEmpty(seasonalArtKey)) return null;

        foreach (SeasonalArtwork style in styles)
        {
            if (!string.IsNullOrEmpty(style.scenePrefix) && seasonalArtKey.StartsWith(style.scenePrefix, StringComparison.Ordinal))
                return style.sprite;
        }
        return null;
    }
}
