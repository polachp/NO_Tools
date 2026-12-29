# Sound

Game build 0.35.4, asset `MasterAudioMixer`.

## Mixer groups

| Group | Volume parameter (`AudioMixerVolume`) | What plays there |
|---|---|---|
| `Master` | `MasterVolume` | everything |
| · `Effects` | `EffectsVolume` | the four groups below |
| · · `Effects_Main` | none | canopy, bays, ramps, doors |
| · · · `Effects_General` | none | engines, wind, airflow, cockpit rattle, gear, flares, most weapons and missiles |
| · · · `Effects_Heavy` | none | cannons, explosions, rotor strikes |
| · · `Effects_Internal` | `EffectsInternalVolume` | cockpit display (`TacScreenAudioSource`), for example the start-up |
| · `Interface` | `InterfaceVolume` | voices and warnings: gear, stall, fuel, terrain, overspeed, damage, rotor speed; the ECM hum; the first tone of a missile warning |
| · · `RadarWarning` | `RadarWarningVolume` | radar pings |
| · · `MissileAlert` | `MissileAlertVolume` | the repeating missile alarm |
| · · `JammedNoise` | `JammedNoiseVolume` | noise when you are jammed |
| · `Menu` | `MenuVolume` | menus |
| · `Music` | `MusicVolume` | music |

A dot is one level down. The volume of a group also applies to the groups below it. So the first tone of a missile follows `Interface` only, and its repeating alarm follows `MissileAlert` and `Interface`.

**The engines share their group with guns and missiles**, so the mixer cannot separate them. It has to be done per sound source, as `Helmet` does.

`Effects_General` lowers itself while something plays in `Effects_Heavy` (a compressor driven by a send from that group).

## Volume settings

The player's value is linear from 0 to 1, default 0.75, saved in `PlayerPrefs` under the name of the parameter and converted to decibels. `AudioMixerVolume.SetValue` **saves** it, so a mod that wants a temporary change must not use it.

## Filters

| Parameter | On group | Set by |
|---|---|---|
| `EffectLowPassCutoff` | `Effects_Main` | canopy: 8000 Hz closed, 22000 open or with broken glass, 22000 outside the cockpit view (`Aircraft.UpdateCanopyAudioFilter`) |
| `EffectChorusDryMix` | `Effects_Main` | the same: 0.7 closed, 1 open |
| `MasterLowPassCutoff` | `Master` | blackout: from 22000 down to 250 Hz (`GLOC`) |

The canopy filter covers `Effects_General` and `Effects_Heavy`, but **not** `Effects_Internal` and the warnings. The blackout filter covers everything.

## Playing a sound from a mod

- `SoundManager.i` holds the groups (`EffectsMixer` is `Effects_General`, `HeavyEffectsMixer` is `Effects_Heavy`) and shared sources.
- `SoundManager.PlayInterfaceOneShot` plays over other sounds and cannot be stopped or changed alone. For that, make an own `AudioSource` with `outputAudioMixerGroup = SoundManager.i.InterfaceMixer`.
- `SoundManager.PlayInterface` stops whatever was started the same way.
- An `AudioLowPassFilter` works on all sources of its object. Engines share objects with warnings in some aircraft, and the wind shares its object with the `AudioListener`.
- The wind source is called `windNoiseExternal`, but it plays in the cockpit too.
- In the cockpit view the game switches the engines to their inside sounds (`Aircraft.SetCockpitSounds`), until the canopy opens.

## Not verified

- What can be heard of the compressor, and its exact effect.
- A few weapon models have a source without any group (24 in the assets). Whether they ever play was not checked.
