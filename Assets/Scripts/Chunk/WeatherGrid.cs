using System;
using System.Collections.Generic;
using UnityEngine;

[Flags]
internal enum CellWeather
{
    None = 0,
    DirectSunlight = 1,
    ReflectedSunlight = 2,
    Rain = 4
}

internal sealed class WeatherGrid
{
    private const CellWeather Sunlight = CellWeather.DirectSunlight | CellWeather.ReflectedSunlight;

    private readonly List<WinterMirror> chunkMirrors = new List<WinterMirror>();
    private readonly Dictionary<Vector2Int, CellWeather> openEdgeWeather = new Dictionary<Vector2Int, CellWeather>();
    private readonly Dictionary<Vector2Int, CellWeather> configuredWeather = new Dictionary<Vector2Int, CellWeather>();
    private readonly Dictionary<Vector2Int, CellWeather> currentWeather = new Dictionary<Vector2Int, CellWeather>();
    private readonly Dictionary<Vector2Int, WinterMirror> mirrors = new Dictionary<Vector2Int, WinterMirror>();
    private readonly HashSet<(Vector2Int Cell, Vector2Int Direction)> reflectedHits =
        new HashSet<(Vector2Int Cell, Vector2Int Direction)>();
    private readonly HashSet<(Vector2Int Cell, Vector2Int Direction)> litChunkDirections =
        new HashSet<(Vector2Int Cell, Vector2Int Direction)>();

    private HashSet<Vector2Int> solidCells;
    private IReadOnlyList<int> rainColumns;
    private RectInt bounds;

    internal bool HasFreezingChunk { get; private set; }

    internal IEnumerable<(Vector2Int Cell, Vector2Int Direction)> LitChunkDirections => litChunkDirections;

    internal IEnumerable<(Vector2Int Cell, bool OpenOnLeft, bool OpenOnRight)> GetRainyChunkCells()
    {
        foreach (var entry in currentWeather)
        {
            Vector2Int cell = entry.Key;
            if ((entry.Value & CellWeather.Rain) != 0 && configuredWeather.ContainsKey(cell) && !mirrors.ContainsKey(cell))
            {
                yield return (cell, IsOpenWithoutVisibleRain(cell + Vector2Int.left),
                    IsOpenWithoutVisibleRain(cell + Vector2Int.right));
            }
        }
    }

    internal bool IsLit(Vector2 worldPosition)
    {
        return IsLit(LevelManager.ToWorldCell(worldPosition));
    }

    internal CellWeather GetAirWeatherAt(Vector2 worldPosition)
    {
        return GetAirWeather(LevelManager.ToWorldCell(worldPosition));
    }

    internal CellWeather GetAirWeatherAbove(Vector2 worldPosition)
    {
        return GetAirWeather(LevelManager.ToWorldCell(worldPosition) + Vector2Int.up);
    }

    internal void Rebuild(IReadOnlyList<LevelChunkConfiguration> configurations,
        HashSet<Vector2Int> solidTileCells, IReadOnlyList<int> activeRainColumns)
    {
        solidCells = solidTileCells;
        rainColumns = activeRainColumns;
        bounds = default;
        HasFreezingChunk = false;
        openEdgeWeather.Clear();
        configuredWeather.Clear();
        currentWeather.Clear();
        mirrors.Clear();
        reflectedHits.Clear();
        litChunkDirections.Clear();

        foreach (LevelChunkConfiguration configuration in configurations)
        {
            ChunkController chunk = configuration?.chunk;
            if (chunk != null && chunk.isActiveAndEnabled && chunk.TryGetWorldBounds(out Rect worldBounds))
            {
                CollectChunk(chunk, worldBounds);
            }
        }

        if (bounds.width == 0)
        {
            return;
        }

        bounds.yMax++;
        for (int x = bounds.xMin; x < bounds.xMax; x++)
        {
            TraceWeather(new Vector2Int(x, bounds.yMax - 1));
        }
    }

