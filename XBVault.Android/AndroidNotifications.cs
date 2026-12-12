using System;
using System.Collections.Generic;
using System.Linq;
using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Widget;
using XBVault.Models;
using XBVault.Services;

namespace XBVault.Android;

/// <summary>
/// Bridges the shared in-app notification centre to the Android notification
/// shade, so install results and errors stay visible while the app is in the
/// background.
/// </summary>
public static class AndroidNotifications
{
    /// <summary>Channel used for installation / transfer progress.</summary>
    public const string InstallChannelId = "xbvault_installs";

    /// <summary>Channel used for results, warnings and errors.</summary>
    public const string GeneralChannelId = "xbvault_general";

    /// <summary>Notification id of the ongoing install notification.</summary>
    public const int InstallNotificationId = 4201;

    /// <summary>Base id for the regular notifications.</summary>
    public const int GeneralNotificationId = 4300;

    /// <summary>Identical notifications inside this window are collapsed.</summary>
    private const double DuplicateWindowSeconds = 5;

    private const string PostNotificationsPermission = "android.permission.POST_NOTIFICATIONS";

    private static readonly object _recentGate = new();
    private static readonly Dictionary<string, DateTime> _recent = new();

    /// <summary>Creates the notification channels (Android 8+).</summary>
#pragma warning disable CA1416 // Notification channels are guarded by an SDK check
    public static void EnsureChannels(Context context)
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.O)
            return;

        try
        {
            var manager = GetManager(context);
            if (manager is null)
                return;

            var installs = new NotificationChannel(
                InstallChannelId,
                "Installations",
                NotificationImportance.Low);
            manager.CreateNotificationChannel(installs);

            var general = new NotificationChannel(
                GeneralChannelId,
                "Notifications",
                NotificationImportance.Default);
            manager.CreateNotificationChannel(general);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Android: could not create the notification channels: {ex.Message}");
        }
    }
#pragma warning restore CA1416

    /// <summary>Returns the notification manager, or null when unavailable.</summary>
    public static NotificationManager? GetManager(Context context)
    {
        try
        {
            return context.GetSystemService(Context.NotificationService) as NotificationManager;
        }
        catch (Exception ex)
        {
            Logger.Debug($"Android: notification manager unavailable: {ex.Message}");
            return null;
        }
    }

    /// <summary>True when the app may post notifications (Android 13+ needs a grant).</summary>
    public static bool CanPostNotifications(Context context)
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.Tiramisu)
            return true;

        try
        {
            return context.CheckSelfPermission(PostNotificationsPermission) == Permission.Granted;
        }
        catch (Exception ex)
        {
            Logger.Debug($"Android: notification permission check failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>Asks the user for the notification permission (Android 13+).</summary>
#pragma warning disable CA1416 // The permission only exists on Android 13+
    public static void RequestPermission(Activity activity)
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.Tiramisu)
            return;
        if (CanPostNotifications(activity))
            return;

        try
        {
            activity.RequestPermissions([PostNotificationsPermission], 4201);
        }
        catch (Exception ex)
        {
            Logger.Warn($"Android: could not request the notification permission: {ex.Message}");
        }
    }
