# Documentation index

Look here before reading the decompiled code of the game. If you find something that is missing or wrong, add or correct it here.

## How the game works

| File | Answers |
|---|---|
| [game/missiles.md](game/missiles.md) | Seeker types, what makes each lose you, flares and jammer, what you see and hear, notch line |
| [game/radar-and-warnings.md](game/radar-and-warnings.md) | Radar range and detection, lock, pings, jamming, datalink, what the game tells you and what it does not |
| [game/hud-and-camera.md](game/hud-and-camera.md) | 3D and 2D HUD, camera modes, zoom and FOV, inertia, shake, head tracking |
| [game/flight-effects.md](game/flight-effects.md) | G and blackout, angle of attack, gear, afterburner, flaps and speed limits, fuel and terrain warnings |
| [game/weapons-delivery.md](game/weapons-delivery.md) | `REL`, `ToF`, CCIP, bomb arming, laser, range cues, salvos, rearming and changing weapons |
| [game/airbases-and-logistics.md](game/airbases-and-logistics.md) | Capturing and repairing an airbase, cargo and the sling hook, rearmers and refuelers, pilots on the ground, rewards |
| [game/sound.md](game/sound.md) | Mixer groups, what plays where, volume parameters, filters |
| [game/input.md](game/input.md) | Rewired, `UnityEngine.Input` and the Input System, which class reads what |
| [game/aircraft-selection.md](game/aircraft-selection.md) | What opens and ends the aircraft selection, the full-screen map, camera and Esc there |
| [game/mission-selection.md](game/mission-selection.md) | Where the mission selection is used, tabs and tags, layout |

## How the mods work

Features are described only in the documents of each mod.

| Mod | Where |
|---|---|
| NO_TOOLS (this repo) | [README](../README.md) features and installation, [CONFIG](../CONFIG.md) every setting and button, [CHANGELOG](../CHANGELOG.md) changes, [AGENTS](../AGENTS.md) code layout, build and pitfalls |
| NO_BetterTargeting | `README.md`, `CONFIG.md` and `CHANGELOG.md` in its own repo (not public) |
| NO_BetterWeaponPresets | `README.md` and `CHANGELOG.md` in [its repo](https://github.com/polachp/NO_BetterWeaponPresets) |

## Other

- [tts-natural-voices-guide.md](tts-natural-voices-guide.md): natural voices for text to speech.

## Rules for `game/`

- Each file names the game build it was checked against. After a game update, check a fact again before relying on it and raise the build only for a file that was checked whole.
- First the plain answer for a player, then the class and method in parentheses.
- *Asset* marks a value read from the installed game's files. It wins over the default in the code. *Calculated* marks a number worked out from the code and asset values. Neither was measured in flight.
- What was not checked is listed under "Not verified". No guesses, no copied game code.
- Values in assets can be read with UnityPy and TypeTreeGeneratorAPI: they build the field layout of a component from the game's own assemblies. Only read the game's files.
