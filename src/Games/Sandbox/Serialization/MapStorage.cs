using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Sandbox.Serialization;

public sealed class MapStorage
{
    private static readonly HashSet<string> ReservedDeviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    public string MapsDirectory { get; }

    public MapStorage(string mapsDirectory = null)
    {
        var resolved = string.IsNullOrWhiteSpace(mapsDirectory)
            ? ResolveDefaultMapsDirectory()
            : mapsDirectory;

        MapsDirectory = Path.GetFullPath(resolved);
        Directory.CreateDirectory(MapsDirectory);
    }

    public IReadOnlyList<string> ListMaps()
    {
        if (!Directory.Exists(MapsDirectory))
        {
            return [];
        }

        return Directory.EnumerateFiles(MapsDirectory, "*.json", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static bool TryValidateMapName(string rawName, out string normalizedName, out string error)
    {
        normalizedName = null;
        error = null;

        var trimmed = rawName?.Trim() ?? string.Empty;
        if (trimmed.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed[..^5].Trim();
        }

        if (string.IsNullOrWhiteSpace(trimmed))
        {
            error = "Map name cannot be empty.";
            return false;
        }

        if (trimmed is "." or "..")
        {
            error = "Map name cannot be '.' or '..'.";
            return false;
        }

        var invalidChars = Path.GetInvalidFileNameChars();
        if (trimmed.IndexOfAny(invalidChars) >= 0 || trimmed.Contains('/') || trimmed.Contains('\\'))
        {
            error = "Map name contains invalid filename characters.";
            return false;
        }

        if (ReservedDeviceNames.Contains(trimmed))
        {
            error = $"'{trimmed}' is a reserved system name.";
            return false;
        }

        normalizedName = trimmed;
        return true;
    }

    public string GetMapPath(string mapName)
    {
        if (!TryValidateMapName(mapName, out var normalizedName, out var error))
        {
            throw new ArgumentException(error, nameof(mapName));
        }

        return Path.Combine(MapsDirectory, $"{normalizedName}.json");
    }

    public bool MapExists(string mapName)
    {
        if (!TryValidateMapName(mapName, out var normalizedName, out _))
        {
            return false;
        }

        return File.Exists(Path.Combine(MapsDirectory, $"{normalizedName}.json"));
    }

    private static string ResolveDefaultMapsDirectory()
    {
        var repoRelative = Path.Combine(Environment.CurrentDirectory, "src", "Games", "Sandbox", "maps");
        if (Directory.Exists(repoRelative))
        {
            return repoRelative;
        }

        var cwdMaps = Path.Combine(Environment.CurrentDirectory, "maps");
        if (Directory.Exists(cwdMaps))
        {
            return cwdMaps;
        }

        return Path.Combine(AppContext.BaseDirectory, "maps");
    }
}
