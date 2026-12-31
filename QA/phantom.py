"""Summon through the actual HUD, verify the final fight and resume mid-swing.

Use a new prefix with a wave-four checkpoint created by QA/verify_game.py.
QA/phantom_video.py can capture the same orders at 20 frames per second.
"""
from argparse import ArgumentParser
from hashlib import sha256
import json
from pathlib import Path
import re

from campaign import state
from interface import log
from native import run, RUNS, ROOT
from verify_game import assert_colony, verify

KEYS = "215-220:Home;1310-1314:K"
MOUSE = ("247-250:580,598:L;267-270:675,667:L;282:544,312;292-296:544,312:L;327:670,318;"
         "350-353:705,597:L;365:726,528;"
         "554-557:211,660:L;576-581:600,501:L;601:862,529;"
         "803-807:210,669:L;824-829:559,502:L;841:864,528;"
         "916-920:205,661:L;937-940:555,503:L;948:859,530")
FRAMES = "215;251;264;277;291;312;334;346;373;393;420;462;489;510;541;565;586;611;640;665;685;710;738;751;780;819;862;905;932;951;990;1030;1070;1120;1190;1260;1305;1390;1450"
WAR_KEYS = "213-218:Home;236-240:Space;251-255:D0;333-336:End;458-461:Space;590-594:K"
WAR_MOUSE = "282:336,613;290-295:332,613:L;307:544,312;315-319:544,312:L;346:667,350"
WAR_SHOTS = "214;238;254;265;286;302;336;360;391;413;445;460;490;513;541;568;592;607;632"


def captures(*groups):
    frames = set()
    for seq in groups:
        frames.update(map(int, seq.split(";")) if isinstance(seq, str) else seq)
    return ";".join(map(str, sorted(frames)))


def phantom(s):
    knight, = [u for u in s["People"] if u["Role"] == 17]
    assert knight["Hp"] > 0 and s["PhantomCalled"] and s["Casts"] == 1
    return knight


def verify_run(prefix, pack):
    verify(pack)
    digest = sha256(pack.read_bytes()).hexdigest()
    first = prefix + "_break"
    initial = state(first)
    assert initial["Time"] == 9600 and initial["Wave"] == 4 and not initial["PhantomCalled"]
    assert initial["Gold"] == 32 and initial["HumanLost"] == 22
    assert sha256((RUNS / first / "profile/Mods" / pack.name).read_bytes()).hexdigest() == digest

    def play(tag, shots, keys, mouse="", previous=first):
        name = prefix + "_" + tag
        run(name, pack=pack, previous=previous, shots=shots, keys=keys, mouse=mouse,
            title=True, extra=["--DM_DIRECT=1"], timeout=300)
        s, trace = state(name), log(name)
        assert_colony(s)
        assert "0 substitutions." in trace and "Phantom 24 poses" in trace
        assert "commande fantome = End" in trace
        return s, trace

    # Cancel a queued war-table summon before resuming. The reserve and
    # one-use token must both return, with no knight on the board.
    cancel, trace = play("cancel", WAR_SHOTS, WAR_KEYS, WAR_MOUSE)
    assert "Power cancelled" in trace and "panneau War" in trace and "pouvoir 3 2014" in trace and "outil Phantom" in trace
    assert cancel["Time"] > int(re.search(r"pouvoir 3 2014 t=(\d+)", trace)[1])
    assert not cancel.get("Pending") and not cancel["PhantomCalled"] and cancel["Casts"] == 0
    assert cancel["Gold"] == cancel["Money"] == initial["Money"] and not cancel["Reserved"]
    assert not any(u["Role"] == 17 for u in cancel["People"])

    # Use the mouse on the power tab, then the roster's first portrait.
    full, trace = play("clash", FRAMES, KEYS, MOUSE)
    knight = phantom(full)
    assert "pouvoir 3 2014 t=9672" in trace and "panneau Info" in trace
    assert full["End"] == 1 and full["Well"] == 300 and full["HumanLost"] == 31
    assert full["HeroDead"] and full["ZeldaDead"]
    finish = re.findall(r"Phantom #(\d+) vs (Hero|Zelda) #\d+ hit=\d+ hp=0 t=(\d+)", trace)
    assert [u for _, u, _ in finish] == ["Hero", "Zelda"] and all(int(i) == knight["Id"] for i, _, _ in finish)
    assert 0 < full["Time"] - knight["Born"] < 300 and full["Casts"] == 1

    # Play the same orders to a point between strikes. Save with K, then
    # cold-start from the actual save. No simulation or save edits.
    early = [int(f) for f in FRAMES.split(";") if int(f) <= 611]
    mid, trace = play("cast", captures(early, [618, 622, 629, 634]),
                      KEYS.split("1310-")[0] + "620-625:K", MOUSE.split(";803-")[0])
    saved = phantom(mid)
    assert mid["End"] == 0 and mid["Time"] < int(finish[0][2])
    assert mid["Gold"] == initial["Gold"] - 25 and saved["Born"] == knight["Born"]
    assert saved.get("Combo", 0) in (1, 2) and saved["Id"] == knight["Id"]
    resumed, trace = play("continue", "128;193;236;240;251;265;276;284;326;398;487;594;704;814;980;1210",
                          "236-241:End;980-985:K", "270-275:555,502:L", prefix + "_cast")
    assert "panneau Info" in trace and "pouvoir 3" not in trace
    assert resumed == full, [key for key in full if full[key] != resumed.get(key)]
    result = dict(packageSHA256=digest, chargeRestored=True, activeSaveIdentical=True,
                  midCombo=saved["Combo"], timeSaved=mid["Time"], born=knight["Born"],
                  finishingBlows={u: int(t) for _, u, t in finish}, hp=knight["Hp"],
                  well=full["Well"], invaders=full["HumanLost"], won=full["Time"])
    print(result)
    (RUNS / (prefix + "_phantom.json")).write_text(json.dumps(result, indent=2) + "\n")


if __name__ == "__main__":
    args = ArgumentParser(description=__doc__)
    args.add_argument("prefix")
    args.add_argument("--pack", type=Path, default=ROOT / "dist/Dungeon-Master-1.3.0.tfmod")
    opt = args.parse_args()
    verify_run(opt.prefix, opt.pack.resolve())
