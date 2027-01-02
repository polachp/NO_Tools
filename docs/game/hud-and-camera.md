# HUD and camera

Game build 0.35.4. Values are code defaults unless marked *asset*.

## Two HUDs

| | 3D HUD | 2D HUD (legacy) |
|---|---|---|
| Code | `NuclearOption.PhysicalHUD`, names start with `Physical` | `FlightHud`, `CombatHUD`, `HUDApp` and its descendants |
| Drawn | as objects far in front of the eye, by an own camera into a texture | on a flat canvas over the screen |
| Shown | only in the cockpit view, not under the full-screen map | in the cockpit view |

**The game uses the 3D HUD.** The code can switch (`HUDModeManager.ToggleMode`, a key field with F8), but nothing in this build calls it or reads the key, and there is no setting. Another mod can switch it, so a HUD feature should handle both and ask `HUDModeManager.IsPhysical3D`.

- A gauge without a 3D version falls back to its 2D one (`HUDAppManager.EvaluateGranularFallback`).
- `CombatHUD` keeps running in 3D mode: target list, jamming and selection live there.
- Each aircraft has its own set of gauges, `HUDExtras` and `physicalHUDExtras` in `AircraftParameters`. The A-19 shares the set of the T/A-30 (*asset*).
- Text and icon scaling in the 3D HUD is limited to 75–150 % (`PhysicalHUDScaling`). The HUD reads it again only on `PlayerSettings.OnApplyOptions`, which the settings menu sends when it closes.
- A change of any HUD setting saves all of them from the sliders of the menu (`HUDSettings.ApplySettings`).
- The weapon panel in the upper right (`CombatHUD.topRightPanel`) is shown or hidden by the setting for weapons again with every `CombatHUD.RefreshSettings`: when the settings, the pause menu or the full-screen map close and with the cockpit view, among others. Only the value 1 shows it.
- Text in the 3D HUD changes 20 times a second (*asset*).
- The cockpit display is refreshed 20 times a second (`TacScreen.Update`), the texts and boxes of the target camera 10 times (`TargetScreenUI.UpdateTargetInfo`). The target camera's screen is created with the first target of each aircraft (`TargetCam.SetTargetCam`).

**Zoom:** the 3D HUD keeps its size on the screen. Its distance grows with the zoom, relative to 50° (`PhysicalHUDRoot.CzmRatio`, 50 is also the *asset* value). So its size in degrees shrinks when you zoom in.

**Looking to the side:** when you look more than 12° from the nose, the gauges glide to the helmet and return below 8°. The first number is a setting of the player, the second is always 4 less. Both are divided by the zoom (`PhysicalHUDAppManager.UpdateVisorDocking`).

**Nose mark, flight path marker, gun cross:** `PhysicalHUDCenter` and the weapon states `PhysicalHUD...State`. The nose mark is hidden with a gun or laser rockets selected; with a gun it returns when the gear is down.

**Nozzle and wing angle gauge** (*asset*):

| Aircraft | On the HUD | On the cockpit display |
|---|---|---|
| VT-7 | nozzle | `MainRight/nozzleGauge`, above the engine panel |
| EW-25 | nozzle | `nozzleGauge`, beside the engine panels |
| FS-20 | nozzle (ducts) | no |
| VL-49 | wing angle | `wingAngleGauge`, in the lower right |
| AB-4 | wing angle (sweep) | no |

- The classes are `NozzleGauge` and `WingAngleGauge`, the cockpit displays use the same ones as the flat HUD; the 3D ones are `PhysicalNozzleGauge` and `PhysicalWingAngleGauge`. All are in the HUD set of the aircraft.
- On the HUD they fade out 5 s after the angle last changed, except in the FS-20.
- The game never sets their scale: gliding to the helmet moves and turns the whole 3D gauge, the text size setting changes the font size.
- The wing angle gauges turn around the hinge of the wing, which is not the middle of the drawing.

**Degree sign:** the `Brass Mono` fonts do not have it (*asset*), so TextMesh Pro takes it from its default font and draws it with an additional child object of the text, created when the sign first appears.

**Size of the flat canvas:** `HUDCanvas` is always 1080 units high and as wide as the aspect ratio makes it (1920 at 16:9, 2580 at 3440x1440), its middle is 0,0 (*asset*: `CanvasScaler` 1920x1080, match height). `HMDCenter` in it, the parent of the weapon panel, has the size set by the player's HMD width and height (`HeadMountedDisplay.RefreshSettings`), by default the whole canvas.

**Small map and threat list:** the map in the lower left is a square of 300 pixels at 1080p, its corner 10 pixels from the left and the bottom edge of the screen (*asset*). It stays on the flat canvas in the 3D HUD too.

- 3D HUD: the threat list (`MSL [ARH] 3.2km`, `PhysicalThreatDisplayOverlay`) starts 15 % of the map's width from its left edge, 2 HUD units above it, and grows up by 2.2 units a line, the locked and nearest missile at the bottom. The font size 18 is 1.8 units, one unit about 11.6 pixels at 1080p (*asset*, *calculated*). It is placed again only when the settings are applied.
- 2D HUD: `ThreatList` with a `ThreatItem` per missile. Both also run in 3D mode: they play the alarms and draw the lines on the map, only their text is hidden.

