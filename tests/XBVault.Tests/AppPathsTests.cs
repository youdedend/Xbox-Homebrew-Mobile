using System.IO;

namespace XBVault.Tests;

/// <summary>
/// Covers the platform-aware path resolution that the Android port relies on.
/// </summary>
public class AppPathsTests : IDisposable
{
    private readonly string _root;

    public AppPathsTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "xbvault-app-paths", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        AppPaths.Reset();
        try
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }
        catch
        {
            // best-effort cleanup
        }
    }

    [Fact]
    public void Configure_UsesTheGivenDirectories()
    {
        var appData = Path.Combine(_root, "files");
        var cache = Path.Combine(_root, "cache");

        AppPaths.Configure(appData, localDataDir: appData, cacheDir: cache, tempDir: Path.Combine(cache, "tmp"));

        Assert.True(AppPaths.HasPlatformOverride);
        Assert.Equal(appData, AppPaths.AppDataDir);
        Assert.Equal(cache, AppPaths.CacheDir);
        Assert.Equal(Path.Combine(cache, "tmp"), AppPaths.TempDir);
        Assert.Equal(Path.Combine(appData, "logs"), AppPaths.LogDir);
        Assert.Equal(Path.Combine(appData, "settings.json"), AppPaths.SettingsPath);
    }

    [Fact]
    public void Configure_WithoutTempDir_DerivesItFromTheCache()
    {
        var appData = Path.Combine(_root, "files");
        var cache = Path.Combine(_root, "cache");

        AppPaths.Configure(appData, localDataDir: appData, cacheDir: cache);

        Assert.Equal(Path.Combine(cache, "tmp"), AppPaths.TempDir);
    }

    [Fact]
    public void Configure_TrimsTrailingSeparators()
    {
        var appData = Path.Combine(_root, "files") + Path.DirectorySeparatorChar;

        AppPaths.Configure(appData);

        Assert.Equal(Path.Combine(_root, "files"), AppPaths.AppDataDir);
    }

    [Fact]
    public void Reset_FallsBackToTheDesktopDefaults()
    {
        AppPaths.Configure(Path.Combine(_root, "files"));
        Assert.True(AppPaths.HasPlatformOverride);

        AppPaths.Reset();

        Assert.False(AppPaths.HasPlatformOverride);
        Assert.False(string.IsNullOrWhiteSpace(AppPaths.AppDataDir));
        Assert.EndsWith("XBVault", AppPaths.AppDataDir);
    }

    [Fact]
    public void TempFile_StaysInsideTheTempDirectory()
    {
        var cache = Path.Combine(_root, "cache");
        AppPaths.Configure(Path.Combine(_root, "files"), cacheDir: cache);

        var path = AppPaths.TempFile("package.appx");

        Assert.StartsWith(AppPaths.TempDir, path);
        Assert.EndsWith("package.appx", path);
    }

    [Fact]
    public void TempFile_SanitisesTheFileName()
    {
        var cache = Path.Combine(_root, "cache");
        AppPaths.Configure(Path.Combine(_root, "files"), cacheDir: cache);

        var path = AppPaths.TempFile("../../etc/passwd");

        var fileName = Path.GetFileName(path);
        Assert.DoesNotContain("/", fileName);
        Assert.DoesNotContain("\\", fileName);
        Assert.StartsWith(AppPaths.TempDir, path);
    }

    [Fact]
    public void TempFolder_CreatesTheDirectory()
    {
        var cache = Path.Combine(_root, "cache");
        AppPaths.Configure(Path.Combine(_root, "files"), cacheDir: cache);

        var folder = AppPaths.TempFolder("analysis");

        Assert.True(Directory.Exists(folder));
        Assert.StartsWith(AppPaths.TempDir, folder);
    }

    [Fact]
    public void TempFolder_WithFileName_ReturnsTheFilePath()
    {
        var cache = Path.Combine(_root, "cache");
        AppPaths.Configure(Path.Combine(_root, "files"), cacheDir: cache);

        var path = AppPaths.TempFolder("analysis", "abc123");

        Assert.EndsWith(Path.Combine("analysis", "abc123"), path);
        Assert.True(Directory.Exists(Path.GetDirectoryName(path)));
    }

    [Theory]
    [InlineData("simple.appx", "simple.appx")]
    [InlineData("with space.zip", "with space.zip")]
    [InlineData("sub/dir/file.appx", "sub_dir_file.appx")]
    [InlineData("bad:name.txt", "bad_name.txt")]
    public void SanitizeFileName_KeepsTheNameUsable(string input, string expected)
    {
        Assert.Equal(expected, AppPaths.SanitizeFileName(input));
    }

    [Fact]
    public void SanitizeFileName_EmptyInput_FallsBackToFile()
    {
        Assert.Equal("file", AppPaths.SanitizeFileName(null));
        Assert.Equal("file", AppPaths.SanitizeFileName("   "));
    }

    [Fact]
    public void EnsureDirectory_CreatesTheDirectory()
    {
        var dir = Path.Combine(_root, "created", "nested");

        Assert.True(AppPaths.EnsureDirectory(dir));
        Assert.True(Directory.Exists(dir));
    }

    [Fact]
    public void EnsureDirectory_InvalidPath_ReturnsFalseWithoutThrowing()
    {
        var invalid = Path.Combine(_root, "\0invalid");

        Assert.False(AppPaths.EnsureDirectory(invalid));
    }
}
