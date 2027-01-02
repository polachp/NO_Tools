# NO_TOOLS: instructions for agents

BepInEx 5 / Harmony mod for the game Nuclear Option. `README.md` describes the features, `CONFIG.md` every setting, `CHANGELOG.md` the changes. Code and documents are in English.

## Layout

- `NO_Tools/NO_Tools.csproj`: the mod. The root namespace is still `NO_Tactitools`.
- `NO_Tools/src/Core/`: `Plugin.cs` (config entries, patch registration), `InputCatcher.cs` (controller input, short/long press), `GameBindings.cs` and `UIBindings.cs` (access to game objects and UI), `TraverseUtils.cs` (`TraverseCache`).
- `NO_Tools/src/Controls/`, `NO_Tools/src/UI/{HUD,MFD}/`, `NO_Tools/src/UI/CustomCursor.cs`, `NO_Tools/src/UI/MissionSearch.cs`: one file per feature.
- `tests/CockpitRwrCheck/`: console check of `CockpitRwrLogic.cs` and `CockpitRwrLayout.cs`, runs without Unity. It also compares the places with the asset files of the installed game (only reads them): the panels exist, and every part of the page is whole on one glass and not stretched, so run it after a game update too.
- `tests/EscMenusCheck/`: compares the button paths of `EscMenuPaths.cs` with the asset files of the installed game (only reads them). Run it after changing them and after a game update.
- `tests/PilotBreathCheck/`: simulates courses of G and checks the rhythm of `PilotBreathLogic.cs`, runs without Unity and the game. It prints the timeline of one pull.
- `tests/DeliveryCounterCheck/`: simulates flights of missiles and bombs and checks the time shown by `DeliveryCounterLogic.cs` and the places of its fields, runs without Unity and the game.
- `tests/HudMissilesCheck/`: checks the places of `HudMissilesLayout.cs` (incoming missiles above the small map), runs without Unity and the game.
- `tests/GaugeSizeCheck/`: checks the places of `GaugeSizeLayout.cs` (smaller nozzle and wing angle gauge), runs without Unity and the game. The names and measures of the gauges are asset values, so read them again after a game update.
- `tests/BombArmingCheck/`: simulates falls of all bombs with drag and checks that `BombArmingLogic.cs` never shows a bomb as armed that would not be, runs without Unity and the game. It prints the lowest heights. Its asset values are written in it, so read them again after a game update.
- `tests/F1TooltipCheck/`: checks when `F1TooltipLogic.cs` shows and hides the descriptions beside the F1 window and their places in `F1TooltipLayout.cs`, runs without Unity and the game.
- `tests/GameReferencesCheck/`: looks up every type, method and field used by the built `NO_Tools/bin/check/NO_TOOLS.dll` in the DLLs of the installed game (only reads them) and lists those the game does not have. It also checks that the cameras still read their zoom the way `MenuWheel.cs` redirects. Run it after every build and after a game update.
- `NO_Tools/assets/`: copied next to the DLL.
- `docs/`: how the game works. Look there before reading the decompiled code, and correct or add there what you find out.
- Decompiled game code, not in the repo, read-only: `C:/Development/NuclearOption/_dl/decomp/Assembly-CSharp.decompiled.cs`. Verify game member names there. Searching for strings in the DLL gives false results, because .NET metadata shares name endings (`selectSound` is stored as the end of `deselectSound`).
- The decompiled file can be older than the installed game: compare its date with `NuclearOption_Data/Managed/Assembly-CSharp.dll` in the game folder. If the DLL is newer, print the type you need with `C:/Development/NuclearOption/_dl/tools/ilspycmd.exe -t <Type> <dll>`. Do the same with `Rewired_Core.dll` for Rewired, which the decompiled file does not contain.

## Build check

From the repo root:

```
dotnet build NO_Tools/NO_Tools.csproj -c Release -p:OutputPath=bin/check/
```

It resolves references from the installed game and writes only to `NO_Tools/bin/` and `NO_Tools/obj/` (both ignored by git). It must end with 0 errors. Then check the built DLL against the installed game, it must print `OK`:

```
dotnet run --project tests/GameReferencesCheck
```

The other automated tests are for the logic and the places of the Cockpit RWR (`dotnet run --project tests/CockpitRwrCheck`), for the rhythm of the pilot's breathing (`dotnet run --project tests/PilotBreathCheck`), for the places of the missiles on the HUD (`dotnet run --project tests/HudMissilesCheck`), for the places of the nozzle and wing angle gauge (`dotnet run --project tests/GaugeSizeCheck`), for the times of the delivery counter (`dotnet run --project tests/DeliveryCounterCheck`), for the arming of bombs (`dotnet run --project tests/BombArmingCheck`), for the descriptions beside the F1 window (`dotnet run --project tests/F1TooltipCheck`) and for the button paths of Esc Closes Menus (`dotnet run --project tests/EscMenusCheck`); after changing them run the one that belongs to them, it must print `OK`.

