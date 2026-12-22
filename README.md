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
- Currently focused target is displayed on the targeting screen, as well as its information
- **Target Navigation** (Uses **MFD Nav Left/Right**):
  - **Short press** -> Cycle through selected targets (Previous/Next)
  - **Long press** -> Sort targets (Name/Distance)
- **Target Pop/Keep Only** (Uses **MFD Nav Enter**):
  - **Short press** -> Deselect current target
  - **Long press** -> Keep ONLY current target
- **Save/Recall Group** (Uses **MFD Nav Up**):
  - **Long press** -> Save target group
  - **Short press** -> Recall target group
- **Smart Filter** (Uses **MFD Nav Down**):
  - **Short press** -> Keep only data-linked targets
  - **Long press** -> Keep closest targets based on available ammo count
<details>
<summary>Screenshot :</summary>
<IMG src="readme_content/targetlist.png"  alt="1.png"/>
</details>

### 💣 Target Screen delivery indicators and per-shot indicators to indicate launch/detonation "delivery" status

- Show indicators on each side of the Target Screen for each launched missile/bomb; indicators persist ~2s after impact
- Color delivery: green = armor hit, red = miss for instant outcome feedback
- Missiles are on the left side of the screen and bombs are on the right side of the screen
<details>
<summary>Screenshots :</summary>
<IMG src="readme_content/newdeliveryindicator.png"  alt="1.png"/>
</details>

### 🟢 Per-target Ammo Conservation indicator on the Target Screen
- Shows a green dot below the target box on the Target Screen if the target is already being tracked by a deliverable
- Works with multiple targets, each target will have its own indicator
<details>
<summary>Screenshot :</summary>
<IMG src="readme_content/ammocon.png"  alt="1.png"/>
</details>

### 🔘 Separate, dedicated buttons for slot selection (Uses [new bindings](#how-to-setup-the-mod-to-use-your-peripherals))

- Can be assigned to any peripheral button
- Direct-select weapon slots via dedicated buttons (0–5)
- Slot order is based on the order weapons are first shown on the loadout screen

### 💥 Hold-to-deploy buttons for Flares and Jammer (Uses [new bindings](#how-to-setup-the-mod-to-use-your-peripherals))

- Can be assigned to any peripheral button
- While held, the button selects flares or jammer and deploys it, like holding the game's own *Countermeasures* button
- If both are held, flares take priority

### **Quality-of-Life Features**

### ⛽ Fuel HUD

- Shows `FUEL: xx %` below the G readout, with `AFT` (afterburner) or `ABK` (airbrake) on the line below
- Works in both the legacy HUD and the 3D HUD
- Turns orange at 25 % and red below 10 %

### Gun Dot Sight

- Replaces the gun boresight cross with a tiny 4-pixel cross (hollow center) in the primary HUD color
- Works in both the legacy HUD and the 3D HUD; visibility stays the game's (shown while the gun is selected)

### Custom Cursor

- Replaces the mouse cursor with `assets/cursor/cursor.png` in the mod folder (a small green cross by default)
- Use your own cursor by replacing the PNG (transparent background, 15x15 by default, odd sizes give an exact center pixel, hotspot = image center)

### 📊 Weapon & Countermeasure Display MFD (Uses [new bindings](#how-to-setup-the-mod-to-use-your-peripherals))

- Shows flares/jammer status, current weapon name, and ammo in the cockpit
- Per-airframe layouts
- **Toggling between new and original content** (Uses **MFD Nav Toggle Screens**)
  - **Long press** -> Toggle between new and original content
<details>
<summary>Screenshots :</summary>
<IMG src="readme_content/weapon1.png"  alt="1.png"/>
<IMG src="readme_content/weapon2.png"  alt="2.png"/>
</details>

### 📋 Loadout Preview on main MFD

- Displays weapon loadout on the MFD on active slot switch
- Preview duration is configurable (default: 1 second)
- Automatically hides after the specified duration for uncluttered gameplay
- Can be setup to only be shown once when the airframe starts
- Can be setup to display on the HMD (main UI)
  - By default if the vanilla weapon panel is present, the loadout preview will follow its position
  - By default if the vanilla weapon panel is not present, the loadout preview will stay in the top right corner
  - The loadout preview's position is overridable with settings in Config Manager if you don't like the default behaviour
<details>
<summary>Screenshots :</summary>
<IMG src="readme_content/loadout1.png"  alt="1.png"/>
<IMG src="readme_content/loadout2.png"  alt="2.png"/>
</details>

### 📡 Unit marker distance indicator

- Changes HMD marker orientation for enemy air units when within a configurable distance threshold
  - The enemy unit's icon points downwards when the enemy unit is under the threshold
  - The speed at which the icon rotates when crossing the threshold indicates the enemy unit's speed
- Optional “near” sound cue
<details>
<summary>Screenshot :</summary>
<IMG src="readme_content/distance.png"  alt="1.png"/>
</details>

### 🧭 Artificial Horizon on the HMD

- Horizon line always shown
- Cardinal directions are indicated and hidden when in front of the main HUD
- The transparency is configurable
- You can select for which airframe you want the Artificial Horizon to display by editing an included config file
  - The default airframes for this feature are:
    - SAH-46 Chicane
    - VL-49 Tarantula
    - UH-80 Ibis
<details>
<summary>Screenshot :</summary>
<IMG src="readme_content/horizon.png"  alt="1.png"/>
</details>

### **Cosmetic & Enhancement Features**

### ⚡ Boot Screen animation

- A short booting animation is displayed on airframe start
- The animation lasts for 2 seconds

### **Camera features**

### 📷 New cockpit camera QoL inputs (Uses [new bindings](#how-to-setup-the-mod-to-use-your-peripherals))

- Adds a button that smoothly resets the cockpit's camera FOV to it's set default value when pressed
  - The reset speed is configurable in Config Manager
- Adds a button that focuses the cockpit's camera on the closest airbase when held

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
- Hovering your mouse over each setting will give you more details
- Disable/Enable the components you want, and edit their settings if appliable
- **RESTART THE WHOLE GAME** (activated mod components are patched on game start)

### Advanced configuration (Artificial Horizon)

- Open the *config* folder located in *Nuclear Option/BepInEx/plugins/NO_TOOLS*
- Open the text file and follow the instructions in the comments (comments start with *//*)

### How to setup the mod to use your peripherals

- Open Configuration Manager once the main menu of Nuclear Option is loaded
- Click on the *NO_TOOLS* tab
- Bind the controls as you would in-game
  - Press ESC to cancel the assignement
  - Press Delete to clear the assignement
- That's it !

## Common issues

### I've activated/deactivated a feature but I don't see any change ingame

Restart the whole game. Features are patched in at startup.

## Reporting bugs

- Open an issue on [GitHub](https://github.com/polachp/NO_Tools/issues)
- Attach two files:
  - *LogOutput.log*, found in *[your steam folder]/steamapps/common/Nuclear Option/BepInEx/*
  - *Player.log*, found in *[your user folder]/AppData/LocalLow/Shockfront/NuclearOption/*
- Bugs in features NO_TOOLS did not change may also exist in the original NOTT, but please report them here, not to George

## Credits

NO_TOOLS is based on [NO Tactical Tools](https://github.com/clumzy/NO_Tactitools) by George (*cleunaygeorges*). See [LICENSE](LICENSE).

The Custom Cursor feature is inspired by [NOCursorOverride](https://github.com/KopterBuzz/NOCursorOverride) by KopterBuzz (reimplemented, no code or assets copied).
