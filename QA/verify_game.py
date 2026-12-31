"""Qualification d'une distribution dans des profils jetables, par l'API de test du moteur."""

from pathlib import Path
import argparse
import hashlib
import json
import re
import sys
from native import run, RUNS, ROOT
from campaign import Play, state
from interface import log, inputs, corners, mouse, pad, gallery

sys.path.insert(0, str(ROOT / "scripts"))
from profile import verify


def assert_colony(s):
    assert s["Gold"] + s["Spent"] + s["Transit"] + s["Loose"] == 120 + s["Extracted"] + s["Refunded"]
    assert s["Money"] >= 0 and s["Reserved"] >= 0
    rows = s["Grid"]["Rows"]
    assert len(rows) == 64 and all(len(line) == 64 for line in rows)
    assert all(0 <= int(p) < 4096 for p in s["Grid"]["Details"])
    assert len({a["Id"] for a in s["People"]}) == len(s["People"])
    assert sum(row.count("*") for row in rows) == len(s["Grid"]["Details"])
    assert len({a["Pos"] for a in s["People"]}) == len(s["People"])
    for role in (15,16):
        assert sum(a["Role"] == role for a in s["People"]) <= 1


def game(label, package, shots, keys="", mouse="", previous=None, live=False, extra=()):
    run(
        label,
        pack=package,
        shots=shots,
        keys=keys,
        mouse=mouse,
        previous=previous,
        title=True,
        opening="valbois",
        live=live,
        extra=["--DM_DIRECT=1", *extra],
    )
    s = state(label)
    assert_colony(s)
    assert "0 substitutions." in log(label)
    return s


def perf(label, package, previous=None):
    # Aucun instantané au milieu de la mesure. L'export PNG est postérieur au dernier appel du HUD.
    game(
        label,
        package,
        "1190",
        previous=previous,
        keys="108-115:T;128-134:T" if previous else "",
        live=True,
        extra=["--DM_PERF=1"],
    )
    line = next(l for l in log(label).splitlines() if "DM_PERF ticks=" in l)
    data = dict(re.findall(r"(\w+)=([0-9.-]+)", line))
    stats = json.loads((RUNS / label / "process.json").read_bytes())
    data["rssPeakMiB"] = round(max(a[2] for a in stats["cpu_rssKiB"]) / 1024, 1)
    data["sampleCount"] = len(stats["cpu_rssKiB"])
    assert int(data["frames"]) > 700 and inputs(label)["vitesse"] == 1 and not inputs(label).get("lent")
    assert int(data["maxAgents"]) >= 15 if previous else int(data["maxAgents"]) == 4
    return data


