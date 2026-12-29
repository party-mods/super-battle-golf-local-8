# Contributing

Ideas, bug reports and pull requests are welcome, in English or Portuguese.

1. Click **Fork** to make your own copy of this repository.
2. Make your change there and test it in the game.
3. Open a **Pull request** saying what changed and how you tested it.

Nothing enters the mod until a maintainer reviews and accepts it.

## Where things are

- `source/patcher/Patcher.cs`: BepInEx preloader patcher. It rewrites `GameAssembly`, `SharedAssembly` and `Mirror` in memory so the game's "local player" code can run for each seat.
- `source/mod/Ctx.cs`: whose turn it is (the seat), and everything that depends on it
- `Views.cs` split screen, cameras and HUD; `Lobby.cs` join screen; `Vote.cs` map voting; `Cover.cs` loading screen; `Race.cs` positions; `Bot.cs` and `Nav.cs` bots; `Plugin.cs` the session
- `source/installer`: the installer

Names and comments in the code are in Portuguese.

## Build

1. Compile `Patcher.cs` as a library against `Mono.Cecil.dll` (from BepInEx 5.4.23) into `SbgSeats.Patcher.dll`.
2. Run the patcher over your own copy of the game's three DLLs to get patched references. Building it with the `TEST` symbol gives a small program that does this: `t.exe <Managed folder> <output folder>`.
3. Compile `source/mod/*.cs` into `SbgSeats.dll` against those references, the other DLLs in the game's `Managed` folder and `BepInEx.dll`.
4. Copy them to `BepInEx/patchers` and `BepInEx/plugins/Local8` in the game folder.

## Please don't

- Upload the game's files, original or patched, or code decompiled from it.
- Add paid features, ads or donation locks. The mod is free.
