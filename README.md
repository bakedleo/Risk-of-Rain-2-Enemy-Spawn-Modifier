# Risk of Rain 2 Enemy Spawn Modifier

A BepInEx mod that multiplies how many monsters spawn, with a separate setting for each difficulty. See [package/README.md](package/README.md) for the settings.

## Build

You need the .NET SDK (8 or later) and Python 3. The game and BepInEx libraries download automatically.

```
dotnet build -c Release
python package.py
```

The second command writes the zip to `dist`. Import it in r2modman under **Settings > Profile > Import local mod**, or upload it to Thunderstore.

For a new release, change the version in `Plugin.cs`, `EnemySpawnModifier.csproj` and `package/manifest.json`, and add an entry to `package/CHANGELOG.md`.
