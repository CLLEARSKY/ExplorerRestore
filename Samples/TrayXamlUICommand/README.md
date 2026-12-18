# Tray XamlUICommand sample

Isolated WinUI 3 sample for the tray integration used by the `01\ExplorerRestore` test project. The tray context menu is built from `XamlUICommand` instances.

- Left-click the tray icon to show the window.
- Closing the window hides it in the tray.
- Select **Exit** from the tray menu to quit.

Build from this directory on Windows with the .NET 10 SDK:

```powershell
dotnet build ExplorerRestore.csproj -c Debug -p:Platform=x64 -p:RuntimeIdentifier=win-x64 -p:PublishTrimmed=false
```