#pragma warning restore CA1416

    /// <summary>Posts a shared notification to the Android notification shade.</summary>
    public static void Notify(Context context, NotificationItem item)
    {
        if (context is null || item is null)
            return;

        if (!CanPostNotifications(context))
        {
            Logger.Debug($"Android: notification '{item.Title}' suppressed — no permission");
            return;
        }

        // The shared notification centre emits a notification per installed
        // package. Repeating the same title within a few seconds would flood
        // the shade, so identical notifications are collapsed.
        if (IsDuplicate(item.Title))
        {
            Logger.Debug($"Android: duplicate notification '{item.Title}' suppressed");
            return;
        }

        try
        {
            var manager = GetManager(context);
            if (manager is null)
                return;

            var builder = CreateBuilder(context, GeneralChannelId);
            builder.SetContentTitle(item.Title);
            builder.SetContentText(item.Message);
            builder.SetStyle(CreateBigTextStyle(item.Message));
            builder.SetAutoCancel(true);

            var intent = CreateContentIntent(context, item.Title, item.Message);
            if (intent is not null)
                builder.SetContentIntent(intent);

            manager.Notify(GeneralNotificationId, builder.Build());
        }
        catch (Exception ex)
        {
            Logger.Debug($"Android: could not post the notification: {ex.Message}");
        }
    }

    /// <summary>
    /// Shows a short toast with the location of a saved file, so the user
    /// immediately sees where the document ended up.
    /// </summary>
    public static void NotifySaved(Context context, string destination)
    {
        if (context is null || string.IsNullOrWhiteSpace(destination))
            return;

        var message = $"Saved to {destination}";

        try
        {
            if (context is Activity activity)
            {
                // A toast has to be shown on the UI thread — the save may run
                // on a worker thread.
                activity.RunOnUiThread(() => ShowToast(context, message));
                return;
            }

            ShowToast(context, message);
        }
        catch (Exception ex)
        {
            Logger.Debug($"Android: could not show the save toast: {ex.Message}");
        }
    }

    /// <summary>Displays the toast itself.</summary>
    private static void ShowToast(Context context, string message)
    {
        try
        {
            Toast.MakeText(context, message, ToastLength.Long)?.Show();
        }
        catch (Exception ex)
        {
            Logger.Debug($"Android: the save toast failed: {ex.Message}");
        }
    }

    /// <summary>Builds the ongoing notification used by the foreground service.</summary>
    public static Notification BuildInstallNotification(Context context, string title, string message, int? progress)
    {
        var builder = CreateBuilder(context, InstallChannelId);
        builder.SetContentTitle(title);
        builder.SetContentText(message);
        builder.SetStyle(CreateBigTextStyle(message));
        builder.SetOngoing(true);
        builder.SetAutoCancel(false);

        var intent = CreateContentIntent(context, title, message);
        if (intent is not null)
            builder.SetContentIntent(intent);

        if (progress is { } value)
            builder.SetProgress(100, Math.Clamp(value, 0, 100), false);
        else
            builder.SetProgress(100, 0, true);

        return builder.Build();
    }

#pragma warning disable CA1416 // The channel-less builder is the only option below API 26
    private static Notification.Builder CreateBuilder(Context context, string channelId)
    {
        if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
            return new Notification.Builder(context, channelId);

#pragma warning disable CS0618 // Notification.Builder(Context) is the only option below API 26
        return new Notification.Builder(context);
#pragma warning restore CS0618
    }
#pragma warning restore CA1416

    private static Notification.BigTextStyle CreateBigTextStyle(string message)
    {
        var style = new Notification.BigTextStyle();
        style.BigText(message);
        return style;
    }

    private static PendingIntent? CreateContentIntent(Context context, string title, string message)
    {
        try
        {
            var intent = new Intent(context, typeof(MainActivity));
            intent.SetFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);
            intent.PutExtra("notification_title", title);
            intent.PutExtra("notification_message", message);

            return PendingIntent.GetActivity(
                context,
                0,
                intent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
        }
        catch (Exception ex)
        {
            Logger.Debug($"Android: could not create the notification intent: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Collapses identical notifications that arrive within a few seconds.
    /// </summary>
    private static bool IsDuplicate(string title)
    {
        try
        {
            lock (_recentGate)
            {
                var now = DateTime.UtcNow;
                var key = title ?? string.Empty;

                if (_recent.TryGetValue(key, out var last) && (now - last).TotalSeconds < DuplicateWindowSeconds)
                    return true;

                _recent[key] = now;

                // Keep the dictionary small.
                if (_recent.Count > 64)
                {
                    foreach (var entry in _recent.Where(e => (now - e.Value).TotalSeconds > DuplicateWindowSeconds).ToList())
                        _recent.Remove(entry.Key);
                }

                return false;
            }
        }
        catch (Exception ex)
        {
            Logger.Debug($"Android: duplicate check failed: {ex.Message}");
            return false;
        }
    }
}
