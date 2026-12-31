"""Full siege using Triforge's normal mouse and keyboard test inputs. No state edits."""

import argparse
import json
import re
from native import run, RUNS


def state(name):
    return json.loads((RUNS / name / "profile/saves/mods/ValboisDungeon/file1.json").read_text())[
        "colonie"
    ]


class Play:
    def __init__(self):
        self.shots = set()
        self.keys = []
        self.mouse = []
        self.pad = []
        self.f = 237
        self.start = 0
        self.zoom = 3

    def snapshot(self, *offsets):
        self.shots.update(self.f + i for i in offsets)

    def key(self, key):
        self.keys.append(f"{self.f}-{self.f+4}:{key}")
        self.snapshot(1, 7)
        self.f += 11

    def click(self, x, y, x2=None, y2=None, show=False):
        self.mouse.append(f"{self.f}-{self.f+2}:{x},{y}:L")
        if x2 is not None:
            self.mouse.append(f"{self.f+3}-{self.f+6}:{x2},{y2}:L")
        if show:
            self.snapshot(5, 8)
        self.f += 10

    def grid(self, x, y, x2=None, y2=None, show=False):
        def tile(x, y):
            return 640 + (x - 16) * 16 * self.zoom, 360 + (y - 16) * 16 * self.zoom

        self.click(*tile(x, y), *(tile(x2, y2) if x2 is not None else ()), show=show)

    def wheel(self, step):
        self.mouse.append(f"{self.f}:640,360:W{step}")
        self.mouse.append(f"{self.f+1}:640,360")
        self.snapshot(3)
        self.f += 6
        self.zoom += step

    def device(self, i, *pos):
        self.key("F")
        self.click(394 + i % 2 * 345, 220 + i // 2 * 67, show=True)
        self.grid(*pos)

    def plan(self, second):
        if second:
            self.f = self.start + second * 30
            self.snapshot(-4)
        else:
            self.snapshot(-4)
        self.click(1134, 22, show=True)

    def resume(self, second):
        self.mouse.append(f"{self.f-1}:594,593")
        self.start = self.f - second * 30
        self.click(1134, 22, show=True)
        self.mouse.append(f"{self.f+2}:652,566")

    def campaign(self):
        self.plan(0)
        self.key("T")
        self.key("3")
        self.grid(10, 17, 13, 19, True)
        self.key("4")
        self.grid(19, 17, 22, 18)
        self.key("5")
        self.grid(12, 13, 13, 14)
        self.key("1")
        self.grid(20, 13, 21, 14)
        self.resume(0)
        self.shots.update(self.start + s * 30 for s in (6, 12, 16, 20, 26, 30))
        self.plan(55)
        self.key("1")
        self.grid(8, 17, 9, 19)
        self.grid(6, 11, 7, 13)
        self.grid(22, 13)
        self.grid(11, 12)
        self.resume(55)
        self.plan(85)
        self.key("6")
        self.grid(14, 18, 15, 19)
        self.resume(85)
        self.plan(135)
        self.key("7")
        self.grid(16, 18, 17, 19)
        self.resume(135)
        self.plan(170)
        self.key("1")
        self.grid(22, 20)
        self.key("2")
        self.grid(9, 16, 10, 16)
        self.grid(9, 13)
        self.grid(8, 14)
        self.key("3")
        self.grid(11, 15, 13, 16)
        self.grid(12, 20, 13, 20)
        self.key("5")
        self.grid(19, 15, 20, 16)
        self.key("4")
        self.grid(19, 19, 22, 19)
        self.resume(170)
        self.plan(205)
        self.device(2, 6, 14)
        self.device(1, 7, 14)
        self.device(3, 8, 15)
        self.key("1")
        self.wheel(-1)
        self.grid(18, 22, 20, 22)
        self.grid(19, 10, 20, 11)
        self.grid(21, 12, 22, 12)
        self.wheel(1)
        self.resume(205)
        self.shots.update(self.start + s * 30 for s in (230, 243, 248, 252, 260))
        self.plan(315)
        self.wheel(-1)
        self.device(2, 16, 10)
        self.device(1, 16, 11)
        self.device(3, 16, 12)
        self.key("1")
        self.wheel(-1)
        self.grid(19, 23, 20, 24, True)
        self.grid(23, 21, 24, 22, True)
        self.wheel(1)
        self.key("Home")
        self.resume(315)
        self.plan(390)
        self.device(4, 8, 13)
        self.wheel(1)
        self.resume(390)
        self.shots.update(
            self.start + s * 30
            for s in (
                435,
                490,
                500,
                525,
                690,
                721,
                725,
                730,
                735,
                742,
                760,
                920,
                960,
                964,
                968,
                972,
                976,
                980,
                984,
                988,
                992,
                1000,
                1025,
                1100,
            )
        )

    def play(self, name, pack=None, previous=None, end=None, live=False, extra=()):
        if end:
            self.shots = {s for s in self.shots if s < end}
            self.shots.add(end)
            self.keys = [k for k in self.keys if int(k.split("-")[0]) <= end]
            self.mouse = [k for k in self.mouse if int(re.split(r"[:-]", k)[0]) <= end]
        run(
            name,
            shots=";".join(map(str, sorted(self.shots))),
            keys=";".join(self.keys),
            mouse=";".join(self.mouse),
            pad=";".join(self.pad),
            previous=previous,
            pack=pack,
            title=True,
            opening="valbois",
            extra=["--DM_DIRECT=1", *extra],
            timeout=180,
            live=live,
        )
        s = state(name)
        print(
            name,
            "time",
            s["Time"],
            "result",
            s["End"],
            "well",
            s["Well"],
            "lost",
            s["FriendlyLost"],
            s["HumanLost"],
            "workers & fighters",
            len(s["People"]),
            "gold",
            s["Gold"],
            "committed",
            s["Reserved"],
            "extracted",
            s["Extracted"],
            "deposited",
            s["Deposited"],
            "carried",
            s["Transit"],
            "meals",
            s["Meals"],
            "crates",
            s["Manufactured"],
        )
        return s


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("name")
    p.add_argument("--pack")
    p.add_argument("--end", type=int)
    args = p.parse_args()
    test = Play()
    test.campaign()
    print("base", test.start, flush=True)
    s = test.play(**vars(args))
    if not args.end:
        assert (
            s["End"] == 1
            and s["HeroArrived"]
            and s["HeroDead"]
            and s["HumanLost"] == 31
            and not s["WaveOn"]
        )
