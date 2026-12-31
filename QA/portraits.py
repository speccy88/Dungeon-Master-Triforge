"""Open the illustrated bestiary through gameplay and check the art actually drawn."""
import argparse
from functools import lru_cache
from hashlib import sha256
import json
from pathlib import Path
import re
import subprocess
from zipfile import ZipFile

from atlas import COLONY, SURFACE, PHANTOM, ROLES, cell, dimensions
from interface import inputs, log
from native import ROOT, RUNS, run
from verify_game import verify


@lru_cache(maxsize=5)
def pixels(path):
    """Read the native RGB values. Never write or alter a capture."""
    w, h = dimensions(path)
    rgb = subprocess.check_output(["magick", path, "-alpha", "off", "-depth", "8", "rgb:-"])
    assert len(rgb) == w * h * 3
    return rgb, w, h


def compare(shot, index, box, anchor=.5, label=False):
    # The readback is sampled away from the metal rim, lettering and HP strip.
    # Sample both the face and the outer corners to detect a small centered sprite.
    raw, stride, height = pixels(shot)
    sheet, x, y, side = cell(index)
    src, width, _ = pixels(sheet)
    left, top, w, h = box
    assert 0 <= left < left+w <= stride and 0 <= top < top+h <= height
    cw, ch = min(side, round(side*w/h)), min(side, round(side*h/w))
    x += (side-cw)//2
    y += round((side-ch)*anchor)
    total = n = 0
    for iy in range(3, int(h * .66) if label else h-3, max(1, h//39)):
        for ix in range(3, w-3, max(1, w//39)):
            a = ((top + iy)*stride + left + ix)*3
            b = ((y+int((iy+.5)*ch/h))*width + x+int((ix+.5)*cw/w))*3
            total += sum(abs(raw[a+k]-src[b+k]) for k in range(3))
            n += 3
    error = round(total / n, 3)
    assert n > 500 and error < 11, (shot, index, box, error)
    return error


class Show:
    def __init__(self, width, height, inset=(0, 0)):
        self.resolution = f"{width}x{height}"
        self.inset = inset
        width, height = width - 2*inset[0], height - 2*inset[1]
        self.aspect = "16:9" if any(inset) else "auto"
        self.area = f"{inset[0]},{inset[1]},{width},{height}"
        self.scale = min(width / 1160, height / 720)
        self.w, self.h = width / self.scale, height / self.scale
        self.mouse, self.pad, self.keys = [], ["0:0-3000:"], []
        self.frames, self.shots = {}, {201, 219, 236}
        self.f = 242

    def box(self, x, y, w, h):
        l, t, r, b = (round(v * self.scale) for v in (x, y, x+w, y+h))
        return l+self.inset[0], t+self.inset[1], r-l, b-t

    def step(self, name, x, y=None, button="L"):
        f = self.f
        if y is None:
            if x.startswith("*"):
                self.pad.append(f"0:{f}-{f+4}:{x[1:]}")
            else:
                self.keys.append(f"{f}-{f+4}:{x}")
        else:
            px, py = round(self.scale*x)+self.inset[0], round(self.scale*y)+self.inset[1]
            self.mouse.append(f"{f}-{f+3}:{px},{py}:{button}" if button else f"{f}:{px},{py}")
        self.shots.update((f+1, f+7, f+13))
        self.frames[name] = f+13
        self.f += 18

    def play(self, label, prior, pack, lang, complete):
        dx, dy = (self.w-1280)/2, (self.h-720)/2
        self.step("home", "Home")
        if lang == "fr":
            self.step("language", self.w-72, self.h-124)
        self.step("tab", 171 + .9*(self.w-671), self.h-124)
        self.step("roster", self.w-478, self.h-185, "")
        self.step("next", self.w-476, self.h-31)
        self.step("previous", self.w-505, self.h-31)
        self.step("book", self.w-492, self.h-74)
        inspect = (20, *range(20)) if complete else (20, 7, 11, 18, 19)
        self.step("card20", 310+dx, 604+dy)
        for i in inspect[1:]:
            self.step(f"card{i}", 219+dx+i%4*110, 140+dy+i//4*94)
        for key in ("Right", "Down", "Up", "Left"):
            self.step(key, "*DPad" + key)
        self.step("back", "*A")
        pitch = (self.w-695) / max(6, int((self.w-695)/94))
        self.step("imp", 171+pitch*1.5, self.h-53)
        self.step("impBook", 858+dx, 174+dy)
        self.step("returnImp", 1078+dx, 53+dy)
        self.step("close", 994+dx, 175+dy)
        self.step("well", self.w-52, self.h-54)
        self.step("wellBook", 855+dx, 102+dy)
        self.step("returnWell", 1078+dx, 53+dy)
        self.step("closeWell", 993+dx, 103+dy)
        self.step("war", self.w-276, self.h-124)
        self.step("enemy", 721+dx, 174+dy)
        self.step("returnWar", 1077+dx, 52+dy)
        self.step("leave", 1050+dx, 71+dy)
        out = run(label, title=True, extra=["--DM_DIRECT=1"], previous=prior, pack=pack,
                  shots=";".join(map(str, sorted(self.shots))), mouse=";".join(self.mouse),
                  keys=";".join(self.keys), pad=";".join(self.pad), resolution=self.resolution,
                  timeout=240, keep_frames=self.frames.values(), aspect=self.aspect)
        (out/"frames.json").write_text(json.dumps(self.frames, indent=2))
        trace = log(label)
        assert f"HUD {self.resolution} play={self.area}" in trace
        seen = re.findall(r"portrait (\d+) (\w+)", trace)
        assert seen == [(str(i), ROLES[i]) for i in (*inspect, 16, 20, 16, 19)], seen
        assert "ordre " not in trace and "0 substitutions." in trace
        assert inputs(label).get("language") == lang
        panels = re.findall(r"panneau (\w+)", trace)
        assert panels == ["Bestiary", "None", "Info", "Bestiary", "Info", "None", "Well", "Bestiary",
                          "Well", "None", "War", "Bestiary", "War", "None"], panels

        def frame(key):
            return out/f"shot_{self.frames[key]}.png"

        hero = self.box(692+dx, 139+dy, 352, 352)
        errors = [compare(frame(f"card{i}"), i, hero) for i in inspect]
        errors.extend(compare(frame(key), i, hero)
                      for key, i in [("Right",16), ("Down",20), ("impBook",1), ("enemy",18)])
        errors.extend(compare(frame(key), 1, self.box(251+dx, 229.5+dy, 288, 288))
                      for key in ("imp", "returnImp"))
        for i, (face, anchor) in enumerate([(0,1), (1,1), (2,1), (3,.22), (6,.5), (5,.75)]):
            box = self.box(174+i*pitch, self.h-91, pitch-10, 73)
            for key in ("roster", "previous"):
                errors.append(compare(frame(key), face, box, anchor, True))
        for i in range(20):
            box = self.box(167+dx+i%4*110, 96+dy+i//4*94, 104, 88)
            anchor = {0: 1, 1: 1, 2: 1, 3: .22, 4: .75, 5: .75, 7: .22, 8: .22, 9: .75, 10: 0, 11: .22}.get(i, .5)
            errors.append(compare(frame("book"), i, box, anchor, label=True))
        errors.append(compare(frame("book"), 20, self.box(170+dx,571+dy,68,68), .32))
        return dict(resolution=self.resolution, aspect=self.aspect, language=lang, selected=len(inspect),
                    imageChecks=len(errors), worstMeanChannelError=max(errors))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("prefix")
    parser.add_argument("--pack", type=Path, default=ROOT/"dist/Dungeon-Master-1.3.0.tfmod")
    args = parser.parse_args()
    package = args.pack.resolve()
    verify(package)
    prior = args.prefix + "_break"
    with ZipFile(package) as z:
        for sheet in (COLONY, SURFACE, PHANTOM):
            assert z.read("Content/" + sheet.name) == sheet.read_bytes()
    summary = dict(packageSHA256=sha256(package.read_bytes()).hexdigest(), displays=[])
    for size, lang, complete in [((1280,720), "en", True), ((960,540), "fr", False),
                                 ((1440,900), "en", False), ((1680,720), "en", False),
                                 ((1680,720,(200,0)), "en", False), ((1440,900,(0,45)), "fr", False)]:
        test = Show(*size)
        label = args.prefix + "_art" + str(size[0]) + ("fixed" if any(test.inset) else "")
        results = test.play(label, prior, package, lang, complete)
        summary["displays"].append(results)
        print(results, flush=True)
    (RUNS/(args.prefix+"_portraits.json")).write_text(json.dumps(summary, indent=2) + "\n")
