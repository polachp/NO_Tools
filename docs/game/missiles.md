# Missiles

Game build 0.35.4. Values are from the asset files unless marked otherwise. Nothing here was measured in flight.

## Seeker types at a glance

The type in brackets on the HUD is `MissileSeeker.GetSeekerType()`.

| Type | Weapons | Guided by | Main defense |
|---|---|---|---|
| `IR` | MMR-S3, IRM-S2, IRM-S1 | your engine heat | flares, low throttle, terrain |
| `ARH` | AAM-29 Scythe, AAM-36 Scimitar, NL-98 | datalink, then its own radar | notch **with** radar jammer, terrain, low flight |
| `SARH` | StratoLance R9, RAM-45 | radar of the launcher, all the way | the same, but toward the **launcher's radar**; jam that radar |
| `Optical` | AGM-48, AGM-68, ATP-1, AT-145, Tusko-B, Eyeball, guided 76 and 127 mm shells, bombs | sight of the target | terrain, fast crossing flight; no countermeasure |
| `ARAD` | ARAD-116 | radar emissions | turn the radar off, terrain |
| `INS / Opt.` | AShM-300, AGM-99, ALM-C450, ALND-4 | known position, then sight | terrain, crossing speed |
| `INS` | Piledriver, MLRS rocket, 155 mm shell | known position | move away |
| `Laser` | AGR-18, AGR-24 | laser spot | break the line of sight |

Flares list only `IR` as their threat, the radar jammer `ARH` and `SARH` (`FlareEjector`, `RadarJammer.GetThreatTypes`). **Chaff exists in the code, but no aircraft in this build carries it** (no `ChaffEjector` in the assets).

## IR (`IRSeeker`)

- It must see the target at launch. Terrain between you and it breaks the lock for good.
- Each flare counts once, at the moment it is launched, and adds to a sum that never falls. When the sum passes a threshold, the missile follows that flare and does not come back to you (`IRSeeker_OnTargetFlare`). Before that, flares only make it less accurate.
- The threshold is higher with a **hot engine**, seen from **behind** (3 times the side view; head-on 1.5 times). It is lower when the missile looks into the **sun** in a clear sky, and lowest at about 3/8 of its maximum range.
- Flares help more to the side of the line between you and the missile than along it, up to twice.
- After 5 s of flight the resistance starts to grow, at 10 s it is double. Base: IRM-S1 1.75, IRM-S2 2.0, MMR-S3 2.1.
- Calculated for KR-67 against IRM-S2 younger than 5 s, no sun: 2 to 3 flares from the side at idle, 12 to 24 from behind at full thrust. One press releases 2 flares (one in the Q-4D).
- Engine heat, idle to full: FS-12 2–6.5, KR-67 2–5.8, T/A-30, VT-7, EW-25 and Q-4D 2–5, FS-20 1.5–4, SFB-81, AB-4 and C-75 1–4, VL-49 3–4, A-19 and CI-22 2–2.5, SAH-46 1–2, UH-90 1–1.6 (`JetNozzle`, `TurbineEngine`). With several engines the missile picks one at random.

## ARH (`ARHSeeker`)

1. **Datalink:** it flies to the position its side knows, with a random error of up to 200 m. Its own radar is silent.
2. **Active:** within 12 km of that position its radar searches (range 15 km, less for a small radar signature, see [radar](radar-and-warnings.md)).
3. **Lock:** it follows your real position.

It loses you when:

- **terrain blocks the line of sight** after it has locked: it gives up at once and for good;
- **its signal is too weak** for 3 s (AAM-29), 4 s (AAM-36) or 2 s (NL-98): then it gives up. Within that time it can lock again, but not closer than 250 m (AAM-29) or 500 m (the others);
- you leave its cone: 60° (AAM-29), 45° (AAM-36), 50° (NL-98) from its nose;
- a **jamming pod** jams it. The AAM-36 instead homes on the jammer (`homeOnJam`), the other two do not.

**Notching alone does not break the lock.** Closing speed only multiplies a signal that is already above the minimum (`RadarParams.GetSignalStrength`). The jammer subtracts from that product (8 in most aircraft, see radar), so it wins only when the product is small, that is in the notch. Low flight adds ground clutter and weakens the signal on its own.

Calculated highest speed toward or away from an AAM-29, with a full jammer and no clutter, at which the signal is lost:

| Distance | KR-67 | A-19 |
|---|---|---|
| 1 km | 18 m/s | 14 m/s |
| 3 km | 30 m/s | 14 m/s |
| 5 km | 34 m/s | 20 m/s |

