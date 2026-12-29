# StreemDask

StreemDask is a Windows desktop launcher built with WPF and C#. It opens apps and websites from a glass-style tile dashboard. Use **Settings** to edit a tile, add or remove entries, or restore the default set. Launcher settings are stored in `%APPDATA%\StreemDask\launcher.json`.

## Run

Install the .NET 10 SDK on Windows, then open this folder in Visual Studio or run:

```powershell
dotnet run
```

The default dashboard includes 22 tools and websites. Website tiles labeled **Open in Chrome** launch Chrome directly; other website targets can use the default browser. Some desktop tiles use Windows URI handlers or executable names. If a tile cannot find an installed app, edit its launch target in Settings and enter the app's full executable path. Tile images use brand favicons, so they need an internet connection to load.
