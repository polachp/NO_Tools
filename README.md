# ☢️ NO_TOOLS ☢️

---

## About

NO_TOOLS is a fork of [Nuclear Option Tactical Tools](https://github.com/clumzy/NO_Tactitools) (NOTT 0.7.2) by George, updated for the current version of Nuclear Option.

It keeps NOTT's immersion and QoL focus: less repetitive UI work, no automation of core combat, and a *vanilla* feel. Every feature can be turned on or off.

What changed compared to NOTT 0.7.2 is listed in [CHANGELOG.md](CHANGELOG.md).

All settings are documented in [CONFIG.md](CONFIG.md).

## Main features

### **Combat & Targeting Features**

### 💾 Target list handling (Uses [new bindings](#how-to-setup-the-mod-to-use-your-peripherals))

- Control and navigate through your target list
- The length of a long press is the game's own setting *Button Hold Delay*
- The current target is outlined in the target camera with its information; it is the game's own current target, so the HUD and the weapons use the same one
- **Next / previous target** (buttons **Next target / sort by distance** and **Previous target / sort by name**):
  - **Short press** -> Make the previous/next selected target the current one
  - **Long press** -> Sort targets (Name/Distance); the first one becomes the current target
- **Keep or deselect the current target** (button **Keep only this target / deselect it**):
  - **Short press** -> Keep ONLY current target
  - **Long press** -> Deselect current target
- **Save and recall a group** (button **Recall / save target group**):
  - **Long press** -> Save target group
  - **Short press** -> Recall target group
- **Filter** (button **Keep data-linked / closest targets**):
  - **Short press** -> Keep only data-linked targets
  - **Long press** -> Keep closest targets based on available ammo count
<details>
<summary>Screenshot :</summary>
<IMG src="readme_content/targetlist.png"  alt="1.png"/>
</details>

### 🟢 Dot on targets already under attack
- Shows a green dot below the target box in the target camera if a weapon is already on its way to the target, also one fired by somebody else
- Works with multiple targets, each target will have its own indicator
<details>
<summary>Screenshot :</summary>
<IMG src="readme_content/ammocon.png"  alt="1.png"/>
</details>

### Missile and bomb counter with time to impact

- The target camera counts the weapons launched by your own aircraft: missiles `M` on the left, bombs and glide bombs `B` on the right
- Yellow = in flight, green = hit, red = missed; a result disappears after 3 s. *Hit* means that the weapon hit something other than terrain or water, or that its proximity fuse set it off right at its target. It does not say whether the target was destroyed
- Beside the yellow number, seconds for the weapon that hits first: `12 ACT` until the radar of an `ARH` missile turns on, `8 TTG` until a missile hits, `21 TTI` until a bomb hits
- The time is an estimate from the distance to the position of the target your side knows and from the closing speed. There is none without a target or its position, and in the first 3 s of a missile

### Hold SA button (Uses [new bindings](#how-to-setup-the-mod-to-use-your-peripherals))

- SA is the game's own cockpit picture with contacts, radar pings and missiles. With a target selected, the target camera covers it. The button holds SA instead of the camera
- SA stays for the next targets and without a target until you press the button again; then the camera comes back. A small label `SA HOLD` shows the hold. Without a target and without a hold the button does nothing. Every new aircraft starts without a hold
- The landing camera and the target camera picture of the 3D HUD do not change

### 🔘 Weapon slot buttons (Uses [new bindings](#how-to-setup-the-mod-to-use-your-peripherals))

- Can be assigned to any peripheral button
- Direct-select weapon slots via dedicated buttons (0–5)
- Off by default and set up only in the cfg file ([CONFIG.md](CONFIG.md#weapon-slot-buttons)), not in the F1 window, where they were easy to confuse with the separate mod NO_BetterWeaponControls: a button bound in both mods would do both things
- Slot order is based on the order weapons are first shown on the loadout screen

### Laser rockets only at lased targets

- With several targets selected, one press fires laser rockets (AGR-18, AGR-24) only at the targets lased at that moment, by you or by an ally. The game fires one at every selected target, although an aircraft lases only the first 1 to 4 of them
- If none of them is lased, nothing is fired. With one selected target and with other weapons nothing changes
- The mod LaserRocketFix is not needed and must not run together with this option: both change the same part of the game

### 💥 Flares and jammer buttons (Uses [new bindings](#how-to-setup-the-mod-to-use-your-peripherals))

- Can be assigned to any peripheral button
- While held, the button selects flares or jammer and deploys it, like holding the game's own *Countermeasures* button
- If both are held, flares take priority

### **Quality-of-Life Features**

### ⛽ Fuel on the HUD

- Shows `FUEL: xx %` below the G value, with `AFT` (throttle in the afterburner range) or `ABK` (airbrake) on the line below
- Works in both the legacy HUD and the 3D HUD
- Turns orange at 25 % and red below 10 %
- Hidden in an aircraft with the Cockpit RWR page
- Bingo voice: says "Bingo, Bingo" once when the fuel falls to an adjustable limit (25 % by default), in every aircraft. After a refuel above the limit it can speak again

### Gun cross and nose mark

- One option for the gun cross: a circle with a dot and four ticks (like the F/A-18 gun reticle), the game's own, a thin solid cross (like the F/A-18 gun cross) in the primary HUD color with adjustable size, or no cross at all, e.g. to use only the funnel of the FunnelGunSight mod
- The nose mark in the middle of the HUD is a `W` (like the F/A-18 waterline symbol) or the game's small cross
- Works in both the legacy HUD and the 3D HUD; visibility stays the game's (the gun cross replaces the nose mark while the gun is selected and the gear is up)

### Map: remember zoom

- The full-screen map opens with the zoom you last used, instead of the default zoom; it still centers on you
- The zoom is remembered until you close the game

### Map: remember open panels

- The panels beside the full-screen map that were open last time open with it again, also in the next mission and after a restart of the game; a closed side stays closed
- The first time: your faction on the left, `TGT` on the right

### Map in the aircraft selection

- The game's own action *Map* opens the full-screen map also while you choose the aircraft, weapons, fuel and livery. No new binding
- The same action or Esc closes the map and the selection is there again as you left it. Without the map, Esc still goes back as in the game
- Zoom, filters, panels and tooltips work as usual. A click on a unit or a player selects it, but the camera stays at your aircraft, and *Jump Map* does nothing
- Another airbase cannot be chosen on this map. For that use BACK, as in the game
- If the airbase is lost meanwhile, the game returns to its own map as before

### HUD: nozzle and wing angle

- The drawing of the nozzle angle (VT-7, FS-20, EW-25) and of the wing angle (VL-49, AB-4) at the right side of the HUD is half as large, its text about 70 %, both in their place. *Nozzle and wing angle gauge size (%)* sets it from 30 to 100 % (100 % = as in the game)
- Works in both the legacy HUD and the 3D HUD; the game's fading of the drawing stays, and the drawings on the cockpit displays keep their size

### HUD: text and icon size

- Widens the game settings *HMD/HUD Text Scaling* and *Unit Icon Scaling* from 75–150 % to 25–200 %
- The game applies both settings only to the 3D HUD

### HUD: incoming missiles

- The missiles flying at you are shown above the small map, aligned with its right edge, as on the [Cockpit RWR](#cockpit-rwr), in place of the game's text (`MSL [ARH] 3.2km`): the distance of the nearest one in large text, red up to 5 km, with a tag of its type (oval `IR`, filled hexagon `ARH`, hollow hexagon `SARH`, rectangle `OPT` or any other), both on a dark translucent plate. Up to two further missiles are small lines below it (`IR 4.8km`)
- Only the missiles the game lists there itself. The notch box on the HUD, the lines on the map and the sounds stay
- Works in both the legacy HUD and the 3D HUD, where it follows the game's *HMD/HUD Text Scaling*. It has no glow, unlike the other texts of the 3D HUD

### HUD: arming time of bombs

- A bomb dropped too low hits before it is armed and does not explode. Beside the time of fall the HUD shows the time the bomb needs: `ToF 6.2/8.0`, for all free-fall bombs
- Red when the bomb would hit before it is armed: without a target the text, the mark of the impact and its line, with a target only the text (`REL` and the markers still say when to drop)
- Without a target the time counts to the point of impact, not to the ground below you as in the game, so it is right in mountains too
- Works in both the legacy HUD and the 3D HUD

### Widest cockpit view

- Limits how far the cockpit view zooms out, from 120° (game default) down to 20°. Set it to your default FOV and zooming all the way out always returns to it

### Pilot breathing

- Under high G (from 5 G, adjustable) you hear the pilot breathe in quickly, hold and breathe out, then catch their breath after the pull; more hurried at higher G and in longer pulls, never the same twice
- Only in the cockpit view, with a volume setting. It follows only the G shown on the HUD, so it tells nothing about how close you are to a blackout, and it does not change the flight

### Helmet

- The engines and the airflow (wind, airbrake, high angle of attack) of your own aircraft are quieter in the cockpit view, as if you wore a helmet: half the volume by default, adjustable from 0 to 100 % (game default). An optional switch also damps their high tones
- Warnings, beeps, voices, weapons, gear, cockpit rattle, other aircraft and external views stay as in the game

### Message window size

- Makes the message window (chat, kill feed, background and chat input) smaller, from 100 % (game default) down to 30 %

### Esc goes back in menus

- Esc does the same as the Back, Close or Cancel button of the menu on top, one step per press. The first Esc in a text field or an open dropdown only ends the input
- Outside a mission: settings, single player and mission selection with the mission customization, multiplayer (lobby list, lobby details, new lobby, password, joining), encyclopedia, workshop, the news panels and the exit question of the main menu
- In a mission: settings opened from the pause, the question before ending a game with other players, the donation panel in the aircraft selection, an invitation from a friend
- Control bindings and Tobii settings: Esc cancels waiting for a key or closes the open window, then closes the screen like `Done`
- The game still handles Esc itself in the pause menu, aircraft selection, chat, camera panel and on the full-screen map. Esc does nothing in the first screen of the main menu, on loading screens and in windows with only an `OK` button. The mission editor, including its menu for a new or saved mission, stays as it is

### Mouse wheel in menus does not zoom the view

- While a menu or window with the mouse cursor is open (pause, settings, control bindings, leaderboard, chat, questions, aircraft selection, camera panel, full-screen map), the mouse wheel does not zoom the view behind it, in any camera
- The full-screen map itself still zooms with the wheel, and a zoom on a stick or the keyboard works as before

### Search field in the mission selection

- A field above the tags narrows the list, while you type, to missions with the text in their name or description; upper and lower case are the same
- It works together with the open tab and the selected tags, and the numbers at the tags count only the missions shown. The text stays when you change the tab
- Esc in the field clears it
- In single player and in the mission selection of a new multiplayer lobby

### No game input from the F1 window

- While the Configuration Manager window (F1) is open, the mouse controls only that window: no zoom, clicks or view movement in the game. The keyboard is kept from the game only while you type in a text field of the window; the search box has the keyboard right after opening
- The stick, other controllers and head tracking keep working. When the window closes, the game gets the mouse back as soon as its buttons are released
- Always on

### Descriptions beside the F1 window

- A click on the name of a setting in the Configuration Manager window (F1) shows its description beside the window, so it does not cover the settings: on the right, or on the left when there is no room on the right. When neither side has room, it is in the window under the name. Moving the mouse over a name shows nothing
- It stays while you change values. A second click on the name, a click on an empty place, scrolling, another search text or closing the window hides it; a click on another name shows that one
- Works for the settings of all mods
- Always on

### Custom mouse cursor

- Replaces the mouse cursor with `assets/cursor/cursor.png` in the mod folder (a thin green cross with a faint black outline by default)
- Use your own cursor by replacing the PNG (transparent background, 19x19 by default, odd sizes give an exact center pixel, hotspot = image center) and restarting the game

### Game fix: stuck 3D HUD loading screen

- When the game skips the cockpit boot sequence, its 3D HUD loading screen (`[VeryLongAndVeryCoolAppName` with a bar) could stay on the HUD forever; NO_TOOLS hides it once you are airborne
- Always on

### 📊 Weapon display in the cockpit (Uses [new bindings](#how-to-setup-the-mod-to-use-your-peripherals))

- Shows flares/jammer status, current weapon name, and ammo in the cockpit
- Per-airframe layouts
- **Toggling between new and original content** (button **Switch cockpit display**)
  - **Long press** (the game's *Button Hold Delay*) -> Toggle between new and original content
<details>
<summary>Screenshots :</summary>
<IMG src="readme_content/weapon1.png"  alt="1.png"/>
<IMG src="readme_content/weapon2.png"  alt="2.png"/>
</details>

### Cockpit RWR

- A radar warning receiver in the style of the F/A-18 on the cockpit display, in place of the engine panels (in the four-engined Alkyon AB-4, VL-49 and C-75 only two of the four). It shows only what the game already tells you elsewhere
- Up is your nose. The distance from the middle is the danger, not a range: outer band = a radar detects you (yellow), middle band = it has you locked (red and underlined), inside the inner ring = missiles on their way to you
- Units your side knows show their type (`67` with a roof = KR-67, `45` = SAM with RAM-45, `RDR` = radar), all others `U`
- Who has you locked, in red: `LOCK`, the short name of the unit and its distance from the position your side knows (`LOCK` / `BOLTSTRIKE` / `18km`), the nearest one if there are more. Units your side does not know: `LOCK` / `UNKNOWN` without a distance. Aircraft never show it, because the game does not say it for them
- The nearest missile: its distance in large bold text beside or below the circle, red up to 5 km, with a tag of its type in the same color: oval = `IR`, filled hexagon = `ARH` (its own radar), hollow hexagon = `SARH` (guided by the radar of someone else), rectangle = `OPT` (optical) or any other. Up to two further missiles are small lines below it (`IR 6.8km`)
- All known missiles are blinking symbols in their direction, closer to the middle the closer they are, the nearest one a bit larger: circle `IR`, filled diamond `A` = `ARH`, hollow diamond `S` = `SARH`, square `O` = optical, square `M` = any other. For radar guided missiles (`ARH`, `SARH`) a dashed line shows the direction of the game's notch line
- Lights for landing gear, airbrake and afterburner (only those the aircraft has). `GEAR` blinks while the gear moves and has the warning color while the gear is down and you fly faster than its limit. It replaces the game's gear icon on the HUD; the game's voices and the brake icon stay
- In every aircraft with a cockpit display, arranged to the space of its engine panels. In the VT-7 it also takes the place of the nozzle drawing above the engine panel; the nozzle angle stays on the HUD

### 📋 Loadout preview

- Shows all weapon slots and their ammo on the cockpit display after you select another weapon
- Preview duration is configurable (default: 1 second)
- Automatically hides after the specified duration for uncluttered gameplay
- Can be setup to only be shown once when the airframe starts
- Can have its own position on the cockpit display
- The display of the weapons on the helmet sight (top right corner of the screen) moved to a separate mod that is not published yet
<details>
<summary>Screenshots :</summary>
<IMG src="readme_content/loadout1.png"  alt="1.png"/>
<IMG src="readme_content/loadout2.png"  alt="2.png"/>
</details>

## Installing

### :one: Installing BepInEx

- Download the BepInEx version corresponding to your OS [here](https://github.com/BepInEx/BepInEx/releases)
- Extract the content of the ZIP file to the root of your Nuclear Option folder (usually *[your steamapps folder]/common/Nuclear Option*)
- Your Nuclear Option folder should normally have a new folder called *BepInEx* inside

### :two: Installing Configuration Manager (to configure the mod)

- Download Configuration Manager [here](https://github.com/BepInEx/BepInEx.ConfigurationManager/releases)
  - **🚨 Make sure you download the BepInEx5 version 🚨**
- Extract the content of the ZIP file to the root of your Nuclear Option folder
- The BepInEx folder in your Nuclear Option folder should now have a new folder called *plugins* inside
- Press F1 in-game to display the configuration menu
- If the configuration menu doesn't show up, follow these steps :
  - Go to *Nuclear Option/BepInEx/config* and open *BepInEx.cfg*
  - Set **HideManagerGameObject** to **true**
  - You can change the shortcut by editing the setting **Show config manager** in *com.bepis.bepinex.configurationmanager.cfg*

### :three: Installing the mod

- Download NO_TOOLS [here](https://github.com/polachp/NO_Tools/releases)
- Extract the content of the ZIP file in *Nuclear Option/BepInEx/plugins* (where Configuration Manager is already located)
- The plugins folder should now have a new folder called *NO_TOOLS* inside
- If you have NOTT installed, remove its *NO_Tactitools* folder first: both mods patch the same things
- To build from source, run `dotnet build -c Release` in the *NO_Tools* project folder. It builds straight into the game's *BepInEx/plugins/NO_TOOLS* folder (default Steam path; override with `-p:GameDirectory=...`)

## Configuring the mod

### How to activate/deactivate and configure features

- Open Configuration Manager once the main menu of Nuclear Option is loaded
- Click on the *NO_TOOLS* tab
- Hovering your mouse over the name of a setting will give you more details
- Disable/Enable the components you want, and edit their settings if appliable
- No setting needs a restart of the game; some apply with the next aircraft, their description says so

### How to setup the mod to use your peripherals

- Open Configuration Manager once the main menu of Nuclear Option is loaded
- Click on the *NO_TOOLS* tab
- Bind the controls as you would in-game
  - Press ESC to cancel the assignement
  - Press Delete to clear the assignement
- That's it !

## Common issues

### I've activated/deactivated a feature but I don't see any change ingame

Look at the description of the setting: some apply with the next aircraft, the map ones when the map opens next time. No setting needs a restart of the game.

## Reporting bugs

- Open an issue on [GitHub](https://github.com/polachp/NO_Tools/issues)
- Attach two files:
  - *LogOutput.log*, found in *[your steam folder]/steamapps/common/Nuclear Option/BepInEx/*
  - *Player.log*, found in *[your user folder]/AppData/LocalLow/Shockfront/NuclearOption/*
- Bugs in features NO_TOOLS did not change may also exist in the original NOTT, but please report them here, not to George

## Credits

NO_TOOLS is based on [NO Tactical Tools](https://github.com/clumzy/NO_Tactitools) by George (*cleunaygeorges*). See [LICENSE](LICENSE).

The custom mouse cursor is inspired by [NOCursorOverride](https://github.com/KopterBuzz/NOCursorOverride) by KopterBuzz (reimplemented, no code or assets copied).

The breathing sounds are cut from [Heavy breath male](https://freesound.org/s/538870/) by AdrianoAnjos, [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
