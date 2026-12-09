using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
public sealed class WinterLighting : MonoBehaviour
{
    private const int BackgroundCookieResolution = 128;
    private static readonly int CellFalloffId = Shader.PropertyToID("_WinterCellFalloff");

    [SerializeField] private LevelManager levelManager;
    [SerializeField] private Light2D cellLightPrefab;
    [SerializeField] private Light2D backgroundLightPrefab;
    [SerializeField, Range(0f, 1f)] private float ambientLightMultiplier = 0.25f;
    [SerializeField, Min(0f)] private float foregroundSideFalloff = 0.4f;
    [SerializeField, Min(1f)] private float foregroundBottomWidth = 1.8f;
    [SerializeField, Range(0f, 1f)] private float foregroundBottomFadeBias = 0.4f;
    [SerializeField, Min(0f)] private float backgroundSideFalloff = 0.4f;
    [SerializeField, Range(0f, 1f)] private float backgroundSideFadeBias = 0.4f;
    [SerializeField, Min(0f)] private float bottomFalloff = 0.6f;

    private readonly List<(Light2D Scene, Light2D Background)> cellLights =
        new List<(Light2D Scene, Light2D Background)>();
    private Sprite backgroundLightCookie;
    private Vector2 backgroundLightSize;
    private Light2D ambientLight;
    private float originalAmbientIntensity;

    private void OnEnable()
    {
        if (levelManager == null || cellLightPrefab == null || backgroundLightPrefab == null)
        {
            Debug.LogError("WinterLighting requires the LevelManager and both light prefabs.", this);
            enabled = false;
            return;
        }

        levelManager.ChunkLayoutChanged += RefreshLights;
        RefreshLights();
    }

    private void OnDisable()
    {
        if (levelManager != null)
        {
            levelManager.ChunkLayoutChanged -= RefreshLights;
        }

        ClearLights();
    }

    private void OnDestroy()
    {
        if (backgroundLightCookie != null)
        {
            Destroy(backgroundLightCookie.texture);
            Destroy(backgroundLightCookie);
        }
    }

    private void RefreshLights()
    {
        WeatherGrid weather = levelManager.Weather;
        if (!weather.HasFreezingChunk)
        {
            ClearLights();
            return;
        }

        float bottomHalfWidth = foregroundBottomWidth * 0.5f;
        Shader.SetGlobalVector(CellFalloffId,
            new Vector4(bottomHalfWidth, bottomFalloff, foregroundBottomFadeBias, foregroundSideFalloff));
        float meshFalloff = Mathf.Max(foregroundSideFalloff, bottomHalfWidth - 0.5f + bottomFalloff);

        if (backgroundLightCookie == null)
        {
            CreateBackgroundLightCookie();
        }

        if (ambientLight == null)
        {
            foreach (Light2D light in FindObjectsOfType<Light2D>())
            {
                if (light.lightType == Light2D.LightType.Global && light.gameObject.scene == gameObject.scene)
                {
                    ambientLight = light;
                    originalAmbientIntensity = light.intensity;
                    light.intensity *= ambientLightMultiplier;
                    break;
                }
            }
        }

        int activeCount = 0;
        foreach (var (cell, direction) in weather.LitChunkDirections)
        {
            if (activeCount == cellLights.Count)
            {
                Light2D backgroundLight = Instantiate(backgroundLightPrefab, transform);
                backgroundLight.lightCookieSprite = backgroundLightCookie;
                backgroundLight.transform.localScale = new Vector3(backgroundLightSize.x, backgroundLightSize.y, 1f);
                cellLights.Add((Instantiate(cellLightPrefab, transform), backgroundLight));
            }

            var (sceneLight, background) = cellLights[activeCount++];
            sceneLight.shapeLightFalloffSize = meshFalloff;
            Vector3 center = new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
            Quaternion rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.down, direction));
            sceneLight.transform.SetPositionAndRotation(center, rotation);
            background.transform.SetPositionAndRotation(center, rotation);
            sceneLight.gameObject.SetActive(true);
            background.gameObject.SetActive(true);
        }

        DisableUnusedLights(activeCount);
    }

    private void CreateBackgroundLightCookie()
    {
        backgroundLightSize = new Vector2(1f + 2f * backgroundSideFalloff, 1f + bottomFalloff);
        Vector2 pivot = new Vector2(0.5f, 1f - 0.5f / backgroundLightSize.y);
        float sideWidth = Mathf.Max(backgroundSideFalloff, 0.0001f);
        float bottomWidth = Mathf.Max(bottomFalloff, 0.0001f);
        int resolution = BackgroundCookieResolution;
        var pixels = new Color32[resolution * resolution];

        for (int y = 0; y < resolution; y++)
        {
            float localY = ((y + 0.5f) / resolution - pivot.y) * backgroundLightSize.y;
            float down = Mathf.Max(-localY - 0.5f, 0f) / bottomWidth;

            for (int x = 0; x < resolution; x++)
            {
                float localX = ((x + 0.5f) / resolution - pivot.x) * backgroundLightSize.x;
                float side = Mathf.Max(Mathf.Abs(localX) - 0.5f, 0f) / sideWidth;
                side += backgroundSideFadeBias * side * (1f - side);
                float fade = Mathf.SmoothStep(0f, 1f, new Vector2(side, down).magnitude);
                pixels[y * resolution + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt((1f - fade) * 255f));
            }
        }

        var cookie = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false, true)
        {
            name = "Winter Background Light Cookie",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        cookie.SetPixels32(pixels);
        cookie.Apply(false, true);
        backgroundLightCookie = Sprite.Create(cookie, new Rect(0f, 0f, resolution, resolution),
            pivot, resolution, 0, SpriteMeshType.FullRect);
    }

    private void ClearLights()
    {
        DisableUnusedLights(0);
        RestoreAmbientLight();
        Shader.SetGlobalVector(CellFalloffId, Vector4.zero);
    }

    private void DisableUnusedLights(int activeCount)
    {
        for (int i = activeCount; i < cellLights.Count; i++)
        {
            cellLights[i].Scene.gameObject.SetActive(false);
            cellLights[i].Background.gameObject.SetActive(false);
        }
    }

    private void RestoreAmbientLight()
    {
        if (ambientLight != null)
        {
            ambientLight.intensity = originalAmbientIntensity;
            ambientLight = null;
        }
    }
}
