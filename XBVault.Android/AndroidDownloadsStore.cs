using System;
using System.IO;
using System.Threading.Tasks;
using Android.Content;
using Android.Provider;
using XBVault.Services;

namespace XBVault.Android;

/// <summary>
/// Stores the saved documents in the public <c>Downloads</c> collection, inside
/// a folder that is named after the application.
/// <para>
/// Android 10 and newer publish the file through the <c>MediaStore</c>: the
/// entry is inserted as "pending" and released when the payload is complete,
/// so a half-written file never shows up in the file manager. Older releases
/// write directly into <c>/sdcard/Download/XB Homebrew Vault</c>, which needs
/// the legacy storage permission.
/// </para>
/// </summary>
internal sealed class AndroidDownloadsStore
{
    /// <summary>The folder inside the Downloads collection that receives every file.</summary>
    internal const string FolderName = "XB Homebrew Vault";

    /// <summary>The relative path used by the MediaStore (Android 10+).</summary>
    internal const string RelativePath = "Download/" + FolderName;

    private readonly ContentResolver _resolver;
    private readonly Func<Task<bool>>? _ensureLegacyPermission;

    /// <summary>Creates the store.</summary>
    public AndroidDownloadsStore(Context context, Func<Task<bool>>? ensureLegacyPermission = null)
    {
        if (context is null)
            throw new ArgumentNullException(nameof(context));

        _resolver = context.ContentResolver
            ?? throw new InvalidOperationException("The context has no content resolver.");
        _ensureLegacyPermission = ensureLegacyPermission;
    }

    /// <summary>The folder as the user sees it in the file manager.</summary>
    internal static string DisplayFolder => "Downloads/" + FolderName;

    /// <summary>
    /// Copies a staged file into the Downloads collection and returns the
    /// location of the stored document, for example
    /// <c>XB Homebrew Vault/package.zip</c>.
    /// </summary>
    public async Task<string> SaveAsync(string sourcePath, string fileName, string mimeType)
    {
        if (global::Android.OS.Build.VERSION.SdkInt >= global::Android.OS.BuildVersionCodes.Q)
            return await SaveWithMediaStoreAsync(sourcePath, fileName, mimeType).ConfigureAwait(false);

        return await SaveToPublicFolderAsync(sourcePath, fileName).ConfigureAwait(false);
    }

    /// <summary>
    /// Publishes the file through the MediaStore (Android 10+). No storage
    /// permission is required: the app owns the files it adds.
    /// </summary>
#pragma warning disable CA1416 // The Downloads collection of the MediaStore needs Android 10
    private async Task<string> SaveWithMediaStoreAsync(string sourcePath, string fileName, string mimeType)
    {
        var displayName = PickFreeName(fileName);

        var values = new ContentValues();
        values.Put(MediaStore.IMediaColumns.DisplayName, displayName);
        values.Put(MediaStore.IMediaColumns.MimeType, mimeType);
        values.Put(MediaStore.IMediaColumns.RelativePath, RelativePath);
        values.Put(MediaStore.IMediaColumns.IsPending, 1);

        var uri = _resolver.Insert(MediaStore.Downloads.ExternalContentUri, values);
        if (uri is null)
            throw new IOException("The Downloads collection did not accept the new file.");

        try
        {
            using (var output = _resolver.OpenOutputStream(uri))
            {
                if (output is null)
                    throw new IOException("The new file could not be opened for writing.");

                await using var input = File.OpenRead(sourcePath);
                await input.CopyToAsync(output).ConfigureAwait(false);
                await output.FlushAsync().ConfigureAwait(false);
            }

            // Releasing the entry makes it visible in the file manager.
            var published = new ContentValues();
            published.Put(MediaStore.IMediaColumns.IsPending, 0);
            _resolver.Update(uri, published, null, null);
        }
        catch
        {
            try { _resolver.Delete(uri, null, null); } catch { /* best-effort cleanup */ }
            throw;
        }

        return $"{FolderName}/{displayName}";
    }

    /// <summary>
    /// Writes the file directly into the public Downloads folder (Android 6 to
    /// 9). The legacy storage permission is required for that.
    /// </summary>
    private async Task<string> SaveToPublicFolderAsync(string sourcePath, string fileName)
    {
        if (_ensureLegacyPermission is not null &&
            !await _ensureLegacyPermission().ConfigureAwait(false))
        {
            throw new UnauthorizedAccessException(
                "The storage permission is required to save files in the Downloads folder.");
        }

        var downloads = global::Android.OS.Environment.GetExternalStoragePublicDirectory(
            global::Android.OS.Environment.DirectoryDownloads);
        if (downloads is null)
            throw new IOException("The public Downloads folder is not available.");

        var folder = Path.Combine(downloads.AbsolutePath, FolderName);
        Directory.CreateDirectory(folder);

        var target = Path.Combine(folder, fileName);
        var stem = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var index = 1;
        while (File.Exists(target))
        {
            target = Path.Combine(folder, $"{stem} ({index}){extension}");
            index++;
        }

        await using (var input = File.OpenRead(sourcePath))
        await using (var output = File.Create(target))
        {
            await input.CopyToAsync(output).ConfigureAwait(false);
            await output.FlushAsync().ConfigureAwait(false);
        }

        return $"{FolderName}/{Path.GetFileName(target)}";
    }

    /// <summary>
    /// Returns a file name that is not used yet inside the target folder, so a
    /// second download never overwrites the first one.
    /// </summary>
    private string PickFreeName(string fileName)
    {
        var stem = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var candidate = fileName;

        for (var index = 1; index < 100; index++)
        {
            if (!Exists(candidate))
                return candidate;

            candidate = $"{stem} ({index}){extension}";
        }

        return $"{stem} ({Guid.NewGuid():N}){extension}";
    }

    /// <summary>True when the folder already holds a file with that name.</summary>
    private bool Exists(string displayName)
    {
        try
        {
            using var cursor = _resolver.Query(
                MediaStore.Downloads.ExternalContentUri,
                [MediaStore.IMediaColumns.DisplayName],
                $"{MediaStore.IMediaColumns.RelativePath} = ? AND {MediaStore.IMediaColumns.DisplayName} = ?",
                [RelativePath, displayName],
                null);

            return cursor is not null && cursor.MoveToFirst();
        }
        catch (Exception ex)
        {
            Logger.Debug($"Android: could not check for an existing '{displayName}': {ex.Message}");
            return false;
        }
    }
#pragma warning restore CA1416
}
