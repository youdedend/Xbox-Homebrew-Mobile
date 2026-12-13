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
    /// Configures the Avalonia builder for the phone shell.
    /// <para>
    /// The Vault One design is rendered with Oxanium, the brand face of the
    /// project. The weights are bundled in <c>XBVault/Assets/Fonts</c> and are
    /// referenced directly from the theme, so no extra font collection has to
    /// be registered here.
    /// </para>
    /// </summary>
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        return builder;
    }
}
