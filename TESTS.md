# Dungeon Master 1.3.0 verification

The Triforge package was tested on an Apple M2 Mac with Triforge 1.11.0, API 14.41, and .NET SDK 9.0.321. Its SHA-256 is `b9419cd63efff1a50913e3ee4d0915eafa86819c914dd16d2038cb5418c14768`. The [recorded results](docs/Essais.json) use ten simulation ticks per game second.

## What changed at the start

The same four starter plans were queued at time zero in Valbois on the 1.2 and 1.3 simulations. The measurement counts available rupees after reservations, purchases and upkeep. Only delivered rupees can be spent.

| Valbois opening | 1.2 | 1.3 |
| --- | ---: | ---: |
| Spendable at time zero after placing plans | 64 | 4 |
| First deposit | 11.7 s | 29.4 s |
| All four seams delivered | 38.6 s | 71.1 s |
| Spendable after 40 s | 234 | 34 |
| Spendable after 80 s | 228 | 81 |
| Three defenders ready | 76.6 s | 91.6 s |
| All ore on the map | 2,295 | 1,530 |

The four seams yield 80 rupees, enough for a workshop at 56 or a library at 64. [Pacing tests](QA/Pacing.cs) check the timing, the choice between buildings, insufficient-funds previews, cancellation, saved job progress and the round minimap. With no orders for 4 minutes 49.5 seconds in the packaged game, Valbois had no invaders and 300 well HP. An explicit early call in another run let the invaders in. A separate replay restored the opening.

## Space, progression and saves

- All 20 maps have 4,096 tiles. All 60 starting paths from the outer gates reach the well in 36 to 54 moves. The shortest route can change when a player digs, bridges or fortifies a corridor. Each map has at least 1,736 soil tiles reachable by digging.
- In [the expansion test](QA/navigation.py), four workers tunneled south through the old edge at row 47, built a treasury on rows 49 and 50, and delivered 40 rupees from row 52. Together with the first 30 this gave 70 deposited and 170 in the treasury after construction.
- The migration test opened a temporary copy of a real 1.2.0 package save with 60 rupees delivered and a dormitory still under construction. The new game moved the gates, preserved work, finished the 48-rupee room and recruited a scout. The balance was 192. The original test file stayed unchanged.
- Moving the camera on the war table, opening a locked reflection and quitting preserved the selection and camera. The colony stayed frozen with its map open. On return, 20 seconds at half speed added 100 ticks.
- Two additional archived copies were checked separately. The earlier 04:19 defeat had 425 rupees mined, no combat recruits and recruitment closed. Choosing **Recover mine** restarted recruitment, and at 08:15.8 all four attackers were gone with no colony losses and the well still at 300 HP. A mid-battle 1.2 save resumed at tick 9,602 and ended with 286 HP and both champions defeated. These personal test saves are excluded from the archives.
- Relaunching with 25 rupees in transit and 5 on the floor delivered all 30 exactly once. A Triforge save state restored the earlier excavation. The final Valbois battle resumed at tick 9,600 with Link present and eight arrivals queued. The complete result matched uninterrupted play.

## Playing both worlds

[The campaign driver](QA/worlds.py) uses mouse and key inputs in Triforge. The simulation supplies a list of player orders and expected results. Each siege resumes the preceding save, selects a location, issues the orders through the interface, and compares the result with the simulation. It uses the Magic Mirror from the victory screen and the map. No balance, unit, seal or region is injected.

The native run completed all 18 sieges in one continuous file. All 18 results agreed with the simulation and the earlier victories remained intact. Replaying the Pyramid in a copy of the finished file gave a 345 HP well and restored 50 room tiles. The other 17 colonies, all best results and every saved layout remained unchanged.

| Light World | HP left | Reflection | HP left | Restored tiles |
| --- | ---: | --- | ---: | ---: |
| Lost Woods | 300 | Skull Woods | 300 | 48 |
| Kakariko Village | 305 | Village of Outcasts | 305 | 48 |
| Desert of Mystery | 257 | Misery Mire | 310 | 48 |
| Great Swamp | 315 | Swamp Palace | 123 | 48 |
| Lake Hylia | 320 | Ice Palace | 285 | 48 |
| Eastern Palace | 289 | Palace of Darkness | 292 | 48 |
| Zora's Falls | 330 | Lake of Ill Omen | 330 | 48 |
| Death Mountain | 321 | Turtle Rock | 335 | 48 |
| Hyrule Castle | 275 | Pyramid of Power | 48 | 50 |

