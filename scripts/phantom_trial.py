"""One-battle practice launcher. All engine writes go to a temporary profile."""
from argparse import ArgumentParser
import json
from pathlib import Path
import runpy
import shutil
import subprocess
import sys
from tempfile import TemporaryDirectory


def play(test):
    root = Path(__file__).resolve().parent
    app = root.parent / "Dungeon Master.app"
    resources = app / "Contents/Resources"
    subprocess.run(["/usr/bin/codesign", "--verify", "--strict", app], check=True)
    profile = runpy.run_path(str(resources / "scripts/profile.py"))
    package = resources / "dist" / profile["PACKAGE"]
    profile["verify"](package)
    source = profile["assets"]()
    require = profile["require"]
    data = json.loads((root / "Valbois.json").read_bytes())
    colony = data["colonie"]
    require(data["pause"] and data["outil"] == 22 and data["curseur"] == 2014 and data["realm"] == 0
            and colony["Time"] == 9672 and colony["Wave"] == 4 and not colony["PhantomCalled"]
            and colony["Money"] == 32, "Missing Phantom Knight practice scenario.")
    print("Preparing a temporary battle. Close the game to discard practice progress.", flush=True)
    with TemporaryDirectory(prefix="Dungeon-Master-Practice-") as temp:
        pf = Path(temp)
        (pf / "Mods").mkdir()
        screens = pf / "frames"
        screens.mkdir()
        shutil.copyfile(package, pf / "Mods" / package.name)
        shutil.copyfile(resources / "scripts/settings.json", pf / "settings.json")
        engine = profile["args"](pf, source)

        def launch(*options, timeout=None):
            subprocess.run(engine + list(options), cwd=pf, check=True, timeout=timeout)

        launch("--install-mods", timeout=90)
        # On first boot Triforge creates its own slot and resets that slot's
        # mod file. Create it locally before adding our mod-only scenario.
        launch("--DM_DIRECT=1", "--TF_FAST=1", "--TF_NOAUDIO=1",
               f"--TF_SHOT=-1,232,{screens}", timeout=120)
        save = pf / "saves/mods" / profile["ID"] / "file1.json"
        require(json.loads(save.read_bytes()).get("dungeonMaster") == 1,
                "Triforge did not create its practice slot.")
        profile["write_json"](save, data)
        print("Click the free tile two squares left and one up "
              "from the well. Press Space. After eight seconds, click Locate on his power card, then Locate again.", flush=True)
        if not test:
            launch("--DM_DIRECT=1")
            return
        launch("--DM_DIRECT=1", "--DM_LOG=1", "--TF_FAST=1", "--TF_NOAUDIO=1",
               "--TF_MOUSE=225:544,312;254-259:544,312:L;310:648,580;801-805:695,656:L;"
               "841-846:627,505:L;860:849,490",
               "--TF_KEYS=283-289:Space;2073-2077:K",
               f"--TF_SHOT=-1,224;243;255;263;285;298;359;688;803;819;843;853;908;1050;1160;"
               f"1391;1480;1620;1835;1940;2074;2120,{screens}", timeout=180)
        trace = (pf / "Mods/mods.log").read_text()
        require("0 substitutions." in trace and "pouvoir 3 2014 t=9672" in trace
                and "panneau Info" in trace and "panneau None" in trace, "Unable to summon and locate the knight.")
        final = json.loads(save.read_bytes())["colonie"]
        print("Practice state", {k: final[k] for k in ("Time", "Well", "End", "HumanLost", "Casts")},
              [(u["Hp"], u["Born"]) for u in final["People"] if u["Role"] == 17])
        require(final["Time"] == 9931 and final["End"] == 1 and final["Well"] == 300
                and final["PhantomCalled"] and final["Casts"] == 1
                and final["HeroDead"] and final["ZeldaDead"] and final["HumanLost"] == 31
                and any(u["Role"] == 17 and u["Hp"] == 127 for u in final["People"]),
                "Unexpected practice battle result.")
        print("Practice passed. One summon, 31 invaders defeated, well 300/300, knight 127/260.")
    require(not pf.exists(), "The temporary profile was left in place.")


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("--smoke", action="store_true", help="Play the battle using Triforge's test inputs.")
    args = parser.parse_args()
    try:
        play(args.smoke)
    except (OSError, ValueError, KeyError, RuntimeError, subprocess.SubprocessError) as error:
        print("Dungeon Master practice failed.", error, file=sys.stderr)
        sys.exit(1)
