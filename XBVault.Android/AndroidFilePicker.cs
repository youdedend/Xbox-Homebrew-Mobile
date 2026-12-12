using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Android.Content;
using Android.Provider;
using XBVault.Services;

namespace XBVault.Android;

/// <summary>
/// Native file picker backed by the Storage Access Framework.
/// <para>
/// Avalonia's <c>StorageProvider</c> is not functional on Android, so the
/// shared code asks this picker for files. Every picked document is copied into
/// the app cache first, so the rest of the app always works with plain local
/// paths.
/// </para>
/// </summary>
internal sealed class AndroidFilePicker
{
    private readonly MainActivity _activity;
    private readonly ContentResolver _resolver;

    public AndroidFilePicker(MainActivity activity)
    {
        _activity = activity;
        _resolver = activity.ContentResolver
            ?? throw new InvalidOperationException("The activity has no content resolver.");
    }

    /// <summary>Opens the "open document" flow and materialises the selection.</summary>
    public async Task<IReadOnlyList<PickedFile>> OpenAsync(FileOpenRequest request)
    {
        var uris = await PickDocumentsAsync(request).ConfigureAwait(false);
        var results = new List<PickedFile>();

        foreach (var uri in uris)
        {
            var picked = await MaterializeAsync(uri).ConfigureAwait(false);
            if (picked is not null)
                results.Add(picked);
        }

        return results;
    }

    /// <summary>Opens the "create document" flow and returns a staging target.</summary>
    public async Task<FileSaveTarget?> SaveAsync(FileSaveRequest request)
    {
        var uri = await CreateDocumentAsync(request).ConfigureAwait(false);
        if (uri is null)
            return null;

        var suggested = string.IsNullOrWhiteSpace(request.SuggestedFileName)
            ? "download.bin"
            : request.SuggestedFileName;
        var staging = AppPaths.TempFile(suggested);

        return new FileSaveTarget
        {
            LocalPath = staging,
            CommitAsync = async () =>
            {
                await using var input = File.OpenRead(staging);
                using var output = _resolver.OpenOutputStream(uri)
                    ?? throw new IOException("The selected document could not be opened for writing.");
                await CopyAsync(input, output);
            }
        };
    }

    /// <summary>
    /// Folder selection. Android hands out a tree URI that has no local path,
    /// so a local folder cannot be provided — the caller falls back to a file
    /// or archive selection.
    /// </summary>
    public Task<string?> PickFolderAsync()
    {
        Logger.Info("Android: folder selection is not supported — use a file or ZIP selection instead");
        return Task.FromResult<string?>(null);
    }

    private async Task<List<global::Android.Net.Uri>> PickDocumentsAsync(FileOpenRequest request)
    {
        var completion = new TaskCompletionSource<List<global::Android.Net.Uri>>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        _activity.PendingOpenResult = completion;

        try
        {
            var intent = new Intent(Intent.ActionOpenDocument);
            intent.AddCategory(Intent.CategoryOpenable);
            intent.SetType(ResolveMimeType(request));

            if (request.MimeTypes.Length > 1)
                intent.PutExtra(Intent.ExtraMimeTypes, request.MimeTypes);

            if (request.AllowMultiple)
                intent.PutExtra(Intent.ExtraAllowMultiple, true);

            intent.AddFlags(ActivityFlags.GrantReadUriPermission);

            _activity.StartActivityForResult(intent, MainActivity.FilePickerRequestCode);
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "Android: could not start the document picker");
            _activity.PendingOpenResult = null;
            completion.TrySetResult([]);
        }

