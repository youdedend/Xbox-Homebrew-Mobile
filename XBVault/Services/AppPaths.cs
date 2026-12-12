#nullable enable
using System;
using System.IO;

namespace XBVault.Services;

/// <summary>
/// Platform-aware application directories.
///
/// <para>On the desktop the historic locations are used (<c>%APPDATA%/XBVault</c>
/// for settings/logs and <c>%LOCALAPPDATA%/XBVault/cache</c> for caches). On
/// Android the <see cref="Environment.SpecialFolder"/> lookups return an empty
/// string, which silently turns every path into a relative one and breaks
/// persistence (settings, logs, catalog cache, temp files). The Android head
/// therefore calls <see cref="Configure"/> with the app-private internal
/// storage directories before any service touches the file system.</para>
///
/// <para>Everything in the shared code base must resolve directories through
/// this class instead of calling <see cref="Environment.GetFolderPath"/>
/// directly.</para>
/// </summary>
public static class AppPaths
{
    private static PlatformPaths? _platform;

    /// <summary>Persistent per-user data: settings, logs, local overrides.</summary>
    public static string AppDataDir => _platform?.AppData ?? DefaultAppData;

    /// <summary>Machine-local data: catalog cache, thumbnails, package analysis.</summary>
    public static string LocalDataDir => _platform?.LocalData ?? DefaultLocalData;

    /// <summary>Cache root — safe to wipe at any time.</summary>
    public static string CacheDir => _platform?.Cache ?? Path.Combine(DefaultLocalData, "cache");

    /// <summary>Scratch space for downloads, extracted archives and SAF copies.</summary>
    public static string TempDir => _platform?.Temp ?? Path.Combine(CacheDir, "tmp");

    /// <summary>Directory that holds the rotating log files.</summary>
    public static string LogDir => Path.Combine(AppDataDir, "logs");

    /// <summary>Full path of the settings file.</summary>
    public static string SettingsPath => Path.Combine(AppDataDir, "settings.json");

    /// <summary>
    /// Overrides the platform defaults. Must be called before the first service
    /// is constructed, otherwise already-captured paths keep the old values.
    /// </summary>
    public static void Configure(string appDataDir, string? localDataDir = null, string? cacheDir = null, string? tempDir = null)
    {
        var appData = Normalize(appDataDir);
        var local = Normalize(localDataDir ?? appData);
        var cache = Normalize(cacheDir ?? Path.Combine(local, "cache"));
        var temp = Normalize(tempDir ?? Path.Combine(cache, "tmp"));

        _platform = new PlatformPaths
        {
            AppData = appData,
            LocalData = local,
            Cache = cache,
            Temp = temp
        };
    }

    /// <summary>True when a platform override is active (Android, iOS, …).</summary>
    public static bool HasPlatformOverride => _platform is not null;

    /// <summary>
    /// Removes the platform override and falls back to the desktop defaults.
    /// Used by the test suite to restore the original state.
    /// </summary>
    internal static void Reset()
    {
        _platform = null;
    }

    /// <summary>
    /// Creates <paramref name="path"/> if missing. Returns false when the
    /// directory cannot be created (read-only storage, permission denied).
    /// Never throws — callers use the result to degrade gracefully.
    /// </summary>
    public static bool EnsureDirectory(string path)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(path) && !Directory.Exists(path))
                Directory.CreateDirectory(path);
            return true;
        }
        catch (Exception ex)
        {
            Logger.Debug($"AppPaths: could not create '{path}': {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Resolves a file name inside <see cref="TempDir"/>, creating the
    /// directory when needed. Used for SAF copies, downloads and archives.
    /// </summary>
    public static string TempFile(string fileName)
    {
        EnsureDirectory(TempDir);
        return Path.Combine(TempDir, SanitizeFileName(fileName));
    }

    /// <summary>Resolves a file name inside a dedicated temp sub-folder.</summary>
    public static string TempFolder(string folderName, string? fileName = null)
    {
        var dir = Path.Combine(TempDir, SanitizeFileName(folderName));
        EnsureDirectory(dir);
        return fileName is null ? dir : Path.Combine(dir, SanitizeFileName(fileName));
    }

    /// <summary>
    /// Strips path separators and other characters that are illegal in file
    /// names on at least one supported platform.
    /// </summary>
    public static string SanitizeFileName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "file";

        // Characters that are illegal on Windows — the files travel between
        // Android, the desktop and the Xbox, so the strictest rule wins.
        const string reserved = "<>:\"/\\|?*";

        var invalid = Path.GetInvalidFileNameChars();
        var buffer = name.ToCharArray();
        for (var i = 0; i < buffer.Length; i++)
        {
            if (Array.IndexOf(invalid, buffer[i]) >= 0 || reserved.IndexOf(buffer[i]) >= 0)
                buffer[i] = '_';
        }

        var cleaned = new string(buffer).Trim();
        return cleaned.Length == 0 ? "file" : cleaned;
    }

    private static string DefaultAppData
    {
        get
        {
            var root = SafeFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(root, "XBVault");
        }
    }

    private static string DefaultLocalData
    {
        get
        {
            var root = SafeFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(root))
                root = SafeFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(root, "XBVault");
        }
    }

    private static string SafeFolderPath(Environment.SpecialFolder folder)
    {
        try
        {
            var path = Environment.GetFolderPath(folder);
            return string.IsNullOrWhiteSpace(path) ? string.Empty : path;
        }
        catch (Exception ex)
        {
            Logger.Debug($"AppPaths: {folder} lookup failed: {ex.Message}");
            return string.Empty;
        }
    }

    private static string Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return Path.Combine(AppContext.BaseDirectory, "XBVault");

        var trimmed = path.TrimEnd('/', '\\');
        return trimmed.Length == 0 ? path : trimmed;
    }

    private sealed class PlatformPaths
    {
        public required string AppData { get; init; }
        public required string LocalData { get; init; }
        public required string Cache { get; init; }
        public required string Temp { get; init; }
    }
}
