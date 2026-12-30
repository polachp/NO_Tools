# Airbases and logistics

Game build 0.35.4. Unit names, limits, ranges and rates are from the asset files (*asset*), the rules from the code.

## Capturing an airbase

Bring units with **capture strength** into the radius of the airbase and keep more of it there than the enemy has. A plain aircraft has none (`Capture`, `Airbase.CaptureFaction`).

1. **Enemy airbase:** control falls from 100 % to 0. At 0 the airbase is neutral.
2. **Neutral airbase:** your control starts at 10 % and rises to 100 %. Then the airbase is yours.

Change per second (`Capture.GetChange`, checked once a second):

`(your strength − strength of the others) / (CaptureDefense of the airbase + defense of buildings)`

- `CaptureDefense` is 10 by default and on all built-in airbases except Feldspar International Airport, which has 100 (*asset*). The mission can change it.
- The radius is 1000 m by default. On the built-in airbases it is 713 to 2600 m (*asset*).
- Destroyed buildings do not count, so bombing first makes the capture faster. While the airbase has an owner, the defense of the owner's units and buildings inside the radius counts. While it is neutral, all standing buildings that belong to the airbase count.
- **Pillboxes, infantry bunkers and emplacements also have strength 2 each.** They keep their old faction while the airbase is neutral, so they work against you in both phases.
- When nobody with strength is in the radius, control of an owned airbase stays where it is; it does not recover by itself. The owner needs units with strength there to raise it.
- A neutral airbase that somebody has started to capture **goes on by itself** when no unit with strength is left in the radius, by 1 / `CaptureDefense` per second: 10 % per second by default. The tooltip of the field `passiveDrop` says control should drop, but the code adds it.
- Airbases on ships cannot be captured (*asset*).

### Strength

| Strength (*asset*) | Unit |
|---|---|
| 12 | AFV6 APC, AFV8 APC, Linebreaker APC |
| 9 | AFV6 IFV, AFV8 IFV, Linebreaker IFV |
| 8 | Infantry Squad in the UH-90 |
| 6 | MSV MRAP |
| 4 | LCV45 Recon Truck |
| 3 | tanks, AFV6 AA and AT, LCV25 AA and AT, AFV8 Mobile Air Defense, Linebreaker SAM, FGA-57 Anvil |
| 2 | MSV vehicles except the MRAP, HLT trucks, T9K41 Boltstrike, AeroSentry SPAAG, Pillbox, Infantry Bunker, emplacements |
| 0 | M12 Jackknife, Hexhound, HLT-CRAM, HLT-HEL, StratoLance R9 Launcher, containers |
| 5 to 100 | ships: landing craft 5, most 25, Annex carrier 50, destroyer and Hyperion carrier 100 |

**Infantry** stays on board. It counts only while the aircraft is slower than 2 m/s and less than 1 m above the ground, checked every 2 s (`MountedTroops.CheckCaptureConditions`). The UH-90 carries up to two squads, 16 together.

### Defense

| Defense (*asset*) | Building |
|---|---|
| 200 | Pillbox, Infantry Bunker |
| 100 | Vehicle Depot, emplacements |
| 50 | Hardened Aircraft Shelter, underground hangars, Radar Station, Guard Tower, Large Factory |
| 30 | Control Tower, Fuel Depot |
| 25 | Large and Medium Aircraft Hangar, Munitions Bunker, Helipad, Aircraft Revetment, Vertical Factory |
| 10 | Storage Tank |
| 2 | Ammo Dump |

*Calculated* example: a tower, a depot, a munitions bunker and two hangars stand, no enemy with strength. That is 215 with the default 10. One squad (8) needs about 51 s for both phases, two squads (16) about 26 s, one AFV6 APC (12) about 34 s.

### After the capture

- The buildings and vehicle depots of the airbase change to your faction. After 5 s its destroyed buildings stand again if they can be repaired (table below) and more than 30 s have passed since the damage was recorded (`Airbase.WaitRepair`). Damaged ones are not healed by this.
- **Reward:** 25 + 2 × √(value of the standing buildings + 28 for each warhead stored there), counted before the 5 s. It is split by strength × time in the radius among all units of the new owner (`Capture.ReportTakingControl`). You get the shares of your aircraft and of the vehicles you delivered. The share of AI units goes to no player.

A single building can also change sides without its airbase: hangars (not shelters or underground), control towers, munitions bunkers, ammo dumps and fuel depots (`Building.CheckForCapture`). Only ground vehicles near the building count, each as one, whatever their strength. One enemy vehicle alone needs at least 50 s.

## Repair

Only two vehicles repair, and only buildings of their own faction (`Repairer`, `Building.Repair`). *Calculated* time from complete destruction, one vehicle in place:

