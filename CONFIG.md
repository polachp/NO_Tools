# NO_TOOLS – Configuration

NO_TOOLS ([github.com/polachp/NO_Tools](https://github.com/polachp/NO_Tools)) is a modified fork of [NO Tactical Tools](https://github.com/clumzy/NO_Tactitools) (NOTT), updated for the current game version. It also adds the fuel on the HUD and hold-to-deploy countermeasures.

## Where to configure

- **In game:** press **F1** (Configuration Manager) and open the **NO_TOOLS** tab. Rest the mouse on the name of a setting to see its description (after 0.7 s, see *Delay of descriptions in this window (s)*). While the window is open, the mouse does not control the game, and neither does the keyboard while you type in a text field of the window (the search box right after opening).
- **File:** `Nuclear Option\BepInEx\config\NO_TOOLS.cfg`. Edit it only while the game is closed, or the game will overwrite it on exit.
- **Mod:** `Nuclear Option\BepInEx\plugins\NO_TOOLS\`

> No option needs a restart of the game. Most apply immediately; those that apply later, such as with the next aircraft, say so in their description.

The tables below use the names of the F1 window, in the same order. The key is the name of the option in the cfg file.

## Button bindings

Each mod button has three lines in the cfg:

| Key | Meaning |
|---|---|
| `... - Controller Name` | Name of the controller, e.g. `vJoy - Virtual Joystick` |
| `... - Button Index` | Button number (`-1` = unbound) |
| `... - Input` | Summary shown in the F1 window, e.g. `vJoy - Virtual Joystick \| Button 26 \| 26` |

The easiest way to bind buttons is in F1: click `None - Click to bind` and press the button. **ESC** cancels the binding, **Delete** clears it. If you edit the cfg by hand, `Controller Name` and `Button Index` must match. The `Input` line is only a label.

Controls distinguish a **short press** from a **long press / hold**. The length of a long press is the game's own setting *Button Hold Delay*; a change applies at once. Buttons that act while held (flares, jammer) and the weapon slot buttons act immediately.

---

## Target list

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Cycle, sort and filter targets | `Target List Controller - Enabled` | `true` | Turns on the buttons below and the outline of the current target in the target camera. Applies immediately. |
| Next target / sort by distance | `MFD Nav - Right - …` | – | Short = make the next target the current one, long = sort targets by distance |
| Previous target / sort by name | `MFD Nav - Left - …` | – | Short = make the previous target the current one, long = sort targets by name |
| Keep only this target / deselect it | `MFD Nav - Enter - …` | – | Short = keep only the current target, long = deselect the current target |
| Recall / save target group | `MFD Nav - Up - …` | – | Short = recall the target group, long = save it |
| Keep data-linked / closest targets | `MFD Nav - Down - …` | – | Short = keep only data-linked targets (your side knows their current position), long = keep the closest targets, as many as the selected weapon has rounds |

**Behavior (NO_TOOLS):** the current target is the first one in the game's target list, so the HUD, the gun sight, padlock and the weapons use the target outlined in the target camera. *Next target* and *Previous target* rotate the list without deselecting anything; the counter (`[2/5]`) keeps counting through it. A newly selected target becomes the current one and restarts the count, and after sorting the first target (nearest, or first by name) is current. With several targets, a salvo of missiles or bombs starts at the current target and continues in list order. While a salvo is being launched, *Next target* and *Previous target* do nothing.

## Flares and jammer buttons

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Hold-to-deploy buttons | `Countermeasure Controls - Enabled` | `true` | Turns on the two buttons below. Applies immediately. |
| Flares button | `Countermeasure Controls - Flares - …` | – | Deploys flares while held |
| Jammer button | `Countermeasure Controls - Jammer - …` | – | Jams while held |

**Behavior (NO_TOOLS):** while you **hold** the button, the mod selects that station (flares or jammer) and the game deploys it, as if you were holding the game's own *Countermeasures* button. Releasing the button stops deployment. Game rules still apply: nothing deploys on the ground (less than 0.2 m above terrain), and the jammer only works on aircraft that have one. If you hold both buttons, flares take priority.

## Weapon slot buttons

Only in the cfg file, not in the F1 window: the separate mod NO_BetterWeaponControls selects weapons too, and a button bound in both mods would do both things. Buttons you have already set up keep working. To bind one, see [Button bindings](#button-bindings).

| Key in the cfg | Default | Description |
|---|---|---|
| `Advanced Slot Selection - Enabled` | `false` | Turns on the buttons below, which select a weapon slot directly. A value saved by an older version stays. |
| `Advanced Slot Selection - Slot 0…5 - …` | – | Selects slot 0–5. Slot order follows the loadout screen. |

## Laser rockets

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Fire only at lased targets | `Laser Salvo - Enabled` | `true` | With several targets selected, one press fires laser rockets (AGR-18, AGR-24) only at the targets lased at that moment, by you or by an ally, in list order. If none is lased, nothing is fired. With one selected target the rocket is fired as in the game, lased or not. Off = one rocket at every selected target, as in the game. Applies immediately. The mod LaserRocketFix changes the same part of the game, so do not run it together with this option. |

## Target camera and SA

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Hold SA button | `Target Camera - Hold SA - …` | – | Button that holds SA (the game's picture with contacts, radar pings and missiles) on the cockpit display instead of the target camera. A press with the camera on starts the hold, the next press ends it, with or without a target. While held, the display has the label `SA HOLD`. A press without a target and without a hold, or with the landing camera on and without a hold, does nothing. Every new aircraft starts without a hold. The key was `Target Camera - Toggle Radar`; the binding is taken over. |

## Target camera marks

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Dot on targets already under attack | `Ammo Conservation Indicator - Enabled` | `true` | Green dot below the box of a target that a weapon is already on its way to, also one fired by somebody else. Applies immediately. |
| Count my missiles and bombs, with time to impact | `Delivery Counter - Enabled` | `true` | Counts the missiles (`M`, left) and bombs (`B`, right) of your aircraft in the target camera: yellow = in flight, green = hit (also an explosion right at the target by the proximity fuse; it does not mean destroyed), red = missed. Beside the yellow number, the seconds until the first one hits (`TTG` missile, `TTI` bomb) or its radar turns on (`ACT`). Applies immediately: turned on in flight, it also counts the weapons already flying. The old `Delivery Checker - Enabled` is not used. |

## Weapon display in the cockpit

Flare/jammer status, weapon name and ammo on the cockpit display.

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Show weapon and countermeasures | `CM & Weapon Display - Enabled` | `true` | Turns the weapon display on. Applies immediately: off brings back the game's own content of the cockpit display and its weapon panel on the HUD. |
| Keep the weapon panel on the HUD | `CM & Weapon Display - Vanilla UI - Enabled` | `false` | Keeps the game's own weapon panel on the HUD too. It is shown only when the game's own setting for weapons on the HUD shows it as well. Applies immediately. |
| Switch cockpit display | `MFD Nav - Toggle Screens - …` | – | Long press (the game's *Button Hold Delay*) switches between the weapon display and the game's own content of the cockpit display. Does nothing in the SAH-46 Chicane, where the display does not replace anything. |

## Loadout preview

Shows all weapon slots and their ammo for a moment after you select another weapon, in aircraft with two or more slots.

| Option in F1 | Key in the cfg | Default | Range | Description |
|---|---|---|---|---|
| Show all weapons after a weapon change | `Loadout Preview - Enabled` | `true` | | Turns the preview on, on the cockpit display. Off turns off everything below too. |
| Only when the aircraft starts | `Loadout Preview - Only Show On Boot` | `false` | | Show the list once at the start of each aircraft and not after a weapon change. |
| Display time (s) | `Loadout Preview - Duration` | `1` | 0.5–3 | Display time of the list in seconds |
| Own position | `… - Send To HMD - Manual Placement` | `false` | | Use the position below instead of the one chosen by the mod, on the cockpit display. It is the middle of the list. |
| Horizontal position | `… - Send To HMD - Position X` | `0` | ±960 | Distance from the middle in pixels of a 1920x1080 picture, negative = left |
| Vertical position | `… - Send To HMD - Position Y` | `0` | ±540 | The same, negative = down |

All options apply immediately, without showing the list: select another weapon to see it. *Only when the aircraft starts*, turned on in flight, shows it from the next aircraft.

The display on the helmet sight moved to a separate mod that is not published yet. If `Loadout Preview - Send To HMD` was `true` in the cfg, NO_TOOLS sets `Loadout Preview - Enabled` to `false` once, so that the preview does not appear on the cockpit display; turn it on again if you want it there.

## Cockpit RWR

A radar warning receiver with lights for landing gear, airbrake and afterburner on the cockpit display, in place of the engine panels (in the four-engined Alkyon AB-4, VL-49 and C-75 only two of the four). The fuel text and the game's gear icon on the HUD are hidden while the page is on. An aircraft without a cockpit display (Q-4D Hammerhead) and an aircraft the mod does not know keep both. It works with *Show fuel and afterburner* off too.

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Show RWR in the cockpit | `Cockpit RWR - Enabled` | `true` | Applies immediately: off brings back the engine panels, and the fuel text and the gear icon on the HUD. |

## Fuel on the HUD

Shows `FUEL: xx %` below the G value, with `AFT` (throttle in the afterburner range of the aircraft, above 90 % in the current game) or `ABK` (idle throttle with airbrake) on the line below. Works in both the legacy HUD and the new 3D HUD (F8). Color: ≤ 25 % orange, < 10 % red.

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Show fuel and afterburner | `Fuel HUD - Enabled` | `true` | Turns the text on. Applies immediately. |
| Height in the 3D HUD | `Fuel HUD - 3D HUD Vertical Offset` | `-5` | Vertical offset of the text in the 3D HUD, in units of that HUD (negative = lower). Applies immediately. |
| Bingo fuel voice (%) | `Fuel HUD - Bingo Fuel` | `25` | Fuel limit in percent, 0–100. When the fuel falls to it, a voice says "Bingo, Bingo" once, in every aircraft; again only after the fuel was above the limit. An aircraft that starts at or below the limit stays silent. `0` = off. It works with *Show fuel and afterburner* off too. Applies immediately. The key was `Cockpit RWR - Bingo Fuel`; the saved value is taken over. |

## HUD: gun cross and nose mark

Chooses the gun boresight cross and the nose mark in both the legacy and the 3D HUD. The cross shows whenever the gun is selected, with or without a target, and hides with the gear down (game behavior). The nose mark is off while the gun is selected and the gear is up (game behavior), also with `Hidden`. The circle and the thin cross do not change color when the lead lines up; the lead pipper and SHOOT hint work as before.

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Gun cross | `Gun Dot Sight - Cross` | `Circle` | `GameDefault` = the game's own cross, `Circle` = a circle with a dot at the exact boresight and four ticks outside (like the F/A-18 gun reticle) in the primary HUD color, `ThinCross` = a thin solid cross (like the F/A-18 gun cross) in the primary HUD color, `Hidden` = no cross; the lead pipper and SHOOT hint stay. Applies immediately (while spectating, at the next weapon or aircraft change). It replaces the keys `Enabled` and `Hidden`; at the first start, `Hidden` on gives `Hidden` and `Enabled` off gives `GameDefault`. The FunnelGunSight mod draws its own small cross in the funnel; turn that one off with its `ShowPipper` setting. |
| Gun cross size (%) | `Gun Dot Sight - Size` | `100` | Size of the circle and the thin cross in percent, 50–400; the line thickness scales with it. At `100` the circle is about 38 pixels wide at 1080p (grows with the resolution) with lines as thick as those of the pitch ladder without zoom; the thin cross is about 14 screen pixels at 1440p in the 3D HUD (grows with the resolution) and 14 pixels at any resolution in the legacy HUD. Applies immediately. |
| Nose mark | `Gun Dot Sight - Nose Mark` | `W` | Mark of the aircraft's nose in the middle of the HUD: `W` = a W with a short line on each side (like the F/A-18 waterline symbol) in the primary HUD color, about 34 pixels wide at 1080p (grows with the resolution), `GameDefault` = the game's small cross. Applies immediately. |

## HUD: incoming missiles

The missiles flying at you, above the small map in the lower left of the HUD, aligned with the right edge of the map and without the glow of the 3D HUD. The nearest one has a dark translucent plate behind it. A long reading is never wider than the map: it gets smaller from about 125 % text scaling. Works in both the legacy and the 3D HUD, also without the Cockpit RWR.

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Large distance and type of the missile | `HUD Missiles - Enabled` | `true` | Shows the distance of the nearest missile in large text (red up to 5 km) with a tag of its type on a dark plate, and up to two further missiles in small lines below it, in the same way as the Cockpit RWR. Off brings back the game's own list (`MSL [ARH] 3.2km`), which shows all of them. Applies immediately. |

## HUD: bombs

The arming time of free-fall bombs, beside the game's time of fall. Works in both the legacy and the 3D HUD. Glide bombs keep the game's display.

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Show when a bomb is armed | `Bomb Arming - Enabled` | `true` | `ToF 6.2/8.0` = seconds of fall / seconds until the bomb is armed. Red when the bomb would hit before it is armed. Without a target the time counts from the release of the bomb to the point of impact, with a small reserve, and the mark and its line turn red too. With a target it is the game's time, and only this text turns red; the color also counts the release from the rack and, with more targets, the highest one, so it can be red with a number slightly above the arming time. Off brings back the game's text and colors. Applies immediately. |

## HUD: nozzle and wing angle

The drawing with `NOZZLE 46°` (VT-7, FS-20, EW-25) or `WING 46°` (VL-49, AB-4) at the right side of the HUD. Works in both the legacy and the 3D HUD; the same drawings on the cockpit displays do not change.

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Nozzle and wing angle gauge size (%) | `Gauge Size - Nozzle And Wing Angle` | `50` | Size of the drawing in percent, 30–100, `100` = as in the game. It shrinks around its middle, so it stays in its place. The text shrinks less, by the square root of the size (to about 70 % at `50`), and keeps its gap above the drawing; the game's *HMD/HUD Text Scaling* still applies to it in the 3D HUD. Applies immediately. |

## HUD: text and icon size

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Wider range of the game's size settings | `HUD Scaling Range - Enabled` | `true` | Widens the sliders *HMD/HUD Text Scaling* and *Unit Icon Scaling* in the game's own settings from 75–150 % to 25–200 %. Set the values there; the game saves them and applies them only to the 3D HUD. When off, the HUD uses at least 75 % and at most 150 % again, but a saved value outside this range is kept for the next time you turn the option on, until you move that slider. Applies immediately. |

## Cockpit view

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Widest view (FOV) | `Camera - Max Cockpit FOV` | `120` | How far the cockpit view zooms out: the largest field of view in whole degrees, 20–120. `120` = game default. If it is below the default FOV set in the game, the cockpit view is at this limit. Zooming in, the other cameras and the map do not change. A lower limit applies immediately. A raised one does not widen the view by itself: zoom out. |

## Sound: helmet

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Engine and wind volume (%) | `Helmet - Volume` | `50` | Volume of the engines and the airflow of your own aircraft in the cockpit view in percent, 0–100: jets, afterburner, turbines, intake air, propellers, fans and rotors; wind, airbrake, split flaps and rudders, and the airflow sound at a high angle of attack, which warns of a stall. `100` = game default. It is on top of the volume settings of the game; other sounds, other aircraft and external views do not change. Applies immediately. |
| Muffled engines and wind | `Helmet - Muffled` | `false` | Also damps the high tones of the same sounds in the cockpit view, as through a helmet. Works together with the volume. Applies immediately. |

## Sound: pilot breathing

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Breathing under G | `Pilot Breathing - Enabled` | `true` | The pilot is heard breathing under high G, and catching their breath after it. Only in the cockpit view of your own aircraft, while the pilot is alive and conscious. Turning it off stops a breath that is playing. Applies immediately. |
| Volume (%) | `Pilot Breathing - Volume` | `40` | Volume of the breathing in percent, 0–100. It also follows the interface volume of the game, like the bingo voice, and is quieter than that voice at the default. Applies immediately, also to a breath that is playing. |
| Starts at (G) | `Pilot Breathing - Min G` | `5` | The G, as shown on the HUD, at which the breathing starts, 2–10. It ends half a G lower. Applies immediately. |

## Map

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Remember zoom | `Map Zoom - Enabled` | `true` | The full-screen map opens with the last used zoom instead of the default one. Only the zoom is remembered, not the position, and only until the game is closed. The minimap does not change. Applies when the map opens next time. |
| Remember open panels | `Map Panels - Enabled` | `true` | When the full-screen map opens for the first time in a mission, the panels that were open last time open with it. Each side is remembered separately, also when you closed it. After that the panels work as in the game. A panel that needs an aircraft (`HUD`) opens with the first map opening once you have one. When off, no panel is opened by the mod; it still remembers them for when you turn the option on. Applies when the map opens next time. |
| Map in the aircraft selection | `Selection Map - Enabled` | `true` | The game's own action *Map* opens the full-screen map also over the aircraft selection; the same action or Esc returns to it, with everything as you left it. Units can be selected, the camera does not move to them. Another airbase cannot be chosen there. Applies immediately. |
| (not shown) | `Map Panels - Left` | `Faction` | Written by the mod: the last open panel on the left. `Faction` = the faction panel of that side, `Closed` = none, otherwise the label of its button (e.g. `MAP`). |
| (not shown) | `Map Panels - Right` | `TGT` | The same for the right side. |

## Menus and chat

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Esc goes back in menus | `Esc Closes Menus - Enabled` | `true` | Esc does the same as the Back, Close or Cancel button of the menu on top, one step per press; the menus are listed in the [README](README.md#esc-goes-back-in-menus). While the game waits for a key in its control bindings, Esc cancels the waiting; to bind Esc itself to an action, turn this off for that moment. Applies immediately. |
| Mouse wheel in menus does not zoom the view | `No Wheel Zoom In Menus - Enabled` | `true` | While a menu or window with the mouse cursor is open, the mouse wheel does not change the zoom or the field of view of any camera; in the camera panel use its slider. The full-screen map still zooms with the wheel, and zoom on a stick or the keyboard works as before. Applies immediately. |
| Search field in the mission selection | `Mission Search - Enabled` | `true` | Adds a field above the tags of the mission selection (single player and new multiplayer lobby) that shows only missions with the typed text in their name or description. Esc in the field clears it, also when *Esc goes back in menus* is off. A change applies when you open single player or multiplayer again. |
| Message window size (%) | `Chat - Size` | `100` | Size of the message window (chat, kill feed, background and chat input) in percent, 30–100. `100` = game default. The window stays in the top left corner. Applies immediately. |
| Custom mouse cursor | `Custom Cursor - Enabled` | `true` | Replaces the mouse cursor with `plugins\NO_TOOLS\assets\cursor\cursor.png` (hotspot = image center; by default a thin green cross with a faint black outline, 19x19, odd sizes give an exact center pixel). Replace that PNG (transparent background) to use your own cursor; a replaced PNG needs a restart of the game. The option itself applies immediately. |
| Delay of descriptions in this window (s) | `F1 Tooltips - Delay` | `0.7` | How long the mouse has to rest on a name in the F1 window before its description appears, 0–1 second in steps of 0.1. `0` = at once. For the settings of all mods. Applies immediately. |

## Debug

| Option in F1 | Key in the cfg | Default | Description |
|---|---|---|---|
| Detailed log | `Debug Mode - Enabled` | `true` | Verbose output to `BepInEx\LogOutput.log`. Turn it off (`false`) for normal play. Errors are always logged. |

---

## Verification status

The flares and jammer buttons, the fuel on the HUD, the target list and controller input are verified in game on the 12/2026 game version. All other features compile against the current game and their patch targets exist, but they have not been tested in game yet.