def start():
    p = argparse.ArgumentParser()
    p.add_argument("prefix")
    p.add_argument("--pack", default=ROOT / ".triforge/Packages/ValboisDungeon-1.3.0.tfmod", type=Path)
    p.add_argument("--only", choices=["saves", "controls", "siege", "timing"])
    a = p.parse_args()
    prefix = a.prefix + "_"
    package = a.pack.resolve()
    manifest = verify(package)
    summary = {
        "version": manifest["version"],
        "packageSHA256": hashlib.sha256(package.read_bytes()).hexdigest(),
    }
    print("Contrôle du paquet", summary, flush=True)

    def save():
        (RUNS / (prefix + "results.json")).write_text(
            json.dumps(summary, indent=2, ensure_ascii=False) + "\n"
        )

    if not a.only or a.only == "saves":
        dig = "500:832,264;700-708:832,264:L"
        carried = game(prefix + "cargo", package, "225;475;705;1000;1241;2020;2100;2220;2270;2437", mouse=dig)
        assert [carried[k] for k in ("Gold", "Extracted", "Deposited", "Transit", "Loose")] == [
            120,
            30,
            0,
            25,
            5,
        ]
        resumed = game(prefix + "deposit", package, "110;325;700;2100", previous=prefix + "cargo")
        assert (
            resumed["Gold"] == 150
            and resumed["Deposited"] == 30
            and resumed["Transit"] == resumed["Loose"] == 0
        )
        slot = game(
            prefix + "state",
            package,
            "233;320;580;1110;1340;1352;1365;1890;2370;2441;2450;2510;2770;3430;4600",
            mouse=dig,
            keys="1350-1356:LeftShift,F1;2440-2445:F1",
        )
        assert (
            slot["Gold"] == 150 and slot["Deposited"] == 30 and "reprise · 00:18" in log(prefix + "state")
        )
        assert (RUNS / (prefix + "state") / "profile/saves/save0.sav.mods").is_file()
        safe = game(
            prefix + "protected", package, "232;312;318;6700;7630;7830;7960;8700;8950", keys="311-316:T"
        )
        assert safe["Time"] > 2600 and safe["End"] == safe["Wave"] == safe["Hit"] == 0
        assert safe["Well"] == 300 and not safe["Lanes"] and not safe["Queue"]
        confirm = game(prefix + "optin", package, "221;342;474;612", keys="311-316:N", previous=prefix + "protected")
        assert not confirm["FirstWaveCalled"] and confirm["Wave"] == 0
        lose = game(
            prefix + "defeat", package, "232;312;342;390;460;610;1250;2050;3550",
            keys="311-316:N", mouse="365:433,541;411-422:433,541:L"
        )
        assert lose["End"] == 2 and lose["Well"] == 0 and lose["Hit"] == 300
        again = game(
            prefix + "again",
            package,
            "132;190;290;381;590;810",
            mouse="154:660,543;201-206:660,543:L",
            previous=prefix + "defeat",
        )
        assert (
            again["End"] == 0
            and again["Well"] == 300
            and again["Gold"] == 120
            and len(again["People"]) == 4
            and again["Wave"] == 0
        )
        summary.update(
            protectedTicks=safe["Time"],
            deathTicks=lose["Time"],
            replay=True,
            cargoBefore=[carried[k] for k in ("Gold", "Transit", "Loose")],
            cargoAfter=[resumed[k] for k in ("Gold", "Transit", "Loose")],
            stateSlot=True,
        )
        save()
    if not a.only or a.only == "controls":
        for test in (corners, mouse, pad, gallery):
            test(prefix + test.__name__, package)
            summary[test.__name__] = True
            save()
        pause = game(
            prefix + "escape",
            package,
            "222;300;360;378;421;490;518;650;732",
            keys="368-374:Escape;474-482:Escape",
            mouse="250:832,264;335-393:832,264:L",
            live=True,
        )
        assert (
            pause["Extracted"] == 0
            and "ordre Dig" not in log(prefix + "escape")
            and 30 < pause["Time"] < 83
        )
        summary["escape"] = True
        save()
    if not a.only or a.only == "siege":
        full = Play()
        full.campaign()
        victory = full.play(prefix + "win", pack=package)
        assert_colony(victory)
        assert (
            victory["End"] == 1
            and victory["HeroDead"] and victory["ZeldaArrived"] and victory["ZeldaDead"]
            and victory["HumanLost"] == 31
            and victory["Wave"] == 4
        )
        assert victory["Extracted"] == victory["Deposited"] == 600 and victory["Manufactured"] == 7
        trace = log(prefix + "win")
        assert trace.count("arrivée Hero #") == trace.count("arrivée Zelda #") == 1 and trace.count("arrivée ") == 31
        assert all(s + " Wave" in trace for s in ("03:15", "07:15", "11:15", "15:15"))
        restart = Play()
        restart.campaign()
        saved = restart.play(prefix + "break", pack=package, end=restart.start + 960 * 30 - 9)
        assert_colony(saved)
        assert (
            saved["Wave"] == 4
            and saved["HeroArrived"]
            and not saved["HeroDead"]
            and len(saved["Queue"]) == 8
        )
        assert sum(u["Role"] == 15 for u in saved["People"]) == 1
        resumed = game(
            prefix + "finish",
            package,
            "95;143;186;225;293;361;420;510;580;657;733;865;963;1245;1550;2050;2570;4120",
            mouse="113:83,106:L;174:681,414;400:83,106:L;425:620,396;531:81,119:L;596:644,395;714:81,119:L;780:644,395;1061:81,119:L;1119:644,395",
            previous=prefix + "break",
        )
        assert "arrivée Hero #" not in log(prefix + "finish") and resumed == victory
        assert log(prefix + "finish").count("arrivée Zelda #") == 1
        summary.update(
            victory={
                k: victory[k]
                for k in [
                    "Time",
                    "Well",
                    "Hit",
                    "FriendlyLost",
                    "HumanLost",
                    "Gold",
                    "Extracted",
                    "Deposited",
                    "Manufactured",
                    "Meals",
                    "Lessons",
                    "Research",
                ]
            },
            resumeFinal=True,
            tickSaved=saved["Time"],
            stillQueued=len(saved["Queue"]),
            lanes=re.findall(r"\d\d:\d\d Wave \d · (.+?) \(", trace),
        )
        save()
    if not a.only or a.only == "timing":
        assert (RUNS / (prefix + "break")).is_dir(), "Il faut le point de reprise de ce même paquet."
        summary["idle"] = perf(prefix + "idle", package)
        summary["siege"] = perf(prefix + "siege", package, prefix + "break")
        save()
    print(json.dumps(summary, indent=2, ensure_ascii=False))


if __name__ == "__main__":
    start()