| Building | `repairTime` (*asset*) | M12 Jackknife, rate 5 | HLT CEV, rate 12 |
|---|---|---|---|
| Large and Medium Aircraft Hangar, Vehicle Depot | 5 | 500 s | 210 s |
| Control Tower, Munitions Bunker, Ammo Dump, Hardened Aircraft Shelter, underground hangars | 4 | 400 s | 170 s |
| Fuel Depot, Helipad, Aircraft Revetment | 2 | 200 s | 85 s |

- One step every 5 s adds rate / `repairTime` to the 100 points of every part of the building. More vehicles add up.
- **Cannot be repaired:** factories, Enrichment Plant, Radar Station, Refinery Structure, Storage Tank, Guard Tower, Pillbox, Infantry Bunker, emplacements, Orbital Rocket, Palace, habitat.
- They repair within 300 m of the building. They look for work by themselves, at most every 30 s, and drive to it from any distance; buildings within 300 m, near, valuable and destroyed ones come first (`Building.GetRepairPriority`).
- **Reward** for the player who delivered the vehicle, when the building is finished: the root of the work done. For one vehicle and a building repaired from zero that is √(`repairTime` × √value), *calculated* 4.0 for a Large Aircraft Hangar, 4.2 for a depot and 5.6 for a tower. The vehicle that does the last step is paid; others keep their work for their next finished building.

## Cargo

Choose `Custom Cargo` for the cargo bay when you select the aircraft (`CargoManagerUI`, `UnitCargo`, limits in `HardpointSet`).

| Aircraft | Bay | Mass | Width × height × length |
|---|---|---|---|
| UH-90 Ibis | whole | 6.5 t | 1.9 × 1.8 × 5.5 m |
| | front, rear | 3.5 t each | 1.9 × 1.8 × 2.75 m |
| VL-49 Tarantula | whole | 20 t | 3.5 × 4.0 × 12 m |
| | front, rear | 10 t each | 3.5 × 4.0 × 6 m |
| C-75 Mercator | whole | 130 t | 7.0 × 4.5 × 20.5 m |

Use either the whole bay or the halves. Pieces stand in one layer and are not turned.

What fits alone (*calculated* from sizes and masses; at start the game replaces the mass in the definition with the sum of the parts, `UnitDefinition.CacheMass`):

- **UH-90:** M12 Jackknife, Hexhound, pallets, fuel containers of 1500 and 6000 L. In half a bay only Hexhound, Small Munitions Pallet and the 1500 L container.
- **VL-49:** also large containers, AFV6, MSV MRAP, LCV25, LCV45, MSV Munitions and fuel tankers. In half a bay containers, pallets, LCV25, Jackknife and Hexhound.
- **C-75:** everything up to 4.5 m high, including HLT CEV (24 t), HLT Munitions Truck and the tanks Type-12 (59 t) and Spearhead (71 t). Too high are HLT-CRAM, HLT-HEL, StratoLance R9 Launcher and MSV CRAM.

**Vehicles** are offered only at an airbase with a Vehicle Depot and are taken from the supply of your faction. The number on the `Add` button is what is left. The mission can turn the supply off (`ignoreCargoSupply`), the depot is needed anyway. Containers and pallets need neither. Every piece costs 2 from your allocation, whatever it is (*asset*).

**Unloading:** cargo is a weapon. Each press unloads one piece, the rearmost first, once the doors are open (`UnitCargo.Fire`, `CarriedUnit.Deploy`).

- **Up to 5 m above the ground** it rolls down the ramp. A vehicle delivered by a player then holds its position until it gets an order.
- **Above 5 m** it is dropped. Only cargo marked `^` in the list has a parachute; the rest falls without one. All containers and pallets have it, and of the vehicles AFV6, LCV25, LCV45, MSV MRAP, Hexhound and M12 Jackknife. **The others have none**, for example HLT CEV, both munitions trucks and tanks. About 5 s after landing the vehicle stops holding its position and may drive off by itself. Under water it is destroyed.

**Sling hook** (`SlingloadHook`): `Cargo Hook` on the UH-90 and VL-49.

1. Fire lowers the rope, 20 m at 3 m/s.
2. Make the cargo the first target in your list and bring the hook to its top. The difference of speeds must be under 8 m/s. It connects by itself.
3. Fire again releases it.

It takes containers, pallets, pilots and the vehicles AFV6, LCV, HLT, MSV, StratoLance R9 Launcher, Hexhound and M12 Jackknife (`CanSlingLoad`, *asset*). It does not take AFV8, Linebreaker, tanks, T9K41 Boltstrike, AeroSentry SPAAG and FGA-57 Anvil. There is no mass limit in the code, but the rope breaks above 2000 kN, more than 120° from the belly, or when something gets in its way.