    private void CollectChunk(ChunkController chunk, Rect worldBounds)
    {
        int left = Mathf.RoundToInt(worldBounds.xMin);
        int bottom = Mathf.RoundToInt(worldBounds.yMin);
        int right = Mathf.RoundToInt(worldBounds.xMax);
        int top = Mathf.RoundToInt(worldBounds.yMax);
        bounds = bounds.width == 0
            ? new RectInt(left, bottom, right - left, top - bottom)
            : new RectInt(
                Mathf.Min(bounds.xMin, left), Mathf.Min(bounds.yMin, bottom),
                Mathf.Max(bounds.xMax, right) - Mathf.Min(bounds.xMin, left),
                Mathf.Max(bounds.yMax, top) - Mathf.Min(bounds.yMin, bottom));

        ChunkWeather weather = chunk.Weather;
        HasFreezingChunk |= weather != null && weather.CanFreezePlayer;
        CellWeather flags = CellWeather.None;
        if (weather != null && weather.HasSunlight) flags |= CellWeather.DirectSunlight;
        if (weather != null && weather.HasRain) flags |= CellWeather.Rain;

        for (int x = left; x < right; x++)
        {
            CellWeather columnFlags = ReceivesRainInColumn(x) ? flags : flags & ~CellWeather.Rain;
            for (int y = bottom; y < top; y++)
            {
                configuredWeather[new Vector2Int(x, y)] = columnFlags;
            }

            openEdgeWeather.TryAdd(new Vector2Int(x, top), columnFlags);
        }

        chunk.GetComponentsInChildren(false, chunkMirrors);
        foreach (WinterMirror mirror in chunkMirrors)
        {
            if (mirror.isActiveAndEnabled)
            {
                mirrors[LevelManager.ToWorldCell(mirror.transform.position)] = mirror;
            }
        }
    }

    private bool ReceivesRainInColumn(int column)
    {
        if (rainColumns == null || rainColumns.Count == 0) return true;
        foreach (int activeColumn in rainColumns)
        {
            if (activeColumn == column) return true;
        }
        return false;
    }

    internal bool HasUnobstructedRainAt(Vector2 worldPosition)
    {
        Vector2Int cell = LevelManager.ToWorldCell(worldPosition);
        if (rainColumns == null || rainColumns.Count == 0)
            return (GetAirWeather(cell) & CellWeather.Rain) != 0;

        if (solidCells == null || !ReceivesRainInColumn(cell.x)) return false;
        for (int y = cell.y; y < bounds.yMax; y++)
        {
            Vector2Int above = new Vector2Int(cell.x, y);
            if (solidCells.Contains(above) || mirrors.ContainsKey(above)) return false;
        }
        return true;
    }

    private void TraceWeather(Vector2Int cell)
    {
        Vector2Int direction = Vector2Int.down;
        bool reflected = false;
        while (bounds.Contains(cell))
        {
            if (solidCells.Contains(cell))
            {
                return;
            }

            CellWeather weather = CellWeather.ReflectedSunlight;
            if (!reflected && !configuredWeather.TryGetValue(cell, out weather))
            {
                openEdgeWeather.TryGetValue(cell, out weather);
            }

            if (weather != CellWeather.None)
            {
                currentWeather.TryGetValue(cell, out CellWeather previous);
                currentWeather[cell] = previous | weather;
            }

            if (mirrors.TryGetValue(cell, out WinterMirror mirror))
            {
                if ((weather & Sunlight) == 0
                    || !reflectedHits.Add((cell, direction)))
                {
                    return;
                }

                direction = mirror.Reflect(direction);
                reflected = true;
            }

            if ((weather & Sunlight) != 0 && configuredWeather.ContainsKey(cell))
            {
                litChunkDirections.Add((cell, direction));
            }

            cell += direction;
        }
    }

    private bool IsOpenWithoutVisibleRain(Vector2Int cell)
    {
        return !solidCells.Contains(cell) && !mirrors.ContainsKey(cell)
            && (!configuredWeather.ContainsKey(cell) || (GetAirWeather(cell) & CellWeather.Rain) == 0);
    }

    private bool IsLit(Vector2Int cell)
    {
        return currentWeather.TryGetValue(cell, out CellWeather weather)
            && (weather & Sunlight) != 0;
    }

    private CellWeather GetAirWeather(Vector2Int cell)
    {
        return !mirrors.ContainsKey(cell)
            && currentWeather.TryGetValue(cell, out CellWeather weather) ? weather : CellWeather.None;
    }
}
