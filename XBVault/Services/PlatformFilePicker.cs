#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace XBVault.Services;

/// <summary>
/// A file the user picked. The content is always reachable through a local
/// path — on Android the Storage Access Framework URI is materialised into
/// the app cache first, so the shared code never has to deal with
/// <c>content://</c> URIs.
/// </summary>
public sealed class PickedFile
{
    /// <summary>Absolute path of the materialised local copy.</summary>
    public string LocalPath { get; init; } = string.Empty;

    /// <summary>Display name of the file.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Size in bytes (0 when unknown).</summary>
    public long Size { get; init; }
}

/// <summary>Describes an "open file" flow.</summary>
public sealed class FileOpenRequest
{
    /// <summary>Title shown by the platform picker.</summary>
    public string Title { get; init; } = "Select file";

    /// <summary>Allow selecting more than one file.</summary>
    public bool AllowMultiple { get; init; }

    /// <summary>
    /// MIME types offered by the platform picker. The first entry is used as
    /// the primary intent type, the rest are added as alternatives.
    /// </summary>
    public string[] MimeTypes { get; init; } = ["*/*"];

    /// <summary>File extensions (with dot) the platform picker should filter on.</summary>
    public string[] Extensions { get; init; } = [];
}

/// <summary>Describes a "save file" flow.</summary>
public sealed class FileSaveRequest
{
    /// <summary>Title shown by the platform picker.</summary>
    public string Title { get; init; } = "Save file";

    /// <summary>Pre-filled file name.</summary>
    public string SuggestedFileName { get; init; } = string.Empty;

    /// <summary>MIME type of the produced document.</summary>
    public string MimeType { get; init; } = "application/octet-stream";
}

/// <summary>
/// A destination produced by the platform picker. The shared code writes the
/// payload into <see cref="LocalPath"/> and then calls <see cref="CommitAsync"/>
/// to copy the bytes into the document the user chose.
/// </summary>
public sealed class FileSaveTarget
{
    /// <summary>Temporary path the payload should be written to.</summary>
    public string LocalPath { get; init; } = string.Empty;

    /// <summary>
    /// Human readable location of the saved document, for example
    /// <c>Downloads/XB Homebrew Vault/package.zip</c>. It is shown in the UI
    /// so the user knows where the file ended up. Empty when the platform does
    /// not know the final location.
    /// </summary>
    public string DestinationPath { get; init; } = string.Empty;

    /// <summary>Finalises the save (Android: copies into the picked document).</summary>
    public Func<Task>? CommitAsync { get; init; }
}

/// <summary>
/// Platform hook for the file pickers.
/// <para>
/// The desktop shell leaves these hooks unset and uses Avalonia's
/// <c>StorageProvider</c> instead. The Android head installs a Storage Access
/// Framework implementation, because Avalonia's storage provider is not
/// functional on Android.
/// </para>
/// </summary>
public static class PlatformFilePicker
{
    /// <summary>Opens the platform "pick file" flow. Null when unsupported.</summary>
    public static Func<FileOpenRequest, Task<IReadOnlyList<PickedFile>>>? OpenFilesAsync { get; set; }

    /// <summary>
    /// Opens the platform "save file" flow. Null when unsupported.
    /// <para>
    /// The Android implementation does not show a dialog: it always saves into
    /// the public <c>Downloads</c> collection, inside a folder named after the
    /// application.
    /// </para>
    /// </summary>
    public static Func<FileSaveRequest, Task<FileSaveTarget?>>? SaveFileAsync { get; set; }

    /// <summary>Opens the platform "pick folder" flow. Null when unsupported.</summary>
    public static Func<Task<string?>>? PickFolderAsync { get; set; }

    /// <summary>True when a platform implementation is installed.</summary>
    public static bool IsAvailable => OpenFilesAsync is not null || SaveFileAsync is not null;

    /// <summary>
    /// Describes where a saved document ended up. Falls back to the file name
    /// when the platform did not report a location.
    /// </summary>
    public static string DescribeDestination(FileSaveTarget target)
    {
        if (target is null)
            return string.Empty;

        if (!string.IsNullOrWhiteSpace(target.DestinationPath))
            return target.DestinationPath;

        return string.IsNullOrWhiteSpace(target.LocalPath)
            ? string.Empty
            : Path.GetFileName(target.LocalPath);
    }
}
