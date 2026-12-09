# YouDM — YouTube Downloader (Windows 10 & 11 x64)

Created by **Yassine Boujahd** ([github.com/boujahdyassine](https://github.com/boujahdyassine)) — A modern, native C# (.NET 8 + WPF + MVVM) desktop application for downloading and organizing permitted YouTube videos, public playlists, and public channels.

---

## Architecture & Project Structure

```text
YouTubeDownloader/
├── YouTubeDownloader.sln
├── YouTubeDownloader/
│   ├── App.xaml / App.xaml.cs         # DI container, Serilog bootstrap, exception handling
│   ├── MainWindow.xaml / .cs          # Custom WindowChrome, sidebar navigation, tray integration
│   ├── Models/                        # Domain enums, metadata models, DownloadTaskItem, exceptions
│   ├── ViewModels/                    # CommunityToolkit.Mvvm ViewModels for all 7 views
│   ├── Views/                         # Custom WPF UserControls (Dashboard, NewDownload, Queue, History, Library, Settings, About)
│   ├── Services/                      # Interfaces, DownloadQueueService, FileManagementService, Localization, Theme, Startup, Tray, Updates
│   ├── DownloadEngine/                # YouTubeMetadataService (YoutubeExplode) & YouTubeDownloadEngine (resumable HTTP ranges)
│   ├── MediaProcessing/               # FFmpegMediaProcessor & MetadataTaggingService (TagLibSharp)
│   ├── Data/                          # SqliteStorageRepository (persistent queue & history)
│   ├── Settings/                      # AppSettings & JSON-persisted SettingsService with path validation
│   ├── Helpers/                       # YouTubeUrlParser, FileNameHelper, FormattingHelper, LocExtension
│   ├── Converters/                    # WPF value converters
│   ├── Controls/                      # LucideIcons.xaml & LoadingSpinner control
│   ├── Themes/                        # DarkTheme.xaml, LightTheme.xaml, SharedStyles.xaml
│   ├── Assets/                        # Application icons (app.ico, app.png)
│   ├── Resources/                     # Strings.resx (EN), Strings.fr.resx (FR), Strings.ar.resx (AR with RTL)
│   └── Logging/                       # Rolling Serilog file configuration + query redaction
├── YouTubeDownloader.Tests/           # xUnit + Moq unit tests for parser, queue, settings, and file management
├── installer/YouTubeDownloader.iss    # Inno Setup 6 x64 Windows installer script
└── scripts/publish-release.ps1        # Automated test, self-contained win-x64 publish, and installer script
```

---

## Prerequisites (Windows 10 / 11 Build Machine)

1. **.NET 8 SDK** (x64): https://dotnet.microsoft.com/download/dotnet/8.0
2. **Visual Studio 2022** (with *.NET desktop development* workload) or the .NET CLI.
3. **FFmpeg (`ffmpeg.exe`)**: Required for muxing separate high-definition video/audio streams (1080p/1440p/2160p) and converting audio formats (MP3, M4A, WAV, FLAC).
   - Place `ffmpeg.exe` in your system `PATH`, next to `YouTubeDownloader.exe`, or select it in **Settings → Advanced**.
4. **Inno Setup 6** (optional, for building the Windows installer `.exe`): https://jrsoftware.org/isinfo.php

---

## Build, Test & Package Instructions

### 1. Restore & Run Unit Tests
```powershell
cd YouTubeDownloader
dotnet restore YouTubeDownloader.sln
dotnet test YouTubeDownloader.sln -c Release
```

### 2. Build & Run in Visual Studio or CLI
```powershell
dotnet build YouTubeDownloader/YouTubeDownloader.csproj -c Release -p:Platform=x64
dotnet run --project YouTubeDownloader/YouTubeDownloader.csproj
```

### 3. Publish Self-Contained Windows x64 Release & Installer
```powershell
# Optional: pass -FFmpegExePath to bundle ffmpeg.exe inside the installer
.\scripts\publish-release.ps1 -Configuration Release -Runtime win-x64 -FFmpegExePath "C:\Tools\ffmpeg\bin\ffmpeg.exe"
```

Output locations:
- Self-contained binaries: `artifacts/publish/win-x64/`
- Windows installer executable: `artifacts/installer/YouDM-Setup-x64-1.0.0.exe`

---

## Implemented Features

- **Modern Custom WPF Shell**: Custom `WindowChrome` title bar (minimize, maximize/restore, close, Aero snap, resize, drag), dark default theme (`#101114` / `#17181D` / `#1E2026` / `#8B5CF6`) and optional light theme, accent color presets, and comfortable/compact density.
- **Dashboard**: Real-time totals for videos, playlists, local storage used, active/completed counts, recent downloads list, and empty states.
- **New Download & URL Analysis**: Supports single videos, shorts, public playlists, and public channels (`@handle`, `/channel/`, `/c/`, `/user/`). Dynamically filters available video resolutions/formats from retrieved stream manifests, distinguishes source audio bitrate from target output bitrate, supports subtitles (`.srt`), metadata/thumbnail embedding (`TagLibSharp`), output folder selection, custom filename templates, duplicate avoidance, and playlist order preservation.
- **Download Queue**: Concurrent worker throttling (1–8 simultaneous tasks), live speed, downloaded/total bytes, ETA, true HTTP `Range`-based pause & resume, cancel, retry, remove, open folder, and SQLite queue persistence across restarts.
- **Download History & Local Library**: Persistent SQLite history with search/status filter/sorting/retry, plus local disk library categorized into Videos, Audio, and Playlists with grid/list views and confirmed file deletion.
- **Localization & RTL**: Runtime language switching for **English**, **French**, and **Arabic** (with automatic `RightToLeft` layout flow).
- **Logging & Error Handling**: Typed error categorization (invalid URL, unavailable content, network failures, disk space pre-checks, missing FFmpeg, permissions) logged via Serilog with sensitive query parameter redaction.

---

## Known Limitations & Compliance

- **Build Verification**: This solution was generated in a Linux environment without the .NET 8 Windows Desktop SDK; compilation, xUnit execution, Windows 10/11 runtime testing, and Inno Setup installer generation must be run on Windows using the commands above.
- **FFmpeg Binary**: `ffmpeg.exe` is not redistributed inside the repository; supply your own Windows x64 `ffmpeg.exe` via `PATH`, Settings, or `-FFmpegExePath` during packaging.
- **Responsible Use**: This software does not implement DRM circumvention, authentication bypasses, or access restriction bypasses. Only download content when you have permission and applicable platform terms allow it.
