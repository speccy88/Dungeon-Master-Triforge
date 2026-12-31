"""Play both Hyrule maps with Triforge inputs in disposable profiles.

Every journey uses one continuous save file. We send actions to the same HUD
as a player. The headless run supplies only orders and expected end results.
No mod command to set a balance, unlock a stage or create a unit is involved.
"""
import argparse
from hashlib import sha256
from itertools import groupby
import json
from pathlib import Path
import subprocess as sp

from campaign import Play
from interface import inputs, log
from native import ROOT, RUNS, run
from verify_game import assert_colony, verify

PINS = [(206, 163), (221, 358), (165, 530), (417, 571), (651, 545),
        (712, 315), (692, 222), (612, 145), (442, 334)]
KEYS = dict(Dig="1", Treasury="2", Dorm="3", Coop="4", Yard="5", Forge="6",
            Archive="7", Bridge="8")
DEVICES = ("Wall", "Door", "Spikes", "Turret", "Seal", "Fix")


def orders(path):
    if not path:
        result = sp.run(["dotnet", "run", "-c", "Release", "--project", str(ROOT / "QA"),
                         "--", "hyrule", "--orders"], cwd=ROOT, capture_output=True, text=True)
        assert result.returncode == 0, result.stderr or result.stdout[-800:]
        lines = result.stdout.splitlines()
    else:
        lines = path.read_text().splitlines()
    route = [json.loads(line[5:]) for line in lines if line.startswith("PLAY ")]
    assert len(route) == 18 and len({r["id"] for r in route}) == 18
    return route


