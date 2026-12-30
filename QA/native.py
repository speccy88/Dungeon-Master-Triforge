"""Lance le moteur ARM64 avec ses périphériques de test, dans un profil jetable."""

from pathlib import Path
import argparse
import subprocess as sp
import time
import json
import os
import re
import shutil

ROOT = Path(__file__).resolve().parents[1]
BASE = ROOT / ".triforge"
GAME = BASE / "Game"
RUNS = BASE / "runs"


def run(
    name,
    shots="980",
    keys="",
    mouse="",
    pad="",
    title=False,
    previous=None,
    live=False,
    extra=(),
    mods=None,
    timeout=100,
    slot=-1,
    pack=None,
    engine=None,
    source=None,
    virtual_audio=False,
    resolution=None,
    keep_settings=False,
):
    if not re.fullmatch("[A-Za-z0-9_-]+", name):
        raise ValueError(name)
    out = RUNS / name
    out.mkdir(mode=0o700, parents=True)
    pf = out / "profile"
    pf.mkdir()
    engine = engine or GAME / "Triforge"
    source = source or GAME / "Assets/zelda3_assets.dat"
    if previous:
        assert re.fullmatch("[A-Za-z0-9_-]+", previous)
        shutil.copytree(RUNS / previous / "profile/saves", pf / "saves")
    if pack:
        (pf / "Mods").mkdir()
        shutil.copy2(pack, pf / "Mods" / Path(pack).name)
        sp.run([engine, "--profile", pf, "--assets", source, "--install-mods"], cwd=out, check=True)
    else:
        shutil.copytree((mods or BASE / "Mods") / "ValboisDungeon", pf / "Mods/ValboisDungeon")
    conf = json.loads((ROOT / "scripts/settings.json").read_text())
    if keep_settings and previous:
        path = Path("Mods/ValboisDungeon/settings.json")
        shutil.copyfile(RUNS / previous / "profile" / path, pf / path)
    if resolution:
        assert re.fullmatch(r"[0-9]+x[0-9]+", resolution)
        conf["display"].update(resolution=resolution, renderLines=int(resolution.split("x")[1]))
    env = os.environ.copy()
    if virtual_audio:
        conf["audio"]["enabled"] = True
        env.update(
            ALSOFT_DRIVERS="null",
            SDL_AUDIODRIVER="dummy",
            ALSOFT_LOGLEVEL="3",
            ALSOFT_LOGFILE=str(out / "openal.log"),
        )
    (pf / "settings.json").write_text(json.dumps(conf))
    (out / "raw").mkdir()
    args = [
        engine,
        "--profile",
        pf,
        "--assets",
        source,
        "--TF_NOTOASTS=1",
        f"--TF_SHOT={slot},{shots},{out}/raw",
        "--TF_KEYS=" + (keys or "0-0:Space"),
        "--DM_LOG=1",
    ]
    if not virtual_audio:
        args += ["--TF_NOAUDIO=1"]
    if not title:
        args += ["--TF_TESTHERE=start", "--TF_TESTNAME=Dungeon"]
    if not live:
        args += ["--TF_FAST=1"]
    if mouse:
        args += ["--TF_MOUSE=" + mouse]
    if pad:
        args += ["--TF_PAD=" + pad]
    args += extra
    (out / "args.json").write_text(json.dumps(list(map(str, args)), indent=2))
    t = time.monotonic()
    samples = []
    with (out / "console.txt").open("w") as log:
        proc = sp.Popen(args, cwd=out, stdout=log, stderr=sp.STDOUT, stdin=sp.DEVNULL, env=env)
        try:
            while proc.poll() is None:
                try:
                    proc.wait(timeout=0.55)
                except sp.TimeoutExpired:
                    elapsed = time.monotonic() - t
                    if elapsed > timeout:
                        raise TimeoutError(name)
                    sample = sp.run(
                        ["ps", "-p", str(proc.pid), "-o", "pcpu=,rss="], text=True, capture_output=True
                    ).stdout.split()
                    if len(sample) == 2:
                        samples.append(
                            [round(elapsed, 2), float(sample[0].replace(",", ".")), int(sample[1])]
                        )
        finally:
            if proc.poll() is None:
                proc.terminate()
                try:
                    proc.wait(timeout=3)
                except sp.TimeoutExpired:
                    proc.kill()
                    proc.wait()
            (out / "process.json").write_text(
                json.dumps(
                    dict(seconds=time.monotonic() - t, exit=proc.returncode, cpu_rssKiB=samples), indent=2
                )
            )
    for file in (out / "raw").glob("shot_*.png"):
        # Triforge capture aussi le canal alpha inutilisé sous macOS.
        # Conserver une seule copie locale des pixels RVB qui sont affichés.
        sp.run(["magick", file, "-alpha", "off", "PNG24:" + str(out / file.name)], check=True)
        if (out / file.name).stat().st_size > 0:
            file.unlink()
    log = pf / "Mods/mods.log"
    print("Exit", proc.returncode, round(time.monotonic() - t, 2), "s", out)
    if log.exists():
        print(log.read_text(errors="replace")[-1950:])
    if (
        proc.returncode
        or not log.exists()
        or any(not (out / f"shot_{f}.png").exists() for f in shots.split(";"))
    ):
        print((out / "console.txt").read_text(errors="replace")[-1600:])
        raise RuntimeError(name)
    if "loaded: Dungeon Master" not in log.read_text() or re.search(
        r"Exception|\[error\]", log.read_text(), re.I
    ):
        raise RuntimeError(str(log))
    return out


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("name")
    p.add_argument("--shots", default="980")
    for a in ["keys", "mouse", "pad", "previous", "pack"]:
        p.add_argument("--" + a)
    p.add_argument("--resolution")
    p.add_argument("--keep-settings", action="store_true")
    for a in ["title", "live"]:
        p.add_argument("--" + a, action="store_true")
    p.add_argument("--timeout", type=float, default=100)
    p.add_argument("--slot", type=int, default=-1)
    p.add_argument("--extra", action="append", default=[])
    run(**vars(p.parse_args()))
