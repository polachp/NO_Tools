# Weapons delivery

Game build 0.35.4. Values are from the asset files unless marked otherwise.

## `REL` and `ToF`

Shown for bombs (not glide bombs) with a target selected (`PhysicalHUDBombingState`, `HUDBombingState`).

- **`ToF`** (time of fall): how many seconds the bomb would fall from your height to the height of the target.
- **`REL`** (release): seconds until you should drop. It is the time you need to fly over the target minus `ToF`. **Drop at zero.**

| Color | `REL` |
|---|---|
| yellow | more than 2 s left |
| green | from +2 to −2 s: drop |
| red | more than 2 s too late |

The number is shown from 100 to −10 s. The two markers on the line meet at zero. The line shows the direction: fly so that it is in front of you. The game does not drop the bomb for you.

What it leaves out: air drag, wind and the speed of the target. A real bomb falls a little shorter. Every bomb steers itself to the target, which corrects small errors.

With **more targets** it aims at the point between all of them. One press then drops one bomb at each target, see salvo.

It is shown only when your nose is level or up (at most about 0.6° down), the target is below and ahead, and you look forward. In a dive or without a target you get CCIP instead.

## CCIP

The mark shows where the bomb would hit now, with drag and terrain, about 10 times a second (`CcipTrajectory`). It needs the gear up. Its `ToF` is the fall from your height above the ground **below you**, not above the hit point, so in mountains it differs. It is calculated for at most about 37 s of fall; from higher there is no mark.

## Bombs

All free-fall bombs guide themselves (`OpticalSeekerBomb`). They fly to the position known at release and need to see the target within 30 m of it (plus its size) to follow it. A target that has moved away is missed. They do not get updates by datalink.

**Drop too low and the bomb does not explode:** it arms only after a delay (`OpticalSeekerBomb.armDelay`, asset). The bombs with a fuse height arm only below that height above the ground, and explode at once when they arm there (`altitudeFuseHeight`, asset). With a target, `ToF` and `REL` count to the burst height above it (`WeaponInfo.airburstHeight`, asset). Minimum height calculated from level flight, with the slowest release of that bomb and a reserve of 0.1 s:

| Bomb | Arms after | Fuse height | Burst height for `ToF` | Minimum height |
|---|---|---|---|---|
| PAB-125HD | 1 s | none | 0 | 10 m |
| PAB-125 | 3 s | none | 0 | 55 m |
| PAB-250 | 3.5 s | none | 0 | 75 m |
| CBO-400 | 4 s | none | 0 | 90 m |
| GPO-500, GPO-2P Auger | 4 s | none | 0 | 105 m |
| Demolition Bomb | 4 s | 10 m | 20 m | 105 m |
| GPO-N (1.5kt) | 8 s | 150 m | 150 m | 340 m |
| GPO-N (250kt) | 16 s | 500 m | 150 m | 1310 m |

**The delay starts when the bomb leaves its rack,** not when you press the button. The rack first moves it 0.1 to 3 m down at 1 to 5 m/s, which takes 0.06 to 1 s depending on the mount, or 10 m backward in 1.7 s (Demolition Bomb) (`MountedMissile.RailLaunch`, asset). The bomb keeps the speed of the rack. That makes the fall up to about 0.6 s shorter than `ToF`.

**Drag** makes a fall from level flight or a dive slightly longer than `ToF`, but shortens one that starts with a climb: by at most 0.66 s for the GPO-N (250kt) and 0.2 s for the others when they would hit right at the arming time (calculated, up to 450 m/s).

**Glide bombs** (PAB-80LR, PAB-250LR, GBM-500LR) are guided like optical missiles and shown on the HUD like missiles. They arm after 4 s, start to steer after 2 s, and get updates by datalink. The HUD says `TOO SLOW` below 720 km/h and `TOO CLOSE` under 1 km.

## Missile cues

The ladder (`PhysicalHUDMissileState`) shows `MAX`, `MIN` and `NEZ`. `MAX` is calculated every second from your speed, your height and the height of the target. `NEZ` is the distance from which a target flying straight away at its present speed cannot outrun the missile. It ignores turns and countermeasures.