The HP figures include the seals already earned when a colony was started. The route alternates Light and Dark, so the last two sieges start at 340 HP. A future campaign colony can start at 345 HP with all nine seals.

## Taking the straight route

The separate `retour` simulation beat all nine Light World sieges before using the Magic Mirror. Hyrule Castle survived with 235 HP. The same orders in the Pyramid of Power left 8 HP with no seals, compared with 48 HP after eight victories in the Dark World. The rest of the reflections were won in reverse order.

## Free play

| Result | Valbois | Ember Rift |
| --- | ---: | ---: |
| Game time at victory | 16 min 55 s | 12 min 46.4 s |
| Well HP remaining | 300 / 300 | 252 / 300 |
| Colony losses | 5 | 4 |
| Invaders defeated | 31 | 37 |
| Rupees mined and deposited | 600 | 620 |
| Defense crates made | 7 | 9 |

Both champions were defeated in each run. The Rift run built three bridges and used one power. Switching mines, resuming and replaying preserved the other colony and the best result. Other checks covered language changes in both directions, help, gallery, Escape, a held controller button on a locked site, camera zoom and mouse input at the four corners.

The 48 simulation checks include 12 winning timing variants, two different routes through all 18 campaign sieges and a stress test with 3,755 commands, 26,254 ticks and 41 restores. All seven launcher tests passed. An independent installed-profile smoke test deposited 30 rupees and verified the balance after a restart in a temporary copy.

## Phantom Knight and bestiary

The [native summon test](QA/phantom.py) uses a real Valbois save from the start of wave four. The war table placed a summon on claimed land during planning. Cancelling it returned all 25 reserved rupees and kept the charge. A second run used the Powers tab, selected the knight's portrait and located him at the front. He landed the finishing blows against Link and Zelda. The colony won at 16:33.1 with all 31 invaders defeated, a 300/300 well and 127/260 HP on the knight. A cold restart from a save between his second and third attacks produced the identical final colony.

The optional Mac practice launcher reuses only the scripted colony and its controls. Triforge creates its own empty slot in a temporary folder before the practice begins. It starts paused at 16:07.2 with the Phantom Knight selected. A separate test clicked two tiles left and one up from the well, unpaused at normal speed and used Locate to watch the duel. It finished with the same survivors and well health and discarded the practice profile.

The [four simulation checks](QA/PhantomChecks.cs) cover the unlock, insufficient funds, occupied or disconnected tiles, the pending cast, expiry, actual death, protection from frontal arrows, the sweep, allies in narrow passages and drawing the native sprite. The sheet has 24 hand-drawn cels plus eight mirrored cels. The [kit export](QA/phantom_art.py) checks every decoded animation frame against those pixels.

The [bestiary test](QA/portraits.py) compares 280 rendered image regions against the 21 full-resolution sources. It covers English and French, all 21 entries at 1280 × 720, the roster, inspection, the well, the war table and D-pad navigation. The other displays are 960 × 540, 1440 × 900 and 1680 × 720, with both automatic and fixed 16:9 framing on the last two. The captures include edges away from text, metal frames and health bars to catch undersized art or an incorrect crop.

## Real-time rendering

The continuous Valbois test used a temporary copy of the installed mod, in-game ×2 speed, real-time rendering and a virtual OpenAL output. The complete save matched the accelerated Valbois run. The first three measurements below ran one at a time. The last two include a concurrent campaign run for comparison.

| Sample | Rendered frames | Mean FPS | Frame interval, 95th percentile | Longest frame |
| --- | ---: | ---: | ---: | ---: |
| Idle at ×1 | 850 | 58.37 | 21.826 ms | 61.768 ms |
| Final wave at ×1 | 983 | 58.64 | 20.563 ms | 61.745 ms |
| Full game at ×2 | 32,236 | 57.44 | 24.795 ms | 235.694 ms |
| Idle with another game running | 738 | 48.70 | 32.929 ms | 528.490 ms |
| Final wave with another game running | 792 | 47.89 | 34.438 ms | 299.022 ms |

The full run took 572.38 seconds including planning pauses and the result screen. Drawing averaged 7.513 ms per frame, including 5.000 ms for the HUD. Simulation averaged 0.306 ms per tick. Triforge resident memory peaked at 949.5 MiB and ended at 186.9 MiB.

The title, map, war table and in-game HUD were inspected at 960 × 540, 1280 × 720 and 1710 × 982. Larger requested windows were limited by the available desktop. The macOS icon was verified at all ten standard and high-density sizes.

