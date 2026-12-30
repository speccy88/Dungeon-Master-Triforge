# Dungeon Master

Four imps, 180 rupees and a well worth defending. A hero is coming to save the world. **Let's ruin his day.**

[![Watch the English Dungeon Master trailer. Imps dig, build a colony and turn the invaders’ approach into a trap.](https://raw.githubusercontent.com/speccy88/Dungeon-Master-Triforge/main/media/Dungeon-Master-Gameplay-EN.webp)](https://github.com/speccy88/Dungeon-Master-Triforge/releases/download/trailer-en/Dungeon-Master-Discord-EN.mp4)

**[English trailer with sound](https://github.com/speccy88/Dungeon-Master-Triforge/releases/download/trailer-en/Dungeon-Master-Discord-EN.mp4)** · [Compact MP4 for Discord](https://github.com/speccy88/Dungeon-Master-Triforge/releases/download/trailer-en/Dungeon-Master-Discord-EN-Compact.mp4) · [Guide en français](README.fr.md)

## Play Dungeon Master 1.1.0

**[Triforge mod](https://github.com/speccy88/Dungeon-Master-Triforge/releases/download/v1.1.0/Dungeon-Master-1.1.0.tfmod)** · **[Mac download](https://github.com/speccy88/Dungeon-Master-Triforge/releases/download/v1.1.0/Dungeon-Master-macOS-1.1.0.zip)** · [English player guide](https://github.com/speccy88/Dungeon-Master-Triforge/releases/download/v1.1.0/Dungeon-Master-Guide-EN.pdf) · [Guide français](https://github.com/speccy88/Dungeon-Master-Triforge/releases/download/v1.1.0/Dungeon-Master-Guide-FR.pdf) · [All files and checksums](https://github.com/speccy88/Dungeon-Master-Triforge/releases/tag/v1.1.0)

1. Add your own unmodified US copy of *A Link to the Past* to Triforge. Dungeon Master was tested with Triforge 1.10.1, mod API 14.33.
2. **Triforge users** can create an empty profile, install the `.tfmod` there and start a new save. Keep other adventures in their own profiles.
3. **Mac users** can instead unzip the Mac download and open `Dungeon Master.app`. The download includes the mod and both printable guides. It needs Apple silicon, macOS 13 or later, Python 3 and Triforge in Applications. The launcher is signed locally and has no Apple notarization.
4. Press **Space** to pause and **H** for help. Start with **Starter plans**. Once you have a colony, try **9** to visit Ember Rift.

The Mac launcher creates a separate **Dungeon Master 1.1** profile and opens its first save slot. It leaves the previous profile intact. A fresh profile begins in Valbois.

## What you're defending

Dungeon Master is a single-player, real-time dungeon management game for **Triforge**. You lay out a colony, give orders and decide where to fight. Your workers dig and haul rupees to the treasury. Your monsters need beds, food, training and a reason to stay.

Breaking a rich vein makes noise and can draw the next wave to a different entrance. Mine where you want to lure the attackers, then prepare the corridor with spikes, a door and a turret. Survive four waves and defeat the champion and his escort before the well falls.

## Two mines, two saves

Press **9** or click the map name to switch mines. Each colony keeps its own orders, camera, clock and best result in your current Triforge file. Switching saves the colony you leave. Restart only affects the selected mine.

| Mine | Wave times | Final challenge |
| --- | --- | --- |
| **Valbois** | 04:00 · 08:00 · 12:00 · 16:00 | Hold the well against the champion and his escort. |
| **Ember Rift** | 03:00 · 06:00 · 09:00 · 12:00 | Cover all three entrances at once. |

In Ember Rift, use **8** to place permanent basalt bridges over lava. Imps build from the bank outward, one 8-rupee tile at a time. A bridge carries traps and doors, but has no room for a dormitory. Invaders can cross it too. Check the route before opening the other bank.

## Your first minute

Click **Starter plans** to pause the clock, see the footprints and queue any of the four jobs. To build by hand, pause with **Space**. Drag across the four veins just to the right of the stairs. Build a **4 × 3 dormitory** to the lower left, a **4 × 2 chicken coop** to the lower right and a **2 × 2 training yard** above the dormitory. That reserves 116 rupees and leaves 64 to spend. Resume and watch the first delivery reach the treasury.

![The opening dig, dormitory, coop and training yard around the well](docs/Opening.svg)

| Key | Order |
| --- | --- |
| **1** | Dig or claim ground |
| **2** to **7** | Treasury, dormitory, chicken coop, training yard, workshop, library |
| **8** / **9** / **0** | Build a bridge / switch mines / open the war table |
| **F** / **O** | Build defenses / rotate a turret |
| **R** / **W** | Rally the guard / manage recruits at the well |
| **I** / **U** | Inspect a tile or resident / prioritize a job |
| **B** / **L** | Cancel an order / sell a built tile |
| **T** / **N** | Change speed / call the next wave early |
| **H** / **K** | Open the guide / save |
| **Home** / mouse wheel | Center the well / zoom |

Drag with the right mouse button to pan. Right-click to cancel. For a controller, see the live bindings in **H**.

**H** reopens the starter plans and language selector. A new installation starts in English. Use the **FR** or **EN** button to switch at any time while playing. The choice is saved in your mod profile.

## Choose where to fight

The **war table (0)** pauses the simulation, shows the next force and traces its likely routes. Open tunnels rank ahead of blocked ones, then the loudest gate wins. Ties go to A, B, then C. The fronts lock 45 seconds before the wave. Calling it early with **N** locks them immediately. The attackers can still change their route.

Mining a rich vein yields 60 rupees and adds 2 noise to its gate. A common vein yields 25 in silence. Each power spends 1 noise at its gate. All three share a 12-second cooldown. Any noise remaining at an attacking gate is halved, rounded down, when that wave starts.

| Gate | Power | When to spend it |
| --- | --- | --- |
| A · West | Cinder burst | Hit visible enemies in a two-tile radius for 20 damage. Ordinary troops are stunned for a second. |
| B · North | Quick hands | Speed up your workers and double their work rate for 20 seconds. |
| C · East | Mend | Restore up to 35 HP to each wounded ally in range. |

For a targeted power, select the icon and click open ground connected to the well. Walls block the effect. If you cast while paused, the order waits for the next tick. Click the same icon to cancel. Earn one mark for winning, one for an undamaged well and one for losing no members of the colony.

## Build from source

Install the .NET 9 SDK and set up Triforge as described above. This project includes no ROM, extracted game data, engine, or player saves. The gameplay trailer was captured inside Triforge using a local installation.

On macOS the project finds Triforge in `/Applications/Triforge.app`. Run these commands from the repository root to use an isolated development profile.

```sh
dotnet build
mkdir -p .triforge/dev-play
test -f .triforge/dev-play/settings.json || cp scripts/settings.json .triforge/dev-play/
dotnet run --no-launch-profile -- \
  --profile "$PWD/.triforge/dev-play" \
  --assets "$PWD/.triforge/Game/Assets/zelda3_assets.dat" --DM_DIRECT=1
```

The [simulation](src/Core) and its tests work without Triforge. Run `dotnet run --project QA -c Release` with the .NET 9 SDK. The [renderer and controls](src/Game) use Triforge's API. [Content](Content) holds the maps, balance data and symbolic references used to load artwork locally.

Run `dotnet publish -p:PublishProfile=Triforge` to build the mod in `.triforge/Packages/`. See [test results and reproduction steps](TESTS.md) for both campaigns, the launcher and save compatibility.

The source project keeps the internal mod ID `ValboisDungeon` so Triforge can find your existing colony.
