# Mission selection

Game build 0.35.4.

- The same screen (`MissionPicker`) is in two scenes: single player, and multiplayer for a new lobby (*asset*). Single player shows only missions with the tag *Single Player*. A new lobby shows only those with *Multiplayer* and has no tutorial tab (`SinglePlayerMenu`, `CreateLobbyModal`). The mission editor opens missions in another menu.
- It opens on the tab *Recent*, or on *All* when nothing has been played yet (`MissionSelectGroupButtons`).
- A mission is shown only if it has all selected tags. The number at a tag counts the missions in the shortened list (`MissionSelectPanel.RefreshLists`, `FilterByTags`, `CountMissions`).
- A change of the tab reads all its missions from the disk again. A change of the tags only filters what is already read.
- The scenes with this screen contain no component that reads keys itself (*asset*), so typing in a text field there triggers nothing.
- Layout (*asset*): `MissionSelectPanel` is 830 x 780 and has no layout group. `Filter Tags` is a bar 36 high at its top, `Background` with the tabs and the list fills the rest and follows its size.

## Not verified

- Nothing was measured in the running game.
