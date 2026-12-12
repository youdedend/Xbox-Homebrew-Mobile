using System;
using Android.App;
using Android.OS;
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
    public override void OnCreate(Bundle? savedInstanceState)
    {
        AndroidPlatform.Initialize(this);
        base.OnCreate(savedInstanceState);
    }
}