**Font of the HUD:** `Brass Mono Glow HUD` has a distance field 36 pixels wide at a font size of 48, the font of the cockpit displays 10 at 63, and both have the same `_WeightBold` of 0.75 (*asset*). Bold text of the HUD font therefore swells into blobs; the game's own threat list uses normal weight. A copy of the material with about 0.2 looks as bold as in the cockpit (*calculated*). Black is not drawn as black in the 3D HUD: the outside shows through it, with the glow added.

**Glow of the 3D HUD:** the game blurs the whole picture of the HUD camera and adds it to the screen (`HUDUnifiedGlowFeature`). It does not depend on the material or the color, so nothing drawn by that camera can be without it. The flat canvas with the small map (`HUDCanvas`) is drawn over the screen later and has no glow. It is on only in the cockpit view of your own aircraft, not in a pause or under the full-screen map.

**Text materials:** most texts of the 2D HUD use an additive shader, so black text is invisible in them. The own material of a font (`TMP_FontAsset.material`) blends normally, but the one of `Brass Mono Glow HUD` has the keyword `GLOW_ON`, and both `Brass Mono` HUD fonts have thinned, softened letters (*asset*). The `_FaceColor` of `Brass Mono Glow HUD`, 0.564, also darkens every text to 56 % of its color. The font of the cockpit displays, `Brass Mono Comfortable`, has a white `_FaceColor`, no glow and full letters, in every aircraft with a display (*asset*).

**Transparency:** the game renders in linear color space (*asset*), so a black area with an alpha of 0.75 leaves about half of the brightness on the screen. To look 75 % black it needs about 0.95 (*calculated*).

**Jamming** distorts the icons in both HUDs (`CombatHUD.jamAccumulation`).

## Camera modes

`CameraStateManager.currentState`. The static `cameraMode` tells the cockpit view apart, but three states report `free`: free, relative and controlled.

| View | Class | FOV | How to get there |
|---|---|---|---|
| cockpit | `CameraCockpitState` | 20–120° | |
| orbit | `CameraOrbitState` | 20–120° | Switch View from the cockpit |
| TV (fly-by) | `CameraTVState` | 5–80°, by distance | Switch View from orbit or chase |
| chase | `CameraChaseState` | 20–120° | Center in orbit, and back |
| free | `CameraFreeState` | 1–120° | moving the camera while watching another unit |
| controlled | `CameraControlledState` | 1–120° | Switch View from free, or the camera panel |

Switch View from TV returns to the cockpit. Holding Switch View for 1 s opens the camera panel.

## Zoom and FOV in the cockpit

- The view opens at the player's default FOV (50, a setting). The external views have their own default.
- `Zoom View` adds to it, between 20 and 120. The view slides to the new value a fifth of the way each frame, so the speed depends on the frame rate (`CameraCockpitState.UpdateState`).
- The zoom is forgotten when you leave the cockpit view. It does not work while the full-screen map is open or the flight controls are blocked (`GameManager.flightControlsEnabled`), for example by a dialog. The pause does not block them, so the wheel zooms there too (see [input](input.md#the-mouse-wheel)).
- With the setting `zoomOnBoresight` (off by default) the game narrows the view to 70 % when you look at the lead mark of a gun.

## Target camera on the cockpit display

- Its picture and texts are drawn into one texture of 360x240 (`TargetWindowRender`, canvas `TargetScreenCanvas`, *asset*). All aircraft use the same canvas, and every display shows the whole picture, only its size differs. So a place that is free in one aircraft is free in all.
- Places of the texts in canvas units from the middle, y up (*asset*): name, range, altitude and speed at the left edge and pilot, heading and relative values at the right edge, all above 35; bearing at the left edge below -55.5; grid, mode and magnification at the right edge below -56; the turret box in the middle below -60. The edges between -55.5 and 35 are free. The boxes of the targets can be anywhere.
- The canvas is created when you select a target for the first time and is destroyed with the aircraft (`TargetCam.SetTargetCam`). It is switched off under the landing camera.
- About 3 s after the last target is gone the camera turns off (`TargetCam.camTimeout`).

## Movement of the view

- **Inertia:** the head moves against the acceleration, like on a spring, up to 15 cm. The setting `cockpitCamInertia` (0.5) scales it; 0 turns it off.
- **Shake** (`CameraShake`): the slow one comes from sudden changes of G, hits by blast and explosions near you; the fast one from bullets, high angle of attack and flying just below the speed of sound. It moves the camera by at most a few centimeters and never turns it. There is no setting for it. The slow one also drives the rattle of the cockpit.
- **Limits of the look:** 165° to the sides, 65° up and down. Looking back moves the head sideways up to 20 cm.
- **Padlock** (Center with a target, setting `padLockTarget`, on by default) keeps the view on the position of the current target that your side knows.

## Head tracking

- `HeadTrackerManager` returns TrackIR (also opentrack and others with its interface) or Tobii, by the setting. It works only in the cockpit view.
- The tracker's rotation is added to the look by mouse or stick. The position is limited to 25 cm to the sides, 15 cm up and down, 10 cm back and 45 cm forward.
- When data stop for 1 s, the head returns to the middle within half a second. `Center` makes the present position the new middle (`TrackIRComponent`).

## Not verified

- Nothing on this page was measured in the running game.