## Repeat the checks

The simulation requires the .NET 9 SDK. Use a fresh run prefix. These commands capture all 48 checks, including the four longer tests that are skipped by default.

```sh
mkdir -p .triforge/runs
dotnet run -c Release --project QA > .triforge/runs/test01.log
dotnet run -c Release --project QA -- variantes stress hyrule retour >> .triforge/runs/test01.log
```

The native tests use a local Triforge installation and the player's own unmodified US game data. On macOS, install Triforge in Applications, configure it and install Python 3 and ImageMagick. Each run creates its own folder under `.triforge/runs/`. The optional `--legacy` argument requires the old package. Omit it to skip migration testing.

```sh
dotnet build
dotnet publish -p:PublishProfile=Triforge
mkdir -p dist
pack=dist/Dungeon-Master-1.3.0.tfmod
cp .triforge/Packages/ValboisDungeon-1.3.0.tfmod "$pack"
python3 QA/installation.py
python3 QA/verify_game.py test01 --pack "$pack"
python3 QA/portraits.py test01 --pack "$pack"
python3 QA/phantom.py test01 --pack "$pack"
python3 QA/realms.py test01 --pack "$pack"
python3 QA/navigation.py test01 --pack "$pack" --legacy dist/Dungeon-Master-1.2.0.tfmod
python3 QA/worlds.py test01 --pack "$pack"
```

To export the optional silent replay, run `python3 QA/phantom_video.py test01 --pack "$pack"` with FFmpeg and FFprobe installed. The script checks the final save against the summon test, then edits the footage to show the bestiary, arrival, close-up duel and result. The duel plays at half the recorded speed.

The next commands install or verify the dedicated `dungeon-master-1-3` profile. Both play tests use temporary copies. The continuous run takes about nine minutes. The final command checks the package hashes and creates a report that omits player files, machine paths and raw input logs.

```sh
./Play-Dungeon-Master.command --install
./Play-Dungeon-Master.command --check
./Play-Dungeon-Master.command --smoke
python3 QA/timing.py test01 --pack "$pack"
python3 QA/long_play.py test01live --compare test01_win
python3 QA/report.py test01 test01live "$pack" .triforge/runs/test01.log > .triforge/runs/test01.json
```

To build the app and archives, use Apple developer tools, ImageMagick, ReportLab, pypdf, the macOS Trebuchet MS and Georgia fonts and `rsvg-convert`. Start with a free `dist/1.3.0/Dungeon Master.app` destination. The archive builder selects files explicitly. The source archive includes the handbook illustrations, with no engine data, player profiles, raw test runs or movies. The practice battle uses a separate, generated scenario in the Mac archive.

```sh
./scripts/mac_app.sh
python3 QA/handbook.py
dotnet run --project QA -c Release -- --brand
dotnet run --project QA -c Release -- --phantom
python3 QA/phantom_art.py
python3 QA/atlas.py
python3 QA/phantom_trial.py test01 --pack "$pack"
"dist/1.3.0/Try Phantom Knight.command" --smoke
python3 QA/distribute.py
(cd dist && shasum -a 256 -c SHA256SUMS-1.3.0.txt)
```

## Illustrated guides

Run `python3 QA/handbook.py` to build both 36-page PDFs in `output/pdf`. The generator reads the balance data, wave schedules, campaign rules, portraits and landscape sheets from this checkout. It requires Python 3, ReportLab, pypdf, ImageMagick and the macOS fonts above. It checks page titles, internal destinations, the linked table of contents, all character names and the use of every captured image. To regenerate the two opening diagrams separately, run `python3 QA/guide.py`.

The 42 images in `docs/guide` are full frames and crops from Dungeon Master 1.3.0 in Triforge. They come from isolated test colonies, including Valbois, Lost Woods, the final battle, the two world maps and the in-engine sprite gallery. The empty trap examples show the original spent devices in paused copies of completed sieges with the results panel dismissed. Native interface views were captured in both languages. Screenshots in the PDFs retain their aspect ratios. The two README previews show pages 11, 16 and 18 of the corresponding PDF.

## Limits

Controls were exercised through Triforge's virtual input. Physical controllers, speaker output, other platforms and other engine versions remain unverified. The Mac launcher has a local signature without Apple notarization. Triforge reported a one-time OpenGL texture warning at startup. The tested game loaded the requested graphics with zero substitutions. No missing tiles were visible in the reviewed frames. The packager also flagged the absence of embedded screenshots and a distribution license.