class Trip(Play):
    def __init__(self, level):
        super().__init__()
        self.level = level
        self.facing = 0
        self.build = None
        self.frames = {}

    def mark(self, key, offset=0):
        self.frames[key] = self.f + offset
        self.snapshot(offset)

    def enter(self, first):
        self.f = 229
        self.mark("previous")
        self.f += 12
        if first:
            # Visit a locked pin and attempt entry first. The board stays open.
            self.click(*PINS[1], show=True)
            self.click(1018, 481, show=True)
            self.key("Y")
            self.click(*PINS[0], show=True)
            self.click(1018, 481, show=True)
            self.key("Y")
        elif self.level["dark"]:
            # Take the current fortress through the mirror, including after
            # Castle, where Continue can also propose a Dark World site.
            if self.level["index"] % 2:
                self.key("Y")
            else:
                self.click(616, 493, show=True)
        else:
            self.click(786, 542, show=True)
        self.click(*PINS[self.level["index"]], show=True)
        self.f += 28
        self.mouse.append(f"{self.f-2}:1018,481")
        self.mark("board")
        self.f += 6
        # Freeze before the first 10 Hz simulation step.
        self.mouse.append(f"{self.f}-{self.f+1}:1018,481:L")
        self.mark("opening", 2)
        self.f += 4
        self.click(1134, 22, show=True)
        self.key("T")
        self.click(846, 598, show=True)
        self.mark("plans", 1)
        self.f += 5
        for c in self.level["commands"]:
            if "starter" in c:
                self.click(993, 194 + 90 * c["starter"], show=True)
        self.click(1090, 64, show=True)

    def construction(self, c):
        x, y, u, v, tool = (c[k] for k in ("x", "y", "u", "v", "tool"))
        if tool in DEVICES:
            if tool == "Turret" and self.facing != c["facing"]:
                self.mouse.append(f"{self.f}:640,360")
                self.snapshot(1)
                self.f += 5
                while self.facing != c["facing"]:
                    self.key("O")
                    self.facing = (self.facing + 1) % 4
            if self.build != tool:
                self.key("F")
                i = DEVICES.index(tool)
                self.click(394 + i % 2 * 345, 220 + i // 2 * 67, show=True)
        elif self.build != tool:
            self.key(KEYS[tool])
        self.build = tool
        if y < -2:
            # Reveal the northern seams below both the planning bar and alerts.
            self.mouse.extend([f"{self.f}-{self.f+2}:614,230:R",
                               f"{self.f+3}-{self.f+6}:614,422:R"])
            self.snapshot(4, 8)
            self.f += 12
            self.grid(x, y + 12)
            self.key("Home")
        elif (x, y) == (u, v):
            self.grid(x, y)
        else:
            self.grid(x, y, u, v)

    def siege(self):
        for tick, actions in groupby(self.level["commands"], lambda c: c["at"]):
            if tick:
                self.plan(tick // 10)
            # Keep the well exactly at the center of the screen when zooming.
            if tick == 0 or tick >= 1700 or (self.level['dark'] and tick == 550):
                while self.zoom > 1:
                    self.wheel(-1)
            for c in actions:
                if "tool" in c:
                    self.construction(c)
            if tick == 0 or tick == 3000 or (self.level['dark'] and tick == 550):
                while self.zoom < 3:
                    self.wheel(1)
            if tick == 550:
                self.key("0")
                self.mark("routes")
                self.f += 4
                self.key("0")
            self.resume(tick // 10)
            self.mark(f"t{tick}", 9)
            if tick == 0:
                self.mark("firstDelivery", 1100)
            if tick == 1300:
                self.mark("colony", 490)
        self.f = self.start + self.level["expected"]["Time"] * 3
        self.mark("battle", -240)
        self.mark("end", 2800)

    def drive(self, label, prior, pack):
        self.enter(prior is None)
        self.siege()
        out = run(label, pack=pack, previous=prior, title=True, extra=["--DM_DIRECT=1", "--DM_PERF=1"],
                  shots=";".join(map(str, sorted(self.shots))), mouse=";".join(self.mouse),
                  keys=";".join(self.keys), timeout=280, keep_frames=self.frames.values())
        (out / "frames.json").write_text(json.dumps(self.frames, indent=2))
        saved = inputs(label)
        trace = log(label)
        level, key = self.level, self.level["key"]
        assert "0 substitutions." in trace and "commande miroir = Y" in trace
        assert saved["realm"] == level["id"] and key in saved
        if prior:
            before = inputs(prior)
            for k in before:
                if k.startswith("hyrule_") and not k.startswith(key):
                    assert saved[k] == before[k], (label, k)
        else:
            assert "carte Kakariko · fermé" in trace and "carte Skull · fermé" in trace
            assert "hyrule_kakariko" not in saved and "hyrule_skull" not in saved
        s = saved[key]
        assert_colony(s)
        delta = {k: (value, s[k]) for k, value in level["expected"].items() if value != s[k]}
        print(label, "end", s["End"], "well", s["Well"], "differences", delta, flush=True)
        assert not delta, (label, delta)
        assert s["End"] == 1 and saved[key + "_best"] >= 1
        assert s["Seals"] == level["index"]
        if level["dark"]:
            assert s["RestoredTiles"] > 0 and s["MirrorVeins"]
        else:
            assert len(saved[key + "_imprint"]) == 4096
        return dict(level=level["name"], stars=saved[key + "_best"], seals=s["Seals"], restored=s["RestoredTiles"],
                    saveBytes=(out / "profile/saves/mods/ValboisDungeon/file1.json").stat().st_size,
                    **level["expected"])


def epilogue(prefix, pack):
    """Use the ninth seal in a new siege. The completed run remains in its own folder."""
    prior, label = prefix + "_18", prefix + "_replay"
    before = inputs(prior)
    key = "hyrule_pyramid"
    assert before[key]["End"] == 1 and before[key]["Seals"] == 8
    run(label, pack=pack, previous=prior, title=True, extra=["--DM_DIRECT=1"],
        shots="64;229;251;271;307;355;394;415;433;472;525;557;571;600;621;647;692;747;774;953;1221",
        mouse="239:788,539;248-253:788,539:L;302:641,47;304-308:641,47:L;"
              "387:438,332;390-393:438,332:L;410:1136,48;413-417:1136,48:L;454:552,478;"
              "546:1134,44;553-558:1134,44:L;589:1012,476;597-604:1012,476:L;"
              "640:508,542;644-649:508,542:L;675:640,360")
    after = inputs(label)
    fresh = after[key]
    assert after["realm"] == before["realm"] and not after["campaignBoard"]
    assert fresh["End"] == 0 and fresh["Seals"] == 9 and fresh["Well"] == 345
    assert fresh["RestoredTiles"] == before[key]["RestoredTiles"] > 0
    for k, state in before.items():
        if k.endswith(("_best", "_imprint")) or (k != key and isinstance(state, dict) and "Grid" in state):
            assert after[k] == state, k
    assert_colony(fresh)
    print(label, "seals", fresh["Seals"], "new well", fresh["Well"], flush=True)
    return dict(seals=fresh["Seals"], newWell=fresh["Well"], inherited=fresh["RestoredTiles"])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("prefix")
    parser.add_argument("--pack", type=Path, default=ROOT / "dist/Dungeon-Master-1.3.0.tfmod")
    parser.add_argument("--orders", type=Path, help="Optional saved output of Checks hyrule --orders")
    parser.add_argument("--start", type=int, default=1)
    parser.add_argument("--through", type=int, default=18)
    args = parser.parse_args()
    archive = args.pack.resolve()
    verify(archive)
    route = orders(args.orders)
    assert 1 <= args.start <= args.through <= len(route)
    report = RUNS / f"{args.prefix}_worlds.json"
    package = sha256(archive.read_bytes()).hexdigest()
    if args.start > 1:
        data = json.loads(report.read_text())
        assert data["packageSHA256"] == package and len(data["levels"]) == args.start - 1
    else:
        data = dict(packageSHA256=package, levels=[])
    for i in range(args.start - 1, args.through):
        label = f"{args.prefix}_{i+1:02}"
        previous = f"{args.prefix}_{i:02}" if i else None
        result = Trip(route[i]).drive(label, previous, archive)
        data["levels"].append(result)
        report.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n")
    if args.through == len(route):
        data["replay"] = epilogue(args.prefix, archive)
        report.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n")


if __name__ == "__main__":
    main()
