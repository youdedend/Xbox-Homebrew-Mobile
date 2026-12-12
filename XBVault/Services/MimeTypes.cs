#nullable enable
using System;
using System.IO;

namespace XBVault.Services;

/// <summary>
/// Maps a file name to a MIME type.
/// <para>
/// The saved documents are announced to the system (Android's
/// <c>MediaStore</c> stores the MIME type next to the file), so a package that
/// arrives from the Xbox must not be stored as a generic blob: the file
/// manager shows the type, and "install with…" only works for a known type.
/// </para>
/// </summary>
public static class MimeTypes
{
    /// <summary>The type used when nothing more specific is known.</summary>
    public const string Default = "application/octet-stream";

    /// <summary>Resolves the MIME type of a file name.</summary>
    public static string ForFileName(string? fileName, string fallback = Default)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return fallback;

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            ".svg" => "image/svg+xml",
            ".zip" => "application/zip",
            ".appx" => "application/vnd.ms-appx",
            ".appxbundle" => "application/vnd.ms-appxbundle",
            ".msix" => "application/msix",
            ".msixbundle" => "application/msixbundle",
            ".xml" => "application/xml",
            ".json" => "application/json",
            ".txt" or ".log" => "text/plain",
            ".mp4" => "video/mp4",
            ".webm" => "video/webm",
            ".pdf" => "application/pdf",
            _ => fallback
        };
    }
}
