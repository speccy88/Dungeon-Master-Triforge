"""Contrôles reproductibles dans la fenêtre native 1280 × 720."""

from campaign import Play, state
from native import RUNS
import argparse
import json
import re


def log(name):
    return (RUNS / name / "profile/Mods/mods.log").read_text()


def inputs(name):
    return json.loads((RUNS / name / "profile/saves/mods/ValboisDungeon/file1.json").read_text())


def corners(name, pack):
    p = Play()
    p.snapshot(0)
    p.f += 15
    p.key("I")
    expected = []
    for zoom in [3, 2]:
        if zoom == 2:
            p.wheel(-1)
        for x, y in [(0, 0), (63, 0), (63, 63), (0, 63), (32, 32)]:
            offset = {0: -44, 63: 44, 32: 1}
            p.click(83 + offset[x], 641 + offset[y], show=True)
            # Au zoom normal la zone du terrain mesure 426 × 240 pixels logiques.
            left, right, top, bottom = (292, 988, 168, 516) if zoom == 3 else (284, 996, 160, 524)
            sx = {0: left, 63: right, 32: 640}[x]
            sy = {0: top, 63: bottom, 32: 360}[y]
            p.click(sx, sy, show=True)
            p.mouse.append(f"{p.f}-{p.f+1}:340,371:R")
            p.snapshot(6)
            p.f += 10
            expected.append(f"{x},{y} zoom={zoom}")
    p.play(name, pack=pack)
    seen = re.findall(r"inspection (\d+,\d+ zoom=\d+)", log(name))
    assert seen == expected, (seen, expected)
    assert "ordre " not in log(name) and state(name)["Extracted"] == 0


def mouse(name, pack):
    p = Play()
    p.snapshot(0)
    p.f += 15
    # Une pression à l'extérieur, une fin de glissement sur la barre et un clic droit.
    p.mouse.extend(
        [
            "261-268:-19,264:L",
            "285-301:832,264:L",
            "302-310:831,676:L",
            "328-344:832,264:L",
            "345-347:832,264:LR",
            "348-355:832,264:R",
        ]
    )
    p.shots.update([271, 290, 304, 319, 335, 346, 357, 370])
    p.f = 384
    p.key("1")
    p.click(350, 598, show=True)
    p.click(334, 667, show=True)
    p.grid(10, 17, 13, 19, True)
    p.key("B")
    p.grid(11, 17, 12, 17, True)
    p.key("1")
    p.grid(20, 14, 21, 13, True)
    p.key("U")
    p.grid(20, 14, show=True)
    p.key("B")
    p.grid(21, 13, 21, 14, True)
    p.shots.add(795)
    p.play(name, pack=pack)
    report = log(name)
    assert len(re.findall("ordre Dorm ", report)) == 12
    assert len(re.findall("ordre Cancel ", report)) == 4
    assert len(re.findall("ordre Dig ", report)) == 4, report[-1500:]
    assert "ordre Priority 36,30" in report


def pad(name, pack):
    p = Play()
    p.mouse = ["227:832,264"]
    p.pad = ["0:0-1120:"]

    def press(a, b, btn):
        p.pad.append(f"0:{a}-{b}:{btn}")
        p.shots.add(b + 6)

    for a, b, btn in [
        (260, 265, "Start"),
        (295, 306, "B"),
        (307, 312, "B+DPadRight"),
        (313, 322, "B"),
        (323, 328, "B+DPadUp"),
        (329, 333, "B"),
        (372, 377, "RightShoulder"),
        (390, 395, "RightShoulder"),
        (413, 418, "Y"),
        (444, 449, "DPadDown"),
        (467, 472, "A"),
        (495, 500, "LeftShoulder"),
        (518, 522, "LeftShoulder"),
        (540, 545, "X"),
        (565, 569, "B"),
        (590, 596, "X"),
        (618, 623, "DPadRight"),
        (641, 646, "B"),
        (663, 668, "Back"),
        (682, 687, "Start"),
        (708, 748, "DPadRight"),
        (792, 802, "B"),
        (803, 809, "B+A"),
        (821, 825, "X"),
        (839, 843, "DPadDown"),
        (861, 865, "DPadDown"),
        (881, 885, "B"),
        (901, 905, "DPadDown"),
        (921, 925, "B"),
        (945, 950, "Y"),
        (966, 972, "A"),
    ]:
        press(a, b, btn)
    p.shots.update([238, 327, 535, 751, 799, 1040])
    p.play(name, pack=pack, live=True)
    report = log(name)
    data = inputs(name)
    assert report.count("ordre Dig ") == 4
    assert "panneau Rooms" in report and "panneau Well" in report and "panneau None" in report
    assert "zoom 4x" in report and "zoom 3x" in report
    assert data["pause"] is False and data["vitesse"] == 2 and data["outil"] == 2
    assert data["cadrage"][0] > 51 and data["colonie"]["Time"] < 150


def gallery(name, pack):
    p = Play()
    p.snapshot(0)
    p.f += 15
    p.key("G")
    p.key("J")
    p.f += 107
    p.snapshot(0)
    p.key("J")
    p.key("G")
    p.key("H")
    p.f += 20
    p.key("H")
    p.shots.add(600)
    p.play(name, pack=pack)
    assert "0 substitutions" in log(name)
    assert state(name)["Time"] < 60


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("name")
    ap.add_argument("--pack")
    ap.add_argument("--case", choices=["corners", "mouse", "pad", "gallery"])
    args = ap.parse_args()
    for test in [corners, mouse, pad, gallery]:
        if not args.case or args.case == test.__name__:
            test(args.name + "_" + test.__name__, args.pack)
            print("OK", test.__name__)
