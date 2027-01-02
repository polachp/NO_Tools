# Changelog

## 1.0.0

First NO_TOOLS release, forked from [NOTT 0.7.2](https://github.com/clumzy/NO_Tactitools) (commit `b4db228`).

### Fixed for the current game version
- Countermeasure station index (`activeIndex` is now nullable)
- Theme change event (`ThemeGroupChanged` is now a `SafeEvent`)
- Weapon display in the cockpit of the T/A-30 Compass: the game renamed the panel it uses

### Added
- Fuel on the HUD: fuel percentage below the G value, plus afterburner (`AFT`, in the whole afterburner range of the throttle) or airbrake state; works in the legacy and 3D HUD
- Cockpit RWR, in every aircraft with a cockpit display: a radar warning receiver (yellow = detected, red = locked, with the name and distance of the unit that has you locked) with missiles (the distance of the nearest one in large text, their type by shape: oval or circle = IR, filled hexagon or diamond = ARH, hollow = SARH, rectangle or square = optical and others) and the notch direction, and lights for gear (in the warning color when too fast for it), airbrake and afterburner (only those the aircraft has), on the cockpit display in place of the engine panels (in the VT-7 also of the nozzle drawing); the fuel text and the game's gear icon on the HUD are hidden there. The circle is round on the glass of every aircraft and never split between two displays
- Gun cross: one option, *Gun cross*: a circle with a dot and four ticks (default), the game's own, a thin solid cross (like the F/A-18 gun cross) in the primary HUD color with a size setting (50–400 %), or hidden. It applies immediately and replaces the switches `Gun Dot Sight - Enabled` and `Gun Dot Sight - Hidden`, whose values are taken over
- Nose mark: a `W` in the middle of the HUD instead of the small cross, *Nose mark* brings the game's one back
- Incoming missiles above the small map, aligned with its right edge and without glow: the distance of the nearest one in large text with its type on a dark plate, and up to two further ones below it, as on the Cockpit RWR, in place of the game's `MSL [ARH] 3.2km`. *Large distance and type of the missile* brings the game's list back
- *Nozzle and wing angle gauge size (%)*: the drawing of the nozzle angle (VT-7, FS-20, EW-25) and of the wing angle (VL-49, AB-4) on the HUD is half as large, its text about 70 %; 30–100 %, 100 % = as in the game
- Arming time of free-fall bombs beside the time of fall on the HUD, *Show when a bomb is armed*: `ToF 6.2/8.0`, red when the bomb would hit before it is armed and not explode. Without a target the time of fall now counts to the point of impact instead of the ground below you
- Map, *Remember zoom*: the full-screen map opens with the last used zoom instead of the default one (remembered until the game is closed)
- Map, *Remember open panels*: the panels beside the full-screen map that were open last time open with it again, also in the next mission and after a restart of the game (the first time your faction on the left and `TGT` on the right)
- Map, *Map in the aircraft selection*: the game's action *Map* opens the full-screen map also while you choose the aircraft, weapons and fuel; the same action or Esc returns to the selection, where nothing has changed
- Cockpit zoom limit: *Widest view (FOV)* sets how far the cockpit view zooms out (20–120 degrees, 120 as in the game by default)
- *Message window size (%)*: a setting that scales the message window (chat, kill feed, background and chat input) down to 30 %
- Custom mouse cursor: replaces the mouse cursor with a PNG from the mod folder (by default a thin green 19x19 cross with a faint black outline); sets only the hardware cursor, so there is no doubled cursor as in NOCursorOverride 0.0.2; the image is centered on a canvas of the system cursor size so Windows does not stretch it
- *Wider range of the game's size settings*: the game settings *HMD/HUD Text Scaling* and *Unit Icon Scaling* go from 25 % to 200 % (game: 75–150 %)
- *Esc goes back in menus*: Esc goes one step back in the menus of the game where it did nothing (settings, mission selection, multiplayer, encyclopedia, workshop, control bindings and others), like their own Back, Close or Cancel button. In the control bindings it cancels waiting for a key instead of being bound to the action
- *Mouse wheel in menus does not zoom the view*: scrolling in a menu or window with the mouse cursor no longer changes the zoom of the camera behind it; the full-screen map still zooms with the wheel
- *Search field in the mission selection*: a field above the tags shows only missions with the typed text in their name or description, together with the open tab and the selected tags; Esc in the field clears it. In single player and for a new multiplayer lobby
- F1 window: while Configuration Manager is open, the mouse does not control the game (zoom, clicks, view), and the keyboard does not while you type in a text field of the window; the stick, other controllers and head tracking keep working
- *Delay of descriptions in this window (s)*: the description of a setting in the F1 window, of any mod, appears only after the mouse has rested on its name for a moment (0.7 s by default, 0 = at once)
- Bingo voice: "Bingo, Bingo" once when the fuel falls to the limit *Bingo fuel voice (%)* (25 % by default, 0 = off), in every aircraft
- Pilot breathing: under high G (*Starts at (G)*, 5 by default) the pilot is heard breathing in the cockpit view, and catching their breath after the pull; with a switch and a volume setting (40 % by default)
- Helmet: the engines and the airflow (wind, airbrake, high angle of attack) of your own aircraft are quieter in the cockpit view, *Engine and wind volume (%)* (50 % by default, 100 % = as in the game; it takes over the value of `Helmet - Engine Volume`), and *Muffled engines and wind* (off by default) also damps their high tones; warnings, voices, weapons and all other sounds do not change
- *Hold SA button* (unbound by default): holds the game's picture with contacts, radar pings and missiles on the cockpit display instead of the target camera, with the label `SA HOLD`, until the next press
- *Count my missiles and bombs, with time to impact*: the Delivery Checker of NOTT is back in the target camera (yellow = in flight, green = hit, red = missed), now with the seconds until the first missile (`TTG`) or bomb (`TTI`) hits or until the missile's radar turns on (`ACT`). A missile set off by its proximity fuse right at its target is now a hit, an unarmed weapon never is. Glide bombs count as bombs, and a weapon is no longer marked as missed after 120 s of flight
- *Fire only at lased targets*: with several targets selected, laser rockets (AGR-18, AGR-24) are fired only at the targets lased at that moment by you or an ally, not at every selected one; none if no target is lased. It replaces the mod LaserRocketFix, do not run both
- Flares/Jammer buttons deploy while held, like the game's own *Countermeasures* button

### Changed
- All features can be turned on and off without a restart of the game, also in flight: now also the target list, flares and jammer buttons, weapon slot buttons, the dot on targets under attack, the weapon display, the loadout preview with all its options, the fuel on the HUD, the wider range of the size settings and both map options. Turned off, the game's own display comes back
- *Keep the weapon panel on the HUD* applies immediately, and hides the game's weapon panel for good: until now it came back when the map or the pause menu closed. Turned on, the panel is shown only if the game's own setting shows it too
- *Count my missiles and bombs, with time to impact*: turned on in flight, it also counts the weapons already flying
- *Wider range of the game's size settings*: with the option off, changing another HUD setting of the game no longer replaces a saved size outside 75–150 %
- Target list buttons and *Switch cockpit display*: the length of a long press is now the game's own setting *Button Hold Delay* (previously fixed at 0.5 s for *Next target* / *Previous target* and 0.2 s for the others)
- Weapon slot buttons: no longer in the F1 window, only in the cfg file, and off by default. The separate mod NO_BetterWeaponControls selects weapons too, and a button bound in both mods would do both things. Saved settings stay and keep working
- F1 window: new names, sections, order and descriptions of all options, in plain words. The keys in the cfg file and your saved values stay; [CONFIG.md](CONFIG.md) lists both names
- Target list: a short press of *Keep only this target / deselect it* now keeps only the current target, a long press deselects it (previously the other way round)
- Target list: the target chosen with *Next target* / *Previous target* becomes the game's current target, so the HUD and the weapons follow it (previously only the target camera picture changed). A newly selected target becomes the current one, and a salvo after sorting starts with the nearest target or the first by name (previously the last)
- Smoother: the circle and the `W` on the HUD are prepared in the main menu instead of during the flight, the Cockpit RWR no longer draws its rings again 20 times a second, and the other displays in the cockpit are refreshed only as often as the game's own, or at once after you do something

### Fixed (game bugs)
- 3D HUD loading screen (`[VeryLongAndVeryCoolAppName` with a bar) no longer stays on the HUD when the boot sequence was skipped; it is hidden once airborne

### Removed
- Loadout preview on the helmet sight, with the options *On the helmet sight instead* and *Keep the active weapon visible*, and those for its frame and background: the display moved to a separate mod that is not published yet. Who had it on the helmet sight has the preview turned off once; *Show all weapons after a weapon change* turns it on for the cockpit display. That one and *Own position* stay
- Interception Vector
- ILS widget, Bank indicator, Slip/Skid indicator
- MFD color customization
- NOAutopilot control menu (and the dependency on its DLL)
- AA unit icon recolor
- Boot Screen animation (MFD "Booting ..." label)
- Artificial Horizon (and its `config/ArtificialHorizon_AuthorizedPlatforms.txt`)
- Camera Tweaks (cockpit FOV reset, look at nearest airbase)
- Unit Marker Distance Indicator and its sound

### Other
- New plugin identity: GUID `NO_TOOLS`, folder `BepInEx/plugins/NO_TOOLS`, config `NO_TOOLS.cfg` (settings from `com.george.NO_Tactitools.cfg` are not migrated)
- `dotnet build -c Release` builds straight into the game folder
