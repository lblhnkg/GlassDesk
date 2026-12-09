# GlassDesk

GlassDesk is a Windows 11 desktop folder organizer. It places a resizable container over the desktop and lets you browse and organize the files in a chosen folder.

This repository contains the source code for the current beta. Desktop wallpaper transparency, dynamic wallpaper compatibility, and Explorer desktop layering are still under evaluation; the current build should be treated as a functional test build, not a finished Liquid Glass experience.

## Download and run

1. Download the [Windows 11 x64 beta package](https://github.com/lblhnkg/GlassDesk/releases/download/v0.1.0-beta/GlassDesk-win-x64-v010beta.zip) from [Releases](https://github.com/lblhnkg/GlassDesk/releases).
2. Extract the ZIP file to a folder.
3. Open the extracted folder and run `GlassDesk.exe`.
4. On first launch, choose a folder to display. Read the [user guide](docs/USER_GUIDE.md) for the controls and file operations.

GlassDesk does not currently install itself or start automatically with Windows. Keep the extracted files together when running the app.

## What you can test

- Choose one folder and view its direct files and subfolders.
- Resize the container and switch between compact and expanded views.
- Drag files or folders from File Explorer into the container, review the move preview, and confirm or cancel.
- Undo the most recent confirmed move batch.

The beta can move real files after you confirm a move. For testing, use a dedicated test folder with disposable files and verify the preview before confirming.

## Known limitations

- Windows 11 x64 only.
- One container and one selected folder are supported.
- Desktop wallpaper transparency, dynamic wallpapers, desktop layering, and performance have not yet been validated across Windows 11 systems.
- This is a beta build; report issues and compatibility details through the [feedback tracker](https://github.com/lblhnkg/GlassDesk/issues/1).

## User guide

See [GlassDesk 使用引导](docs/USER_GUIDE.md) for first-run setup, resizing, overflow, file moves, undo, and current limitations.

## Build from source

Install the .NET SDK and Windows App SDK prerequisites for WinUI 3. From the repository root, run:

```powershell
dotnet restore src/GlassDesk/GlassDesk.csproj --configfile NuGet.Config
dotnet build src/GlassDesk/GlassDesk.csproj --no-restore -p:Platform=x64
```

## Package checksum

SHA-256: `F885BEF02691F9FD7002910B91A8F5AE2B4D9C90D8ADF6B6DA875B7F350A721E`
