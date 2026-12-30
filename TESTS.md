# Dungeon Master 1.1.0 test report

Both mines were completed in Triforge using scripted keyboard and mouse input. The same Valbois orders produced an identical final colony in three runs. One ran continuously, one ran with accelerated test playback and one resumed during the final battle.

The [measurements](docs/Essais.json) cover an Apple M2 Mac with 16 GB of memory, macOS 27.2.1, Triforge 1.10.1, mod API 14.33 and .NET SDK 9.0.321. The [1.0.0 report](https://github.com/speccy88/Dungeon-Master-Triforge/blob/v1.0.0/TESTS.md) is available separately.

## Playing the packaged mod

| Result | Valbois | Ember Rift |
| --- | ---: | ---: |
| Game time at victory | 16 min 51.2 s | 12 min 43 s |
| Well HP remaining | 286 / 300 | 300 / 300 |
| Colony losses | 5 | 9 |
| Invaders defeated | 31 | 37 |
| Rupees mined and deposited | 1,030 | 1,105 |
| Defense crates made | 7 | 9 |
| Entrances in the final wave | B | B, C, A |

- In Valbois the save at tick 9,602 contained the champion and eight queued reinforcements. After a restart, the champion appeared only once across the two sessions. The complete final colony matched the uninterrupted victory at tick 10,112.
- With no orders, Valbois fell at 4 min 19.2 s. Replay restored four imps, 180 rupees and a full well. A mid-haul save kept 25 rupees in transit and 35 on the floor. Reloading delivered all 60 exactly once.
- In Ember Rift, starter plans, Quick hands and a two-tile bridge led to a win with two marks. Switching mines and replaying the Rift kept its best result and the other colony. A second test saved mid-construction and finished the bridge after returning.
- A copy of a 1.0.0 Valbois colony resumed at tick 2,997 and advanced to 3,803 in 1.1.0. It retained 300 well HP and 1,030 deposited rupees. The Mac launcher creates its own fresh 1.1 profile and leaves the previous profile in place.
- The interface tests covered mouse drags, map edges, the virtual gamepad, zoom, the engine menu during a drag, quick save and load, the gallery and an English to French to English relaunch. The two languages were also inspected at different window sizes.

## Simulation and launcher tests

The 30 simulation checks cover hauling and reservations, room capacity, recruitment, combat, route selection, power targeting, forecast locks, bridges, saves and both campaigns. In the cutoff test, a Quick hands order queued one tick before the warning changed the chosen entrance. Saving and loading the queued order preserved the outcome. An invalidated healing order consumed neither noise nor cooldown.

Twelve Valbois starts with different input delays all won. Ten seeded stress scenarios exercised 4,570 commands over 31,971 ticks and 47 restores. Checks include unique unit positions, bed assignment, job ownership and conservation of rupees.

Seven launcher tests cover repeat installation, foreign profiles, profile links, missing or modified game data, extra mods, changed files and unexpected package contents. The mod has a manifest plus eight payload files. The launcher verifies their checksums before use. The test package has SHA-256 `ce6c6d6cd15141de63bfcdf1435a85c5fea6c58d7b224fa465dbd3e3650ddccf`.

## Real-time rendering

The continuous run used the installed Triforge engine, a temporary copy of the installed mod, the in-game ×2 speed setting and normal rendering. Construction pauses and the result screen are included. The process ran for 536.68 seconds. OpenAL used a virtual output device.

| Sample | Rendered frames | Mean FPS | Frame interval, 95th percentile | Longest frame |
| --- | ---: | ---: | ---: | ---: |
| Idle at ×1 | 888 | 59.87 | 16.871 ms | 50.897 ms |
| Final siege at ×1 | 1,007 | 59.82 | 17.067 ms | 60.455 ms |
| Full Valbois run at ×2 | 31,768 | 59.98 | 16.977 ms | 99.776 ms |

During the full run, the mod spent an average of 6.078 ms drawing a frame and 0.102 ms per simulation tick. Whole-process resident memory peaked at 1,147.8 MiB and ended at 193.1 MiB. Accelerated test runs are excluded from these timing results.

## Repeat the checks

The simulation needs only the .NET 9 SDK. Run these commands at the project root.

```sh
dotnet run -c Release --project QA
dotnet run -c Release --project QA -- variantes stress
```

The native tests use a local Triforge installation and the player's own unmodified US game data. On macOS, install Triforge in Applications, configure it and install Python 3 and ImageMagick. Use a fresh prefix for each run. The test driver creates separate folders under `.triforge/runs/` and refuses to overwrite a previous run.

```sh
dotnet build
dotnet publish -p:PublishProfile=Triforge
mkdir -p dist
cp .triforge/Packages/ValboisDungeon-1.1.0.tfmod dist/Dungeon-Master-1.1.0.tfmod
python3 QA/installation.py
python3 QA/verify_game.py trial01 --pack dist/Dungeon-Master-1.1.0.tfmod
python3 QA/realms.py trial02 --pack dist/Dungeon-Master-1.1.0.tfmod
```

To test the installed launcher too, the following commands create or verify the dedicated `dungeon-master-1-1` profile. The smoke test and continuous campaign play temporary copies. The last command takes about nine minutes and compares the result with the preceding Valbois run.

```sh
./Play-Dungeon-Master.command --install
./Play-Dungeon-Master.command --check
./Play-Dungeon-Master.command --smoke
python3 QA/long_play.py trial03 --compare trial01_win
```

To build the Mac app and both archives, use Apple developer tools, ImageMagick, ReportLab, pypdf, the macOS Trebuchet MS and Georgia fonts and `rsvg-convert`. Start with a free `dist/1.1.0/Dungeon Master.app` destination. The archive builder selects files explicitly and excludes engine data, profiles, captures and the trailer.

```sh
./scripts/mac_app.sh
python3 QA/handbook.py
python3 QA/distribute.py
(cd dist && shasum -a 256 -c SHA256SUMS-1.1.0.txt)
```

## Limits

The controller test used Triforge's virtual input. Physical controllers, analog triggers, speaker output, other platforms and other engine versions remain unverified. The Mac launcher has an ad hoc signature without Apple notarization. The engine reported a one-time OpenGL texture warning at startup. The test runs loaded all requested graphics with zero substitutions, and the reviewed frames showed no missing tiles. Triforge's packager also flagged the absence of embedded screenshots and a distribution license.
