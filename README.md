# Unsigned Directive

A story mod for [shapez 2](https://store.steampowered.com/app/2162800/shapez_2__Factory/): a harder
take on the Hexagonal scenario about the darkest secrets of Vortex Limited.

## Layout

```
Unsigned Directive\                  solution root
├── Unsigned Directive.sln
├── Directory.Build.props            finds shapez 2 / workshop DLLs when env vars are missing
└── Unsigned Directive\              the mod (assembly + mods folder name: UnsignedDirective)
    ├── UnsignedDirectiveMod.cs      IMod entry point: wires everything up, tears it down on quit
    ├── ModLogger.cs                 "Unsigned Directive [tag]: ..." log lines
    ├── Codex\                       Vortex LTD codex pages (text lives in translations.json)
    ├── Badge\                       operator badge artwork
    ├── RandomGoals\                 harder crystal random goal line (ROS1)
    ├── Utils\                       mod-folder file lookup, PNG -> sprite loading
    ├── manifest.json
    ├── translations.json
    ├── scenarios\                   scenario data (copied next to the DLL)
    ├── scenario-presets\
    └── images\
```

C# folders are PascalCase and match their namespace (`UnsignedDirective.Codex`, ...).
The lowercase folders are runtime data. The game and the code look them up by exact path,
so don't rename them.

## Building

1. Launch shapez 2 once with the launch option `--set-modding-env-vars` (Steam → shapez 2 →
   Properties → Launch Options). This sets `SPZ2_PATH`, `SPZ2_PERSISTENT` and `SPZ2_SHIFTER`.
   Restart Rider afterwards. If Rider still doesn't see them, `Directory.Build.props` probes
   the usual Steam libraries.
2. Subscribe to the dependencies on the Workshop: Custom GameData Loader (3736810197),
   MonoMod.RuntimeDetour (3542712030), Shapez Shifter (3542611357).
3. Build. Output goes straight into `%SPZ2_PERSISTENT%\mods\UnsignedDirective`, with the DLL
   and data side by side. If something is missing, the `CheckModdingEnvironment` target fails
   early and names it.

## Conventions

- **Every subsystem logs through `ModLogger.For("tag")`.** Use `Error` for anything the
  player would notice (a missing image, an unhookable method).
- **Everything put into the engine gets `Track`ed** in `UnsignedDirectiveMod` and must be
  `IDisposable`. The game never calls `IMod.Dispose` on quit, so the mod releases its tracked
  resources on `Application.quitting`. Skipping this is what used to freeze the game on exit.
- **Game internals are only touched in `RandomGoals/GeneratorInternals.cs`.** If a game update
  renames something, the log lists exactly what's missing and the goal line falls back to vanilla.
- **Don't reorder rng calls in `RandomGoals/`.** Goals are seeded per save and level, so a
  changed call order changes the goals of existing saves.
- **Don't rename `UnsignedDirectiveMod`.** CustomGameDataLoader resolves
  `#include:UnsignedDirectiveMod@path` in the scenario json by that class name. Use it to split
  the scenario file.

## Recipes

**Add a codex page.** Add an id constant and a `CodexPage.Memo(id, paragraphs: N)` line in
`Codex/CodexEntries.cs`. Write `wiki.<id>.title/.header/.status/.text-1..N/.note` in
`translations.json`. Reference the id from the scenario's `WikiConfiguration`.

**Add an image.** Drop the PNG in `images\`. Then load it with `ModFiles.Find` +
`SpriteLoader.LoadPng` inside the `CustomGameDataRegistrar.Register` callback, register it
with the helper, and `Track` the owner so it gets destroyed on quit (see `Badge/OperatorBadge.cs`).

**Translation markup.** Only whitelisted tags parse (`<b>`, `<info>`, `<gl>`, `<gll>`,
`<link>`, `<hotkey>`, `<unit>`, `<icon>`, ...). An unknown tag aborts mod loading.

## Credits

Project structure and code style follow [Zackbot2/Shapez-Mods](https://github.com/Zackbot2/Shapez-Mods).
Codex injection is done with [CustomGameDataLoader](https://github.com/BedrockComparator/shapez2mod-CustomGameDataLoader).
