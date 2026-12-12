using System;
using System.Threading.Tasks;
using Android.Content;
using XBVault.Services;

namespace XBVault.Android;

/// <summary>What an incoming intent asks the app to do.</summary>
internal enum AndroidIntentKind
{
    /// <summary>Nothing to do.</summary>
    None,

    /// <summary>Install a package that was shared with the app.</summary>
    InstallPackage,

    /// <summary>Connect to an Xbox address supplied through a deep link.</summary>
    Connect
}

/// <summary>The resolved action of an incoming intent.</summary>
internal sealed class AndroidIntentAction
{
    public AndroidIntentKind Kind { get; init; } = AndroidIntentKind.None;

    /// <summary>Local path of the shared package (already materialised).</summary>
    public string? FilePath { get; init; }

    /// <summary>Xbox address from a deep link.</summary>
    public string? Address { get; init; }

    /// <summary>Xbox port from a deep link.</summary>
    public int? Port { get; init; }
}

/// <summary>
/// Turns incoming Android intents into app actions:
/// <list type="bullet">
///   <item><c>ACTION_SEND</c> / <c>ACTION_VIEW</c> with a package document →
///         open the custom install wizard for that file,</item>
///   <item><c>xbvault://connect?address=…&amp;port=…</c> → open the connection
///         view with the address pre-filled.</item>
/// </list>
/// </summary>
internal sealed class AndroidIntentRouter
{
    private static readonly string[] PackageExtensions =
        [".appx", ".msix", ".appxbundle", ".msixbundle", ".zip"];

    private readonly AndroidFilePicker _picker;

    public AndroidIntentRouter(AndroidFilePicker picker) => _picker = picker;

    /// <summary>Resolves the intent, copying shared documents into the cache.</summary>
    public async Task<AndroidIntentAction?> ResolveAsync(Intent? intent)
    {
        if (intent is null)
            return null;

        try
        {
            if (intent.Action == Intent.ActionSend)
                return await ResolveShareAsync(intent).ConfigureAwait(false);

            if (intent.Action == Intent.ActionView)
                return await ResolveViewAsync(intent).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "Android: could not resolve the incoming intent");
        }

        return null;
    }

    private async Task<AndroidIntentAction?> ResolveShareAsync(Intent intent)
    {
        var uri = ExtractSharedUri(intent);
        if (uri is null)
        {
            Logger.Warn("Android: the share intent carried no document");
            return null;
        }

        return await BuildInstallActionAsync(uri).ConfigureAwait(false);
    }

    private async Task<AndroidIntentAction?> ResolveViewAsync(Intent intent)
    {
        var data = intent.Data;
        if (data is null)
            return null;

        // Deep link: xbvault://connect?address=…&port=…
        if (string.Equals(data.Scheme, "xbvault", StringComparison.OrdinalIgnoreCase))
            return BuildDeepLinkAction(data);

        // "Open with" — a document handed to the app.
        if (string.Equals(data.Scheme, "content", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(data.Scheme, "file", StringComparison.OrdinalIgnoreCase))
            return await BuildInstallActionAsync(data).ConfigureAwait(false);

        return null;
    }

    private async Task<AndroidIntentAction?> BuildInstallActionAsync(global::Android.Net.Uri uri)
    {
        var picked = await _picker.MaterializeAsync(uri).ConfigureAwait(false);
        if (picked is null)
            return null;

        if (!IsPackageFile(picked.Name))
        {
            Logger.Warn($"Android: '{picked.Name}' is not a package file — the intent was ignored");
            return null;
        }

        return new AndroidIntentAction
        {
            Kind = AndroidIntentKind.InstallPackage,
            FilePath = picked.LocalPath
        };
    }

    private static AndroidIntentAction? BuildDeepLinkAction(global::Android.Net.Uri data)
    {
        var host = data.Host ?? string.Empty;
        var path = data.Path ?? string.Empty;

        if (!host.Equals("connect", StringComparison.OrdinalIgnoreCase) &&
            !path.Equals("/connect", StringComparison.OrdinalIgnoreCase))
        {
            Logger.Warn($"Android: unsupported deep link '{data}'");
            return null;
        }

        var address = data.GetQueryParameter("address")
            ?? data.GetQueryParameter("ip")
            ?? data.GetQueryParameter("host");
        var portRaw = data.GetQueryParameter("port");

        int? port = null;
        if (!string.IsNullOrWhiteSpace(portRaw) && int.TryParse(portRaw, out var parsed))
            port = parsed;

        if (string.IsNullOrWhiteSpace(address))
        {
            Logger.Warn("Android: the deep link carried no address");
            return null;
        }

        return new AndroidIntentAction
        {
            Kind = AndroidIntentKind.Connect,
            Address = address,
            Port = port
        };
    }

    private static global::Android.Net.Uri? ExtractSharedUri(Intent intent)
    {
        var clip = intent.ClipData;
        if (clip is not null && clip.ItemCount > 0)
        {
            var clipUri = clip.GetItemAt(0)?.Uri;
            if (clipUri is not null)
                return clipUri;
        }

#pragma warning disable CS0618 // GetParcelableExtra(string) is the portable variant
        var extra = intent.GetParcelableExtra(Intent.ExtraStream);
#pragma warning restore CS0618
        if (extra is global::Android.Net.Uri extraUri)
            return extraUri;

        return intent.Data;
    }

    private static bool IsPackageFile(string name)
    {
        foreach (var extension in PackageExtensions)
        {
            if (name.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
