using System;
using System.IO;
using Android.Content;
using XBVault.Services;

namespace XBVault.Android;

/// <summary>
/// Bootstraps every Android specific integration:
/// <list type="bullet">
///   <item>app-private directories (settings, logs, cache, temp files),</item>
///   <item>native Storage Access Framework file pickers,</item>
///   <item>system notifications for results and errors,</item>
///   <item>the foreground service that keeps long transfers alive.</item>
/// </list>
/// </summary>
public static class AndroidPlatform
{
    private static bool _initialized;

    /// <summary>The application context (used for services and notifications).</summary>
    public static Context AppContext { get; private set; } = null!;

    /// <summary>True once <see cref="Initialize"/> ran.</summary>
    public static bool IsInitialized => _initialized;

    /// <summary>
    /// Wires the platform services. Must run before Avalonia creates the
    /// application, because the shared code resolves its directories as soon
    /// as the first service is constructed.
    /// </summary>
    public static void Initialize(Context context)
    {
        if (_initialized || context is null)
            return;

        _initialized = true;

        var app = context.ApplicationContext ?? context;
        AppContext = app;

        ConfigurePaths(app);
        AndroidNotifications.EnsureChannels(app);
        InstallNotificationSink();

        Logger.Info("Android: platform services initialised");
    }

    /// <summary>Installs the native file pickers (Storage Access Framework).</summary>
    internal static void InstallFilePicker(AndroidFilePicker picker)
    {
        PlatformFilePicker.OpenFilesAsync = picker.OpenAsync;
        PlatformFilePicker.SaveFileAsync = picker.SaveAsync;
        PlatformFilePicker.PickFolderAsync = picker.PickFolderAsync;

        Logger.Info("Android: native file picker installed");
    }

    /// <summary>
    /// Points the shared notification centre at the Android notification shade.
    /// </summary>
    public static void InstallNotificationSink()
    {
        NotificationCenterService.PlatformSink = item =>
        {
            try
            {
                AndroidNotifications.Notify(AppContext, item);
            }
            catch (Exception ex)
            {
                Logger.Debug($"Android: notification sink failed: {ex.Message}");
            }
        };
    }

    /// <summary>
    /// Resolves the app-private directories.
    /// <para>
    /// <see cref="Environment.SpecialFolder"/> returns an empty string on
    /// Android, so every path derived from it would be relative to the process
    /// working directory (the read-only root). The internal storage
    /// (<c>/data/user/0/&lt;package&gt;/files</c>) is used for persistent data
    /// and the cache directory for everything disposable.
    /// </para>
    /// </summary>
    private static void ConfigurePaths(Context app)
    {
        string? files = null;
        string? cache = null;

        try
        {
            files = app.FilesDir?.AbsolutePath;
            cache = app.CacheDir?.AbsolutePath;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Android: could not resolve the app directories: {ex.Message}");
        }

        if (string.IsNullOrEmpty(files))
        {
            Logger.Warn("Android: FilesDir unavailable — falling back to the cache directory");
            files = cache;
        }

        if (string.IsNullOrEmpty(files))
        {
            Logger.Error("Android: no writable app directory found — persistence is disabled");
            return;
        }

        var local = files!;
        var cacheDir = string.IsNullOrEmpty(cache) ? Path.Combine(local, "cache") : cache!;

        AppPaths.Configure(
            appDataDir: local,
            localDataDir: local,
            cacheDir: cacheDir,
            tempDir: Path.Combine(cacheDir, "tmp"));

        AppPaths.EnsureDirectory(AppPaths.AppDataDir);
        AppPaths.EnsureDirectory(AppPaths.LogDir);
        AppPaths.EnsureDirectory(AppPaths.CacheDir);
        AppPaths.EnsureDirectory(AppPaths.TempDir);

        Logger.Info($"Android: app data dir = {AppPaths.AppDataDir}");
        Logger.Info($"Android: cache dir    = {AppPaths.CacheDir}");
        Logger.Info($"Android: temp dir     = {AppPaths.TempDir}");
    }
}
