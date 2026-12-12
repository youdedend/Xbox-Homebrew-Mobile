using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Runtime;
using Android.Util;
using Android.Views;
using Avalonia.Android;
using XBVault.Services;
using XBVault.ViewModels;

namespace XBVault.Android;

[Activity(
    Label = "XB Homebrew Vault",
    Theme = "@style/MainTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ScreenOrientation = ScreenOrientation.Portrait,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode)]
// Deep link: xbvault://connect?address=192.168.1.10&port=11443
[IntentFilter(
    new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
    DataScheme = "xbvault")]
// Share target: "install with XB Homebrew Vault" from a browser or file manager.
[IntentFilter(
    new[] { Intent.ActionSend },
    Categories = new[] { Intent.CategoryDefault },
    DataMimeTypes = new[]
    {
        "application/vnd.ms-appx",
        "application/vnd.ms-appxbundle",
        "application/ms-package",
        "application/zip",
        "application/octet-stream"
    })]
// "Open with" for package documents.
[IntentFilter(
    new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
    DataScheme = "content",
    DataMimeType = "application/vnd.ms-appx")]
[IntentFilter(
    new[] { Intent.ActionView },
    Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
    DataScheme = "content",
    DataMimeType = "application/zip")]
public class MainActivity : AvaloniaMainActivity
{
    private const string TAG = "XBVault";

    /// <summary>
    /// The legacy storage permission. It is only needed on Android 6 to 9,
    /// where the files are written directly into the Downloads folder.
    /// </summary>
    private const string LegacyStoragePermission = "android.permission.WRITE_EXTERNAL_STORAGE";

    /// <summary>Request code of the "open document" flow.</summary>
    internal const int FilePickerRequestCode = 0xB0;

    /// <summary>Request code of the legacy storage permission.</summary>
    internal const int StoragePermissionRequestCode = 0xB2;

    /// <summary>Pending result of the "open document" flow.</summary>
    internal TaskCompletionSource<List<global::Android.Net.Uri>>? PendingOpenResult;

    /// <summary>Pending result of the legacy storage permission request.</summary>
    private TaskCompletionSource<bool>? _pendingStoragePermission;

    private AndroidFilePicker? _picker;
    private AndroidIntentRouter? _router;
    private BrowseViewModel? _browse;

    public MainActivity()
    {
        Logger.OnLog += entry =>
        {
            var message = $"[{entry.Timestamp:HH:mm:ss.fff}] [{entry.Level}] {entry.Message}";
            switch (entry.Level)
            {
                case LogLevel.Trace:
                case LogLevel.Debug:
                    Log.Debug(TAG, message);
                    break;
                case LogLevel.Info:
                    Log.Info(TAG, message);
                    break;
                case LogLevel.Warn:
                    Log.Warn(TAG, message);
                    break;
                case LogLevel.Error:
                case LogLevel.Fatal:
                    Log.Error(TAG, message);
                    break;
            }
        };

        PlatformHelper.OpenUrlAction = url =>
        {
            try
            {
                var intent = new Intent(Intent.ActionView, global::Android.Net.Uri.Parse(url));
                intent.AddFlags(ActivityFlags.NewTask);
                ApplicationContext?.StartActivity(intent);
            }
            catch (Exception ex)
            {
                Log.Error(TAG, $"Failed to open URL: {url} — {ex.Message}");
            }
        };

        // Suppress Avalonia TopLevelImpl NRE when Activity is paused/recreated
        // This is an Avalonia 12 Android issue: the CompositingRenderer fires after
        // the native surface is destroyed during minimize/lifecycle transitions
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex && IsTopLevelNre(ex))
            {
                Log.Warn(TAG, "Suppressed TopLevelImpl NRE from AppDomain.UnhandledException");
            }
            else
            {
                Log.Error(TAG, $"AppDomain unhandled exception: {e.ExceptionObject}");
            }
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            if (IsTopLevelNre(e.Exception))
            {
                Log.Warn(TAG, "Suppressed TopLevelImpl NRE from UnobservedTaskException");
            }
            else
            {
                Log.Error(TAG, $"Unobserved task exception: {e.Exception}");
            }
            e.SetObserved();
        };
    }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        // The platform services must be ready before Avalonia builds the
        // application: the shared code resolves its directories (settings,
        // logs, cache) as soon as the first service is created.
        AndroidPlatform.Initialize(this);
        _picker = new AndroidFilePicker(this);
        AndroidPlatform.InstallFilePicker(_picker);
        _router = new AndroidIntentRouter(_picker);

        base.OnCreate(savedInstanceState);

        // Let the system resize the window when the virtual keyboard opens so
        // focused fields (sideload URL, setup-wizard password) stay reachable.
        // On API 35+ edge-to-edge this is ignored; the wizard's InputPane
        // subscription (TopLevel.InputPane) covers those devices.
        try
        {
            Window?.SetSoftInputMode(SoftInput.AdjustResize);
            Log.Info(TAG, "SoftInputMode set to AdjustResize");
        }
        catch (Exception ex)
        {
            Log.Warn(TAG, $"Failed to set SoftInputMode: {ex.Message}");
        }

        HookInstallProgress();
        HandleIntent(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        Intent = intent;
        HandleIntent(intent);
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);

        if (requestCode == FilePickerRequestCode)
        {
            var pending = PendingOpenResult;
            PendingOpenResult = null;
            if (pending is null)
                return;

            if (resultCode != Result.Ok)
            {
                pending.TrySetResult([]);
                return;
            }

            pending.TrySetResult(ExtractUris(data));
            return;
        }
    }

    /// <summary>
    /// Makes sure the app may write into the public Downloads folder.
    /// <para>
    /// Android 10 and newer publish the files through the MediaStore and need
    /// no permission at all. Android 6 to 9 write the file directly and
    /// therefore require <c>WRITE_EXTERNAL_STORAGE</c>, which is requested at
    /// runtime.
    /// </para>
    /// </summary>
    internal async Task<bool> EnsureLegacyStoragePermissionAsync()
    {
        if (Build.VERSION.SdkInt >= BuildVersionCodes.Q)
            return true;

        try
        {
            if (CheckSelfPermission(LegacyStoragePermission) == Permission.Granted)
                return true;

            var completion = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            _pendingStoragePermission = completion;

            // The request has to be started on the UI thread — the save may
            // run on a worker thread.
            RunOnUiThread(() =>
            {
                try
                {
                    RequestPermissions([LegacyStoragePermission], StoragePermissionRequestCode);
                }
                catch (Exception ex)
                {
                    Logger.Warn($"Android: could not request the storage permission: {ex.Message}");
                    _pendingStoragePermission = null;
                    completion.TrySetResult(false);
                }
            });

            return await completion.Task.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Android: could not request the storage permission: {ex.Message}");
            return false;
        }
    }

    /// <summary>Handles the answer of the runtime permission request.</summary>
    public override void OnRequestPermissionsResult(
        int requestCode,
        string[] permissions,
        [GeneratedEnum] Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);

        if (requestCode != StoragePermissionRequestCode)
            return;

        var pending = _pendingStoragePermission;
        _pendingStoragePermission = null;
        pending?.TrySetResult(grantResults.Length > 0 && grantResults[0] == Permission.Granted);
    }

    protected override void OnResume()
    {
        base.OnResume();
        Log.Info(TAG, $"OnResume: Content type={Content?.GetType().FullName ?? "null"}");

        try
        {
            if (Content is AvaloniaView avaloniaView)
            {
                Log.Info(TAG, $"OnResume: AvaloniaView found, Width={avaloniaView.Width}, Height={avaloniaView.Height}, IsAttached={avaloniaView.IsAttachedToWindow}");

                // Phase 1: immediate cancel — reset any pending pointer/gesture state
                var now = Java.Lang.JavaSystem.CurrentTimeMillis();
                var cancel = MotionEvent.Obtain(now, now, MotionEventActions.Cancel, 0, 0, 0);
                var dispatched = cancel is not null ? avaloniaView.DispatchTouchEvent(cancel) : false;
                cancel?.Recycle();
                Log.Info(TAG, $"OnResume: DispatchTouchEvent(Cancel) result={dispatched}");

                // Phase 2: delayed invalidation — surface may not be fully ready immediately
                avaloniaView.PostDelayed(() =>
                {
                    Log.Info(TAG, $"OnResume[+300ms]: requesting layout + invalidate, W={avaloniaView.Width}, H={avaloniaView.Height}");
                    avaloniaView.RequestLayout();
                    avaloniaView.Invalidate();

                    // Phase 3: second cancel after layout pass — belt and suspenders
                    avaloniaView.PostDelayed(() =>
                    {
                        var now2 = Java.Lang.JavaSystem.CurrentTimeMillis();
                        var cancel2 = MotionEvent.Obtain(now2, now2, MotionEventActions.Cancel, 0, 0, 0);
                        if (cancel2 is not null) avaloniaView.DispatchTouchEvent(cancel2);
                        cancel2?.Recycle();
                        Log.Info(TAG, "OnResume[+600ms]: second DispatchTouchEvent(Cancel) dispatched");
                    }, 300);
                }, 300);
            }
            else
            {
                Log.Warn(TAG, $"OnResume: Content is not AvaloniaView — type={Content?.GetType().FullName ?? "null"}");
            }
        }
        catch (Exception ex)
        {
            Log.Error(TAG, $"OnResume gesture reset FAILED: {ex}");
        }
    }