## Rearming and refueling

How to rearm is in [weapons-delivery.md](weapons-delivery.md#rearming-and-changing-weapons). Capacity is the mass of ammunition (`Rearmer`, *asset*).

| Rearmer | Capacity | Range | Single use |
|---|---|---|---|
| Munitions Bunker | 100 t | 300 m | no |
| Ammo Dump | 50 t | 300 m | yes |
| HLT Munitions Truck, MSV Munitions | 10 t | 300 m | no |
| Munitions Container | 10 t | 100 m | yes |
| Munitions Pallet | 6 t | 100 m | yes |
| Small Munitions Pallet | 1.5 t | 100 m | yes |
| Naval Container | 10 t | 200 m | yes |
| Naval Supply Pallet | 6 t | 100 m | yes |
| both carriers | 50 t | 120 m | no |
| destroyer | 20 t | 20 m | no |
| frigate, Cursor Class LFD | 15 t | 20 m, 40 m | no |
| corvette | 10 t | 15 m | no |

- **Single use** means that it disappears when under 1 % is left, or under half and it could not fill the last unit. Until then it serves more units.
- **Naval** is only a hint for the AI, which takes such cargo to ships. The code for rearming does not test it: a naval container also rearms aircraft and vehicles, and an ordinary one ships.
- The trucks drive to units that need ammunition by themselves and go to refill at a bunker or container.

**Fuel** has no capacity (`Refueler`). Every 5 s it fills friendly aircraft in range that need fuel, at most 5 m above the ground and at 1 m/s or slower (`Aircraft.CanRefuel`).

| Refueler (*asset*) | Range |
|---|---|
| Fuel Depot, HLT Fuel Tanker, MSV Fuel Tanker | 300 m |
| Fuel Container 10000L | 200 m |
| Fuel Container 6000L, both carriers | 100 m |
| Fuel Container 1500L, single use | 50 m |
| Cursor Class LFD | 40 m |
| destroyer, frigate, corvette | 15 m |

**Reward** for a container you delivered, when it serves somebody else:

- Fuel: √(sum of 0.15 × √value of the aircraft refueled at once), *calculated* 0.9 for a UH-90 and 1.1 for an FS-12.
- Ammunition: √(cost of the ammunition) (`FactionHQ.ReportSupplyAction`). **It is probably never paid:** `Rearmer` looks for the owner in `Awake`, but `Spawner.SpawnUnit` sets the owner only after creating the container. `Refueler` looks in `Start`, when the owner is known.
- Trucks bring neither.

## Pilots on the ground

Land near an ejected pilot and stop. You need not bring them home (`PilotDismounted.CheckForCapture`).

- The distance is up to 500 m. The aircraft must be at 1 m/s or slower and at most 1 m higher than when it stands on its wheels. The game looks every 5 s and takes the pilot 2 s later.
- It works for units with a `captureCapacity` other than 0 (*asset*). Of the aircraft these are SAH-46 (2), UH-90 (2), VL-49 (20) and C-75 (100). The number is not used up, so it does not limit how many pilots you take.
- Crewed ground vehicles and ships take pilots too, at any speed, and so do low buildings: pillboxes, infantry and munitions bunkers, emplacements. No player is paid for that. The first suitable unit found takes the pilot, not the nearest.
- The hook of the UH-90 and VL-49 can lift a pilot, also from water: target the pilot, connect, then fire again to pull them up.
- A pilot who lands within the radius of a friendly airbase is safe after 3 s and brings nothing.

| Pilot | Score and allocation |
|---|---|
| yours (rescue) | 2 × (1 + rank) |
| enemy (capture) | 3 × (1 + rank), and your faction gets a score of 2 × (1 + rank) |

The rank is the player's. For AI pilots and other crew members it is the rank their aircraft requires, 0 for the CI-22 up to 5 for the SFB-81. No effect other than the reward was found in the code.

## Rewards in general

The faction keeps a part of the allocation, 20 % by default (`playerTaxRate`); the score is paid whole (`FactionHQ.RewardPlayer`). The mission can change it.

## Not verified

- Nothing here was tried in the game. That applies above all to the neutral airbase that captures itself, the missing reward for ammunition and naval containers rearming aircraft.
- Units are looked up in map squares of 4096 m, the square of the airbase or pilot and the ones before it on both axes (`BattlefieldGrid.GetGridSquaresInRange`). By the code, a unit inside the radius but in the next square to the east or north is not counted.
- Whether a destroyed Vehicle Depot still lets you load vehicles: `Airbase.HasVehicleDepot` tests `enabled`, not `disabled`.
- What cargo without a parachute survives, and what mass the aircraft can lift on the hook.
