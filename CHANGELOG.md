# Changelog

## 1.0.0

First NO_TOOLS release, forked from [NOTT 0.7.2](https://github.com/clumzy/NO_Tactitools) (commit `b4db228`).

### Fixed for the current game version
- Countermeasure station index (`activeIndex` is now nullable)
- Theme change event (`ThemeGroupChanged` is now a `SafeEvent`)
- Camera Tweaks: game renamed `padlock` to `padLock`

### Added
- Fuel HUD: fuel percentage below the G readout, plus afterburner/airbrake state; works in the legacy and 3D HUD
- Gun Dot Sight: the gun boresight cross is replaced by a tiny 4-pixel cross (hollow center) in the primary HUD color
- Custom Cursor: replaces the mouse cursor with a PNG from the mod folder; sets only the hardware cursor, so there is no doubled cursor as in NOCursorOverride 0.0.2
- Flares/Jammer buttons deploy while held, like the game's own *Countermeasures* button

### Removed
- Interception Vector
- ILS widget, Bank indicator, Slip/Skid indicator
- MFD color customization
- NOAutopilot control menu (and the dependency on its DLL)
- AA unit icon recolor

### Other
- New plugin identity: GUID `NO_TOOLS`, folder `BepInEx/plugins/NO_TOOLS`, config `NO_TOOLS.cfg` (settings from `com.george.NO_Tactitools.cfg` are not migrated)
- `dotnet build -c Release` builds straight into the game folder
