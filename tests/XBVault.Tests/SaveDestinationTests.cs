namespace XBVault.Tests;

/// <summary>
/// Covers the automatic saving contract of the Android port: the MIME type of
/// a stored document and the description of the destination the user sees.
/// </summary>
public class MimeTypesTests
{
    [Theory]
    [InlineData("package.appx", "application/vnd.ms-appx")]
    [InlineData("bundle.appxbundle", "application/vnd.ms-appxbundle")]
    [InlineData("archive.zip", "application/zip")]
    [InlineData("shot.png", "image/png")]
    [InlineData("photo.JPEG", "image/jpeg")]
    [InlineData("xbvault-logs-2026-01-01-101010.zip", "application/zip")]
    public void ForFileName_resolves_the_known_types(string fileName, string expected)
    {
        Assert.Equal(expected, MimeTypes.ForFileName(fileName));
    }

    [Fact]
    public void ForFileName_falls_back_for_an_unknown_extension()
    {
        Assert.Equal(MimeTypes.Default, MimeTypes.ForFileName("payload.unknown"));
    }

    [Fact]
    public void ForFileName_uses_the_given_fallback()
    {
        Assert.Equal("application/zip", MimeTypes.ForFileName("payload.unknown", "application/zip"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ForFileName_handles_a_missing_name(string? fileName)
    {
        Assert.Equal(MimeTypes.Default, MimeTypes.ForFileName(fileName));
    }
}

/// <summary>
/// The platform save target reports where the document was stored, so the UI
/// can tell the user where the file ended up.
/// </summary>
public class FileSaveTargetTests
{
    [Fact]
    public void DescribeDestination_uses_the_reported_location()
    {
        var target = new FileSaveTarget
        {
            LocalPath = "/data/cache/tmp/package.appx",
            DestinationPath = "Downloads/XB Homebrew Vault/package.appx"
        };

        Assert.Equal(
            "Downloads/XB Homebrew Vault/package.appx",
            PlatformFilePicker.DescribeDestination(target));
    }

    [Fact]
    public void DescribeDestination_falls_back_to_the_file_name()
    {
        var target = new FileSaveTarget { LocalPath = "/data/cache/tmp/package.appx" };

        Assert.Equal("package.appx", PlatformFilePicker.DescribeDestination(target));
    }

    [Fact]
    public void DescribeDestination_handles_an_empty_target()
    {
        Assert.Equal(string.Empty, PlatformFilePicker.DescribeDestination(new FileSaveTarget()));
    }
}
