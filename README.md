# ExplorerRestore

ExplorerRestore is a WinUI 3 tray app that saves and restores File Explorer windows and their folder tabs.

## Features

- Save and restore Explorer windows and tab groups.
- Keep a history of saved sessions.
- Optionally restore window placement and tab order.
- Configure automatic saving, startup restore, excluded folders, and notifications.
- Use tray controls and keyboard shortcuts; select the interface language in settings.

## Build

Requirements: Windows and the .NET 10 SDK.

From the repository root, run:

```powershell
dotnet restore ExplorerRestore.slnx
dotnet build ExplorerRestore/ExplorerRestore.csproj -c Release -p:Platform=x64 -p:RuntimeIdentifier=win-x64 -p:PublishTrimmed=false
```

The application project is `ExplorerRestore/ExplorerRestore.csproj`.

## Development history

The `development-history` branch is a transparent reconstruction of the available source into dated implementation milestones. The original local Git history was lost, and its old commit objects are not available from GitHub, so these commits do not claim to reproduce the original commit IDs, authorship, or dates.

