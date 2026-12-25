# NO_TOOLS – Configuration

NO_TOOLS ([github.com/polachp/NO_Tools](https://github.com/polachp/NO_Tools)) is a modified fork of [NO Tactical Tools](https://github.com/clumzy/NO_Tactitools) (NOTT), updated for the current game version. It also adds a Fuel HUD and hold-to-deploy countermeasures.

## Where to configure

- **In game:** press **F1** (Configuration Manager) and open the **NO_TOOLS** tab. Hover over a setting to see its description.
- **File:** `Nuclear Option\BepInEx\config\NO_TOOLS.cfg`. Edit it only while the game is closed, or the game will overwrite it on exit.
- **Mod:** `Nuclear Option\BepInEx\plugins\NO_TOOLS\`

> **Enabling or disabling a feature (`... - Enabled`) takes effect only after a full game restart.** Features are patched in at startup. Other values (positions, transparency, …) mostly apply immediately.

## Button bindings

Each mod button has three lines in the cfg:

| Key | Meaning |
|---|---|
| `... - Controller Name` | Name of the controller, e.g. `vJoy - Virtual Joystick` |
| `... - Button Index` | Button number (`-1` = unbound) |
| `... - Input` | Summary shown in the UI, e.g. `vJoy - Virtual Joystick \| Button 26 \| 26` |

The easiest way to bind buttons is in F1: click `None - Click to bind` and press the button. **ESC** cancels the binding, **Delete** clears it. If you edit the cfg by hand, `Controller Name` and `Button Index` must match. The `Input` line is only a label.

Controls distinguish a **short press** from a **long press / hold**.

---

## Controls

### MFD Nav
Shared buttons for Target List Controller and CM & Weapon Display. This section doesn't enable anything by itself.

| Button | Used for |
|---|---|
| `MFD Nav - Toggle Screens` | CM & Weapon Display: long press toggles between the mod's display and the original MFD content |
| `MFD Nav - Enter` | Target List: short = keep only the current target, long = deselect current target |
| `MFD Nav - Up` | Target List: long = save target group, short = recall target group |
| `MFD Nav - Down` | Target List: short = keep only data-linked targets, long = keep the closest targets based on available ammo |
| `MFD Nav - Left` | Target List: short = previous target, long = sort targets by name |
| `MFD Nav - Right` | Target List: short = next target, long = sort targets by distance |

### Countermeasures
| Key | Default | Description |
|---|---|---|
| `Countermeasure Controls - Enabled` | `true` | Feature toggle |
| `Countermeasure Controls - Flares - …` | – | Flares button |
| `Countermeasure Controls - Jammer - …` | – | Jammer button |

**Behavior (NO_TOOLS):** while you **hold** the button, the mod selects that station (flares or jammer) and the game deploys it, as if you were holding the game's own *Countermeasures* button. Releasing the button stops deployment. Game rules still apply: nothing deploys on the ground (less than 0.2 m above terrain), and the jammer only works on aircraft that have one. If you hold both buttons, flares take priority.

### Target List Controller
| Key | Default | Description |
|---|---|---|
| `Target List Controller - Enabled` | `true` | Target list control with the MFD Nav buttons (see above). |

### Advanced Slot Selection
| Key | Default | Description |
|---|---|---|
| `Advanced Slot Selection - Enabled` | `true` | Select a weapon slot directly with a dedicated button |
| `Advanced Slot Selection - Slot 0…5 - …` | – | Button for slots 0–5. Slot order follows the loadout screen. Slot 0: long press toggles turret auto control. |

### Camera Tweaks
| Key | Default | Range | Description |
|---|---|---|---|
| `Camera Tweaks - Enabled` | `true` | | Feature toggle |
| `Camera Tweaks - Reset Cockpit FOV - Speed` | `150` | 50–300 | How fast the FOV returns to its default value |
| `Camera Tweaks - Reset Cockpit FOV - …` | – | | Button: smoothly resets the cockpit FOV |
| `Camera Tweaks - Look At Nearest Airbase - …` | – | | Button: while held, the camera looks at the nearest airbase |

---

## HUD

### Fuel HUD (NO_TOOLS)
Shows `FUEL: xx %` below the G readout, with `AFT` (full throttle with afterburner) or `ABK` (idle throttle with airbrake) on the line below. Works in both the legacy HUD and the new 3D HUD (F8). Color: ≤ 25 % orange, < 10 % red.

| Key | Default | Description |
|---|---|---|
| `Fuel HUD - Enabled` | `true` | Feature toggle |
| `Fuel HUD - 3D HUD Vertical Offset` | `-5` | Vertical offset of the text in the 3D HUD (negative = lower). Applies immediately. |

### Gun Dot Sight (NO_TOOLS)
Replaces the gun boresight cross with a thin solid cross (like the F/A-18 gun cross) in the primary HUD color, in both the legacy and the 3D HUD. It shows whenever the gun is selected, with or without a target, and hides with the gear down (game behavior). The sight no longer changes color when the lead lines up; the lead pipper and SHOOT hint work as before.

| Key | Default | Description |
|---|---|---|
| `Gun Dot Sight - Enabled` | `true` | Feature toggle. When off, the game's own cross is shown (unless `Hidden` is on). |
| `Gun Dot Sight - Hidden` | `false` | Hides the boresight cross completely in both HUDs, whether it is the NO_TOOLS cross (`Enabled` on) or the game's own (`Enabled` off). The lead pipper and SHOOT hint stay. Applies immediately. The FunnelGunSight mod draws its own small cross in the funnel; turn that one off with its `ShowPipper` setting. |
| `Gun Dot Sight - Size` | `100` | Size of the cross in percent, 50–400; the line thickness scales with it. `100` is about 14 screen pixels at 1440p in the 3D HUD (grows with the resolution) and 14 pixels at any resolution in the legacy HUD. Applies immediately. |

### Map Zoom (NO_TOOLS)
The full-screen map opens with the last used zoom instead of the default one. Only the zoom is remembered, not the position, and only until the game is closed. The minimap does not change.

| Key | Default | Description |
|---|---|---|
| `Map Zoom - Enabled` | `true` | Feature toggle |

### HUD Scaling Range (NO_TOOLS)
Widens the sliders *HMD/HUD Text Scaling* and *Unit Icon Scaling* in the game's own settings from 75–150 % to 25–200 %. Set the values there; the game saves them and applies them only to the 3D HUD. With the feature off, the game limits a saved value to 75–150 % again.

| Key | Default | Description |
|---|---|---|
| `HUD Scaling Range - Enabled` | `true` | Feature toggle |

---

## HMD (helmet)

### Unit Marker Distance Indicator
An enemy aircraft's icon on the HMD turns to point downward once it is closer than the set distance.

| Key | Default | Range | Description |
|---|---|---|---|
| `Unit Marker Distance Indicator - Enabled` | `true` | | Feature toggle |
| `Unit Marker Distance Indicator - Threshold` | `10` | 5–50 | Distance in km |
| `Unit Marker Distance Sound - Enabled` | `true` | | Sound cue when a unit crosses the threshold |

---

## MFD and target screen

### CM & Weapon Display
Flare/jammer status, weapon name and ammo on the cockpit MFD. `MFD Nav - Toggle Screens` (long press) switches between the new and original content.

| Key | Default | Description |
|---|---|---|
| `CM & Weapon Display - Enabled` | `true` | Feature toggle |
| `CM & Weapon Display - Vanilla UI - Enabled` | `false` | Also keep the game's original weapon display |

### Loadout Preview
Shows your loadout on the main MFD after a slot switch.

| Key | Default | Range | Description |
|---|---|---|---|
| `Loadout Preview - Enabled` | `true` | | Feature toggle |
| `Loadout Preview - Only Show On Boot` | `false` | | Show only when the aircraft starts up |
| `Loadout Preview - Duration` | `1` | 0.5–3 | Display time in seconds |
| `Loadout Preview - Send To HMD` | `false` | | Also show on the HMD |
| `… - Send To HMD - Show Borders` | `true` | | Border on the HMD |
| `… - Send To HMD - Manual Placement` | `false` | | Manual placement on the HMD |
| `… - Send To HMD - Position X` / `Y` | `0` / `0` | ±960 / ±540 | Position when placed manually |
| `… - Send To HMD - Background Transparency` | `0.6` | 0–0.8 | Background transparency |
| `… - Send To HMD - Text and Border Transparency` | `0.8` | 0–0.8 | Text and border transparency |

### Delivery Checker
| Key | Default | Description |
|---|---|---|
| `Delivery Checker - Enabled` | `true` | Indicators for launched missiles (left) and bombs (right) on the target screen. Green = hit, red = miss. |

### Ammo Conservation Indicator
| Key | Default | Description |
|---|---|---|
| `Ammo Conservation Indicator - Enabled` | `true` | Green dot below a target that your munitions are already tracking |

---

## Other

| Key | Default | Description |
|---|---|---|
| `Chat - Size` | `100` | Size of the message window (chat, kill feed, background and chat input) in percent, 30–100. `100` = game default. The window stays in the top left corner. Applies immediately. |
| `Custom Cursor - Enabled` | `true` | Replaces the mouse cursor with `plugins\NO_TOOLS\assets\cursor\cursor.png` (hotspot = image center; by default a thin green cross with a faint black outline, 19x19, odd sizes give an exact center pixel). Replace that PNG (transparent background) to use your own cursor. Applies immediately. |
| `Debug Mode - Enabled` | `true` | Verbose output to `BepInEx\LogOutput.log`. Turn it off (`false`) for normal play. Errors are always logged. |

## Verification status

Countermeasures, Fuel HUD, Target List and controller input are verified in game on the 12/2026 game version. All other features compile against the current game and their patch targets exist, but they have not been tested in game yet.
