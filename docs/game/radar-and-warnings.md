# Radar and warnings

Game build 0.35.4. Values are from the asset files unless marked otherwise.

## What a radar sees

A radar scans every 4 s (`TargetDetector.RepeatSearch`). A target is detected when it is in the cone, above the horizon, in line of sight, and its signal is strong enough (`Radar`, `DetectorManager`, `RadarParams.GetSignalStrength`):

- the signal falls with distance and grows with the **radar signature** (fourth root, so 16 times smaller means half the range);
- **ground clutter** weakens it: you are low, or the radar looks down at you;
- **speed toward or away** from the radar multiplies a signal that already passes. It does not extend the range, it only helps against a jammer;
- your **jammer** is subtracted last.

The "range" of a radar is a nominal value. Calculated share of it at which a clean aircraft is detected without clutter:

| Aircraft | Signature | Share | By a 50 km radar |
|---|---|---|---|
| FS-20, Q-4D | 0.001 | 36 % | 18 km |
| KR-67 | 0.0015 | 39 % | 20 km |
| AB-4 | 0.0025 | 45 % | 22 km |
| EW-25 | 0.006 | 56 % | 28 km |
| SFB-81 | 0.01 | 63 % | 32 km |
| SAH-46 | 0.02 | 75 % | 38 km |
| UH-90 | 0.03 | 83 % | 42 km |
| FS-12 | 0.08 | 106 % | 53 km |
| T/A-30, VT-7 | 0.12 | 118 % | 59 km |
| CI-22 | 0.5 | 168 % | 84 km |
| A-19 | 0.6 | 176 % | 88 km |
| VL-49, C-75 | 3, 20 | 200 % (the limit) | 100 km |

Loaded weapons and pods can add to the signature (`ModifyRCS`); how much is set per mount.

## Radars

| Unit | Range | Cone from the nose |
|---|---|---|
| FS-12 | 40 km | 30° |
| VT-7 | 35 km, needs a stronger signal | 30° |
| FS-20, KR-67 | 50 km | 30° |
| EW-25, SFB-81, AB-4 | 50 km | 60° |
| Boltstrike | 25 km | all around |
| Radar trucks (HLT, MSV), radar station, Annex and Hyperion carriers | 50 km | all around |
| Dynamo destroyer, Argus frigate | 60 km | all around |
| Shard corvette, Cursor LFD | 25 km | all around |
| Mounts `Radome` and `AESA Radar` | 100, 150 km | all around |

All other aircraft have no radar of their own. Every aircraft also has a visual sensor: every 2 s, up to 10 km (12 km in SFB-81, AB-4 and C-75), less for targets that are hard to see.

## Datalink

Everything one unit detects is known to the **whole side at once**, at any distance. Jamming does not cut it (`FactionHQ.trackingDatabase`, `RpcUpdateTrackingInfo`). For 4 s after the last sighting the position is live, then it stays at the last known place (`TrackingInfo`).

VT-7, FS-12, FS-20, KR-67, SFB-81, AB-4 and EW-25 also reveal to their side every ground or ship radar whose beam reaches them, even one that does not see them. EW-25 does it with aircraft and missile radars too (`RadarLocator`).

## Radar warnings

Every scan that reaches you is a ping (`Aircraft.onRadarWarning`), up to **twice** the range of the radar and only in line of sight. So you hear radars that do not see you yet.

| State | Meaning | Sound | Map line |
|---|---|---|---|
| new | first ping from this unit in this aircraft's life | own sound | by the state below |
| not detected | the ping is too weak to see you | own sound | 1 s |
| detected | it should see you | own sound | 2 s |
| target (`isTarget`) | it should see you **and** you are its target | own sound | 4 s |

On the HUD a detected ping highlights the icon of a known unit, or shows a mark in the direction of an unknown one, fading over 4 s (`RadarWarning`). The cockpit display (SA picture) shows an icon if your side knows the unit and it is on the picture, otherwise a line in its direction (`TacScreen`).

What the game does not tell you:

- **An enemy aircraft never counts as targeting you**, even when it does (`UserCode_RpcGetRadarWarning`).
- "Detected" is an estimate on your side. It leaves out your jammer, your speed and the real clutter (`EstimateDetection`).
- `SARH` guidance itself makes no ping. You hear only the normal scans of the launcher.
- The distance of an unknown radar. You get only its direction at the last ping.
- Missiles outside the rules in [missiles](missiles.md#what-you-see-and-hear).

## Lock

There is no separate radar lock step. A ground or ship unit counts as targeting you when you are the target of one of its weapon stations, so also **before it fires**. A radar unit without weapons counts when a missile it guides is locked on you (`Unit.CheckIsTarget`, `Radar.CheckIsTarget`).

## Jamming

Two different things:

| | Radar ECM (countermeasure) | Jamming pod (weapon) |
|---|---|---|
| Effect | lowers **your own** signal while you hold the button | blinds the **target's** radar or an `ARH` or `SARH` missile |
| Works against | every radar and radar missile, best in the notch or when the signal is weak | the selected target, if it is tracked and in line of sight |
| Strength | 8 in most aircraft, 7 in C-75, 6 in Q-4D, ECM pod 4 | full up close, zero at 80 km |
| Limit | electric charge; less charge, less effect | the same |

(`RadarJammer`, `JammingPod`, `PowerSupply`.) VL-49, UH-90 and CI-22 have no built-in ECM. The `ECM Pod` mount adds one; its description in the game says too that notching may be needed. A jammed radar detects nothing and stops guiding its missiles (`Radar.IsJammed`). It recovers in about a second or less after the jamming ends.

When a pod jams **you**, you see the jammer's direction on the HUD, distorted icons and hear noise (`RadarWarning_OnJammed`, `CombatHUD`). A unit jammed by a pod is marked on the map while its radar is jammed (`JammedMarker`).

## Not verified

- Which aircraft can carry the mounts `Radome`, `AESA Radar` and `ECM Pod`.
- The delay of pings and warnings in multiplayer.