At 250 m/s, 18 m/s means flying within about 4° of a right angle, 30 m/s within about 7°.

## SARH (`SARHSeeker`)

The missile has no radar of its own. It uses the launcher's radar and its values, so everything counts from the **launcher**: line of sight, notch, clutter, range. It gives up after 3 s (R9) or 2 s (RAM-45) without a track. Shorter gaps do not save you, terrain included. Jamming or destroying the radar has the same effect on all its missiles.

## Optical

- `OpticalSeeker`: needs line of sight and the target within 90° of the nose, near the place where it expects it (30 to 100 m for most, 1 km for Tusko-B). Most get a new position from datalink when they do not see the target.
- It can lose and find the target again, so its warning can go off and come back.
- It lags behind a target that crosses faster than 30 to 45 m/s (`maxTargetSpeed`). It is meant for ground targets.
- Flares and jammers have no effect.
- While the seeker does not see the target, `Missile.targetID` is empty, although the weapon still flies to the last position. The same holds for bombs. With the other types an empty `targetID` means that the missile has lost its target (a laser missile can find it again).

## Others

- **ARAD** (`ARMSeeker`): follows a radar that is switched on and in sight. If the radar goes silent, it flies to the last place with a growing error and after a few seconds looks for another radar within 45°.
- **Cruise missiles** (`OpticalSeekerCruiseMissile`): fly low over terrain, look for the target in the last 2 to 8 km, and give up on a target crossing faster than 30 m/s. AGM-99 weaves and in a quarter of launches at large targets dives from above.
- **INS** (`BallisticMissileGuidance`, `InertialSeekerShell`): fly to a position. The MLRS rocket and the 155 mm shell improve with datalink and are most accurate on a lased target.
- **Laser** (`LaserSeeker`): follows a target lased by anyone on its side, within 10° of its nose.

## What you see and hear

A missile is shown only after `MissileWarning` moves it to `knownMissiles`. For that it must be locked on you and one of these must hold:

- it is **within 5 km and in line of sight**, any type;
- its seeker is active (`ARH` in its last phase, `SARH`) **and your side has already spotted the missile**.

So `IR` and `Optical` missiles are never announced beyond 5 km, and an `ARH` on datalink is not either. Bombs, the MLRS rocket and the 155 mm shell never warn (`triggerMissileWarning`).

Then you get:

- a line in the threat list, `MSL [ARH]` and the distance; the 2D HUD writes `Missile [ARH]`;
- a sound at the start and a repeating alarm by type (`ThreatList`). `ARH` has two alarms, before and after its lock. `ARAD` shares the alarm with `SARH`, `Laser` with `Optical`. **`INS / Opt.` and `INS` have no alarm**, no flashing icon and in the 2D HUD no line;
- blinking warning lights in the cockpit, and the missile on the map and on the cockpit display;
- colors: search is green to yellow, everything else yellow to red in the 3D HUD.

The warning ends when the missile loses you or explodes.

## Hit or explosion beside the target

The missiles `IR`, `ARH`, `SARH` and `ARAD` have a proximity fuse (`MissileSeeker.proximityFuse`, *asset*). It sets them off at the point of their way nearest to a random part of the target (`ProxyFuse.ConditionsMet`). `IR` missiles go off up to 0.03 to 0.1 s of the target's flight before or behind it, more at a higher closing speed (*asset*); the others have no such error. The fuse works up to a quarter of a second of the missile's flight from the target, so an explosion by the fuse can still be a wide miss.

What `Missile.RpcDetonate` tells:

- `hitArmor`: a direct collision with something other than terrain or water. It is false after the proximity fuse, a blast at a set height and self-destruction.
- `relativeUnit`: the missile's target, only within 200 m; `pos` is then the place of the explosion from it. A missile that has lost its target, for example to flares, has none.
- `normal`: of length 1 after touching something or a blast at a set height, otherwise the velocity of the missile.
- None of them says whether the target was damaged.

## Notch line and evasion point

For `ARH` and `SARH` the game draws a line on the map and a box on the HUD. They show the heading at a right angle to the **evasion point** (`GetEvasionPoint`): the missile itself for `ARH`, the launcher's radar for `SARH`. The box is one of the two possible directions, the one nearer to your nose. The line helps only together with the jammer or low flight, see above.

## Not verified

- How many flares or how exact a notch is needed in flight.
- The rear view of the engine heat for propeller aircraft and helicopters: the direction of their heat source was not read. For jets it was.
