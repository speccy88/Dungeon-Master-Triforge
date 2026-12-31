"""Build the optional Mac practice session from a new, scripted Valbois battle."""
from argparse import ArgumentParser
import json
from pathlib import Path
import shutil

from native import ROOT, RUNS, run
from interface import inputs, log
from verify_game import verify, assert_colony


def build(prefix, pack):
    verify(pack)
    folder = ROOT / "dist/1.3.0"
    trial = folder / "Practice"
    name = prefix + "_prepare"
    prior = prefix + "_break"
    assert (RUNS / prior / "profile/Mods" / pack.name).read_bytes() == pack.read_bytes()
    if not (RUNS / name).exists():
        run(name, pack=pack, title=True, previous=prior, extra=["--DM_DIRECT=1"],
            shots="213;216;222;260;294;296;306;319;331;342;355;365;402",
            keys="215-220:Home;295-299:Space;318-323:End;354-358:K",
            mouse="260:700,536;335:544,312")
    assert "outil Phantom" in log(name) and "0 substitutions." in log(name)
    assert (RUNS / name / "profile/Mods" / pack.name).read_bytes() == pack.read_bytes()
    data = inputs(name)
    # Export only Valbois from the scripted QA run, and start at normal speed.
    # Never copy a player profile, engine slot, system settings or other colony.
    wanted = ("dungeonMaster", "realm", "colonie", "status", "campaignBoard", "language", "phase",
              "pause", "outil", "curseur", "cadrage", "vitesse")
    seed = {key: data[key] for key in wanted}
    seed["vitesse"] = 1
    s = seed["colonie"]
    assert_colony(s)
    assert s["Time"] == 9672 and s["Wave"] == 4 and s["HumanLost"] == 22 and s["Money"] == 32
    assert seed["pause"] and seed["outil"] == 22 and seed["curseur"] == 2014 and not s["PhantomCalled"]
    blob = json.dumps(seed, separators=(",", ":"), ensure_ascii=False) + "\n"
    assert all(item not in blob for item in ("/Users/", "/Volumes/", ".triforge", "LauncherData/"))
    trial.mkdir(exist_ok=True, parents=True)
    (trial / "Valbois.json").write_text(blob)
    command = "Try Phantom Knight.command"
    shutil.copy(ROOT / "scripts" / command, folder / command)
    shutil.copyfile(ROOT / "scripts/phantom_trial.py", trial / "phantom_trial.py")
    print(command, "with a fresh wave-four checkpoint,", len(blob.encode()), "bytes")


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("prefix")
    parser.add_argument("--pack", type=Path, default=ROOT / "dist/Dungeon-Master-1.3.0.tfmod")
    args = parser.parse_args()
    build(args.prefix, args.pack.resolve())