#pragma warning disable CA1416, CA1422
    public override void OnBackPressed()
    {
        if (AndroidBackHandler.OnBack?.Invoke() is true)
            return;
        base.OnBackPressed();
    }
#pragma warning restore CA1416, CA1422

    /// <summary>
    /// Reacts to incoming intents: a shared package file opens the custom
    /// install wizard, a <c>xbvault://connect</c> link opens the connection
    /// view with the address pre-filled.
    /// </summary>
    private void HandleIntent(Intent? intent)
    {
        if (intent is null || _router is null)
            return;

        _ = ProcessIntentAsync(intent);
    }

    private async Task ProcessIntentAsync(Intent intent)
    {
        try
        {
            var action = await _router!.ResolveAsync(intent).ConfigureAwait(false);
            if (action is null || action.Kind == AndroidIntentKind.None)
                return;

            Logger.Info($"Android: intent resolved → {action.Kind}");

            // The UI must be up before an overlay can be shown.
            await App.AndroidUiReady.Task.ConfigureAwait(false);

            var ui = App.AndroidUi;
            if (ui is null)
            {
                Logger.Warn("Android: the mobile UI is not available — intent ignored");
                return;
            }

            switch (action.Kind)
            {
                case AndroidIntentKind.InstallPackage:
                    if (!string.IsNullOrEmpty(action.FilePath))
                        await ui.ShowCustomInstallWithFileAsync(action.FilePath);
                    break;

                case AndroidIntentKind.Connect:
                    await ui.ApplyDeepLinkConnectionAsync(action.Address, action.Port);
                    break;
            }
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "Android: could not process the incoming intent");
        }
    }

    /// <summary>
    /// Mirrors the install progress into an ongoing notification and keeps the
    /// screen awake while a transfer runs.
    /// </summary>
    private void HookInstallProgress()
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await App.AndroidUiReady.Task.ConfigureAwait(false);

                var browse = App.AndroidUi?.Services.Browse;
                if (browse is null)
                    return;

                _browse = browse;
                browse.PropertyChanged += OnBrowsePropertyChanged;
                Logger.Info("Android: install progress hooked");
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Android: could not hook the install progress");
            }
        });
    }

    private void OnBrowsePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        var browse = _browse;
        if (browse is null)
            return;

        try
        {
            switch (e.PropertyName)
            {
                case nameof(BrowseViewModel.IsInstalling):
                    if (browse.IsInstalling)
                    {
                        SetKeepScreenOn(true);
                        StartInstallService(
                            "Installing on the Xbox",
                            string.IsNullOrWhiteSpace(browse.InstallStatus) ? "Working…" : browse.InstallStatus,
                            null);
                    }
                    else
                    {
                        SetKeepScreenOn(false);
                        StopInstallService();
                    }
                    break;

                case nameof(BrowseViewModel.InstallProgress):
                case nameof(BrowseViewModel.InstallStatus):
                    if (!browse.IsInstalling)
                        return;

                    var progress = (int)Math.Round(Math.Clamp(browse.InstallProgress, 0, 1) * 100);
                    StartInstallService(
                        "Installing on the Xbox",
                        string.IsNullOrWhiteSpace(browse.InstallStatus) ? "Working…" : browse.InstallStatus,
                        progress);
                    break;
            }
        }
        catch (Exception ex)
        {
            Logger.Debug($"Android: install progress update failed: {ex.Message}");
        }
    }

    private void SetKeepScreenOn(bool enabled)
    {
        try
        {
            if (enabled)
                Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
            else
                Window?.ClearFlags(WindowManagerFlags.KeepScreenOn);
        }
        catch (Exception ex)
        {
            Logger.Debug($"Android: could not update the keep-screen-on flag: {ex.Message}");
        }
    }

    private void StartInstallService(string title, string message, int? progress)
    {
        try
        {
            var intent = new Intent(this, typeof(InstallForegroundService));
            intent.SetAction(InstallForegroundService.ActionStart);
            intent.PutExtra(InstallForegroundService.ExtraTitle, title);
            intent.PutExtra(InstallForegroundService.ExtraMessage, message);
            if (progress is { } value)
                intent.PutExtra(InstallForegroundService.ExtraProgress, value);

#pragma warning disable CA1416 // StartForegroundService only exists from API 26
            if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
                StartForegroundService(intent);
            else
                StartService(intent);
#pragma warning restore CA1416
        }
        catch (Exception ex)
        {
            Logger.Debug($"Android: could not start the install service: {ex.Message}");
        }
    }

    private void StopInstallService()
    {
        try
        {
            var intent = new Intent(this, typeof(InstallForegroundService));
            intent.SetAction(InstallForegroundService.ActionStop);
            StartService(intent);
        }
        catch (Exception ex)
        {
            Logger.Debug($"Android: could not stop the install service: {ex.Message}");
        }
    }

    private static List<global::Android.Net.Uri> ExtractUris(Intent? data)
    {
        var uris = new List<global::Android.Net.Uri>();
        if (data is null)
            return uris;

        var clip = data.ClipData;
        if (clip is not null)
        {
            for (var i = 0; i < clip.ItemCount; i++)
            {
                var itemUri = clip.GetItemAt(i)?.Uri;
                if (itemUri is not null)
                    uris.Add(itemUri);
            }
            if (uris.Count > 0)
                return uris;
        }

        var single = data.Data;
        if (single is not null)
            uris.Add(single);

        return uris;
    }

    private static bool IsTopLevelNre(Exception ex)
    {
        return ex is NullReferenceException &&
               ex.StackTrace?.Contains("TopLevelImpl") == true;
    }
}
