using System;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using XBVault.Services;

namespace XBVault.Android;

/// <summary>
/// Keeps the process alive (and shows an ongoing notification) while a package
/// installation or a file transfer is running.
/// <para>
/// Android kills background applications aggressively, so a long upload would
/// simply die in the middle. Starting a foreground service is the supported
/// way to keep the work alive and to show the progress to the user.
/// </para>
/// </summary>
[Service(
    Exported = false,
    ForegroundServiceType = global::Android.Content.PM.ForegroundService.TypeDataSync)]
public sealed class InstallForegroundService : Service
{
    /// <summary>Action that starts (or updates) the service.</summary>
    public const string ActionStart = "io.github.xbvault.action.START_INSTALL";

    /// <summary>Action that stops the service.</summary>
    public const string ActionStop = "io.github.xbvault.action.STOP_INSTALL";

    /// <summary>Extra: notification title.</summary>
    public const string ExtraTitle = "xbvault.title";

    /// <summary>Extra: notification message.</summary>
    public const string ExtraMessage = "xbvault.message";

    /// <summary>Extra: progress in percent (0–100).</summary>
    public const string ExtraProgress = "xbvault.progress";

    // API 29 introduced the typed foreground-service call.
    private static readonly BuildVersionCodes ApiQ = BuildVersionCodes.Q;

    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        try
        {
            if (intent?.Action == ActionStop)
            {
                StopForeground(true);
                StopSelf();
                return StartCommandResult.NotSticky;
            }

            var title = intent?.GetStringExtra(ExtraTitle);
            if (string.IsNullOrWhiteSpace(title))
                title = "XB Homebrew Vault";

            var message = intent?.GetStringExtra(ExtraMessage);
            if (string.IsNullOrWhiteSpace(message))
                message = "Working…";

            var progress = intent?.GetIntExtra(ExtraProgress, -1) ?? -1;

            var notification = AndroidNotifications.BuildInstallNotification(
                this,
                title!,
                message!,
                progress >= 0 ? progress : null);

            try
            {
#pragma warning disable CA1416 // The typed overload only exists from API 29
                if (Build.VERSION.SdkInt >= ApiQ)
                    StartForeground(AndroidNotifications.InstallNotificationId, notification, ForegroundService.TypeDataSync);
                else
                    StartForeground(AndroidNotifications.InstallNotificationId, notification);
#pragma warning restore CA1416
            }
            catch (Exception ex)
            {
                // The typed call fails when the manifest does not declare the
                // matching foreground service type — fall back to the untyped
                // overload so the transfer still survives.
                Logger.Warn($"Android: typed startForeground failed ({ex.Message}) — retrying without a type");
                try
                {
                    StartForeground(AndroidNotifications.InstallNotificationId, notification);
                }
                catch (Exception fallbackEx)
                {
                    Logger.Error(fallbackEx, "Android: could not promote the service to the foreground");
                }
            }

            Logger.Debug($"Android: foreground service running — {title} / {message} ({progress}%)");
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "Android: the foreground service failed");
        }

        return StartCommandResult.Sticky;
    }
}
