# Input

Game build 0.35.4.

## Three ways in

The game reads input in three independent ways. Blocking one does not block the others.

| Way | Used for |
|---|---|
| **Rewired** | everything the player can bind: flying, weapons, views, map, menus of the cockpit |
| **`UnityEngine.Input`** | fixed keys and the mouse position |
| **Input System** | clicks and scrolling in menus (UI), dragging the map |

The player is always `ReInput.players.GetPlayer(0)`, also in `GameManager.playerInput`. Rewired is not ready at the very start, check `ReInput.isReady`.

## Rewired: who reads what

| Class | Actions |
|---|---|
| `PilotPlayerState` | `Pitch`, `Roll`, `Yaw`, `Throttle`, `Custom Axis 1`, `Axis Modifier`, `Brake`, `Gear`, `Fire`, `Next Weapon`, `Previous Weapon`, `Link Guns`, `Turret Control`, `Countermeasures`, `Next Countermeasure`, `Radar`, `Flight Assist`, `Nav Lights`, `Toggle Engine`, `Eject`, `Free Look`, `Pan View`, `Tilt View` |
| `CameraStateManager` | `Switch View` |
| camera states | `Pan View`, `Tilt View`, `Zoom View`, `FOV`, `Center`, `Free Look`, `Move Lateral`, `Move Longitudinal`, `Move Vertical`, `Cycle Look At`, `Spectate Next Aircraft`, `Change Spectate Faction` |
| `CombatHUD` | `Select` |
| `ExtraUiInput` | `Cancel`, `Map`, `ToggleHoldSelectedUnits` |
| `DynamicMap` | `Select`, `Zoom View`, `Jump Map`, `Move Map Horizontal`, `Move Map Vertical` |
| `RadialMenuMain` | `Radial Menu`, `Weapon Wheel`, `Radial Menu Horizontal`, `Radial Menu Vertical`, `Pan View`, `Tilt View` |
| `NightVision` | `Night Vis` |
| `GameplayUI` | `Pause`, `Slow Motion`, `TacviewToggleRecording` |
| `AircraftSelectionMenu` | `Pause` |
| `ChatBox`, `MessageUI` | `Submit Chat`, `Cancel Chat`, `Open Chat` |
| `VoteKickUI` | `VoteKickYes`, `VoteKickNo` |
| `MissionEditorInput` | the editor's own actions |

- `Zoom View` zooms both the cockpit view and the map; with the full-screen map open only the map.
- `Select` and `Cancel` do different things on a short and a long press. The limit is the player's setting *Button Hold Delay* (`PlayerSettings.pressDelay`), default 0.15 s. At the first start of 0.35 the game raises it once to 0.25 s if it is lower (`FirstStartup0.35`); the reset in the control settings sets 0.2 s. NO_TOOLS uses the same limit for its buttons with a long press (`InputCatcher.cs`).
- `InputFieldChecker.InsideInputField`, by which `ExtraUiInput` ignores `Map` while you type, is updated only by the component on the text fields of the camera panel and in the mission editor (*asset*). With the camera panel closed it does not see other text fields. The chat switches the Rewired keyboard and mouse maps off itself.
- While you are unconscious, or the flight controls are blocked (`GameManager.flightControlsEnabled`), flight actions are ignored.

## `UnityEngine.Input`: fixed keys

| Class | Reads |
|---|---|
| `GameplayUI`, `AircraftSelectionMenu`, `CameraControlUI` | Esc |
| `ChatBox` | Esc, Enter, Tab, up and down arrows |
| `CameraControlUI` | Space |
| `CameraChaseState` | numeric keypad 0–9 for fixed views |
| `CameraFreeState`, `CameraOrbitState`, `CameraRelativeState`, `CameraControlledState` | right mouse button, left Shift, Page Up and Page Down, by view |
| `DynamicMap`, `UnitMapIcon` | mouse position, right button, Shift and Ctrl |
| `CursorManager`, `RadialMenuMain`, `RadialSlider`, `AccessibilityMenu` | only the mouse position |
| mission editor (`MissionEditorInput`, `EditorCameraNavigator`, `RoadEditor`, `GraphEditor`, `GraphBackground`, `RightClickDropdownMenuBase`) | mouse, wheel, Delete, Space, Enter, letters |

The rest are developer tools and code that runs only in the Unity editor. `F1Input.cs` of NO_TOOLS holds the list of classes it redirects.

## Input System

Menus get their clicks through `InputSystemUIInputModule`, the only input module in the scene files. `DynamicMap` drags the map with `Pointer.current`. `CursorManager` writes the mouse position there when the cursor is released.

## The mouse

- Without focus the game switches the Rewired mouse off and switches it on again when it gets focus (`CursorManager`). A mod that blocks the mouse has to do it again after that.
- The virtual joystick (on by default) steers the aircraft with the same `Pan View` and `Tilt View` that move the view. `Free Look` held moves the view instead.

## The mouse wheel

Menus scroll through the Input System. The cameras and the map read the wheel through Rewired, as one of the inputs bound to `Zoom View` and `FOV`, so one turn of the wheel does both:

| Class | Action | Condition in the game |
|---|---|---|
| `CameraCockpitState` | `Zoom View` (field of view) | flight controls not blocked, full-screen map closed |
| `CameraChaseState` | `Zoom View` (distance), `FOV` | `Zoom View` only without the cursor and with flight controls, `FOV` always |
| `CameraOrbitState` | `Zoom View` (distance), `FOV` | `Zoom View` only without the cursor, `FOV` always |
| `CameraFreeState`, `CameraControlledState` | `FOV` | always |
| `CameraTVState` | `Zoom View` (field of view) | always |
| `DynamicMap` | `Zoom View` | full-screen map open |

- The cameras of the aircraft selection and the encyclopedia and `CameraRelativeState` do not read it. `UnityEngine.Input` gives the wheel only to the mission editor.
- While the wheel turns, `Player.GetAxis` returns its value in place of the other inputs of the action, it does not add them. `Player.GetCurrentInputSources` says where the value comes from; the wheel of the Rewired mouse has the element id 2, the horizontal one 10.
- The key binding window asks the controllers directly, not the actions.

**Is a menu open:** `CursorManager.GetFlags()`. Any flag shows the cursor, unless `ForceHidden` hides it (the pause with its menu hidden); `CursorManager.Visible` is the result of both.

| Flag | Set by |
|---|---|
| `GameMenu` | pause with everything opened from it, leaderboard, choice of the side |
| `Map` | full-screen map |
| `SelectionMenu` | aircraft selection |
| `Dialogue` | dialog of a mission (`flightControlsEnabled` is off too) |
| `Chat` | chat input; it also switches off the Rewired keyboard and mouse maps |
| `CameraControlUI` | camera panel |
| `NotInGame` | always outside a mission: main menu, encyclopedia, mission editor |
| `Loading`, `EmptyScene` | loading and the empty scene between |

## Not verified

- Which keys and buttons are bound by default was not read.
