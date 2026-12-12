using System;
using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace XBVault.Android;

[Application]
public class AndroidApp : AvaloniaAndroidApplication<App>
{
    public AndroidApp(IntPtr handle, JniHandleOwnership transfer)
        : base(handle, transfer)
    {
    }

    /// <summary>
    /// Configures the Android integrations before anything else runs.
    /// <para>
    /// The shared code resolves its directories (settings, logs, cache) as soon
    /// as the first service is constructed, and the application object is
    /// created before the first activity — so this is the earliest safe place
    /// to point <see cref="AppPaths"/> at the app-private storage.
    /// </para>
    /// </summary>
    public override void OnCreate()
    {
        AndroidPlatform.Initialize(this);
        base.OnCreate();
    }

    /// <summary>
    /// Registers the embedded Inter font collection on Android.
    /// <para>
    /// The phone shell (Vault One) renders its chrome with Inter so the app bar,
    /// page titles and menu match the shipped reference design. Desktop already
    /// registers the same collection through <c>.WithInterFont()</c>.
    /// </para>
    /// </summary>
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        return builder.WithInterFont();
    }
}