- Never leave out `-p:OutputPath`. The plain build deploys: it writes to `BepInEx/plugins/NO_TOOLS` in the game folder, and it fails while the game runs because the DLL is locked.
- Do not redirect the output with `GameDirectory`; the references are resolved from it.

## Unattended agents must not

- deploy to the game folder or write anything else there,
- start the game,
- edit the game's config (`BepInEx/config/NO_TOOLS.cfg`).

In-game testing is the owner's. Every PR lists what to test in the game and what could not be verified.

## Pitfalls

- **Unity references:** they are the DLLs of the installed game. Do not add a NuGet package with Unity (`UnityEngine.Modules`): a member with another type there compiles and throws `MissingMethodException` in the game (`FaceInfo.pointSize`, `int` before, `float` now).
- **MonoMod.Backports:** keep `ExcludeAssets="compile"` in the csproj. The game does not ship this library; without the exclusion, `$"..."` strings compile against it and throw `FileNotFoundException` at runtime. After changing packages, `grep -c MonoMod.Backports NO_Tools/bin/check/NO_TOOLS.dll` must print 0.
- **Aircraft init postfixes** (`TacScreen.Initialize`, `PhysicalGIndicator.Initialize`): an exception aborts the aircraft's initialization (cockpit not loaded, stuck sound). Wrap the body of new ones in try/catch and log with `Plugin.Logger.LogError`, as `FuelHud.cs` does. Several older `TacScreen.Initialize` postfixes have no such guard.
- **`TacScreen.Update`** of the game returns at once until 0.05 s have passed, but a postfix on it runs in every frame. Work that only refreshes a display belongs behind `DisplayRate` (`UI/MFD/DisplayRate.cs`), which also lets it through at once after something the player did. The texts of the target camera are written by `TargetScreenUI.UpdateTargetInfo` ten times a second, so ours follow it in a postfix; written anywhere else the game's would show in between.
- **Non-public game members:** read them through `TraverseCache<TObject, TValue>`; there is no publicizer. The compiler does not check names given as strings (here and in `[HarmonyPatch]`), so verify each one in the decompiled code.
- **Obfuscated Rewired names:** `ControllerInputInterceptionPatch` (`InputCatcher.cs`) patches `Rewired.Controller.IABYVXCCfipGKoUulcRWScgoDgfh`, and `ConfigManagerAdditions.cs` reads the field `jwuHEgCkuUYsZcYplTdKcGXHmGtg`. A game update can rename them; then the mod's buttons, or binding them in the UI, stop working.
- **`GameObject.Find` with a path** also returns inactive objects from the third level of the path down (seen in `UnityPlayer.dll` of the installed game). Check `activeInHierarchy` on the result.
- **Input past Rewired:** `F1Input.cs` redirects `UnityEngine.Input` only in the classes of its `_readers` list. After a game update, search the decompiled code for new classes that read it.
- **Patch registration:** patches are applied per class with `harmony.PatchAll(typeof(X))`, not by scanning the assembly. Register every new patch class, including nested ones, in `Plugin.cs` or in the feature's `MainMenu.Start` postfix.
- **Names in the F1 window:** give every new option its section, name and tooltip with `InF1` (`Plugin.cs`); the window lists options in the order they are bound. Plain words that make sense without the tooltip, no class or feature names; `Restart the game to apply.` only where it is true. Never change the section or key of an existing option, that would lose the player's value.
- **Logging:** `Plugin.Log` prints only in Debug Mode. Use `Plugin.Logger` for errors and warnings.
- **Two HUDs:** the game has a legacy canvas HUD and a 3D one (`NuclearOption.PhysicalHUD`). A HUD change usually needs both.
- **Colors** come from the game's theme (`ThemeManager.Active.ColorTheme`), which the player can change. The selected target marker uses `HudUnitSelected`.

## Docs to update with a behavior change

- `README.md`: features, installation.
- `CONFIG.md`: settings, defaults, button functions.
- `CHANGELOG.md`: every change the player notices.

The version is only in the csproj (`<Version>`).

## Issue area labels

Each issue gets one `area:*` label:

- `area:controls`: controller input, `src/Controls`
- `area:docs`: documentation and agent instructions
- `area:core`: rest of `src/Core`, csproj
- `area:hud`: `src/UI/HUD`, `CustomCursor.cs`
- `area:mfd`: `src/UI/MFD`
