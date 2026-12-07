# Unsigned Directive
Unsigned Directive is a mod for Shapez 2 that adds a whole new scenario with the same name: 6 corners, 5 layers. Everything you would expect from Harder Hexagonal scenario. This scenario is for those who found both Insane and Hexagonal not hard enough.

## Features
1. **Additional Codex Entries.** Included in this mod are 6 new codex entries exclusive to this scenario, each uncovering what you definitely should not know about Vortex Limited. 
2. **Radical Progression Changes.** 3rd Space Layer is available from the start and you get to play with Crystals before Mixers milestones, the progression has been shuffled.
3. **Introducing: Claws and Hybrids.** To compensate one of the radical progression changes, this mod introduces you to the shape you typically see in True MAM testing boards. Something definitely the game never asks you to make if that caught your interest.
4. **Renewed ROS Generation.** Both Random Operator Shapes (ROS) are renewed so making standalone pins AND swapping operations useful.

The repository contains the source code of the mod. The mod's source code demonstrates how to **add additional Vortex Limited Codex Entries** and **modify existing Random Operator Shape algorithm** without making changes to the existing scenarios.

## Building from Source

This mod is built like any other shapez 2 C# mod. If this is your first time, start with the official resources from tobspr Games. It covers the IDE, environment and project setup in more detail than this README:
- [shapez 2 Modding Documentation](https://tobspr-games.notion.site/shapez2-modding-documentation)
- [tobspr-games/shapez2-mod-samples](https://github.com/tobspr-games/shapez2-mod-samples) Repository

### Requirements
- **shapez 2** on Steam
- **.NET SDK 6 or newer**, plus Visual Studio, JetBrains Rider or any code editor of choice
- The shapez 2 modding environment variables, set up as described in the [official samples](https://github.com/tobspr-games/shapez2-mod-samples):

  | Variable | Points to |
  |---|---|
  | `SPZ2_PATH` | The game's managed assemblies folder: `...\shapez 2\shapez 2_Data\Managed` |
  | `SPZ2_PERSISTENT` | Unity's `Application.persistentDataPath`, the folder that contains `mods` |

- These Steam Workshop mods. This project also compiles against their DLLs:
  - [Custom GameData Loader](https://steamcommunity.com/sharedfiles/filedetails/?id=3736810197): injects the codex entries
  - [MonoMod.RuntimeDetour](https://steamcommunity.com/sharedfiles/filedetails/?id=3542712030): hooks the ROS generator

### 1. Get the source
```
git clone https://github.com/YOUR-NAME/unsigned-directive.git
cd unsigned-directive
```

### 2. Check your environment
On Windows, the game sets `SPZ2_PATH` and `SPZ2_PERSISTENT` when you play it, so launch shapez 2 once and then restart your terminal or IDE. You can also set them yourself:
```
setx SPZ2_PATH "C:\Program Files (x86)\Steam\steamapps\common\shapez 2\shapez 2_Data\Managed"
setx SPZ2_PERSISTENT "%USERPROFILE%\AppData\LocalLow\tobspr Games\shapez 2"
```
If your IDE was opened before the variables existed, `Directory.Build.props` fills them in by checking common Steam library locations. You can add your own library to its `_SteamApps` list.

### 3. Build
**Close shapez 2 first.** The game locks the mod DLL while it's running.
```
dotnet build -c Release
```
The output goes straight into `%SPZ2_PERSISTENT%\mods\UnsignedDirective`. The DLL is copied together with `manifest.json`, `translations.json`, the scenario and preset files, and the images. Start the game and **Unsigned Directive** appears in the scenario list.

### Troubleshooting
The build prints the paths it resolved (`SPZ2_PATH`, `SPZ2_PERSISTENT`, `CGDL`, `MonoMod`) before compiling. If one is missing, it stops with a message saying which one.

| Error | Fix |
|---|---|
| `SPZGameAssembly.dll is not in it` | `SPZ2_PATH` points at the game root. Add `\shapez 2_Data\Managed` to the end. |
| `CustomGameDataLoader.dll not found` | Subscribe to Custom GameData Loader, or run `dotnet build -c Release -p:CustomGameDataLoaderPath="C:\path\to\CustomGameDataLoader.dll"` |
| `MonoMod.RuntimeDetour.dll not found` | Subscribe to MonoMod.RuntimeDetour, or set `SPZ2_MONODETOUR` to the DLL's full path. |
| Anything else | Check that one of the [official mod samples](https://github.com/tobspr-games/shapez2-mod-samples) builds. If it doesn't, the problem is your modding environment rather than this project. |
