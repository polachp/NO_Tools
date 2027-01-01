# Pilot and flight effects

Game build 0.35.4. Values are from the asset files unless marked otherwise.

## G and blackout

The pilot model uses G **without gravity** (`Pilot.gForce`), while the HUD adds it (`PhysicalGIndicator`). In level attitude the HUD shows about 1 more than the model gets.

- **Up to 7 G in the model (about 8 on the HUD) you never black out**, however long it lasts.
- Above that, blood pressure falls. Stamina slows the fall, but it drains above 4.5 G and recovers below. A second hard pull soon after the first is therefore shorter.
- Negative G counts the same as positive.
- Signs: colors fade first, then the picture darkens from the edges and the sound gets dull. Then you lose consciousness for 3 to 6 s with no control over the aircraft.

Calculated for a rested pilot and constant G (`GLOC.SimulateGLOC`; the constants are code defaults, no asset changes them):

| HUD in level attitude | Darkening starts | Unconscious |
|---|---|---|
| 8 | never | never |
| 8.5 | 20 s | 40 s |
| 9 | 10 s | 20 s |
| 10 | 5 s | 10 s |
| 11 | 3 s | 7 s |
| 12 | 2.5 s | 5 s |

Above 20 G in any direction the pilot takes damage in every physics step (`TakeGForceDamage`). The Q-4D has no living pilot and no blackout.

## G and angle of attack limits

The flight computer limits the G and, below the corner speed, the angle of attack (`ControlsFilter.FlyByWire`). It softens the input, it is not a hard stop.

| Aircraft | G | Angle of attack |
|---|---|---|
| Q-4D | 12 | 27° |
| FS-12, KR-67 | 9 | 27° |
| FS-20 | 9 | 25° |
| VT-7, AB-4 | 8 | 15° |
| T/A-30 | 8 | 10° |
| A-19 | 7.5 | 14° |
| EW-25, CI-22 | 6 | 10° |
| SFB-81 | 4 | 10° |
| C-75 | 2.5 | 10° |
| SAH-46, UH-90, VL-49 | off | off |

With Flight Assist off the limits fade out at lower speed. From about 10 % above the corner speed (at sea level, more at altitude) they work anyway.

## Angle of attack effects

- **Airflow noise and shake** in the cockpit from 5° and 108 km/h, full at 45° and 720 km/h (20° in the C-75). The angle includes the wind, and negative angles count too (`AoAFeedback`).
- **Stall horn, blinking text and voice** in the 3D HUD above 15°, 30° in FS-12 and Q-4D, when faster than 36 km/h. The voice comes again only after 5 s without a stall (`PhysicalAoADisplay`). SAH-46 and UH-90 have none.

The horn is a fixed angle, it does not know whether the wing really stalls.

## Gear

There is **no damage from flying too fast with the gear down**. The limit only drives the warning (`GearIndicator`, `PhysicalGearIndicator`):

| Aircraft | Warning above |
|---|---|
| most | 500 km/h |
| CI-22 | 400 km/h |
| VL-49 | 350 km/h |
| SAH-46, UH-90 | 240 km/h |
| Q-4D | 200 km/h in the 3D HUD, 500 in the 2D one |

Above it the icon changes color and a voice says to raise the gear once. The 3D HUD waits until you are more than 5 m above the ground. The gear breaks from a hard landing, too much load on soft ground, or when its part of the aircraft breaks off (`LandingGear.BreakWheel`).

The call to **lower** the gear comes when all of these hold: throttle under 50 %, below 30 m, descending, slower than 1.5 times the takeoff speed. At most once a minute, and never in SAH-46, UH-90 and VL-49, because their takeoff speed is 0 in the data. The brake icon also lights when you stand still with the throttle at idle: then the wheels brake by themselves.

## Afterburner

In every player aircraft with an afterburner it burns **above 90 % throttle** and grows up to 100 %; at exactly 90 % there is no flame yet. Two values say so, equal in the current assets:

- *Asset*: `JetNozzle.Afterburner`: `throttleStart` 0.9, `throttleEnd` 1.0. The engine also has to be above 85 % of its rpm (`JetNozzle.Thrust`), so after a quick push of the throttle the flame comes later.
- *Asset*: `ThrottleGauge.throttleRegions`: AIRBRAKE 0, DRY 0.01 to 0.88, MIL 0.88 to 0.9, AFTERBURNER 0.9 to 1.0. One gauge calls the last three DRY, RIDICULOUS and LUDICROUS, with the same limits. A gauge without regions writes `AFTERBURNER` only at 100 %.

## Flaps

There is no flap control and no flap speed limit. Flaps extend and retract **with the gear**, at any speed (`ControlSurface`, `ControlSurfaceJob_Math`).

## Overspeed

A blinking text at the speed gauge and a voice. The voice comes again only when you were below the limit for 20 s (`PhysicalSpeedGauge`). It is a warning only, no damage is tied to it:

| Aircraft | Above |
|---|---|
| KR-67, FS-12, FS-20, AB-4, Q-4D | 2088 km/h |
| T/A-30, A-19, VT-7, EW-25, C-75, SFB-81 | 1224 km/h |
| VL-49 | 612 km/h |
| CI-22 | 598 km/h |
| UH-90 | 482 km/h |
| SAH-46 | 396 km/h |

Parts can still break off under load, because they are held by joints with a strength (`PartJoint`). Just below the speed of sound the aircraft shakes.

## Fuel warning

The 3D HUD plays a voice once when the fuel falls through a limit set per aircraft (`PhysicalFuelGauge`, `AircraftParameters.lowFuelThreshold`):

| Limit | Aircraft |
|---|---|
| 20 % | FS-12, FS-20, KR-67, EW-25, AB-4, Q-4D |
| 15 % | T/A-30, VT-7, SFB-81 |
| 10 % | A-19, CI-22, SAH-46, UH-90, VL-49 |
| 2.5 % | C-75 |

The gauge is yellow below 34 % and red below 10 % in every aircraft. The 2D gauge has the colors but plays nothing.

## Terrain warning

A voice and a sign on the HUD when the flight path meets the ground within about 5 s: only with the gear up, faster than 72 km/h, between 1 and 1000 m above the ground. At most every 15 s; the cockpit light reacts sooner (`CockpitWarningLights`). It looks straight along the current path, so it does not see that you are turning away.

## Not verified

- The load at which parts break.
- What the speed gauge writes on the HUD, the text is in the prefab.
- The behavior of the limits in flight.
