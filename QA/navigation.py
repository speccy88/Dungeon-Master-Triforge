"""Exercise the campaign HUD, expansion and old saves in real, isolated Triforge slots."""

import argparse
from hashlib import sha256
import json
from pathlib import Path
from campaign import Play
from interface import inputs, log
from native import ROOT, RUNS, run
from verify_game import assert_colony, verify


def trial(label, package, shots, **kwargs):
    run(label, pack=package, title=True, extra=["--DM_DIRECT=1"],
        shots=";".join(map(str, sorted(shots))), **kwargs)
    assert "0 substitutions." in log(label)
    return inputs(label)


def navigation(label, package):
    # Held controller confirmation, a locked region and both mirror directions.
    pad = label + "_travel"
    data = trial(pad, package, [62, 180, 224, 231, 241, 251, 260, 276, 287, 301, 312, 329, 340, 358, 377, 434, 485],
                 pad="0:0-520:;0:230-235:DPadRight;0:250-255:B;0:275-280:DPadLeft;"
                     "0:300-304:X;0:328-332:RightShoulder;0:357-374:B")
    assert data["realm"] == 2 and not data["campaignBoard"] and data["hyrule_woods"]["Time"] > 0
    assert "hyrule_kakariko" not in data and "hyrule_skull" not in data
    assert "ordre " not in log(pad) and "carte Kakariko · fermé" in log(pad) and "carte Skull · fermé" in log(pad)

    # Half speed, war table camera jump to (32,54), then leave on a locked reflection.
    a = label + "_half"
    data = trial(a, package, [218, 245, 257, 310, 373, 798, 1022, 1105, 1121, 1127, 1137, 1197,
                              1297, 1311, 1317, 1351, 1357, 1392, 1518],
                 opening="woods", keys="1120-1125:D0;1310-1314:D9;1350-1353:Y",
                 mouse="246-250:1171,21:L;267:640,360;1180:384,479;1222-1228:384,479:L")
    assert data["hyrule_woods_lent"] and data["hyrule_woods_curseur"] == 54 * 64 + 32
    assert data["campaignBoard"] and data["campaignSelection"] == 11 and "hyrule_skull" not in data
    ticks = data["hyrule_woods"]["Time"]
    assert 84 <= ticks <= 86 and "ordre " not in log(a)
    frozen = trial(label + "_frozen", package, [225, 280, 317, 418], previous=a)
    assert frozen == data
    resumed = trial(label + "_resume", package, [215, 226, 232, 256, 317, 420, 1425],
                    previous=a, keys="225-229:D9")
    assert not resumed["campaignBoard"] and resumed["hyrule_woods_lent"]
    assert resumed["hyrule_woods_cadrage"] == data["hyrule_woods_cadrage"]
    elapsed = resumed["hyrule_woods"]["Time"] - ticks
    assert 99 <= elapsed <= 101, elapsed
    return dict(heldConfirm=True, lockedSites=True, restoredBoard=True, halfSpeedTicksPer20s=elapsed)


def expansion(label, package):
    # All orders are placed by mouse. Pan to the southern frontier via the
    # war table. Verify that the old world boundary is traversable in play.
    p = Play()
    p.plan(0)
    p.key("T")
    p.key("0")
    p.click(384, 424, show=True)
    p.wheel(-1)
    p.wheel(-1)
    p.click(672, 248, 672, 472, True)
    p.resume(0)
    p.shots.update(p.start + seconds * 30 for seconds in [36, 68, 103, 140])
    for second, key, coords in [(150, "1", (656, 424, 656, 472)), (210, "2", (656, 424, 672, 440)),
                                (255, "1", (624, 472, 640, 472))]:
        p.plan(second)
        p.key(key)
        p.click(*coords, show=True)
        p.resume(second)
        p.shots.add(p.start + (second + 24) * 30)
    p.f = p.start + 325 * 30
    p.key("0")
    p.click(390, 454, show=True)
    p.wheel(1)
    p.wheel(1)
    p.snapshot(45, 185)
    data = trial(label, package, p.shots, opening="woods", mouse=";".join(p.mouse), keys=";".join(p.keys))
    s = data["hyrule_woods"]
    assert_colony(s)
    rows = s["Grid"]["Rows"]
    assert s["Gold"] == 170 and s["Extracted"] == s["Deposited"] == 70
    assert s["Wave"] == s["Hit"] == 0 and s["Time"] > 3250
    assert rows[49][33:35] == rows[50][33:35] == "$$"
    assert "ordre Dig 31,52" in log(label) and "ordre Treasury 33,49" in log(label)
    return dict(tiles=64 * 64, remoteTreasury=[33, 49, 34, 50], extracted=s["Extracted"],
                banked=s["Deposited"], finalBalance=s["Gold"], ticks=s["Time"])


def migration(label, package, previous):
    old = label + "_old"
    before = trial(old, previous, [224, 317, 380, 702, 1275, 1514, 1715, 2095],
                   keys="1513-1518:D3;1708-1717:K",
                   mouse="405:832,264;700-708:832,264:L;1540:413,400;1670-1672:352,408:L;1673-1678:496,504:L")
    s = before["colonie"]
    assert len(s["Grid"]) == 1024 and s["Deposited"] == 60 and 0 < s["Reserved"] < 48
    after = trial(label + "_new", package, [238, 570, 1050, 1490, 2150, 3090], previous=old)
    t = after["colonie"]
    assert t["Deposited"] == t["Extracted"] == 60 and t["Reserved"] == 0
    assert t["Gold"] == 180 + 60 - 48
    assert len(t["Grid"]["Rows"]) == 64 and len(t["People"]) > 4
    assert [p % 64 for p in t["Gates"]][::2] == [0, 63] and t["Gates"][1] < 64
    assert inputs(old) == before
    return dict(legacySHA256=sha256(previous.read_bytes()).hexdigest(), oldTiles=1024, newTiles=4096,
                retainedBalance=t["Gold"], transferredOrders=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("name")
    parser.add_argument("--pack", type=Path, default=ROOT / "dist/Dungeon-Master-1.3.0.tfmod")
    parser.add_argument("--legacy", type=Path, help="Optional genuine 1.2.0 tfmod")
    parser.add_argument("--only", choices=["expansion", "navigation", "migration"])
    args = parser.parse_args()
    pack = args.pack.resolve()
    verify(pack)
    results = {"packageSHA256": sha256(pack.read_bytes()).hexdigest()}
    for task in [expansion, navigation, migration]:
        if args.only and args.only != task.__name__:
            continue
        if task == migration and not args.legacy:
            assert args.only != "migration", "Supply --legacy for this check"
            continue
        args_for_test = [args.legacy.resolve()] if task == migration else []
        result = task(args.name + "_" + task.__name__, pack, *args_for_test)
        results[task.__name__] = result
        print(task.__name__, result, flush=True)
        (RUNS / (args.name + "_navigation.json")).write_text(json.dumps(results, indent=2) + "\n")
