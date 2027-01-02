# Aircraft selection

From the decompiled code of the installed game; *asset* = read from the asset files.

`GameplayUI.SelectAircraft` (the button under the chosen airbase on the full-screen map) creates `AircraftSelectionMenu` as `SelectionMenu(Clone)` under `GameplayUICanvas`. The prefab has no `Canvas` and no `CanvasGroup` of its own (*asset*).

## Start

- `OnEnable` deselects everything on the map, sets `DynamicMap.AllowedToOpen` and `GameplayUI.AllowPauseKeybind` to `false` and switches the camera to the free view. Enabling the script again therefore takes the camera away from the aircraft.
- `Initialize` and `Refresh` (also the arrows for the next airbase) switch the camera to `selectionState`, which closes the map, and create the preview aircraft.

## End

All ways go through `HideSelection`, which destroys the preview aircraft and the menu and sets `AllowedToOpen` to `true`:

| Way | What follows |
|---|---|
| FLY, after the server has confirmed it | the aircraft |
| BACK, Esc, `Pause` (also held, not only pressed) | `ReturnToMap`: free camera and the full-screen map |
| the airbase is captured (`onLostControl`), its ship is destroyed, or you change sides | the same |

Losing the ship and changing sides are checked in `Update`, so only while the script is enabled.

## Map

- `DynamicMap.Maximize` does nothing while `AllowedToOpen` is `false`. Closing the pause menu sets it to `true` and opens the map when you have no aircraft, also over the aircraft selection.
- Without an aircraft, a click on a unit on the map (`UnitMapIcon.ClickIcon`), on a player in the faction panel (`InfoPanel_PlayerEntry`) and `Jump Map` move the camera there. Leaving `selectionState` loses its pivot and the view of an open cargo bay.
- A click on an airbase (`AirbaseMapIcon.ClickIcon`) and every opening of the map (`ShowSelectAirbase`) show the panel with the button that creates another aircraft selection.
- The chat sets `AllowPauseKeybind` to `true` 0.1 s after it closes, also in the aircraft selection. Esc then opens the pause menu too.