        return await completion.Task.ConfigureAwait(false);
    }

    private async Task<global::Android.Net.Uri?> CreateDocumentAsync(FileSaveRequest request)
    {
        var completion = new TaskCompletionSource<global::Android.Net.Uri?>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        _activity.PendingSaveResult = completion;

        try
        {
            var intent = new Intent(Intent.ActionCreateDocument);
            intent.AddCategory(Intent.CategoryOpenable);
            intent.SetType(string.IsNullOrWhiteSpace(request.MimeType)
                ? "application/octet-stream"
                : request.MimeType);
            intent.PutExtra(Intent.ExtraTitle, AppPaths.SanitizeFileName(request.SuggestedFileName));
            intent.AddFlags(ActivityFlags.GrantWriteUriPermission);

            _activity.StartActivityForResult(intent, MainActivity.FileSaveRequestCode);
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "Android: could not start the save dialog");
            _activity.PendingSaveResult = null;
            completion.TrySetResult(null);
        }

        return await completion.Task.ConfigureAwait(false);
    }

    /// <summary>Copies a content URI into the app cache and returns the local copy.</summary>
    public async Task<PickedFile?> MaterializeAsync(global::Android.Net.Uri uri)
    {
        try
        {
            var displayName = QueryDisplayName(uri) ?? "file";
            var size = QuerySize(uri);

            var folder = AppPaths.TempFolder("picked");
            var fileName = AppPaths.SanitizeFileName(displayName);
            var target = Path.Combine(folder, fileName);

            if (File.Exists(target))
            {
                var stem = Path.GetFileNameWithoutExtension(fileName);
                var extension = Path.GetExtension(fileName);
                target = Path.Combine(folder, $"{stem}_{Guid.NewGuid():N}{extension}");
            }

            using (var input = _resolver.OpenInputStream(uri))
            {
                if (input is null)
                {
                    Logger.Warn($"Android: could not open the selected document ({uri})");
                    return null;
                }

                await using var output = File.Create(target);
                await CopyAsync(input, output);
            }

            Logger.Info($"Android: picked '{displayName}' → {target}");
            return new PickedFile
            {
                LocalPath = target,
                Name = Path.GetFileName(target),
                Size = size
            };
        }
        catch (Exception ex)
        {
            Logger.Error(ex, $"Android: could not materialise {uri}");
            return null;
        }
    }

    /// <summary>Copies a Java stream into a managed stream.</summary>
    private static async Task CopyAsync(Java.IO.InputStream input, Stream output)
    {
        var buffer = new byte[81920];
        int read;
        while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
            await output.WriteAsync(buffer, 0, read);
        await output.FlushAsync();
    }

    /// <summary>Copies a managed stream into a Java stream.</summary>
    private static async Task CopyAsync(Stream input, Java.IO.OutputStream output)
    {
        var buffer = new byte[81920];
        int read;
        while ((read = await input.ReadAsync(buffer, 0, buffer.Length)) > 0)
            output.Write(buffer, 0, read);
        output.Flush();
    }

    private string? QueryDisplayName(global::Android.Net.Uri uri)
    {
        try
        {
            using var cursor = _resolver.Query(uri, [OpenableColumns.DisplayName], null, null, null);
            if (cursor is null || !cursor.MoveToFirst())
                return null;

            var index = cursor.GetColumnIndex(OpenableColumns.DisplayName);
            return index >= 0 ? cursor.GetString(index) : null;
        }
        catch (Exception ex)
        {
            Logger.Debug($"Android: could not read the display name of {uri}: {ex.Message}");
            return null;
        }
    }

    private long QuerySize(global::Android.Net.Uri uri)
    {
        try
        {
            using var cursor = _resolver.Query(uri, [OpenableColumns.Size], null, null, null);
            if (cursor is null || !cursor.MoveToFirst())
                return 0;

            var index = cursor.GetColumnIndex(OpenableColumns.Size);
            return index >= 0 ? cursor.GetLong(index) : 0;
        }
        catch (Exception ex)
        {
            Logger.Debug($"Android: could not read the size of {uri}: {ex.Message}");
            return 0;
        }
    }

    private static string ResolveMimeType(FileOpenRequest request)
    {
        if (request.MimeTypes.Length == 0)
            return "*/*";

        var primary = request.MimeTypes[0];
        return string.IsNullOrWhiteSpace(primary) ? "*/*" : primary;
    }
}
