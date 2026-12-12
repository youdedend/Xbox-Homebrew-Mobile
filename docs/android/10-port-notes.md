---
layout: default
title: Port Notes
---

# Port Notes — what changed in the Android port

This document lists every change made in this repository relative to the
upstream project [marcelofrau/xb-homebrew-vault](https://github.com/marcelofrau/xb-homebrew-vault)
(`main` @ `5145b95`, v2.0.7). It is kept as required by the GNU GPL v3.

---

## 1. Summary

The upstream project already contained a thin Android head
(`XBVault.Android` — 20 files) that hosted the shared Avalonia UI. The port
adds a **complete native Android layer** and fixes the platform assumptions
that made the upstream Android build unreliable.

| Area | Upstream | This port |
|---|---|---|
| Storage locations | `Environment.SpecialFolder` (empty on Android) | `AppPaths` + app-private storage |
| File pickers | Avalonia `StorageProvider` | Storage Access Framework (SAF) |
| Saving files | Native *save* dialog | Automatic `Downloads/XB Homebrew Vault/` |
| Notifications | In-app toasts only | Android notification channels |
| Long installs | Killed when the app is backgrounded | Foreground service with progress |
| Share / open-with | Not supported | `ACTION_SEND` + `ACTION_VIEW` intent filters |
| Deep links | Not supported | `xbvault://connect` |
| Screen handling | — | Keep-screen-on during transfers |
| Signing | Debug key | Fixed key in `signing/` (stable updates) |
| CI | Desktop matrix + one Android job | Android arm64/x64 matrix, release workflow |

---

## 2. New files

### 2.1 `XBVault/Services/AppPaths.cs`

Central, platform-aware directory resolution.

```csharp
public static string AppDataDir { get; }   // settings, logs, overrides
public static string LocalDataDir { get; }  // machine-local data
public static string CacheDir { get; }      // disposable cache
public static string TempDir { get; }       // downloads, SAF copies, archives
public static string LogDir { get; }
public static string SettingsPath { get; }
public static void Configure(string appDataDir, string? localDataDir = null,
                             string? cacheDir = null, string? tempDir = null);
```

**Why:** `Environment.GetFolderPath(SpecialFolder.ApplicationData)` returns an
empty string on Android. `Path.Combine("", "XBVault")` therefore produces the
*relative* path `XBVault`, which resolves against the process working directory
(the read-only `/` on Android). Every write — settings, logs, catalog cache,
thumbnails, temp files — silently failed or was written to the wrong place.

The desktop default keeps the historic behaviour (`%APPDATA%/XBVault`,
`%LOCALAPPDATA%/XBVault/cache`) so existing installs keep working.

### 2.2 `XBVault/Services/PlatformFilePicker.cs`

Platform hook for the file pickers:

```csharp
public sealed record PickedFile(string LocalPath, string Name, long Size);
public sealed class FileOpenRequest { Title, AllowMultiple, MimeTypes, Extensions }
public sealed class FileSaveRequest { Title, SuggestedFileName, MimeType }
public sealed class FileSaveTarget { LocalPath, DestinationPath, CommitAsync }

public static class PlatformFilePicker
{
    public static Func<FileOpenRequest, Task<IReadOnlyList<PickedFile>>>? OpenFilesAsync { get; set; }
    public static Func<FileSaveRequest, Task<FileSaveTarget?>>? SaveFileAsync { get; set; }
    public static Func<Task<string?>>? PickFolderAsync { get; set; }
}
```

**Why:** Avalonia's `StorageProvider` is not functional on Android. The shared
code now asks the platform first and only falls back to `StorageProvider` when
no platform implementation is installed (desktop).

### 2.3 `XBVault.Android/AndroidPlatform.cs`

Bootstrap that runs **before** Avalonia creates the application. It is called
from `AndroidApp.OnCreate` (the application object is created before the first
activity, so this is the earliest safe moment) and again from
`MainActivity.OnCreate` — the call is idempotent.

- configures `AppPaths` from `Context.FilesDir` / `Context.CacheDir`;
- creates the notification channels;
- points `NotificationCenterService.PlatformSink` at the Android shade;
- installs the SAF file picker (from the activity, which owns the result
  callbacks).

### 2.4 `XBVault.Android/AndroidFilePicker.cs`

Storage Access Framework implementation:

- `ACTION_OPEN_DOCUMENT` with MIME/extension filters and multi-select;
- every picked document is **copied into the app cache** so the shared code
  always works with plain local paths;
- display name and size are read through `OpenableColumns`;
- saving is **not** a dialog any more: `SaveAsync` stages the payload in the
  app cache and returns a target that publishes it in the public Downloads
  collection (see `AndroidDownloadsStore`).

### 2.4a `XBVault.Android/AndroidDownloadsStore.cs`

Stores every saved document in `Downloads/XB Homebrew Vault/`:

- **Android 10+** — the file is inserted into `MediaStore.Downloads` with
  `RELATIVE_PATH = Download/XB Homebrew Vault` and `IS_PENDING = 1`. The entry
  is released (`IS_PENDING = 0`) after the payload was written, so a
  half-written file never shows up in the file manager. No permission is
  required — the app owns the files it adds.
- **Android 6–9** — the file is written directly into
  `/sdcard/Download/XB Homebrew Vault`; the legacy `WRITE_EXTERNAL_STORAGE`
  permission is requested at runtime by `MainActivity`.
- The MIME type is derived from the file name (`MimeTypes.ForFileName`), and an
  existing file is never overwritten: the new entry is called `name (1).ext`.

### 2.5 `XBVault.Android/AndroidNotifications.cs`

- two channels: `xbvault_installs` (low) and `xbvault_general` (default);
- `POST_NOTIFICATIONS` runtime permission handling for Android 13+;
- `BigTextStyle` notifications that open the app when tapped;
- a toast that names the folder a saved file was stored in.

### 2.6 `XBVault.Android/InstallForegroundService.cs`

A `dataSync` foreground service that keeps the process alive during long
installs/uploads and shows the progress in an ongoing notification.

### 2.7 `XBVault.Android/AndroidIntentRouter.cs`

Turns incoming intents into app actions:

| Intent | Result |
|---|---|
| `ACTION_SEND` + package document | materialise the file, open the custom install wizard |
| `ACTION_VIEW` + `content://` document | same |
| `ACTION_VIEW` + `xbvault://connect?address=…&port=…` | pre-fill the connection and connect |

### 2.8 `XBVault.Android/Resources/drawable/ic_stat_xbvault.png`

Notification small icon (48×48, white on transparent).

### 2.9 `tools/cs-syntax-check.py`

Tree-sitter based syntax checker used by CI to parse every C# file.

---

## 3. Modified files (shared project)

| File | Change |
|---|---|
| `XBVault/Services/SettingsService.cs` | uses `AppPaths.AppDataDir` / `AppPaths.SettingsPath` |
| `XBVault/Services/CacheService.cs` | uses `AppPaths.CacheDir` |
| `XBVault/Services/Logger.cs` | logs to `AppPaths.LogDir` |
| `XBVault/Services/LocalOverrideService.cs` | uses `AppPaths.AppDataDir` |
| `XBVault/Services/PreFlightChecker.cs` | health check uses `AppPaths` |
| `XBVault/Services/CatalogApiService.cs` | catalog cache uses `AppPaths.CacheDir` |
| `XBVault/Services/PackageInstallService.cs` | package analysis extracts into `AppPaths.TempFolder` |
| `XBVault/Services/UpdateVersionCache.cs` | uses `AppPaths.CacheDir` |
| `XBVault/Services/LogShareService.cs` | zip staging in `AppPaths.TempFile` |
| `XBVault/Services/SftpTransferService.cs` | extraction in `AppPaths.TempFolder` |
| `XBVault/Services/NotificationCenterService.cs` | new `PlatformSink` hook forwarded from `AddActive` |
| `XBVault/ViewModels/SettingsViewModel.cs` | uses `AppPaths.AppDataDir` |
| `XBVault/ViewModels/CustomInstallViewModel.cs` | uses `AppPaths.TempFolder` |
| `XBVault/ViewModels/FileExplorerViewModel.cs` | uses `AppPaths.TempFolder`; new `PendingSavePlatformTarget` / `PendingSaveDestination` properties |
| `XBVault/ViewModels/UsbPermissionViewModel.cs` | uses `AppPaths.TempFolder` |
| `XBVault/Services/MobileUiActions.cs` | platform picker for package/dependency/save/folder; temp paths via `AppPaths`; public `ShowCustomInstallWithFileAsync` and `ApplyDeepLinkConnectionAsync`; exposes `Services` |
| `XBVault/Services/MimeTypes.cs` | maps a file name to its MIME type (used when a document is published) |
| `XBVault/Views/MobileFileExplorerView.axaml.cs` | SAF upload of files and ZIP archives |
| `XBVault/Views/MobileLogsView.axaml.cs` | export of the log archive (`SaveLogsWithPlatformAsync`) into the Downloads folder |
| `XBVault/App.axaml.cs` | exposes `AndroidUi` and `AndroidUiReady` so the Android head can react to intents |

---

## 4. Modified files (Android head)

| File | Change |
|---|---|
| `XBVault.Android/MainActivity.cs` | platform bootstrap, intent handling, activity-result plumbing for the SAF pickers, runtime permission for the legacy storage, install-progress hook, keep-screen-on |
| `XBVault.Android/AndroidManifest.xml` | notification + foreground-service + wake-lock permissions, legacy storage permission (API ≤ 28) |
| `XBVault.Android/Resources/drawable/ic_stat_xbvault.png` | new notification icon |

---

## 5. New infrastructure

| Path | Purpose |
|---|---|
| `build/build-android.sh` / `.ps1` | build the APK (arm64 / x64 / both) signed with the fixed key of the repository |
| `build/run-android.sh` / `.ps1` | build + install + launch on a device |
| `.github/workflows/android.yml` | APK matrix + syntax check |
| `.github/workflows/ci.yml` | shared/desktop build, unit tests, formatting |
| `.github/workflows/release.yml` | signed APK published to a GitHub release |
| `tools/cs-syntax-check.py` | tree-sitter syntax checker |
| `ATTRIBUTION.md` | GPL compliance and third-party credits |
| `README.md` | Arabic + English documentation of the port |
| `signing/` | the fixed release keystore, its metadata and the rationale behind a repository key |

---

## 6. Known limitations

- **Folder upload / “download into a folder”** — Android hands out a tree URI
  without a local path, so only file and ZIP selection are offered. Downloads
  are stored in `Downloads/XB Homebrew Vault/` instead.
- **USB permission wizard** and **loopback exemption** remain Windows-only:
  both need `icacls`/system commands that do not exist on Android.
- **Inspector (XRay)** works over TCP and is therefore available on Android.