The hint shows the first problem in this order: `OUT OF RANGE`, `TOO CLOSE`, `OUT OF ARC`, `TOO SLOW`, else `SHOOT`, which appears only inside `NEZ`. With more targets the farthest one decides about range and the worst one about the arc. The arc is 30° for most weapons.

## Laser

- `NOT LASED` means that nobody on your side lights the target. Your own laser reaches 15 km, needs line of sight, and lights the first targets in your list (`LaserDesignator`):

| Targets at once | Aircraft |
|---|---|
| 4 | SAH-46 |
| 3 | A-19 |
| 2 | UH-90, CI-22 |
| 1 | FS-12, FS-20, KR-67, T/A-30, VT-7 |

- The rockets AGR-18 and AGR-24 need the target within 10° of their nose and in sight all the way. The arc for firing is up to 8°, smaller at short distance.

## Order of targets and salvo

- The first target in the list is the current one. Guns, CCIP lead and the sling hook use only that one.
- One press with missiles or bombs fires one weapon at each selected target in list order (`WeaponManager.SalvoFire`). When there are fewer weapons, the last targets get none.
- The game does the same with laser rockets, also at targets nobody lases (`FactionHQ.IsTargetLased`). The NO_TOOLS option *Fire only at lased targets* (`LaserSalvo.cs`) leaves those out when the salvo starts; an empty list ends the salvo at once.
- Turrets, jamming pods and lasers take target 1, 2, 3 in turn.

## Safety

Missiles, rockets, bombs and fixed guns do not fire until the gear is fully up (`GearSafety`), nor on the ground (`GroundSafety`). Turret guns and the jamming pod have neither. Both are set per mount and tested in `WeaponStation.SafetyIsOn`.

## Rearming and changing weapons

**The same weapons again:** stand still near a friendly rearmer and wait. Nothing has to be pressed. Range and capacity of each are in [airbases-and-logistics.md](airbases-and-logistics.md#rearming-and-refueling).

- You must be at 1 m/s or slower and at most 1 m above the ground, inside the range of the rearmer. `Unit.SearchForRearm` lets you pass up to 25 m/s, but `RearmMissionController.TryGetRearmer` then refuses anything except a ship above 1 m/s. With more rearmers in range, the one with the most capacity left is used.
- The game starts looking after you launch a missile or bomb, use a flare or chaff, or when a gun falls below its rearm level (`Unit.RequestRearm`). It tries every 5 s until all weapons are full, so a partial refill continues by itself.
- Each round is paid from your allocation. The refill is limited by the rearmer's capacity (counted in mass), by your funds and, for nuclear weapons, by the warheads of the airbase the rearmer stands in; outside an airbase there are none (`Rearmer.ProcessRearmRequest`). The message says `insufficient ammo` (capacity), `insufficient funds` or `insufficient warheads`.
- Flares and chaff are filled up at the same time, free and without using capacity (`CountermeasureManager.Rearm`). Cargo is not refilled.
- The sortie bonus is paid out here too, see below.

**Different weapons:** there is no way to change them in the aircraft. Return it and take it again.

1. Stop within the radius of a friendly airbase, slower than 2 m/s and not under water, and eject (`Aircraft.EjectionSequence`).
2. The aircraft goes back to your inventory. The weapons left on it are paid back to your allocation, warheads go back to the nearest friendly airbase (`Aircraft.ReturnToInventory`, `WeaponManager.ReturnWeapons`).
3. You get the sortie bonus: the score of the sortie times the mission's setting, 25 % by default in the code. It is score, not allocation (`Aircraft.SuccessfulSortie`).
4. Choose the aircraft and weapons again. You pay for the new weapons (`WeaponManager.SpawnWeapons`).

**Ejecting anywhere else loses the aircraft** and the weapons on it, without payment or bonus. That includes ejecting at the airbase while still rolling at 2 m/s or more.

## Not verified

- How far a bomb dropped at `REL` 0 lands from the target.
- The minimum heights in flight, and how much the steering of the bomb changes the time of its fall.
- The rearm level of each gun (asset value).
- Rearming and returning the aircraft were read in the code, not tried in the game.
